Option Strict On
Imports System
Imports System.Collections
Imports System.Xml
Namespace SolidCraft.Core
Public Class HelpSearch
 Private topics As New ArrayList()
 Public Sub New(ByVal reader As System.IO.Stream)
  Dim doc As New XmlDocument()
  doc.Load(reader)
  Dim node As XmlNode
  For Each node In doc.SelectNodes("/help/topic")
   topics.Add(node)
  Next
 End Sub
 Private Shared Function ContainsWord(ByVal text As String, ByVal word As String) As Boolean
  Dim token As String
  For Each token In text.ToLowerInvariant().Split(New Char() {" "c, "."c, ","c, ":"c, ";"c, "!"c, "?"c, "-"c})
   If token = word Then Return True
  Next
  Return False
 End Function
 Public Function Search(ByVal query As String) As ArrayList
  Dim result As New ArrayList()
  Dim scores As New ArrayList()
  Dim node As XmlNode
  For Each node In topics
   Dim score As Integer = 0
   Dim word As String
   For Each word In query.ToLowerInvariant().Split(" "c)
    If word.Length > 0 Then
     If ContainsWord(node.Attributes("title").Value, word) Then score += 4
     If ContainsWord(node.InnerText, word) Then score += 1
    End If
   Next
   If score > 0 Then
    Dim i As Integer = 0
    While i < scores.Count AndAlso CInt(scores(i)) >= score
     i += 1
    End While
    scores.Insert(i, score) : result.Insert(i, node.Attributes("title").Value & ": " & node.InnerText)
   End If
  Next
  Return result
 End Function
End Class

End Namespace
