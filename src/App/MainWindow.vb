Imports System
Imports System.IO
Imports System.Drawing
Imports System.Windows.Forms
Imports System.Collections
Imports System.Xml
Public Class MainWindow
    Inherits SkinForm
    Implements IMessageFilter
    Private menus As New MainMenu()
    Private commandBar As New Panel()
    Public Shared IdleMinutes As Integer = 5
    Public Recent As New ArrayList()
    Public Usage As New Hashtable()
    Private bar As New Panel()
    Private clock As New Label()
    Private tasks As New GradientPanel()
    Private WithEvents paneTimer As New Timer()
    Private paneTargets As New Hashtable()
    Private tools As New ToolBar()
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
        ReadSettings() : ApplyTheme()
        commandBar.Dock = DockStyle.Top : commandBar.Height = 26
        Dim menuX As Integer = 0
        Dim group As String
        For Each group In New String() {"File", "Sketch", "Features", "View", "Help"}
            Dim parent As New PaintedMenu(group, Nothing)
            menus.MenuItems.Add(parent)
            Dim entries As String = ""
            Select Case group
                Case "File" : entries = "New|Open|Save|Save As|Exit"
                Case "Sketch" : entries = "Rectangle|Circle"
                Case "Features" : entries = "Extrude|Revolve|Hole|Fillet|Chamfer"
                Case "View" : entries = "Wireframe|Flat|Smooth|Shaded with Edges|Display Properties|Large icons|Show text labels"
                Case "Help" : entries = "About"
            End Select
            Dim entry As String
            For Each entry In entries.Split("|"c)
                Dim item As New PaintedMenu(entry, AddressOf MenuCommand)
                If group = "Features" And Not Usage.ContainsKey(entry) Then item.Visible = False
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
        Dim tray As New Label() : tray.Text = "SC" : tray.Name = "NotificationArea"
        tray.TextAlign = ContentAlignment.MiddleCenter : tray.ForeColor = Color.White
        tray.BackColor = Color.SteelBlue : tray.Width = 42 : tray.Dock = DockStyle.Right
        bar.Controls.Add(tray)
        Controls.Add(tasks) : Controls.Add(tools) : Controls.Add(bar) : Controls.Add(commandBar)
        commandBar.SendToBack()
        Application.AddMessageFilter(Me)
        AddHandler Shown, AddressOf WindowShown
        AddHandler MdiChildActivate, AddressOf ActiveChanged
        AddHandler FormClosing, AddressOf OnClosingSettings
        Dim arg As String
        For Each arg In Environment.GetCommandLineArgs()
            If arg.ToUpperInvariant() = "/REMOTE" Then remote = New RemoteControl(Me)
            If File.Exists(arg) And (Path.GetExtension(arg).ToLowerInvariant() = ".scxp" Or Path.GetExtension(arg).ToLowerInvariant() = ".sc2" Or Path.GetExtension(arg).ToLowerInvariant() = ".sc98") Then pendingFiles.Add(arg)
        Next
    End Sub
    Private pendingFiles As New ArrayList()
    Private Sub WindowShown(ByVal sender As Object, ByVal e As EventArgs)
        Dim area As Rectangle = Screen.FromControl(Me).WorkingArea
        Size = New Size(Math.Min(Width, area.Width), Math.Min(Height, area.Height))
        Location = New Point(Math.Max(area.Left, Math.Min(Left, area.Right - Width)), Math.Max(area.Top, Math.Min(Top, area.Bottom - Height)))
        Dim file As String
        For Each file In pendingFiles
            OpenPart(file)
        Next
        pendingFiles.Clear()
    End Sub
    Private Sub OpenCommandMenu(ByVal sender As Object, ByVal e As EventArgs)
        Dim b As Button = CType(sender, Button), popup As New ContextMenu()
        Dim parent As MenuItem = CType(b.Tag, MenuItem)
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
        If merged Then merged = ActiveMdiChild.WindowState = FormWindowState.Maximized
        childMin.Visible = merged : childRestore.Visible = merged : childClose.Visible = merged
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
        Dim p As PartWindow = TryPart()
        Select Case command
            Case "New"
                p = New PartWindow() : p.MdiParent = Me : p.Show()
            Case "Open"
                Dim d As New OpenFileDialog() : d.Filter = "SolidCraft parts|*.scxp;*.sc2;*.sc98"
                If d.ShowDialog(Me) = DialogResult.OK Then OpenPart(d.FileName)
            Case "Save", "Save As"
                If Not p Is Nothing Then p.SavePart(command = "Save As")
            Case "Exit" : Close()
            Case "Wireframe", "Flat", "Smooth", "Shaded with Edges"
                p = TryPart()
                If Not p Is Nothing Then
                    Dim mode As Integer = Array.IndexOf(New String() {"Wireframe", "Flat", "Smooth", "Shaded with Edges"}, command)
                    p.View.SetShading(CType(mode, ShadingMode))
                End If
            Case "Display Properties" : ShowDisplay()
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
            Case "About" : MessageBox.Show(Me, "SolidCraft XP — eXtra Parts. A parody, made by the authors of SolidCraft 2000.")
            Case Else
                If p Is Nothing Then Return
                Dim names() As String = {"Rectangle", "Circle", "Extrude", "Revolve", "Hole", "Fillet", "Chamfer"}
                Dim kind As Integer = Array.IndexOf(names, command) + 1
                If kind > 0 Then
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
                        p.Model.Features.Add(f) : p.Dirty = True : p.RefreshPart()
                    End If
                End If
        End Select
    End Sub
    Public Function TryPart() As PartWindow
        If TypeOf ActiveMdiChild Is PartWindow Then Return CType(ActiveMdiChild, PartWindow)
        Return Nothing
    End Function
    Public Sub OpenPart(ByVal file As String)
        Try
            Dim p As New PartWindow() : p.Model = PartFile.Load(file) : p.FileName = file
            If Path.GetExtension(file).ToLowerInvariant() <> ".scxp" Then
                Dim version As String = "2000"
                If Path.GetExtension(file).ToLowerInvariant() = ".sc98" Then version = "98"
                MessageBox.Show(Me, "This part was made in SolidCraft " & version & ", and has been upgraded to SolidCraft XP. Save it to keep the new format. SolidCraft 2000 won't be able to open it again. (That's progress, again.)")
                p.FileName = "" : p.Dirty = True
            End If
            p.MdiParent = Me : p.RefreshPart() : p.Show()
            Recent.Remove(file) : Recent.Insert(0, file)
            If Recent.Count > 5 Then Recent.RemoveAt(5)
        Catch ex As Exception
            MessageBox.Show(Me, ex.Message)
        End Try
    End Sub
    Private Sub ActiveChanged(ByVal sender As Object, ByVal e As EventArgs)
        Dim old As New ArrayList(), c As Control
        For Each c In bar.Controls
            If TypeOf c.Tag Is PartWindow Then old.Add(c)
        Next
        For Each c In old
            bar.Controls.Remove(c) : c.Dispose()
        Next
        Dim child As Form, x As Integer = 104
        For Each child In MdiChildren
            Dim b As New PartTaskButton() : b.Text = child.Text : b.Tag = child : b.SetBounds(x, 2, 130, 26)
            x += 132 : AddHandler b.Click, AddressOf TaskClick : bar.Controls.Add(b)
        Next
    End Sub
    Private Sub ChildCaption(ByVal sender As Object, ByVal e As EventArgs)
        If ActiveMdiChild Is Nothing Then Return
        If sender Is childClose Then
            ActiveMdiChild.Close()
        ElseIf sender Is childRestore Then
            ActiveMdiChild.WindowState = FormWindowState.Normal
        Else
            ActiveMdiChild.WindowState = FormWindowState.Minimized
        End If
    End Sub
    Private Sub TaskClick(ByVal sender As Object, ByVal e As EventArgs)
        Dim child As Form = CType(CType(sender, Control).Tag, Form)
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
        Dim commands() As String = {"New", "Open", "Extrude", "Revolve", "Hole", "Fillet", "Chamfer", "Rectangle", "Display Properties", "My Parts", "Recently Opened", "Help", "Log Off", "Turn Off SolidCraft"}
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
        If d.ShowDialog(Me) = DialogResult.OK Then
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
        End If
    End Sub
    Private Sub ReadSettings()
        Try
            Dim d As New XmlDocument() : d.Load(Path.Combine(settingsPath, "settings.xml"))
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
        WriteSettings()
        If Not remote Is Nothing Then remote.StopListening()
    End Sub
End Class
