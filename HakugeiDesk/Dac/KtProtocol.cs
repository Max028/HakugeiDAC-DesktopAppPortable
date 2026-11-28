using System.IO;

namespace HakugeiDesk.Dac;

/// <summary>Filter types with their register codes.</summary>
public enum FilterType { Peak = 0, LowShelf = 3, HighShelf = 4 }

/// <summary>
/// One EQ band as the DAC stores it. <see cref="RegisterHz"/> is the register frequency: the DSP designs its biquads
/// for 24 kHz and runs them at the stream rate, so the band plays at RegisterHz x stream / 24000.
/// <see cref="Reserved"/> is the last byte of the Q register, written back as it was read.
/// </summary>
public sealed record EqBand(FilterType Type, int GainTenths, int RegisterHz, int QMilli, int Reserved = 0)
{
    public double GainDb => GainTenths / 10.0;
    public double Q => QMilli / 1000.0;
}

/// <summary>
/// The KT Micro register protocol, as spoken by the HAKUGEI adapter ("USB Audio Pro", TTGK Technology, VID 3302 PID 20D2).
/// The adapter answered exactly like the Kiwi Ears AD1 documented by the Contour project (research notes in README):
/// HID report 0x4B with 10 data bytes, byte 0 = register, byte 4 = operation, bytes 6-9 = value (little endian).
/// Only the registers in <see cref="Writable"/> are ever written. Report 0x54, CLEAR (0x43) and register 0x66 are never sent.
/// </summary>
public static class KtProtocol
{
    public const ushort VendorId = 0x3302, ProductId = 0x20D2;
    public const string ProductName = "USB Audio Pro";

    public const byte ReportId = 0x4B;
    public const int PayloadBytes = 10;
    public const byte OpRead = 0x52, OpWrite = 0x57, OpSave = 0x53;
    /// <summary>The value a write reply carries when the DAC accepted it.</summary>
    public const uint WriteAck = 3;

    public const byte RegFirmware = 0x04, RegEqSwitch = 0x24, RegBandBase = 0x26, RegGlobalGain = 0x3B;
    public const int EqOff = 2, EqOn = 3;
    public const int BandCount = 5;

    public const int DesignRateHz = 24000;
    public const int MinRegisterHz = 10, MaxRegisterHz = 20000;
    /// <summary>Limits measured on the AD1 (Contour record): what plays as drawn, not only what the DAC accepts.</summary>
    public const int PeakGainLimit = 120, ShelfGainLimit = 60;           // tenths of dB
    public const int PeakQMin = 200, PeakQMax = 10000, ShelfQMin = 700, ShelfQMax = 1000; // thousandths

    public const int GlobalGainMinStep = 1, GlobalGainMaxStep = 15, GlobalGainDefaultStep = 13;

    static readonly HashSet<byte> Writable = [RegEqSwitch, .. Enumerable.Range(RegBandBase, BandCount * 2).Select(r => (byte)r), RegGlobalGain];

    public static byte GainFreqRegister(int band) => (byte)(RegBandBase + 2 * band);
    public static byte QTypeRegister(int band) => (byte)(RegBandBase + 2 * band + 1);

    /// <summary>The factory state read from the unit: five flat peaks at 1, 2, 5, 8 and 10 kHz (register), Q 0.707.</summary>
    public static readonly IReadOnlyList<EqBand> FactoryBands =
        [new(FilterType.Peak, 0, 1000, 707), new(FilterType.Peak, 0, 2000, 707), new(FilterType.Peak, 0, 5000, 707),
         new(FilterType.Peak, 0, 8000, 707), new(FilterType.Peak, 0, 10000, 707)];

    /// <summary>
    /// The 10-byte payload (without report ID). Refuses any operation other than read, write and save,
    /// and any write outside the EQ registers: this is the single place every outgoing frame is built.
    /// </summary>
    public static byte[] Frame(byte register, byte op, uint value = 0)
    {
        if (op is not (OpRead or OpWrite or OpSave)) throw new ArgumentOutOfRangeException(nameof(op));
        if (op == OpWrite && !Writable.Contains(register)) throw new ArgumentOutOfRangeException(nameof(register), $"Register 0x{register:X2} is never written.");
        if (op == OpSave && (register != 0 || value != 0)) throw new ArgumentException("SAVE takes no register or value.");
        return [register, 0, 0, 0, op, 0, (byte)value, (byte)(value >> 8), (byte)(value >> 16), (byte)(value >> 24)];
    }

