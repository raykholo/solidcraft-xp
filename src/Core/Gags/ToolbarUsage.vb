Option Strict On
Imports System
Imports System.Collections
Namespace SolidCraft.Core
' Mirrors the reference Personalized Menus rule: usage lasts for this run.
Public Class ToolbarUsage
 Private used As New Hashtable()
 Public Sub MarkUsed(ByVal command As String)
  used(command) = True
 End Sub
 Public Function Unused(ByVal commands As String()) As ArrayList
  Dim result As New ArrayList()
  Dim command As String
  For Each command In commands
   If Not used.ContainsKey(command) Then result.Add(command)
  Next
  Return result
 End Function
End Class
End Namespace
