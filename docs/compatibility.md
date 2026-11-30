# Compatibility with other DACs

Hakugei Desk drives one device today: the HAKUGEI ALC5686 ANC-DAC adapter (`3302:20D2`, *USB Audio Pro*). This page
records everything found about other USB DACs that speak the same control protocol, or look as if they might: which
devices, which chips, how their firmware differs, which other projects drive them, and what this app would need to
support them. It is meant both for extending this app and for developers who want to build on the same work.

For how the code is organised and where a new device would plug in, see [Developer guide](developer-guide.md).

Research done on 29–30 November 2026. Everything below cites its source; anything not confirmed is marked as such.

> **About this research.** The sources below were consulted only to check compatibility, and to learn where the
> HAKUGEI adapter comes from and how it works. They were read, not copied: Hakugei Desk contains no code or data from
> them, and the device lists here are summaries with links back. All rights remain with the respective authors,
> projects and companies, under their own licences. Product names, brands and trademarks belong to their owners.

## Summary

- The HAKUGEI adapter is almost certainly a **WalkPlay reference design built on the KT Micro KT02H20**, sold with an
  *ALC5686* label. WalkPlay's own catalogue (as shipped in dongleCTRL) gives the product name *USB Audio Pro* to
  KT02H20 designs (`3302:201E`, `3302:2056`), and files **54 KT02H20 dongles** under vendor ID `3302`, all in the same
  5-band "scheme 17" as the HAKUGEI. The HAKUGEI's own product ID `0x20D2` appears in no catalogue.
- **The KT Micro register protocol** (HID report `0x4B`, 10 data bytes, read `0x52`, write `0x57`, save `0x53`) is
  shared by four chip lines: KT02H20 and KT0211L (5 bands at `0x26`), KT0231H (6 bands at `0x35`) and KT0210
  (TANCHJIM Bunny). The register map, type codes, write acknowledgement and EQ switch differ between them, and even
  between firmware variants of the same chip.
- **Vendor ID `3302` is not one protocol.** It covers about 600 WalkPlay-made products; most use WalkPlay's own "CB"
  protocol, a few use other KT Micro chips. The two other HAKUGEI DACs that are catalogued are CB devices.
- About a dozen open-source projects already drive these dongles on other platforms. None of them knew the HAKUGEI.

## Sources

Read on 29–30 November 2026. "Verbatim" means the file was read in full; "partial" means only part of it, the
rest being unchecked.

