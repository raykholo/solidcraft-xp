Option Strict On
Imports System
Imports System.Collections
Imports System.Globalization
Namespace SolidCraft.Core
' Slit bridging and ear clipping are ported from 2000 modMesh.bas.
Public Class FloorHoles
 Public Const Segments As Integer = 64
 Private mLX(), mLY() As Double
 Private mLS(), mLN() As Integer
 Private mNL As Integer
 Private writer As New MeshWriter()
 Private points As New Hashtable()
 Private Function Point(ByVal x As Double, ByVal y As Double, ByVal z As Double) As Integer
  Dim key As String = Math.Round(x, 10).ToString("R", CultureInfo.InvariantCulture) & "," & Math.Round(y, 10).ToString("R", CultureInfo.InvariantCulture) & "," & Math.Round(z, 10).ToString("R", CultureInfo.InvariantCulture)
  If Not points.ContainsKey(key) Then points(key) = writer.Ring(New Double() {x,y},z)
  Return CInt(points(key))
 End Function
 Private Function Ring(ByVal xy() As Double, ByVal z As Double) As Integer()
  Dim ids(xy.Length \ 2-1) As Integer, i As Integer
  For i=0 To ids.Length-1
   ids(i)=Point(xy(2*i),xy(2*i+1),z)
  Next
  Return ids
 End Function
 Private Sub Cap(ByVal outline() As Double, ByVal loops As ArrayList, ByVal z As Double, ByVal reverse As Boolean)
  If loops.Count=0 Then
   Dim boundary() As Integer=Ring(outline,z), center As Integer=Point(outline(0),outline(1),z), q As Integer
   For q=1 To boundary.Length-2
    writer.Tri(center,boundary(q),boundary(q+1),reverse)
   Next
   Return
  End If
  mNL=loops.Count
  ReDim mLS(mNL-1) : ReDim mLN(mNL-1)
  Dim all As New ArrayList(), item As Object, i As Integer
  For Each item In loops
   Dim poly() As Double=DirectCast(item,Double())
   mLS(i)=all.Count \ 2 : mLN(i)=poly.Length \ 2
   all.AddRange(poly) : i+=1
  Next
  Dim flat() As Double=DirectCast(all.ToArray(GetType(Double)),Double())
  ReDim mLX(flat.Length \ 2-1) : ReDim mLY(flat.Length \ 2-1)
  For i=0 To mLX.Length-1
   mLX(i)=flat(2*i) : mLY(i)=flat(2*i+1)
  Next
  Dim n As Integer=outline.Length \ 2
  Dim ox(n-1),oy(n-1),px(),py() As Double
  For i=0 To n-1
   ox(i)=outline(2*i) : oy(i)=outline(2*i+1)
  Next
  Dim np,nt As Integer,tri() As Integer=Nothing
  px=Nothing : py=Nothing
  If Not BridgeLoops(ox,oy,n,px,py,np) Then Throw New ArgumentException("The holes are too close together to cap.")
  If Not EarClip(px,py,np,tri,nt) Then Throw New ArgumentException("The holes are too close together to cap.")
  Dim ids(np-1) As Integer
  For i=0 To np-1
   ids(i)=Point(px(i),py(i),z)
  Next
  For i=0 To nt-1
   writer.Tri(ids(tri(3*i)),ids(tri(3*i+1)),ids(tri(3*i+2)),reverse)
  Next
 End Sub
 Public Shared Function Build(ByVal s As Feature, ByVal ex As Feature, ByVal sh As Feature, ByVal holes As ArrayList, ByVal finish As Feature) As Mesh
  If holes.Count=0 Then Return Shell.Build(s,ex,sh,Nothing,finish)
  If holes.Count=1 Then
   Dim h As Feature=DirectCast(holes(0),Feature)
   If h.P2=0 And h.P3<2 Then Return Shell.Build(s,ex,sh,h,finish)
  End If
  Dim worker As New FloorHoles()
  Return worker.Make(s,ex,sh,holes,finish)
 End Function
 Private Function Make(ByVal s As Feature, ByVal ex As Feature, ByVal sh As Feature, ByVal holes As ArrayList, ByVal finish As Feature) As Mesh
  Dim base As Mesh=Shell.Build(s,ex,sh,Nothing,finish)
  Dim cx As Double=s.X,cy As Double=s.Y
  If s.Kind=1 Then
   cx+=s.P1/2 : cy+=s.P2/2
  End If
  Dim outer() As Double=Outline.Polygon(s,0,Outline.CircleSegments)
  Dim inner() As Double=Outline.Polygon(s,sh.P1,Outline.CircleSegments)
  If s.Kind=1 Then
   Dim angles() As Double=Outline.Angles(outer,inner,cx,cy,0)
   outer=Outline.Rays(outer,angles,cx,cy) : inner=Outline.Rays(inner,angles,cx,cy)
  End If
  Dim i,j,k As Integer
  For i=0 To base.Triangles.Length-1 Step 3
   Dim a As Integer=3*base.Triangles(i),b As Integer=3*base.Triangles(i+1),c As Integer=3*base.Triangles(i+2)
   Dim v() As Double=base.Vertices
   Dim horizontal As Boolean=v(a+2)=v(b+2) And v(a+2)=v(c+2)
   Dim keep As Boolean=Not horizontal
   If sh.P2<>1 And v(a+2)=s.Z+ex.P1 Then keep=True
   If keep Then writer.Tri(Point(v(a),v(a+1),v(a+2)),Point(v(b),v(b+1),v(b+2)),Point(v(c),v(c+1),v(c+2)),False)
  Next
  Dim topLoops As New ArrayList(),bottomLoops As New ArrayList(),roofLoops As New ArrayList(),item As Object
  For Each item In holes
   Dim h As Feature=DirectCast(item,Feature),count As Integer=1
   If h.P3>=2 Then count=CInt(Math.Floor(h.P3))
   If h.P1<=0 Or h.P2<0 Then Throw New ArgumentException("The floor hole must lie inside the pocket.")
   For k=0 To count-1
    Dim angle As Double=h.R3*Math.PI/180,x,y As Double
    If count>1 And h.R1>0 Then
     angle+=2*Math.PI*k/count
     x=h.X+h.R1/2*Math.Cos(angle) : y=h.Y+h.R1/2*Math.Sin(angle)
    Else
     x=h.X+k*h.R2*Math.Cos(angle) : y=h.Y+k*h.R2*Math.Sin(angle)
    End If
    Dim poly(2*Segments-1) As Double
    For j=0 To Segments-1
     poly(2*j)=x+h.P1/2*Math.Cos(2*Math.PI*j/Segments)
     poly(2*j+1)=y+h.P1/2*Math.Sin(2*Math.PI*j/Segments)
    Next
    For j=0 To inner.Length-1 Step 2
     Dim nj As Integer=(j+2) Mod inner.Length
     Dim dx As Double=inner(nj)-inner(j),dy As Double=inner(nj+1)-inner(j+1)
     If dx*(y-inner(j+1))-dy*(x-inner(j))<=h.P1/2*Math.Sqrt(dx*dx+dy*dy) Then Throw New ArgumentException("The floor hole must lie inside the pocket.")
    Next
    Dim previous As Object
    For Each previous In topLoops
     Dim other() As Double=DirectCast(previous,Double())
     Dim ox As Double=(other(0)+other(Segments))/2
     Dim oy As Double=(other(1)+other(Segments+1))/2
     Dim radius As Double=other(0)-ox+h.P1/2
     Dim overlap As Boolean=(x-ox)*(x-ox)+(y-oy)*(y-oy)<=radius*radius
     If overlap Then Throw New ArgumentException("The holes are too close together to cap.")
    Next
    Dim depth As Double=sh.P1
    If h.P2>0 Then depth=Math.Min(h.P2,sh.P1)
    Dim low As Double=s.Z+sh.P1-depth
    topLoops.Add(poly)
    If low=s.Z Then bottomLoops.Add(poly)
    Dim lo() As Integer=Ring(poly,low),hi() As Integer=Ring(poly,s.Z+sh.P1)
    For j=0 To Segments-1
     Dim nj As Integer=(j+1) Mod Segments
     writer.Tri(lo(j),lo(nj),hi(nj),True) : writer.Tri(lo(j),hi(nj),hi(j),True)
    Next
    If low>s.Z Then Cap(poly,New ArrayList(),low,False)
    If sh.P2=1 And h.P2=0 Then
     roofLoops.Add(poly)
     Dim rl() As Integer=Ring(poly,s.Z+ex.P1-sh.P1),rh() As Integer=Ring(poly,s.Z+ex.P1)
     For j=0 To Segments-1
      Dim nj As Integer=(j+1) Mod Segments
      writer.Tri(rl(j),rl(nj),rh(nj),True) : writer.Tri(rl(j),rh(nj),rh(j),True)
     Next
    End If
   Next
  Next
  Cap(inner,topLoops,s.Z+sh.P1,False)
  Cap(outer,bottomLoops,s.Z,True)
  If sh.P2=1 Then
   Cap(outer,roofLoops,s.Z+ex.P1,False)
   Cap(inner,roofLoops,s.Z+ex.P1-sh.P1,True)
  End If
  Return writer.Finish()
 End Function
