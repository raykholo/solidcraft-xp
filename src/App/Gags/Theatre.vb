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
  Text = "SolidCraft XP " & edition : Size = New Size(480, 220)
  Dim label As New Label()
  label.Text = Text & Environment.NewLine & "Checking for the .NET Framework 1.1..."
  label.Font = New Font("Arial", 18, FontStyle.Bold Or FontStyle.Italic)
  label.Dock = DockStyle.Fill
  If edition = "Home Edition" Then label.ForeColor = Color.Green Else label.ForeColor = Color.DarkOrange
  progress.Dock = DockStyle.Bottom : Controls.Add(label) : Controls.Add(progress)
  clock.Interval = 15 : AddHandler clock.Tick, AddressOf Tick : clock.Start()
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
 Public Event SuppressTip As EventHandler
 Private search As New TextBox()
 Private frame As Integer
 Private clock As New Timer()
 Public Sub New()
  FormBorderStyle = FormBorderStyle.None : TopMost = True
  BackColor = Color.Magenta : TransparencyKey = Color.Magenta : Size = New Size(320, 200)
  Size = New Size(440, 310)
  Balloon.BackColor = Color.LightYellow : Balloon.SetBounds(100, 10, 330, 100) : Controls.Add(Balloon)
  Dim help As New Button() : help.Text = "Get help with designing the bracket" : help.SetBounds(100, 115, 330, 28) : Controls.Add(help)
  AddHandler help.Click, AddressOf BracketHelp
  Dim dismiss As New Button() : dismiss.Text = "Just design the bracket without help" : dismiss.SetBounds(100, 145, 330, 28) : Controls.Add(dismiss)
  AddHandler dismiss.Click, AddressOf HideCalvin
  Dim suppress As New Button() : suppress.Text = "Don't show me this tip again" : suppress.SetBounds(100, 175, 330, 28) : Controls.Add(suppress)
  AddHandler suppress.Click, AddressOf SuppressCurrentTip
  search.SetBounds(100, 210, 240, 24) : Controls.Add(search)
  Dim find As New Button() : find.Text = "Search" : find.SetBounds(345, 210, 80, 24) : Controls.Add(find)
  AddHandler find.Click, AddressOf SearchHelp
  Dim menu As New ContextMenu()
  menu.MenuItems.Add(New MenuItem("Hide", AddressOf HideCalvin))
  menu.MenuItems.Add(New MenuItem("Options...", AddressOf Options))
  menu.MenuItems.Add(New MenuItem("Animate!", AddressOf AnimateCalvin))
  ContextMenu = menu
  clock.Interval = 120 : AddHandler clock.Tick, AddressOf Tick : clock.Start()
 End Sub
 Protected Overrides Sub OnShown(ByVal e As EventArgs)
  MyBase.OnShown(e)
  surface.Location = Location : surface.Show(Me)
 End Sub
 Private Sub BracketHelp(ByVal sender As Object, ByVal e As EventArgs)
  Dim wizard As New BracketWizard() : wizard.Show(Me)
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
  If MessageBox.Show("Use Calvin?", "Calvin Options", MessageBoxButtons.YesNo) = DialogResult.No Then Hide()
 End Sub
 Private Sub AnimateCalvin(ByVal sender As Object, ByVal e As EventArgs)
  Animation = "GetAttention"
 End Sub
 Private Sub Tick(ByVal sender As Object, ByVal e As EventArgs)
  frame += 1 : surface.Animation = Animation : Invalidate()
 End Sub
 Protected Overrides Sub OnPaint(ByVal e As PaintEventArgs)
  MyBase.OnPaint(e)
  Dim jaw As Integer = 25
  If Animation = "Thinking" Or Animation = "GetAttention" Then jaw += (frame Mod 6) * 3
  e.Graphics.FillRectangle(Brushes.Silver, 30, 20, 12, 120)
  e.Graphics.FillRectangle(Brushes.Gray, 18, jaw, 55, 18)
  e.Graphics.FillRectangle(Brushes.Silver, 30, 125, 45, 12)
  Dim i As Integer
  For i = 0 To 10
   e.Graphics.DrawLine(Pens.Black, 32, 22 + i * 10, 39, 22 + i * 10)
  Next
  e.Graphics.FillEllipse(Brushes.White, 22, jaw, 15, 15) : e.Graphics.FillEllipse(Brushes.White, 40, jaw, 15, 15)
  If frame Mod 50 <> 0 Then
   e.Graphics.FillEllipse(Brushes.Black, 27, jaw + 5, 5, 5) : e.Graphics.FillEllipse(Brushes.Black, 45, jaw + 5, 5, 5)
  End If
  e.Graphics.FillPolygon(Brushes.RoyalBlue, New Point() {New Point(20, 65), New Point(45, 80), New Point(45, 65), New Point(20, 80)})
 End Sub
 Protected Overrides Sub Dispose(ByVal disposing As Boolean)
  If disposing Then clock.Dispose() : surface.Dispose()
  MyBase.Dispose(disposing)
 End Sub
