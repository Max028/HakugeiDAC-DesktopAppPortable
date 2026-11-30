# Notices

## Independent project

Hakugei Desk is an independent, free and open-source project. It is **not affiliated with, endorsed by or
supported by HAKUGEI**, by TTGK Technology, by KT Micro or by the authors of any other app mentioned here.
"HAKUGEI" is a name and trademark of its owner and is used only to identify the hardware this app works with.

## Artwork

`HakugeiDesk/Assets/app.ico` is built from the HAKUGEI logo (`art/hakugei-logo.svg`, rendered by `art/make-icon.ps1`),
and the title bar draws the HAKUGEI wordmark (`art/hakugei-wordmark.svg`, the `Wordmark` geometry in `Theme.xaml`). They remain the property of HAKUGEI, are included only to
identify the hardware this app works with, and are **not** covered by this repository's license. Rights holders who
want them removed can open an issue and they will be taken down.

`HakugeiDesk/Assets/cover.jpg` and `cover-dark.jpg` (cropped from `art/hakugei-illustration.jpg` and
`art/hakugei-illustration-dark.jpg`) are new scenes generated with an AI image tool (Google Gemini), **freely
inspired by the character printed on the two editions of the adapter** (orange and black) and on the card that comes
with it. They are not the original artwork, of which no digital copy is published. Because the character design
comes from HAKUGEI's packaging, the images are included only to show which device is connected and are **not**
covered by this repository's license; the same removal terms apply.

## Prior work

The KT Micro register protocol and the limits this app uses (band ranges, shelf limits, the Global Gain steps, the
24 kHz design rate of the DSP, the reconnection after SAVE) were documented and measured by the
[Contour](https://github.com/Chronosauros/contour) project (Apache License 2.0) on the Kiwi Ears AD1, a dongle on the
same vendor ID whose firmware answered exactly like the HAKUGEI adapter. Hakugei Desk contains no code from that
project: it is a separate C#/WPF implementation for Windows, built on the same structure as Tanchjim Desk and
Leteciel Desk.

## Research sources

[docs/compatibility.md](docs/compatibility.md) summarises research done to check compatibility with other DACs and to
learn the origin and inner workings of the HAKUGEI adapter: open-source projects (Contour, devicePEQ, dongleCTRL,
FreeDSP-Studio, Trivium, ktmicro-tools, kt02h20-control, kt0231h, qkz_eq, arc-peq, bunny-eq, BunnyDSPLinux, the
ZhuAudio Z2 tuner), KT Micro's product pages, brand pages and public USB ID databases. They were consulted, not copied:
no code or data from them is included in the app. All rights remain with their respective authors and owners, under
their own licences; each is linked from that page.

## Runtime

The Windows release bundles the .NET runtime (MIT License, © .NET Foundation and Contributors),
as produced by a self-contained `dotnet publish`.
