Imports System
Imports System.Text
Public Module EnglishList
    Public Function Join(ByVal items() As String, Optional ByVal conjunction As String = "and") As String
        If conjunction <> "and" And conjunction <> "or" Then Throw New ArgumentException("Expected an English conjunction.")
        Dim result As New StringBuilder(), i As Integer
        For i = 0 To items.Length - 1
            If i > 0 Then
                If i = items.Length - 1 Then
                    If items.Length > 2 Then result.Append(",")
                    result.Append(" " & conjunction & " ")
                Else
                    result.Append(", ")
                End If
            End If
            result.Append(items(i))
        Next
        Return result.ToString()
    End Function
End Module
