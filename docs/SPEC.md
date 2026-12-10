# SolidCraft XP: specification

> **SolidCraft XP is a parody.** It is not affiliated with, endorsed by, or a
> replacement for SolidCraft, and it shares no code with it. It is not
> affiliated with Microsoft either, and uses none of its names, art, sounds or
> code.

SolidCraft XP is the third joke build, after SolidCraft 98 (VB6, wireframe) and
SolidCraft 2000 (VB6, grey-teal, fillets, blue screens). The rule is the same
as before: **a parody that really works**. It is written the way it would have
been written in 2001-2004, it opens the earlier parts, and every gag is a real
behaviour with a test.

> **SOLIDCRAFT XP. The best SolidCraft ever. Now in color.** Rounded blue
> title bars, a rolling green hill behind your part, and a talking caliper
> who is very sure you're writing a letter.

This document is the contract for the lanes that build it. Each section ends
with **acceptance checks**: what you do, and what must happen. A section is done
when its checks pass on CI.

Contents:
1. Ground rules (originality, privacy, period)
2. Technology and repository layout
3. Building and testing
4. Files: what it opens and writes
5. Modelling: the 2000 features, shell, loft
6. The window: theme, task pane, Design button, the shaded view
7. The gags
8. Editions
9. Setup, the CD, and the release
10. Remote control and the smoke test
11. Lanes
12. Decisions taken (the plan's open questions)

---

## 1. Ground rules

1. **Original everything.**
   - Every picture, icon, sound, and word is ours.
   - No third-party product marks used as our branding, or copied logos,
     wallpaper, sounds, or assistant characters. Factual host OS and toolchain
     names and the not-affiliated disclaimer are permitted.
   - "SolidCraft XP" is our product name; the XP in it means *eXtra Parts*.
     The About box says so.
   - Generic period words are fine: activation, Service Pack, Security
     Center, balloon tip, Media Center, and Tablet PC as edition names.
   - No copied art, not even as a reference image in the repo.
2. **Art is drawn in code or made by our tools.**
   - Icons, Calvin, the hill, the shield, and the logo are drawn with GDI+
     (`System.Drawing`) at run time.
   - Or they are generated into PNG/ICO/WAV by a script in `tools/` that is
     checked in next to its output, so anyone can regenerate them.
   - Sounds are synthesised by `tools/mksound.py` (sine/square tones,
     envelopes).
   - No art comes from the internet.
3. **Nothing leaves the PC.**
   - No sockets except the remote control on 127.0.0.1 (section 10), and only
     when started with `/REMOTE`.
   - No HTTP, no DNS, no telemetry. "Activate over the Internet", "Automatic
     Updates", "Send Report" and Messenger are all local theatre.
   - Test (`tests/NoNetworkTest`):
     - Starts the app with every gag forced on (`/GAGS:ALL /FAST`).
     - Drives each gag through the remote control.
     - On Windows CI, asserts that `netstat -ano` for the process shows no
       socket other than the 127.0.0.1 listener.
4. **Never blocks your work.** Every nag has a button that closes it, and the
   part is never lost. The crash dialog keeps the program running (7.8).
   Expired activation still lets you work (7.4).
5. **Period-correct code.** Section 2 lists the language and library subset,
   and `tools/vb2003check.py` enforces it on every build.
6. **Voice.**
   - Same as 2000's README: dry, plain English.
   - The joke is in what it does, not in exclamation marks.
   - Dialog text reads like a real 2002 dialog that has gone slightly too far.
   - Short sentences. No emoji anywhere.

## 2. Technology and repository layout

**Language:** Visual Basic .NET in the **2003 dialect** (VB 7.1) on the
**.NET Framework 1.1 class library**, WinForms.

**Compilers:**
- On Windows, the .NET Framework's own `vbc.exe`
  (`%WINDIR%\Microsoft.NET\Framework\v4.0.30319\vbc.exe`).
- On Linux, the .NET SDK's VB compiler (section 3).

**Runtime target:** the assembly targets .NET Framework 4.x (`net48`) so it
runs on a stock Windows 10/11. `SolidCraftXP.exe.config` lists
`<supportedRuntime version="v1.1.4322"/>` first anyway, then `v4.0`, as a
museum piece. Comments in the code may mention 1.1.

**The 2003 subset** (`tools/vb2003check.py` fails the build on any of these in
`src/`):
- **Syntax:**
  - No generics (`(Of`).
  - No `Using`, `IsNot`, `Continue`, `TryCast`, `Global.`, `Partial`,
    `Operator`, `Custom Event`.
  - No `My.`.
  - No unsigned types (`UInteger`, `ULong`, `UShort`, `SByte`).
  - No `?`/`Nullable`, no `If(`, no lambdas (`Function(`/`Sub(` as
    expressions), no `From {`, no LINQ, no `Async`/`Await`, no XML literals.
  - No string interpolation (`$"`), no `NameOf`, no `?.`.
  - No auto-properties (`Property X As`).
- **Libraries:**
  - No `System.Collections.Generic`, `System.Linq`,
    `System.Threading.Tasks`.
  - No `System.Windows.Forms.ToolStrip*`, `MenuStrip`, `StatusStrip`,
    `ContextMenuStrip`, `DataGridView`, `TableLayoutPanel`,
    `FlowLayoutPanel`, `BackgroundWorker`, `WebBrowser`, `SplitContainer`.
    Use `MainMenu`, `MenuItem`, `ContextMenu`, `ToolBar`, `StatusBar`,
    `Splitter`, `Panel`.
  - Collections are `ArrayList`, `Hashtable` and arrays.
- The checker strips comments and strings before matching.
- It also has its own test: `tools/test_vb2003check.py`. Each banned form is
  rejected, and the same words inside a comment or a string pass.

**OpenGL:** OpenGL 1.1 immediate mode (`glBegin`/`glEnd`, `glVertex3d`,
`glNormal3d`, fixed-function lighting) through our own P/Invoke wrapper
`src/App/Gl.vb` (`opengl32.dll`, `gdi32.dll`, `user32.dll`).
- No GL extensions, no shaders, no Tao/OpenTK.
- It must run on the GDI Generic software renderer (what a VM or CI runner
  has), so nothing past 1.1.

**Layout** (same shape as 2000):
```
src/Core/        SolidCraft.Core.dll: model, files, geometry, mesh, exporters. No WinForms, no GL.
src/App/         SolidCraftXP.exe: WinForms shell, theme, GL view, gags, remote control.
tests/Core/      SolidCraft.Core.Tests.exe: our own tiny test runner (section 3).
tests/NoNetworkTest, tests/fixtures/   expected volumes, golden files.
samples/         .scxp samples, plus copies of 2000's .sc2/.sc98 samples.
setup/           Inno Setup script and its wizard art.
tools/           vb2003check.py, mkart.py, mksound.py, mkiso.py, ci/ (build.ps1, smoke.py, setuptest.py).
docs/            SPEC.md (this), screenshots/.
```
`README.md`, `LICENSE` (MIT), `NOTICE`, `ROADMAP.md` at the top.

**Acceptance:**
- `python tools/vb2003check.py src` exits 0 on the tree and 1 on each
  fixture in `tools/vb2003check-fixtures/`.
- `tools/test_vb2003check.py` passes.

## 3. Building and testing

**Core on Linux:**
- Core and its tests build with the .NET SDK, VB, `TargetFramework`
  `net8.0` for the test run. The same sources also build as `net48` in the
  Windows build.
- Projects: `src/Core/SolidCraft.Core.vbproj` and
  `tests/Core/SolidCraft.Core.Tests.vbproj`. They are SDK-style project
  files, because that is the only way the open toolchain reads them.
  `tools/vbproj2003.txt` explains that a real 2003 `.vbproj` would have been
  XML too, just worse.

**Running Core's tests:**
`dotnet run --project tests/Core/SolidCraft.Core.Tests.vbproj`
- The runner is ours, period style: it finds every `Public Sub` marked
  `<Test()>` by reflection, runs it, and prints `.` or `F`.
- It ends with `Tests run: N, Failures: F, Time: S seconds` and exits
  non-zero on any failure, like NUnit 2.0 did.
- No NUnit package: no network at build time.

**Lanes build offline:**
- The toolchain is unpacked at `~/builds/xp-toolchain/dotnet`.
- The NuGet cache is pre-filled at `~/builds/xp-toolchain/nuget`, including
  `Microsoft.NETFramework.ReferenceAssemblies.net48`, so the WinForms app
  compiles on Linux too.
- `tools/env.sh` sets `DOTNET_ROOT`, `PATH`, `NUGET_PACKAGES`,
  `DOTNET_CLI_HOME`, `DOTNET_NOLOGO`, `DOTNET_CLI_TELEMETRY_OPTOUT=1`, and
  `RestoreSources` to the local cache.

**Compile-checking the app on Linux:**
`dotnet build src/App/SolidCraftXP.vbproj -p:TargetFramework=net48`
compiles against the reference assemblies. Running it needs Windows; CI does
that.

**Windows (CI, `.github/workflows/build.yml` on `windows-2022`):**
`tools/ci/build.ps1`:
1. Runs `vb2003check.py`.
2. Compiles Core and App with the Framework `vbc.exe` from `.rsp` files
   (`src/Core/core.rsp`, `src/App/app.rsp`), the way a 2003 command-line
   build would.
3. Runs the Core tests on net48.
4. Runs `tools/ci/smoke.py` (section 10) and keeps its screenshots as an
   artifact.
5. Builds Setup and runs `tools/ci/setuptest.py`.

A Linux job runs the Core tests with the SDK.

**Acceptance:**
- On a clean checkout, the Linux command above prints
  `Tests run: N, Failures: 0` with no network.
- CI is green on both jobs.

## 4. Files

### 4.1 SolidCraft 98 and 2000 parts (read)

These files are a VB6 `Put` of one record:
- packed, little-endian, no padding;
- `Integer` is 2 bytes, `Double` is 8 bytes;
- `String * N` is N bytes of Windows-1252, padded with spaces.

**Current record (versions 5, 6, and 7), file size 8648 bytes:**

| Offset | Field | Type |
|---|---|---|
| 0 | Magic | 4 chars: `SC98` (SolidCraft 98) or `SC2K` (2000) |
| 4 | Version | Integer: 3..7 for SC2K, 3..5 for SC98 |
| 6 | Title | String * 64 |
| 70 | Count | Integer (0..64) |
| 72 | Features(1..64) | 64 x TFeature, 134 bytes each |

**TFeature (134 bytes):**

| Field | Bytes |
|---|---|
| Kind | Integer, 2 |
| Name | String * 24 |
| X, Y, Z, P1, P2 | Double, 8 each |
| Ref | Integer, 2 |
| Suppressed | Integer, 2 |
| P3 | Double, 8 |
| Info | String * 32 |
| Reserved(1..3) | Double, 24 |

**Older records:**
- **Version 4:** the same record without `Info`, 102 bytes.
- **Version 3:** the record ends after `Suppressed`, 70 bytes.
- The total size is 72 + 64 x the record size.

**The authority** is SolidCraft 2000's `src/modModel.bas`, `src/modSheetMetal.bas`
and `src/modKernel.bas` (raykholo/solidcraft2000, MIT, same authors). Field
meanings per kind are listed there. The lanes get a copy of those files in
their lane folder.

**Kinds:**

| Kind | Meaning |
|---|---|
| 1 | rectangle sketch (P1 width, P2 height, P3 corner radius) |
| 2 | circle sketch (P1 radius) |
| 3 | extrude (P1 depth) |
| 4 | revolve (P1 angle) |
| 5 | hole (P1 diameter, P2 depth, 0 = through; P3 count; Reserved = bolt circle, spacing, angle) |
| 6 | fillet (P1 radius; Reserved(1..2) = chosen edges) |
| 7 | chamfer |
| 9 | foreign, shown greyed with `Info` |
| 20 | sheet metal base flange |
| 21 | sheet metal edge flange |
| 22 | sheet metal flat pattern |

**Messages:**
- Reading an `SC98` or `SC2K` part shows the upgrade dialog: "This part was
  made in SolidCraft 2000 (or 98, as the file says), and has been upgraded to SolidCraft XP. Save it to
  keep the new format. SolidCraft 2000 won't be able to open it again.
  (That's progress, again.)"
- Version above 7: "This file was saved by a newer version of SolidCraft."
- Version below 3: "Versions before 3 are not supported. They never were."
- Anything else: "'<path>' is not a SolidCraft XP part."

### 4.2 SolidCraft XP parts: `.scxp` (read and write)

It is 2002, so the new format is **XML**: UTF-8, with a BOM. It is written
with `System.Xml.XmlTextWriter`, indented 2 spaces, and read with
`XmlDocument`.

```xml
<?xml version="1.0" encoding="utf-8"?>
<!-- Saved by SolidCraft XP 1.0. XML: the format of the future. -->
<part xmlns="urn:solidcraft-xp:part:1" version="1" edition="Professional" title="Filleted Plate">
  <feature kind="1" name="Sketch1" x="-40" y="-25" z="0" p1="80" p2="50" p3="0" ref="0" suppressed="0" info="" r1="0" r2="0" r3="0"/>
  <feature kind="3" name="Extrude1" ... ref="1"/>
  <feature kind="30" name="Shell1" p1="2" ref="2"/>
</part>
```

**Format rules:**
- Numbers are written with `InvariantCulture` and the `R` format, so a value
  round-trips exactly.
- Unknown attributes and elements are kept and written back out unchanged,
  so a 1.1 file survives 1.0.
- Unknown kinds load as kind 9 (foreign) with `info` = "SolidCraft XP <n>
  feature", and save back as their original kind.
- The 64-feature limit stays ("someone once had 41 features").

**Save As SolidCraft 2000 part (`.sc2`):**
- Writes the version-6 or version-7 record by the same rule as 2000's
  `SaveVersion`.
- It fails with a dialog naming the first feature that does not fit: shell,
  loft, or ink.

### 4.3 Exports

- **STL:** binary. The 80-byte header text is
  `SolidCraft XP STL <title>`. Normals are computed per facet.
- **VRML 97** (`.wrl`, "for the Web"):
  - `#VRML V2.0 utf8` header, one `Shape` with `Appearance`/`Material`
    (the part's colour);
  - `IndexedFaceSet` with `coord`, `coordIndex` (`-1` terminated),
    `normal`, `normalPerVertex FALSE`, `solid TRUE`;
  - `Viewpoint` "Front" and `NavigationInfo { type "EXAMINE" }`;
  - a comment `# Best viewed with a VRML plug-in. Any VRML plug-in.`
- **Burn to CD:** section 7.7.

**Acceptance (Core tests):**
1. **Old parts load:**
   - The three 2000 samples (`Filleted Plate.sc2`, `Sheet Metal Tray.sc2`,
     `Mounting Plate.sc98`) load: Count, every Kind/Name/P1..P3/Ref equal to
     `tests/fixtures/samples.expected.txt`.
   - The lane makes that file by decoding the bytes with
     `tools/dumppart.py`, a Python reader written from the table above.
2. **Older versions:** a version-3 and a version-4 file made by
   `tools/mkold.py` load with the same features.
3. **Bad versions:** version 8 is refused with the newer-version message,
   version 2 with the older one.
4. **`.scxp` round-trip:** load, save, load gives identical features; and
   saving twice gives byte-identical files.
5. **Unknown kinds:** an `.scxp` with a kind 99 feature and an unknown
   attribute saves back with both intact.
6. **Save As `.sc2`:**
   - Of `Filleted Plate` it gives a file byte-identical to the 2000 sample,
     except where 2000 itself would differ (none expected).
   - Of a part with a shell, it fails naming the shell.
7. **STL:** a 10 mm cube exports 12 facets, 684 bytes, and the volume read
   back is 1000 ± 1e-9.
8. **VRML:** the cube's `.wrl` parses with `tools/checkwrl.py` (8 points,
   12 triangles, every index in range).

## 5. Modelling

### 5.1 Everything 2000 Service Pack 1 does

The following are ported from 2000's VB6 to VB.NET, behaviour for behaviour:
- sketch (rectangle with corner radius, circle; on the XY plane at height Z,
  or on a side face);
- extrude, revolve;
- hole, including hole patterns;
- fillet and chamfer (top edges or chosen edges);
- sheet metal (base flange, edge flange, flat pattern with DXF).

The port is a translation of the same algorithms (same authors, MIT), not a
rewrite. Core exposes:

```
Public Class Part          ' Title, Edition, Features (ArrayList of Feature), Count
Public Class Feature       ' Kind, Name, X, Y, Z, P1, P2, P3, Ref, Suppressed, Info, R1, R2, R3, Extra (Hashtable)
Public Class Mesh          ' Vertices() As Double (x,y,z...), Triangles() As Integer, FaceIds() As Integer
Public Class Builder       ' Shared Function Build(p As Part) As BuildResult (Mesh, Errors per feature)
Public Class MeshCheck     ' Shared Function Volume(m), IsClosed(m), EulerCharacteristic(m), BoundingBox(m)
```

**Acceptance:**
- For every sample part (the three 2000 samples, plus five new XP samples),
  the built mesh:
  - is closed: every edge is shared by exactly two triangles, opposite
    directions;
  - matches `tests/fixtures/volumes.txt` within 1e-6 relative.
- `volumes.txt` comes from closed-form formulas where they exist:
  - box: w·h·d;
  - rounded box: (w·h − (4−π)r²)·d;
  - cylinder: πr²d;
  - revolve: Pappus;
  - a through hole removes πr²·t.
- Otherwise it comes from SolidCraft 2000's own Rust edition
  (`rust/sc2000-core` in the 2000 repo). I run that and put the numbers in
  the lane folder; the lane does not need network.
- Fillets and chamfers: 2000's mesh is polygonal (a fixed number of segments
  per quarter circle). The expected value is the polygonal one, which the
  test computes independently from the segment count and the profile.
  - A chamfer of distance c on the top edges of a w×h×d box gives
    w·h·d − (c²/2)·(2w + 2h) + (corner terms the lane derives and documents
    in the test).
  - The test also asserts the fillet volume lies between the chamfered box
    (same c = r) and the sharp box.

### 5.2 Shell (new, Professional)

**Shell** hollows a solid, leaving walls of thickness `t` and removing the
top face.

- Kind 30. `Ref` = the extrude it hollows (a rectangle or circle sketch
  extruded straight). `P1` = wall thickness t (mm). `P2` = 0: open top;
  1: closed (a hollow box, all faces kept, "for ships in bottles").
- **Construction:**
  - The inner pocket is the base sketch offset inward by t: rectangle w×h
    with corner radius r becomes (w−2t)×(h−2t) with radius max(r−t, 0);
    circle R becomes R−t.
  - It is cut from the top face down to depth d−t, which leaves a floor of
    t.
  - Closed shell: the pocket runs from t to d−t, and is not visible except
    in section and in the volume.
- **Order of features:**
  - Holes after the shell cut through the floor.
  - Holes before the shell are kept; their walls are not thickened (2004
    behaviour). Documented, not a bug.
- **Refusals** (each is the feature's rebuild error, shown in the tree with
  the 2000-style red mark, and over the remote control):
  - "The wall is too thick. Shell1 needs a wall thinner than half the
    narrowest side (<n> mm)." when t ≥ min(w,h)/2, or t ≥ R, or t ≥ d.
  - "Shell can't remove a filleted face. Move Shell1 above Fillet1." when a
    top-edge fillet or chamfer comes before it.
  - "Shell works on extrudes. Revolve1 is a revolve." for anything else.

**Acceptance (Core tests, exact volumes, 1e-9 relative):**
1. Box 40×30×20, t=2, open:
   V = 40·30·20 − 36·26·18 = 24000 − 16848 = 7152.
2. Cylinder R=15 d=20, t=2, open: V = π·15²·20 − π·13²·18.
3. Rounded box 40×30×20 r=5, t=2:
   V = (1200 − (4−π)·25)·20 − (36·26 − (4−π)·9)·18.
   - r=1, t=2: the inner corners are sharp, and the inner area is 36·26.
   - Rounded corners are polygonal in the mesh, so the expected value uses
     the same segment count as the mesh; the test computes it with the
     shoelace formula.
4. Closed: V = 24000 − 36·26·16.
5. t=15 on the 40×30 box is refused with the message above; so is t=20 on
   d=20.
6. A through hole of d=6 added after the shell, at the floor centre, removes
   exactly π·9·2.
7. Every result is closed and has Euler characteristic 2 (open shell, no
   holes) or 0 (with one through hole). For the closed shell, two shells
   give V−E+F = 4.

### 5.3 Loft (new, Professional)

**Loft** joins two sketches on parallel planes with a ruled surface.

- Kind 31. `Ref` = the first sketch. `X` = the index of the second sketch
  (a feature number, stored as a Double like everything else). Both are
  XY-plane sketches at different heights Z1 < Z2.
- The pairs are rectangle-rectangle, circle-circle, rectangle-circle and
  circle-rectangle. Rounded rectangles are allowed.
- **Construction:**
  1. Each outline is sampled into N = 64 points, counter-clockwise when
     seen from +Z.
  2. Sampling starts at angle 0 from the outline's centre (the +X
     direction) and is spaced by equal angle from the centre for circles,
     and by equal arc length starting at the +X point for rectangles. The
     lane documents which and keeps it.
  3. Point i joins point i; each quad is split into two triangles along
     the same diagonal (i on the bottom to i+1 on the top).
  4. The caps are fan-triangulated from the centre.
  5. Rectangles keep their 4 corners as sample points: N is split per side
     in proportion to its length, and the corners are always included.
