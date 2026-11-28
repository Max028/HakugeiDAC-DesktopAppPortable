# Hakugei Desk

A portable Windows app to set the built-in **5-band parametric EQ** of the **HAKUGEI USB-C DAC adapter**
(sold as "ALC5686 ANC-DAC Adapter", USB name *USB Audio Pro*). The EQ runs inside the DAC, so once saved it
works with every app and every device the adapter is plugged into, phones included.
Free and open source (MIT), independent and unofficial. HAKUGEI publishes no software for this adapter.

![Hakugei Desk with the adapter connected](docs/screenshot.png)

## Supported device

| Device | USB identity | Status |
| :--- | :--- | :--- |
| HAKUGEI USB-C DAC adapter | `3302:20D2`, product `USB Audio Pro`, maker `TTGK Technology` | Tested on real hardware: reads, EQ switch and band writes with read-back, saving to flash (the DAC re-enumerates and the read after it matches) |

The app opens a device only when the vendor ID, product ID, product name and HID report sizes all match, and only
after it answers a register read the way this firmware does. Other dongles on the same vendor ID are never written to.

## Features

- **Five parametric bands**: peak, low shelf or high shelf, with frequency, gain and Q for each.
  Peaks go to ±12 dB with Q 0.2–10. Shelves go to ±6 dB with Q 0.7–1.0, the range measured to play as drawn.
- **Frequency response graph**, computed the way the DAC builds its filters, previewed live while you drag.
- **EQ switch**. Editing a band turns it on, since an edit made with the EQ off would not be heard.
- **Global gain**: the DAC's analog gain, −18 to +3 dB in 1.5 dB steps (0 dB by default).
- **Save to DAC**: changes are heard at once but live in the DAC's working memory until you save them. Saving makes
  the DAC drop off USB for about a second. The app waits for it to come back and checks that it reports what was saved.
  If you quit with unsaved changes, the app offers to save them.
- **Flat bands** puts the five bands back to the factory values.
- Every write is **read back from the DAC**: the app only shows what the device reports.
- **Languages**: English, French, German, Italian, Portuguese (Brazil), Spanish, Simplified Chinese, Japanese.
  Follows Windows by default. Change it from the globe button in the title bar, or start with `--lang=en|fr|de|it|pt|es|zh|ja`.
- **Demo mode** to try the app without the adapter: `HakugeiDesk.exe --demo`. An in-memory DAC answers the same
  registers; nothing is sent to any hardware.
- **Portable**: a single `.exe`, no installer, no admin rights, no extra driver.

### About frequencies

The DAC's DSP designs its filters for 24 kHz and runs them at the stream rate, so a band moves with the sample rate.
At 48 kHz the factory bands sit at 2, 4, 10, 16 and 20 kHz. The app reads the format Windows uses for the adapter
(*Sound settings → USB Audio Pro → Format*) and shows the frequencies for that rate. An app that plays in exclusive
mode at another rate hears the bands shifted by the same ratio.

## Download and run

1. Download `HakugeiDesk.exe` from the Releases page.
2. Plug in the adapter and run the exe. Windows SmartScreen may warn because the exe is not code-signed:
   choose *More info → Run anyway*, or build it yourself from source.

Requirements: Windows 10 or 11, 64-bit. The app talks to the DAC through the standard Windows HID driver.

## Privacy

- No network access, no telemetry, no accounts, no update checks.
- The only setting, the language, is stored in a `HakugeiData` folder next to the exe
  (or in `%LOCALAPPDATA%\HakugeiDesk` if that folder is not writable). The EQ itself lives in the DAC.
- The app reads the adapter's playback format from the Windows registry, and reads and writes only the DAC's
  vendor HID interface. It does not touch audio streams.

## Safety

- Start with a low volume: boosts add level, and the global gain goes up to +3 dB.
- Only these registers are ever written: the EQ switch (`0x24`), the ten band registers (`0x26`–`0x2F`) and the global
  gain (`0x3B`), plus the SAVE command. The firmware's other commands (the `0x54` report, CLEAR `0x43`, register `0x66`)
  are never sent. `KtProtocol.Frame` is the single place frames are built, and it refuses anything else.
- A global gain value outside the known steps is shown as unknown and never written over.
- Use at your own risk: see the warranty disclaimer in the [license](LICENSE).

## Build from source

Requires the [.NET 9 SDK](https://dotnet.microsoft.com/download) on Windows.

```bash
dotnet publish HakugeiDesk -c Release -o dist
```

The result is a self-contained single file, `dist/HakugeiDesk.exe`.

Translations live in `HakugeiDesk/L.cs`: each text lists all eight languages side by side.
Only Italian and English have been reviewed so far.

## How it works

The adapter (VID `3302`, PID `20D2`) exposes a HID interface (MI_02) next to the audio one. Output report `0x4B`
carries 10 bytes: register, three zero bytes, operation (`0x52` read, `0x57` write, `0x53` save), a zero byte and a
32-bit little-endian value. Input report `0x4B` answers with the same header; a write is acknowledged with the value 3.

| Register | Content |
| :--- | :--- |
| `0x04` | Firmware text (`1.0.`) |
| `0x24` | EQ switch: 2 off, 3 on (byte 0; bytes 1–3 are status) |
| `0x26 + 2n` | Band n: gain (int16, tenths of dB), register frequency (uint16, Hz at 24 kHz) |
| `0x27 + 2n` | Band n: Q (uint16, thousandths), type (0 peak, 3 low shelf, 4 high shelf), reserved byte |
| `0x3B` | Global gain step 1–15 (13 = 0 dB) |

See `HakugeiDesk/Dac/KtProtocol.cs` and `HidDacTransport.cs`.

## Credits

- [Contour](https://github.com/Chronosauros/contour) by **Chronosauros** documented the KT Micro register protocol and
  measured its limits on the Kiwi Ears AD1. Hakugei Desk is a separate implementation in C#/WPF for Windows
  (see [NOTICE.md](NOTICE.md)).
- Built on the same structure as Tanchjim Desk and Leteciel Desk.
- Designed and written with [Claude Code](https://claude.com/claude-code) (Anthropic's Claude Opus 5.5),
  directed and tested on real hardware by **Max028**.

## License

[MIT](LICENSE), © 2026 Max028 and contributors.

Not affiliated with or endorsed by HAKUGEI. All trademarks belong to their respective owners.
