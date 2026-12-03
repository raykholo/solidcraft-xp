Option Strict On
Imports System
Imports System.IO
Imports System.Collections
Imports System.Drawing
Imports System.Windows.Forms
Imports SolidCraft.Core
Namespace SolidCraft.AppGags
Public Class GagDialog
 Inherits Form
 Public Body As New Label()
 Public NextButton As New Button()
 Public BackButton As New Button()
 Public CancelAction As New Button()
 Public Sub New(ByVal title As String, ByVal text As String)
  Font = New Font("Tahoma", 9) : StartPosition = FormStartPosition.CenterParent
  Me.Text = title : Me.Size = New Size(540, 380)
  Body.Text = text : Body.SetBounds(20, 20, 480, 60)
  NextButton.Text = "Next >" : NextButton.SetBounds(330, 290, 80, 28)
  BackButton.Text = "< Back" : BackButton.SetBounds(240, 290, 80, 28)
  CancelAction.Text = "Cancel" : CancelAction.SetBounds(420, 290, 80, 28)
  Controls.Add(Body) : Controls.Add(NextButton) : Controls.Add(BackButton) : Controls.Add(CancelAction)
  AcceptButton = NextButton : CancelButton = CancelAction
  AddHandler CancelAction.Click, AddressOf CancelClick
 End Sub
 Private Sub CancelClick(ByVal sender As Object, ByVal e As EventArgs)
  Close()
 End Sub
End Class
Public Class ActivationWizard
 Inherits GagDialog
 Private clock As ActivationClock
 Private mode As New ComboBox()
 Private boxes(7) As TextBox
 Private confirmationLabels(7) As Label
 Private installation As String
 Private progress As New ProgressBar()
 Private timer As New Timer()
 Private stage As Integer
 Public Sub New(ByVal state As ActivationClock, ByVal key As String)
  MyBase.New("SolidCraft Product Activation", "Activate your copy of SolidCraft XP.")
  clock = state : installation = ProductKeys.InstallationId(key, Environment.MachineName)
  mode.Items.AddRange(New Object() {"Yes, let's activate SolidCraft over the Internet now", "Yes, I want to telephone a customer service representative", "No, remind me every few days"})
  mode.SelectedIndex = 0 : mode.SetBounds(20, 90, 480, 28) : Controls.Add(mode)
  Dim i As Integer
  For i = 0 To 7
   confirmationLabels(i) = New Label() : confirmationLabels(i).Text = ChrW(65 + i).ToString()
   confirmationLabels(i).SetBounds(20 + i * 60, 165, 55, 20) : confirmationLabels(i).Visible = False : Controls.Add(confirmationLabels(i))
   boxes(i) = New TextBox() : boxes(i).MaxLength = 6
   boxes(i).SetBounds(20 + i * 60, 190, 55, 24) : boxes(i).Visible = False : Controls.Add(boxes(i))
  Next
  progress.SetBounds(20, 150, 480, 20) : progress.Visible = False : Controls.Add(progress)
  timer.Interval = 30 : AddHandler timer.Tick, AddressOf Connecting
  AddHandler NextButton.Click, AddressOf Advance
  AddHandler BackButton.Click, AddressOf PreviousPage
  BackButton.Enabled = False
 End Sub
 Private Sub Connecting(ByVal sender As Object, ByVal e As EventArgs)
  progress.Value += 1
  If progress.Value = 100 Then Connected(sender, e)
 End Sub
 Private Sub PreviousPage(ByVal sender As Object, ByVal e As EventArgs)
  If stage > 1 And stage < 5 Then stage -= 1 : TelephonePage()
 End Sub
 Private Sub TelephonePage()
  mode.Visible = stage = 1 : BackButton.Enabled = stage > 1
  Dim i As Integer
  For i = 0 To 7
   confirmationLabels(i).Visible = stage = 4
   boxes(i).Visible = stage = 4
  Next
  Select Case stage
   Case 1 : Body.Text = "Step 1: Choose your location."
   Case 2 : Body.Text = "Step 2: Call the number below: 1-800-SOLIDXP"
   Case 3
    Body.Text = "Step 3: Installation ID" & Environment.NewLine
    For i = 0 To 7
     Body.Text &= installation.Substring(i * 6, 6) & " "
    Next
   Case 4 : Body.Text = "Step 4: Confirmation ID A-H, six digits each. All blank also activates. Activating means clicking OK."
  End Select
 End Sub
 Private Sub Advance(ByVal sender As Object, ByVal e As EventArgs)
  If stage = 5 Then Close() : Return
  If stage = 0 Then
   If mode.SelectedIndex = 2 Then Close() : Return
   If mode.SelectedIndex = 0 Then
    Body.Text = "Connecting..." : mode.Hide() : progress.Show() : NextButton.Enabled = False : timer.Start() : Return
   End If
   mode.Items.Clear()
   mode.Items.AddRange(New Object() {"Upper Fillet", "Chamferia", "Lower Loft", "Bendland", "Extrudia", "Shell Coast", "Round Isles", "Flat Republic", "Radius Bay", "Sketchland", "Bolt Valley", "New Datum"})
   mode.SelectedIndex = 0 : stage = 1
  ElseIf stage < 4 Then
   stage += 1
  Else
   Dim confirmation As String = ""
   Dim i As Integer
   For i = 0 To 7
    If boxes(i).Text.Length <> 0 And boxes(i).Text.Length <> 6 Then Return
    confirmation &= boxes(i).Text
   Next
   If clock.Confirm(confirmation) Then Success()
   Return
  End If
  TelephonePage()
 End Sub
 Private Sub Connected(ByVal sender As Object, ByVal e As EventArgs)
  timer.Stop() : clock.Confirm("") : Success()
 End Sub
 Private Sub Success()
  Body.Text = "Thank you. You have successfully activated your copy of SolidCraft XP."
  stage = 5 : mode.Hide() : progress.Hide() : BackButton.Enabled = False
  Dim box As TextBox
  For Each box In boxes
   box.Hide()
  Next
  Dim caption As Label
  For Each caption In confirmationLabels
   caption.Hide()
  Next
  NextButton.Enabled = True : NextButton.Text = "Finish"
 End Sub
 Protected Overrides Sub Dispose(ByVal disposing As Boolean)
  If disposing Then timer.Dispose()
  MyBase.Dispose(disposing)
 End Sub
