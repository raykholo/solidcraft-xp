Imports System
Imports System.IO
Public Class IntegrationTests
    <Test()> Public Sub ShellAndLoftThroughBuilder()
        Dim p As New Part()
        Dim sketch As New Feature() : sketch.Kind = 1 : sketch.P1 = 40 : sketch.P2 = 30 : sketch.Name = "Sketch1"
        Dim extrude As New Feature() : extrude.Kind = 3 : extrude.P1 = 20 : extrude.Ref = 1
        Dim shell As New Feature() : shell.Kind = 30 : shell.Ref = 2 : shell.P1 = 2 : shell.Name = "Shell3"
        p.Features.Add(sketch) : p.Features.Add(extrude) : p.Features.Add(shell)
        Dim result As BuildResult = Builder.Build(p)
        If result.Errors.Count <> 0 Or Math.Abs(MeshCheck.Volume(result.Mesh) - 7152) > 0.000001 Then Throw New Exception("Builder shell")
        If Not MeshCheck.IsClosed(result.Mesh) Then Throw New Exception("Builder shell topology")
        shell.P1 = 15
        If Not Builder.Build(p).Errors.ContainsKey(3) Then Throw New Exception("Builder shell error")
        shell.P1 = 2
        Try
            PartFile.Save(p, ".lane/shell-refused.sc2")
            Throw New Exception("SC2 accepted shell")
        Catch ex As InvalidDataException
            If ex.Message.IndexOf(shell.Name) < 0 Then Throw
        End Try
        p.Features.Clear()
        Dim top As New Feature() : top.Kind = 2 : top.P1 = 5 : top.Z = 20
        sketch.Kind = 2 : sketch.P1 = 10
        Dim loft As New Feature() : loft.Kind = 31 : loft.Ref = 1 : loft.X = 2
        p.Features.Add(sketch) : p.Features.Add(top) : p.Features.Add(loft)
        result = Builder.Build(p)
        If result.Errors.Count <> 0 Or Not MeshCheck.IsClosed(result.Mesh) Then Throw New Exception("Builder loft")
        Dim expected As Double = 20.0 / 3 * 32 * Math.Sin(2 * Math.PI / 64) * 175
        If Math.Abs(MeshCheck.Volume(result.Mesh) - expected) > 0.000001 Then Throw New Exception("Builder loft volume")
    End Sub
End Class
