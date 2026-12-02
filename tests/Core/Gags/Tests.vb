Option Strict On
Imports System
Imports System.IO
Imports System.Text
Imports System.Collections
Imports SolidCraft.Core
Public Class GagTests
 Private count As Integer
 Private Sub Check(ByVal value As Boolean, ByVal name As String)
  count += 1
  If Not value Then Throw New Exception(name)
 End Sub
 <Test()> Public Sub AllGagChecks()
  Try
   Check(ProductKeys.Valid(ProductKeys.Sticker), "sticker")
   Check(Not ProductKeys.Valid("bad"), "bad key")
   Check(ProductKeys.Edition("H" & ProductKeys.Sticker.Substring(1)) = "Home Edition", "home")
   Check(ProductKeys.Edition(ProductKeys.Sticker) = "Professional", "pro")
   Dim id As String = ProductKeys.InstallationId(ProductKeys.Sticker, "local")
   Check(id.Length = 48 And id = ProductKeys.InstallationId(ProductKeys.Sticker, "local"), "stable ID")
   Dim c As Char
   For Each c In id
    Check(c >= "0"c And c <= "9"c, "digits")
   Next
   Dim clock As New ActivationClock(New DateTime(2026, 1, 1))
   Check(clock.DaysLeft(New DateTime(2026, 2, 1)) = 0, "expired")
   clock.Save(".lane/activation.xml")
   Dim loaded As New ActivationClock(DateTime.Today)
   loaded.Load(".lane/activation.xml")
   Check(Not loaded.Tampered, "checksum round trip")
   Dim xml As String = File.ReadAllText(".lane/activation.xml").Replace("2026-01-01", "2026-01-02")
   File.WriteAllText(".lane/activation.xml", xml)
   loaded.Load(".lane/activation.xml")
   Check(loaded.Tampered And loaded.DaysLeft(DateTime.Today) = 0, "tamper")
   Check(Not loaded.Confirm("12") And loaded.Confirm("") And loaded.Activated, "confirmation")
   Dim scheduler As New GagScheduler(42, New String() {"/FAST", "/GAGS:CRASH", "/DATE:2026-02-01"})
   Check(scheduler.Allows("CRASH") And Not scheduler.Allows("SP2"), "switches")
   Check(scheduler.Delay(600) = 12 And scheduler.Today.Month = 2, "fast date")
   Check(Not scheduler.CrashDue(100, True, False) And scheduler.CrashDue(100, False, False), "modal guard")
   Dim rules As New CalvinRules()
   Check(rules.SecondsUntilTip(0) = 0, "initial Calvin tip is ready")
   Check(rules.Trigger("rectangle", "", 0, True) = CalvinRules.Bracket, "bracket trigger")
   Check(rules.SecondsUntilTip(1) = 59, "Calvin cooldown reports remaining time")
   Check(rules.SecondsUntilTip(60) = 0, "Calvin cooldown expires at one minute")
   Check(rules.Trigger("rename", "Dear part", 1, False) = CalvinRules.Blocked, "rate limit")
   Check(rules.SecondsUntilTip(2) = 58, "blocked tips do not extend cooldown")
   Check(rules.Trigger("rename", "Part,", 61, False) = CalvinRules.Letter, "letter trigger")
   rules.Trigger("undo", "", 125, False) : rules.Trigger("undo", "", 127, False)
   Check(rules.Trigger("undo", "", 130, False).StartsWith("Having trouble"), "undo trigger")
   rules.HiddenForSession = True
   Check(rules.Trigger("rectangle", "", 300, True) = "", "session hidden")
   Dim restartedRules As New CalvinRules()
   Check(restartedRules.Trigger("rectangle", "", 0, True) = CalvinRules.Bracket, "restart restores Calvin")
   Dim incoming As New MessengerState(1)
   Check(incoming.TakeIncomingNudge() And Not incoming.TakeIncomingNudge(), "one incoming nudge")
   Dim forced As New BalloonQueue()
   forced.Add("first") : forced.Add("second") : forced.Tick(0)
   forced.ShowNow("forced", 1)
   Check(forced.Current = "forced", "forced balloon is immediately visible")
   forced.Tick(10)
   Check(forced.Current = "forced", "forced balloon has its own lifetime")
   Check(forced.Click() = "forced", "forced balloon routes its own action")
   forced.Tick(11)
   Check(forced.Current = "second", "queued balloons survive forced display")
   forced.Click() : forced.Tick(12)
   Check(forced.Current = "first", "interrupted balloon is retained")
   Dim q As New BalloonQueue()
   q.Add("one") : q.Add("two") : q.Tick(0)
   Check(q.Current = "one", "balloon first") : q.Tick(10)
   Check(q.Current = "two" And q.Click() = "two", "balloon expiry click")
   Dim security As New SecurityState()
   Check(security.NeedsAlert(6) And Not security.Decide("Keep Blocking"), "firewall blocks")
   security.NewSession() : security.Decide("Unblock")
   Check(Not security.NeedsAlert(7), "firewall unblock")
   security.InstallUpdate() : security.InstallUpdate()
   Check(security.InstalledUpdates.Count = 1 And security.Colour() = "Red", "updates")
   Dim settingsText As New StringWriter()
   Dim writer As New System.Xml.XmlTextWriter(settingsText)
   GagSettings.Write(writer, security, rules) : writer.Flush()
   Dim document As New System.Xml.XmlDocument() : document.LoadXml(settingsText.ToString())
   Dim restoredSecurity As New SecurityState()
   Dim restoredRules As New CalvinRules()
   GagSettings.Read(document.DocumentElement, restoredSecurity, restoredRules)
   Check(Not restoredRules.HiddenForSession, "hidden state is run only")
   Check(restoredSecurity.InstalledUpdates.Count = 1, "installed update survives restart")
   writer.Close()
   Check(SecurityState.ScanReport(2, 1, 3).IndexOf("2 open edges") >= 0, "scan counts")
   Check(GagText.AutoRecoverName("a/b") = "AutoRecover of a_b.scxp", "recover name")
   Dim recipe As ArrayList = BracketRecipe.Create(40, 30, 4, 2)
   Check(recipe.Count = 6 And CType(recipe(1), Feature).Kind = 3 And CType(recipe(5), Feature).Kind = 5, "recipe")
   Dim messenger As New MessengerState(2)
   Check(messenger.Reply(1).IndexOf("K-factors") >= 0, "reply")
   Dim stream As New FileStream("src/App/Gags/Help.xml", FileMode.Open)
   Dim help As New HelpSearch(stream) : stream.Close()
   Check(CStr(help.Search("shell")(0)).StartsWith("Shell:"), "help rank")
   Dim files As New SortedList()
   files.Add("a part.scxp", Encoding.UTF8.GetBytes("part")) : files.Add("plate.stl", New Byte() {0, 1, 255})
   IsoWriter.Write(".lane/test.iso", "SCXP_TEST", files)
   Dim image() As Byte = File.ReadAllBytes(".lane/test.iso")
   Check(image.Length Mod 2048 = 0 And Encoding.ASCII.GetString(image, &H8001, 5) = "CD001", "ISO header")
   ' Independent Joliet reader: follow the SVD root record and each directory extent.
   Dim root As Integer = BitConverter.ToInt32(image, 17 * 2048 + 158) * 2048
   Dim offset As Integer = root
   Dim found As Integer = 0
   While image(offset) <> 0
    Dim n As Integer = image(offset + 32)
    If n > 1 Then
     Dim name As String = Encoding.BigEndianUnicode.GetString(image, offset + 33, n)
     Dim extent As Integer = BitConverter.ToInt32(image, offset + 2) * 2048
     Dim length As Integer = BitConverter.ToInt32(image, offset + 10)
     Check(files.ContainsKey(name), "Joliet name")
     Dim expected() As Byte = CType(files(name), Byte())
     Check(length = expected.Length, "ISO size")
     Dim i As Integer
     For i = 0 To length - 1
      Check(image(extent + i) = expected(i), "ISO bytes")
     Next
     found += 1
    End If
    offset += image(offset)
   End While
   Check(found = 2, "ISO file count")
   Dim many As New SortedList()
   Dim index As Integer
   For index = 1 To 150
    many.Add("long original part name " & index.ToString("000") & ".scxp", New Byte() {CByte(index)})
   Next
   IsoWriter.Write(".lane/many.iso", "MANY", many)
   image = File.ReadAllBytes(".lane/many.iso")
   root = BitConverter.ToInt32(image, 17 * 2048 + 158) * 2048
   Dim endRoot As Integer = root + BitConverter.ToInt32(image, 17 * 2048 + 166)
   offset = root : found = 0
   While offset < endRoot
    If image(offset) = 0 Then
     offset = ((offset \ 2048) + 1) * 2048
    Else
     Dim n As Integer = image(offset + 32)
     Check(offset Mod 2048 + image(offset) <= 2048, "record sector boundary")
     If n > 1 Then
      Dim name As String = Encoding.BigEndianUnicode.GetString(image, offset + 33, n)
      Check(many.ContainsKey(name), "many Joliet name")
      Dim extent As Integer = BitConverter.ToInt32(image, offset + 2) * 2048
      Check(image(extent) = CType(many(name), Byte())(0), "many bytes")
      found += 1
     End If
     offset += image(offset)
    End If
   End While
   Check(found = 150, "multi-sector directory")
   Console.WriteLine("Tests run: " & count & ", Failures: 0")
  Catch ex As Exception
   Console.WriteLine("Tests run: " & count & ", Failures: 1: " & ex.ToString())
   Throw
  End Try
 End Sub
End Class
