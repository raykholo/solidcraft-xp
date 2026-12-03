Option Strict On
Imports System
Imports System.Collections
Namespace SolidCraft.Core
Public Class Outline
 Public Const CircleSegments As Integer = 131072
 Public Const CornerSegments As Integer = 32
 Public Shared Function Polygon(ByVal s As Feature, ByVal inset As Double, ByVal count As Integer) As Double()
  Dim pts As New ArrayList()
  Dim i, j As Integer
  Dim cx As Double = s.X, cy As Double = s.Y
  If s.Kind = 2 Then
   For i = 0 To count - 1
    pts.Add(cx + (s.P1 - inset) * Math.Cos(2 * Math.PI * i / count))
    pts.Add(cy + (s.P1 - inset) * Math.Sin(2 * Math.PI * i / count))
   Next
  Else
   Dim w As Double = s.P1 / 2 - inset, h As Double = s.P2 / 2 - inset
   cx += s.P1 / 2 : cy += s.P2 / 2
   Dim r As Double = Math.Max(0, s.P3 - inset)
   For i = 0 To 3
    Dim sx As Double = 1, sy As Double = 1
    If i = 1 Or i = 2 Then sx = -1
    If i >= 2 Then sy = -1
    If r = 0 Then
     pts.Add(cx + sx * w) : pts.Add(cy + sy * h)
    Else
     For j = 0 To CornerSegments
      Dim a As Double = (i + CDbl(j) / CornerSegments) * Math.PI / 2
      pts.Add(cx + sx * (w - r) + r * Math.Cos(a))
      pts.Add(cy + sy * (h - r) + r * Math.Sin(a))
     Next
    End If
   Next
  End If
  Return DirectCast(pts.ToArray(GetType(Double)), Double())
 End Function
 ' Intersect a convex outline with rays; union of vertex angles retains every corner.
 Public Shared Function Rays(ByVal p() As Double, ByVal angles() As Double, ByVal cx As Double, ByVal cy As Double) As Double()
  Dim result(angles.Length * 2 - 1) As Double
  Dim i, j, k As Integer
  For i = 0 To angles.Length - 1
   Dim dx As Double = Math.Cos(angles(i)), dy As Double = Math.Sin(angles(i))
   Dim best As Double = Double.MaxValue
   For j = 0 To p.Length - 1 Step 2
    k = (j + 2) Mod p.Length
    Dim ex As Double = p(k) - p(j), ey As Double = p(k + 1) - p(j + 1)
    Dim den As Double = dx * ey - dy * ex
    If Math.Abs(den) > 0.000000000001 Then
     Dim t As Double = ((p(j) - cx) * ey - (p(j + 1) - cy) * ex) / den
     Dim u As Double = ((p(j) - cx) * dy - (p(j + 1) - cy) * dx) / den
     If t > 0 And u >= -0.000000001 And u <= 1.000000001 Then best = Math.Min(best, t)
    End If
   Next
   If best = Double.MaxValue Then Throw New ArgumentException("The sketches overlap in a way SolidCraft XP can't loft.")
   result(2 * i) = cx + best * dx : result(2 * i + 1) = cy + best * dy
  Next
  Return result
 End Function
 Public Shared Function Angles(ByVal a() As Double, ByVal b() As Double, ByVal cx As Double, ByVal cy As Double, ByVal circleCount As Integer) As Double()
  Dim values As New SortedList()
  Dim p() As Double
  Dim pass, i As Integer
  For pass = 0 To 1
   p = a
   If pass = 1 Then p = b
   For i = 0 To p.Length - 1 Step 2
    Dim angle As Double = Math.Atan2(p(i + 1) - cy, p(i) - cx)
    values(angle) = angle
   Next
  Next
  For i = 0 To circleCount - 1
   Dim angle As Double = 2 * Math.PI * i / circleCount - Math.PI
   values(angle) = angle
  Next
  Dim clean As New ArrayList()
  Dim last As Double = -100
  Dim item As Object
  For Each item In values.Values
   Dim angle As Double = CDbl(item)
   If angle - last > 0.0000000001 Then
    clean.Add(angle) : last = angle
   End If
  Next
  If clean.Count > 1 Then
   If CDbl(clean(0)) + 2 * Math.PI - CDbl(clean(clean.Count - 1)) < 0.0000000001 Then clean.RemoveAt(clean.Count - 1)
  End If
  Return DirectCast(clean.ToArray(GetType(Double)), Double())
 End Function
End Class
End Namespace
