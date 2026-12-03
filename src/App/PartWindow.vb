Imports System
Imports System.Drawing
Imports System.Windows.Forms
Public Class PartWindow
    Inherits SkinForm
    Private history As New System.Collections.ArrayList()
    Public Sub Remember()
        Dim snapshot As New System.Collections.ArrayList()
        Dim feature As Feature
        For Each feature In Model.Features
            Dim copy As New Feature()
            Dim field As Reflection.FieldInfo
            For Each field In GetType(Feature).GetFields()
                field.SetValue(copy, field.GetValue(feature))
            Next
            snapshot.Add(copy)
        Next
        history.Add(snapshot)
    End Sub
    Public Sub UndoFeature()
        If history.Count = 0 Then Return
        Model.Features.Clear()
        Model.Features.AddRange(CType(history(history.Count - 1), System.Collections.ArrayList))
        history.RemoveAt(history.Count - 1)
        Dirty = True : RefreshPart()
    End Sub
    Public Model As New Part()
    Public FileName As String = ""
    Public Dirty As Boolean
    Public Tree As New TreeView()
    Private props As New ListView()
    Private fallbackTip As ToolTip
    Private fallbackMessage As String = ""
    Private Shared fallbackShown As Boolean
    Public ViewControl As New PipesControl()
    Public Result As New BuildResult()
    Public View As IPartView = viewControl
    Public Sub New()
        ViewControl.IdleSeconds = MainWindow.IdleMinutes * 60
        Dim arg As String
        For Each arg In Environment.GetCommandLineArgs()
            If arg.ToUpperInvariant().StartsWith("/IDLE:") Then ViewControl.IdleSeconds = Integer.Parse(arg.Substring(6))
        Next
        Width = 650 : Height = 470
        Tree.Dock = DockStyle.Left : Tree.Width = 150
        props.Dock = DockStyle.Bottom : props.Height = 95 : props.View = System.Windows.Forms.View.Details
        props.Columns.Add("Property", 110) : props.Columns.Add("Value", 160)
        viewControl.Dock = DockStyle.Fill
        Controls.Add(viewControl) : Controls.Add(props) : Controls.Add(Tree)
        AddHandler ViewControl.FacePicked, AddressOf Picked
        AddHandler ViewControl.GraphicsFallback, AddressOf Fallback
        AddHandler Tree.AfterSelect, AddressOf Selected
        AddHandler Tree.DoubleClick, AddressOf EditFeature
        AddHandler Closing, AddressOf AskSave
        RefreshPart()
    End Sub
    Private Sub Picked(ByVal id As Integer)
        If id > 0 And id <= Tree.Nodes.Count Then Tree.SelectedNode = Tree.Nodes(id - 1)
    End Sub
    Protected Overrides Sub OnShown(ByVal e As EventArgs)
        MyBase.OnShown(e)
        If fallbackMessage <> "" Then Fallback(fallbackMessage)
    End Sub
    Private Sub Fallback(ByVal message As String)
        fallbackMessage = message
        If Not Visible Or fallbackShown Then Return
        fallbackShown = True
        fallbackTip = New ToolTip()
        fallbackTip.IsBalloon = True
        fallbackTip.Show(message, ViewControl, 20, 20, 10000)

    End Sub
    Protected Overrides Sub Dispose(ByVal disposing As Boolean)
        If disposing AndAlso Not fallbackTip Is Nothing Then fallbackTip.Dispose()
        MyBase.Dispose(disposing)
    End Sub
    Public Sub RefreshPart(Optional ByVal ready As BuildResult = Nothing)
        If Busy Then Return
        Text = Model.Title : Tree.Nodes.Clear()
        Dim f As Feature
        For Each f In Model.Features
            Dim n As TreeNode = Tree.Nodes.Add(f.Name)
            n.Tag = f
            If f.Suppressed Or f.Kind = 9 Then n.ForeColor = Color.Gray
        Next
        Dim controller As SolidCraft.AppGags.GagController = Nothing
        If Not MdiParent Is Nothing Then controller = CType(MdiParent, MainWindow).GagHost
        If Not controller Is Nothing Then controller.Rebuilding = True
        Try
            If ready Is Nothing Then
                Result = Builder.Build(Model)
            Else
                Result = ready
            End If
        Finally
            If Not controller Is Nothing Then controller.Rebuilding = False
        End Try
        View.SetMesh(Result.Mesh)
        Dim entry As System.Collections.DictionaryEntry
        For Each entry In Result.Errors
            Dim index As Integer = CInt(entry.Key) - 1
            If index >= 0 And index < Tree.Nodes.Count Then
                Dim feature As Feature = CType(Model.Features(index), Feature)
                If feature.Kind = 6 And Not MdiParent Is Nothing Then CType(MdiParent, MainWindow).GagHost.TriggerCalvin("fillet-failed", feature.Name, False)
                Tree.Nodes(index).ForeColor = Color.Red
                Tree.Nodes(index).Text &= " [" & CStr(entry.Value) & "]"
            End If
        Next
    End Sub
    Public Busy As Boolean
    Public Trails As TrailCanvas
    Private workTimer As New Timer()
    Private worker As System.Threading.Thread
    Private computed As BuildResult
    Private failure As Exception
    Private started As DateTime
    Private normalTitle As String
    Private frozen As PictureBox
    Private lastPosition As Point
    Private holding As Boolean
    Public Sub StartFillet(ByVal feature As Feature, Optional ByVal hold As Boolean = False)
        If Busy Then Return
        Remember()
        Model.Features.Add(feature) : Dirty = True
        started = DateTime.UtcNow
        computed = Nothing : failure = Nothing
        holding = hold
        Dim edges As Integer = 0, bit As Integer
        For bit = 0 To 3
            If (CInt(feature.R1) And (1 << bit)) = 0 Then edges += 1
            If (CInt(feature.R2) And (1 << bit)) <> 0 Then edges += 1
        Next
        If edges >= 12 Or holding Then BeginThinking()
        CType(MdiParent, MainWindow).GagHost.Rebuilding = True
        worker = New System.Threading.Thread(AddressOf ComputeFillet)
        worker.IsBackground = True : worker.Start()
        workTimer.Interval = 50
        AddHandler workTimer.Tick, AddressOf CheckFillet
        workTimer.Start()
    End Sub
    ' Lets the fillet finish on the next timer tick after the hold is released.
    Public Sub ReleaseBusy()
        holding = False
    End Sub
    Private Sub ComputeFillet()
        Try
            computed = Builder.Build(Model)
        Catch ex As Exception
            failure = ex
        End Try
    End Sub
    Private Sub BeginThinking()
        WindowState = FormWindowState.Normal
        Busy = True
        Dim host As MainWindow = CType(MdiParent, MainWindow)
        normalTitle = host.Text
        host.Text = "SolidCraft XP Professional - [" & Model.Title & "] (Thinking very hard)"
        ' Finish pending layout and GL painting before capturing the entire skin,
        ' tree and viewport. The bitmap is replayed whole, oldest first.
        Refresh() : ViewControl.Refresh()
        Dim frame As New Bitmap(Width, Height)
        Dim g As Graphics = Graphics.FromImage(frame)
        g.CopyFromScreen(PointToScreen(Point.Empty), Point.Empty, frame.Size) : g.Dispose()
        Trails = New TrailCanvas(Me, frame)
        frozen = New PictureBox() : frozen.Image = frame.Clone(ViewControl.Bounds, frame.PixelFormat)
        frozen.SetBounds(ViewControl.Left, ViewControl.Top, ViewControl.Width, ViewControl.Height)
        frozen.SizeMode = PictureBoxSizeMode.StretchImage
        Controls.Add(frozen) : frozen.BringToFront()
        Cursor = Cursors.WaitCursor
        lastPosition = Location
    End Sub
    Protected Overrides Sub OnLocationChanged(ByVal e As EventArgs)
        If Busy AndAlso Not Trails Is Nothing Then
            If Math.Abs(Left - lastPosition.X) + Math.Abs(Top - lastPosition.Y) >= 12 Then
                Trails.AddCopy(lastPosition) : lastPosition = Location
            End If
        End If
        MyBase.OnLocationChanged(e)
    End Sub
    Private Sub CheckFillet(ByVal sender As Object, ByVal e As EventArgs)
        If Not Busy AndAlso (DateTime.UtcNow - started).TotalSeconds >= 2 Then BeginThinking()
        If worker.IsAlive Then Return
        If holding Then Return
        If Busy AndAlso (DateTime.UtcNow - started).TotalSeconds < 8 Then Return
        workTimer.Stop() : RemoveHandler workTimer.Tick, AddressOf CheckFillet
        If Busy Then
            Busy = False : frozen.Image.Dispose() : frozen.Dispose() : Trails.Dispose()
            CType(MdiParent, MainWindow).Text = normalTitle
            Cursor = Cursors.Default
        End If
        CType(MdiParent, MainWindow).GagHost.Rebuilding = False
        RefreshPart(computed)
        If Not failure Is Nothing Then MessageBox.Show(Me, failure.Message, "SolidCraft XP")
    End Sub
    Public Function ConfirmBusyClose() As Boolean
        If Not Busy Then Return True
        Dim dialog As New Form(), text As New Label(), wait As New Button(), closeNow As New Button()
        dialog.Text = "SolidCraft XP" : dialog.ClientSize = New Size(540, 190)
        dialog.StartPosition = FormStartPosition.CenterParent
        text.Text = "SolidCraft XP is still working on that fillet." & vbCrLf & vbCrLf & "It might finish in a moment. It might finish next week. If you close it now, the fillet and anything you haven't saved go with it."
        text.SetBounds(20, 20, 500, 110)
        wait.Text = "Wait for It" : wait.DialogResult = DialogResult.Cancel : wait.SetBounds(270, 145, 115, 28)
        closeNow.Text = "Close Anyway" : closeNow.DialogResult = DialogResult.OK : closeNow.SetBounds(395, 145, 125, 28)
        dialog.Controls.Add(text) : dialog.Controls.Add(wait) : dialog.Controls.Add(closeNow)
        dialog.AcceptButton = wait : dialog.CancelButton = wait
        Dim answer As DialogResult = dialog.ShowDialog(Me)
        dialog.Dispose()
        If answer = DialogResult.OK Then Environment.Exit(0)
        Return False
    End Function
    Public Sub EditFeature(ByVal sender As Object, ByVal e As EventArgs)
        If Not worker Is Nothing AndAlso worker.IsAlive Then Return
        If Busy OrElse Tree.SelectedNode Is Nothing Then Return
        Dim f As Feature = CType(Tree.SelectedNode.Tag, Feature)
        If Not CType(MdiParent, MainWindow).EditionAllows(f.Kind) Then Return
        Remember()
        Dim d As New ParamsDialog(f.Name, f)
        If d.ShowDialog(Me) = DialogResult.OK Then Dirty = True : RefreshPart()
    End Sub
    Private Sub Selected(ByVal sender As Object, ByVal e As TreeViewEventArgs)
        props.Items.Clear()
        Dim f As Feature = CType(e.Node.Tag, Feature)
        Dim field As Reflection.FieldInfo
        For Each field In GetType(Feature).GetFields()
            If field.Name <> "Extra" Then
                Dim item As ListViewItem = props.Items.Add(field.Name)
                item.SubItems.Add(Convert.ToString(field.GetValue(f), Globalization.CultureInfo.InvariantCulture))
            End If
        Next
    End Sub
    Public Function SavePart(ByVal saveAs As Boolean) As Boolean
        Dim target As String = FileName
        If saveAs Or target = "" Then
            Dim d As New SaveFileDialog()
            d.Filter = "SolidCraft XP|*.scxp|SolidCraft 2000|*.sc2" : d.FileName = Model.Title
            If d.ShowDialog(Me) <> DialogResult.OK Then Return False
            target = d.FileName
        End If
        Try
            PartFile.Save(Model, target) : FileName = target : Dirty = False
            Return True
        Catch ex As Exception
            MessageBox.Show(Me, ex.Message) : Return False
        End Try
    End Function
    Private Sub AskSave(ByVal sender As Object, ByVal e As System.ComponentModel.CancelEventArgs)
        If Busy Then
            e.Cancel = Not ConfirmBusyClose() : Return
        End If
        If Me Is Program.RecoveredPart OrElse Not Dirty Then Return
        Dim answer As DialogResult = MessageBox.Show(Me, "Save changes to " & Model.Title & "?", "SolidCraft XP", MessageBoxButtons.YesNoCancel)
        If answer = DialogResult.Cancel Then e.Cancel = True
        If answer = DialogResult.Yes Then e.Cancel = Not SavePart(False)
    End Sub
End Class

' Replay the captured frame after the native MDI background has painted.
Public Class TrailCanvas
    Inherits NativeWindow
    Private client As Control
    Private frame As Bitmap
    Private copies As New System.Collections.ArrayList()
    Public Sub New(ByVal part As PartWindow, ByVal image As Bitmap)
        client = part.Parent : frame = image : AssignHandle(client.Handle)
    End Sub
    Public ReadOnly Property Count() As Integer
        Get
            Return copies.Count
        End Get
    End Property
    Public Sub AddCopy(ByVal location As Point)
        copies.Add(location)
        ' Repaint the whole workspace, rather than just the exposed move strip.
        client.Invalidate() : client.Update()
    End Sub
    Protected Overrides Sub WndProc(ByRef message As Message)
        MyBase.WndProc(message)
        If message.Msg = &HF Then
            Dim g As Graphics = client.CreateGraphics(), location As Point
            For Each location In copies
                g.DrawImageUnscaled(frame, location)
            Next
            g.Dispose()
        End If
    End Sub
    Public Sub Dispose()
        copies.Clear() : ReleaseHandle() : frame.Dispose() : client.Invalidate(True)
    End Sub
End Class
