Option Strict On
Imports System
Imports System.Collections
Imports System.Globalization
Namespace SolidCraft.Core
Public Class Shell
 ' A single floor hole is an annular cap, never a coincident boolean solid.
 ' Passing the hole before or after Shell deliberately gives the same unthickened wall.
 Public Shared Function Build(ByVal sketch As Feature, ByVal extrude As Feature, ByVal feature As Feature, Optional ByVal hole As Feature = Nothing, Optional ByVal precedingFinish As Feature = Nothing) As Mesh
  If Not hole Is Nothing Then
   If hole.P2 <> 0 Or hole.P3 >= 2 Then
    Dim holes As New ArrayList()
    holes.Add(hole)
    Return FloorHoles.Build(sketch, extrude, feature, holes, precedingFinish)
   End If
  End If
  If extrude.Kind <> 3 Then Throw New ArgumentException("Shell works on extrudes. " & extrude.Name & " is a revolve.")
  If Not precedingFinish Is Nothing Then Throw New ArgumentException("Shell can't remove a filleted face. Move " & feature.Name & " above " & precedingFinish.Name & ".")
  Dim t As Double = feature.P1, d As Double = extrude.P1
  Dim limit As Double = sketch.P1
  If sketch.Kind = 1 Then limit = Math.Min(sketch.P1, sketch.P2) / 2
  If t <= 0 Or t >= limit Or t >= d Or (feature.P2 = 1 And 2 * t >= d) Then
   Throw New ArgumentException("The wall is too thick. " & feature.Name & " needs a wall thinner than half the narrowest side (" & limit.ToString("G", CultureInfo.InvariantCulture) & " mm).")
  End If
  If sketch.Kind <> 1 And sketch.Kind <> 2 Then Throw New ArgumentException("Shell works on rectangle or circle sketches.")
  Dim cx As Double = sketch.X, cy As Double = sketch.Y
  If sketch.Kind = 1 Then
   cx += sketch.P1 / 2 : cy += sketch.P2 / 2
  End If
  If Not hole Is Nothing Then
   cx = hole.X : cy = hole.Y
   If hole.P1 <= 0 Or hole.P2 <> 0  Then Throw New ArgumentException("Shell floor holes must be through holes.")
  End If
  Dim outer() As Double, inner() As Double, angles() As Double = Nothing
  If sketch.Kind = 2 Then
   ReDim angles(Outline.CircleSegments - 1)
   Dim i As Integer
   For i = 0 To angles.Length - 1
    angles(i) = 2 * Math.PI * i / angles.Length
   Next
   outer = CircleRays(sketch, 0, angles, cx, cy)
   inner = CircleRays(sketch, t, angles, cx, cy)
  Else
   outer = Outline.Polygon(sketch, 0, 4) : inner = Outline.Polygon(sketch, t, 4)
   Dim count As Integer = 0
   If Not hole Is Nothing Then count = Outline.CircleSegments
   angles = Outline.Angles(outer, inner, cx, cy, count)
   outer = Outline.Rays(outer, angles, cx, cy) : inner = Outline.Rays(inner, angles, cx, cy)
  End If
  Dim n As Integer = outer.Length \ 2
  Dim m As New MeshWriter()
  Dim z As Double = sketch.Z
  Dim o0 As Integer = m.Ring(outer, z), ot As Integer = m.Ring(outer, z + d)
  Dim ib As Integer = m.Ring(inner, z + t), it As Integer
  Dim top As Double = z + d
  If feature.P2 = 1 Then top -= t
  it = m.Ring(inner, top)
  m.Band(o0, ot, n, False) : m.Band(ib, it, n, True)
  If feature.P2 = 1 And hole Is Nothing Then
   m.Cap(ot, n, cx, cy, z + d, False)
   m.Cap(it, n, cx, cy, top, True)
  ElseIf feature.P2 <> 1 Then
   m.Band(ot, it, n, False)
  End If
  If hole Is Nothing Then
   m.Cap(o0, n, cx, cy, z, True) : m.Cap(ib, n, cx, cy, z + t, False)
  Else
   Dim hp(outer.Length - 1) As Double
   Dim i As Integer
   For i = 0 To n - 1
    hp(2 * i) = cx + hole.P1 / 2 * Math.Cos(angles(i))
    hp(2 * i + 1) = cy + hole.P1 / 2 * Math.Sin(angles(i))
    Dim dx As Double = inner(2 * i) - cx, dy As Double = inner(2 * i + 1) - cy
    If Math.Sqrt(dx * dx + dy * dy) <= hole.P1 / 2 Then Throw New ArgumentException("The floor hole must lie inside the pocket.")
   Next
   Dim hb As Integer = m.Ring(hp, z), ht As Integer = m.Ring(hp, z + t)
   m.Band(o0, hb, n, True) : m.Band(ib, ht, n, False) : m.Band(hb, ht, n, True)
   If feature.P2 = 1 Then
    Dim hr As Integer = m.Ring(hp, top), hu As Integer = m.Ring(hp, z + d)
    m.Band(ot, hu, n, False) : m.Band(it, hr, n, True) : m.Band(hr, hu, n, True)
   End If
  End If
  Return m.Finish()
 End Function
 Private Shared Function CircleRays(ByVal sketch As Feature, ByVal inset As Double, ByVal angles() As Double, ByVal cx As Double, ByVal cy As Double) As Double()
  Dim result(angles.Length * 2 - 1) As Double, i As Integer
  Dim ox As Double = cx - sketch.X, oy As Double = cy - sketch.Y, radius As Double = sketch.P1 - inset
  If ox * ox + oy * oy >= radius * radius Then Throw New ArgumentException("The floor hole must lie inside the pocket.")
  For i = 0 To angles.Length - 1
   Dim dx As Double = Math.Cos(angles(i)), dy As Double = Math.Sin(angles(i))
   Dim dot As Double = ox * dx + oy * dy
   Dim distance As Double = -dot + Math.Sqrt(dot * dot + radius * radius - ox * ox - oy * oy)
   result(2 * i) = cx + distance * dx : result(2 * i + 1) = cy + distance * dy
  Next
  Return result
 End Function
End Class
End Namespace
