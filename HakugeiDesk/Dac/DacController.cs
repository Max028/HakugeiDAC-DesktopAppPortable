using System.IO;

namespace HakugeiDesk.Dac;

/// <summary>What the DAC holds in its working memory (or in flash, for <see cref="DacState.Stored"/>).</summary>
public sealed record DacSnapshot(bool EqOn, IReadOnlyList<EqBand> Bands, int? GlobalGainStep)
{
    public bool SameAs(DacSnapshot other) =>
        EqOn == other.EqOn && GlobalGainStep == other.GlobalGainStep && Bands.SequenceEqual(other.Bands);

    public bool IsFlat => Bands.SequenceEqual(KtProtocol.FactoryBands);
}

public sealed record DacState
{
    public bool Found { get; init; }
    public bool IsSimulation { get; init; }
    public string Firmware { get; init; } = "";
    /// <summary>The registers as last read back from the DAC; null until the first full read.</summary>
    public DacSnapshot? Dac { get; init; }
    /// <summary>
    /// The reference for unsaved changes: the state at connection, or after the last verified save. Flash cannot be read,
    /// so only <see cref="StoredVerified"/> proves it is what the DAC keeps after unplugging.
    /// </summary>
    public DacSnapshot? Stored { get; init; }
    /// <summary>True once this app has saved <see cref="Stored"/> and read it back after the DAC's reconnection.</summary>
    public bool StoredVerified { get; init; }
    public int StreamRate { get; init; } = EndpointFormat.DefaultRate;
    public bool StreamRateKnown { get; init; }
    public bool Saving { get; init; }
    public string Status { get; init; } = L.Searching;
    public string? Error { get; init; }

    public bool Ready => Dac != null;
    public bool Dirty => Dac != null && Stored != null && !Dac.SameAs(Stored);
}

/// <summary>
/// Owns the DAC session. Every USB exchange runs on a background thread under one lock; the device is
/// polled once per second and reconnected automatically. Every write is read back before it is shown.
/// </summary>
public sealed class DacController : IDisposable
{
    readonly IDacTransport _transport;
    readonly AppSettings _settings = AppSettings.Load();
    readonly SemaphoreSlim _lock = new(1, 1);
    readonly CancellationTokenSource _cts = new();
    readonly object _stateGate = new();
    DacState _state = new();
    string? _lastOpenError;

    public event Action? Changed;
    public DacState State { get { lock (_stateGate) return _state; } }

    public DacController(IDacTransport transport) => _transport = transport;

    public void Start() => _ = Task.Run(() => PollLoop(_cts.Token));

