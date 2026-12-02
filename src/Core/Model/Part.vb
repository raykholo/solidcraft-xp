Imports System.Collections
Public Class Part
    Public Title As String = "Untitled"
    Public Edition As String = "Professional"
    Public Features As New ArrayList()
    Public Extra As New Hashtable()
    Public ReadOnly Property Count() As Integer
        Get
            Return Features.Count
        End Get
    End Property
End Class
