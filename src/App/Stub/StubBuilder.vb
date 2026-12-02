Imports System.Collections
' Temporary wireframe only. Geometry lane replaces this implementation.
Public Class StubBuilder
    Public Shared Function Build(ByVal p As Part) As ArrayList
        Dim boxes As New ArrayList()
        Dim f As Feature
        For Each f In p.Features
            If f.Kind = 3 And Not f.Suppressed And f.Ref > 0 And f.Ref <= p.Count Then
                Dim s As Feature = CType(p.Features(f.Ref - 1), Feature)
                If s.Kind = 2 Then
                    boxes.Add(New Double() {s.X - s.P1, s.Y - s.P1, s.Z, 2 * s.P1, 2 * s.P1, f.P1})
                ElseIf s.Kind = 1 Then
                    boxes.Add(New Double() {s.X, s.Y, s.Z, s.P1, s.P2, f.P1})
                End If
            End If
        Next
        Return boxes
    End Function
End Class
