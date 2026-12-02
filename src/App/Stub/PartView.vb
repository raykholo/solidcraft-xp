Imports System.Drawing
Imports System.Windows.Forms
Public Interface IPartView
    Sub ShowPart(ByVal p As Part)
    Sub Fit()
End Interface
Public Class WireView
    Inherits UserControl
    Implements IPartView
    Private model As Part
    Public Sub ShowPart(ByVal p As Part) Implements IPartView.ShowPart
        model = p : Invalidate()
    End Sub
    Public Sub Fit() Implements IPartView.Fit
        Invalidate()
    End Sub
    Protected Overrides Sub OnPaint(ByVal e As PaintEventArgs)
        e.Graphics.Clear(Color.FromArgb(225, 235, 248))
        If model Is Nothing Then Return
        Dim box() As Double
        For Each box In StubBuilder.Build(model)
            Dim points(7) As PointF
            Dim i As Integer
            For i = 0 To 7
                Dim x As Double = box(0) + (i And 1) * box(3)
                Dim y As Double = box(1) + ((i >> 1) And 1) * box(4)
                Dim z As Double = box(2) + ((i >> 2) And 1) * box(5)
                points(i) = New PointF(CSng(Width / 2 + 2 * (x - y * 0.4)), CSng(Height / 2 - 2 * (z + y * 0.4)))
            Next
            For i = 0 To 7
                Dim axis As Integer
                For Each axis In New Integer() {1, 2, 4}
                    If (i And axis) = 0 Then e.Graphics.DrawLine(Pens.Navy, points(i), points(i Or axis))
                Next
            Next
        Next
    End Sub
End Class
