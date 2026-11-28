using System.IO;

namespace HakugeiDesk.Dac;

/// <summary>
/// A DAC in memory that answers the register protocol like the adapter (factory values as read from a real unit).
/// Started with --demo, to show the app without the device plugged in. SAVE drops the link, as the hardware does.
/// </summary>
public sealed class SimulatedDac : IDacTransport
{
    readonly Dictionary<byte, uint> _ram = new()
    {
        [KtProtocol.RegFirmware] = 0x2E302E31, // "1.0."
        [KtProtocol.RegEqSwitch] = KtProtocol.EqOff,
        [KtProtocol.RegGlobalGain] = KtProtocol.GlobalGainDefaultStep,
    };
    bool _open;
    DateTime _backAt;

    public SimulatedDac()
    {
        for (int i = 0; i < KtProtocol.BandCount; i++)
        {
            var (gf, qt) = KtProtocol.EncodeBand(KtProtocol.FactoryBands[i]);
            _ram[KtProtocol.GainFreqRegister(i)] = gf;
            _ram[KtProtocol.QTypeRegister(i)] = qt;
        }
    }

    public static SimulatedDac? FromCommandLine() =>
        Environment.GetCommandLineArgs().Any(a => a.Equals("--demo", StringComparison.OrdinalIgnoreCase)) ? new SimulatedDac() : null;

    public bool IsOpen => _open;
    public bool IsSimulation => true;

    public bool TryOpen()
    {
        if (DateTime.UtcNow < _backAt) return false;
        _open = true;
        return true;
    }

    public uint Read(byte register)
    {
        RequireOpen();
        KtProtocol.Frame(register, KtProtocol.OpRead);
        return _ram.TryGetValue(register, out var v) ? v : throw new IOException(L.F(L.ErrNoReply, register));
    }

    public void Write(byte register, uint value)
    {
        RequireOpen();
        KtProtocol.Frame(register, KtProtocol.OpWrite, value); // same whitelist as the hardware path
        _ram[register] = value;
    }

    public void Save()
    {
        RequireOpen();
        _open = false;
        _backAt = DateTime.UtcNow.AddSeconds(0.9);
    }

    void RequireOpen()
    {
        if (!_open) throw new IOException(L.ErrDisconnected);
    }

    public void Close() => _open = false;
    public void Dispose() => Close();
}
