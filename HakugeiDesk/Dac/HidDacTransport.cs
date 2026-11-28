using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace HakugeiDesk.Dac;

/// <summary>The link to the DAC: the real HID interface or the demo simulation. Not thread-safe: callers serialise access.</summary>
public interface IDacTransport : IDisposable
{
    bool IsOpen { get; }
    /// <summary>True when no hardware is involved.</summary>
    bool IsSimulation { get; }
    /// <summary>Opens the HAKUGEI adapter after checking it answers the register protocol; false when none is plugged in.</summary>
    bool TryOpen();
    uint Read(byte register);
    /// <summary>Writes a register and requires the DAC's acknowledgement (it does not prove the value: read it back).</summary>
    void Write(byte register, uint value);
    /// <summary>Stores the current registers in flash. The DAC leaves the USB bus for about a second afterwards.</summary>
    void Save();
    void Close();
}

/// <summary>
/// Talks to the adapter through its HID interface (MI_02, standard Windows HID driver): output report 0x4B carries the
/// command, input report 0x4B the reply. Verified on a HAKUGEI adapter on 28.11.2026: reads, EQ switch and band writes
/// with read-back, and SAVE (the DAC left the bus about a second each time and read back what was saved).
/// </summary>
public sealed class HidDacTransport : IDacTransport
{
    const int ReportLength = 1 + KtProtocol.PayloadBytes;
    const int ReplyTimeoutMs = 600;

    SafeFileHandle? _handle;
    FileStream? _stream;
    Task<int>? _pendingRead;
    byte[] _readBuffer = new byte[ReportLength];

    public bool IsOpen => _stream != null;
    public bool IsSimulation => false;

    public bool TryOpen()
    {
        if (IsOpen) throw new InvalidOperationException("Already open.");
        string? accessError = null;
        foreach (var path in EnumerateCandidates())
        {
            var h = Native.CreateFile(path, Native.GENERIC_READ | Native.GENERIC_WRITE,
                Native.FILE_SHARE_READ | Native.FILE_SHARE_WRITE, IntPtr.Zero, Native.OPEN_EXISTING, Native.FILE_FLAG_OVERLAPPED, IntPtr.Zero);
            if (h.IsInvalid)
            {
                // Probe without access rights to learn whether this was our device.
                using var probe = Native.CreateFile(path, 0, Native.FILE_SHARE_READ | Native.FILE_SHARE_WRITE,
                    IntPtr.Zero, Native.OPEN_EXISTING, 0, IntPtr.Zero);
                if (!probe.IsInvalid && IsHakugei(probe)) accessError = L.ErrHidBusy;
                continue;
            }
            if (!IsHakugei(h)) { h.Dispose(); continue; }

            _handle = h;
            _stream = new FileStream(h, FileAccess.ReadWrite, ReportLength, isAsync: true);
            try
            {
                // Handshake: only a DAC whose EQ switch reads 2 or 3 speaks the register protocol this app knows.
                if (!KtProtocol.IsEqSwitchValue(Read(KtProtocol.RegEqSwitch))) throw new IOException(L.ErrNotCompatible);
                return true;
            }
            catch
            {
                Close();
                throw;
            }
        }
        if (accessError != null) throw new IOException(accessError);
        return false;
    }

    public uint Read(byte register) => KtProtocol.Value(Exchange(KtProtocol.Frame(register, KtProtocol.OpRead)));

    public void Write(byte register, uint value)
    {
        var reply = Exchange(KtProtocol.Frame(register, KtProtocol.OpWrite, value));
        if (KtProtocol.Value(reply) != KtProtocol.WriteAck) throw new IOException(L.F(L.ErrNotAcknowledged, register));
    }

    public void Save() => Send(KtProtocol.Frame(0, KtProtocol.OpSave));

