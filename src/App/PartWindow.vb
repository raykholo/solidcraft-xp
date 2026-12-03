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
    Public Sub RefreshPart()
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
            Result = Builder.Build(Model)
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
    Public Sub EditFeature(ByVal sender As Object, ByVal e As EventArgs)
        If Tree.SelectedNode Is Nothing Then Return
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
        If Me Is Program.RecoveredPart OrElse Not Dirty Then Return
        Dim answer As DialogResult = MessageBox.Show(Me, "Save changes to " & Model.Title & "?", "SolidCraft XP", MessageBoxButtons.YesNoCancel)
        If answer = DialogResult.Cancel Then e.Cancel = True
        If answer = DialogResult.Yes Then e.Cancel = Not SavePart(False)
    End Sub
End Class
