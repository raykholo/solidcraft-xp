Imports System.Collections
Public Class Feature
    Public Kind As Integer
    Public Name As String = ""
    Public X, Y, Z, P1, P2, P3 As Double
    Public Ref As Integer
    Public Suppressed As Boolean
    Public Info As String = ""
    Public R1, R2, R3 As Double
    Public Extra As New Hashtable()
End Class