    public void Close()
    {
        // Disposing the stream cancels a pending read; its outcome no longer matters.
        _pendingRead?.ContinueWith(t => _ = t.Exception, TaskScheduler.Default);
        _pendingRead = null;
        _stream?.Dispose();
        _stream = null;
        _handle?.Dispose();
        _handle = null;
    }

    public void Dispose() => Close();

    FileStream RequireStream() => _stream ?? throw new IOException(L.ErrDisconnected);

    void Send(byte[] payload)
    {
        var report = new byte[ReportLength];
        report[0] = KtProtocol.ReportId;
        payload.CopyTo(report, 1);
        var stream = RequireStream();
        stream.Write(report, 0, report.Length);
        stream.Flush();
    }

    /// <summary>Sends a frame and returns the payload of the reply that answers it (same register and operation).</summary>
    byte[] Exchange(byte[] payload)
    {
        var stream = RequireStream();
        Native.HidD_FlushQueue(_handle!);
        Send(payload);
        byte register = payload[0], op = payload[4];
        long deadline = Environment.TickCount64 + ReplyTimeoutMs;
        while (true)
        {
            _pendingRead ??= stream.ReadAsync(_readBuffer, 0, ReportLength);
            int left = (int)(deadline - Environment.TickCount64);
            bool done;
            try { done = left > 0 && _pendingRead.Wait(left); }
            catch (AggregateException e) { throw new IOException(L.ErrDisconnected, e.InnerException); }
            if (!done) throw new IOException(L.F(L.ErrNoReply, register));

            int length = _pendingRead.Result;
            var report = _readBuffer;
            _readBuffer = new byte[ReportLength];
            _pendingRead = null;
            if (length == ReportLength && report[0] == KtProtocol.ReportId && KtProtocol.IsReplyTo(report.AsSpan(1), register, op))
                return report[1..];
        }
    }

    /// <summary>Exact VID, PID, product name and report sizes: other WalkPlay-vendor devices are never opened for use.</summary>
    static bool IsHakugei(SafeFileHandle h)
    {
        var attributes = new Native.HIDD_ATTRIBUTES { Size = Marshal.SizeOf<Native.HIDD_ATTRIBUTES>() };
        if (!Native.HidD_GetAttributes(h, ref attributes) ||
            attributes.VendorID != KtProtocol.VendorId || attributes.ProductID != KtProtocol.ProductId) return false;

        var name = new byte[256];
        if (!Native.HidD_GetProductString(h, name, name.Length)) return false;
        if (System.Text.Encoding.Unicode.GetString(name).TrimEnd('\0') != KtProtocol.ProductName) return false;

        if (!Native.HidD_GetPreparsedData(h, out var data)) return false;
        try
        {
            return Native.HidP_GetCaps(data, out var caps) == Native.HIDP_STATUS_SUCCESS &&
                   caps.InputReportByteLength == ReportLength && caps.OutputReportByteLength == ReportLength;
        }
        finally { Native.HidD_FreePreparsedData(data); }
    }

    static List<string> EnumerateCandidates()
    {
        var paths = new List<string>();
        Native.HidD_GetHidGuid(out var guid);
        var set = Native.SetupDiGetClassDevs(ref guid, IntPtr.Zero, IntPtr.Zero, Native.DIGCF_PRESENT | Native.DIGCF_DEVICEINTERFACE);
        if (set == new IntPtr(-1)) return paths;
        try
        {
            var data = new Native.SP_DEVICE_INTERFACE_DATA { cbSize = Marshal.SizeOf<Native.SP_DEVICE_INTERFACE_DATA>() };
            for (uint i = 0; Native.SetupDiEnumDeviceInterfaces(set, IntPtr.Zero, ref guid, i, ref data); i++)
            {
                Native.SetupDiGetDeviceInterfaceDetail(set, ref data, IntPtr.Zero, 0, out int size, IntPtr.Zero);
                if (size <= 0) continue;
                var detail = Marshal.AllocHGlobal(size);
                try
                {
                    Marshal.WriteInt32(detail, IntPtr.Size == 8 ? 8 : 6);
                    if (Native.SetupDiGetDeviceInterfaceDetail(set, ref data, detail, size, out _, IntPtr.Zero))
                    {
                        var path = Marshal.PtrToStringUni(detail + 4);
                        // Cheap pre-filter; the device itself is checked before it is used.
                        if (path != null && path.Contains("vid_3302&pid_20d2", StringComparison.OrdinalIgnoreCase)) paths.Add(path);
                    }
                }
                finally { Marshal.FreeHGlobal(detail); }
            }
        }
        finally { Native.SetupDiDestroyDeviceInfoList(set); }
        return paths;
    }