End Class
Public Class BalloonHost
 Inherits ComponentModel.Component
 Private icon As New NotifyIcon()
 Private twin As New Button()
 Private queue As New BalloonQueue()
 Private popup As New Form()
 Private label As New Label()
 Public Sub New(ByVal notificationArea As Control)
  icon.Icon = SystemIcons.Information : icon.Text = "SolidCraft XP" : icon.Visible = True
  twin.Text = "SolidCraft XP" : notificationArea.Controls.Add(twin)
  popup.FormBorderStyle = FormBorderStyle.FixedToolWindow : popup.Size = New Size(320, 100)
  label.Dock = DockStyle.Fill : label.BackColor = Color.LightYellow : popup.Controls.Add(label)
  AddHandler label.Click, AddressOf Clicked
  AddHandler twin.Click, AddressOf Clicked
 End Sub
 Public Sub Enqueue(ByVal text As String)
  queue.Add(text)
 End Sub
 Public Sub Tick(ByVal seconds As Double)
  queue.Tick(seconds) : label.Text = queue.Current
  If queue.Current = "" Then popup.Hide() Else popup.Show()
 End Sub
 Public LastClicked As String = ""
 Public Event BalloonClicked As EventHandler
 Private Sub Clicked(ByVal sender As Object, ByVal e As EventArgs)
  LastClicked = queue.Click() : popup.Hide() : RaiseEvent BalloonClicked(Me, EventArgs.Empty)
 End Sub
 Protected Overrides Sub Dispose(ByVal disposing As Boolean)
  If disposing Then icon.Dispose() : popup.Dispose() : twin.Dispose()
  MyBase.Dispose(disposing)
 End Sub
End Class
Public Class NudgeAnimation
 Private target As Form
 Private original As Point
 Private moves As Integer
 Private clock As New Timer()
 Public Sub New(ByVal window As Form)
  target = window : original = window.Location
  LocalSounds.Play(Path.Combine(Application.StartupPath, "Sounds/nudge.wav"), False)
  clock.Interval = 50 : AddHandler clock.Tick, AddressOf Tick : clock.Start()
 End Sub
 Private Sub Tick(ByVal sender As Object, ByVal e As EventArgs)
  moves += 1
  If moves >= 20 Then
   target.Location = original : clock.Stop() : clock.Dispose()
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
 Private state As SecurityState
 Public Sub New(ByVal security As SecurityState, ByVal fast As Boolean)
  MyBase.New("SolidCraft XP Service Pack 2", "Permission is granted to use, copy, change and distribute this software. Keep the copyright and permission notice. There is no warranty. The fillets are your responsibility.")
  state = security
  agree.Text = "I Agree" : agree.SetBounds(20, 225, 300, 24) : Controls.Add(agree)
  progress.SetBounds(20, 255, 460, 18) : Controls.Add(progress)
  clock.Interval = 200
  If fast Then clock.Interval = 4
  AddHandler NextButton.Click, AddressOf Install
  AddHandler clock.Tick, AddressOf Tick
 End Sub
 Private Sub Install(ByVal sender As Object, ByVal e As EventArgs)
  If state.ServicePack2 Then Close() : Return
  If agree.Checked Then NextButton.Enabled = False : clock.Start()
 End Sub
 Private Sub Tick(ByVal sender As Object, ByVal e As EventArgs)
  progress.Value += 1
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
 Public Sub New(ByVal stagingFolder As String)
  MyBase.New("CD Writing Wizard", "Name this CD. The files will be written to a disc image.")
  folder = stagingFolder
  nameBox.Text = DateTime.Today.ToString("MMM dd yyyy", System.Globalization.CultureInfo.InvariantCulture)
  nameBox.SetBounds(20, 160, 450, 24) : Controls.Add(nameBox)
  AddHandler NextButton.Click, AddressOf WriteCd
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
 End Sub
End Class

End Namespace
