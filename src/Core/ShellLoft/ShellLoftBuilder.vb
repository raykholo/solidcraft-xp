Option Strict On
Imports System
Namespace SolidCraft.Core
' Builder integration: call for kind 30/31, catch ArgumentException into
' the feature's rebuild error. Feature references are one-based file indices.
Public Class ShellLoftBuilder
 Private Shared Function At(ByVal p As Part, ByVal index As Integer) As Feature
  If index < 1 Or index > p.Features.Count Then Throw New ArgumentException("Loft needs two sketches.")
  Return DirectCast(p.Features(index - 1), Feature)
 End Function
 Public Shared Function Build(ByVal p As Part, ByVal index As Integer) As Mesh
  Dim feature As Feature = At(p, index)
  If feature.Kind = 31 Then
   If feature.X <> Math.Floor(feature.X) Or feature.X < 1 Or feature.X > p.Features.Count Then Throw New ArgumentException("Loft needs two sketches.")
   Return Loft.Build(At(p, feature.Ref), At(p, CInt(feature.X)), feature)
  End If
  If feature.Kind <> 30 Then Throw New ArgumentException("Expected a shell or loft feature.")
  Dim extrude As Feature = At(p, feature.Ref)
  If extrude.Kind <> 3 Then Throw New ArgumentException("Shell works on extrudes. " & extrude.Name & " is a revolve.")
  Dim sketch As Feature = At(p, extrude.Ref)
  Dim finish As Feature = Nothing, hole As Feature = Nothing, i As Integer
  For i = feature.Ref + 1 To p.Features.Count
   Dim candidate As Feature = At(p, i)
   If Not candidate.Suppressed Then
    If i < index And (candidate.Kind = 6 Or candidate.Kind = 7) Then finish = candidate
    If candidate.Kind = 5 Then
     If Not hole Is Nothing Then Throw New ArgumentException("This shell supports one floor hole.")
     hole = candidate
    End If
   End If
  Next
  Return Shell.Build(sketch, extrude, feature, hole, finish)
 End Function
End Class
End Namespace