    static class Native
    {
        public const uint GENERIC_READ = 0x80000000, GENERIC_WRITE = 0x40000000;
        public const uint FILE_SHARE_READ = 1, FILE_SHARE_WRITE = 2, OPEN_EXISTING = 3, FILE_FLAG_OVERLAPPED = 0x40000000;
        public const uint DIGCF_PRESENT = 0x2, DIGCF_DEVICEINTERFACE = 0x10;
        public const int HIDP_STATUS_SUCCESS = 0x00110000;

        [StructLayout(LayoutKind.Sequential)]
        public struct HIDD_ATTRIBUTES { public int Size; public ushort VendorID, ProductID, VersionNumber; }

        [StructLayout(LayoutKind.Sequential)]
        public struct SP_DEVICE_INTERFACE_DATA { public int cbSize; public Guid InterfaceClassGuid; public int Flags; public IntPtr Reserved; }

        [StructLayout(LayoutKind.Sequential)]
        public struct HIDP_CAPS
        {
            public ushort Usage, UsagePage, InputReportByteLength, OutputReportByteLength, FeatureReportByteLength;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 17)] public ushort[] Reserved;
            public ushort NumberLinkCollectionNodes, NumberInputButtonCaps, NumberInputValueCaps, NumberInputDataIndices,
                NumberOutputButtonCaps, NumberOutputValueCaps, NumberOutputDataIndices,
                NumberFeatureButtonCaps, NumberFeatureValueCaps, NumberFeatureDataIndices;
        }

        [DllImport("hid.dll")] public static extern void HidD_GetHidGuid(out Guid guid);
        [DllImport("hid.dll", SetLastError = true)] public static extern bool HidD_GetAttributes(SafeFileHandle h, ref HIDD_ATTRIBUTES a);
        [DllImport("hid.dll", SetLastError = true)] public static extern bool HidD_GetProductString(SafeFileHandle h, byte[] buffer, int length);
        [DllImport("hid.dll", SetLastError = true)] public static extern bool HidD_GetPreparsedData(SafeFileHandle h, out IntPtr data);
        [DllImport("hid.dll")] public static extern bool HidD_FreePreparsedData(IntPtr data);
        [DllImport("hid.dll")] public static extern int HidP_GetCaps(IntPtr data, out HIDP_CAPS caps);
        [DllImport("hid.dll", SetLastError = true)] public static extern bool HidD_FlushQueue(SafeFileHandle h);

        [DllImport("setupapi.dll", SetLastError = true)]
        public static extern IntPtr SetupDiGetClassDevs(ref Guid guid, IntPtr enumerator, IntPtr parent, uint flags);
        [DllImport("setupapi.dll", SetLastError = true)]
        public static extern bool SetupDiEnumDeviceInterfaces(IntPtr set, IntPtr info, ref Guid guid, uint index, ref SP_DEVICE_INTERFACE_DATA data);
        [DllImport("setupapi.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        public static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr set, ref SP_DEVICE_INTERFACE_DATA data, IntPtr detail, int size, out int required, IntPtr info);
        [DllImport("setupapi.dll")] public static extern bool SetupDiDestroyDeviceInfoList(IntPtr set);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        public static extern SafeFileHandle CreateFile(string name, uint access, uint share, IntPtr security, uint creation, uint flags, IntPtr template);
    }
}
