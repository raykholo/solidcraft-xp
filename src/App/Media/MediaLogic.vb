Imports System
Public Class MediaLogic
    Public Shared Function Move(ByVal index As Integer, ByVal count As Integer, ByVal columns As Integer, ByVal dx As Integer, ByVal dy As Integer) As Integer
        If count <= 0 Then Return 0
        Return Math.Max(0, Math.Min(count - 1, index + dx + dy * Math.Max(1, columns)))
    End Function
    Public Shared Function Slide(ByVal seconds As Double, ByVal count As Integer) As Integer
        If count <= 0 Then Return 0
        Return CInt(Math.Floor(Math.Max(0, seconds) / 10)) Mod count
    End Function
    Public Shared Function Columns(ByVal width As Integer) As Integer
        Return Math.Max(1, width \ 320)
    End Function
End Class