- **Refusals:**
  - "Loft needs two sketches at different heights." (same Z)
  - "Loft needs two sketches." (a Ref that is not a sketch)
  - "The sketches overlap in a way SolidCraft XP can't loft." (an outline
    that is not star-shaped about its centre; can't happen with rectangles
    and circles, but the check exists).

**Acceptance (Core tests):**
1. **Circle to circle:** R1=10 at z=0, R2=5 at z=20. The mesh volume equals
   the volume of the 64-gon frustum to 1e-9 relative:
   - V = h/3·(A1 + A2 + √(A1·A2)), with A = ½·N·R²·sin(2π/N);
   - exact here, because both polygons are similar and aligned.
   - It is also within 0.5 % of π·h/3·(R1²+R1R2+R2²).
2. **Rectangle to rectangle:** 40×20 at z=0, 20×40 at z=30. The mesh volume
   matches the prismatoid formula h/6·(A1 + 4·Am + A2) within 1e-3
   relative.
   - Am is the shoelace area of the mid-height polygon (the average of each
     pair of points).
   - The tolerance allows for the triangle split of non-planar quads.
   - The test also checks that the mesh volume equals the exact volume of
     the triangulated solid computed independently (the divergence-theorem
     sum in the test, not via `MeshCheck`) to 1e-9.
