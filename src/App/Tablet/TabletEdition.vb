Imports System
Imports System.Collections
Imports System.Drawing
Imports System.Windows.Forms
Imports SolidCraft.Core
Imports SolidCraft.Core.Tablet
Public Class TabletEdition
 Public Shared Enabled As Boolean
 Private host As MainWindow
 Private strokes As New ArrayList()
 Private attached As PartWindow
 Private pending As Feature
 Public Pad As New InputPanel()
 Public Sub New(ByVal shell As MainWindow)
  host = shell
  Pad.Dock = DockStyle.Bottom : host.Controls.Add(Pad) : Pad.BringToFront()
 End Sub
 Public Sub BeginInk()
  Dim part As PartWindow = host.TryPart()
  If part Is Nothing Then Return
  If Not attached Is Nothing Then RemoveHandler attached.ViewControl.InkPoint, AddressOf PointReceived
  attached = part : AddHandler part.ViewControl.InkPoint, AddressOf PointReceived
  attached.ViewControl.BeginInk()
 End Sub
 Private Sub PointReceived(ByVal phase As Integer, ByVal x As Double, ByVal y As Double)
  If phase = 0 Then strokes.Clear()
  strokes.Add(x) : strokes.Add(y)
  If phase = 2 Then
   attached.ViewControl.InkMode = False
   Recognize(CType(strokes.ToArray(GetType(Double)), Double()), attached)
  End If
 End Sub
 Public Function Recognize(ByVal points() As Double, ByVal part As PartWindow) As String
  If part Is Nothing Then Throw New InvalidOperationException("Open a part first.")
  pending = InkRecognizer.Recognize(points)
  If Not pending Is Nothing Then
   AddInk(part) : Return "ink"
  End If
  Dim xmin As Double = Double.MaxValue, ymin As Double = Double.MaxValue, xmax As Double = Double.MinValue, ymax As Double = Double.MinValue, i As Integer
  For i = 0 To points.Length-1 Step 2
   xmin = Math.Min(xmin, points(i)) : xmax = Math.Max(xmax, points(i))
   ymin = Math.Min(ymin, points(i+1)) : ymax = Math.Max(ymax, points(i+1))
  Next
  pending = New Feature() : pending.Kind = 1 : pending.Info = "ink"
  pending.X = xmin : pending.Y = ymin : pending.P1 = xmax-xmin : pending.P2 = ymax-ymin
  Dim dialog As New Form() : dialog.Text = InkRecognizer.Prompt : dialog.Size = New Size(480, 150)
  Dim label As New Label() : label.Text = InkRecognizer.Prompt : label.Dock = DockStyle.Top : dialog.Controls.Add(label)
  Dim yes As New Button(), no As New Button(), teach As New Button()
  yes.Text = "Yes" : yes.DialogResult = DialogResult.Yes : yes.SetBounds(10, 50, 60, 28)
  no.Text = "No" : no.DialogResult = DialogResult.No : no.SetBounds(80, 50, 60, 28)
  teach.Text = "Teach SolidCraft your handwriting" : teach.SetBounds(150, 50, 300, 28)
  AddHandler teach.Click, AddressOf TeachNothing
  dialog.Controls.Add(yes) : dialog.Controls.Add(no) : dialog.Controls.Add(teach)
  dialog.CancelButton = no
  If dialog.ShowDialog(host) = DialogResult.Yes AndAlso pending.P1 > 0 AndAlso pending.P2 > 0 Then AddInk(part)
  dialog.Dispose() : pending = Nothing
  Return "ink dismissed"
 End Function
 Private Sub TeachNothing(ByVal sender As Object, ByVal e As EventArgs)
  Dim button As Button = CType(sender, Button)
  button.Enabled = False : button.Text = "Learning..."
  Dim timer As New Timer() : timer.Interval = 2000 : timer.Tag = button
  AddHandler timer.Tick, AddressOf TaughtNothing : timer.Start()
 End Sub
 Private Sub TaughtNothing(ByVal sender As Object, ByVal e As EventArgs)
  Dim timer As Timer = CType(sender, Timer), button As Button = CType(timer.Tag, Button)
  timer.Stop() : timer.Dispose()
  If Not button.IsDisposed Then button.Enabled = True : button.Text = "Teach SolidCraft your handwriting"
 End Sub
 Private Sub AddInk(ByVal part As PartWindow)
  If part.Model.Count >= 64 Then Throw New InvalidOperationException("The part already has 64 features.")
  part.Remember() : pending.Name = "Ink" & (part.Model.Count+1) : part.Model.Features.Add(pending)
  part.Dirty = True : part.RefreshPart() : pending = Nothing
 End Sub
End Class
