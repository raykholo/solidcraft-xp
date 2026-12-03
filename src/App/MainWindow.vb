Imports System
Imports System.IO
Imports System.Drawing
Imports System.Windows.Forms
Imports System.Collections
Imports System.Xml
Imports SolidCraft.Core
Imports SolidCraft.AppGags
Public Class MainWindow
    Inherits SkinForm
    Implements IMessageFilter
    Public NetworkMessenger As LanService
    Public Tablet As TabletEdition
    Public GagHost As GagController
    Public ProductKey As String = ProductKeys.Sticker
    Private activation As New ActivationClock(DateTime.Today)
    ' Menu data is never assigned to Form.Menu. The painted buttons open
    ' owner-drawn ContextMenu popups, including their original command items.
    Private menus As New ContextMenu()
    Private commandBar As New Panel()
    Public Shared IdleMinutes As Integer = 5
    Public Recent As New ArrayList()
    Public Usage As New Hashtable()
    Private sessionUsage As New Hashtable()
    Private bar As New Panel()
    Private clock As New Label()
    Private partTasks As New Panel()
    Private tasks As New GradientPanel()
    Private WithEvents paneTimer As New Timer()
    Private paneTargets As New Hashtable()
    Private tools As New OpaqueToolBar()
    Private remote As RemoteControl
    Private childMin As PaintedMenu
    Private childRestore As PaintedMenu
    Private childClose As PaintedMenu
    Public MenuAnimation As Boolean = True
    Public MenuShadows As Boolean = True
    Private Declare Function AnimateWindow Lib "user32.dll" (ByVal handle As IntPtr, ByVal duration As Integer, ByVal flags As Integer) As Boolean
    Private settingsPath As String = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SolidCraft XP")
    Public BackgroundChoice As String = "Meadow"
    Public Sub New()
        Text = "SolidCraft XP Professional" : Width = 1024 : Height = 768 : IsMdiContainer = True
        NetworkMessenger = New LanService(Me)
        ReadSettings() : ApplyTheme()
        Dim context As New ContextMenu()
        context.MenuItems.Add(New MenuItem("Show all buttons", AddressOf ShowTools))
        tools.ContextMenu = context
        GagHost = New GagController(Me, bar, Environment.GetCommandLineArgs(), activation)
        Recent.Clear() : Usage.Clear() : ReadSettings()
        If System.IO.File.Exists(Path.Combine(settingsPath, "activation.xml")) Then activation.Load(Path.Combine(settingsPath, "activation.xml"))
        If Not System.IO.File.Exists(Path.Combine(settingsPath, "activation.xml")) Then activation.FirstRun = GagHost.Scheduler.Today
        AddHandler GagHost.SaveAutoRecover, AddressOf RecoverPart
        AddHandler GagHost.PersistSettings, AddressOf PersistGags
        AddHandler GagHost.BracketCreated, AddressOf AddBracket
        AddHandler GagHost.HideUnusedToolbar, AddressOf HideTools
        commandBar.Dock = DockStyle.Top : commandBar.Height = 26
        Dim menuX As Integer = 0
        Dim group As String
        For Each group In New String() {"File", "Edit", "Sketch", "Features", "View", "Tools", "Help"}
            Dim parent As New PaintedMenu(group, Nothing)
            menus.MenuItems.Add(parent)
            Dim entries As String = ""
            Select Case group
                Case "File" : entries = "New|Open|Save|Save As|Send To|Write these files to CD|Exit"
                Case "Edit" : entries = "Undo|Rename"
                Case "Sketch"
                    entries = "Rectangle|Circle"
                    If TabletEdition.Enabled Then entries &= "|Ink"
                Case "Features" : entries = "Extrude|Revolve|Hole|Fillet|Chamfer|Shell|Loft"
                Case "View" : entries = "Wireframe|Flat|Smooth|Shaded with Edges|Display Properties|Large icons|Show text labels"
                Case "Tools" : entries = "Options"
                Case "Help" : entries = "About|Installed Updates|Help and Support|Tour|Activate|Install Service Pack 2|Security Center|Messenger"
            End Select
            Dim entry As String
            For Each entry In entries.Split("|"c)
                Dim item As New PaintedMenu(entry, AddressOf MenuCommand)
                If group = "Features" And Not Usage.ContainsKey(entry) And entry <> "Shell" And entry <> "Loft" Then item.Visible = False
                If entry = "About" Then item.MenuItems.Add(New PaintedMenu("Installed Updates", AddressOf MenuCommand))
                If entry = "Send To" Then item.MenuItems.Add(New PaintedMenu("CD Drive", AddressOf MenuCommand))
                If entry = "Shell" Or entry = "Loft" Then item.Greyed = ProductKeys.Edition(ProductKey) = "Home Edition"
                parent.MenuItems.Add(item)
            Next
            If group = "Features" Then parent.MenuItems.Add(New PaintedMenu(">>", AddressOf ExpandMenu))
        Next
        childMin = New PaintedMenu("_", AddressOf ChildCaption)
        childRestore = New PaintedMenu("[]", AddressOf ChildCaption)
        childClose = New PaintedMenu("X", AddressOf ChildCaption)
        menus.MenuItems.Add(childMin) : menus.MenuItems.Add(childRestore) : menus.MenuItems.Add(childClose)
        childMin.Visible = False : childRestore.Visible = False : childClose.Visible = False
        Dim top As MenuItem
        For Each top In menus.MenuItems
            Dim b As New CommandMenuButton() : b.Text = "&" & top.Text : b.Tag = top
            b.FlatStyle = FlatStyle.Flat : b.SetBounds(menuX, 0, 80, 26)
            b.Visible = top.Visible : menuX += 80
            AddHandler b.Click, AddressOf OpenCommandMenu : commandBar.Controls.Add(b)
        Next
        tools.Dock = DockStyle.Top : tools.Appearance = ToolBarAppearance.Flat : tools.ButtonSize = New Size(24, 24)
        Dim images As New ImageList() : images.ImageSize = New Size(24, 24) : images.ColorDepth = ColorDepth.Depth32Bit
        Dim command As String
        For Each command In New String() {"New", "Open", "Save", "Rectangle", "Circle", "Extrude", "Revolve", "Hole", "Fillet", "Chamfer"}
            Dim file As String = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Art/" & command & ".png")
            If FileExists(file) Then images.Images.Add(Image.FromFile(file))
            Dim button As New ToolBarButton(command)
            button.Tag = command : button.ToolTipText = command : button.ImageIndex = tools.Buttons.Count
            tools.Buttons.Add(button)
        Next
        tools.ImageList = images : AddHandler tools.ButtonClick, AddressOf ToolCommand
        paneTimer.Interval = 20 : paneTimer.Start()
        tasks.Width = 210 : tasks.Dock = DockStyle.Left : tasks.AutoScroll = True : tasks.BackColor = Color.FromArgb(214, 222, 248)
        Dim y As Integer = 8
        AddGroup("Design Tasks", New String() {"Extrude this sketch", "Make a fillet", "Shell this part", "Loft between sketches", "Burn part to CD"}, y)
        AddGroup("Other Places", New String() {"My Parts", "My Received Files", "Recently Opened"}, y)
        AddGroup("Details", New String() {"Selected feature properties appear in the part window"}, y)
        bar.Dock = DockStyle.Bottom : bar.Height = 30 : bar.BackColor = Accent()
        Dim design As New Button() : design.Text = "design" : design.BackColor = Color.ForestGreen : design.ForeColor = Color.White
        AddHandler design.Paint, AddressOf DrawDesignLogo
        design.Font = New Font("Tahoma", 10, FontStyle.Bold Or FontStyle.Italic) : design.Dock = DockStyle.Left : design.Width = 100
        AddHandler design.Click, AddressOf DesignClick : bar.Controls.Add(design)
        clock.Text = DateTime.Now.ToString("HH:mm") : clock.Dock = DockStyle.Right : clock.Width = 70 : clock.ForeColor = Color.White
        bar.Controls.Add(clock)
        partTasks.Dock = DockStyle.Fill : bar.Controls.Add(partTasks) : partTasks.BringToFront()
        Controls.Add(tasks) : Controls.Add(tools) : Controls.Add(bar) : Controls.Add(commandBar)
        commandBar.SendToBack()
        Application.AddMessageFilter(Me)
        AddHandler Shown, AddressOf WindowShown
        AddHandler MdiChildActivate, AddressOf ActiveChanged
        AddHandler FormClosing, AddressOf OnClosingSettings
        Dim arg As String
        For Each arg In Environment.GetCommandLineArgs()
            If arg.ToUpperInvariant() = "/REMOTE" Then remote = New RemoteControl(Me)
            If System.IO.File.Exists(arg) And (Path.GetExtension(arg).ToLowerInvariant() = ".scxp" Or Path.GetExtension(arg).ToLowerInvariant() = ".sc2" Or Path.GetExtension(arg).ToLowerInvariant() = ".sc98") Then pendingFiles.Add(arg)
        Next
    End Sub
    Private Declare Function GetMenu Lib "user32.dll" (ByVal window As IntPtr) As IntPtr
    Public Function HasNativeControlRow() As Boolean
        ' The skin begins at client y=0. A native MDI menu would push it down.
        Return GetMenu(Handle) <> IntPtr.Zero Or PointToScreen(Point.Empty).Y <> Top
    End Function
    Private pendingFiles As New ArrayList()
    Private Sub WindowShown(ByVal sender As Object, ByVal e As EventArgs)
        RefreshTitle()
        Dim splash As New SplashWindow(ProductKeys.Edition(ProductKey))
        If GagHost.Scheduler.Allows("SPLASH") Then splash.ShowDialog(Me)
        Directory.CreateDirectory(settingsPath)
        If Not System.IO.File.Exists(Path.Combine(settingsPath, "disk-checked")) And GagHost.Scheduler.Allows("SPLASH") Then
            MessageBox.Show(Me, StartupCheck.DiskMessage(Application.StartupPath))
            System.IO.File.WriteAllText(Path.Combine(settingsPath, "disk-checked"), "checked")
        End If
        If Not activation.Activated And activation.DaysLeft(GagHost.Scheduler.Today) = 0 Then
            If MessageBox.Show(Me, "This copy of SolidCraft XP must be activated before you can continue. Do you want to activate now?", "Activation", MessageBoxButtons.YesNo) = DialogResult.Yes Then Execute("Activate")
            RefreshTitle()
        End If
        Dim recovery As String = Path.Combine(settingsPath, "AutoRecover")
        If Directory.Exists(recovery) Then
            Dim recovered As String
            For Each recovered In Directory.GetFiles(recovery, "*.scxp")
                If MessageBox.Show(Me, "Recover " & System.IO.Path.GetFileName(recovered) & "?", "AutoRecover", MessageBoxButtons.YesNo) = DialogResult.Yes Then OpenPart(recovered)
            Next
        End If
        If Not activation.Activated And GagHost.Scheduler.Allows("ACTIVATION") Then GagHost.Balloons.Enqueue(activation.DaysLeft(GagHost.Scheduler.Today) & " days left for activation. Click this message to activate SolidCraft XP now.")
        Dim area As Rectangle = Screen.FromControl(Me).WorkingArea
        Size = New Size(Math.Min(Width, area.Width), Math.Min(Height, area.Height))
        Location = New Point(Math.Max(area.Left, Math.Min(Left, area.Right - Width)), Math.Max(area.Top, Math.Min(Top, area.Bottom - Height)))
        If Array.IndexOf(Environment.GetCommandLineArgs(), "/TOUR") >= 0 Then Execute("Tour")
        Dim file As String
        For Each file In pendingFiles
            OpenPart(file)
        Next
        pendingFiles.Clear()
        GagHost.StartupComplete = True
    End Sub
    Private Sub OpenCommandMenu(ByVal sender As Object, ByVal e As EventArgs)
        Dim b As Button = CType(sender, Button), popup As New ContextMenu()
        Dim parent As MenuItem = CType(b.Tag, MenuItem)
        If parent Is childMin Or parent Is childRestore Or parent Is childClose Then
            parent.PerformClick() : popup.Dispose() : Return
        End If
        While parent.MenuItems.Count > 0
            popup.MenuItems.Add(parent.MenuItems(0))
        End While
        CType(b, CommandMenuButton).MenuOpen = True : b.Invalidate()
        Try
            popup.Show(b, New Point(0, b.Height))
        Finally
            While popup.MenuItems.Count > 0
                parent.MenuItems.Add(popup.MenuItems(0))
            End While
            popup.Dispose()
            CType(b, CommandMenuButton).MenuOpen = False : b.Invalidate()
        End Try
    End Sub
    Protected Overrides Function ProcessCmdKey(ByRef msg As Message, ByVal keyData As Keys) As Boolean
        If keyData = (Keys.Control Or Keys.O) Then Execute("Open") : Return True
        If keyData = (Keys.Control Or Keys.N) Then Execute("New") : Return True
        If keyData = (Keys.Control Or Keys.S) Then Execute("Save") : Return True
        If keyData = Keys.Menu Then commandBar.Controls(0).Focus() : Return True
        Dim b As Button
        For Each b In commandBar.Controls
            If keyData = (Keys.Alt Or CType(AscW(b.Text.Substring(1, 1).ToUpperInvariant()), Keys)) Or (keyData = Keys.F10 And b Is commandBar.Controls(0)) Then
                b.PerformClick() : Return True
            End If
        Next
        Return MyBase.ProcessCmdKey(msg, keyData)
    End Function
    Public Function PreFilterMessage(ByRef m As Message) As Boolean Implements IMessageFilter.PreFilterMessage
        If (m.Msg >= &H100 And m.Msg <= &H109) Or (m.Msg >= &H200 And m.Msg <= &H20E) Then
            Dim child As Form
            For Each child In MdiChildren
                If TypeOf child Is PartWindow Then CType(child, PartWindow).ViewControl.NotifyInput()
            Next
        End If
        Return False
    End Function
    Private Sub ExpandMenu(ByVal sender As Object, ByVal e As EventArgs)
        Dim item As MenuItem = CType(sender, MenuItem), sibling As MenuItem
        For Each sibling In item.Parent.MenuItems
            sibling.Visible = True
        Next
        item.Visible = False
    End Sub
    Private Shared Function FileExists(ByVal path As String) As Boolean
        Return File.Exists(path)
    End Function
    Private Sub AddGroup(ByVal title As String, ByVal entries() As String, ByRef y As Integer)
        Dim group As New Panel() : group.BackColor = Color.FromArgb(225, 234, 251) : group.SetBounds(8, y, 194, 30 + entries.Length * 27)
        Dim head As New TaskHeader() : head.Text = title & "   ^" : head.SetBounds(0, 0, 194, 26)
        AddHandler head.Click, AddressOf CollapseGroup
        group.Controls.Add(head)
        Dim i As Integer
        For i = 0 To entries.Length - 1
            Dim link As New LinkLabel() : link.Text = entries(i) : link.Tag = entries(i)
            If (entries(i) = "Shell this part" Or entries(i) = "Loft between sketches") And ProductKeys.Edition(ProductKey) = "Home Edition" Then link.LinkColor = Color.Gray
            link.SetBounds(12, 30 + i * 27, 180, 25)
            AddHandler link.Click, AddressOf LinkCommand : group.Controls.Add(link)
        Next
        tasks.Controls.Add(group) : y += group.Height + 8
    End Sub
    Private Sub CollapseGroup(ByVal sender As Object, ByVal e As EventArgs)
        Dim head As Button = CType(sender, Button), p As Panel = CType(head.Parent, Panel)
        Dim target As Integer = 26
        If p.Height <= 26 Then target = 30 + (p.Controls.Count - 1) * 27
        paneTargets(p) = target
        If Environment.CommandLine.ToUpperInvariant().IndexOf("/FAST") >= 0 Then p.Height = target
    End Sub
    Private Sub PaneTick(ByVal sender As Object, ByVal e As EventArgs) Handles paneTimer.Tick
        clock.Text = DateTime.Now.ToString("HH:mm")
        If Not remote Is Nothing Then remote.CaptureDescription()
        Dim group As Panel, y As Integer = 8
        For Each group In tasks.Controls
            If paneTargets.ContainsKey(group) Then
                Dim target As Integer = CInt(paneTargets(group))
                Dim delta As Integer = target - group.Height
                If Math.Abs(delta) < 15 Then
                    group.Height = target
                Else
                    group.Height += Math.Sign(delta) * 15
                End If
            End If
            group.Top = y : y += group.Height + 8
        Next
        Dim merged As Boolean = Not ActiveMdiChild Is Nothing
        If merged Then merged = CType(ActiveMdiChild, SkinForm).WindowState = FormWindowState.Maximized
        childMin.Visible = merged : childRestore.Visible = merged : childClose.Visible = merged
        Dim menuButton As Control
        For Each menuButton In commandBar.Controls
            menuButton.Visible = CType(menuButton.Tag, MenuItem).Visible
        Next
        Dim p As PartWindow = TryPart(), f As Feature = Nothing
        If Not p Is Nothing AndAlso Not p.Tree.SelectedNode Is Nothing Then f = CType(p.Tree.SelectedNode.Tag, Feature)
        For Each group In tasks.Controls
            Dim link As Control
            For Each link In group.Controls
                If link.Text = "Extrude this sketch" Then
                    Dim unused As Boolean = False
                    If Not f Is Nothing Then
                        unused = (f.Kind = 1 Or f.Kind = 2)
                        Dim feature As Feature
                        For Each feature In p.Model.Features
                            If feature.Ref = p.Tree.SelectedNode.Index + 1 And (feature.Kind = 3 Or feature.Kind = 4) Then unused = False
                        Next
                    End If
                    link.Enabled = unused
                End If
                If group.Controls(0).Text.StartsWith("Details") And TypeOf link Is LinkLabel Then
                    If Not f Is Nothing Then link.Text = f.Name & " (" & f.Kind & ") " & f.P1 & " x " & f.P2
                End If
            Next
        Next
    End Sub
    Private Sub LinkCommand(ByVal sender As Object, ByVal e As EventArgs)
        Dim text As String = CType(sender, Control).Text
        Select Case text
            Case "Extrude this sketch" : Execute("Extrude")
            Case "Shell this part" : Execute("Shell")
            Case "Loft between sketches" : Execute("Loft")
            Case "Burn part to CD" : Execute("CD Drive")
            Case "Make a fillet" : Execute("Fillet")
            Case "My Parts", "My Received Files"
                Dim dir As String = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "SolidCraft XP/" & text)
                Directory.CreateDirectory(dir) : Diagnostics.Process.Start("explorer.exe", dir)
            Case "Recently Opened"
                Dim recentMenu As New ContextMenu(), recentFile As String
                For Each recentFile In Recent
                    recentMenu.MenuItems.Add(New PaintedMenu(recentFile, AddressOf RecentClick))
                Next
                recentMenu.Show(tasks, tasks.PointToClient(MousePosition))
            Case Else : MessageBox.Show(Me, "This command will be available with the modelling and CD components.")
        End Select
    End Sub
    Private Sub RecentClick(ByVal sender As Object, ByVal e As EventArgs)
        OpenPart(CType(sender, MenuItem).Text)
    End Sub
    Private Sub MenuCommand(ByVal sender As Object, ByVal e As EventArgs)
        Execute(CType(sender, MenuItem).Text)
    End Sub
    Private Sub ToolCommand(ByVal sender As Object, ByVal e As ToolBarButtonClickEventArgs)
        Execute(CStr(e.Button.Tag))
    End Sub
    Public Sub Execute(ByVal command As String)
        If Not Usage.ContainsKey(command) Then Usage(command) = 0
        Usage(command) = CInt(Usage(command)) + 1
        sessionUsage(command) = True
        Dim p As PartWindow = TryPart()
        Select Case command
            Case "Activate SolidCraft XP" : command = "Activate"
            Case "Help and Support Center" : command = "Help and Support"
            Case "SolidCraft Messenger" : command = "Messenger"
        End Select
        Select Case command
            Case "Ink"
                If Not Tablet Is Nothing Then Tablet.BeginInk()
            Case "New"
                Dim started As DateTime = DateTime.UtcNow
                Gl.BeginUiWork()
                Gl.Log("File New begin", "")
                Try
                    p = New PartWindow()
                    Gl.Log("File New construct elapsed ms", DateTime.UtcNow.Subtract(started).TotalMilliseconds)
                    ShowPart(p)
                    ' Complete the initial shaded paint before reporting this work idle.
                    p.ViewControl.Update()
                Finally
                    Gl.Log("File New total elapsed ms", DateTime.UtcNow.Subtract(started).TotalMilliseconds)
                    Gl.EndUiWork()
                End Try
            Case "Open"
                Dim d As New OpenFileDialog() : d.Filter = "SolidCraft parts|*.scxp;*.sc2;*.sc98"
                If d.ShowDialog(Me) = DialogResult.OK Then OpenPart(d.FileName)
            Case "Save", "Save As"
                If Not p Is Nothing Then p.SavePart(command = "Save As")
            Case "Undo"
                If Not p Is Nothing Then p.UndoFeature()
                GagHost.TriggerCalvin("undo", "", False)
            Case "Rename"
                If p Is Nothing OrElse p.Tree.SelectedNode Is Nothing Then Return
                Dim rename As New RenameDialog(CType(p.Tree.SelectedNode.Tag, Feature).Name)
                If rename.ShowDialog(Me) = DialogResult.OK Then
                    p.Remember()
                    CType(p.Tree.SelectedNode.Tag, Feature).Name = rename.Value
                    p.Dirty = True : p.RefreshPart()
                    GagHost.TriggerCalvin("rename", rename.Value, False)
                End If
            Case "Exit" : Close()
            Case "Wireframe", "Flat", "Smooth", "Shaded with Edges"
                p = TryPart()
                If Not p Is Nothing Then
                    Dim mode As Integer = Array.IndexOf(New String() {"Wireframe", "Flat", "Smooth", "Shaded with Edges"}, command)
                    p.View.SetShading(CType(mode, ShadingMode))
                End If
            Case "Display Properties" : ShowDisplay()
            Case "Show all buttons" : ShowTools(Me, EventArgs.Empty)
            Case "Large icons"
                If tools.ImageList.ImageSize.Width = 24 Then
                    tools.ImageList.ImageSize = New Size(32, 32)
                Else
                    tools.ImageList.ImageSize = New Size(24, 24)
                End If
            Case "Show text labels"
                Dim b As ToolBarButton
                For Each b In tools.Buttons
                    If b.Text = "" Then
                        b.Text = CStr(b.Tag)
                    Else
                        b.Text = ""
                    End If
                Next
            Case "Help and Support" : Gags.ShowHelp(Me)
            Case "Tour" : Gags.ShowTour(Me)
            Case "Options" : ShowLanOptions()
            Case "Messenger" : Gags.ShowMessenger(Me)
            Case "Installed Updates" : Gags.ShowInstalledUpdates(Me, GagHost.Security)
            Case "Activate"
                Dim activationWizard As ActivationWizard = Gags.ShowActivation(Me, activation, ProductKey)
                AddHandler activationWizard.FormClosed, AddressOf ActivationFinished
            Case "Install Service Pack 2"
                Dim wizard As New ServicePackWizard(GagHost.Security, GagHost.Scheduler.Fast) : wizard.Show(Me)
            Case "Security Center"
                Dim center As New SecurityCenter(GagHost.Security)
                AddHandler center.ScanRequested, AddressOf ScanPart
                center.Show(Me)
            Case "Add or Remove Programs"
                If MessageBox.Show(Me, "Remove Service Pack 2?", "Add or Remove Programs", MessageBoxButtons.YesNo) = DialogResult.Yes Then
                    GagHost.Security.ServicePack2 = False : GagHost.Security.InstalledUpdates.Clear() : WriteSettings()
                End If
            Case "Write these files to CD"
                Dim wizard As New CdWritingWizard(CdFolder()) : wizard.Show(Me)
            Case "CD Drive" : SendToCd()
            Case "About"
                Dim about As String = "SolidCraft XP — eXtra Parts. A parody, made by the authors of SolidCraft 2000." & vbCrLf & ".NET runtime " & Environment.Version.ToString() & vbCrLf & "Installed Updates"
                Dim update As Object
                For Each update In GagHost.Security.InstalledUpdates
                    about &= vbCrLf & CStr(update)
                Next
                MessageBox.Show(Me, about)
            Case Else
                If p Is Nothing Then Return
                Dim names() As String = {"Rectangle", "Circle", "Extrude", "Revolve", "Hole", "Fillet", "Chamfer"}
                Dim kind As Integer = Array.IndexOf(names, command) + 1
                If command = "Shell" Then kind = 30
                If command = "Loft" Then kind = 31
                If kind > 0 Then
                    If Not EditionAllows(kind) Then Return
                    If Not GagHost.AllowFeature(kind) Then Return
                    Dim f As New Feature() : f.Kind = kind : f.Name = command & (p.Model.Count + 1)
                    If p.Tree.SelectedNode Is Nothing Then
                        f.Ref = p.Model.Count
                    Else
                        f.Ref = p.Tree.SelectedNode.Index + 1
                    End If
                    Dim dlg As New ParamsDialog(command, f)
                    If dlg.ShowDialog(Me) = DialogResult.OK Then
                        If p.Model.Count >= 64 Then
                            MessageBox.Show(Me, "A part may have at most 64 features.") : Return
                        End If
                        p.Remember()
                        p.Model.Features.Add(f) : p.Dirty = True : p.RefreshPart()
                        GagHost.TriggerCalvin(command.ToLowerInvariant(), f.Name, kind = 1 And p.Model.Count = 1)
                    End If
                End If
        End Select
    End Sub
    Private Sub ShowLanOptions()
        Dim dialog As New Form(), check As New CheckBox()
        dialog.Text = "Options - Messenger" : dialog.Size = New Size(480, 130)
        check.Text = "Let SolidCraft XP computers on my network find me"
        check.Dock = DockStyle.Top : check.Checked = NetworkMessenger.Enabled
        dialog.Controls.Add(check)
        AddHandler check.CheckedChanged, AddressOf ToggleLan
        dialog.ShowDialog(Me) : dialog.Dispose()
    End Sub
    Private Sub ToggleLan(ByVal sender As Object, ByVal e As EventArgs)
        Try
            If CType(sender, CheckBox).Checked Then
                NetworkMessenger.Start()
            Else
                NetworkMessenger.StopService()
            End If
        Catch ex As Exception
            CType(sender, CheckBox).Checked = False
            MessageBox.Show(Me, ex.Message, "Messenger")
        End Try
    End Sub
    Protected Overrides Sub OnFormClosed(ByVal e As FormClosedEventArgs)
        NetworkMessenger.StopService()
        MyBase.OnFormClosed(e)
    End Sub
    Public Function TryPart() As PartWindow
        If TypeOf ActiveMdiChild Is PartWindow Then Return CType(ActiveMdiChild, PartWindow)
        Return Nothing
    End Function
    Private cascadeIndex As Integer
    Private Sub ShowPart(ByVal part As PartWindow)
        part.MdiParent = Me : part.ApplyTheme() : part.StartPosition = FormStartPosition.Manual
        Dim control As Control
        For Each control In Controls
            If TypeOf control Is MdiClient Then
                part.Size = New Size(CInt(control.Width * 0.7), CInt(control.Height * 0.7))
            End If
        Next
        part.Location = New Point(cascadeIndex * 24, cascadeIndex * 24)
        cascadeIndex = (cascadeIndex + 1) Mod 3
        part.WindowState = FormWindowState.Maximized
        part.Show()
    End Sub
    Public Sub OpenPart(ByVal file As String)
        Try
            Dim p As New PartWindow() : p.Model = PartFile.Load(file) : p.FileName = file
            If Path.GetExtension(file).ToLowerInvariant() <> ".scxp" Then
                Dim version As String = "2000"
                If Path.GetExtension(file).ToLowerInvariant() = ".sc98" Then version = "98"
                MessageBox.Show(Me, "This part was made in SolidCraft " & version & ", and has been upgraded to SolidCraft XP. Save it to keep the new format. SolidCraft 2000 won't be able to open it again. (That's progress, again.)")
                p.FileName = "" : p.Dirty = True
            End If
            p.RefreshPart() : ShowPart(p)
            Recent.Remove(file) : Recent.Insert(0, file)
            If Recent.Count > 5 Then Recent.RemoveAt(5)
        Catch ex As Exception
            MessageBox.Show(Me, ex.Message)
        End Try
    End Sub
    Private Sub ActiveChanged(ByVal sender As Object, ByVal e As EventArgs)
        Dim old As New ArrayList(), c As Control
        For Each c In partTasks.Controls
            If TypeOf c.Tag Is PartWindow Then old.Add(c)
        Next
        For Each c In old
            partTasks.Controls.Remove(c) : c.Dispose()
        Next
        Dim child As Form, x As Integer = 4
        For Each child In MdiChildren
            Dim b As New PartTaskButton() : b.Text = child.Text : b.Tag = child : b.SetBounds(x, 2, 130, 26)
            x += 132 : AddHandler b.Click, AddressOf TaskClick : partTasks.Controls.Add(b)
        Next
    End Sub
    Private Sub ChildCaption(ByVal sender As Object, ByVal e As EventArgs)
        If ActiveMdiChild Is Nothing Then Return
        If sender Is childClose Then
            ActiveMdiChild.Close()
        ElseIf sender Is childRestore Then
            CType(ActiveMdiChild, SkinForm).WindowState = FormWindowState.Normal
        Else
            CType(ActiveMdiChild, SkinForm).WindowState = FormWindowState.Minimized
        End If
    End Sub
    Private Sub TaskClick(ByVal sender As Object, ByVal e As EventArgs)
        Dim child As SkinForm = CType(CType(sender, Control).Tag, SkinForm)
        If child Is ActiveMdiChild And child.WindowState <> FormWindowState.Minimized Then
            child.WindowState = FormWindowState.Minimized
        Else
            child.WindowState = FormWindowState.Normal : child.Activate()
        End If
    End Sub
    Private Sub DrawDesignLogo(ByVal sender As Object, ByVal e As PaintEventArgs)
        Dim colors() As Color = {Color.Tomato, Color.LightGreen, Color.SkyBlue, Color.Gold}
        Dim i As Integer
        For i = 0 To 3
            Dim b As New SolidBrush(colors(i))
            e.Graphics.FillEllipse(b, 3 + (i Mod 2) * 8, 7 + (i \ 2) * 8, 7, 7) : b.Dispose()
        Next
    End Sub
    Private Sub DesignClick(ByVal sender As Object, ByVal e As EventArgs)
        Dim popup As New Form() : popup.FormBorderStyle = FormBorderStyle.None : popup.Size = New Size(420, 380)
        popup.StartPosition = FormStartPosition.Manual : popup.Location = PointToScreen(New Point(4, Height - 395))
        popup.BackColor = Color.AliceBlue
        Dim user As New Label() : user.Text = Environment.UserName : user.Dock = DockStyle.Top : user.Height = 45 : user.BackColor = Accent() : user.ForeColor = Color.White : popup.Controls.Add(user)
        Dim commands() As String = {"New", "Open", "Extrude", "Revolve", "Hole", "Fillet", "Chamfer", "Rectangle", "Display Properties", "My Parts", "Recently Opened", "Help and Support", "Security Center", "Add or Remove Programs", "Log Off", "Turn Off SolidCraft"}
        Dim a As Integer, bIndex As Integer
        For a = 2 To 7
            For bIndex = a + 1 To 7
                Dim leftCount As Integer = 0, rightCount As Integer = 0
                If Usage.ContainsKey(commands(a)) Then leftCount = CInt(Usage(commands(a)))
                If Usage.ContainsKey(commands(bIndex)) Then rightCount = CInt(Usage(commands(bIndex)))
                If rightCount > leftCount Then
                    Dim temp As String = commands(a) : commands(a) = commands(bIndex) : commands(bIndex) = temp
                End If
            Next
        Next
        Dim i As Integer
        For i = 0 To commands.Length - 1
            Dim b As New Button() : b.Text = commands(i) : b.SetBounds(8 + (i \ 8) * 207, 52 + (i Mod 8) * 34, 196, 35)
            AddHandler b.Click, AddressOf DesignCommand : popup.Controls.Add(b)
        Next
        If MenuAnimation Then AnimateWindow(popup.Handle, 120, &H40000 Or &H8)
        popup.Show(Me)
    End Sub
    Private Sub DesignCommand(ByVal sender As Object, ByVal e As EventArgs)
        Dim command As String = CType(sender, Control).Text
        CType(sender, Control).FindForm().Close()
        If command = "Log Off" Then
            Dim child As Form
            For Each child In MdiChildren
                child.Close()
            Next
        ElseIf command = "Turn Off SolidCraft" Then
            Dim dialog As New Form() : dialog.Text = command : dialog.Size = New Size(350, 130)
            Dim name As String, i As Integer = 0
            For Each name In New String() {"Stand By", "Turn Off", "Restart"}
                Dim b As New Button() : b.Text = name : b.SetBounds(8 + i * 110, 30, 105, 30)
                AddHandler b.Click, AddressOf PowerCommand : dialog.Controls.Add(b) : i += 1
            Next
            dialog.ShowDialog(Me)
        Else
            Execute(command)
        End If
    End Sub
    Private Sub PowerCommand(ByVal sender As Object, ByVal e As EventArgs)
        Dim name As String = CType(sender, Control).Text
        CType(sender, Control).FindForm().Close()
        If name = "Stand By" Then
            WindowState = FormWindowState.Minimized
        ElseIf name = "Restart" Then
            Dim args As String = "", child As Form
            For Each child In MdiChildren
                Dim part As PartWindow = CType(child, PartWindow)
                part.Close()
                If Not part.IsDisposed Then Return
                If part.FileName <> "" Then args &= " " & ChrW(34) & part.FileName & ChrW(34)
            Next
            WriteSettings()
            Diagnostics.Process.Start(Application.ExecutablePath, args)
            Close()
        Else
            Close()
        End If
    End Sub
    Private Sub ShowDisplay()
        Dim d As New DisplayDialog()
        d.BackgroundChoice.Text = BackgroundChoice
        d.AnimationChoice.Checked = MenuAnimation : d.ShadowChoice.Checked = MenuShadows
        AddHandler d.ApplyRequested, AddressOf ApplyDisplay
        If d.ShowDialog(Me) = DialogResult.OK Then ApplyDisplay(d, EventArgs.Empty)
        d.Dispose()
    End Sub
    Private Sub ApplyDisplay(ByVal sender As Object, ByVal e As EventArgs)
            Dim d As DisplayDialog = CType(sender, DisplayDialog)
            MenuAnimation = d.AnimationChoice.Checked : MenuShadows = d.ShadowChoice.Checked
            PaintedMenu.DrawShadows = MenuShadows
            Theme = d.ThemeChoice.Text : BackgroundChoice = d.BackgroundChoice.Text : ApplyTheme()
            Dim child As Form
            For Each child In MdiChildren
                CType(child, SkinForm).ApplyTheme()
                If TypeOf child Is PartWindow Then
                    CType(child, PartWindow).ViewControl.BackgroundMode = BackgroundChoice
                    CType(child, PartWindow).ViewControl.Invalidate()
                End If
            Next
            bar.BackColor = Accent() : WriteSettings()
    End Sub
    Public Sub FireGag(ByVal name As String)
        If Not GagHost.CanFire() Then Throw New InvalidOperationException("Gag refused while startup, a dialog or a rebuild is active.")
        Select Case name.ToLowerInvariant()
            Case "crash" : GagHost.ShowCrash(Nothing)
            Case "calvin" : GagHost.TriggerCalvin("rectangle", "", True)
            Case "balloon", "balloons" : GagHost.ForceBalloon("You have unused features on your toolbar. Click here to hide them.")
            Case "activation" : Execute("Activate")
            Case "sp2" : Execute("Install Service Pack 2")
            Case "splash"
                Dim splash As New SplashWindow(ProductKeys.Edition(ProductKey)) : splash.Show(Me)
            Case "security" : Execute("Security Center")
            Case "firewall" : Execute("Fillet")
            Case "scan" : ScanPart(Me, EventArgs.Empty)
            Case "nudge"
                Dim animation As New NudgeAnimation(Me)
            Case "updates" : GagHost.ForceBalloon("Updates are ready for your part")
            Case "messenger" : GagHost.ForceBalloon("Turbo Fillet has just signed in.")
            Case "cd" : Execute("CD Drive")
            Case "help" : Execute("Help and Support")
            Case "tour" : Execute("Tour")
            Case "recover", "autorecover"
                If TryPart() Is Nothing Then Throw New InvalidOperationException("No active part to recover")
                RecoverPart(Me, EventArgs.Empty)
                ' Confirm only after the real recovery write succeeds.
                GagHost.ForceBalloon("Your part has been saved.")
            Case "information", "infobar"
                Dim information As New InformationBar() : Controls.Add(information) : information.BringToFront()
            Case Else : Throw New ArgumentException("Unknown gag: " & name)
        End Select
    End Sub
    Public Function EditionAllows(ByVal kind As Integer) As Boolean
        If (kind <> 30 And kind <> 31) Or ProductKeys.Edition(ProductKey) <> "Home Edition" Then Return True
        Dim dialog As New UpgradeDialog()
        If dialog.ShowDialog(Me) = DialogResult.OK Then ProductKey = dialog.ProductKey : WriteSettings()
        dialog.Dispose()
        Text = "SolidCraft XP " & ProductKeys.Edition(ProductKey)
        Dim group As MenuItem, item As MenuItem
        For Each group In menus.MenuItems
            For Each item In group.MenuItems
                If item.Text = "Shell" Or item.Text = "Loft" Then CType(item, PaintedMenu).Greyed = ProductKeys.Edition(ProductKey) = "Home Edition"
            Next
        Next
        Return ProductKeys.Edition(ProductKey) = "Professional"
    End Function
    Private Sub RefreshTitle()
        Text = "SolidCraft XP " & ProductKeys.Edition(ProductKey)
        If GagHost.Security.ServicePack2 Then Text &= " Service Pack 2"
        If Not activation.Activated AndAlso activation.DaysLeft(GagHost.Scheduler.Today) = 0 Then Text &= " (Not activated)"
    End Sub
    Private Sub ActivationFinished(ByVal sender As Object, ByVal e As FormClosedEventArgs)
        PersistGags(Me, EventArgs.Empty)
    End Sub
    Private Sub PersistGags(ByVal sender As Object, ByVal e As EventArgs)
        RefreshTitle()
        WriteSettings()
    End Sub
    Private Sub ShowTools(ByVal sender As Object, ByVal e As EventArgs)
        Dim button As ToolBarButton
        For Each button In tools.Buttons
            button.Visible = True
        Next
    End Sub
    Private Sub HideTools(ByVal sender As Object, ByVal e As EventArgs)
        Dim button As ToolBarButton
        For Each button In tools.Buttons
            If Not sessionUsage.ContainsKey(CStr(button.Tag)) Then button.Visible = False
        Next
    End Sub
    Public Sub RecoverPart(ByVal sender As Object, ByVal e As EventArgs)
        Dim part As PartWindow = TryPart()
        If part Is Nothing Then Return
        Dim folder As String = Path.Combine(settingsPath, "AutoRecover")
        Directory.CreateDirectory(folder)
        PartFile.Save(part.Model, Path.Combine(folder, GagText.AutoRecoverName(part.Model.Title)))
    End Sub
    Private Sub AddBracket(ByVal recipe As ArrayList)
        Dim part As PartWindow = TryPart()
        If part Is Nothing Then Execute("New") : part = TryPart()
        If part.Model.Count + recipe.Count > 64 Then Return
        Dim feature As Feature
        part.Remember()
        Dim offset As Integer = part.Model.Count
        For Each feature In recipe
            If feature.Ref > 0 Then feature.Ref += offset
            part.Model.Features.Add(feature)
        Next
        part.Dirty = True : part.RefreshPart()
    End Sub
    Private Sub ScanPart(ByVal sender As Object, ByVal e As EventArgs)
        Dim part As PartWindow = TryPart()
        If part Is Nothing Then Return
        Dim openEdges As Integer = 0, insideOut As Integer = 0
        openEdges = MeshCheck.OpenEdgeCount(part.Result.Mesh)
        insideOut = MeshCheck.InsideOutFaceCount(part.Result.Mesh)
        MessageBox.Show(Me, SecurityState.ScanReport(openEdges, insideOut, part.Result.Errors.Count), "Scan this part - " & part.Model.Title)
        GagHost.Security.VirusProtection = True
    End Sub
    Public Function CdFolder() As String
        Dim folder As String = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "SolidCraft XP")
        Return Path.Combine(folder, "Files Ready to Be Written to the CD")
    End Function
    Private Sub SendToCd()
        Dim part As PartWindow = TryPart()
        If part Is Nothing Then Throw New InvalidOperationException("Open a part before sending it to CD Drive.")
        Dim folder As String = CdFolder()
        Directory.CreateDirectory(folder)
        PartFile.Save(part.Model, Path.Combine(folder, "Part.scxp"))
        StlWriter.Write(part.Result.Mesh, Path.Combine(folder, "Part.stl"), part.Model.Title)
        GagHost.Balloons.Enqueue("You have files waiting to be written to the CD. To see the files now, click this balloon.")
    End Sub
    Private Sub ReadSettings()
        Try
            Dim d As New XmlDocument() : d.Load(Path.Combine(settingsPath, "settings.xml"))
            If d.DocumentElement.HasAttribute("productKey") Then
                Dim savedKey As String = d.DocumentElement.GetAttribute("productKey")
                If ProductKeys.Valid(savedKey) Then ProductKey = savedKey
            End If
            If Not GagHost Is Nothing AndAlso Not d.DocumentElement.SelectSingleNode("gags") Is Nothing Then GagSettings.Read(CType(d.DocumentElement.SelectSingleNode("gags"), XmlElement), GagHost.Security, GagHost.Rules)
            If d.DocumentElement.HasAttribute("idleMinutes") Then IdleMinutes = Math.Max(0, Integer.Parse(d.DocumentElement.GetAttribute("idleMinutes")))
            Theme = d.DocumentElement.GetAttribute("theme") : BackgroundChoice = d.DocumentElement.GetAttribute("background")
            MenuAnimation = d.DocumentElement.GetAttribute("menuAnimation") <> "false"
            MenuShadows = d.DocumentElement.GetAttribute("menuShadows") <> "false" : PaintedMenu.DrawShadows = MenuShadows
            Dim n As XmlNode
            For Each n In d.DocumentElement.ChildNodes
                If n.Name = "recent" Then Recent.Add(CType(n, XmlElement).GetAttribute("path"))
                If n.Name = "command" Then Usage(CType(n, XmlElement).GetAttribute("name")) = Integer.Parse(CType(n, XmlElement).GetAttribute("count"))
            Next
        Catch ex As IOException
        Catch ex As XmlException
        End Try
    End Sub
    Private Sub WriteSettings()
        Directory.CreateDirectory(settingsPath)
        Dim d As New XmlDocument() : Dim root As XmlElement = d.CreateElement("settings")
        root.SetAttribute("productKey", ProductKey)
        If Not GagHost Is Nothing Then
            Dim text As New StringWriter()
            Dim writer As New XmlTextWriter(text)
            GagSettings.Write(writer, GagHost.Security, GagHost.Rules) : writer.Flush()
            Dim fragment As XmlDocumentFragment = d.CreateDocumentFragment()
            fragment.InnerXml = text.ToString() : root.AppendChild(fragment)
            writer.Close()
            activation.Save(Path.Combine(settingsPath, "activation.xml"))
        End If
        root.SetAttribute("menuAnimation", MenuAnimation.ToString().ToLowerInvariant())
        root.SetAttribute("menuShadows", MenuShadows.ToString().ToLowerInvariant())
        root.SetAttribute("idleMinutes", CStr(IdleMinutes))
        root.SetAttribute("theme", Theme) : root.SetAttribute("background", BackgroundChoice)
        Dim recentPath As String
        For Each recentPath In Recent
            Dim n As XmlElement = d.CreateElement("recent") : n.SetAttribute("path", recentPath) : root.AppendChild(n)
        Next
        Dim command As String
        For Each command In Usage.Keys
            Dim n As XmlElement = d.CreateElement("command") : n.SetAttribute("name", command) : n.SetAttribute("count", CStr(Usage(command))) : root.AppendChild(n)
        Next
        d.AppendChild(root) : d.Save(Path.Combine(settingsPath, "settings.xml"))
    End Sub
    Private Sub OnClosingSettings(ByVal sender As Object, ByVal e As FormClosingEventArgs)
        Application.RemoveMessageFilter(Me)
        GagHost.Dispose()
        WriteSettings()
        If Not remote Is Nothing Then remote.StopListening()
    End Sub
End Class

' The native flat toolbar otherwise lets the parent erase its background.
' Our skinned MDI parent does not paint that child rectangle.
Public Class OpaqueToolBar
    Inherits ToolBar
    Protected Overrides Sub WndProc(ByRef message As Message)
        If message.Msg = &H14 Then
            Dim surface As Graphics = Graphics.FromHdc(message.WParam)
            Try
                surface.Clear(SystemColors.Control)
            Finally
                surface.Dispose()
            End Try
            message.Result = New IntPtr(1)
            Return
        End If
        MyBase.WndProc(message)
    End Sub
End Class
