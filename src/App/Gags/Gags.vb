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
  Me.Text = title : Me.Size = New Size(540, 380)
  Body.Text = text : Body.SetBounds(20, 20, 480, 225)
  NextButton.Text = "Next >" : NextButton.SetBounds(330, 290, 80, 28)
  BackButton.Text = "< Back" : BackButton.SetBounds(240, 290, 80, 28)
  CancelAction.Text = "Cancel" : CancelAction.SetBounds(420, 290, 80, 28)
  Controls.Add(Body) : Controls.Add(NextButton) : Controls.Add(BackButton) : Controls.Add(CancelAction)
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
 Private entry As New TextBox()
 Private timer As New Timer()
 Private stage As Integer
 Public Sub New(ByVal state As ActivationClock, ByVal key As String)
  MyBase.New("SolidCraft Product Activation", "Activate your copy of SolidCraft XP.")
  clock = state
  mode.Items.AddRange(New Object() {"Yes, let's activate SolidCraft over the Internet now", "Yes, I want to telephone a customer service representative", "No, remind me every few days"})
  mode.SelectedIndex = 0 : mode.SetBounds(20, 90, 480, 28) : Controls.Add(mode)
  entry.SetBounds(20, 240, 480, 25) : Controls.Add(entry)
  entry.Text = ProductKeys.InstallationId(key, Environment.MachineName)
  timer.Interval = 3000 : AddHandler timer.Tick, AddressOf Connected
  AddHandler NextButton.Click, AddressOf Advance
 End Sub
 Private Sub Advance(ByVal sender As Object, ByVal e As EventArgs)
  If stage = 2 Then Close() : Return
  If stage = 0 And mode.SelectedIndex = 2 Then Close() : Return
  If stage = 0 And mode.SelectedIndex = 0 Then
   Body.Text = "Connecting..." : NextButton.Enabled = False : timer.Start()
  Else
   If stage = 0 Then
    Body.Text = "Choose your location. Call 1-800-SOLIDXP. Installation ID:" & Environment.NewLine & entry.Text & Environment.NewLine & "Enter confirmation ID A-H, six digits each. Activating means clicking OK."
    mode.Items.Clear()
    mode.Items.AddRange(New Object() {"Upper Fillet", "Chamferia", "Lower Loft", "Bendland", "Extrudia", "Shell Coast", "Round Isles", "Flat Republic", "Radius Bay", "Sketchland", "Bolt Valley", "New Datum"})
    mode.SelectedIndex = 1 : entry.Clear() : stage = 1
   Else
    If clock.Confirm(entry.Text) Then Success()
   End If
  End If
 End Sub
 Private Sub Connected(ByVal sender As Object, ByVal e As EventArgs)
  timer.Stop() : clock.Confirm("") : Success()
 End Sub
 Private Sub Success()
  Body.Text = "Thank you. You have successfully activated your copy of SolidCraft XP."
  stage = 2 : NextButton.Enabled = True : NextButton.Text = "Finish"
 End Sub
 Protected Overrides Sub Dispose(ByVal disposing As Boolean)
  If disposing Then timer.Dispose()
  MyBase.Dispose(disposing)
 End Sub
End Class
Public Class UpgradeDialog
 Inherits GagDialog
 Public Edition As String = "Home Edition"
 Private key As New TextBox()
 Public Sub New()
  MyBase.New("Upgrade SolidCraft XP", "This feature is available in SolidCraft XP Professional. Upgrade now?")
  key.SetBounds(20, 150, 450, 24) : Controls.Add(key)
  AddHandler NextButton.Click, AddressOf Upgrade
 End Sub
 Private Sub Upgrade(ByVal sender As Object, ByVal e As EventArgs)
  If ProductKeys.Valid(key.Text) Then
   If ProductKeys.Edition(key.Text) = "Professional" Then
    Edition = "Professional" : Body.Text = "Thank you for your purchase."
    DialogResult = DialogResult.OK
    Return
   End If
  End If
  Body.Text = "The product key you typed is invalid."
 End Sub
