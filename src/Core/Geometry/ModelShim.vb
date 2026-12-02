' Lane-private shim: DELETE when merging with lane A Model.
Imports System.Collections
Public Class Part
 Public Title As String = ""
 Public Edition As String = "Professional"
 Public Features As New ArrayList
 Public ReadOnly Property Count() As Integer
  Get
   Return Features.Count
  End Get
 End Property
End Class
Public Class Feature
 Public Kind, Ref As Integer
 Public Name As String = ""
 Public X, Y, Z, P1, P2, P3, R1, R2, R3 As Double
 Public Suppressed As Boolean
 Public Info As String = ""
 Public Extra As New Hashtable
End Class