| Source | Kind | What it gives | Version read |
| :--- | :--- | :--- | :--- |
| [Contour](https://github.com/Chronosauros/contour) (Apache 2.0) | Android app | Device records with USB identity, register layout, limits and hardware measurements | Release 1.8.4 (29 Nov 2026): README and device list; records read from commit `5674bbe` |
| [devicePEQ](https://github.com/jeromeof/devicePEQ) (0BSD) | Web library | Device tables for KT Micro and WalkPlay handlers | `devicePEQ/usbDeviceConfig.js` on `master` (partial) and at commit `0617f382` (verbatim). The KT handler file was unreachable |
| [dongleCTRL](https://github.com/suprcharg3d/dongleCTRL) (GPL-3.0, fork of [Lukecinate/dongleCTRL](https://github.com/Lukecinate/dongleCTRL)) | Android app | A 626-entry device catalogue taken from WalkPlay's tables (`app/src/main/assets/dac_catalog.json`), with protocol family per product ID | Catalogue at commit `f2c5063d` (verbatim); driver sources not read |
| [FreeDSP-Studio](https://github.com/EffectiveEquivalent/FreeDSP-Studio) | Desktop app (Rust) | KT Micro profiles per product ID or name (`tools/app/src/dsp_kt.rs`), WalkPlay scheme table | `main`, `dsp_kt.rs` verbatim; the WalkPlay catalogue file `dsp2.rs` was unreachable |
| [Trivium](https://github.com/Speed17x/Trivium) (formerly AutoQ, GPL-2.0) | Desktop app | KT Micro frame and register summary, hardware matrix | `docs/HARDWARE_MATRIX.md`, `docs/USB_HID_PROTOCOL.md` |
| [ktmicro-tools](https://github.com/gxcreator/ktmicro-tools) | Python tools | Full KT02H20 register map, from the vendor's `KT_USB_APP.exe` | `KT_USB_PROTOCOL.md`, `ktmicro.py`, `kt02h20.py` |
| [kt02h20-control](https://github.com/gxcreator/kt02h20-control) and its fork [kt0231h](https://github.com/eyad-elghareeb/kt0231h) | Web apps | KT02H20, KT0211L, KT0231H and KT0210 support matrix, hardware notes | `PROTOCOL.md`, `CHIPS.md` of the fork; `app.js` partial |
| [qkz_eq](https://github.com/alfnsnff/qkz_eq) | Desktop app (Rust) | QKZ TC MAX: protocol, registers, save behaviour | `docs/PROTOCOL.md`, `docs/REGISTERS.md`, `src/device.rs` |
| [arc-peq](https://github.com/bharatnanda/arc-peq) | Desktop app (Python) | Audiocular Arc (`3302:20E9`): protocol and limits | README, `arcpeq/core.py` |
| [bunny-eq](https://github.com/devilarch/bunny-eq), [BunnyDSPLinux](https://github.com/onbot7/BunnyDSPLinux) | CLI / web, Linux driver | TANCHJIM Bunny DSP (KT0210) | READMEs only (source files unreachable) |
| [ZhuAudio Z2 tuner](https://github.com/kirby-eraser/ZhuAudio-zhulinniao-z2-tuner) | Desktop app | Zhulinniao Z2 (KT Micro, 6 bands) | README only (`protocol.py` unreachable) |
| [KT Micro product table](https://www.ktmicro.com/?usb_73%2F=) | Chip vendor | Every USB audio codec with its specifications | Page as of 30 Nov 2026 |
| [TINHIFI DAC Custom EQ](https://tinhifi.com/pages/eq) | Brand page | How the vendor tool (`KT_USB_APP.exe`, `KT_BOOT_TOOL`) writes EQ into a KT02H20 | Page as of 30 Nov 2026 |
| [the-sz USB ID database](https://the-sz.com/products/usbid/index.php?v=0x3302) | ID database | Owners of vendor ID `3302` | Page as of 30 Nov 2026 |
| Our own reads of the HAKUGEI | Hardware | Identity, HID layout, every register the app uses, SAVE behaviour | Firmware 1.0, November 2026 |

Not readable: the web apps [Kiwi Ears Equalizer](https://equalizer.kiwiears.com/) and
[Crinacle's EQ Tool](https://eq.hangout.audio/) (JavaScript only, no device list without running them).

## What the HAKUGEI adapter really is

| Evidence | Points to |
| :--- | :--- |
| USB product name *USB Audio Pro*, manufacturer *TTGK Technology*, vendor ID `3302` | WalkPlay: `3302` is the vendor ID of WalkPlay-made dongles, TTGK is one of its brands ([the-sz](https://the-sz.com/products/usbid/index.php?v=0x3302)), and WalkPlay's catalogue names two KT02H20 designs *USB Audio Pro* (`3302:201E`) and *USB Audio Pro AUX* (`3302:2056`) (dongleCTRL) |
| Register protocol, layout and factory state identical to the Kiwi Ears AD1 (`3302:20E3`), which WalkPlay's catalogue lists as KT02H20 | KT02H20 firmware |
| 32-bit / 384 kHz on the box | KT02H20 supports 384 kHz ([KT Micro](https://www.ktmicro.com/?usb_73%2F=)); it does not rule out the ALC5686, which also does |
| Product ID `0x20D2` is in no catalogue, but sits next to 36 KT02H20 IDs in `0x2010`–`0x20FF` | A newer WalkPlay KT02H20 design |

Conclusion: the KT02H20 is the likely chip, but USB alone cannot prove it. Only opening the shell would. What
matters for the app is the protocol, which is the KT02H20 one.

The most plausible reading is a **white-label product**: HAKUGEI, mainly a cable brand, sells a dongle designed and
built by WalkPlay (the USB identity still says *TTGK Technology* and *USB Audio Pro*, WalkPlay's own names), and
*ALC5686* is HAKUGEI's commercial model name rather than a statement about the silicon inside. The same pattern shows
across WalkPlay's catalogue, where dozens of brands ship the same reference designs under their own names. It is
also possible that an earlier batch really used a Realtek ALC5686 and the name stayed; nothing available can settle it.

## The KT Micro register protocol and its variants

Common to all: HID report `0x4B`, 10 data bytes `[register, 0, 0, 0, operation, 0, v0, v1, v2, v3]`, value little
endian; read `0x52`, write `0x57`, save `0x53`. A save restarts the dongle, which leaves USB for about 0.2–3 s
depending on the model.

| Chip | EQ switch | Bands | Band registers | Type codes | Write ack | Global gain | Notes |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| **KT02H20** (HAKUGEI, AD1, JM12) | `0x24`: 2 off, 3 on | 5 | `0x26 + 2n` (gain/freq), `0x27 + 2n` (Q/type) | 0 peak, 3 low shelf, 4 high shelf (1 LPF, 2 HPF in the vendor map) | 3 | `0x3B`, steps 1–15, 13 = 0 dB | Also an ADC (mic) EQ at `0x18`/`0x1A`–`0x23`; digital gain `0x66` (ktmicro-tools) |
| **KT0211L** (Allegro Mini, QKZ TC MAX, Tangzu Wan'er 2 DSP) | `0x24` | 5 | `0x26 + 2n` | as KT02H20 | 3 | `0x3B` | Shares `31B2:0111` with the JM12; told apart by product name (kt0231h) |
| **KT0231H** (SADES, Tangzu, TINHIFI HUO, …) | `0x34` = 1 | 6 | `0x35`–`0x40`; ADC bank `0x41`–`0x4D` | as KT02H20 | **`0x4F`** | Unknown | **Never send `0x43`**: it stalls the HID pipe. Save not verified (kt0231h) |
| **KT0210** (TANCHJIM Bunny DSP, `31B2:1112`) | `0x24` (BunnyDSPLinux) | 5 (bunny-eq) or 8 (BunnyDSPLinux) | `0x26 + 2n` | **Disputed**: 1 LS, 2 PK, 3 HS (bunny-eq) vs 0 PK, 3 LS, 4 HS (BunnyDSPLinux) | 3 | — | Mic gain `0x65` |
| **KT1132L / KT3016L** (Kiwi Ears Chorus, S-Link) | — | 5 | Out-of-order pairs from `0x35` (Q of band 4 at `0x3F`) | as KT02H20 | — | — | devicePEQ and FreeDSP only, not verified |
| **Zhulinniao Z2** (`F122:F113`, chip not named) | `0x34` | 6 | `0x35`–`0x40`, second bank `0x42`–`0x4D` | as KT02H20 | — | `0x66`, integer dB | Like the KT0231H layout; `0x43` called CLEAR (factory reset) |

Firmware variants on the same chip:

- **Audiocular Arc** (`3302:20E9`, not in any catalogue): same frames and band registers as the HAKUGEI, but type
  codes 8 peak, 11 low shelf, 12 high shelf, an apply sequence (`0x02` = `0x65`, the ten band writes, `0x24` = 1,
  `0x02` = `0x65`), save sent on register `0x26` with band 1's bytes, output level at `0x3B` limited to steps 9–15
  (arc-peq). A dongle in the HAKUGEI's own ID range can still need different writes.

Points where sources disagree:

- **Frequency.** Contour and qkz_eq measured that the DSP designs for 24 kHz, so a register plays at twice its value at
  48 kHz; ktmicro-tools, kt02h20-control and the Z2 tuner write the frequency as plain Hz. This app follows the
  measurement (`KtProtocol.DesignRateHz`).
- **Command `0x43`.** A connection handshake (ktmicro-tools, kt0231h) or a flash clear, i.e. factory reset (qkz_eq,
  Z2 tuner, Contour). It stalls the KT0231H. Never send it.
- **Register `0x66`.** A digital DAC gain in 0.5 dB steps per channel (ktmicro-tools), a preamp with no audible effect
  (Contour's JM12 notes), or a gain whose defaults do not fit that scale (qkz_eq). This app never writes it.

## Devices by family

### KT02H20, 5 bands: the HAKUGEI's family

From WalkPlay's catalogue in dongleCTRL (scheme 17 for `3302`), plus devices matched by name in Contour, devicePEQ
and FreeDSP-Studio. **Verified** means a project reports writes on that device; the rest are catalogued only.

| USB ID | Brand and model | Verified on hardware |
| :--- | :--- | :--- |
| `3302:20D2` | **HAKUGEI ALC5686 ANC-DAC** (*USB Audio Pro*) | **Yes, this app** |
| `3302:20E3` | Kiwi Ears AD1 | Yes, Contour |
| `31B2:0111` | JCally JM12 (*KT02H20 HIFI Audio*) | Yes, Contour; ktmicro-tools from captures |
| `3302:201E` | Walk Play *USB Audio Pro* | — |
| `3302:2056` | Walk Play *USB Audio Pro AUX* | — |
| `3302:2010` | AZLA SMART DAC | — |
| `3302:2011` | Audiocular Beast | — |
| `3302:201D` | Walk Play Note | — |
| `3302:2030` | Celest CD-3 | — |
| `3302:2036` | Stealthbite DAC | — |
| `3302:2038` | EUiU EI-01 | — |
| `3302:203A` | 千耳 白羽 | — |
| `3302:203B` | OTA | — |
| `3302:203E` | Walk Play DAT4205HM+P-TT | — |
| `3302:2040` | ROUYUN RY-01 | — |
| `3302:2043` | MUSE HiFi U3 | — |
| `3302:2044`, `205C`, `205D` | VAYAELF VY-C-MIC01, 02, 03 | — |
| `3302:2048`, `2049` | Tipsy Turbo 5 (UAC 2.0, UAC 1.0) | — |
| `3302:204B` | Audiocular Phoenix | — |
| `3302:2054` | Audiocular Castor Pro | — |
| `3302:2055` | Audiocular EDX Pro | — |
| `3302:205A` | Newmine XWB01-silver | — |
| `3302:205E` | HIORNSSUR RY-01-silver | — |
| `3302:2061`, `20E7` | Walk Play *USB Audio* | — |
| `3302:2062` | Walk Play THREE STARS Earphones | — |
| `3302:20E1` | SIMGOT DEW0S | — |
| `3302:20E2` | WalkPlay OG10 | — |
| `3302:20E5` | WalkPlay KT02H20P+OPA | — |
| `3302:20E8` | HXBO HDK224-1 | — |
| `3302:20EA` | Audiocular C18 | — |
| `3302:20EC` | BQEYZ C30 | — |
| `3302:20EE` | Walk Play KT02H20P with EQ | — |
| `3302:20EF` | Audiocular | — |
| `3302:20FF` | Walk Play DAT420PHM-TT-KEY | — |
| `3302:2DC1` | Walk Play KT02H20P USB Audio | — |
| `31B2:2057` | Walk Play *USB Audio* | — |
| `3302:20E9` | Audiocular Arc (**different firmware**, see above) | Yes, arc-peq (firmware 1.0.1) |

dongleCTRL also files these KT Micro DSP dongles as KT02H20, matched by product name (Contour, devicePEQ and FreeDSP
list several of them on `31B2`): TANCHJIM ONE DSP, TANYA DSP, ZERO DSP, ZERO ULTIMA DSP, BUNNY DSP, DSP S, EA FORCE,
FOLA, FISSION DSP, FISSION Rational HiFi Edition, ORIGIN AT; Moondrop JIU, CHU2 DSP, CDSP, Old Fashioned.

### KT0211L, 5 bands

| USB ID | Device | Verified on hardware |
| :--- | :--- | :--- |
| `31B2:0111` | Kiwi Ears Allegro Mini (*Kiwi Ears-Allegro Mini*) | Yes, Contour (peak only) |
| `31B2:0111` | QKZ TC MAX (*CDS.KT USB Audio*) | Yes, qkz_eq |
| `31B2:0111` | Tangzu Wan'er 2 DSP | Owner report (kt0231h) |
| `31B2:0113` | Moondrop CHU II DSP | Yes, Contour 1.8.4 (28 Nov 2026); devicePEQ files `0x0113` as "Kiwi Ears KT_0211L" |
| — | Kiwi Ears Allegro PRO | Catalogued only (devicePEQ, FreeDSP) |

### KT0231H, 6 bands: different register map

From WalkPlay's catalogue (scheme 19), plus kt0231h:

`3302:231E` PLEXTONE-AKM, `231F` PLEXTONE Audio, `2320` iKF USB-C Audio, `2321` Walk Play KT0231HP, `2323` CANYON QD03,
`2326` EWEADN VX07, `232B`/`232C` SADES 611/612, `232D`/`233C` Tangzu HE-ZBSM, `2334` Walk Play KT0231HP+MAX97220,
`233A` Cloue ESFP, `233D` TINHIFI HUO, `2342` EPOMAKER Strike, `234A` KT0231HP, `23E2` TBD, `23EE` Walk Play KT0231HP
DSP; `373B:129F` ATK Horizon; `31B2:1132` KT0231H reference (verified on hardware by kt0231h).

### KT1213, 15 bands: another protocol

Report `0x57` instead of `0x4B` (dongleCTRL): `3302:11D3` Walk Play MT2000, `123D` EPZ P50 Pro, `C21C` EPZ GM55,
`2A03` JKY MT2000, `2101`, `2A01`, `2A02`; `5AC1:2101`–`2103` EPZ G10 Pro, TP13, Advantage.

### Other HAKUGEI and TTGK products

WalkPlay's catalogue lists two more HAKUGEI DACs, both on WalkPlay's **CB protocol** (8 bands), not the KT one:

| USB ID | Model | Protocol |
| :--- | :--- | :--- |
| `3302:43CF` | Hakugei-DACpro | CB, scheme 16 |
| `3302:C20A` | HAKUGEI DSP.H.268 | CB, scheme 11 |

TTGK-branded entries (`12E9` DAT4122UA-TT, `4370`, `39C1` ES9039, `3DB6` CB1300D, `B201`, `433A`) are CB devices too.
Retailers also sell HAKUGEI Lightning DACs (*C100*), which a PC cannot drive.

## Devices on vendor ID `3302` with another protocol

About 370 of the 626 catalogue entries are WalkPlay **CB** devices (report `0x4B` but 63-byte frames, biquad
coefficients, commit), 356 of them on `3302`, plus about 20 CB1300D and 2 CB1100AU. Among those that other apps verified:

| Device | USB identity | Verified by |
| :--- | :--- | :--- |
| CrinEar Protocol Max | `3302:43CC` | Contour, FreeDSP |
| CrinEar Protocol Micro | `3302:C20F` | Contour |
| TANCHJIM SPACE II | `3302:4381` | Contour |
| TRN Black Pearl | `3302:43E8` | Contour |
| EPZ TP65 | `3302:4325` | Contour (community tester) |
| Moondrop Echo-A | `3302:12C5` (*TTGK Technology*) | Contour, records only |

Sharing the report ID `0x4B` does not make them compatible: the frames are completely different.

## Other projects that drive these dongles

| Project | Platform | KT Micro support | Notes |
| :--- | :--- | :--- | :--- |
| [Contour](https://github.com/Chronosauros/contour) | Android | AD1, JM12, Allegro Mini, CHU II DSP (verified) | Measured limits, the most rigorous source |
| [dongleCTRL](https://github.com/suprcharg3d/dongleCTRL) | Android | KT02H20, KT0231H, KT1213 by catalogue | Widest catalogue; most entries untested |
| [devicePEQ](https://github.com/jeromeof/devicePEQ) | Web (Chrome, Edge) | KT Micro handler, devices by name and ID | Used by several web EQ sites |
| [FreeDSP-Studio](https://github.com/EffectiveEquivalent/FreeDSP-Studio) | Desktop | KT Micro profiles (not checked on hardware) | Also WalkPlay and Moondrop |
| [Trivium](https://github.com/Speed17x/Trivium) | Desktop | KT Micro 5-band | Verified on Moondrop CHU II DSP |
| [qkz_eq](https://github.com/alfnsnff/qkz_eq) | Desktop | QKZ TC MAX (verified) | |
| [ktmicro-tools](https://github.com/gxcreator/ktmicro-tools) | Linux, Python | KT02H20, full register map | From the vendor tool |
| [kt02h20-control](https://github.com/gxcreator/kt02h20-control), [kt0231h](https://github.com/eyad-elghareeb/kt0231h) | Web | KT02H20, KT0211L, KT0231H, KT0210 | Hardware notes per chip |
| [arc-peq](https://github.com/bharatnanda/arc-peq) | Desktop | Audiocular Arc (verified) | Variant firmware |
| [bunny-eq](https://github.com/devilarch/bunny-eq), [BunnyDSPLinux](https://github.com/onbot7/BunnyDSPLinux) | CLI, web, Linux | TANCHJIM Bunny DSP | Disagree on type codes |
| [ZhuAudio Z2 tuner](https://github.com/kirby-eraser/ZhuAudio-zhulinniao-z2-tuner) | Windows | Zhulinniao Z2 (verified) | 6-band layout |
| KT Micro `KT_USB_APP.exe` | Windows | Vendor tool | Distributed by brands, e.g. [TINHIFI](https://tinhifi.com/pages/eq) |

Hakugei Desk is, as far as these sources show, the only one that knew the HAKUGEI adapter, and one of the few native
Windows apps for the KT02H20 family.

## What this app would need

Today the HAKUGEI's identity is fixed in the code: VID, PID, product name, limits and factory bands live in
`KtProtocol`, and `HidDacTransport.IsHakugei` checks them. Everything else is already generic: the transport, the
write-then-read-back rule, the SAVE and reconnection flow, the response graph and the band editor.

| Level | Devices | Work | Risk |
| :--- | :--- | :--- | :--- |
| **A. KT02H20 and KT0211L, same map** | The KT02H20 family above (AD1, JM12, the WalkPlay `3302:20xx` designs), Allegro Mini, QKZ TC MAX, CHU II DSP, TANCHJIM and Moondrop DSP dongles once checked | A model table (VID, PID, exact product name, limits, filter types, global gain, EQ switch status bytes, reconnection after SAVE, factory bands); a generic title and artwork for non-HAKUGEI models; refuse writes when the digital gain `0x66` is not zero, as Contour does | Low for the models verified elsewhere; the others need a read-only probe first (see the Audiocular Arc) |
| **B. KT0231H and other maps** | KT0231H family, Zhulinniao Z2, KT1132L/KT3016L | Per-model band registers and EQ switch, write ack `0x4F`, 6 bands in the UI, never `0x43` | Medium: few verified devices |
| **C. Variant firmware** | Audiocular Arc | Per-model type codes and apply/save sequence | Medium: one verified unit |
| **D. Other protocols** | WalkPlay CB (including the other HAKUGEI DACs), KT1213 | A new protocol module and transport | High without hardware |

### Rules to keep

- **Read before writing.** A new device starts read-only: identify it, read every register the app uses, compare
  with a known model. The HAKUGEI was probed this way, one read-only request at a time, before its first write.
  The Audiocular Arc shows why: a dongle in the same ID range uses other type codes.
- **Exact identity.** Match VID, PID *and* product name, plus the HID report sizes. Never select a device by vendor ID
  alone, since `3302` and `31B2` both cover several protocols, and `31B2:0111` covers at least four products.
- **Handshake.** Before using a device, read the EQ switch and require a known value, as the app does today.
- **Never send** the `0x54` report (a bootloader unlock on related firmware), `0x43` (a factory reset or a pipe
  stall, depending on the chip) or writes to `0x66`. `KtProtocol.Frame` refuses them, and new models should go
  through it too.
- **Experimental first.** A model added from someone else's notes should show its EQ but keep writes disabled until an
  owner confirms the reads with an *Adapter test report*.

## Recommendation

Hakugei Desk stays dedicated to the HAKUGEI adapter until an owner of another device asks for support. Level A is
then the natural first step, and the WalkPlay KT02H20 designs in `3302:2010`–`20FF` are the closest relatives: same
chip family, same scheme, the AD1 already confirmed register for register. Owners of the other dongles can already
use Contour, dongleCTRL or devicePEQ.