3. **Rectangle to circle:** 30×30 at z=0, R=10 at z=25. Closed, Euler 2, and
   matches prismatoid within 1e-3.
4. **Monotone height:** the loft's bounding box is exactly the union of the
   two outlines' boxes in XY, and Z1..Z2 in Z.
5. **Order:** the same loft with the sketches given top first gives the same
   mesh volume.
6. **Refusals:** each message above, over the remote control too.

### 5.4 Ink (Tablet PC Edition, 1.1; specified now so the format is fixed)

- Kind 32 is an "ink" stroke recogniser output, stored as the sketch it
  became: kind 1 or 2, with `Info` = "ink".
- Ink never stores the stroke.
- **Recogniser:**
  - A closed stroke whose points lie within 8 % of the mean radius from the
    centroid becomes a circle with that radius.
  - Otherwise, the stroke's axis-aligned bounding box becomes a rectangle,
    when the stroke stays within 10 % of the box size from the box edges.
  - Otherwise it shows "Did you mean: Rectangle?" (Yes / No / "Teach
    SolidCraft your handwriting", which does nothing slowly).
- **Acceptance:** recogniser unit tests with synthetic strokes (circle with
  jitter, square, scribble).

## 6. The window

### 6.1 The theme: Meadow Blue (also Olive and Silver)

- **The window is skinned.**
  - The main window is `FormBorderStyle.None`, with our own non-client area
    painted in `OnPaint`.
  - A 30 px caption bar with a top-down gradient (Meadow Blue: #0A246A
    darkening to #0F3FA6, a lighter 1 px highlight on top).
  - Top corners rounded with radius 8 (the form's `Region` is a rounded-top
    path).
  - Title text in bold Tahoma 9.5 pt, white with a 1 px dark shadow; the
    app icon at left.
  - Three caption buttons at right, 21×21:
    - minimise and maximise in the theme colour with a white glyph;
    - close in #E04A1F (a warm red-orange) with a white X;
    - a 1 px white inner border and a rounded rectangle radius 3.
  - Hover lightens 15 %, press darkens 15 %.
  - Drag by the caption, double-click to maximise, resize from a 4 px
    border.
  - Snap to the screen work area.
- **Variants:** Olive (greens #8BA169 → #5E7A3A), Silver (#C9CBD8 → #9EA2B8
  with dark text).
  - The colours are ours. They are chosen in Display Properties (section
    6.6) and remembered.
  - "SolidCraft Classic" turns the skin off and shows 2000's grey-teal with
    a square caption: real WinForms borders and `SystemColors`.
- **MDI child windows** (each part) have the same skinned caption, smaller
  (22 px), inside the MDI client.
  - Maximised children merge their caption buttons into the main menu bar
    the way MDI does, drawn in the theme.
- **Menus:** `MainMenu` with owner-draw `MenuItem`s (`OwnerDraw = True`,
  `MeasureItem`/`DrawItem`):
  - a pale 3D-less menu, highlighted items in the theme colour, a left icon
    column.
  - 2000's Personalized Menus carry over (short menus with a chevron),
    since it was still on in 2002.
- **Toolbar:** `ToolBar` with `ImageList` icons drawn by `tools/mkart.py`
  (24×24 "full colour" icons, 32-bit with alpha).
  - "Large icons" and "Show text labels" options, period correct.
- **Font:** Tahoma 8 pt for UI, Trebuchet MS for the task pane headings.
  Both ship with Windows; if missing, fall back to `SystemFonts`.

### 6.2 The task pane (left)

- A 210 px `Panel` docked left, with a soft blue-to-lavender vertical
  gradient.
- It holds collapsible groups, each with a rounded white header, a chevron
  button and links underneath (`LinkLabel`):
  - **Design Tasks:**
    - "Extrude this sketch" (enabled when the selected feature is an
      unused sketch);
    - "Make a fillet";
    - "Shell this part" (Professional);
    - "Loft between sketches" (Professional);
    - "Burn part to CD".
  - **Other Places:** My Parts (opens the folder), My Received Files,
    Recently Opened (5 items).
  - **Details:** the selected feature's kind, size, and "Date modified".
- Clicking a link runs the same command as the menu.
- Collapse animates over 200 ms; with `/FAST` it is instant.

### 6.3 The Design button and menu

- A bottom bar (`StatusBar` replacement, a `Panel`, 30 px) in the theme
  colour, with a green **Design** button at left:
  - rounded right end, an italic bold white "design" label;
  - our own solid-part logo: three joined diamond/parallelogram faces in
    light steel blue, steel blue, and teal, drawn in code. The splash uses
    the same mark; no four-colour grid.
- Then the open parts as "taskbar" buttons. Clicking one activates its MDI
  child; clicking the active one minimises it.
- A notification area at right: the tray icons from section 7 and a clock.
- **The Design menu** is a two-column popup, a custom borderless `Form`:
  - user picture (a caliper on a blue tile) and "ray" — the Windows user
    name, from `Environment.UserName` — on a blue header;
  - left, white: pinned New Part, Open Part, then the 6 most used commands
    (counted for real, as Personalized Menus);
  - right, pale blue: My Parts, My Recent Parts (submenu), Display
    Properties, Security Center, and Help and Support;
  - footer: **Log Off** (closes all parts, asks to save each) and **Turn
    Off SolidCraft** (the Turn Off dialog: Stand By minimises, Turn Off
    exits, Restart restarts the process with the same open files).

### 6.4 The shaded view (lane B)

- Each part window has one `UserControl` hosting an OpenGL 1.1 context:
  - `ChoosePixelFormat`/`SetPixelFormat` with
    `PFD_DRAW_TO_WINDOW | PFD_SUPPORT_OPENGL | PFD_DOUBLEBUFFER`, 24-bit
    colour, 16-bit depth;
  - `wglCreateContext`/`wglMakeCurrent`.
- **Shading modes** (View menu and toolbar):
  - Wireframe (2000's look, as GL lines);
  - Flat (per-facet normals);
  - Smooth (Gouraud: vertex normals averaged across facets within 30°, so
    edges stay crisp);
  - Shaded with Edges (smooth plus black feature edges, `glPolygonOffset`
    on the fill).
- **Lighting:** one directional light from the upper left front, plus
  ambient 0.25. The material colour per part comes from Part Properties
  (default #4F7BC8, "XP blue").
- **Background:** "Meadow" (section 6.5), plain gradient, or plain white.
- **Mouse:**
  - left-drag rotates (trackball about the part's bounding-box centre);
  - right-drag pans;
  - wheel zooms about the cursor;
  - double-click fits.
- **Keys** carry over from 2000 (arrows rotate, +/- zoom, F fit, 1-7
  standard views).
- **Picking:** draws face ids in false colour to the back buffer with
  lighting off, and reads one pixel with `glReadPixels`. That is the 1.1
  way, and it is used for "chosen edges" fillets and sketch-on-face.
- **Software rendering:** it must render correctly on the GDI Generic
  renderer, so no `GL_*_EXT`, no VBOs, no textures larger than 256×256
  (the hill uses none).
- **Fallback:** if `wglCreateContext` fails, the view falls back to 2000's
  GDI wireframe and shows a balloon: "Your graphics card does not support
  SolidCraft XP's colour mode. Showing SolidCraft 2000 mode."
- **Acceptance:**
  - Smoke-test screenshots of each mode on the CI runner.
  - A test reads back a pixel at the centre of a fitted cube in Flat mode
    and finds it within ±10 of the expected lit colour for the front face.
  - Pick on that pixel returns the front face's id.

### 6.5 The rolling hill

- Drawn in GL behind the part: a sky quad with a vertical gradient (deep
  blue #2A6BD6 at the top to pale #A9CBF2 at the horizon).
- Three soft clouds: ellipses of 24 alpha-blended triangle fans each, white,
  alpha 0.6 at the centre fading to 0. Their positions come from a fixed
  seed, so screenshots are stable.
- **The hill:**
  - a 48×16 grid heightfield, h(x,z) = 0.18·sin(1.3x+0.4) +
    0.07·sin(3.1x+1.2) − 0.25z²;
  - shaded with the same light: grass #4F9A2E to #8CCB4A by height;
  - drawn with depth testing off, in its own fixed projection, so it never
    moves when you rotate the part.
- The hill is not a photo, and not anyone's photo. The README says it was
  "modelled in SolidCraft XP" and the repo has `samples/Meadow.scxp`: a loft
  between a wide flat rectangle and a narrower raised one, the closest
  SolidCraft XP gets to a hill. The About box shows it.
- **Acceptance:** a screenshot at 800×600 has more than 30 % sky-blue pixels
  in the top third and more than 30 % green pixels in the bottom third (the
  hue bands are given in the test).

### 6.6 Display Properties

- A tabbed dialog (`TabControl`) with:
  - **Themes:** the theme list, with a live preview drawn in a `Panel`;
  - **Background:** Meadow / Gradient / None;
  - **Appearance:** Meadow Blue / Olive / Silver, plus "Effects..."
    (menu animation and shadows, both on by default);
  - **Screen Saver:** "SolidCraft Pipes": after the idle minutes chosen
    here, your part is drawn as a tube network. It is real: the part's
    edges become cylinders, and the view slowly orbits. Any input ends it.
- **Acceptance:**
  - Switching theme repaints the main window and every child at once.
  - The choice persists across restart (settings in
    `%APPDATA%\SolidCraft XP\settings.xml`).
  - With `/IDLE:5` the screen saver starts after 5 s, and a remote `key`
    ends it.

## 7. The gags

Each gag can be forced, or switched off, from the command line, so the smoke
test can reach it in seconds:
- `/GAGS:ALL` forces every gag; `/GAGS:NONE` switches them all off;
- `/GAGS:<list>` forces the listed ones;
- `/FAST` makes every timer 50× quicker;
- `/DATE:yyyy-mm-dd` sets "today" for activation.

Every gag dialog is reachable from the remote control (section 10).

### 7.1 Start-up: the .NET Framework check

1. The splash: our logo, a "SolidCraft XP" wordmark in Franklin-Gothic-like
   bold italic (drawn with the closest installed font), and "Professional"
   in orange.
2. Under it, a progress bar: "Checking for the .NET Framework 1.1..." runs to
   100 % in 1.5 s and always succeeds. The real check is
   `Environment.Version`, shown in the About box.
3. Then a once-per-install message box: "SolidCraft XP requires 23 MB of
   free disk space. You have <N>." N is the real free space of the install
   drive, read with `GetDiskFreeSpaceEx` (P/Invoke; period correct) and
   shown in the biggest unit: "1.2 TB".

**Acceptance:** remote `look` during start-up sees the splash text, then the
disk-space box with a number that matches `fsutil volume diskfree` to 1
decimal.

### 7.2 Calvin the Caliper

Calvin is an original character: a cartoon vernier caliper.
- **Body:** a steel-grey bar with a scale of tick marks; the sliding jaw is
  his "mouth".
- **Face:** two round eyes on the slider and a small blue bow tie.
- **Drawing:** GDI+ paths in `src/App/Calvin.vb`, scaled to 96×96, in a
  layered top-most window (`WS_EX_LAYERED` with `UpdateLayeredWindow`, per-
  pixel alpha).
- **Animations** (frame lists of jaw opening, eye position, and tilt):
  - Idle: blinks every 4-8 s;
  - GetAttention: taps his jaw twice;
  - Thinking: slides the jaw back and forth;
  - Goodbye: folds shut and shrinks.
- **Speech balloon:** a yellow (#FFFFE1) rounded balloon with a tail and
  Tahoma text, with blue-bullet option buttons and a "Search" box.

**Triggers:**

| When | Calvin says | Options |
|---|---|---|
| A new part's first sketch is a rectangle | "It looks like you're designing a bracket. Would you like help?" | "Get help with designing the bracket" / "Just design the bracket without help" / "Don't show me this tip again" |
| A feature is renamed to text containing "Dear" or ending with "," | "It looks like you're writing a letter. Would you like help?" | the same three, about the letter |
| Three Undo commands in 10 s | "Having trouble? Undo is in the Edit menu." | |
| A fillet fails | "Fillets are hard. Try a smaller radius, like 0." | |

- **"Get help with designing the bracket"** runs the real Bracket Wizard:
  four balloon steps (base width, height, thickness, hole size). It builds
  an L-bracket: two extrudes and two holes, a real part.
- **The Search box** searches the Help topics (section 7.10) and shows the
  top 3.
- **Right-click on Calvin:** Hide, Options..., Animate!.
  - Options has "Use Calvin". Unticking hides him, but he comes back after
    the next restart, as was tradition.
  - "Don't show me this tip again" does stick per tip.
- **The pop-up blocker:**
  - Calvin is rate-limited to one balloon a minute.
  - A second one in the minute is blocked by the Information Bar (7.6):
    "To help protect your design, SolidCraft XP blocked this tip. Click
    here for options...".
- **Acceptance (smoke):**
  - Each trigger produces its balloon text (remote `look` reads balloon
    text).
  - The bracket wizard yields a part with 2 extrudes and 2 holes, and
    volume = the formula in the test.
  - After untick and restart, Calvin is back.

### 7.3 Balloon tips

- A `NotifyIcon` in the real system tray and a twin icon in our own
  notification area (6.3).
- **Balloons:**
  - "You have unused features on your toolbar. Click here to hide them."
    After 10 minutes of use (12 s with `/FAST`). Clicking hides every
    toolbar button not used since start. Toolbar right-click > "Show all
    buttons" brings them back. Real Personalized Toolbars.
  - "New fillets are available. Click here to see them." Opens the Fillet
    dialog.
  - "Your part has been saved." After AutoRecover saves, every 10 minutes:
    real AutoRecover into `%APPDATA%\SolidCraft XP\AutoRecover`, offered on
    the next start after a crash.
  - "SolidCraft XP tour: Take a tour of SolidCraft XP. Click here." Opens
    the tour (7.10).
- Balloons fade after 10 s or on click, one at a time, and queue.
- **Acceptance:**
  - With `/FAST /GAGS:BALLOONS`, the toolbar balloon comes, a remote click
    on it hides exactly the unused buttons (count checked), and Show all
    brings them back.
  - AutoRecover writes a file that loads as the same part.

### 7.4 Product Activation

- **The countdown:** a 30-day countdown from first run, stored in
  `settings.xml` with a checksum. Changing the file by hand restarts the
  count at "0 days left" — the joke is the strictness — but the program
  still works.
- **Tray balloon:** a key icon with "30 days left for activation. Click this
  message to activate SolidCraft XP now."
- **The Activation wizard** (wizard style: banner, Back/Next/Cancel):
  - Page 1: "Yes, let's activate SolidCraft over the Internet now" / "Yes, I
    want to telephone a customer service representative" / "No, remind me
    every few days".
  - **Internet:** a page "Connecting..." with a progress bar for 3 s (no
    network), then "Thank you. You have successfully activated your copy
    of SolidCraft XP." It sets Activated.
  - **Telephone:**
    - Step 1: choose your location: a list of 12 invented countries ("Upper
      Fillet", "Chamferia"...).
    - Step 2: "Call the number below: 1-800-SOLIDXP" (a number with letters
      in it, so it is not dialable).
    - Step 3 shows the **installation ID**: 48 digits in 8 groups of 6,
      derived deterministically from the product key and the machine name
      (SHA1, digits only).
    - Step 4: confirmation ID boxes A-H, 6 digits each.
    - Any 48 digits activate. So does all blank: "Activating means clicking
      OK."
- **After day 30, not activated**, each start shows "This copy of
  SolidCraft XP must be activated before you can continue. Do you want to
  activate now?" Yes runs the wizard; No continues into the program,
  working normally, with a red title bar suffix " (Not activated)".
- **Acceptance (Core + smoke):**
  - The ID is 48 digits and stable for a key.
  - `/DATE:` 31 days on shows the prompt; No leaves a working window.
  - Both paths set Activated; the countdown balloon then stops.

### 7.5 Service Pack 2 and the Security Center

- **Help > Install Service Pack 2:**
  - a wizard with a licence page ("I Agree" required; the licence is a
    plain-English MIT with jokes in the margins);
  - "Backing up files", "Updating your system", "Updating SolidCraft",
    each a progress bar: 20 s total, 0.4 s with `/FAST`.
  - It then asks to restart, and the title becomes "SolidCraft XP
    Professional Service Pack 2". `settings.xml` records SP2.
  - Uninstall is in the Design menu > Add or Remove Programs.
- **After SP2:**
  - a shield icon in the tray: red if anything is off, yellow if
    "monitoring off", green if all on;
  - a first-run "Help protect your design" page: Turn on Automatic Updates
    (recommended) / Not right now.
- **The Security Center window:** three bands, each with a colour lamp,
  status and a Recommendations button:
  1. **Fillet Firewall:**
     - On: the first time a fillet or chamfer is created each session, a
       "SolidCraft Security Alert": "To help protect your part, Fillet
       Firewall has blocked some features of this command. Do you want to
       keep blocking this command?" with Keep Blocking / Unblock / Ask Me
       Later.
     - Keep Blocking cancels that fillet (and says so). Unblock remembers.
       Ask Me Later allows this one.
     - Real behaviour, tested.
  2. **Automatic Updates:**
     - On: 30 s after start (0.6 s with `/FAST`), a balloon "Updates are
       ready for your part".
     - Clicking lists one update, "Critical Update for Loft (KB300017):
       makes your lofts 0 % faster". Installing it takes 2 s and adds a
       line to Help > About > Installed Updates.
     - No network.
  3. **Virus Protection:**
     - "SolidCraft XP did not find antivirus software on this part." Its
       recommendation runs **Scan this part**: a real check over the built
       mesh.
     - It reports "0 viruses found. 0 open edges. 0 inside-out faces. 0
       features with rebuild errors." Each count is real, from
       `MeshCheck`, and a broken part shows the problem.
- **The Information Bar:** a yellow strip under the toolbar for blocked
  things: blocked Calvin tips (7.2), blocked fillets.
- **Acceptance:**
  - With `/FAST /GAGS:SP2`: install, restart (the smoke test restarts it),
    the shield goes red.
  - Firewall Keep Blocking cancels a fillet (the feature count stays), and
    Unblock allows it next time.
  - The scan of a sample reports 0s, and of a deliberately broken mesh
    fixture reports open edges > 0.

### 7.6 SolidCraft Messenger

1.0 has the gags only, all local; LAN part sharing is a 1.1 roadmap item.
- **Tray:** a "SolidCraft Messenger" icon, two little people in our own
  colours (green and blue), drawn in code.
- **The contacts window:** a small window with a list of contacts and
  coloured status dots: Online / Busy / Away / Appear Offline. The contacts
  are fictional and built in:
  - "Calvin the Caliper", always online;
  - "The Bend Table", Busy;
  - "Turbo Fillet", Away;
  - "Stability Pack", Appear Offline;
  - "SolidCraft 2000", "Offline since 2002".
- **Sign-in toasts:** a toast slides up over the tray: "Turbo Fillet has
  just signed in." 8 minutes after start (8 s `/FAST`), then a random
  contact every 15 to 30 minutes from a seeded generator.
- **Chat:** double-clicking a contact opens a chat window. Calvin answers
  with a line from his tips. The others answer from small canned lists
  ("Bend Table: I'm in a meeting about K-factors.").
- **Nudge:** the "Nudge" button (also sent by a contact once a session)
  shakes the **main window** for 1 s: ±8 px, 20 moves, then back to the
  exact original position, with our synthesised buzz WAV.
  - A nudge to Calvin makes Calvin's window shake too.
- **Acceptance:**
  - With `/FAST /GAGS:MESSENGER`, the toast text appears.
  - Nudge returns the window to the same rectangle (remote reports the
    window rect before and after).
  - The chat round-trip shows a reply.

### 7.7 Burn to CD

- **File > Send To > CD Drive** (and the task pane link):
  1. Writes the part as binary STL (and a `.scxp` copy) into
     `My Documents\SolidCraft XP\Files Ready to Be Written to the CD\`.
  2. Then a tray balloon: "You have files waiting to be written to the CD.
     To see the files now, click this balloon." It opens that folder in
     Explorer.
- **The CD Writing Wizard** (also from the balloon's folder link, or File >
  Write these files to CD):
  - Step 1: a name for the CD (default: the date, "Dec 02 2026"), plus a
    tick "Close the wizard after the files have been written".
  - Step 2: a progress page with a spinning CD drawn in code, "Adding data
    files to the CD image" then "Writing the data files to the CD".
    1. It writes a real ISO 9660 level-1 image with Joliet names,
       `<CD name>.iso`, next to the folder. `Core.IsoWriter` implements the
       primary and Joliet volume descriptors, path tables, and one
       directory, with 2048-byte sectors.
    2. It then empties the folder ("The files have been written, and
       deleted from the folder. That's how it worked.").
  - There is no real burning.
- **Acceptance (Core):**
  - An image from 2 files is a multiple of 2048 bytes and has
    `CD001` at 0x8001.
  - It reads back with the test's own small ISO reader: the file names and
    bytes are equal.
  - `tools/ci` also checks it with `7z l` on the Windows runner.

### 7.8 The crash dialog (replaces 2000's blue screen)

- Every ~30 minutes of use, seeded (every 30 s with `/FAST
  /GAGS:CRASH`), and never during a modal dialog or a rebuild.
- **The dialog:**
  - Header: "SolidCraft XP tripped over a fillet and has to sit down. Sorry about that."
  - Body: "Anything you hadn't saved may have rolled under the desk."
    Then: "SolidCraft wrote down what happened in a Problem Report. You can send it to us or keep it. We'll read it carefully, nod, and keep it to ourselves."
  - Link: "What's in the Problem Report?" opens the existing signature and technical details.
  - Buttons: **Send Report** / **Keep It**.
- **Both buttons close the dialog and do nothing else.**
  - Send shows "Sending..." for 1 s, then "Thank you".
  - Nothing is sent, and the program keeps running. The part is untouched,
    because the dialog is the only thing that "crashed".
  - Before showing it, AutoRecover saves, just in case it was real.
- **Real exceptions:** an unhandled exception (`Application.ThreadException`)
  shows the same dialog, and the technical information is the real
  exception. If that was the case, the program does then close after
  AutoRecover.
- **Acceptance:**
  - With `/FAST /GAGS:CRASH` the dialog appears.
  - Both buttons leave the window and part unchanged (feature count and
    title).
  - A forced exception through remote `crash real` closes after writing an
    AutoRecover file that loads.

### 7.9 Editions in the UI

See section 8.

### 7.10 Help and Support Center, and the tour

- **Help and Support Center:** a window with a blue header and a search box.
  - Topics are an XML file compiled into the EXE (`Help.xml`): about 25
    topics covering every feature, written in the voice.
  - Search ranks by word overlap.
- **The tour:** 5 pages with an animated title, about shells, lofts,
  colour, Calvin, and activation. Plays our synthesised music loop (MIDI-ish
  tones, made by `mksound.py`), with a Mute button.
- **Acceptance:** the search "shell" lists the Shell topic first.

## 8. Editions

**One EXE; the edition comes from the product key** (7.4, 9.1):
- A key whose first group starts with **H** is Home Edition; any other is
  Professional.
- The README's sticker (an image drawn by `mkart.py`) shows a
  Professional key: **`BQ2XP-FMTKY-RT3DC-PW7GX-9HV4J`**.
- Keys are 25 characters from `BCDFGHJKMPQRTVWXY2346789` in 5 groups.
  Setup and the activation wizard both accept any 25 such characters;
  others are refused with "The product key you typed is invalid."

**Home Edition:**
- The splash and title say "Home Edition" in green.
- Shell and Loft are greyed in menus and the task pane. Clicking one opens
  "This feature is available in SolidCraft XP Professional. Upgrade now?"
  The Upgrade dialog takes a Professional key and switches edition live,
  with no restart. Nothing is charged; it says "Thank you for your
  purchase" anyway.
- Home opens parts with shells and lofts and shows them correctly, but
  can't edit those features. That was the honest 2002 way.

**Professional:** everything.

**Media Center Edition (1.1):**
- `SolidCraftXP.exe /MEDIA` starts full-screen: a dark blue (#0B1C4A)
  10-foot UI with large type and a green "Start" orb button.
  - Menu: My Parts (a list of large thumbnails rendered by the GL view
    off-screen), Rotate, Slideshow (orbits each part 10 s).
  - Arrow keys move the focus, Enter selects, Backspace goes back.
- Fully specified now; built after 1.0.
- **Acceptance (when built):** keyboard-only navigation through all
  screens, driven by remote `key`.

**Tablet PC Edition (1.1):**
- `/TABLET` adds the Ink tool (5.4) and an Input Panel: a writing pad that
  recognises digits for dimensions, with digit templates.

## 9. Setup, the CD, and the release

### 9.1 Setup

- Built with **Inno Setup 5.6.1** like 2000, styled after an installer
  wizard of 2002: our own `setup/wizard.bmp` (164×314) and
  `setup/wizard-small.bmp` (55×55), made by `tools/mkart.py`: the hill and
  Calvin.
- **Pages:**
  1. Welcome.
  2. License (MIT, plus the parody line).
  3. **Product Key:** five 5-character edit boxes; typing the fifth
     character jumps to the next box. Any valid key; the key picks the
     edition (8).
  4. Destination (`{pf}\SolidCraft XP`).
  5. Setup Type: Typical / Custom. Custom lists Calvin, Messenger, Hill
     Background, Sample Parts; unticking Calvin writes `settings.xml` with
     Calvin off. He still comes back after a restart, documented.
  6. Ready.
  7. Installing.
  8. Finish ("Launch SolidCraft XP").
- **File associations:** `.scxp` opens with SolidCraft XP. `.sc2` and
  `.sc98` are offered as optional ticks, "Also open SolidCraft 2000 and 98
  parts", unticked if 2000 is installed.
- The uninstaller removes everything but `My Documents\SolidCraft XP`.
- **Acceptance (`tools/ci/setuptest.py`, as 2000):** the wizard pages
  appear; a silent install with `/KEY=...` works; a part opens from the
  command line and with a double-click; uninstall leaves no files under
  `{pf}`.

### 9.2 The CD-ROM image

- `SolidCraftXP.iso` (2000 had a floppy; XP has a CD) holds:
  - `SETUP.EXE`;
  - `AUTORUN.INF` (`open=SETUP.EXE`, `icon=SETUP.EXE,0`, with the comment
    `; Insert the CD to begin. Or double-click SETUP.EXE, it's 2026`);
  - `README.TXT`;
  - `SAMPLES\`;
  - `EXTRAS\TOUR.EXE` (the tour as a separate EXE, `/TOUR`).
- The volume label is `SCXP_PRO`.
- It is built by the release job with `tools/mkiso.py`, which uses the same
  ISO writer as Core, ported to Python.
- The size check (the floppy joke, one size up): CI fails if the ISO is
  over 650 MB. It will be about 3 MB. The README notes this "leaves room
  for 647 MB of parts".

### 9.3 The release

- A `v*` tag builds on Windows and publishes:
  - `SolidCraftXP-1.0.zip` (the EXE, `SolidCraft.Core.dll`, the `.config`,
    samples, README.TXT);
  - `SolidCraftXP-1.0-Setup.exe`;
  - `SolidCraftXP-1.0.iso`;
  - `SHA256SUMS`.
- The repo stays **private** until Ray has seen the screenshots. Releases
  and any public post wait for his go.
- **Screenshots:**
  - Period style, taken on win11vm with our theme at 1024×768 (the 2002
    screen).
  - Required: splash, main window with a shaded part on the Meadow, Calvin
    with the bracket balloon, Activation, Security Center, crash dialog,
    Burn to CD balloon, Display Properties, Setup's Product Key page.
  - Every shot sets the clock to 2026 but shows nothing else personal.

## 10. Remote control and the smoke test

- `/REMOTE` listens on **127.0.0.1:9898** only, with 2000's line protocol
  and commands: `look`, `click`, `menu`, `key`, `type`, `how`, `yes` and the
  rest. `/REMOTE:ANY` is not offered: XP is local only (ground rule 3).
- New commands:

  | Command | What it does |
  |---|---|
  | `balloon` | the visible balloon's text |
  | `calvin` | his state and balloon |
  | `tray` | the icons and tooltips |
  | `rect` | the main window rectangle |
  | `volume` | the active part's mesh volume |
  | `features` | the list with kinds and errors |
  | `shot <name>` | screenshot to the given name |
  | `crash real` | throws a real exception |
  | `gag <name>` | fires a gag now |

- **`tools/ci/smoke.py`** (Python with Pillow, like 2000):
  - starts the app with `/REMOTE /FAST`;
  - opens each sample, checks the volumes against `volumes.txt`;
  - drives every acceptance item marked *smoke* above;
  - saves screenshots to `shots/`;
  - writes `shots/remote.log`.
- CI uploads `shots/` as the `smoke-shots` artifact.

## 11. Lanes

The lanes are Codex lanes:
- **Repo access:** no network and no git. Each lane works in its own git
  worktree of `raykholo/solidcraft-xp`. The session `solidcraft2000`
  commits as Ray, pushes the branch, and opens a draft PR, one PR per lane.
- **Inputs:** this spec, the 2000 source files the lane needs, and the
  offline toolchain at `~/builds/xp-toolchain`.
- **Hand-back:** each lane writes `COMMIT_MSG.txt` and `LANE-TESTS.txt` (each
  command and its result).
- **Merging:** rebase-merge into `main` after CI is green and I have read
  the diff.

| Lane | Topic | Scope | Depends on |
|---|---|---|---|
| A | `xp:shell` | Projects and build scripts (`core.rsp`, `app.rsp`, `build.ps1`, `tools/env.sh`), `vb2003check.py` + tests, the test runner, the skinned main window and MDI children, the three themes and Classic, owner-draw menus, toolbar, task pane, Design button and menu, Display Properties (no screen saver), the remote control base, file Open/Save/Save As (4.1, 4.2), and a placeholder GDI wireframe view so parts show. CI `build.yml` with the Linux test job and the Windows compile. | none (wave 1) |
| C1 | `xp:port` | Core: Part/Feature/Mesh/Builder/MeshCheck, the port of 2000 SP1 geometry (5.1), STL and VRML (4.3), `tools/dumppart.py`, `mkold.py`, `checkwrl.py`, the volume fixtures and tests. Works only in `src/Core` and `tests/Core`. | none (wave 1) |
| C2 | `xp:shell-loft` | Shell, loft, and the ink recogniser (5.2-5.4) with their tests. Starts from C1's branch once C1's Builder interface is pushed. | C1 |
| B | `xp:view` | The OpenGL view (6.4), the hill (6.5), picking, the GDI fallback, the screen saver (6.6). | A, C1 |
| D | `xp:gags` | Section 7: splash and .NET check, Calvin and the bracket wizard, balloons and AutoRecover, Activation, SP2, and Security Center, Information Bar, Messenger, Burn to CD with `IsoWriter`, the crash dialog, Help and the tour, editions UI (8), `mkart.py` and `mksound.py`. May split D1 (Calvin, balloons, Messenger, Help) and D2 (activation, SP2, crash, CD, editions) if large. | A |
| E | `xp:release` | `smoke.py`, Inno Setup script + `setuptest.py`, `mkiso.py`, the release job, `NoNetworkTest`, README (voice of 2000's) and NOTICE, ROADMAP, and the 2000 ROADMAP pointer (a separate PR to solidcraft2000). | A, B, D |

**Waves:**
- **Wave 1:** A and C1 in parallel. A owns everything outside `src/Core` and
  `tests/Core`. C1 owns only those, so they never collide. A references Core
  by project reference and codes against the interface in 5.1. Until C1
  lands, A keeps a stub `Builder` under `src/App/Stub/`, deleted when C1
  merges.
- **Wave 2:** C2, B, and D once A and C1 are merged.
- **Wave 3:** E, then the 1.0 candidate.

**Reports to `solidcraft`:** spec done; first runnable EXE (with a
screenshot); 1.0 candidate.

## 12. Decisions taken

These were the plan's open questions; defaults set by solidcraft, 2026-12-02:
1. **The assistant:** Calvin the Caliper.
2. **The theme:** Meadow Blue, Olive, Silver, and Classic.
3. **Editions:** Home and Professional at 1.0. Media Center and Tablet PC
   follow as editions (1.1), specified here.
4. **Where to announce:** Ray decides after seeing screenshots. Nothing
   public before that.

Also decided here:
- **Messenger contacts:** fictional, not real people's handles, so no one
  is named in a gag without asking.
- **LAN part sharing:** moves to 1.1. 1.0 has no sockets beyond the local
  remote control.
- **Runtime target:** `net48`, not a literal 1.1 runtime, which no current
  Windows has. Section 2's subset keeps the code honestly 2003.

### Window trails

Four or more selected fillet edges stage an eight-second busy period. Any
other fillet still computing after two seconds enters the same state. Work
runs on a thread; the UI remains responsive. The MDI client replays captured
frames behind the moving part and clears them at completion. The close box
offers Wait for It (default) and Close Anyway, using our own text.

Remote: `gag trails` starts an all-four-top-edge radius-1 fillet on the open
extrude; `busy` returns True/False; `partdrag dx dy steps` moves the child;
`trails` counts retained copies; `title` returns the main caption;
`busyclose` invokes the same confirmation as the skinned close box.
