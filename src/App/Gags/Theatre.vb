Option Strict On
Imports System
Imports System.IO
Imports System.Drawing
Imports System.Windows.Forms
Imports System.Runtime.InteropServices
Imports SolidCraft.Core
Namespace SolidCraft.AppGags
Public Class SplashWindow
 Inherits Form
 Private progress As New ProgressBar()
 Private clock As New Timer()
 Public Sub New(ByVal edition As String)
  Text = "SolidCraft XP " & edition : Size = New Size(540, 240)
  StartPosition = FormStartPosition.CenterScreen : Font = New Font("Tahoma", 9)
  Dim label As New Label()
  label.Text = "SolidCraft XP"
  label.Padding = New Padding(145, 30, 0, 0)
  AddHandler label.Paint, AddressOf Logo
  label.Font = New Font("Arial", 28, FontStyle.Bold Or FontStyle.Italic)
  label.Dock = DockStyle.Fill
  label.ForeColor = Color.RoyalBlue
  Dim editionLabel As New Label() : editionLabel.Text = edition : editionLabel.Font = New Font("Arial", 14)
  editionLabel.SetBounds(150, 90, 330, 30)
  If edition = "Home Edition" Then editionLabel.ForeColor = Color.Green Else editionLabel.ForeColor = Color.DarkOrange
  Dim checking As New Label() : checking.Text = "Checking for the .NET Framework 1.1..." : checking.Font = New Font("Tahoma", 8) : checking.ForeColor = SystemColors.ControlText : checking.SetBounds(20, 155, 480, 20)
  label.Controls.Add(editionLabel) : label.Controls.Add(checking)
  progress.Dock = DockStyle.Bottom : Controls.Add(label) : Controls.Add(progress)
  clock.Interval = 15 : AddHandler clock.Tick, AddressOf Tick : clock.Start()
 End Sub
 Private Sub Logo(ByVal sender As Object, ByVal e As PaintEventArgs)
  e.Graphics.ScaleTransform(1.5F, 1.5F)
  e.Graphics.FillPolygon(Brushes.RoyalBlue, New Point() {New Point(15, 65), New Point(45, 40), New Point(75, 65), New Point(45, 90)})
  e.Graphics.FillPolygon(Brushes.DarkOrange, New Point() {New Point(15, 70), New Point(45, 95), New Point(45, 125), New Point(15, 100)})
  e.Graphics.FillPolygon(Brushes.YellowGreen, New Point() {New Point(50, 95), New Point(80, 70), New Point(80, 100), New Point(50, 125)})
 End Sub
 Private Sub Tick(ByVal sender As Object, ByVal e As EventArgs)
  progress.Value = Math.Min(100, progress.Value + 1)
  If progress.Value = 100 Then clock.Stop() : Close()
 End Sub
 Protected Overrides Sub Dispose(ByVal disposing As Boolean)
  If disposing Then clock.Dispose()
  MyBase.Dispose(disposing)
 End Sub
End Class
Public Class StartupCheck
 <DllImport("kernel32.dll", CharSet:=CharSet.Auto, SetLastError:=True)> _
 Private Shared Function GetDiskFreeSpaceEx(ByVal directory As String, ByRef available As Long, ByRef total As Long, ByRef free As Long) As Boolean
 End Function
 Public Shared Function DiskMessage(ByVal directory As String) As String
  Dim available, total, free As Long
  If Not GetDiskFreeSpaceEx(directory, available, total, free) Then Throw New System.ComponentModel.Win32Exception()
  Dim n As Double = CDbl(available)
  Dim units() As String = {"bytes", "KB", "MB", "GB", "TB"}
  Dim i As Integer = 0
  While n >= 1024 And i < 4
   n /= 1024 : i += 1
  End While
  Return "SolidCraft XP requires 23 MB of free disk space. You have " & n.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) & " " & units(i) & "."
 End Function
