# Hakugei Desk

A portable Windows app to set the built-in **5-band parametric EQ** of the **HAKUGEI USB-C DAC adapter**
(sold as "ALC5686 ANC-DAC Adapter", USB name *USB Audio Pro*). The EQ runs inside the DAC, so once saved it
works with every app and every device the adapter is plugged into, phones included.
Free and open source (MIT), independent and unofficial. HAKUGEI publishes no software and no website for this adapter.

| Light theme (orange edition) | Dark theme (black edition) |
| :---: | :---: |
| ![Hakugei Desk, light theme](docs/screenshot-light.png) | ![Hakugei Desk, dark theme](docs/screenshot-dark.png) |

## Supported device

| Device | USB identity | Status |
| :--- | :--- | :--- |
| HAKUGEI ALC5686 ANC-DAC adapter, orange and black editions | `3302:20D2`, product `USB Audio Pro`, maker `TTGK Technology` | Tested on real hardware (firmware 1.0): reads; EQ switch, peak and shelf bands and global gain written with read-back; saving to flash; the saved EQ surviving an unplug |

The app opens a device only when the vendor ID, product ID, product name and HID report sizes all match, and only
after it answers a register read the way this firmware does. Other dongles on the same vendor ID are never written to.

### Other HAKUGEI DACs

HAKUGEI is mainly a cable brand and publishes no product list. WalkPlay's device catalogue lists two more HAKUGEI
DACs, *Hakugei-DACpro* (`3302:43CF`) and *DSP.H.268* (`3302:C20A`); both use WalkPlay's own "CB" protocol, not the
KT Micro one, so this app cannot drive them. Retailers also list a *Type-C / Lightning to 4.4mm* adapter and Lightning
DACs (*C100*); none of them has been tested, and Lightning models cannot be connected to a PC anyway.

Hakugei Desk ignores any other device, so trying it with another DAC is harmless: it only shows *Connect the HAKUGEI
adapter*. If you own another HAKUGEI DAC, you can help:

1. Open *Device Manager → Sound, video and game controllers*, open your DAC → *Details* → *Hardware IDs*, and note the
   `VID_xxxx&PID_xxxx` values and the device name.
2. Open an *Adapter test report* under [New issue](../../issues/new/choose) with those values.

