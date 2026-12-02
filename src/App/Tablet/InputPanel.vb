Imports System
Imports System.Collections
Imports System.Drawing
Imports System.Windows.Forms
Imports SolidCraft.Core.Tablet
Public Class InputPanel
 Inherits Panel
 Private points As New ArrayList()
 Private target As TextBox
 Private pad As New Panel()
 Private caption As New Label()
 Public Sub New()
  Height = 120 : caption.Text = "Input Panel: write one digit" : caption.Dock = DockStyle.Top
  pad.Dock = DockStyle.Fill : pad.BackColor = Color.White
  Controls.Add(pad) : Controls.Add(caption)
  AddHandler pad.MouseDown, AddressOf Down
  AddHandler pad.MouseMove, AddressOf MovePen
  AddHandler pad.MouseUp, AddressOf Up
  AddHandler pad.Paint, AddressOf PaintPen
 End Sub
 Public Sub Bind(ByVal field As TextBox)
  target = field
 End Sub
 Private Sub Down(ByVal sender As Object, ByVal e As MouseEventArgs)
  If e.Button <> MouseButtons.Left Then Return
  points.Clear() : pad.Capture = True : points.Add(CDbl(e.X)) : points.Add(CDbl(e.Y)) : pad.Invalidate()
 End Sub
 Private Sub MovePen(ByVal sender As Object, ByVal e As MouseEventArgs)
  If Not pad.Capture Then Return
  points.Add(CDbl(e.X)) : points.Add(CDbl(e.Y)) : pad.Invalidate()
 End Sub
 Private Sub Up(ByVal sender As Object, ByVal e As MouseEventArgs)
  If Not pad.Capture Then Return
  pad.Capture = False
  Try
   WriteDigit(CType(points.ToArray(GetType(Double)), Double()))
  Catch ex As ArgumentException
   caption.Text = ex.Message
  End Try
 End Sub
 Public Function WriteDigit(ByVal stroke() As Double) As String
  Dim digit As Integer = DigitRecognizer.Recognize(stroke)
  If digit < 0 Then caption.Text = "Please write that digit again." : Return "unrecognised"
  caption.Text = "Input Panel: " & digit
  If Not target Is Nothing AndAlso Not target.IsDisposed Then target.SelectedText = CStr(digit)
  Return CStr(digit)
 End Function
 Private Sub PaintPen(ByVal sender As Object, ByVal e As PaintEventArgs)
  Dim i As Integer
  For i = 2 To points.Count-2 Step 2
   e.Graphics.DrawLine(Pens.Navy, CSng(points(i-2)), CSng(points(i-1)), CSng(points(i)), CSng(points(i+1)))
  Next
 End Sub
End Class
