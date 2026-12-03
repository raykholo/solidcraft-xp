Option Strict On
Namespace SolidCraft.Core.Tablet
Public Class DigitTemplates
 Public Shared Function GetDigit(ByVal digit As Integer) As Double()
  Select Case digit
   Case 0 : Return New Double() {2, 0, 0, 2, 0, 8, 2, 10, 6, 10, 8, 8, 8, 2, 6, 0, 2, 0}
   Case 1 : Return New Double() {2, 2, 4, 0, 4, 10}
   Case 2 : Return New Double() {0, 2, 2, 0, 6, 0, 8, 2, 8, 4, 0, 10, 8, 10}
   Case 3 : Return New Double() {0, 0, 8, 0, 4, 5, 8, 6, 8, 8, 6, 10, 0, 10}
   Case 4 : Return New Double() {6, 10, 6, 0, 0, 6, 8, 6}
   Case 5 : Return New Double() {8, 0, 0, 0, 0, 5, 6, 5, 8, 7, 8, 9, 6, 10, 0, 10}
   Case 6 : Return New Double() {8, 0, 2, 0, 0, 4, 0, 8, 2, 10, 6, 10, 8, 8, 8, 6, 6, 4, 0, 4}
   Case 7 : Return New Double() {0, 0, 8, 0, 2, 10}
   Case 8 : Return New Double() {4, 5, 0, 2, 2, 0, 6, 0, 8, 2, 4, 5, 0, 8, 2, 10, 6, 10, 8, 8, 4, 5}
   Case 9 : Return New Double() {8, 6, 2, 6, 0, 4, 0, 2, 2, 0, 6, 0, 8, 2, 8, 8, 6, 10, 0, 10}
  End Select
  Throw New System.ArgumentOutOfRangeException("digit")
 End Function
End Class
End Namespace