A DAC that reports `VID_3302&PID_20D2` and *USB Audio Pro* is very likely the same hardware and will be recognised.
A different ID may still use the same register protocol: the app would then need to be told about it, after a check
that it answers the same reads. The protocol is shared by other dongles too (the Kiwi Ears AD1, see below), which are
deliberately not driven by this app; [Contour](https://github.com/Chronosauros/contour) supports them on Android.

**[Compatibility with other DACs](docs/compatibility.md)** lists every device known to speak the same protocol (and
those on the same vendor ID that do not), their limits, and what the app would need to support them. It comes from
research done to check compatibility and to learn the adapter's origin and workings; all rights remain with the
respective sources, which are linked there and listed in [NOTICE.md](NOTICE.md).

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
- **Light and dark themes**, after the orange and the black edition of the adapter. The app follows Windows' app mode
  by default; choose from the sun/moon button in the title bar. The switch is immediate.
- **Languages**: English, French, German, Italian, Portuguese (Brazil), Spanish, Simplified Chinese, Japanese.
  Follows Windows by default. Change it from the globe button in the title bar, or start with `--lang=en|fr|de|it|pt|es|zh|ja`.
- **Demo mode** to try the app without the adapter: `HakugeiDesk.exe --demo`. An in-memory DAC answers the same
  registers; nothing is sent to any hardware.
- **Portable**: a single `.exe`, no installer, no admin rights, no extra driver.

## Set it once, use it anywhere

The adapter's form factor, a short USB-C plug with 3.5 mm and 4.4 mm outputs, is designed with smartphones in mind,
but it works just as well on a PC. Either way the EQ lives in the DAC: set it with Hakugei Desk and it travels with
the adapter, whether you keep listening on the PC or move to a phone.

- **Save first.** Changes are heard at once but stay in the DAC's working memory, which is cleared when it is
  unplugged. Only *Save to DAC* writes them to flash. The app warns you if you quit with unsaved changes.
- **Once saved, the EQ works everywhere**: phones, tablets, consoles, other PCs, with no app on them. The phone cannot
  change or erase it; it only plays through it. A saved EQ surviving an unplug was verified on this adapter, and
  Contour verified the same firmware on an Android phone (Kiwi Ears AD1).
- **The bands follow the sample rate the phone sends** (see [What we found](#what-we-found-in-this-dac)). Android and
  iOS normally send 48 kHz, like Windows by default, so the EQ sounds as set in the app. Apps that send each file at its
  own rate (bit-perfect or exclusive USB modes in UAPP, Tidal, Qobuz, Poweramp and similar) move the bands with it:
  about 8% lower at 44.1 kHz, twice as high at 96 kHz. For those, set the EQ in the app with Windows at the same rate
  (*Sound settings → USB Audio Pro → Format*), or avoid narrow, strong bands.
- **The global gain is saved too**, so a level set for sensitive IEMs on the PC is also what the phone gets.

## Download and run

1. Download `HakugeiDesk.exe` from the [Releases](../../releases) page.
2. Plug in the adapter and run the exe. Windows SmartScreen may warn because the exe is not code-signed:
   choose *More info → Run anyway*, or build it yourself from source.

Requirements: Windows 10 or 11, 64-bit. The app talks to the DAC through the standard Windows HID driver:
it does not need, install or change any driver.

### With Scoop

This repository is also a [Scoop](https://scoop.sh) bucket (available from the first release):

```powershell
scoop bucket add hakugei https://github.com/Max028/HakugeiDAC-DesktopAppPortable
scoop install hakugei-desk
```

It adds a *Hakugei Desk* Start menu shortcut, `scoop update hakugei-desk` gets new releases,
and settings are kept across updates.

## What we found in this DAC

The adapter came with no documentation and no software, so everything below was found by reading it over USB,
one read-only request at a time, before the first write. It is recorded here for anyone who wants to check it or
build on it.

- **The label and the firmware disagree.** The shell and the box say *ALC5686* (a Realtek USB audio codec), but the
  firmware answers the **KT Micro register protocol**, byte for byte like the Kiwi Ears AD1 (`3302:20E3`) documented by
  [Contour](https://github.com/Chronosauros/contour). The USB identity says *USB Audio Pro* by *TTGK Technology*, on
  vendor ID `3302`, the vendor ID of WalkPlay-made dongles. WalkPlay's own catalogue gives that product name to its
  **KT02H20** reference designs and files 54 KT02H20 dongles under `3302`, the AD1 among them, so the chip is most
  likely a KT02H20 rather than an ALC5686: the adapter looks like a WalkPlay design sold under the HAKUGEI brand, with
  *ALC5686* as its commercial model name. USB alone cannot prove it; what matters for the app is that the protocol is
  the KT one. Details in [Compatibility with other DACs](docs/compatibility.md#what-the-hakugei-adapter-really-is).
- **The control channel hides in a media-key collection.** Windows lists the HID interface as a plain "consumer
  control device" (volume and play keys, report 1). Inside the same collection, on the vendor usage page `0xFF01`, are
  two 10-byte channels: report `0x4B`, the register protocol, and report `0x54`, which on related firmware unlocks the
  bootloader. The app uses only `0x4B` and never sends `0x54`. There are no feature reports, and the DAC never speaks
  unless asked.
- **A write is acknowledged with the value 3**, not with an echo of the value written, so the app reads every
  register back after writing it. In the EQ switch register only byte 0 is the setting (2 off, 3 on); bytes 1–3 are status.
- **Factory state**: EQ off, five flat peaks at register frequencies 1, 2, 5, 8 and 10 kHz (played at 2, 4, 10, 16 and 20 kHz
  with a 48 kHz stream) with Q 0.707, global gain step 13
  (0 dB): identical to the AD1. The firmware register reads `1.0.`, cut at four bytes.
- **The bands move with the sample rate.** The DSP designs its filters for 24 kHz and runs them at the stream rate, so
  at 48 kHz the factory "1 kHz" band plays at 2 kHz, and at 96 kHz at 4 kHz. The app reads the format Windows uses for
  the adapter (*Sound settings → USB Audio Pro → Format*) and shows the frequencies for that rate; an app that plays in
  exclusive mode at another rate hears the bands shifted by the same ratio.
- **Working memory and flash are separate.** Writes are heard at once but are lost when the DAC is unplugged. SAVE
  stores them in flash; the DAC then restarts and leaves USB for about a second (Windows logs it as a surprise removal),
  and comes back with what was saved. Flash cannot be read directly, so when the app starts it cannot tell whether
  the working memory was saved. It says so instead of claiming everything is saved, and the Save button is always available.
- **Verified on the unit**: reads; EQ switch and band writes with read-back; two saves (EQ on, then off), each with
  the reconnection and a matching read-back; a saved EQ still there after a physical unplug; and the unit put back to
  its factory state and saved; low and high shelf types (codes 3 and 4) and a global gain step written and read
  back. How shelves and gain steps sound (their limits and the 1.5 dB step) was measured by Contour on the AD1.

### Compared with the other two DAC apps

Hakugei Desk is the third app in a series with [Leteciel Desk](https://github.com/Max028/LetecielDAC-DesktopAppPortable)
and [Tanchjim Desk](https://github.com/Max028/TanchjimDAC-DesktopAppPortable). The three DACs look alike from Windows
(a USB audio device with a HID control interface), but inside they are very different.

| | Leteciel Desk | Tanchjim Desk | Hakugei Desk |
| :--- | :--- | :--- | :--- |
| DAC | LETECIEL Magivant (Magic Flute untested) | TANCHJIM LUNA AT (LUNA, SPACE untested) | HAKUGEI USB-C adapter |
| Chip | Comtrue CT7601 + Cirrus Logic CS43198 | Comtrue | KT Micro register firmware (sold as ALC5686) |
| Vendor ID | `2FC6` | `2FC6` | `3302` |
| Official software | App and Windows USB Audio driver | Phone app and Windows app | None, not even a website |
| Where the protocol came from | [Magivant-Dac-App](https://github.com/RapliVx/Magivant-Dac-App), checked against the official app | [tanchjim-web](https://github.com/IHaBiS02/tanchjim-web) and the official app | Contour's AD1 notes, then our own reads |
| Command format | 7 bytes `C1 A7 cmd v1 v2 v3 checksum` | 7 bytes `C1 A5 cmd p1 p2 00 00` | 10 bytes: register, operation, 32-bit value |
| Replies | `A1 A7 …` with `HidD_GetInputReport` | `A1 A5 …` with `HidD_GetInputReport` | Input report `0x4B` echoing register and operation |
| What it controls | Volume, gain, filters, balance, LED | Volume, gain, filters, DAC mode, DRE, balance, LED | 5-band parametric EQ, EQ switch, analog gain |
| Volume in the DAC | Yes, with a volume limit | Yes, with a volume limit | No (Windows volume) |
| Writes to flash | LED only | Never | EQ, on Save, verified after the reconnection |
| Reconnects after a write | No | No | Yes, about a second after Save |
| Theme | Dark (night sky) | Light (official app style) | Light and dark, follows Windows |
| Tray, start with Windows, hotkeys | Yes | Yes | No: the EQ lives in the DAC, nothing needs to run |
| Presets | Yes, JSON import and export | No | No: the DAC keeps one EQ |

## Privacy

- No network access, no telemetry, no accounts, no update checks.
- The app's two settings, language and theme, are stored in a `HakugeiData` folder next to the exe
  (or in `%LOCALAPPDATA%\HakugeiDesk` if that folder is not writable). Delete it to reset the app. The EQ itself lives in the DAC.
- The app reads the adapter's playback format and Windows' light/dark mode from the registry, and reads and writes
  only the DAC's vendor HID interface. It does not touch audio streams.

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
git clone https://github.com/Max028/HakugeiDAC-DesktopAppPortable.git hakugei-desk
cd hakugei-desk
dotnet publish HakugeiDesk -c Release -o dist
```

The result is a self-contained single file, `dist/HakugeiDesk.exe`.

Release builds are made by [GitHub Actions](.github/workflows/build.yml), not on a personal PC:
pushing a tag such as `v1.2.0` builds the exe from that tag's source, sets its version from the tag
and publishes a Release with the exe and its SHA-256. Tags with a suffix (`v1.3.0-beta.1`) become pre-releases.
Every push to `main` is also built, and the exe is kept as a downloadable artifact of the run.

The icon is rendered from `art/hakugei-logo.svg` by `art/make-icon.ps1`.
Translations live in `HakugeiDesk/L.cs`: each text lists all eight languages side by side.
Only Italian and English have been reviewed by a native speaker so far; corrections to the others are welcome.

## Work on it yourself

Anyone can take a copy of this project and test or change it on their own PC, with an AI assistant or by hand.

**With [Claude Code](https://claude.com/claude-code)** (or any other coding assistant): clone the repo and start it in the folder.

```bash
git clone https://github.com/Max028/HakugeiDAC-DesktopAppPortable.git hakugei-desk
cd hakugei-desk
claude
```

Then ask in plain words, for example *"build the app and start it in demo mode"* or *"explain how a band is written to the DAC"*.
In the browser you can also fork the repo and open your fork at [claude.ai/code](https://claude.ai/code):
reading and editing work there, but building and running a WPF app needs Windows, so test your changes locally.

**By hand**: open the folder in Visual Studio 2022, Rider or VS Code with the C# Dev Kit, then

```bash
dotnet run --project HakugeiDesk -- --demo
```

`--demo` shows the app without the adapter plugged in; anything that talks to the DAC has to be tested on a real one.

To share a change, push it to your fork and open a pull request.

## Contributing

Help is welcome, especially in two areas. Each has its own form under [New issue](../../issues/new/choose):

- **Owners of the adapter or of another HAKUGEI DAC**: an *Adapter test report* from another unit, edition, firmware
  or model tells us whether they all speak the same protocol. You can preview the app with `--demo`.
- **Native speakers**: only Italian and English have been reviewed. Use *Translation fix*, or open a pull request on `HakugeiDesk/L.cs`.

For anything else, open a *Bug report* or a pull request.

## How it works

The adapter exposes a HID interface (MI_02) next to the audio one. Output report `0x4B` carries 10 bytes: register,
three zero bytes, operation (`0x52` read, `0x57` write, `0x53` save), a zero byte and a 32-bit little-endian value.
Input report `0x4B` answers with the same header; a write is acknowledged with the value 3.

| Register | Content |
| :--- | :--- |
| `0x04` | Firmware text (`1.0.`) |
| `0x24` | EQ switch: 2 off, 3 on (byte 0; bytes 1–3 are status) |
| `0x26 + 2n` | Band n: gain (int16, tenths of dB), register frequency (uint16, Hz at 24 kHz) |
| `0x27 + 2n` | Band n: Q (uint16, thousandths), type (0 peak, 3 low shelf, 4 high shelf), reserved byte |
| `0x3B` | Global gain step 1–15 (13 = 0 dB) |

See `HakugeiDesk/Dac/KtProtocol.cs` and `HidDacTransport.cs`.

The **[Developer guide](docs/developer-guide.md)** explains the layers, what each file owns, the rules the code
follows, and the steps to add a device. The device side has no UI code and can be reused on its own.

## Other apps in the series

Portable, unofficial Windows apps for other USB DACs, built on the same structure:

- [Leteciel Desk](https://github.com/Max028/LetecielDAC-DesktopAppPortable): LETECIEL Magivant and Magic Flute
  (volume, gain, filters, balance, LED, presets).
- [Tanchjim Desk](https://github.com/Max028/TanchjimDAC-DesktopAppPortable): TANCHJIM LUNA AT, LUNA and SPACE
  (volume, gain, filters, DAC mode, DRE, balance).

## Artwork

The illustrations in the app are **freely inspired by the character printed on the two editions of the adapter**
(orange and black). They are not the original artwork: no digital copy of it is published, so new scenes were
generated with Google Gemini, a park with a café for the light theme and a neon alley at night for the dark one.
The icon is the HAKUGEI logo. See [NOTICE.md](NOTICE.md) for their terms.

## Credits

- [Contour](https://github.com/Chronosauros/contour) by **Chronosauros** documented the KT Micro register protocol and
  measured its limits on the Kiwi Ears AD1. Hakugei Desk is a separate implementation in C#/WPF for Windows
  (see [NOTICE.md](NOTICE.md)).
- Built on the same structure as [Leteciel Desk](https://github.com/Max028/LetecielDAC-DesktopAppPortable) and
  [Tanchjim Desk](https://github.com/Max028/TanchjimDAC-DesktopAppPortable).
- Designed and written with [Claude Code](https://claude.com/claude-code) (Anthropic's Claude Opus 5.5),
  directed and tested on real hardware by **Max028**.

## License

Source code: [MIT](LICENSE), © 2026 Max028 and contributors. The icon (HAKUGEI logo) and the illustrations are
excluded, see [NOTICE.md](NOTICE.md).

Not affiliated with or endorsed by HAKUGEI. All trademarks belong to their respective owners.