Private Function BridgeLoops(ByRef ox() As Double, ByRef oy() As Double, ByVal no As Integer, _
                             ByRef px() As Double, ByRef py() As Double, ByRef np As Integer) As Boolean
    BridgeLoops = False
    Dim i As Integer, j As Integer, L As Integer, done() As Boolean, pick As Integer, best As Double
    Dim cx() As Double, cy() As Double, nc As Integer, k As Integer, m As Integer, s As Integer, tried() As Boolean
    Dim mx As Double, my As Double, bestK As Integer, dd As Double, ok As Boolean, attempt As Integer
    Dim nx() As Double, ny() As Double, nn As Integer
    ReDim px(0 To no - 1): ReDim py(0 To no - 1)
    For i = 0 To no - 1
        px(i) = ox(i): py(i) = oy(i)
    Next i
    np = no
    If mNL = 0 Then BridgeLoops = True: Exit Function
    ReDim done(0 To mNL - 1)
    For j = 1 To mNL
        best = -1E+30: pick = -1
        For L = 0 To mNL - 1
            If Not done(L) Then
                For k = mLS(L) To mLS(L) + mLN(L) - 1
                    If mLX(k) > best Then best = mLX(k): pick = L: s = k
                Next k
            End If
        Next L
        done(pick) = True
        ' the loop, clockwise, from its right-most point
        nc = mLN(pick)
        ReDim cx(0 To nc - 1): ReDim cy(0 To nc - 1)
        For k = 0 To nc - 1
            i = mLS(pick) + ((s - mLS(pick)) - k + nc) Mod nc
            cx(k) = mLX(i): cy(k) = mLY(i)
        Next k
        mx = cx(0): my = cy(0)
        ' the nearest outline point whose slit crosses nothing
        ReDim tried(0 To np - 1)
        ok = False
        For attempt = 1 To np
            best = 1E+30: bestK = -1
            For k = 0 To np - 1
                If Not tried(k) Then
                    dd = (px(k) - mx) ^ 2 + (py(k) - my) ^ 2
                    If dd < best Then best = dd: bestK = k
                End If
            Next k
            If bestK < 0 Then Exit For
            tried(bestK) = True
            If SlitIsClear(mx, my, px(bestK), py(bestK), px, py, np, cx, cy, nc, done) Then
                ok = True
                Exit For
            End If
        Next attempt
        If Not ok Then Exit Function
        ' splice: ... p, m, loop ..., m, p ...
        nn = np + nc + 2
        ReDim nx(0 To nn - 1): ReDim ny(0 To nn - 1)
        m = 0
        For k = 0 To bestK
            nx(m) = px(k): ny(m) = py(k): m = m + 1
        Next k
        For k = 0 To nc - 1
            nx(m) = cx(k): ny(m) = cy(k): m = m + 1
        Next k
        nx(m) = cx(0): ny(m) = cy(0): m = m + 1
        For k = bestK To np - 1
            nx(m) = px(k): ny(m) = py(k): m = m + 1
        Next k
        px = nx: py = ny: np = nn
    Next j
    BridgeLoops = True
