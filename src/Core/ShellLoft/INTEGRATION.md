C2 integration
==============

The production classes live in SolidCraft.Core. Delete C2Shim.vb,
C2.Core.vbproj and the lane-private C2.Tests.vbproj when integrating with
Core's projects. Keep Tests.vb in a separate executable or adapt its Main
to the shared test runner. Include the production VB files in core.rsp.

Builder calls ShellLoftBuilder.Build(part, oneBasedFeatureIndex) for kinds
30 and 31. It returns Mesh and raises ArgumentException with the rebuild
message; Builder should attach that message to the feature, where the tree
and remote features command can expose it. It resolves Ref and Loft.X using
one-based feature indices. Mesh.Vertices and Triangles are flat arrays;
FaceIds are currently zero, and Builder may assign the owning feature ID.
The shim defines only the fields used here, with no geometry implementation.

Direct calls are Shell.Build(sketch, extrude, shellFeature, optionalHole,
optionalPrecedingFilletOrChamfer) and Loft.Build(firstSketch, secondSketch,
loftFeature). Shell accepts multiple interior floor holes and 2000 bolt-circle/row patterns.
FloorHoles.Build expands P3 and R1/R2/R3 using modKernel.HoleAt rules.
P2 is measured down from the exposed pocket floor and clamped to its thickness.
New floor circles use 64 segments; the legacy single through-hole path retains
its existing fine sampling. Caps use the reference slit/ear algorithm.
Walls are deliberately unchanged whether holes precede or follow Shell.
The caller should pass only the holes and preceding finishes of this body.
The part adapter assumes one extruded body; multi-body feature association
belongs in the shared Builder.

Shell uses the reference's ring-band triangle diagonal, inward hole walls,
and annular caps rather than boolean subtraction. Rounded corners use 32
segments per quarter. Circular shell profiles use 131072 segments, retaining
the specified radii and analytic volumes within 1e-9 relative without an
artificial radius correction. This is intentionally finer than loft's
specified 64 samples. Tests calculate rounded polygon areas independently
from the inscribed quarter-circle formula (equivalent to shoelace).

Loft starts at +X. Sharp rectangles have 16 intervals per quadrant; the
corner divides each quadrant's intervals in proportion to the two half-side
lengths, with at least one interval on each half-side. Rounded rectangles
use equal perimeter distance on the rounded polygon, starting at +X.
Circle profiles use equal angle. A nonpositive or invalid rectangle profile
is the otherwise unreachable non-star-shaped refusal case. Closed shells
also require 2t < depth, since their cavity needs positive height.

InkRecognizer.Recognize takes interleaved XY doubles. It returns kind 1 or
2 with Info="ink", or Nothing. Nothing asks the caller to show
InkRecognizer.Prompt and the three specified choices. A closing gap up to
10% of the maximum box dimension counts as closed. Duplicate endpoints do
not bias the centroid. No stroke is stored. UI, edition gates and remote
command registration remain in their owning lanes.

Run dotnet run --project tests/Core/ShellLoft/C2.Tests.vbproj with the offline
toolchain environment. Both projects put intermediate and final output
under the worktree's ignored .lane directory.