End Class
Public Class CalvinWindow
 Inherits Form
 Public Balloon As New Label()
 Public Animation As String = "Idle"
 Private surface As New LayeredCalvin()
 Public Event BracketCreated(ByVal recipe As Collections.ArrayList)
 Public Event DisableForSession As EventHandler
 Public Event SuppressTip As EventHandler
 Private search As New TextBox()
 Private frame As Integer
 Private speaking As Integer
 Private clock As New Timer()
 Public Sub New()
  FormBorderStyle = FormBorderStyle.None : TopMost = True : ShowInTaskbar = False
  BackColor = Color.Magenta : TransparencyKey = Color.Magenta : Size = New Size(320, 200)
  Size = New Size(440, 310)
  Balloon.Font = New Font("Tahoma", 9)
  Balloon.Padding = New Padding(12) : Balloon.BackColor = Color.FromArgb(255, 255, 225)
  Balloon.SetBounds(100, 10, 330, 100) : Controls.Add(Balloon)
  AddHandler Balloon.TextChanged, AddressOf LayoutBalloon
  Dim help As New Button() : help.ForeColor = Color.Blue : help.Text = "• Get help with designing the bracket" : help.SetBounds(100, 115, 330, 28) : Controls.Add(help)
  AddHandler help.Click, AddressOf BracketHelp
  Dim dismiss As New Button() : dismiss.ForeColor = Color.Blue : dismiss.Text = "• Just design the bracket without help" : dismiss.SetBounds(100, 145, 330, 28) : Controls.Add(dismiss)
  AddHandler dismiss.Click, AddressOf HideCalvin
  Dim suppress As New Button() : suppress.ForeColor = Color.Blue : suppress.Text = "• Don't show me this tip again" : suppress.SetBounds(100, 175, 330, 28) : Controls.Add(suppress)
  AddHandler suppress.Click, AddressOf SuppressCurrentTip
  Dim searchLabel As New Label() : searchLabel.Text = "Search" : searchLabel.SetBounds(100, 208, 60, 24) : Controls.Add(searchLabel)
  search.SetBounds(160, 210, 180, 24) : Controls.Add(search)
  Dim find As New Button() : find.Text = "Search" : find.SetBounds(345, 210, 80, 24) : Controls.Add(find)
  AddHandler find.Click, AddressOf SearchHelp
  Dim menu As New ContextMenu()
  menu.MenuItems.Add(New MenuItem("Hide", AddressOf HideCalvin))
  menu.MenuItems.Add(New MenuItem("Options...", AddressOf Options))
  menu.MenuItems.Add(New MenuItem("Animate!", AddressOf AnimateCalvin))
  ContextMenu = menu
  Dim control As Control
  For Each control In Controls
   If TypeOf control Is Button Then
    Dim link As Button = CType(control, Button)
    link.FlatStyle = FlatStyle.Flat : link.FlatAppearance.BorderSize = 0
    link.BackColor = Color.LightYellow : link.TextAlign = ContentAlignment.MiddleLeft
   End If
  Next
  clock.Interval = 120 : AddHandler clock.Tick, AddressOf Tick : clock.Start()
 End Sub
 ' Show the layered surface only here. WinForms can defer OnShown until
 ' after Show returns, so showing it there too races this guarded call.
 Public Sub Present(ByVal main As Form)
  speaking = 20
  StartPosition = FormStartPosition.Manual
  If Not Visible Then Show(main)
  LayoutBalloon(Me, EventArgs.Empty)
  Dim area As Rectangle = main.RectangleToScreen(main.ClientRectangle)
  If TypeOf main Is MainWindow Then
   Dim part As PartWindow = CType(CType(main, MainWindow).ActiveMdiChild, PartWindow)
   If Not part Is Nothing Then area = part.ViewControl.RectangleToScreen(part.ViewControl.ClientRectangle)
  End If
  Location = New Point(Math.Max(area.Left, area.Right - Width - 12), Math.Max(area.Top, area.Bottom - Height - 12))
  surface.Location = New Point(Left, Top + Height - 96)
  If Not surface.Visible Then surface.Show(Me)
  BringToFront()
 End Sub
 Protected Overrides Sub OnVisibleChanged(ByVal e As EventArgs)
  MyBase.OnVisibleChanged(e)
  If Not Visible Then surface.Hide()
 End Sub
 Private Sub BracketHelp(ByVal sender As Object, ByVal e As EventArgs)
  Dim wizard As New BracketWizard()
  AddHandler wizard.FormClosed, AddressOf BracketFinished
  wizard.Show(Me)
 End Sub
 Private Sub BracketFinished(ByVal sender As Object, ByVal e As FormClosedEventArgs)
  Dim wizard As BracketWizard = CType(sender, BracketWizard)
  If Not wizard.Recipe Is Nothing Then RaiseEvent BracketCreated(wizard.Recipe)
 End Sub
 Private Sub SuppressCurrentTip(ByVal sender As Object, ByVal e As EventArgs)
  RaiseEvent SuppressTip(Me, EventArgs.Empty) : HideCalvin(sender, e)
 End Sub
 Private Sub SearchHelp(ByVal sender As Object, ByVal e As EventArgs)
  Dim stream As Stream = GetType(HelpCenter).Assembly.GetManifestResourceStream("Help.xml")
  Try
   Dim topics As New HelpSearch(stream)
   Dim matches As Collections.ArrayList = topics.Search(search.Text)
   Dim text As String = ""
   Dim i As Integer
   For i = 0 To Math.Min(2, matches.Count - 1)
    text &= CStr(matches(i)) & Environment.NewLine
   Next
   Balloon.Text = text
  Finally
   stream.Close()
  End Try
 End Sub
 Private Sub HideCalvin(ByVal sender As Object, ByVal e As EventArgs)
  surface.Hide() : Hide()
 End Sub
 Private Sub Options(ByVal sender As Object, ByVal e As EventArgs)
  Dim optionsDialog As New Form() : optionsDialog.Text = "Calvin Options" : optionsDialog.Size = New Size(260, 150)
  Dim useCalvin As New CheckBox() : useCalvin.Text = "Use Calvin" : useCalvin.Checked = True : useCalvin.SetBounds(20, 20, 200, 24)
  Dim ok As New Button() : ok.Text = "OK" : ok.DialogResult = DialogResult.OK : ok.SetBounds(140, 65, 80, 25)
  optionsDialog.Controls.Add(useCalvin) : optionsDialog.Controls.Add(ok) : optionsDialog.AcceptButton = ok
  Try
   If optionsDialog.ShowDialog(Me) = DialogResult.OK And Not useCalvin.Checked Then
    RaiseEvent DisableForSession(Me, EventArgs.Empty) : HideCalvin(sender, e)
   End If
  Finally
   optionsDialog.Dispose()
  End Try
 End Sub
 Private Sub AnimateCalvin(ByVal sender As Object, ByVal e As EventArgs)
  Animation = "GetAttention"
 End Sub
 Private Sub Tick(ByVal sender As Object, ByVal e As EventArgs)
  frame += 1 : surface.Animation = Animation
  If speaking > 0 Then surface.Animation = "GetAttention" : speaking -= 1
  Invalidate()
 End Sub
 Private Sub LayoutBalloon(ByVal sender As Object, ByVal e As EventArgs)
  Dim measured As Size = TextRenderer.MeasureText(Balloon.Text, Balloon.Font, New Size(306, 1000), TextFormatFlags.WordBreak)
  Dim h As Integer = Math.Max(58, measured.Height + 24)
  Dim delta As Integer = h - Balloon.Height
  Balloon.Height = h
  Dim control As Control
  For Each control In Controls
   If Not control Is Balloon Then control.Top += delta
  Next
  Height = h + 150
  Dim outline As New Drawing2D.GraphicsPath()
  outline.AddArc(0, 0, 16, 16, 180, 90) : outline.AddArc(314, 0, 16, 16, 270, 90)
  outline.AddArc(314, h - 16, 16, 16, 0, 90) : outline.AddArc(0, h - 16, 16, 16, 90, 90) : outline.CloseFigure()
  Dim old As Region = Balloon.Region
  Balloon.Region = New Region(outline) : outline.Dispose()
  If Not old Is Nothing Then old.Dispose()
  Invalidate()
 End Sub
 Protected Overrides Sub OnPaint(ByVal e As PaintEventArgs)
  MyBase.OnPaint(e)
  e.Graphics.FillPolygon(Brushes.LightYellow, New Point() {New Point(110, Balloon.Bottom - 25), New Point(75, Height - 70), New Point(145, Balloon.Bottom - 2)})
 End Sub
 Protected Overrides Sub Dispose(ByVal disposing As Boolean)
  If disposing Then clock.Dispose() : surface.Dispose()
  MyBase.Dispose(disposing)
 End Sub
