Option Strict On
Imports System
Imports System.Collections
Imports System.Drawing
Imports System.IO
Imports System.Windows.Forms
Imports System.Runtime.InteropServices
Imports SolidCraft.Core
Namespace SolidCraft.AppGags
Public Class LocalSounds
 <DllImport("winmm.dll", CharSet:=CharSet.Auto)> _
 Private Shared Function PlaySound(ByVal fileName As String, ByVal moduleHandle As IntPtr, ByVal flags As Integer) As Boolean
 End Function
 Public Shared Sub Play(ByVal path As String, ByVal looped As Boolean)
  Dim flags As Integer = &H20001
  If looped Then flags = flags Or 8
  PlaySound(path, IntPtr.Zero, flags)
 End Sub
 Public Shared Sub Silence()
  PlaySound(Nothing, IntPtr.Zero, 0)
 End Sub
End Class
Public Class BracketWizard
 Inherits GagDialog
 Private stepIndex As Integer
 Private inputs(3) As TextBox
 Public Recipe As ArrayList
 Public Sub New()
  MyBase.New("Bracket Wizard", "Base width, height, thickness, and hole diameter, in millimetres.")
  Dim defaults() As String = {"40", "30", "4", "2"}
  Dim i As Integer
  For i = 0 To 3
   inputs(i) = New TextBox()
   inputs(i).Text = defaults(i) : inputs(i).Visible = i = 0 : inputs(i).SetBounds(120, 180, 100, 25) : Controls.Add(inputs(i))
  Next
  Body.Height = 120
  Body.BackColor = Color.FromArgb(255, 255, 225) : Body.Font = New Font("Tahoma", 10) : Body.Text = "Step 1: Choose the base width."
  AddHandler BackButton.Click, AddressOf PreviousStep
  AddHandler NextButton.Click, AddressOf Build
 End Sub
 Protected Overrides Sub OnPaint(ByVal e As PaintEventArgs)
  MyBase.OnPaint(e)
  e.Graphics.FillPolygon(Brushes.LightYellow, New Point() {New Point(40, 135), New Point(65, 165), New Point(90, 135)})
 End Sub
 Protected Overrides Sub OnShown(ByVal e As EventArgs)
  MyBase.OnShown(e) : ShowStep()
 End Sub
 Private Sub PreviousStep(ByVal sender As Object, ByVal e As EventArgs)
  If stepIndex > 0 Then inputs(stepIndex).Hide() : stepIndex -= 1 : ShowStep()
 End Sub
 Private Sub ShowStep()
  Dim prompts() As String = {"base width", "upright height", "thickness", "hole diameter"}
  Body.Text = "Step " & (stepIndex + 1) & ": Choose the " & prompts(stepIndex) & "."
  inputs(stepIndex).Show() : ActiveControl = inputs(stepIndex) : inputs(stepIndex).SelectAll()
  BackButton.Enabled = stepIndex > 0
 End Sub
 Private Sub Build(ByVal sender As Object, ByVal e As EventArgs)
  If stepIndex < 3 Then inputs(stepIndex).Hide() : stepIndex += 1 : ShowStep() : Return
  Try
   Recipe = BracketRecipe.Create(Double.Parse(inputs(0).Text), Double.Parse(inputs(1).Text), Double.Parse(inputs(2).Text), Double.Parse(inputs(3).Text))
   DialogResult = DialogResult.OK : Close()
  Catch ex As Exception
   Body.Text = ex.Message
  End Try
 End Sub