End Class
Public Class UpgradeDialog
 Inherits GagDialog
 Public Edition As String = "Home Edition"
 Public ProductKey As String = ""
 Private key As New TextBox()
 Public Sub New()
  MyBase.New("Upgrade SolidCraft XP", "This feature is available in SolidCraft XP Professional. Upgrade now?")
  key.SetBounds(20, 150, 450, 24) : Controls.Add(key)
  AddHandler NextButton.Click, AddressOf Upgrade
 End Sub
 Private Sub Upgrade(ByVal sender As Object, ByVal e As EventArgs)
  If ProductKeys.Valid(key.Text) Then
   If ProductKeys.Edition(key.Text) = "Professional" Then
    ProductKey = key.Text : Edition = "Professional" : Body.Text = "Thank you for your purchase."
    DialogResult = DialogResult.OK
    Return
   End If
  End If
  Body.Text = "The product key you typed is invalid."
 End Sub
End Class
Public Class CrashDialog
 Inherits GagDialog
 Private details As String
 Private realCrash As Boolean
 Private sending As New Timer()
 Private sendStage As Integer
 Public Sub New(ByVal technical As String, ByVal realException As Boolean)
  MyBase.New("SolidCraft XP", "SolidCraft XP has encountered a problem and needs to close. We are sorry for the inconvenience." & Environment.NewLine & GagText.CrashSignature & Environment.NewLine & technical)
  Body.SetBounds(0, 0, 540, 76)
  Body.Padding = New Padding(62, 10, 16, 10)
  Body.Font = New Font("Tahoma", 10, FontStyle.Bold)
  Dim emblem As New PictureBox()
  emblem.Image = SystemIcons.Error.ToBitmap() : emblem.BackColor = Color.RoyalBlue
  emblem.SetBounds(14, 20, 32, 32) : Controls.Add(emblem) : emblem.BringToFront()
  Icon = SystemIcons.Error
  details = technical : realCrash = realException
  Body.Text = "SolidCraft XP has encountered a problem and needs to close. We are sorry for the inconvenience."
  Dim explanation As New Label()
  explanation.Text = "If you were in the middle of something, the information you were working on might be lost." & Environment.NewLine & "Please tell SolidCraft about this problem. We have created an error report that you can send to help us improve SolidCraft XP. We will treat this report as confidential and anonymous."
  explanation.SetBounds(20, 90, 480, 150) : Controls.Add(explanation)
  Body.BackColor = Color.RoyalBlue : Body.ForeColor = Color.White
  Dim link As New LinkLabel()
  link.Text = "To see what data this error report contains, click here."
  link.SetBounds(20, 250, 480, 30) : Controls.Add(link)
  AddHandler link.LinkClicked, AddressOf ShowDetails
  BackButton.Hide()
  NextButton.Text = "Send Error Report" : NextButton.Width = 145 : NextButton.Left = 260
  CancelAction.Text = "Don't Send"
  AddHandler NextButton.Click, AddressOf SendReport
 End Sub
 Public Function ReportText() As String
  Dim kind As String = "scheduled"
  If realCrash Then kind = "real"
  Return "Crash kind: " & kind & Environment.NewLine & details
 End Function
 Private Sub ShowDetails(ByVal sender As Object, ByVal e As LinkLabelLinkClickedEventArgs)
  Dim dialog As New Form() : dialog.Text = "Error signature" : dialog.Size = New Size(600, 400)
  Dim signature As New Label() : signature.Text = GagText.CrashSignature : signature.Dock = DockStyle.Top : signature.Height = 60
  Dim technical As New TextBox() : technical.Multiline = True : technical.ReadOnly = True
  technical.ScrollBars = ScrollBars.Both : technical.Text = details : technical.Dock = DockStyle.Fill
  dialog.Controls.Add(technical) : dialog.Controls.Add(signature) : dialog.Show(Me)
 End Sub
 Private Sub SendReport(ByVal sender As Object, ByVal e As EventArgs)
  Body.Text = "Sending..." : NextButton.Enabled = False
  sending.Interval = 1000 : AddHandler sending.Tick, AddressOf Sent : sending.Start()
 End Sub
 Private Sub Sent(ByVal sender As Object, ByVal e As EventArgs)
  sendStage += 1
  If sendStage = 1 Then Body.Text = "Thank you." Else sending.Stop() : Close()
 End Sub
 Protected Overrides Sub Dispose(ByVal disposing As Boolean)
  If disposing Then sending.Dispose()
  MyBase.Dispose(disposing)
 End Sub
 Protected Overrides Sub OnFormClosed(ByVal e As FormClosedEventArgs)
  MyBase.OnFormClosed(e)
  If realCrash Then Application.Exit()
 End Sub