End Class
Public Class BalloonHost
 Inherits System.ComponentModel.Component
 Private icon As New NotifyIcon()
 Private keyIcon As New NotifyIcon()
 Private shieldIcon As New NotifyIcon()
 Private messengerIcon As New NotifyIcon()
 Private twin As New Button()
 Private needsKey As Boolean
 Private shieldColour As Color = Color.Red
 Private showShield As Boolean
 Public TrayText As String = "SolidCraft XP"
 Public Sub UpdateStatus(ByVal days As Integer, ByVal activated As Boolean, ByVal security As SecurityState)
  keyIcon.Icon = SystemIcons.Information : keyIcon.Text = CStr(days) & " days left for activation" : keyIcon.Visible = False
  shieldIcon.Icon = SystemIcons.Warning : shieldIcon.Text = "Security Center: " & security.Colour() : shieldIcon.Visible = False
  messengerIcon.Icon = SystemIcons.Information : messengerIcon.Text = "SolidCraft Messenger" : messengerIcon.Visible = False
  needsKey = Not activated : showShield = security.ServicePack2
  shieldColour = Color.FromName(security.Colour()) : twin.Invalidate()
  TrayText = icon.Text & Environment.NewLine & messengerIcon.Text
  If Not activated Then TrayText &= Environment.NewLine & keyIcon.Text
  If security.ServicePack2 Then TrayText &= Environment.NewLine & shieldIcon.Text
 End Sub
 Private queue As New BalloonQueue()
 Private popup As New Form()
 Private label As New Label()
 Public Sub New(ByVal notificationArea As Control)
  icon.Icon = SystemIcons.Information : icon.Text = "SolidCraft XP" : icon.Visible = False
  twin.Text = "" : twin.Dock = DockStyle.Right : twin.Width = 190 : notificationArea.Controls.Add(twin)
  popup.FormBorderStyle = FormBorderStyle.None : popup.ShowInTaskbar = False
  popup.BackColor = Color.LightYellow : popup.Padding = New Padding(12, 12, 12, 24)
  label.Font = New Font("Tahoma", 9)
  AddHandler popup.Paint, AddressOf DrawBalloon
  label.Dock = DockStyle.Fill : label.BackColor = Color.LightYellow : popup.Controls.Add(label)
  Dim closeBalloon As New Button() : closeBalloon.Text = "x" : closeBalloon.Dock = DockStyle.Right : closeBalloon.Width = 25
  popup.Controls.Add(closeBalloon) : AddHandler closeBalloon.Click, AddressOf Dismiss
  AddHandler label.Click, AddressOf Clicked
  AddHandler twin.Click, AddressOf Clicked
  AddHandler twin.Paint, AddressOf DrawTray
 End Sub
 Private Sub DrawTray(ByVal sender As Object, ByVal e As PaintEventArgs)
  Dim g As Graphics = e.Graphics
  g.FillEllipse(Brushes.Silver, 106, 7, 18, 18) : g.DrawEllipse(Pens.DimGray, 106, 7, 18, 18)
  g.FillEllipse(Brushes.LightYellow, 113, 14, 4, 4)
  g.FillEllipse(Brushes.Green, 136, 5, 7, 7) : g.FillRectangle(Brushes.Green, 134, 13, 11, 10)
  g.FillEllipse(Brushes.RoyalBlue, 147, 5, 7, 7) : g.FillRectangle(Brushes.RoyalBlue, 145, 13, 11, 10)
  If needsKey Then
   g.DrawEllipse(Pens.Goldenrod, 18, 6, 9, 9) : g.DrawLine(Pens.Goldenrod, 27, 13, 37, 23)
   g.DrawLine(Pens.Goldenrod, 33, 18, 37, 14)
  End If
  If showShield Then
   Dim brush As New SolidBrush(shieldColour)
   g.FillPolygon(brush, New Point() {New Point(80, 5), New Point(96, 5), New Point(95, 17), New Point(88, 24), New Point(81, 17)})
   brush.Dispose()
  End If
 End Sub
 Private tailX As Integer
 Private Sub DrawBalloon(ByVal sender As Object, ByVal e As PaintEventArgs)
  e.Graphics.DrawRectangle(Pens.Goldenrod, 0, 0, popup.ClientSize.Width - 1, popup.ClientSize.Height - 17)
  e.Graphics.FillPolygon(Brushes.LightYellow, New Point() {New Point(tailX - 12, popup.Height - 18), New Point(tailX, popup.Height - 1), New Point(tailX + 12, popup.Height - 18)})
  e.Graphics.DrawLines(Pens.Goldenrod, New Point() {New Point(tailX - 12, popup.Height - 17), New Point(tailX, popup.Height - 1), New Point(tailX + 12, popup.Height - 17)})
 End Sub
 Private Sub PresentPopup()
  Dim main As Form = twin.FindForm()
  If main Is Nothing Then Return
  popup.StartPosition = FormStartPosition.Manual
  Dim area As Rectangle = main.RectangleToScreen(main.ClientRectangle)
  Dim measured As Size = TextRenderer.MeasureText(label.Text, label.Font, New Size(295, 1000), TextFormatFlags.WordBreak)
  popup.ClientSize = New Size(344, measured.Height + 36)
  Dim anchor As Point = twin.PointToScreen(New Point(115, 5))
  Dim x As Integer = Math.Max(area.Left + 4, Math.Min(anchor.X - popup.Width + 40, area.Right - popup.Width - 4))
  popup.Location = New Point(x, Math.Max(area.Top + 4, anchor.Y - popup.Height))
  tailX = Math.Max(16, Math.Min(popup.Width - 16, anchor.X - x))
  Dim outline As New Drawing2D.GraphicsPath()
  outline.AddPolygon(New Point() {New Point(0, 0), New Point(popup.Width, 0), New Point(popup.Width, popup.Height - 17), New Point(tailX + 12, popup.Height - 17), New Point(tailX, popup.Height - 1), New Point(tailX - 12, popup.Height - 17), New Point(0, popup.Height - 17)})
  Dim old As Region = popup.Region
  popup.Region = New Region(outline) : outline.Dispose()
  If Not old Is Nothing Then old.Dispose()
  popup.Invalidate()
  If Not popup.Visible Then popup.Show(main)
 End Sub
 Public Sub ShowNow(ByVal text As String, ByVal seconds As Double)
  queue.ShowNow(text, seconds) : label.Text = queue.Current : PresentPopup()
 End Sub
 Public Sub Enqueue(ByVal text As String)
  queue.Add(text)
 End Sub
 Public Sub Tick(ByVal seconds As Double)
  queue.Tick(seconds) : label.Text = queue.Current
  If queue.Current = "" Then popup.Hide() Else PresentPopup()
 End Sub
 Public ReadOnly Property CurrentText() As String
  Get
   Return queue.Current
  End Get
 End Property
 Public LastClicked As String = ""
 Public Event BalloonClicked As EventHandler
 Public Sub Dismiss(ByVal sender As Object, ByVal e As EventArgs)
  queue.Click() : label.Text = "" : popup.Hide()
 End Sub
 Public Sub Clicked(ByVal sender As Object, ByVal e As EventArgs)
  LastClicked = queue.Click() : popup.Hide() : RaiseEvent BalloonClicked(Me, EventArgs.Empty)
 End Sub
 Protected Overrides Sub Dispose(ByVal disposing As Boolean)
  If disposing Then icon.Dispose() : keyIcon.Dispose() : shieldIcon.Dispose() : messengerIcon.Dispose() : popup.Dispose() : twin.Dispose()
  MyBase.Dispose(disposing)
 End Sub
