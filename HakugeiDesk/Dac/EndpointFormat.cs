using Microsoft.Win32;

namespace HakugeiDesk.Dac;

/// <summary>
/// The sample rate Windows runs the adapter at (shared-mode device format). The EQ frequencies scale with it,
/// so the app converts between played and register frequencies at this rate.
/// </summary>
public static class EndpointFormat
{
    public const int DefaultRate = 48000;
    const string RenderKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\MMDevices\Audio\Render";
    const string DeviceIdProperty = "{b3f8fa53-0004-438e-9003-51a46e139bfc},2";
    const string DeviceFormatProperty = "{f19f064d-082c-4e27-bc73-6882a1bb8e4c},0";

    /// <summary>The rate of the adapter's active playback endpoint, or null when Windows does not report one.</summary>
    public static int? ReadRate()
    {
        try
        {
            using var render = Registry.LocalMachine.OpenSubKey(RenderKey);
            if (render == null) return null;
            foreach (var name in render.GetSubKeyNames())
            {
                using var endpoint = render.OpenSubKey(name);
                if (endpoint?.GetValue("DeviceState") is not int state || state != 1) continue; // DEVICE_STATE_ACTIVE
                using var properties = endpoint.OpenSubKey("Properties");
                if (properties?.GetValue(DeviceIdProperty) is not string id ||
                    !id.Contains($"VID_{KtProtocol.VendorId:X4}&PID_{KtProtocol.ProductId:X4}", StringComparison.OrdinalIgnoreCase)) continue;
                // A VT_BLOB holding WAVEFORMATEX(TENSIBLE): 8 bytes of header, then wFormatTag, nChannels, nSamplesPerSec.
                if (properties.GetValue(DeviceFormatProperty) is byte[] format && format.Length >= 16)
                {
                    int rate = BitConverter.ToInt32(format, 12);
                    if (rate is >= 8000 and <= 768000) return rate;
                }
            }
        }
        catch (Exception e) when (e is System.Security.SecurityException or UnauthorizedAccessException or System.IO.IOException) { }
        return null;
    }
}
