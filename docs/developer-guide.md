# Developer guide

How Hakugei Desk is put together, for anyone who wants to extend it to other devices or reuse parts of it. The code
is small (about 1,900 lines of C#, including the eight-language string table), MIT licensed, and has no dependencies beyond .NET 9 and WPF. The device side has
no WPF in it and can be lifted into another program on its own.

For the devices that could be added, see [Compatibility with other DACs](compatibility.md).

## Layers

```
MainWindow / BandEditor / EqGraph        UI: shows DacState, sends user intents
        │  intents (SetBand, SetEq, SaveAsync…)          ▲ Changed event, immutable DacState
        ▼                                                │
DacController                            session: one lock, polling, write-then-read-back, SAVE + reconnect
        │  Read / Write / Save
        ▼
IDacTransport ── HidDacTransport         Windows HID: find, identify, handshake, exchange reports
             └─ SimulatedDac             in-memory device for --demo
        │  frames
        ▼
KtProtocol                               wire format, register map, limits, encoding (pure, no I/O)
```

Each layer owns one thing, and only `KtProtocol` knows what the bytes mean.

## Files

| File | Responsibility |
| :--- | :--- |
| `Dac/KtProtocol.cs` | The protocol as data and pure functions: device identity, report ID, operations, registers, limits, `FactoryBands`, band encoding and decoding, conversions between register and played frequency. `Frame()` builds every outgoing frame and refuses anything outside the allowed operations and writable registers. |
| `Dac/HidDacTransport.cs` | `IDacTransport` on Windows: enumerates HID interfaces (SetupAPI), checks VID, PID, product string and report sizes (`IsHakugei`), runs the handshake (EQ switch must read 2 or 3), and exchanges reports with overlapped I/O, matching each reply to its register and operation with a timeout. |
| `Dac/SimulatedDac.cs` | The same interface over a register dictionary, factory values preset. SAVE drops the link for 0.9 s like the hardware. Used by `--demo`. |
| `Dac/DacController.cs` | Owns the session. A background loop connects, polls the EQ switch every second (unplug detection, changes made by other apps), and runs user operations under one lock. Every write is read back (`WriteVerified`). `SaveAsync` sends SAVE, waits for the device to leave and come back, re-reads everything and compares with what was saved. State is an immutable `DacState` record published through `Changed`. |
| `Dac/EndpointFormat.cs` | Reads the shared-mode sample rate Windows uses for the device's playback endpoint (MMDevices registry), needed to show where bands really play. |
| `Dac/AppSettings.cs` | Language and theme, stored as JSON next to the exe (portable) or in `%LOCALAPPDATA%`. |
| `BandEditor.cs` | One band's card, built in code: type menu, logarithmic frequency and Q sliders, gain slider. Each slider changes only its own field, so untouched values keep their exact register. Edits are previewed at once and committed when the slider settles. |
| `EqGraph.cs` | The response curve: RBJ biquads designed as the DSP does (register frequency at 24 kHz) and evaluated at the stream rate. |
| `SliderCommit.cs` | Debounces a slider and keeps device read-back from overwriting it while the user is dragging. |
| `Themes.cs`, `Theme.xaml` | Light and dark palettes applied as DynamicResources, so the theme switches live. Styles live in `Theme.xaml`. |
| `L.cs` | Every user-visible string in eight languages, one entry per text. |
| `MainWindow.xaml(.cs)` | Layout and wiring: renders `DacState`, forwards user intents to the controller, custom title bar, theme and language menus. |

## Rules the code follows

- **The device is the source of truth.** The UI shows only what was read back. A write the DAC does not acknowledge
  (reply value 3), or whose read-back differs, raises an error and triggers a full re-read.
- **One place builds frames.** `KtProtocol.Frame` is the only way to produce bytes for the device, and it enforces the
  write whitelist (`0x24`, `0x26`–`0x2F`, `0x3B`) and the allowed operations. The simulator calls it too, so demo
  mode checks the same rules.
- **Exact identity before any traffic.** A device is used only after VID, PID, product name and report sizes match and
  the handshake read succeeds. Unknown devices are never written to.
- **Working memory versus flash.** Flash cannot be read, so the app tracks what it knows: `Stored` is the state at
  connection or after the last verified save, and `StoredVerified` says whether a save proved it.
- **One lock, background thread.** USB traffic never runs on the UI thread, and the polling loop and user operations
  never interleave.

## Adding a device on the same register map

These steps cover level A of [the compatibility plan](compatibility.md#what-this-app-would-need): a KT02H20 or
KT0211L device with band registers at `0x26 + 2n`.

1. **Probe it read-only first.** Read the HID descriptor (report IDs and sizes), then send only reads (`0x52`) of
   `0x04`, `0x24`, `0x26`–`0x2F`, `0x3B` and `0x66`, and compare with the HAKUGEI's values in the README.
2. **Turn the fixed identity into a model table.** Move VID, PID, product name, limits, filter types, global gain
   presence, the EQ switch status-byte rule, `FactoryBands` and whether the device leaves USB after SAVE from
   `KtProtocol` constants into a `KtModel` record, with one entry per device.
3. **Select the model in the transport.** `HidDacTransport` returns the matched `KtModel` instead of `bool`, and
   `IsHakugei` becomes a lookup in the table by exact VID, PID and name (needed for `31B2:0111`, which several devices share).
4. **Pass the model down.** `DacController` and `BandEditor` read limits, types and factory bands from the model
   instead of from `KtProtocol` constants; the UI shows the model's name and a generic illustration for non-HAKUGEI devices.
5. **Guard the digital gain.** Read `0x66` (and `0x01`) and refuse band writes when the digital gain is not zero, as
   Contour does.
6. **Start experimental.** Ship the new model with writes disabled until an owner confirms the reads with an
   *Adapter test report*, then enable them.

A different register map (level B, such as the 6-band KT0231H) adds per-model band registers, EQ switch register
and write acknowledgement in step 2. Variant firmware (level C, such as the Audiocular Arc) adds per-model type codes
and apply/save sequences. A different protocol (level D, such as WalkPlay's CB) means a second protocol module next
to `KtProtocol` and a second `IDacTransport` implementation; the controller's write-then-read-back and save flows can
stay.

## Building and testing

```bash
dotnet build HakugeiDesk -c Debug
HakugeiDesk/bin/Debug/net9.0-windows/win-x64/HakugeiDesk.exe --demo --lang=en
```

`--demo` runs the whole UI against `SimulatedDac`, SAVE and reconnection included, with no hardware.

There are no automated tests. The project was checked on real hardware by driving the UI through Windows UI
Automation and reading the registers back over a second HID handle. The interactive controls carry
automation names (the band sliders by parameter name, the switch, buttons and menus by their text), so the same
approach works for a new device.

## Reusing parts elsewhere

- `KtProtocol` with `IDacTransport`, `HidDacTransport` and `DacController` form a complete, UI-free KT Micro client
  for Windows.
- `EqGraph`'s biquad math applies to any device that designs RBJ filters at a fixed rate.
- `EndpointFormat` finds a USB audio device's current Windows sample rate from its VID and PID without COM interop.