    async Task PollLoop(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try { await _lock.WaitAsync(ct); }
            catch (OperationCanceledException) { return; }
            try
            {
                RefreshStreamRate();
                if (_transport.IsOpen) Heartbeat();
                else Connect();
            }
            catch (Exception e) { LoseDevice(e); }
            finally { _lock.Release(); }

            try { await Task.Delay(1000, ct); }
            catch (OperationCanceledException) { return; }
        }
    }

    void Connect()
    {
        bool found;
        try { found = _transport.TryOpen(); }
        catch (IOException e)
        {
            if (e.Message != _lastOpenError) ShowError(e.Message);
            _lastOpenError = e.Message;
            return;
        }
        if (!found)
        {
            Update(s => s with { Status = L.ConnectDac });
            return;
        }
        _lastOpenError = null;
        Update(s => s with { Found = true, IsSimulation = _transport.IsSimulation, Status = L.ReadingSettings, Error = null });
        string firmware;
        try { firmware = KtProtocol.FirmwareText(_transport.Read(KtProtocol.RegFirmware)); }
        catch (IOException) { firmware = ""; }
        var snapshot = ReadSnapshot();
        // The reference for "unsaved" is what the DAC holds now; whether flash holds the same is not known until a save.
        Update(s => s with { Firmware = firmware, Dac = snapshot, Stored = snapshot, StoredVerified = false, Status = "" });
    }

    /// <summary>Detects an unplugged DAC, and picks up a change made by another app.</summary>
    void Heartbeat()
    {
        bool eqOn = KtProtocol.EqSwitchOn(_transport.Read(KtProtocol.RegEqSwitch));
        if (State.Dac is { } dac && eqOn != dac.EqOn) Update(s => s with { Dac = ReadSnapshot() });
    }

    void RefreshStreamRate()
    {
        int? rate = EndpointFormat.ReadRate();
        var s = State;
        int value = rate ?? EndpointFormat.DefaultRate;
        if (s.StreamRate != value || s.StreamRateKnown != rate.HasValue)
            Update(x => x with { StreamRate = value, StreamRateKnown = rate.HasValue });
    }

    DacSnapshot ReadSnapshot()
    {
        uint eq = _transport.Read(KtProtocol.RegEqSwitch);
        if (!KtProtocol.IsEqSwitchValue(eq)) throw new IOException(L.ErrNotCompatible);
        var bands = new EqBand[KtProtocol.BandCount];
        for (int i = 0; i < bands.Length; i++)
            bands[i] = KtProtocol.DecodeBand(_transport.Read(KtProtocol.GainFreqRegister(i)), _transport.Read(KtProtocol.QTypeRegister(i)));
        var gain = KtProtocol.GlobalGainStep(_transport.Read(KtProtocol.RegGlobalGain));
        return new DacSnapshot(KtProtocol.EqSwitchOn(eq), bands, gain);
    }

    void LoseDevice(Exception e)
    {
        bool wasReady = State.Ready;
        _transport.Close();
        Update(s => new DacState
        {
            StreamRate = s.StreamRate,
            StreamRateKnown = s.StreamRateKnown,
            Status = L.ConnectDac,
            Error = wasReady ? L.F(L.ErrConnectionLost, e.Message) : e.Message
        });
    }

    /// <summary>Writes a register, then reads it back. <paramref name="mask"/> selects the bytes that are setting, not status.</summary>
    void WriteVerified(byte register, uint value, uint mask = 0xFFFFFFFF)
    {
        _transport.Write(register, value);
        if ((_transport.Read(register) & mask) != (value & mask)) throw new IOException(L.F(L.ErrReadBack, register));
    }

    void WriteEqSwitch(bool on)
    {
        WriteVerified(KtProtocol.RegEqSwitch, on ? (uint)KtProtocol.EqOn : KtProtocol.EqOff, 0xFF);
        Update(s => s with { Dac = s.Dac! with { EqOn = on } });
    }

    void WriteBand(int index, EqBand band)
    {
        band = KtProtocol.Clamp(band);
        var (gainFrequency, qType) = KtProtocol.EncodeBand(band);
        WriteVerified(KtProtocol.GainFreqRegister(index), gainFrequency);
        WriteVerified(KtProtocol.QTypeRegister(index), qType);
        Update(s =>
        {
            var bands = s.Dac!.Bands.ToArray();
            bands[index] = band;
            return s with { Dac = s.Dac with { Bands = bands } };
        });
    }

    // ---- user operations -------------------------------------------------------------------------

    public void SetEq(bool on) => RunOnDevice(() =>
    {
        if (State.Dac!.EqOn != on) WriteEqSwitch(on);
    });

    /// <summary>Writes one band. A band change turns the EQ on, since an edit made with it off would not be heard.</summary>
    public void SetBand(int index, EqBand band) => RunOnDevice(() =>
    {
        if (State.Dac!.Bands[index] != KtProtocol.Clamp(band)) WriteBand(index, band);
        if (!State.Dac!.EqOn) WriteEqSwitch(true);
    });

    /// <summary>Puts the five bands back to the factory's flat values.</summary>
    public void ResetBands() => RunOnDevice(() =>
    {
        for (int i = 0; i < KtProtocol.BandCount; i++)
            if (State.Dac!.Bands[i] != KtProtocol.FactoryBands[i]) WriteBand(i, KtProtocol.FactoryBands[i]);
    });

    public void SetGlobalGain(int step) => RunOnDevice(() =>
    {
        // A value outside the known steps means the layout is not the one this app knows: never written over.
        if (State.Dac!.GlobalGainStep is not { } now || now == step) return;
        step = Math.Clamp(step, KtProtocol.GlobalGainMinStep, KtProtocol.GlobalGainMaxStep);
        WriteVerified(KtProtocol.RegGlobalGain, (uint)step);
        Update(s => s with { Dac = s.Dac! with { GlobalGainStep = step } });
    });

    /// <summary>
    /// Stores the working memory in flash. The DAC leaves the USB bus for about a second, so the session is closed,
    /// reopened once the DAC is back, and the registers read after the reconnection must equal what was saved.
    /// </summary>
    public Task<bool> SaveAsync() => Task.Run(async () =>
    {
        if (!State.Ready) { ShowError(L.ErrConnectFirst); return false; }
        await _lock.WaitAsync();
        try
        {
            if (!_transport.IsOpen || State.Dac is not { } expected) return false;
            Update(s => s with { Saving = true, Status = L.Saving, Error = null });
            _transport.Save();
            _transport.Close();
            await Task.Delay(1500); // the adapter drops off 0.75-1 s after SAVE

            var deadline = DateTime.UtcNow.AddSeconds(10);
            while (true)
            {
                try { if (_transport.TryOpen()) break; }
                catch (IOException) { }
                if (DateTime.UtcNow > deadline) throw new IOException(L.ErrNotBackAfterSave);
                await Task.Delay(400);
            }

            var back = ReadSnapshot();
            if (!back.SameAs(expected))
            {
                Update(s => s with { Dac = back, Stored = back, Saving = false, Status = "", Error = L.ErrSaveMismatch });
                return false;
            }
            Update(s => s with { Dac = back, Stored = back, StoredVerified = true, Saving = false, Status = "" });
            return true;
        }
        catch (Exception e)
        {
            LoseDevice(e);
            return false;
        }
        finally { _lock.Release(); }
    });

    /// <summary>The UI language chosen in the app ("" = system).</summary>
    public string Language => _settings.Language;

    public bool SetLanguage(string code)
    {
        _settings.Language = AppSettings.Languages.Contains(code) ? code : "";
        return SaveSettings();
    }

    /// <summary>The theme chosen in the app: "" follows Windows, otherwise "light" or "dark".</summary>
    public string Theme => _settings.Theme;

    public bool SetTheme(string choice)
    {
        _settings.Theme = choice is "light" or "dark" ? choice : "";
        return SaveSettings();
    }

    bool SaveSettings()
    {
        try { _settings.Save(); return true; }
        catch (Exception e) { ShowError(L.F(L.ErrSaveSettings, e.Message)); return false; }
    }

    public void ClearError() => Update(s => s with { Error = null });

    // ---- helpers ---------------------------------------------------------------------------------

    void RunOnDevice(Action operation) => Task.Run(async () =>
    {
        if (!State.Ready || State.Saving) { ShowError(L.ErrConnectFirst); return; }
        await _lock.WaitAsync();
        try
        {
            if (_transport.IsOpen && State.Ready) operation();
        }
        catch (IOException e) when (_transport.IsOpen && e.Message != L.ErrDisconnected)
        {
            // The DAC is still there: show the refusal and re-read what it really holds.
            ShowError(e.Message);
            try { Update(s => s with { Dac = ReadSnapshot() }); }
            catch (Exception again) { LoseDevice(again); }
        }
        catch (Exception e) { LoseDevice(e); }
        finally { _lock.Release(); }
    });

    void ShowError(string message) => Update(s => s with { Error = message });

    void Update(Func<DacState, DacState> change)
    {
        lock (_stateGate) _state = change(_state);
        Changed?.Invoke();
    }

    public void Dispose()
    {
        _cts.Cancel();
        if (_lock.Wait(2000))
        {
            _transport.Dispose();
            _lock.Release();
        }
    }
}