End Function

' Does the slit (ax,ay)-(bx,by) stay clear of the polygon so far, the loop it
' comes from, and the loops still to come?
Private Function SlitIsClear(ByVal ax As Double, ByVal ay As Double, ByVal bx As Double, ByVal by As Double, _
        ByRef px() As Double, ByRef py() As Double, ByVal np As Integer, ByRef cx() As Double, ByRef cy() As Double, ByVal nc As Integer, _
        ByRef done() As Boolean) As Boolean
    SlitIsClear = False
    Dim k As Integer, L As Integer, a As Integer, b As Integer
    For k = 0 To np - 1
        If Crosses(ax, ay, bx, by, px(k), py(k), px((k + 1) Mod np), py((k + 1) Mod np)) Then Exit Function
    Next k
    For k = 0 To nc - 1
        If Crosses(ax, ay, bx, by, cx(k), cy(k), cx((k + 1) Mod nc), cy((k + 1) Mod nc)) Then Exit Function
    Next k
    For L = 0 To mNL - 1
        If Not done(L) Then
            For k = 0 To mLN(L) - 1
                a = mLS(L) + k: b = mLS(L) + (k + 1) Mod mLN(L)
                If Crosses(ax, ay, bx, by, mLX(a), mLY(a), mLX(b), mLY(b)) Then Exit Function
            Next k
        End If
    Next L
    SlitIsClear = True
