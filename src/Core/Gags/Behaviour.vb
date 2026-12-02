Option Strict On
Imports System
Imports System.Collections
Imports System.Globalization
Namespace SolidCraft.Core
Public Class GagScheduler
 Private rng As Random
 Public Fast As Boolean
 Public Enabled As String = "ALL"
 Public Today As DateTime = DateTime.Today
 Public Sub New(ByVal seed As Integer, ByVal args() As String)
  rng = New Random(seed)
  Dim arg As String
  For Each arg In args
   If arg.ToUpperInvariant() = "/FAST" Then Fast = True
   If arg.ToUpperInvariant().StartsWith("/GAGS:") Then Enabled = arg.Substring(6).ToUpperInvariant()
   If arg.StartsWith("/DATE:") Then Today = DateTime.ParseExact(arg.Substring(6), "yyyy-MM-dd", CultureInfo.InvariantCulture)
  Next
 End Sub
 Public Function Allows(ByVal name As String) As Boolean
  Return Enabled = "ALL" Or ("," & Enabled & ",").IndexOf("," & name.ToUpperInvariant() & ",") >= 0
 End Function
 Public Function Delay(ByVal seconds As Double) As Double
  If Fast Then Return seconds / 50
  Return seconds
 End Function
 Public Function NextSignIn() As Double
  Return Delay(900 + rng.Next(901))
 End Function
 Public Function NextCrash() As Double
  If Fast Then Return 30
  Return 1500 + rng.Next(601)
 End Function
 Public Function CrashDue(ByVal elapsed As Double, ByVal modal As Boolean, ByVal rebuilding As Boolean) As Boolean
  Return Allows("CRASH") And elapsed >= Delay(1500) And Not modal And Not rebuilding
 End Function
End Class
Public Class CalvinRules
 Public Const Bracket As String = "It looks like you're designing a bracket. Would you like help?"
 Public Const Letter As String = "It looks like you're writing a letter. Would you like help?"
 Public Const Blocked As String = "To help protect your design, SolidCraft XP blocked this tip. Click here for options..."
 Public HiddenForSession As Boolean
 Public DisabledTips As New Hashtable()
 Private undos As New Queue()
 Private last As Double = -60
 Public Function SecondsUntilTip(ByVal seconds As Double) As Double
  Return Math.Max(0, last + 60 - seconds)
 End Function
 Public Function Trigger(ByVal action As String, ByVal text As String, ByVal seconds As Double, ByVal firstSketch As Boolean) As String
  If HiddenForSession Then Return ""
  Dim tip As String = ""
  Select Case action
   Case "rectangle"
    If firstSketch Then tip = Bracket
   Case "rename"
    If text.ToLowerInvariant().IndexOf("dear") >= 0 Or text.EndsWith(",") Then tip = Letter
   Case "undo"
    undos.Enqueue(seconds)
    While undos.Count > 0 AndAlso CDbl(undos.Peek()) < seconds - 10
     undos.Dequeue()
    End While
    If undos.Count >= 3 Then tip = "Having trouble? Undo is in the Edit menu."
   Case "fillet-failed"
    tip = "Fillets are hard. Try a smaller radius, like 0."
  End Select
  If tip = "" Or DisabledTips.ContainsKey(tip) Then Return ""
  If SecondsUntilTip(seconds) > 0 Then Return Blocked
  last = seconds
  Return tip
 End Function
End Class
Public Class BalloonQueue
 Private pending As New Queue()
 Public Current As String = ""
 Private untilTime As Double
 Public Sub Add(ByVal text As String)
  pending.Enqueue(text)
 End Sub
 Public Sub Tick(ByVal seconds As Double)
  If Current <> "" And seconds >= untilTime Then Current = ""
  If Current = "" And pending.Count > 0 Then
   Current = CStr(pending.Dequeue())
   untilTime = seconds + 10
  End If
 End Sub
 Public Sub ShowNow(ByVal text As String, ByVal seconds As Double)
  If Current <> "" Then pending.Enqueue(Current)
  Current = text : untilTime = seconds + 10
 End Sub
 Public Function Click() As String
  Dim result As String = Current
  Current = ""
  Return result
 End Function