End Class
Public Class SecurityCenter
 Inherits GagDialog
 Private lamps(2) As Label
 Private statuses(2) As Label
 Private state As SecurityState
 Public Sub New(ByVal value As SecurityState)
  MyBase.New("Security Center", "Help protect your design.")
  state = value
  Dim i As Integer
  Dim names() As String = {"Fillet Firewall", "Automatic Updates", "Virus Protection"}
  For i = 0 To 2
   Dim button As New Button()
   button.Text = names(i) & " - Recommendations" : button.Tag = i
   lamps(i) = New Label() : lamps(i).SetBounds(20, 80 + 55 * i, 250, 40) : Controls.Add(lamps(i))
   lamps(i).BackColor = Color.FromArgb(241, 245, 250) : lamps(i).Text = names(i) : lamps(i).TextAlign = ContentAlignment.MiddleLeft
   statuses(i) = New Label() : statuses(i).SetBounds(175, 80 + 55 * i, 95, 40)
   statuses(i).BackColor = lamps(i).BackColor : statuses(i).TextAlign = ContentAlignment.MiddleCenter
   Controls.Add(statuses(i)) : statuses(i).BringToFront()
   button.SetBounds(275, 80 + 55 * i, 220, 40) : Controls.Add(button)
   AddHandler button.Click, AddressOf Recommend
  Next
  RefreshStatus()
 End Sub
 Private Sub RefreshStatus()
  Body.Text = "Help protect your design. Shield: " & state.Colour()
  Dim enabled() As Boolean = {state.FirewallOn, state.UpdatesOn, state.VirusProtection}
  Dim names() As String = {"Fillet Firewall", "Automatic Updates", "Virus Protection"}
  Dim i As Integer
  For i = 0 To 2
   statuses(i).ForeColor = Color.Firebrick : statuses(i).Text = "OFF"
   If enabled(i) Then statuses(i).ForeColor = Color.DarkGreen : statuses(i).Text = "ON"
   If state.MonitoringOff Then statuses(i).ForeColor = Color.DarkGoldenrod : statuses(i).Text = "Monitoring off"
  Next
 End Sub
 Private Sub Recommend(ByVal sender As Object, ByVal e As EventArgs)
  Select Case CInt(CType(sender, Button).Tag)
   Case 0 : state.FirewallOn = Not state.FirewallOn
   Case 1
    state.UpdatesOn = True
    Dim update As New UpdateDialog(state) : update.Show(Me)
   Case 2 : RaiseEvent ScanRequested(Me, EventArgs.Empty)
  End Select
  RefreshStatus()
 End Sub
 Public Event ScanRequested As EventHandler
