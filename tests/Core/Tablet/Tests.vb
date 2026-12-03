Imports System
Imports SolidCraft.Core.Tablet
Public Class TabletTests
 <Test()> Public Sub SyntheticDigits()
  Dim d As Integer, i As Integer
  For d = 0 To 9
   Dim stroke() As Double = DigitTemplates.GetDigit(d)
   For i = 0 To stroke.Length-1 Step 2
    stroke(i) = stroke(i)*7+31 : stroke(i+1) = stroke(i+1)*7-12
   Next
   If DigitRecognizer.Recognize(stroke) <> d Then Throw New Exception("Digit " & d)
  Next
 End Sub
 <Test()> Public Sub RejectEmptyPen()
  Try
   DigitRecognizer.Recognize(New Double() {0,0,0,0})
  Catch ex As ArgumentException
   Return
  End Try
  Throw New Exception("Stationary pen accepted")
 End Sub
 <Test()> Public Sub ParseRemoteStroke()
  Dim points() As Double = DigitRecognizer.Parse("0,1;2,3")
  If points.Length <> 4 OrElse points(3) <> 3 Then Throw New Exception("Remote stroke")
 End Sub
End Class