End Class
Public Class SecurityState
 Public FirewallOn As Boolean = True
 Public UpdatesOn As Boolean
 Public VirusProtection As Boolean
 Public MonitoringOff As Boolean
 Public ServicePack2 As Boolean
 Public InstalledUpdates As New ArrayList()
 Private asked As Boolean
 Private unblocked As Boolean
 Public Function NeedsAlert(ByVal kind As Integer) As Boolean
  Return FirewallOn And Not unblocked And (kind = 6 Or kind = 7)
 End Function
 Public Function Decide(ByVal choice As String) As Boolean
  asked = True
  If choice = "Unblock" Then unblocked = True
  Return choice <> "Keep Blocking"
 End Function
 Public Sub NewSession()
  asked = False
  unblocked = False
 End Sub
 Public Function Colour() As String
  If MonitoringOff Then Return "Yellow"
  If Not FirewallOn Or Not UpdatesOn Or Not VirusProtection Then Return "Red"
  Return "Green"
 End Function
 Public Sub InstallUpdate()
  If Not InstalledUpdates.Contains("Critical Update for Loft (KB300017): makes your lofts 0 % faster") Then InstalledUpdates.Add("Critical Update for Loft (KB300017): makes your lofts 0 % faster")
 End Sub
 Public Shared Function ScanReport(ByVal openEdges As Integer, ByVal insideOut As Integer, ByVal errors As Integer) As String
  If openEdges < 0 Or insideOut < 0 Or errors < 0 Then Throw New ArgumentException("Counts cannot be negative.")
  Return "0 viruses found. " & openEdges & " open edges. " & insideOut & " inside-out faces. " & errors & " features with rebuild errors."
 End Function
End Class
Public Class GagText
 Public Const CrashSignature As String = "AppName: solidcraftxp.exe, AppVer: 1.0.0.0, ModName: fillet.dll, ModVer: 1.0.0.0, Offset: 0000beef"
 Public Shared Function AutoRecoverName(ByVal title As String) As String
  Dim c As Char
  Dim clean As String = ""
  For Each c In title
   If AscW(c) < 32 Or "<>:""/\|?*".IndexOf(c) >= 0 Then
    clean &= "_"
   Else
    clean &= c
   End If
  Next
  clean = clean.Trim().TrimEnd("."c)
  If clean.Length = 0 Then clean = "Untitled"
  Return "AutoRecover of " & clean & ".scxp"
 End Function
End Class
Public Class MessengerState
 Public Contacts() As String = {"Calvin the Caliper", "The Bend Table", "Turbo Fillet", "Stability Pack", "SolidCraft 2000"}
 Public Statuses() As String = {"Online", "Busy", "Away", "Appear Offline", "Offline since 2002"}
 Private incomingSent As Boolean
 Public Function TakeIncomingNudge() As Boolean
  If incomingSent Then Return False
  incomingSent = True : Return True
 End Function
 Private rng As Random
 Public Sub New(ByVal seed As Integer)
  rng = New Random(seed)
 End Sub
 Public Function SignIn() As String
  Return Contacts(rng.Next(Contacts.Length - 1)) & " has just signed in."
 End Function
 Public Function Reply(ByVal contact As Integer) As String
  Dim replies() As String = {CalvinRules.Bracket, "I'm in a meeting about K-factors.", "A smaller radius is still a radius.", "Stability takes time.", "Offline since 2002"}
  Return Contacts(contact) & ": " & replies(contact)
 End Function
End Class
Public Class BracketRecipe
 Public Shared Function Create(ByVal width As Double, ByVal height As Double, ByVal thickness As Double, ByVal hole As Double) As ArrayList
  If thickness <= 0 Or width <= thickness * 2 Or height <= thickness * 2 Or hole <= 0 Or hole >= thickness Then Throw New ArgumentException("The bracket needs room for its holes.")
  Dim result As New ArrayList()
  Add(result, 1, "Base sketch", width, thickness, 0)
  Add(result, 3, "Base", thickness, 0, 1)
  Add(result, 1, "Upright sketch", thickness, thickness, 0)
  Add(result, 3, "Upright", height, 0, 3)
  Add(result, 5, "Base hole", hole, 0, 2)
  CType(result(4), Feature).X = width / 2
  CType(result(4), Feature).Y = thickness / 2
  Add(result, 5, "Upright hole", hole, 0, 4)
  CType(result(5), Feature).X = thickness / 2
  CType(result(5), Feature).Y = thickness / 2
  Return result
 End Function
 Private Shared Sub Add(ByVal list As ArrayList, ByVal kind As Integer, ByVal name As String, ByVal p1 As Double, ByVal p2 As Double, ByVal reference As Integer)
  Dim f As New Feature()
  f.Kind = kind : f.Name = name : f.P1 = p1 : f.P2 = p2 : f.Ref = reference
  list.Add(f)
 End Sub
End Class

End Namespace