End Class
Public Class UpdateDialog
 Inherits GagDialog
 Private state As SecurityState
 Private clock As New Timer()
 Public Sub New(ByVal value As SecurityState)
  MyBase.New("Automatic Updates", "Critical Update for Loft (KB300017): makes your lofts 0 % faster")
  state = value : NextButton.Text = "Install" : BackButton.Hide()
  clock.Interval = 2000 : AddHandler clock.Tick, AddressOf Installed
  AddHandler NextButton.Click, AddressOf Install
 End Sub
 Private Sub Install(ByVal sender As Object, ByVal e As EventArgs)
  NextButton.Enabled = False : Body.Text = "Installing..." : clock.Start()
 End Sub
 Private Sub Installed(ByVal sender As Object, ByVal e As EventArgs)
  clock.Stop() : state.InstallUpdate() : Body.Text = "Installed Updates" & Environment.NewLine & CStr(state.InstalledUpdates(0))
  NextButton.Hide() : CancelAction.Text = "Close"
 End Sub
 Protected Overrides Sub Dispose(ByVal disposing As Boolean)
  If disposing Then clock.Dispose()
  MyBase.Dispose(disposing)
 End Sub
End Class
Public Class InstalledUpdatesDialog
 Inherits GagDialog
 Public Sub New(ByVal state As SecurityState)
  MyBase.New("Installed Updates", "Installed Updates")
  Body.Height = 225
  Dim item As String
  For Each item In state.InstalledUpdates
   Body.Text &= Environment.NewLine & item
  Next
  BackButton.Hide() : NextButton.Hide()
 End Sub
End Class
Public Class InformationBar
 Inherits Button
 Public Sub New()
  Dock = DockStyle.Top : BackColor = Color.LightYellow : Text = CalvinRules.Blocked : Height = 28
 End Sub
End Class
Public Class ContactList
 Inherits ListBox
 Public Sub OpenSelection()
  If SelectedIndex >= 0 Then MyBase.OnDoubleClick(EventArgs.Empty)
 End Sub
