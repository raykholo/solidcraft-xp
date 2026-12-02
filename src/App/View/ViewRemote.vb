Option Explicit On
Option Strict On
Imports System
Imports System.Drawing
' Bind prefix view on the existing UI-thread remote dispatcher. No listener.
Public Class ViewRemote
    Private target As GlView
    Public Sub New(ByVal value As GlView)
        target = value
    End Sub
    Public Function Execute(ByVal arguments As String) As String
        target.Focus()
        Dim w() As String = arguments.Trim().Split(" "c)
        Select Case w(0).ToLowerInvariant()
            Case "cube"
                Dim m As New Mesh()
                m.Vertices = New Double() {-1, -1, -1, 1, -1, -1, 1, 1, -1, -1, 1, -1, -1, -1, 1, 1, -1, 1, 1, 1, 1, -1, 1, 1}
                m.Triangles = New Integer() {4, 5, 6, 4, 6, 7, 1, 0, 3, 1, 3, 2, 0, 4, 7, 0, 7, 3, 5, 1, 2, 5, 2, 6, 3, 7, 6, 3, 6, 2, 0, 1, 5, 0, 5, 4}
                m.FaceIds = New Integer() {10, 10, 20, 20, 30, 30, 40, 40, 50, 50, 60, 60}
                target.SetMesh(m)
            Case "mode"
                target.SetShading(CType(Integer.Parse(w(1)), ShadingMode))
            Case "background"
                target.BackgroundMode = w(1) : target.Invalidate()
            Case "fit"
                target.Fit()
            Case "size"
                target.PreviewSize(Integer.Parse(w(1)), Integer.Parse(w(2)))
            Case "info"
                Return target.ViewInfo()
            Case "frontface"
                Return target.FrontFace().ToString()
            Case "close"
                target.EndPreview()
            Case "pick"
                Return target.Pick(Integer.Parse(w(1)), Integer.Parse(w(2))).ToString()
            Case "pixel", "snapshot"
                Dim bitmap As Bitmap = target.Snapshot()
                Try
                    If w(0) = "snapshot" Then
                        bitmap.Save(arguments.Substring(arguments.IndexOf(" "c) + 1), System.Drawing.Imaging.ImageFormat.Png)
                    Else
                        Dim c As Color = bitmap.GetPixel(Integer.Parse(w(1)), Integer.Parse(w(2)))
                        Return c.R.ToString() & " " & c.G.ToString() & " " & c.B.ToString()
                    End If
                Finally
                    bitmap.Dispose()
                End Try
            Case Else
                Return "error: unknown view command"
        End Select
        Return "ok"
    End Function
End Class