End Class
' Shell supplies file serialization and real mesh counts; this module never substitutes a fake scan.
Public Class GagController
 Implements IDisposable
 Public Clock As ActivationClock
 Public Security As New SecurityState()
 Public Rules As New CalvinRules()
 Public Scheduler As GagScheduler
 Public Calvin As New CalvinWindow()
 Public Balloons As BalloonHost
 Private owner As Form
 Private timer As New Timer()
 Private started As DateTime = DateTime.Now
 Private toolbarSent, updateSent, signInSent, tourSent, filletSent As Boolean
 Private savedSecurity As String = ""
 Private messenger As New MessengerState(2002)
 Private nextRecover As Double = 600
 Private nextCrash As Double
 Private nextSignIn As Double = 480
 Public StartupComplete As Boolean
 Private Declare Function IsWindowEnabled Lib "user32.dll" (ByVal h As IntPtr) As Boolean
 Public Function BlockingReason() As String
  If Not StartupComplete Then Return "startup"
  If Not owner.Visible Then Return "main window hidden"
  If Rebuilding Then Return "rebuild"
  If Not IsWindowEnabled(owner.Handle) Then Return "native or modal dialog"
  Dim window As Form
  For Each window In Application.OpenForms
   If window.Visible AndAlso (window.Modal Or TypeOf window Is GagDialog Or TypeOf window Is SplashWindow) Then Return window.GetType().Name & ": " & window.Text
  Next
  Return ""
 End Function
 Public Function CanFire() As Boolean
  Return BlockingReason() = ""
 End Function
 Public Modal As Boolean
 Public Rebuilding As Boolean
 Public Event BracketCreated(ByVal recipe As ArrayList)
 Public Event SaveAutoRecover As EventHandler
 Public Event HideUnusedToolbar As EventHandler
 Public Event PersistSettings As EventHandler
 Public Event SignInToast As EventHandler
 Public Sub New(ByVal main As Form, ByVal notificationArea As Control, ByVal args() As String, ByVal activation As ActivationClock)
  owner = main : Clock = activation
  AddHandler Calvin.BracketCreated, AddressOf ApplyBracket
  AddHandler Calvin.DisableForSession, AddressOf DisableCalvin
  AddHandler Calvin.SuppressTip, AddressOf SuppressTip
  Scheduler = New GagScheduler(2002, args)
  nextCrash = Scheduler.NextCrash()
  If Scheduler.Fast Then nextSignIn = 400
  Balloons = New BalloonHost(notificationArea)
  AddHandler Balloons.BalloonClicked, AddressOf BalloonClick
  timer.Interval = 100 : AddHandler timer.Tick, AddressOf Tick : timer.Start()
 End Sub
 Private Sub ApplyBracket(ByVal recipe As ArrayList)
  RaiseEvent BracketCreated(recipe)
 End Sub
 Private Sub DisableCalvin(ByVal sender As Object, ByVal e As EventArgs)
  Rules.HiddenForSession = True
 End Sub
 Private Sub SuppressTip(ByVal sender As Object, ByVal e As EventArgs)
  Rules.DisabledTips(Calvin.Balloon.Text) = True : RaiseEvent PersistSettings(Me, EventArgs.Empty)
 End Sub
 Private Sub ThreadFailed(ByVal sender As Object, ByVal e As System.Threading.ThreadExceptionEventArgs)
  ShowCrash(e.Exception)
 End Sub
 Private Sub Tick(ByVal sender As Object, ByVal e As EventArgs)
  If Not CanFire() Then Return
  Dim currentSecurity As String = Security.ServicePack2.ToString() & Security.FirewallOn.ToString() & Security.UpdatesOn.ToString() & Security.MonitoringOff.ToString() & Security.InstalledUpdates.Count.ToString()
  If currentSecurity <> savedSecurity Then
   savedSecurity = currentSecurity : RaiseEvent PersistSettings(Me, EventArgs.Empty)
  End If
  Dim elapsed As Double = (DateTime.Now - started).TotalSeconds
  Balloons.Tick(elapsed)
  Balloons.UpdateStatus(Clock.DaysLeft(Scheduler.Today), Clock.Activated, Security)
  If Scheduler.Allows("BALLOONS") And Not toolbarSent And elapsed >= Scheduler.Delay(600) Then
   toolbarSent = True : Balloons.Enqueue("You have unused features on your toolbar. Click here to hide them.")
  End If
  If Scheduler.Allows("BALLOONS") And Not tourSent And elapsed >= Scheduler.Delay(60) Then
   tourSent = True : Balloons.Enqueue("SolidCraft XP tour: Take a tour of SolidCraft XP. Click here.")
  End If
  If Scheduler.Allows("BALLOONS") And Not filletSent And elapsed >= Scheduler.Delay(300) Then
   filletSent = True : Balloons.Enqueue("New fillets are available. Click here to see them.")
  End If
  If elapsed >= Scheduler.Delay(nextRecover) Then
   RaiseEvent SaveAutoRecover(Me, EventArgs.Empty)
   nextRecover += 600
   If Scheduler.Allows("BALLOONS") Then Balloons.Enqueue("Your part has been saved.")
  End If
  If Scheduler.Allows("SP2") And Security.ServicePack2 And Security.UpdatesOn And Not updateSent And elapsed >= Scheduler.Delay(30) Then
   updateSent = True : Balloons.Enqueue("Updates are ready for your part")
  End If
  If Scheduler.Allows("MESSENGER") And elapsed >= Scheduler.Delay(nextSignIn) Then
   If Not signInSent Then
    Balloons.Enqueue("Turbo Fillet has just signed in.") : signInSent = True
   Else
    Dim contact As New MessengerState(CInt(elapsed))
    Balloons.Enqueue(contact.SignIn())
   End If
   nextSignIn += Scheduler.NextSignIn() / Scheduler.Delay(1)
   If messenger.TakeIncomingNudge() Then
    Dim nudge As New NudgeAnimation(owner)
   End If
   RaiseEvent SignInToast(Me, EventArgs.Empty)
  End If
  If Scheduler.Allows("CRASH") And elapsed >= nextCrash And Not Modal And Not Rebuilding Then
   nextCrash += Scheduler.NextCrash()
   ShowCrash(Nothing)
  End If
 End Sub
 Private Sub BalloonClick(ByVal sender As Object, ByVal e As EventArgs)
  ' The host's public action event lets the shell route other balloon types.
  If Balloons.LastClicked.StartsWith("You have files waiting") Then System.Diagnostics.Process.Start(CType(owner, MainWindow).CdFolder())
  If Balloons.LastClicked.IndexOf("days left for activation") >= 0 Then CType(owner, MainWindow).Execute("Activate")
  If Balloons.LastClicked.StartsWith("New fillets") Then CType(owner, MainWindow).Execute("Fillet")
  If Balloons.LastClicked.StartsWith("SolidCraft XP tour") Then Gags.ShowTour(owner)
  If Balloons.LastClicked = "Updates are ready for your part" Then
   Dim update As New UpdateDialog(Security) : update.Show(owner)
  End If
  If Balloons.LastClicked.StartsWith("You have unused") Then RaiseEvent HideUnusedToolbar(Me, EventArgs.Empty)
 End Sub
 Public Sub ForceBalloon(ByVal text As String)
  If Not CanFire() Then Throw New InvalidOperationException("Action refused: " & BlockingReason())
  Balloons.ShowNow(text, (DateTime.Now - started).TotalSeconds)
 End Sub
 Public Sub ShowCrash(ByVal failure As Exception)
  If failure Is Nothing AndAlso Not CanFire() Then Throw New InvalidOperationException("Gag refused while startup, a dialog, or a rebuild is active.")
  RaiseEvent SaveAutoRecover(Me, EventArgs.Empty)
  Dim technical As String = Environment.StackTrace
  If Not failure Is Nothing Then technical = failure.ToString()
  Dim dialog As New CrashDialog(technical, Not failure Is Nothing)
  dialog.Show(owner)
 End Sub
 Public Function CalvinCooldown() As Double
  Return Rules.SecondsUntilTip((DateTime.Now - started).TotalSeconds)
 End Function
 Public Sub TriggerCalvin(ByVal action As String, ByVal text As String, ByVal firstSketch As Boolean)
  If Not CanFire() OrElse Not Scheduler.Allows("CALVIN") Then Return
  Dim tip As String = Rules.Trigger(action, text, (DateTime.Now - started).TotalSeconds, firstSketch)
  If tip = CalvinRules.Blocked Then
   Dim bar As New InformationBar() : owner.Controls.Add(bar)
  ElseIf tip <> "" Then
   Calvin.Balloon.Text = tip : Calvin.Present(owner)
  End If
 End Sub
 Public Function AllowFeature(ByVal kind As Integer) As Boolean
  If Not Security.ServicePack2 OrElse Not Security.NeedsAlert(kind) Then Return True
  Dim answer As DialogResult = MessageBox.Show(owner, "To help protect your part, Fillet Firewall has blocked some features of this command. Do you want to keep blocking this command? Yes: Keep Blocking. No: Unblock. Cancel: Ask Me Later.", "SolidCraft Security Alert", MessageBoxButtons.YesNoCancel)
  Dim choice As String = "Ask Me Later"
  If answer = DialogResult.Yes Then choice = "Keep Blocking"
  If answer = DialogResult.No Then choice = "Unblock"
  Return Security.Decide(choice)
 End Function
 Public Sub Dispose() Implements IDisposable.Dispose
  RemoveHandler Application.ThreadException, AddressOf ThreadFailed
  timer.Dispose() : Balloons.Dispose() : Calvin.Dispose()
 End Sub
End Class
End Namespace