End Class
Public Class MessengerWindow
 Inherits Form
 Private contacts As New ContactList()
 Private state As New MessengerState(2002)
 Private WithEvents refreshLan As New Timer()
 Private addresses As New ArrayList()
 Public Sub New()
  Text = "SolidCraft Messenger" : Size = New Size(300, 340)
  contacts.Dock = DockStyle.Fill : Controls.Add(contacts)
  Dim closeButton As New Button() : closeButton.Text = "Close" : closeButton.Dock = DockStyle.Bottom
  Controls.Add(closeButton) : AddHandler closeButton.Click, AddressOf CloseContacts
  Dim i As Integer
  For i = 0 To state.Contacts.Length - 1
   contacts.Items.Add(state.Contacts(i) & " - " & state.Statuses(i))
  Next
  Dim sendPart As New Button(), nudgePart As New Button()
  sendPart.Text = "Send a part" : sendPart.Dock = DockStyle.Bottom
  nudgePart.Text = "Nudge" : nudgePart.Dock = DockStyle.Bottom
  Controls.Add(sendPart) : Controls.Add(nudgePart)
  AddHandler sendPart.Click, AddressOf SendLan
  AddHandler nudgePart.Click, AddressOf NudgeLan
  refreshLan.Interval = 2000 : refreshLan.Start()
  AddHandler contacts.DoubleClick, AddressOf Chat
 End Sub
 Private Sub RefreshPeers(ByVal sender As Object, ByVal e As EventArgs) Handles refreshLan.Tick
  If Not TypeOf Owner Is MainWindow Then Return
  Dim service As LanService = CType(Owner, MainWindow).NetworkMessenger
  Dim selected As Integer = contacts.SelectedIndex
  While contacts.Items.Count > state.Contacts.Length
   contacts.Items.RemoveAt(contacts.Items.Count - 1)
  End While
  addresses.Clear()
  Dim key As Object
  For Each key In service.Peers.Keys
   addresses.Add(CStr(key)) : contacts.Items.Add(CStr(service.Peers(key)) & " - Online")
  Next
  If selected < contacts.Items.Count Then contacts.SelectedIndex = selected
 End Sub
 Private Sub SendLan(ByVal sender As Object, ByVal e As EventArgs)
  SendToPeer(3)
 End Sub
 Private Sub NudgeLan(ByVal sender As Object, ByVal e As EventArgs)
  SendToPeer(2)
 End Sub
 Private Sub SendToPeer(ByVal kind As Byte)
  Dim index As Integer = contacts.SelectedIndex - state.Contacts.Length
  If index < 0 Or index >= addresses.Count Then Return
  Try
   CType(Owner, MainWindow).NetworkMessenger.Send(CStr(addresses(index)), kind)
  Catch ex As Exception
   MessageBox.Show(Me, ex.Message, "Messenger")
  End Try
 End Sub
 Protected Overrides Sub OnClosed(ByVal e As EventArgs)
  refreshLan.Stop() : refreshLan.Dispose() : MyBase.OnClosed(e)
 End Sub
 Private Sub CloseContacts(ByVal sender As Object, ByVal e As EventArgs)
  Close()
 End Sub
 Private Sub Chat(ByVal sender As Object, ByVal e As EventArgs)
  If contacts.SelectedIndex < 0 Or contacts.SelectedIndex >= state.Contacts.Length Then Return
  Dim chat As New ChatWindow(state, contacts.SelectedIndex, Me.Owner)
  chat.Show(Me)
 End Sub
End Class
Public Class HelpCenter
 Inherits Form
 Private query As New TextBox()
 Private results As New ListBox()
 Private searcher As HelpSearch
 Public Sub New()
  Text = "Help and Support Center" : Size = New Size(650, 420)
  Font = New Font("Tahoma", 9) : StartPosition = FormStartPosition.CenterParent
  Padding = New Padding(18)
  Dim banner As New Label() : banner.Text = "Help and Support Center"
  banner.Font = New Font("Tahoma", 16, FontStyle.Bold) : banner.ForeColor = Color.White
  banner.BackColor = Color.RoyalBlue : banner.Padding = New Padding(12) : banner.Height = 64 : banner.Dock = DockStyle.Top
  searcher = New HelpSearch(GetType(HelpCenter).Assembly.GetManifestResourceStream("Help.xml"))
  query.Dock = DockStyle.Top : results.Dock = DockStyle.Fill
  Controls.Add(results) : Controls.Add(query) : ActiveControl = query
  Dim closeButton As New Button() : closeButton.Text = "Close" : closeButton.Dock = DockStyle.Bottom
  Controls.Add(closeButton) : Controls.Add(banner) : AddHandler closeButton.Click, AddressOf CloseHelp
  AddHandler query.TextChanged, AddressOf Search
 End Sub
 Private Sub CloseHelp(ByVal sender As Object, ByVal e As EventArgs)
  Close()
 End Sub
 Protected Overrides Sub OnShown(ByVal e As EventArgs)
  MyBase.OnShown(e) : ActiveControl = query : query.Focus()
 End Sub
 Private Sub Search(ByVal sender As Object, ByVal e As EventArgs)
  results.Items.Clear() : results.Items.AddRange(searcher.Search(query.Text).ToArray())
 End Sub
