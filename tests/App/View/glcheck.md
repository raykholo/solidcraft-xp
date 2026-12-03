# Windows acceptance (lane E)

Merge: remove ViewShim.vb and the B.*.vbproj projects. Resolve Mesh to
Core.Mesh, IPartView to shell contract. Include the other five VB files in
App. Register remote prefix "view" to New ViewRemote(activeView).Execute(rest)
on the UI thread. This bridge creates no listener. It supplies an isolated
cube test fixture, not a document mutation.

Forward GraphicsFallback to the balloon queue and FacePicked to selection.
Use PipesControl for idle support: Display Properties sets IdleSeconds and
BackgroundMode. /IDLE:5 sets IdleSeconds=5. Forward all application input to
NotifyInput. Shell owns persistence and application input hooks.

Start a fresh /REMOTE /FAST process. Use localhost:9898's line protocol;
read each reply before the next command. Coordinates are view-client pixels.
Send these lines (create shots directory beforehand):

    view size 800 600
    view cube
    key 1
    view fit
    view background None
    view mode 1
    view pixel 400 300
    view pick 400 300
    view pick 0 0
    view snapshot shots/flat.png
    view mode 0
    view snapshot shots/wireframe.png
    view mode 2
    view snapshot shots/smooth.png
    view mode 3
    view snapshot shots/edges.png
    view background Meadow
    view snapshot shots/meadow.png

Expected centre RGB (68,106,172), tolerance 10 each:
round((79,123,200)*(0.25+0.75/sqrt(1.52))).
Front is +Z, light (-0.4,0.6,1,0). Centre pick=10 (also on the
triangulation diagonal); corner pick=-1. Repeat pick in all four modes;
IDs agree, no false-colour flash. Flat/smooth cube centres agree within 1.
Edges screenshot contains black silhouette and creases, no coplanar diagonal.
Wireframe contains white interior.

Meadow top third: >30% pixels satisfy B>1.25R and B>1.05G.
Bottom third: >30% satisfy G>1.2R and G>1.2B.
Repeat snapshot without input: identical pixels. Send key left and snapshot:
pixels outside part silhouette unchanged, including all cloud positions.

Use look to get screen coordinates for drag: left rotates about centre,
right pans. Wheel at a face point holds that point under cursor. Doubleclick
fits; arrows rotate; +/- zoom; F fits; 1..7 select front/back/left/right/top/
bottom/isometric. Check fitted geometry remains inside a 10% border.

Fallback harness: set ForceFallback before creating handle; subscribe to
GraphicsFallback. Show, assert one event with exact spec balloon text.
Snapshot contains GDI black wireframe on white; Pick=-1.
Recreate normal view handle 20 times and snapshot each: no stale context
and no accumulating DC/context handles.

With /IDLE:5, wait 5.2 seconds without input: Pipes=True and
SaverChanged(True). Snapshots 400ms apart differ (orbit), edges are cylinders.
Send key left: Pipes=False, SaverChanged(False), feature count/volume unchanged.
Run on the GDI Generic renderer; retain all shots and remote transcript.
