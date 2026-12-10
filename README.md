# SolidCraft XP

> **SOLIDCRAFT XP. The best SolidCraft ever. Now in color.**
> Rounded blue title bars. A rolling green hill behind your part.
> A talking caliper who is very sure you're writing a letter.

![SolidCraft XP](docs/screenshots/splash.png)

SolidCraft XP is the sequel to SolidCraft 2000, written the way it would
have been written in 2002: Visual Basic .NET, MDI windows, XML files, and a
product key on a sticker. XP means eXtra Parts.

It is a joke, but it works. Sketch, extrude, revolve, drill holes, fillet,
chamfer, and unfold sheet metal. Professional adds Shell and Loft. Open your
98 and 2000 parts, change a dimension, and export a real STL or VRML mesh.

**SolidCraft XP is a parody.** It is not affiliated with, endorsed by, or a
replacement for SolidCraft. It shares no code with it. It is not affiliated
with Microsoft and uses none of its art, sounds, or code.

## Getting it

Download it from the [1.0 release](https://github.com/raykholo/solidcraft-xp/releases/tag/v1.0): a ZIP, Setup, a CD image, and SHA256SUMS. Unzip and run
SolidCraftXP.exe, or run Setup. The runtime is .NET Framework 4.x, despite
what the splash is checking.

![Professional sticker](docs/README-sticker/sticker.svg)

Professional key: **BQ2XP-FMTKY-RT3DC-PW7GX-9HV4J**.
Any 25 characters from BCDFGHJKMPQRTVWXY2346789 work, in five groups.
A key starting with H selects Home. Everything else selects Professional.
Activation sends nothing. Clicking OK is enough.

## New in XP

The shaded view has four modes and a Meadow background, modelled in
SolidCraft XP. See samples/Meadow.scxp. The hill in the window is drawn in
code; it is not a photograph.

![A shaded part on the Meadow](docs/screenshots/main.png)

Calvin can help build a bracket. He can also be hidden. He returns after a
restart, because he remembers how much he helped. Messenger has five local
contacts and a Nudge button that puts the window back where it found it.

![Calvin offers assistance](docs/screenshots/calvin-bracket.png)

Install Service Pack 2 for Fillet Firewall, Automatic Updates, and a scan of
your actual mesh. The crash dialog leaves your part alone, whichever button
you press. Nothing is sent. Real exceptions save AutoRecover before closing.

![Security Center](docs/screenshots/security-center.png)

Send To CD stages an STL and a part file. The writing wizard makes a real ISO
and empties the staging folder. No disc is burned. The release CD leaves room
for 647 MB of parts.

## Design a part

Press R for a rectangle, then E to extrude it. L rounds its edges. H drills
a hole. Change a feature by double-clicking it. Save writes .scxp XML;
Save As SolidCraft 2000 refuses features the older version cannot represent.

## What it can't do yet

Sketches are rectangles and circles. Shell hollows straight extrudes; loft
joins two parallel sketches. This is not a general boolean modeller. The
64-feature limit remains. Holes before Shell keep their original walls.
Media Center, Tablet PC, and LAN sharing are 1.1 roadmap items.

## Keys

| Key | Command |
|---|---|
| Ctrl+N / Ctrl+O / Ctrl+S | New / Open / Save |
| Ctrl+Z / Ctrl+Y | Undo / Redo |
| R / C | Rectangle / Circle |
| E / V / H / L / M | Extrude / Revolve / Hole / Fillet / Chamfer |
| I / F | Isometric / Fit |
| S | Shading |
| Arrows / + / - | Rotate / Zoom |
| 1–7 | Standard views |
| Enter / Del / F5 | Edit / Delete / Rebuild |
| F1 | Help and Support |

## Remote control

Start with /REMOTE to listen on 127.0.0.1:9898. There is no remote-any mode.
Commands are Latin-1 lines; replies end with a line containing a dot.
Use look, click, menu, key, type, how, and yes. XP adds balloon, calvin,
tray, rect, volume, features, shot, crash real, and gag.
The smoke driver writes shots/remote.log and screenshots. /FAST shortens
timers; /GAGS:ALL forces the gags. Nothing else uses the network.

## Source

src/Core contains the part model, XML and legacy readers, geometry, and
exporters. src/App contains the WinForms shell, immediate-mode OpenGL 1.1,
original art, and local theatre. There are no downloaded assets.
tools/mksetupart.py redraws Setup and this README's sticker.
tools/mkiso.py writes both ISO 9660 level 1 and Joliet directory trees.

## Building from source

Use the cached SDK and reference assemblies with tools/env.sh, then:

```
dotnet run --project tests/Core/SolidCraft.Core.Tests.vbproj
dotnet build src/App/SolidCraftXP.vbproj -p:TargetFramework=net48
```

The app runs on the target desktop, not Linux. CI compiles with the Framework
vbc.exe and response files. It runs the Python smoke and Setup drivers.
tools/ci/after-build.ps1 is the release hook after tools/ci/build.ps1.
Setup needs Inno Setup 5.6.1. Run python tools/mksetupart.py before ISCC.
python tools/test_mkiso.py reads the CD writer's output back independently.
Release publication requires owner review; a tag prepares a candidate.

## Licence

MIT. See LICENSE and NOTICE. SolidCraft 2000 and 98 code is ported with the
same licence. Setup is compiled with Inno Setup, which is distributed under
its own licence and is not part of this repository.

## Messenger on your network

Tools > Options > Messenger has one extra box: “Let SolidCraft XP computers
on my network find me”. It starts unchecked each session. Leave it that way
and Messenger remains a small gathering of imaginary colleagues.

Turn it on on both computers to see user and machine names beside the usual
contacts. Select a real contact and choose Send a part or Nudge. Parts travel
on your private network, on port 9899; no account or Internet service is used.
The other person chooses Accept or Decline. Accepted parts, at most 1 MB,
go into My Documents\SolidCraft XP\My Received Files, with an offer to open
them. Your firewall may ask first. It has also noticed you have colleagues.
## Editions

Product keys continue to select Home or Professional: a first group starting
with H selects Home; other valid keys select Professional. In 1.1, /MEDIA is
available in every edition. It opens Media Center full-screen, with My Parts,
Rotate and a Slideshow that orbits each part for ten seconds. Parts come from
the samples folder and My Documents/SolidCraft XP. Thumbnails use the shared
view’s off-screen GDI fallback. Use arrows and Enter, Backspace to go back,
and Esc to return to the desktop program without changing its document.

`/TABLET` adds Sketch > Ink and a docked Input Panel. Ink faces the XY
sketch plane; draw a closed rectangle or circle to create an ordinary sketch
marked `ink`. Other strokes offer a rectangle, No, or a slow handwriting lesson.
The lesson remembers nothing.

Dimension dialogs include their own writing pad. Select a dimension, then write
one digit at a time; the recognised digit replaces the selection or appends at
the caret. Keyboard input still supplies signs and decimal points. Templates
are our own pen paths, regenerated with `python3 tools/mkdigits.py`. Remote
`ink x,y;x,y;...` and `pad x,y;x,y;...` use the same recognisers. Run the
Windows smoke driver with `--tablet` to exercise both.