End Class
Public Class NudgeAnimation
 Private target As Form
 Private original As Rectangle
 Private began As DateTime
 Private moves As Integer
 Private clock As New Timer()
 Public Sub New(ByVal window As Form)
  target = window : original = window.Bounds : began = DateTime.UtcNow
  LocalSounds.Play(Path.Combine(Application.StartupPath, "Sounds/nudge.wav"), False)
  clock.Interval = 50 : AddHandler clock.Tick, AddressOf Tick : clock.Start()
 End Sub
 Private Sub Tick(ByVal sender As Object, ByVal e As EventArgs)
  moves += 1
  ' UI timer ticks can be delayed by MDI layout and software rendering.
  ' End by elapsed time rather than stretching twenty ticks indefinitely.
  If target.IsDisposed Then
   clock.Stop() : clock.Dispose() : Return
  End If
  If (DateTime.UtcNow - began).TotalMilliseconds >= 1000 Then
   clock.Stop() : target.Bounds = original : clock.Dispose()
  Else
   Dim offset As Integer = 8
   If moves Mod 2 = 0 Then offset = -8
   target.Location = New Point(original.X + offset, original.Y)
  End If
 End Sub
End Class
Public Class ServicePackWizard
 Inherits GagDialog
 Private agree As New CheckBox()
 Private progress As New ProgressBar()
 Private clock As New Timer()
 Private began As DateTime
 Private duration As Double = 20
 Private stages(2) As ProgressBar
 Private state As SecurityState
 Public Sub New(ByVal security As SecurityState, ByVal fast As Boolean)
  MyBase.New("SolidCraft XP Service Pack 2", "Permission is granted to use, copy, change and distribute this software. Keep the copyright and permission notice. There is no warranty. The fillets are your responsibility.")
  state = security
  agree.Text = "I Agree" : agree.SetBounds(20, 225, 300, 24) : Controls.Add(agree)
  Dim i As Integer
  For i = 0 To 2
   stages(i) = New ProgressBar() : stages(i).SetBounds(20, 210 + i * 22, 460, 18) : stages(i).Visible = False : Controls.Add(stages(i))
  Next
  clock.Interval = 200
  If fast Then clock.Interval = 4 : duration = 0.4
  AddHandler NextButton.Click, AddressOf Install
  AddHandler clock.Tick, AddressOf Tick
 End Sub
 Private Sub Install(ByVal sender As Object, ByVal e As EventArgs)
  If state.ServicePack2 Then Close() : Return
  If agree.Checked Then
   agree.Hide() : NextButton.Enabled = False
   Dim bar As ProgressBar
   For Each bar In stages
    bar.Show()
   Next
   began = DateTime.UtcNow : clock.Start()
  End If
 End Sub
 Private Sub Tick(ByVal sender As Object, ByVal e As EventArgs)
  progress.Value = Math.Min(100, CInt((DateTime.UtcNow - began).TotalSeconds * 100 / duration))
  Dim i As Integer
  For i = 0 To 2
   stages(i).Value = Math.Max(0, Math.Min(100, progress.Value * 3 - i * 100))
  Next
  If progress.Value < 33 Then
   Body.Text = "Backing up files"
  ElseIf progress.Value < 66 Then
   Body.Text = "Updating your system"
  Else
   Body.Text = "Updating SolidCraft"
  End If
  If progress.Value = 100 Then
   clock.Stop() : state.ServicePack2 = True
   Body.Text = "Restart SolidCraft XP to finish installing Service Pack 2."
   NextButton.Enabled = True : NextButton.Text = "Finish"
  End If
 End Sub
 Protected Overrides Sub Dispose(ByVal disposing As Boolean)
  If disposing Then clock.Dispose()
  MyBase.Dispose(disposing)
 End Sub