End Class
Public Class CrashDialog
 Inherits GagDialog
 Private realCrash As Boolean
 Private sending As New Timer()
 Private sendStage As Integer
 Public Sub New(ByVal technical As String, ByVal realException As Boolean)
  MyBase.New("SolidCraft XP", "SolidCraft XP has encountered a problem and needs to close. We are sorry for the inconvenience." & Environment.NewLine & GagText.CrashSignature & Environment.NewLine & technical)
  realCrash = realException
  NextButton.Text = "Send Error Report" : NextButton.Width = 145 : NextButton.Left = 260
  CancelAction.Text = "Don't Send"
  AddHandler NextButton.Click, AddressOf SendReport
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
 Private state As SecurityState
 Public Sub New(ByVal value As SecurityState)
  MyBase.New("Security Center", "Help protect your design.")
  state = value
  Dim i As Integer
  Dim names() As String = {"Fillet Firewall", "Automatic Updates", "Virus Protection"}
  For i = 0 To 2
   Dim button As New Button()
   button.Text = names(i) & " - Recommendations" : button.Tag = i
   button.SetBounds(20, 80 + 55 * i, 460, 40) : Controls.Add(button)
   AddHandler button.Click, AddressOf Recommend
  Next
  RefreshStatus()
 End Sub
 Private Sub RefreshStatus()
  Body.Text = "Help protect your design. Shield: " & state.Colour()
 End Sub
 Private Sub Recommend(ByVal sender As Object, ByVal e As EventArgs)
  Select Case CInt(CType(sender, Button).Tag)
   Case 0 : state.FirewallOn = Not state.FirewallOn
   Case 1 : state.UpdatesOn = True : state.InstallUpdate()
   Case 2 : RaiseEvent ScanRequested(Me, EventArgs.Empty)
  End Select
  RefreshStatus()
 End Sub
 Public Event ScanRequested As EventHandler
End Class
Public Class InformationBar
 Inherits Button
 Public Sub New()
  Dock = DockStyle.Top : BackColor = Color.LightYellow : Text = CalvinRules.Blocked : Height = 28
 End Sub
End Class
Public Class MessengerWindow
 Inherits Form
 Private contacts As New ListBox()
 Private state As New MessengerState(2002)
 Public Sub New()
  Text = "SolidCraft Messenger" : Size = New Size(300, 340)
  contacts.Dock = DockStyle.Fill : Controls.Add(contacts)
  Dim i As Integer
  For i = 0 To state.Contacts.Length - 1
   contacts.Items.Add(state.Contacts(i) & " - " & state.Statuses(i))
  Next
  AddHandler contacts.DoubleClick, AddressOf Chat
 End Sub
 Private Sub Chat(ByVal sender As Object, ByVal e As EventArgs)
  If contacts.SelectedIndex < 0 Then Return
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
  searcher = New HelpSearch(GetType(HelpCenter).Assembly.GetManifestResourceStream("Help.xml"))
  query.Dock = DockStyle.Top : results.Dock = DockStyle.Fill
  Controls.Add(results) : Controls.Add(query)
  AddHandler query.TextChanged, AddressOf Search
 End Sub
 Private Sub Search(ByVal sender As Object, ByVal e As EventArgs)
  results.Items.Clear() : results.Items.AddRange(searcher.Search(query.Text).ToArray())
 End Sub
End Class
Public Class TourWindow
 Inherits GagDialog
 Private page As Integer
 Private mute As New CheckBox()
 Private titles() As String = {"Shells: room on the inside.", "Lofts: two sketches meet.", "Colour: the future has arrived.", "Calvin: advice is included.", "Activation: establish your presence."}
 Public Sub New()
  MyBase.New("SolidCraft XP Tour", "Shells: room on the inside.")
  mute.Text = "Mute" : mute.SetBounds(20, 245, 100, 24) : Controls.Add(mute)
  AddHandler mute.CheckedChanged, AddressOf MuteChanged
  LocalSounds.Play(System.IO.Path.Combine(Application.StartupPath, "Sounds/tour.wav"), True)
  AddHandler NextButton.Click, AddressOf NextPage
  AddHandler BackButton.Click, AddressOf PreviousPage
 End Sub
 Protected Overrides Sub OnFormClosed(ByVal e As FormClosedEventArgs)
  LocalSounds.Silence() : MyBase.OnFormClosed(e)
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
