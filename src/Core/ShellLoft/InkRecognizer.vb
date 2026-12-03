Option Strict On
Imports System
Namespace SolidCraft.Core
Public Class InkRecognizer
 Public Const Prompt As String = "Did you mean: Rectangle?"
 Public Shared Function Recognize(ByVal points() As Double) As Feature
  If points Is Nothing Then Return Nothing
  If points.Length < 8 Or points.Length Mod 2 <> 0 Then Return Nothing
  Dim n As Integer = points.Length \ 2, i As Integer
  Dim xmin As Double = Double.MaxValue, ymin As Double = Double.MaxValue
  Dim xmax As Double = Double.MinValue, ymax As Double = Double.MinValue
  Dim cx, cy As Double
  ' Ignore the repeated closing point when calculating the centroid.
  If points(0) = points(points.Length - 2) And points(1) = points(points.Length - 1) Then n -= 1
  For i = 0 To n - 1
   Dim x As Double = points(2 * i), y As Double = points(2 * i + 1)
   If Double.IsNaN(x) Or Double.IsInfinity(x) Or Double.IsNaN(y) Or Double.IsInfinity(y) Then Return Nothing
   xmin = Math.Min(xmin, x) : xmax = Math.Max(xmax, x)
   ymin = Math.Min(ymin, y) : ymax = Math.Max(ymax, y)
   cx += x : cy += y
  Next
  cx /= n : cy /= n
  Dim size As Double = Math.Max(xmax - xmin, ymax - ymin)
  If size <= 0 Then Return Nothing
  Dim dx As Double = points(0) - points(points.Length - 2), dy As Double = points(1) - points(points.Length - 1)
  If Math.Sqrt(dx * dx + dy * dy) > 0.1 * size Then Return Nothing
  Dim radii(n - 1) As Double, mean As Double
  For i = 0 To n - 1
   dx = points(2 * i) - cx : dy = points(2 * i + 1) - cy
   radii(i) = Math.Sqrt(dx * dx + dy * dy) : mean += radii(i)
  Next
  mean /= n
  Dim circle As Boolean = True, rectangle As Boolean = True
  For i = 0 To n - 1
   If Math.Abs(radii(i) - mean) > 0.08 * mean Then circle = False
   Dim edge As Double = Math.Min(Math.Min(points(2 * i) - xmin, xmax - points(2 * i)), Math.Min(points(2 * i + 1) - ymin, ymax - points(2 * i + 1)))
   If edge > 0.1 * size Then rectangle = False
  Next
  Dim f As New Feature()
  f.Info = "ink"
  If circle Then
   f.Kind = 2 : f.X = cx : f.Y = cy : f.P1 = mean
  ElseIf rectangle And xmax > xmin And ymax > ymin Then
   f.Kind = 1 : f.X = xmin : f.Y = ymin : f.P1 = xmax - xmin : f.P2 = ymax - ymin
  Else
   Return Nothing
  End If
  Return f
 End Function
End Class
End Namespace