End Class
Public Class CdWritingWizard
 Inherits GagDialog
 Private folder As String
 Private nameBox As New TextBox()
 Private closeAfter As New CheckBox()
 Private clock As New Timer()
 Private phase As Integer
 Private progress As New ProgressBar()
 Public Sub New(ByVal stagingFolder As String)
  MyBase.New("CD Writing Wizard", "Name this CD. The files will be written to a disc image.")
  folder = stagingFolder
  nameBox.Text = DateTime.Today.ToString("MMM dd yyyy", System.Globalization.CultureInfo.InvariantCulture)
  nameBox.SetBounds(20, 160, 450, 24) : Controls.Add(nameBox)
  closeAfter.Text = "Close the wizard after the files have been written" : closeAfter.SetBounds(20, 200, 460, 24) : Controls.Add(closeAfter)
  progress.SetBounds(20, 250, 460, 18) : Controls.Add(progress)
  clock.Interval = 50 : AddHandler clock.Tick, AddressOf Spin
  AddHandler NextButton.Click, AddressOf BeginWrite
 End Sub
 Private Sub BeginWrite(ByVal sender As Object, ByVal e As EventArgs)
  If nameBox.Text.Trim() = "" Or nameBox.Text.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 Then Return
  nameBox.Hide() : closeAfter.Hide() : NextButton.Enabled = False : Body.Text = "Adding data files to the CD image" : clock.Start()
 End Sub
 Private Sub Spin(ByVal sender As Object, ByVal e As EventArgs)
  phase += 1 : progress.Value = Math.Min(100, phase * 5) : Invalidate()
  If phase = 10 Then Body.Text = "Writing the data files to the CD"
  If phase = 20 Then clock.Stop() : WriteCd(sender, e)
 End Sub
 Protected Overrides Sub OnPaint(ByVal e As PaintEventArgs)
  MyBase.OnPaint(e)
  If phase > 0 Then
   e.Graphics.FillEllipse(Brushes.Silver, 200, 140, 80, 80)
   e.Graphics.DrawArc(Pens.RoyalBlue, 205, 145, 70, 70, phase * 30, 220)
   e.Graphics.FillEllipse(Brushes.White, 233, 173, 14, 14)
  End If
 End Sub
 Protected Overrides Sub Dispose(ByVal disposing As Boolean)
  If disposing Then clock.Dispose()
  MyBase.Dispose(disposing)
 End Sub
 Private Sub WriteCd(ByVal sender As Object, ByVal e As EventArgs)
  If nameBox.Text.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 Or nameBox.Text.Trim() = "" Then Return
  Dim files As New Collections.SortedList()
  Dim pathName As String
  For Each pathName In Directory.GetFiles(folder)
   Dim stream As New FileStream(pathName, FileMode.Open, FileAccess.Read)
   Try
    Dim bytes(CInt(stream.Length) - 1) As Byte
    Dim reader As New BinaryReader(stream)
    bytes = reader.ReadBytes(bytes.Length) : files.Add(Path.GetFileName(pathName), bytes)
   Finally
    stream.Close()
   End Try
  Next
  IsoWriter.Write(Path.Combine(Directory.GetParent(folder).FullName, nameBox.Text & ".iso"), nameBox.Text, files)
  For Each pathName In Directory.GetFiles(folder)
   If files.ContainsKey(Path.GetFileName(pathName)) Then File.Delete(pathName)
  Next
  Body.Text = "The files have been written, and deleted from the folder. That's how it worked."
  NextButton.Enabled = False
  If closeAfter.Checked Then Close()
 End Sub
End Class

End Namespace