End Function

' Do segments ab and cd cross? Touching at a shared end doesn't count.
Private Function Crosses(ByVal ax As Double, ByVal ay As Double, ByVal bx As Double, ByVal by As Double, _
                         ByVal cx As Double, ByVal cy As Double, ByVal dx As Double, ByVal dy As Double) As Boolean
    Crosses = False
    Dim d1 As Double, d2 As Double, d3 As Double, d4 As Double
    Dim sharedEnd As Boolean = (ax = cx And ay = cy) Or (ax = dx And ay = dy) Or (bx = cx And by = cy) Or (bx = dx And by = dy)
    If sharedEnd Then Exit Function
    d1 = Orient(cx, cy, dx, dy, ax, ay)
    d2 = Orient(cx, cy, dx, dy, bx, by)
    d3 = Orient(ax, ay, bx, by, cx, cy)
    d4 = Orient(ax, ay, bx, by, dx, dy)
    Crosses = ((d1 > 0) <> (d2 > 0)) And ((d3 > 0) <> (d4 > 0))
End Function

Private Function Orient(ByVal ax As Double, ByVal ay As Double, ByVal bx As Double, ByVal by As Double, ByVal cx As Double, ByVal cy As Double) As Double
    Orient = (bx - ax) * (cy - ay) - (by - ay) * (cx - ax)
End Function

' Cuts an anticlockwise polygon (which may touch itself along slits) into
' triangles. tri() gets 3 point indices per triangle.
Private Function EarClip(ByRef px() As Double, ByRef py() As Double, ByVal n As Integer, ByRef tri() As Integer, ByRef nt As Integer) As Boolean
    EarClip = False
    Dim nxt() As Integer, prv() As Integer, i As Integer, a As Integer, b As Integer, c As Integer, nLeft As Integer
    Dim p As Integer, isEar As Boolean, guard As Integer, found As Boolean
    ReDim nxt(0 To n - 1): ReDim prv(0 To n - 1)
    ReDim tri(0 To 3 * n)
    For i = 0 To n - 1
        nxt(i) = (i + 1) Mod n
        prv(i) = (i + n - 1) Mod n
    Next i
    Dim reflex As New ArrayList(), entry As Object, live(n-1) As Boolean
    For i=0 To n-1
        live(i)=True
        If Orient(px(prv(i)),py(prv(i)),px(i),py(i),px(nxt(i)),py(nxt(i))) <= 0 Then reflex.Add(i)
    Next i
    nLeft = n
    b = 0
    nt = 0
    Do While nLeft > 3
        found = False
        For guard = 1 To nLeft
            a = prv(b): c = nxt(b)
            If Orient(px(a), py(a), px(b), py(b), px(c), py(c)) > 0.0000000000000001 Then
                ' an ear if no other corner pokes into the triangle (every
                ' corner, since the slits make the polygon touch itself)
                isEar = True
                For Each entry In reflex
                    p=CInt(entry)
                    If live(p) Then
                    If Not (SamePt(px, py, p, a) Or SamePt(px, py, p, b) Or SamePt(px, py, p, c)) Then
                        If Orient(px(a), py(a), px(b), py(b), px(p), py(p)) >= 0 And _
                           Orient(px(b), py(b), px(c), py(c), px(p), py(p)) >= 0 And _
                           Orient(px(c), py(c), px(a), py(a), px(p), py(p)) >= 0 Then
                            isEar = False
                            Exit For
                        End If
                    End If
                    End If
                Next
                If isEar Then
                    tri(3 * nt) = a: tri(3 * nt + 1) = b: tri(3 * nt + 2) = c
                    nt = nt + 1
                    live(b)=False
                    nxt(a) = c: prv(c) = a
                    nLeft = nLeft - 1
                    b = c
                    found = True
                    Exit For
                End If
            End If
            b = nxt(b)
        Next guard
        If Not found Then Exit Function
    Loop
    a = prv(b): c = nxt(b)
    tri(3 * nt) = a: tri(3 * nt + 1) = b: tri(3 * nt + 2) = c
    nt = nt + 1
    EarClip = True
End Function

Private Function SamePt(ByRef px() As Double, ByRef py() As Double, ByVal i As Integer, ByVal j As Integer) As Boolean
    SamePt = (px(i) = px(j) And py(i) = py(j))
End Function

End Class
End Namespace
