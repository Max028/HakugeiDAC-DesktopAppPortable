# Notices

## Independent project

Hakugei Desk is an independent, free and open-source project. It is **not affiliated with, endorsed by or
supported by HAKUGEI**, by TTGK Technology, by KT Micro or by the authors of any other app mentioned here.
"HAKUGEI" is a name of its owner and is used only to identify the hardware this app works with.

## Artwork

The app icon and the drawing of the adapter in the window were made for this project and are covered by this
repository's license. No artwork from the manufacturer is included.

## Prior work

The KT Micro register protocol and the limits this app uses (band ranges, shelf limits, the Global Gain steps, the
24 kHz design rate of the DSP, the reconnection after SAVE) were documented and measured by the
[Contour](https://github.com/Chronosauros/contour) project (Apache License 2.0) on the Kiwi Ears AD1, a dongle on the
same vendor ID whose firmware answered exactly like the HAKUGEI adapter. Hakugei Desk contains no code from that
project: it is a separate C#/WPF implementation for Windows, built on the same structure as Tanchjim Desk and
Leteciel Desk.

## Runtime

The Windows release bundles the .NET runtime (MIT License, © .NET Foundation and Contributors),
as produced by a self-contained `dotnet publish`.
