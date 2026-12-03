Option Strict On
Imports System
Imports System.Globalization
Namespace SolidCraft.Core.Tablet
Public Class DigitRecognizer
 Public Shared Function Parse(ByVal text As String) As Double()
  Dim values As New System.Collections.ArrayList()
  Dim pair As String
  For Each pair In text.Split(";"c)
   Dim xy() As String = pair.Split(","c)
   If xy.Length <> 2 Then Throw New FormatException("Use x,y;x,y points.")
   Dim value As String
   For Each value In xy
    Dim number As Double = Double.Parse(value, CultureInfo.InvariantCulture)
    If Double.IsNaN(number) Or Double.IsInfinity(number) Then Throw New FormatException("Finite points required.")
    values.Add(number)
   Next
  Next
  Return CType(values.ToArray(GetType(Double)), Double())
 End Function
 Public Shared Function Normalize(ByVal points() As Double) As Double()
  If points Is Nothing OrElse points.Length < 4 OrElse points.Length Mod 2 <> 0 Then Throw New ArgumentException("Draw a digit first.")
  Dim i As Integer, length As Double, xmin As Double = Double.MaxValue, ymin As Double = Double.MaxValue
  Dim xmax As Double = Double.MinValue, ymax As Double = Double.MinValue
  For i = 0 To points.Length - 1 Step 2
   If Double.IsNaN(points(i)) Or Double.IsInfinity(points(i)) Or Double.IsNaN(points(i+1)) Or Double.IsInfinity(points(i+1)) Then Throw New ArgumentException("Finite points required.")
   xmin = Math.Min(xmin, points(i)) : xmax = Math.Max(xmax, points(i))
   ymin = Math.Min(ymin, points(i+1)) : ymax = Math.Max(ymax, points(i+1))
   If i > 0 Then length += Distance(points(i-2), points(i-1), points(i), points(i+1))
  Next
  If length = 0 Then Throw New ArgumentException("Draw a digit first.")
  Dim result(63) As Double, segment As Integer = 2, walked As Double, scale As Double = Math.Max(xmax-xmin, ymax-ymin)
  For i = 0 To 31
   Dim target As Double = length * i / 31
   Dim span As Double = Distance(points(segment-2), points(segment-1), points(segment), points(segment+1))
   While segment < points.Length - 2 AndAlso walked + span < target
    walked += span : segment += 2
    span = Distance(points(segment-2), points(segment-1), points(segment), points(segment+1))
   End While
   Dim fraction As Double = 0
   If span > 0 Then fraction = (target-walked)/span
   result(2*i) = (points(segment-2) + fraction*(points(segment)-points(segment-2))-xmin)/scale
   result(2*i+1) = (points(segment-1) + fraction*(points(segment+1)-points(segment-1))-ymin)/scale
  Next
  Return result
 End Function
 Private Shared Function Distance(ByVal x As Double, ByVal y As Double, ByVal a As Double, ByVal b As Double) As Double
  Return Math.Sqrt((x-a)*(x-a)+(y-b)*(y-b))
 End Function
 Public Shared Function Recognize(ByVal points() As Double) As Integer
  Dim input() As Double = Normalize(points), best As Double = Double.MaxValue, digit As Integer = -1, d As Integer, i As Integer
  For d = 0 To 9
   Dim template() As Double = Normalize(DigitTemplates.GetDigit(d)), score As Double
   score = 0
   For i = 0 To input.Length-1
    score += (input(i)-template(i))*(input(i)-template(i))
   Next
   If score < best Then best = score : digit = d
  Next
  If best / 64 > 0.08 Then Return -1
  Return digit
 End Function
End Class
End Namespace