End Class
Public Class TourWindow
 Inherits GagDialog
 Private page As Integer
 Private animation As New Timer()
 Private phase As Integer
 Private mute As New CheckBox()
 Private titles() As String = {"Shells: room on the inside.", "Lofts: two sketches meet.", "Colour: the future has arrived.", "Calvin: advice is included.", "Activation: establish your presence."}
 Public Sub New()
  MyBase.New("SolidCraft XP Tour", "Shells: room on the inside.")
  animation.Interval = 80 : AddHandler animation.Tick, AddressOf AnimateTitle : animation.Start()
  mute.Text = "Mute" : mute.SetBounds(20, 245, 100, 24) : Controls.Add(mute)
  AddHandler mute.CheckedChanged, AddressOf MuteChanged
  LocalSounds.Play(System.IO.Path.Combine(Application.StartupPath, "Sounds/tour.wav"), True)
  AddHandler NextButton.Click, AddressOf NextPage
  AddHandler BackButton.Click, AddressOf PreviousPage
 End Sub
 Protected Overrides Sub OnFormClosed(ByVal e As FormClosedEventArgs)
  LocalSounds.Silence() : MyBase.OnFormClosed(e)
 End Sub
 Private Sub AnimateTitle(ByVal sender As Object, ByVal e As EventArgs)
  phase += 1 : Body.Left = 25 + CInt(5 * Math.Sin(phase / 5.0))
  Body.ForeColor = Color.FromArgb(30, 70 + (phase Mod 100), 200)
 End Sub
 Protected Overrides Sub Dispose(ByVal disposing As Boolean)
  If disposing Then animation.Dispose()
  MyBase.Dispose(disposing)
 End Sub
 Private Sub MuteChanged(ByVal sender As Object, ByVal e As EventArgs)
  If mute.Checked Then
   LocalSounds.Silence()
  Else
   LocalSounds.Play(System.IO.Path.Combine(Application.StartupPath, "Sounds/tour.wav"), True)
  End If
 End Sub
 Private Sub NextPage(ByVal sender As Object, ByVal e As EventArgs)
  page = Math.Min(4, page + 1) : Body.Text = titles(page)
 End Sub
 Private Sub PreviousPage(ByVal sender As Object, ByVal e As EventArgs)
  page = Math.Max(0, page - 1) : Body.Text = titles(page)
 End Sub
End Class
Public Class Gags
 Public Shared Sub ShowInstalledUpdates(ByVal owner As Form, ByVal state As SecurityState)
  Dim dialog As New InstalledUpdatesDialog(state) : dialog.Show(owner)
 End Sub
 Public Shared Function ShowActivation(ByVal owner As Form, ByVal clock As ActivationClock, ByVal key As String) As ActivationWizard
  Dim dialog As New ActivationWizard(clock, key) : dialog.Show(owner) : Return dialog
 End Function
 Public Shared Function ShowUpgrade(ByVal owner As Form) As String
  Dim dialog As New UpgradeDialog()
  Try
   dialog.ShowDialog(owner)
   Return dialog.Edition
  Finally
   dialog.Dispose()
  End Try
 End Function
 Public Shared Sub ShowHelp(ByVal owner As Form)
  Dim dialog As New HelpCenter() : dialog.Show(owner)
 End Sub
 Public Shared Sub ShowMessenger(ByVal owner As Form)
  Dim dialog As New MessengerWindow() : dialog.Show(owner)
 End Sub
 Public Shared Sub ShowTour(ByVal owner As Form)
  Dim dialog As New TourWindow() : dialog.Show(owner)
 End Sub
 Public Shared Sub ShowSecurity(ByVal owner As Form, ByVal state As SecurityState)
  Dim dialog As New SecurityCenter(state) : dialog.Show(owner)
 End Sub
End Class

End Namespace
