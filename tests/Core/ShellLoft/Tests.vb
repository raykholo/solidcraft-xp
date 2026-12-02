Option Strict On
Imports System
Imports System.Collections
Imports SolidCraft.Core
Public Class ShellLoftTests
 Private count, failures As Integer
 Private Sub Assert(ByVal ok As Boolean, ByVal message As String)
  count += 1
  Console.WriteLine("check " & count & ": " & message)
  If Not ok Then
   failures += 1 : Console.WriteLine("FAIL: " & message)
  End If
 End Sub
 Private Sub Near(ByVal actual As Double, ByVal expected As Double, ByVal tolerance As Double, ByVal name As String)
  Assert(Math.Abs(actual - expected) <= tolerance * Math.Abs(expected), name & " actual=" & actual & " expected=" & expected)
 End Sub
 Private Function F(ByVal kind As Integer, ByVal p1 As Double, Optional ByVal p2 As Double = 0, Optional ByVal z As Double = 0) As Feature
  Dim a As New Feature()
  a.Kind = kind : a.P1 = p1 : a.P2 = p2 : a.Z = z : a.Name = "Feature1"
  Return a
 End Function
 ' Independent scalar triple product; no production volume or topology helper.
 Private Function Volume(ByVal m As Mesh) As Double
  Dim sum, correction As Double
  Dim i As Integer
  For i = 0 To m.Triangles.Length - 1 Step 3
   Dim a As Integer = 3 * m.Triangles(i), b As Integer = 3 * m.Triangles(i + 1), c As Integer = 3 * m.Triangles(i + 2)
   Dim v() As Double = m.Vertices
   Dim term As Double = (v(a) * (v(b + 1) * v(c + 2) - v(b + 2) * v(c + 1)) + v(a + 1) * (v(b + 2) * v(c) - v(b) * v(c + 2)) + v(a + 2) * (v(b) * v(c + 1) - v(b + 1) * v(c))) / 6
   Dim y As Double = term - correction, t As Double = sum + y
   correction = (t - sum) - y : sum = t
  Next
  Return sum
 End Function
 Private Sub Topology(ByVal m As Mesh, ByVal euler As Integer)
  Dim edges(m.Triangles.Length - 1) As Long
  Dim i, j As Integer
  For i = 0 To m.Triangles.Length - 1 Step 3
   For j = 0 To 2
    Dim a As Integer = m.Triangles(i + j), b As Integer = m.Triangles(i + (j + 1) Mod 3)
    Dim key As Long = CLng(Math.Min(a, b)) * (m.Vertices.Length \ 3) + Math.Max(a, b)
    edges(i + j) = 2 * key
    If a > b Then edges(i + j) += 1
   Next
  Next
  Array.Sort(edges)
  Dim closed As Boolean = True
  For i = 0 To edges.Length - 1 Step 2
   If edges(i) Mod 2 <> 0 Or edges(i + 1) <> edges(i) + 1 Then closed = False
   If i > 0 Then
    If edges(i) \ 2 = edges(i - 1) \ 2 Then closed = False
   End If
  Next
  Assert(closed, "opposite edge pairs")
  Assert(m.Vertices.Length \ 3 - edges.Length \ 2 + m.Triangles.Length \ 3 = euler, "Euler " & euler)
 End Sub
 Private Function Area(ByVal p() As Double) As Double
  Dim sum As Double, i, j As Integer
  For i = 0 To p.Length - 1 Step 2
   j = (i + 2) Mod p.Length
   sum += p(i) * p(j + 1) - p(j) * p(i + 1)
  Next
  Return sum / 2
 End Function
 Private Sub ShellTests()
  Dim s As Feature = F(1, 40, 30), ex As Feature = F(3, 20), sh As Feature = F(30, 2)
  sh.Name = "Shell1"
  Dim m As Mesh = Shell.Build(s, ex, sh)
  Near(Volume(m), 7152, 0.000000001, "open box") : Topology(m, 2)
  sh.P2 = 1 : m = Shell.Build(s, ex, sh)
  Near(Volume(m), 24000 - 36 * 26 * 16, 0.000000001, "closed box") : Topology(m, 4)
  sh.P2 = 0
  Dim r As Integer
  For r = 1 To 5 Step 4
   s.P3 = r : m = Shell.Build(s, ex, sh)
   Dim quarter As Double = Outline.CornerSegments * Math.Sin(Math.PI / (2 * Outline.CornerSegments)) / 2
   Dim ao As Double = 1200 - (4 - 4 * quarter) * r * r
   Dim ri As Double = Math.Max(r - 2, 0), ai As Double = 936 - (4 - 4 * quarter) * ri * ri
   Near(Volume(m), ao * 20 - ai * 18, 0.000000001, "rounded polygon " & r) : Topology(m, 2)
  Next
  s = F(2, 15) : m = Shell.Build(s, ex, sh)
  Near(Volume(m), Math.PI * (225 * 20 - 169 * 18), 0.000000001, "cylinder") : Topology(m, 2)
  s = F(1, 40, 30)
  Dim hole As Feature = F(5, 6) : hole.X = 20 : hole.Y = 15
  m = Shell.Build(s, ex, sh, hole)
  Near(Volume(m), 7152 - Math.PI * 9 * 2, 0.000000001, "floor hole") : Topology(m, 0)
  Dim part As New Part()
  s = F(1, 40, 30) : ex.Ref = 1 : sh.Ref = 2 : hole.Ref = 2
  part.Features.Add(s) : part.Features.Add(ex) : part.Features.Add(hole) : part.Features.Add(sh)
  Near(Volume(ShellLoftBuilder.Build(part, 4)), Volume(m), 0.000000001, "hole before shell")
  part.Features(2) = sh : part.Features(3) = hole
  Near(Volume(ShellLoftBuilder.Build(part, 3)), Volume(m), 0.000000001, "hole after shell")
  Dim circleSketch As Feature = F(2, 15), circleHole As Feature = F(5, 6)
  m = Shell.Build(circleSketch, ex, sh, circleHole)
  Near(Volume(m), Math.PI * (225 * 20 - 169 * 18 - 9 * 2), 0.000000001, "circular floor hole") : Topology(m, 0)
  sh.P2 = 1 : m = Shell.Build(s, ex, sh, hole)
  Near(Volume(m), 9024 - Math.PI * 9 * 4, 0.000000001, "closed shell through hole") : Topology(m, 0)
  sh.P2 = 0
  Dim thickness As Integer
  For thickness = 15 To 20 Step 5
   sh.P1 = thickness
   Try
    m = Shell.Build(s, ex, sh) : Assert(False, "thickness refusal")
   Catch err As ArgumentException
    Assert(err.Message = "The wall is too thick. Shell1 needs a wall thinner than half the narrowest side (15 mm).", "thickness message")
   End Try
  Next
  sh.P1 = 2
  Dim finish As Feature = F(6, 1) : finish.Name = "Fillet1"
  Try
   m = Shell.Build(s, ex, sh, Nothing, finish) : Assert(False, "fillet refusal")
  Catch err As ArgumentException
   Assert(err.Message = "Shell can't remove a filleted face. Move Shell1 above Fillet1.", "fillet message")
  End Try
  ex.Kind = 4 : ex.Name = "Revolve1"
  Try
   m = Shell.Build(s, ex, sh) : Assert(False, "revolve refusal")
  Catch err As ArgumentException
   Assert(err.Message = "Shell works on extrudes. Revolve1 is a revolve.", "revolve message")
  End Try
 End Sub
 Private Sub MoreHoles()
  Dim s As Feature=F(1,40,30), ex As Feature=F(3,20), sh As Feature=F(30,2)
  Dim h As Feature=F(5,2), h2 As Feature=F(5,2), holes As New ArrayList()
  h.X=12 : h.Y=15 : h2.X=28 : h2.Y=15
  holes.Add(h) : holes.Add(h2)
  Dim area As Double=FloorArea(), m As Mesh
  m=FloorHoles.Build(s,ex,sh,holes,Nothing)
  Near(Volume(m),7152-2*area*2,0.000000001,"two holes") : Topology(m,-2)
  holes.RemoveAt(1)
  h.X=20 : h.P3=4 : h.R1=16 : h.R3=23
  m=FloorHoles.Build(s,ex,sh,holes,Nothing)
  Near(Volume(m),7152-4*area*2,0.000000001,"bolt circle") : Topology(m,-6)
  h.X=10 : h.P3=3 : h.R1=0 : h.R2=10 : h.R3=0
  m=FloorHoles.Build(s,ex,sh,holes,Nothing)
  Near(Volume(m),7152-3*area*2,0.000000001,"row") : Topology(m,-4)
  h.X=20 : h.P3=0 : h.P2=0.75
  m=Shell.Build(s,ex,sh,h)
  Near(Volume(m),7152-area*0.75,0.000000001,"blind floor") : Topology(m,2)
  h.P2=5 : m=Shell.Build(s,ex,sh,h)
  Near(Volume(m),7152-area*2,0.000000001,"deep blind floor") : Topology(m,0)
  h.X=2
  Try
   m=Shell.Build(s,ex,sh,h) : Assert(False,"wall refusal")
  Catch err As ArgumentException
   Assert(err.Message="The floor hole must lie inside the pocket.","wall refusal")
  End Try
 End Sub
 Private Function FloorArea() As Double
  Return 64*Math.Sin(2*Math.PI/64)/2
 End Function
 Private Sub LoftCase(ByVal a As Feature, ByVal b As Feature)
  Dim loftFeature As Feature = F(31, 0)
  Dim m As Mesh = Loft.Build(a, b, loftFeature), pa() As Double = Loft.Sample(a), pb() As Double = Loft.Sample(b), midpoint(127) As Double
  Dim i As Integer
  For i = 0 To 127
   midpoint(i) = (pa(i) + pb(i)) / 2
  Next
  Dim expected As Double = (b.Z - a.Z) / 6 * (Area(pa) + 4 * Area(midpoint) + Area(pb))
  Near(Volume(m), expected, 0.001, "loft prismatoid") : Topology(m, 2)
  Near(Volume(Loft.Build(b, a, loftFeature)), Volume(m), 0.000000001, "reverse loft")
  ' Independent signed tetrahedra with origin shifted to first cap centre.
  Dim shifted As New Mesh() : shifted.Vertices = DirectCast(m.Vertices.Clone(), Double()) : shifted.Triangles = m.Triangles
  For i = 0 To shifted.Vertices.Length - 1 Step 3
   shifted.Vertices(i) -= 3 : shifted.Vertices(i + 1) += 7 : shifted.Vertices(i + 2) -= 11
  Next
  Near(Volume(shifted), Volume(m), 0.000000001, "divergence origin invariance")
  Dim axis As Integer
  For axis = 0 To 2
   Dim lo As Double = Double.MaxValue, hi As Double = Double.MinValue
   For i = axis To m.Vertices.Length - 1 Step 3
    lo = Math.Min(lo, m.Vertices(i)) : hi = Math.Max(hi, m.Vertices(i))
   Next
   Dim expectedLo As Double = a.Z, expectedHi As Double = b.Z
   If axis < 2 Then
    expectedLo = Double.MaxValue : expectedHi = Double.MinValue
    For i = axis To 127 Step 2
     expectedLo = Math.Min(expectedLo, Math.Min(pa(i), pb(i))) : expectedHi = Math.Max(expectedHi, Math.Max(pa(i), pb(i)))
    Next
   End If
   Assert(lo = expectedLo And hi = expectedHi, "loft bounds")
  Next
 End Sub
 Private Sub LoftTests()
  Dim a As Feature = F(2, 10), b As Feature = F(2, 5, 0, 20), lf As Feature = F(31, 0)
  Dim actual As Double = Volume(Loft.Build(a, b, lf))
  Dim factor As Double = 32 * Math.Sin(2 * Math.PI / 64)
  Near(actual, 20.0 / 3 * factor * 175, 0.000000001, "64-gon frustum")
  Near(actual, 20.0 / 3 * Math.PI * 175, 0.005, "analytic frustum")
  LoftCase(a, b)
  a = F(1, 40, 20) : b = F(1, 20, 40, 30) : LoftCase(a, b)
  a = F(1, 30, 30) : b = F(2, 10, 0, 25) : LoftCase(a, b)
  a.P3 = 3 : LoftCase(a, b)
  a = F(2, 10) : b = F(1, 30, 30, 25) : LoftCase(a, b)
  Dim mode As Integer
  For mode = 0 To 2
   a = F(1, 10, 10) : b = F(2, 5, 0, 10)
   Dim message As String = "Loft needs two sketches at different heights."
   If mode = 0 Then b.Z = 0
   If mode = 1 Then
    a.Kind = 3 : message = "Loft needs two sketches."
   End If
   If mode = 2 Then
    a.P1 = -1 : message = "The sketches overlap in a way SolidCraft XP can't loft."
   End If
   Try
    Dim m As Mesh = Loft.Build(a, b, lf) : Assert(False, "loft refusal")
   Catch err As ArgumentException
    Assert(err.Message = message, "loft refusal message")
   End Try
  Next
 End Sub
 Private Sub InkTests()
  Dim p(256) As Double, i As Integer
  For i = 0 To 127
   Dim angle As Double = 2 * Math.PI * i / 128, radius As Double = 10 * (1 + 0.03 * Math.Sin(7 * angle))
   p(2 * i) = radius * Math.Cos(angle) : p(2 * i + 1) = radius * Math.Sin(angle)
  Next
  ReDim Preserve p(257) : p(256) = p(0) : p(257) = p(1)
  Dim ink As Feature = InkRecognizer.Recognize(p)
  Assert(Not ink Is Nothing AndAlso ink.Kind = 2 AndAlso ink.Info = "ink", "jitter circle")
  Dim square As Feature = F(1, 20, 10), outlinePoints() As Double = Loft.Sample(square)
  ReDim Preserve outlinePoints(129) : outlinePoints(128) = outlinePoints(0) : outlinePoints(129) = outlinePoints(1)
  ink = InkRecognizer.Recognize(outlinePoints)
  Assert(Not ink Is Nothing AndAlso ink.Kind = 1 AndAlso ink.P1 = 20 AndAlso ink.P2 = 10, "ink rectangle")
  Assert(InkRecognizer.Recognize(New Double() {0, 0, 10, 0, 4, 6, 10, 10, 0, 10, 0, 0}) Is Nothing, "scribble prompts")
  Assert(InkRecognizer.Recognize(New Double() {0, 0, 1, 0, 1, 1, 0, 1}) Is Nothing, "open stroke")
 End Sub
 <Test()> Public Sub AllShellLoftChecks()
  ShellTests() : MoreHoles() : LoftTests() : InkTests()
  Console.WriteLine("Tests run: " & count & ", Failures: " & failures)
  If failures <> 0 Then Throw New Exception(CStr(failures) & " shell/loft failures")
 End Sub
End Class
