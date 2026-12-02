Option Strict On
Imports System
Namespace SolidCraft.Core
Public Class Loft
 Public Const SampleCount As Integer = 64
 Public Shared Function Sample(ByVal sketch As Feature) As Double()
  If sketch.Kind = 2 Then
   If sketch.P1 <= 0 Or Double.IsNaN(sketch.P1) Or Double.IsInfinity(sketch.P1) Then Throw New ArgumentException("The sketches overlap in a way SolidCraft XP can't loft.")
   Return Outline.Polygon(sketch, 0, SampleCount)
  End If
  If sketch.Kind <> 1 Or sketch.P1 <= 0 Or sketch.P2 <= 0 Or sketch.P3 < 0 Or sketch.P3 > Math.Min(sketch.P1, sketch.P2) / 2 Then Throw New ArgumentException("The sketches overlap in a way SolidCraft XP can't loft.")
  ' Start at +X midpoint. Each quadrant has 16 perimeter intervals;
  ' sharp corners get a proportional integral allocation on either side.
  Dim p(127) As Double
  Dim cx As Double = sketch.X + sketch.P1 / 2, cy As Double = sketch.Y + sketch.P2 / 2
  If sketch.P3 > 0 Then
   Dim poly() As Double = Outline.Polygon(sketch, 0, 64)
   Dim walk(poly.Length + 3) As Double
   walk(0) = cx + sketch.P1 / 2 : walk(1) = cy
   Array.Copy(poly, 0, walk, 2, poly.Length)
   walk(walk.Length - 2) = walk(0) : walk(walk.Length - 1) = cy
   Dim lengths(walk.Length \ 2 - 1) As Double, i As Integer
   For i = 1 To lengths.Length - 1
    Dim dx As Double = walk(2 * i) - walk(2 * i - 2), dy As Double = walk(2 * i + 1) - walk(2 * i - 1)
    lengths(i) = lengths(i - 1) + Math.Sqrt(dx * dx + dy * dy)
   Next
   Dim edge As Integer = 1
   For i = 0 To 63
    Dim distance As Double = lengths(lengths.Length - 1) * i / 64
    Do While lengths(edge) < distance
     edge += 1
    Loop
    Dim fraction As Double = (distance - lengths(edge - 1)) / (lengths(edge) - lengths(edge - 1))
    p(2 * i) = walk(2 * edge - 2) + fraction * (walk(2 * edge) - walk(2 * edge - 2))
    p(2 * i + 1) = walk(2 * edge - 1) + fraction * (walk(2 * edge + 1) - walk(2 * edge - 1))
   Next
   Return p
  End If
  Dim first As Integer = CInt(Math.Round(16 * sketch.P2 / (sketch.P1 + sketch.P2)))
  first = Math.Max(1, Math.Min(15, first))
  Dim q, j, k As Integer
  For q = 0 To 3
   For j = 0 To 15
    Dim x, y As Double
    If j <= first Then
     x = sketch.P1 / 2 : y = sketch.P2 / 2 * j / first
    Else
     x = sketch.P1 / 2 * (16 - j) / (16 - first) : y = sketch.P2 / 2
    End If
    Select Case q
     Case 1
      ' Walk from top midpoint to left midpoint.
      If j <= 16 - first Then
       x = -sketch.P1 / 2 * j / (16 - first) : y = sketch.P2 / 2
      Else
       x = -sketch.P1 / 2 : y = sketch.P2 / 2 * (16 - j) / first
      End If
     Case 2
      x = -x : y = -y
     Case 3
      If j <= 16 - first Then
       x = sketch.P1 / 2 * j / (16 - first) : y = -sketch.P2 / 2
      Else
       x = sketch.P1 / 2 : y = -sketch.P2 / 2 * (16 - j) / first
      End If
    End Select
    k = 2 * (q * 16 + j) : p(k) = cx + x : p(k + 1) = cy + y
   Next
  Next
  Return p
 End Function
 Public Shared Function Build(ByVal first As Feature, ByVal second As Feature, ByVal feature As Feature) As Mesh
  Dim firstInvalid As Boolean = first.Kind <> 1 And first.Kind <> 2
  Dim secondInvalid As Boolean = second.Kind <> 1 And second.Kind <> 2
  If firstInvalid Or secondInvalid Then Throw New ArgumentException("Loft needs two sketches.")
  If first.Z = second.Z Then Throw New ArgumentException("Loft needs two sketches at different heights.")
  If first.Z > second.Z Then
   Dim swap As Feature = first : first = second : second = swap
  End If
  Dim a() As Double = Sample(first), b() As Double = Sample(second)
  Dim m As New MeshWriter()
  Dim ra As Integer = m.Ring(a, first.Z), rb As Integer = m.Ring(b, second.Z)
  m.Band(ra, rb, 64, False)
  Dim ax As Double = first.X, ay As Double = first.Y, bx As Double = second.X, by As Double = second.Y
  If first.Kind = 1 Then
   ax += first.P1 / 2 : ay += first.P2 / 2
  End If
  If second.Kind = 1 Then
   bx += second.P1 / 2 : by += second.P2 / 2
  End If
  m.Cap(ra, 64, ax, ay, first.Z, True) : m.Cap(rb, 64, bx, by, second.Z, False)
  Return m.Finish()
 End Function
End Class
End Namespace