    /// <summary>True when <paramref name="payload"/> answers the given register and operation with a clean header.</summary>
    public static bool IsReplyTo(ReadOnlySpan<byte> payload, byte register, byte op) =>
        payload.Length >= PayloadBytes && payload[0] == register && payload[4] == op &&
        payload[1] == 0 && payload[2] == 0 && payload[3] == 0 && payload[5] == 0;

    public static uint Value(ReadOnlySpan<byte> payload) =>
        (uint)(payload[6] | payload[7] << 8 | payload[8] << 16 | payload[9] << 24);

    /// <summary>Byte 0 of the switch register is the setting; bytes 1-3 are device status.</summary>
    public static bool IsEqSwitchValue(uint value) => (value & 0xFF) is EqOff or EqOn;
    public static bool EqSwitchOn(uint value) => (value & 0xFF) == EqOn;

    /// <summary>The Global Gain step, or null when the register does not hold a plain step 1-15 (then it is never written).</summary>
    public static int? GlobalGainStep(uint value) =>
        value is >= GlobalGainMinStep and <= GlobalGainMaxStep ? (int)value : null;

    /// <summary>Analog DAC gain of a step: 1-15 = -18 ... +3 dB in 1.5 dB steps, 13 = 0 dB.</summary>
    public static double GlobalGainDb(int step) => -18.0 + (step - GlobalGainMinStep) * 1.5;

    public static EqBand DecodeBand(uint gainFrequency, uint qType)
    {
        int type = (int)(qType >> 16) & 0xFF;
        if (type is not (0 or 3 or 4)) throw new IOException(L.F(L.ErrUnknownFilter, type));
        return new EqBand((FilterType)type, (short)(gainFrequency & 0xFFFF), (int)(gainFrequency >> 16),
            (int)(qType & 0xFFFF), (int)(qType >> 24));
    }

    public static (uint GainFrequency, uint QType) EncodeBand(EqBand b) =>
        ((uint)(ushort)(short)b.GainTenths | (uint)b.RegisterHz << 16,
         (uint)b.QMilli | (uint)b.Type << 16 | (uint)b.Reserved << 24);

    public static bool IsShelf(FilterType t) => t != FilterType.Peak;
    public static int GainLimit(FilterType t) => IsShelf(t) ? ShelfGainLimit : PeakGainLimit;
    public static (int Min, int Max) QRange(FilterType t) => IsShelf(t) ? (ShelfQMin, ShelfQMax) : (PeakQMin, PeakQMax);

    /// <summary>Brings a band inside the limits of its type.</summary>
    public static EqBand Clamp(EqBand b)
    {
        int gain = GainLimit(b.Type);
        var (qMin, qMax) = QRange(b.Type);
        return b with
        {
            GainTenths = Math.Clamp(b.GainTenths, -gain, gain),
            RegisterHz = Math.Clamp(b.RegisterHz, MinRegisterHz, MaxRegisterHz),
            QMilli = Math.Clamp(b.QMilli, qMin, qMax)
        };
    }

    /// <summary>The frequency a register plays at the given stream rate, and back.</summary>
    public static double PlayedHz(int registerHz, int streamRate) => registerHz * (double)streamRate / DesignRateHz;
    public static int RegisterFor(double playedHz, int streamRate) =>
        Math.Clamp((int)Math.Round(playedHz * DesignRateHz / streamRate), MinRegisterHz, MaxRegisterHz);

    /// <summary>The range of played frequencies offered at a stream rate: the register range, capped at 20 kHz.</summary>
    public static (double Min, double Max) PlayedRange(int streamRate) =>
        (PlayedHz(MinRegisterHz, streamRate), Math.Min(20000, PlayedHz(MaxRegisterHz, streamRate)));

    /// <summary>The firmware text of register 0x04 (four ASCII bytes, e.g. "1.0.").</summary>
    public static string FirmwareText(uint value)
    {
        var chars = BitConverter.GetBytes(value).TakeWhile(b => b is >= 0x20 and < 0x7F).Select(b => (char)b).ToArray();
        return new string(chars).TrimEnd('.');
    }
}
