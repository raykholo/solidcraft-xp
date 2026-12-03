Imports System
Imports System.IO
Imports System.Text
Imports System.Net
Imports System.Net.Sockets
Imports System.Drawing
Imports System.Drawing.Imaging
Imports System.Windows.Forms
' Same line framing as modRemote: dot-stuffed text, then a single dot line.
' The UI timer keeps modal dialogs controllable without cross-thread calls.
Public Class RemoteControl
    Private host As MainWindow
    Private listener As TcpListener
    Private client As TcpClient
    Private pending As String = ""
    Private timer As System.Threading.Timer
    Private stopping As Boolean
    Private Class Request
        Public Line As String
        Public State As Integer
        Public Started As New System.Threading.ManualResetEvent(False)
    End Class
    Private Delegate Sub LineHandler(ByVal request As Request)
    Private description As String = ""
    Public Sub CaptureDescription()
        Dim current As String = Describe(host), window As Form
        For Each window In Application.OpenForms
            If Not window Is host AndAlso Not window.IsMdiChild AndAlso window.Visible Then current &= vbLf & Describe(window)
        Next
        description = current
    End Sub
    Private Sub SnapshotDescription(ByVal request As Request)
        Try
            CaptureDescription()
        Finally
            request.Started.Set()
        End Try
    End Sub
    Private offer As String = "New"
    Private waitUntil As DateTime = DateTime.MinValue
    Private Declare Function SetCursorPos Lib "user32.dll" (ByVal x As Integer, ByVal y As Integer) As Boolean
    Private Declare Sub mouse_event Lib "user32.dll" (ByVal flags As Integer, ByVal x As Integer, ByVal y As Integer, ByVal data As Integer, ByVal extra As IntPtr)
    Private Declare Function GetDesktopWindow Lib "user32.dll" () As IntPtr
    Private Declare Function GetWindow Lib "user32.dll" (ByVal h As IntPtr, ByVal relation As Integer) As IntPtr
    Private Declare Function GetWindowText Lib "user32.dll" Alias "GetWindowTextA" (ByVal h As IntPtr, ByVal text As StringBuilder, ByVal count As Integer) As Integer
    Private Declare Function GetWindowThreadProcessId Lib "user32.dll" (ByVal h As IntPtr, ByRef process As Integer) As Integer
    Private Declare Function IsWindowVisible Lib "user32.dll" (ByVal h As IntPtr) As Boolean
    Private Declare Function PostMessage Lib "user32.dll" Alias "PostMessageA" (ByVal h As IntPtr, ByVal message As Integer, ByVal w As IntPtr, ByVal l As IntPtr) As Boolean
    Private Declare Function SendMessageTimeout Lib "user32.dll" Alias "SendMessageTimeoutA" (ByVal h As IntPtr, ByVal message As Integer, ByVal w As IntPtr, ByVal text As StringBuilder, ByVal flags As Integer, ByVal timeout As Integer, ByRef result As IntPtr) As IntPtr
    Private Sub ReadCaption(ByVal h As IntPtr, ByVal text As StringBuilder)
        Dim result As IntPtr
        SendMessageTimeout(h, &HD, New IntPtr(text.Capacity), text, 2, 100, result)
    End Sub
    Private Declare Function GetFocus Lib "user32.dll" () As IntPtr
    Private Declare Function NativeMessage Lib "user32.dll" Alias "SendMessageA" (ByVal h As IntPtr, ByVal message As Integer, ByVal w As IntPtr, ByVal l As IntPtr) As IntPtr
    Private Declare Function TextMessage Lib "user32.dll" Alias "SendMessageA" (ByVal h As IntPtr, ByVal message As Integer, ByVal w As IntPtr, ByVal text As String) As IntPtr
    Private Declare Function GetForegroundWindow Lib "user32.dll" () As IntPtr
    Private Declare Function GetClassName Lib "user32.dll" Alias "GetClassNameA" (ByVal h As IntPtr, ByVal text As StringBuilder, ByVal count As Integer) As Integer
    Private Function AnswerDialog(ByVal button As String) As Boolean
        Dim h As IntPtr = GetWindow(GetDesktopWindow(), 5), process As Integer
        While h <> IntPtr.Zero
            GetWindowThreadProcessId(h, process)
            Dim kind As New StringBuilder(128)
            GetClassName(h, kind, kind.Capacity)
            If process = Diagnostics.Process.GetCurrentProcess().Id And IsWindowVisible(h) And kind.ToString() = "#32770" Then
                NativeChildren(h, button)
                If button = "yes" Then NativeChildren(h, "OK")
                Return True
            End If
            h = GetWindow(h, 2)
        End While
        Return False
    End Function
    Private Function NativeWindows(ByVal click As String, Optional ByVal nativeOnly As Boolean = False) As String
        Dim active As New StringBuilder(512)
        ReadCaption(GetForegroundWindow(), active)
        Dim h As IntPtr = GetWindow(GetDesktopWindow(), 5), result As String = "Active window: " & active.ToString() & vbLf
        Dim process As Integer
        While h <> IntPtr.Zero
            GetWindowThreadProcessId(h, process)
            If process = Diagnostics.Process.GetCurrentProcess().Id And IsWindowVisible(h) Then
                Dim kind As New StringBuilder(128)
                GetClassName(h, kind, kind.Capacity)
                ' Managed forms are already in the UI-thread description. Include
                ' native message/file dialogs here without duplicating wizard IDs.
                If Not nativeOnly Or kind.ToString() = "#32770" Then result &= NativeChildren(h, click)
            End If
            h = GetWindow(h, 2)
        End While
        Return result
    End Function
    Private Function NativeChildren(ByVal h As IntPtr, ByVal click As String) As String
        Dim text As New StringBuilder(512)
        ReadCaption(h, text)
        Dim caption As String = text.ToString().Replace("&", "")
        If click <> "" And String.Compare(caption, click, True) = 0 Then PostMessage(h, &HF5, IntPtr.Zero, IntPtr.Zero)
        Dim result As String = ""
        Dim kind As New StringBuilder(128)
        GetClassName(h, kind, kind.Capacity)
        result = kind.ToString() & ": " & caption & vbLf
        Dim child As IntPtr = GetWindow(h, 5)
        While child <> IntPtr.Zero
            If IsWindowVisible(child) Then result &= NativeChildren(child, click)
            child = GetWindow(child, 2)
        End While
        Return result
    End Function
    Public Sub New(ByVal window As MainWindow)
        host = window : CaptureDescription()
        listener = New TcpListener(IPAddress.Loopback, 9898)
        listener.Start() : timer = New System.Threading.Timer(AddressOf Tick, Nothing, 30, 30)
    End Sub
    Public Sub StopListening()
        stopping = True : timer.Dispose() : listener.Stop()
        If Not client Is Nothing Then client.Close()
    End Sub
    Private Sub Tick(ByVal state As Object)
        If stopping Then Return
        If Not System.Threading.Monitor.TryEnter(Me) Then Return
        Try
            ReadCommand()
        Catch ex As Exception
        Finally
            System.Threading.Monitor.Exit(Me)
        End Try
    End Sub
    Private Sub ReadCommand()
        Try
            If DateTime.UtcNow < waitUntil Then Return
            If client Is Nothing Then
                If listener.Pending() Then client = listener.AcceptTcpClient()
                Return
            End If
            Dim stream As NetworkStream = client.GetStream()
            If client.Available > 0 Then
                Dim b(client.Available - 1) As Byte
                Dim n As Integer = stream.Read(b, 0, b.Length)
                pending &= Encoding.UTF8.GetString(b, 0, n)
            ElseIf client.Client.Poll(0, SelectMode.SelectRead) Then
                client.Close() : client = Nothing : Return
            End If
            Dim split As Integer = pending.IndexOf(ChrW(10))
            If split < 0 Then Return
            Dim line As String = pending.Substring(0, split).TrimEnd(ChrW(13))
            pending = pending.Substring(split + 1)
            If line.StartsWith("wait ") Then
                waitUntil = DateTime.UtcNow.AddMilliseconds(Double.Parse(line.Substring(5), Globalization.CultureInfo.InvariantCulture))
                pending = "_waitdone" & vbLf & pending : Return
            End If
            If line = "ready" AndAlso Gl.UiBusy Then
                Reply("False") : Return
            End If
            If line = "lan status" Then
                ' Enabled only reads the service's synchronized readiness flag; this query
                ' does not access controls or start any network activity.
                Reply(host.NetworkMessenger.Enabled.ToString()) : Return
            End If
            If line = "look" Then
                ' Acknowledged clicks can still be repainting while the timer's
                ' cached description contains the previous selection. Queue this
                ' snapshot after those actions; retain a bounded native-dialog fallback.
                Dim snapshot As New Request()
                host.BeginInvoke(New LineHandler(AddressOf SnapshotDescription), New Object() {snapshot})
                snapshot.Started.WaitOne(250, False)
                Reply(NativeWindows("", True) & description) : Return
            End If
            If line = "yes" Or line = "no" Or line = "ok" Or line = "click OK" Then
                Dim button As String = line
                If line = "click OK" Then button = "ok"
                If AnswerDialog(button) Then Reply("ok") : Return
                If line = "ok" Then line = "click OK"
                If line = "no" Then line = "click No"
            End If
            Dim request As New Request() : request.Line = line
            host.BeginInvoke(New LineHandler(AddressOf Dispatch), New Object() {request})
            If Not request.Started.WaitOne(2000, False) Then
                If System.Threading.Interlocked.CompareExchange(request.State, 2, 0) = 0 Then
                    ' Readiness requires both completed startup and a responsive
                    ' UI queue. A canceled probe must not later emit a second reply.
                    If line = "ready" Then
                        Reply("False")
                    Else
                        Reply("error: UI timeout")
                    End If
                End If
            End If
        Catch ex As Exception
            If Not client Is Nothing Then Reply("error: " & ex.Message)
        End Try
    End Sub
    Private Sub Dispatch(ByVal request As Request)
        If System.Threading.Interlocked.CompareExchange(request.State, 1, 0) <> 0 Then Return
        request.Started.Set()
        HandleLine(request.Line)
    End Sub
    Private Sub HandleLine(ByVal line As String)
        Dim replied As Boolean = False
        Try
            ' Reply before opening a modal dialog so the next command can close it.
            Dim answer As String = "ok"
            If line = "busy" Then
                answer = (Not host.TryPart() Is Nothing AndAlso host.TryPart().Busy).ToString()
            ElseIf line = "trails" Then
                answer = "0"
                If Not host.TryPart() Is Nothing AndAlso host.TryPart().Busy Then answer = host.TryPart().Trails.Count.ToString()
            ElseIf line = "title" Then
                answer = host.Text
            ElseIf line = "ready" Then
                answer = (host.GagHost.StartupComplete AndAlso Not Gl.UiBusy).ToString()
            ElseIf line = "media" Then
                answer = "Media: desktop"
                If Not MediaWindow.Current Is Nothing Then answer = MediaWindow.Current.Status()
            ElseIf line.StartsWith("ink ") Or line.StartsWith("pad ") Then
                If host.Tablet Is Nothing Then Throw New InvalidOperationException("Start with /TABLET.")
                Dim stroke() As Double = SolidCraft.Core.Tablet.DigitRecognizer.Parse(line.Substring(4))
                If line.StartsWith("ink ") Then
                    Reply("ok") : replied = True
                    host.Tablet.Recognize(stroke, host.TryPart())
                    Return
                Else
                    Dim panel As InputPanel = host.Tablet.Pad
                    Dim window As Form = Form.ActiveForm, candidate As Form
                    ' External foreground windows can leave ActiveForm unset.
                    ' A visible application modal still owns dimension input.
                    For Each candidate In Application.OpenForms
                        If candidate.Visible AndAlso candidate.Modal Then window = candidate
                    Next
                    If Not window Is Nothing Then
                        Dim control As Control
                        For Each control In window.Controls
                            If TypeOf control Is InputPanel Then panel = CType(control, InputPanel)
                        Next
                    End If
                    answer = panel.WriteDigit(stroke)
                End If
            ElseIf line = "look" Then
                answer = NativeWindows("", True) & Describe(host)
                If Not Form.ActiveForm Is Nothing AndAlso Not Form.ActiveForm Is host Then answer = Describe(Form.ActiveForm) & vbLf & answer
            ElseIf line = "crashinfo" Then
                answer = "No crash dialog"
                Dim window As Form
                For Each window In Application.OpenForms
                    If window.Visible AndAlso TypeOf window Is SolidCraft.AppGags.CrashDialog Then
                        answer = CType(window, SolidCraft.AppGags.CrashDialog).ReportText()
                        Exit For
                    End If
                Next
            ElseIf line = "gagstatus" Then
                answer = host.GagHost.BlockingReason()
                If answer = "" Then answer = "ready"
            ElseIf line.StartsWith("dismiss balloon ") Then
                answer = "changed"
                If host.GagHost.Balloons.CurrentText = line.Substring(16) Then
                    host.GagHost.Balloons.Dismiss(Me, EventArgs.Empty)
                    answer = "dismissed"
                End If
            ElseIf line = "balloon" Then
                answer = host.GagHost.Balloons.CurrentText
            ElseIf line = "calvincooldown" Then
                answer = host.GagHost.CalvinCooldown().ToString("R", Globalization.CultureInfo.InvariantCulture)
            ElseIf line = "calvin" Then
                answer = host.GagHost.Calvin.Animation & vbLf & host.GagHost.Calvin.Balloon.Text
            ElseIf line = "theme" Then
                answer = SkinForm.Theme
            ElseIf line = "tray" Then
                answer = host.GagHost.Balloons.TrayText
            ElseIf line = "gl" Then
                answer = Gl.ReadLog()
            ElseIf line = "menurow" Then
                answer = host.MenuRowItems()
            ElseIf line = "title" Then
                answer = host.Text
            ElseIf line = "controlrow" Then
                answer = host.HasNativeControlRow().ToString()
            ElseIf line.StartsWith("window ") Then
                Dim words() As String = line.Split(" "c)
                If words.Length <> 3 Then Throw New ArgumentException("window main|part state|maximize|minimize|restore")
                Dim target As SkinForm = host
                If words(1) = "part" Then
                    target = host.TryPart()
                ElseIf words(1) <> "main" Then
                    Throw New ArgumentException("Unknown window")
                End If
                If target Is Nothing Then Throw New InvalidOperationException("No active part")
                Select Case words(2)
                    Case "maximize" : target.WindowState = FormWindowState.Maximized
                    Case "minimize" : target.WindowState = FormWindowState.Minimized
                    Case "restore" : target.WindowState = FormWindowState.Normal
                    Case "state"
                    Case Else : Throw New ArgumentException("Unknown window action")
                End Select
                answer = target.WindowState.ToString()
            ElseIf line = "rect" Then
                answer = host.Bounds.ToString()
            ElseIf line.StartsWith("view ") Then
                If host.TryPart() Is Nothing Then Throw New InvalidOperationException("No active part")
                answer = New ViewRemote(host.TryPart().ViewControl).Execute(line.Substring(5))
            ElseIf line = "cdpath" Then
                answer = host.CdFolder()
            ElseIf line = "document" Then
                If host.TryPart() Is Nothing Then Throw New InvalidOperationException("No active part")
                answer = host.TryPart().Model.Title
            ElseIf line = "volume" Then
                If host.TryPart() Is Nothing Then Throw New InvalidOperationException("No active part")
                answer = "0"
                If Not host.TryPart() Is Nothing Then answer = MeshCheck.Volume(host.TryPart().Result.Mesh).ToString("R", Globalization.CultureInfo.InvariantCulture)
            ElseIf line = "lan on" Then
                host.NetworkMessenger.Start()
            ElseIf line = "lan off" Then
                host.NetworkMessenger.StopService()
            ElseIf line = "lan self" Then
                host.NetworkMessenger.Send("127.0.0.1", 3)
            ElseIf line = "lan received" Then
                answer = host.NetworkMessenger.LastReceived
            ElseIf line = "lan nudge" Then
                host.NetworkMessenger.Send("127.0.0.1", 2)
            ElseIf line = "features" Then
                answer = ""
                Dim p As PartWindow = host.TryPart()
                If Not p Is Nothing Then
                    Dim result As BuildResult = p.Result
                    Dim index As Integer = 0
                    Dim f As Feature
                    For Each f In p.Model.Features
                        index += 1
                        answer &= f.Kind & " " & f.Name
                        If result.Errors.ContainsKey(index) Then answer &= " error: " & CStr(result.Errors(index))
                        answer &= vbLf
                    Next
                    If result.Errors.ContainsKey(0) Then answer &= "error: " & CStr(result.Errors(0)) & vbLf
                End If
            ElseIf line.StartsWith("shot ") Then
                Dim image As New Bitmap(host.Width, host.Height)
                Dim g As Graphics = Graphics.FromImage(image)
                g.CopyFromScreen(host.Location, Point.Empty, image.Size)
                image.Save(line.Substring(5), ImageFormat.Png) : g.Dispose() : image.Dispose()
            ElseIf line = "help" Then
                answer = "look | click | doubleclick | rightclick | drag | menu | key | type | how | yes | wait | rect | features | shot | quit"
            ElseIf line.StartsWith("how ") Then
                offer = line.Substring(4) : answer = "Use menu Features > " & offer & ". Say yes to open it."
            End If
            If line.StartsWith("wait ") Then
                waitUntil = DateTime.UtcNow.AddMilliseconds(Double.Parse(line.Substring(5), Globalization.CultureInfo.InvariantCulture))
                pending = "_waitdone" & vbLf & pending
                Return
            End If
            If line = "gag trails" Or line = "gag trails hold" Then
                Dim p As PartWindow = host.TryPart(), f As New Feature(), i As Integer
                If p Is Nothing OrElse p.Busy Then Throw New InvalidOperationException("Open an idle part first.")
                For i = 0 To p.Model.Count - 1
                    If CType(p.Model.Features(i), Feature).Kind = 3 Then f.Ref = i + 1
                Next
                If f.Ref = 0 Then Throw New InvalidOperationException("Open an extruded part first.")
                f.Kind = 6 : f.Name = "Fillet" & (p.Model.Count + 1) : f.P1 = 1
                ' "hold" keeps the part busy until busyrelease, however long the fillet takes.
                p.StartFillet(f, line = "gag trails hold") : Reply("ok") : Return
            End If
            If line.StartsWith("partbounds ") Then
                Dim v() As String = line.Substring(11).Split(" "c), p As PartWindow = host.TryPart()
                If p Is Nothing OrElse p.Busy Then Throw New InvalidOperationException("Open an idle part first.")
                p.WindowState = FormWindowState.Normal
                p.SetBounds(Integer.Parse(v(0)), Integer.Parse(v(1)), Integer.Parse(v(2)), Integer.Parse(v(3)))
                p.Refresh() : Reply("ok") : Return
            End If
            If line.StartsWith("partdrag ") Then
                Dim v() As String = line.Substring(9).Split(" "c), p As PartWindow = host.TryPart()
                Dim origin As Point = p.Location, i As Integer, steps As Integer = Integer.Parse(v(2))
                If steps < 1 Or steps > 200 Then Throw New ArgumentException("Steps must be 1..200.")
                Dim target As New Rectangle(origin.X + Integer.Parse(v(0)), origin.Y + Integer.Parse(v(1)), p.Width, p.Height)
                If Not p.Parent.ClientRectangle.Contains(p.Bounds) OrElse Not p.Parent.ClientRectangle.Contains(target) Then Throw New ArgumentException("Drag must stay inside the workspace.")
                For i = 1 To steps
                    p.Location = New Point(origin.X + Integer.Parse(v(0)) * i \ steps, origin.Y + Integer.Parse(v(1)) * i \ steps)
                Next
                Reply("ok") : Return
            End If
            If line = "busyclose" Then
                Reply("ok") : host.TryPart().ConfirmBusyClose() : Return
            End If
            If line = "busyrelease" Then
                If host.TryPart() Is Nothing Then Throw New InvalidOperationException("No active part")
                host.TryPart().ReleaseBusy() : Reply("ok") : Return
            End If
            If line.StartsWith("gag ") Then
                Dim name As String = line.Substring(4).ToLowerInvariant()
                If Array.IndexOf(New String() {"crash", "calvin", "balloon", "balloons", "activation", "sp2", "splash", "security", "messenger", "cd", "help", "tour", "recover", "autorecover", "information", "infobar", "firewall", "scan", "nudge", "updates"}, name) < 0 Then Throw New ArgumentException("Unknown gag: " & name)
            End If
            If line.StartsWith("gag ") Or line.StartsWith("menu ") Then
                If Not host.GagHost.CanFire() Then Throw New InvalidOperationException("Action refused: " & host.GagHost.BlockingReason())
            End If
            If line.StartsWith("menu ") AndAlso line.Substring(line.LastIndexOf(">"c) + 1).Trim() = "CD Drive" Then
                ' This action has no modal UI. Report errors before acknowledging it.
                host.Execute("CD Drive")
                Reply("ok") : replied = True : Return
            End If
            Reply(answer) : replied = True
            If line = "crash real" Then
                Throw New InvalidOperationException("Forced remote exception.")
            ElseIf line.StartsWith("open ") Then
                host.OpenPart(line.Substring(5))
            ElseIf line.StartsWith("gag ") Then
                host.FireGag(line.Substring(4))
            ElseIf line.StartsWith("menu ") Then
                Dim command As String = line.Substring(line.LastIndexOf(">"c) + 1).Trim().TrimEnd("."c)
                host.Execute(command)
            ElseIf line = "yes" Then
                host.Execute(offer)
            ElseIf line.StartsWith("type ") Then
                Dim active As Form = Form.ActiveForm
                If Not active Is Nothing AndAlso TypeOf active.ActiveControl Is TextBox Then
                    CType(active.ActiveControl, TextBox).SelectedText = line.Substring(5)
                Else
                    TextMessage(GetFocus(), &HC2, New IntPtr(1), line.Substring(5))
                End If
            ElseIf line.StartsWith("key ") Then
                If Not MediaWindow.Current Is Nothing Then
                    MediaWindow.Current.Navigate(line.Substring(4)) : Return
                End If
                Dim key As String = line.Substring(4).ToLowerInvariant()
                key = key.Replace("ctrl+", "^").Replace("shift+", "+").Replace("alt+", "%")
                Select Case key
                    Case "enter", "tab", "esc", "escape", "left", "right", "up", "down", "f5" : key = "{" & key & "}"
                End Select
                SendKeys.Send(key)
            ElseIf line = "click dismiss balloon" Then
                host.GagHost.Balloons.Dismiss(Me, EventArgs.Empty)
            ElseIf line = "click balloon" Then
                host.GagHost.Balloons.Clicked(Me, EventArgs.Empty)
            ElseIf line.StartsWith("click ") Or line.StartsWith("doubleclick ") Or line.StartsWith("rightclick ") Then
                Dim verb As String = line.Substring(0, line.IndexOf(" "c))
                Dim target As String = line.Substring(line.IndexOf(" "c) + 1)
                Dim coords() As String = target.Split(" "c)
                Dim x As Integer, y As Integer
                If coords.Length = 2 AndAlso Integer.TryParse(coords(0), x) AndAlso Integer.TryParse(coords(1), y) Then
                    SetCursorPos(x, y)
                    MouseClick(verb)
                Else
                    Dim found As Boolean = ClickNamed(Form.ActiveForm, target, verb = "doubleclick")
                    If Not found Then
                        Dim window As Form
                        For Each window In Application.OpenForms
                            If window.Visible AndAlso ClickNamed(window, target, verb = "doubleclick") Then
                                found = True : Exit For
                            End If
                        Next
                    End If
                    If Not found Then
                        NativeWindows(target)
                        host.Execute(target)
                    End If
                End If
            ElseIf line.StartsWith("drag ") Then
                Dim v() As String = line.Substring(5).Split(" "c)
                SetCursorPos(Integer.Parse(v(0)), Integer.Parse(v(1)))
                Dim down As Integer = 2, up As Integer = 4
                If v.Length > 4 AndAlso v(4) = "right" Then down = 8 : up = 16
                mouse_event(down, 0, 0, 0, IntPtr.Zero)
                SetCursorPos(Integer.Parse(v(2)), Integer.Parse(v(3)))
                mouse_event(up, 0, 0, 0, IntPtr.Zero)
            ElseIf line = "quit" Then
                host.Close()
            End If
        Catch ex As Exception
            If line = "crash real" Then
                Program.ReportException(ex)
                Return
            End If
            If Not client Is Nothing And Not replied Then
                Try
                    Reply("error: " & ex.Message)
                Catch ignored As IOException
                    client.Close() : client = Nothing
                End Try
            End If
        End Try
    End Sub
    Private Sub MouseClick(ByVal verb As String)
        Dim down As Integer = 2, up As Integer = 4
        If verb = "rightclick" Then down = 8 : up = 16
        mouse_event(down, 0, 0, 0, IntPtr.Zero) : mouse_event(up, 0, 0, 0, IntPtr.Zero)
        If verb = "doubleclick" Then
            mouse_event(down, 0, 0, 0, IntPtr.Zero) : mouse_event(up, 0, 0, 0, IntPtr.Zero)
        End If
    End Sub
    Private Sub Reply(ByVal answer As String)
        ' Emit every response line (including the complete GL log), then the terminator.
        Dim reader As New System.IO.StringReader(answer)
        Dim response As New StringBuilder()
        Try
            Dim line As String = reader.ReadLine()
            While Not line Is Nothing
                If line.StartsWith(".") Then response.Append(".")
                response.Append(line) : response.Append(vbLf)
                line = reader.ReadLine()
            End While
        Finally
            reader.Close()
        End Try
        response.Append("." & vbLf)
        Dim b() As Byte = Encoding.UTF8.GetBytes(response.ToString())
        client.GetStream().Write(b, 0, b.Length)
    End Sub
    Private Function Describe(ByVal c As Control) As String
        Dim text As String = c.Text & vbLf, child As Control
        If TypeOf c Is GlView AndAlso CType(c, GlView).Pipes Then text &= "Pipes" & vbLf
        If TypeOf c Is TextBox Then text = "Field " & c.Name & ": " & c.Text & vbLf
        If TypeOf c Is TreeView Then
            Dim node As TreeNode
            For Each node In CType(c, TreeView).Nodes
                text &= "Feature: " & node.Text & vbLf
            Next
        End If
        If TypeOf c Is ListBox Then
            Dim item As Object
            For Each item In CType(c, ListBox).Items
                text &= "Item: " & Convert.ToString(item) & vbLf
            Next
        End If
        If TypeOf c Is ToolBar Then
            Dim button As ToolBarButton
            For Each button In CType(c, ToolBar).Buttons
                If button.Visible Then text &= "Toolbar: " & button.ToolTipText & vbLf
            Next
        End If
        For Each child In c.Controls
            If child.Visible Then text &= Describe(child)
        Next
        Return text
    End Function
    Private Function ClickNamed(ByVal c As Control, ByVal name As String, ByVal doubleClick As Boolean) As Boolean
        If c Is Nothing OrElse Not c.Visible OrElse Not c.Enabled Then Return False
        If TypeOf c Is SolidCraft.AppGags.ContactList Then
            Dim contacts As SolidCraft.AppGags.ContactList = CType(c, SolidCraft.AppGags.ContactList)
            Dim index As Integer
            For index = 0 To contacts.Items.Count - 1
                Dim label As String = contacts.GetItemText(contacts.Items(index))
                If String.Compare(label, name, True) = 0 OrElse label.StartsWith(name & " - ") Then
                    contacts.SelectedIndex = index : contacts.Focus()
                    If doubleClick Then contacts.OpenSelection()
                    Return True
                End If
            Next
        End If
        If TypeOf c Is ComboBox Then
            Dim choice As ComboBox = CType(c, ComboBox), i As Integer
            For i = 0 To choice.Items.Count - 1
                If String.Compare(choice.GetItemText(choice.Items(i)), name, True) = 0 Then
                    choice.SelectedIndex = i : choice.Focus() : Return True
                End If
            Next
        End If
        Dim caption As String = c.Text.Replace("&", "").Trim()
        If caption.StartsWith("• ") Then caption = caption.Substring(2)
        If String.Compare(caption, name, True) = 0 And TypeOf c Is Button Then
            CType(c, Button).PerformClick() : Return True
        End If
        If String.Compare(caption, name, True) = 0 Then
            If TypeOf c Is CheckBox Then
                Dim box As CheckBox = CType(c, CheckBox)
                box.Checked = Not box.Checked : box.Focus() : Return True
            End If
            If TypeOf c Is RadioButton Then
                CType(c, RadioButton).Checked = True : c.Focus() : Return True
            End If
        End If
        If TypeOf c Is TreeView Then
            Dim node As TreeNode
            For Each node In CType(c, TreeView).Nodes
                If String.Compare(node.Text, name, True) = 0 Then
                    CType(c, TreeView).SelectedNode = node : c.Focus()
                    If doubleClick And Not host.TryPart() Is Nothing Then host.TryPart().EditFeature(Me, EventArgs.Empty)
                    Return True
                End If
            Next
        End If
        If TypeOf c Is TextBox And c.Name = name Then
            If TypeOf c.FindForm() Is ParamsDialog Then
                CType(c.FindForm(), ParamsDialog).SelectDimension(CType(c, TextBox))
            Else
                c.Focus() : CType(c, TextBox).SelectAll()
            End If
            Return True
        End If
        Dim child As Control
        For Each child In c.Controls
            If ClickNamed(child, name, doubleClick) Then Return True
        Next
        Return False
    End Function
End Class
