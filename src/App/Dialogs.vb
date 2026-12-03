Imports System
Imports System.Drawing
Imports System.Globalization
Imports System.Windows.Forms
Public Class ParamsDialog
    Inherits Form
    Private fields As New ListBox()
    Private inputs(9) As TextBox
    Private feature As Feature
    Public Sub New(ByVal title As String, ByVal f As Feature)
        Text = title : feature = f : Size = New Size(330, 430)
        FormBorderStyle = FormBorderStyle.FixedDialog : MinimizeBox = False : MaximizeBox = False
        Dim names() As String = {"X", "Y", "Z", "P1", "P2", "P3", "Ref", "R1", "R2", "R3"}
        Dim i As Integer
        For i = 0 To names.Length - 1
            Dim label As New Label() : label.Text = names(i) : label.SetBounds(12, 15 + i * 31, 110, 24)
            inputs(i) = New TextBox() : inputs(i).Name = names(i) : inputs(i).SetBounds(130, 12 + i * 31, 165, 24) : inputs(i).Text = "0"
            Controls.Add(label) : Controls.Add(inputs(i))
        Next
        If TabletEdition.Enabled Then
            Dim pad As New InputPanel() : pad.Dock = DockStyle.Bottom : Controls.Add(pad) : Height += pad.Height
            For i = 0 To 9
                AddHandler inputs(i).Enter, AddressOf BindPad
            Next
            inputs(3).Select() : pad.Bind(inputs(3))
        End If
        Dim values() As Double = {f.X, f.Y, f.Z, f.P1, f.P2, f.P3, f.Ref, f.R1, f.R2, f.R3}
        For i = 0 To 9
            inputs(i).Text = values(i).ToString("R", CultureInfo.InvariantCulture)
        Next
        If f.P1 = 0 Then inputs(3).Text = "10"
        If f.Kind = 1 And f.P2 = 0 Then inputs(4).Text = "10"
        Dim ok As New Button() : ok.Text = "OK" : ok.SetBounds(130, 340, 80, 28) : AddHandler ok.Click, AddressOf SaveValues
        Dim cancel As New Button() : cancel.Text = "Cancel" : cancel.SetBounds(215, 340, 80, 28) : cancel.DialogResult = DialogResult.Cancel
        Controls.Add(ok) : Controls.Add(cancel) : AcceptButton = ok : CancelButton = cancel
    End Sub
    Public Sub SelectDimension(ByVal field As TextBox)
        ActiveControl = field : field.Focus() : field.SelectAll()
        ' Logical remote selection must bind even when an external window owns focus.
        BindPad(field, EventArgs.Empty)
    End Sub
    Private Sub BindPad(ByVal sender As Object, ByVal e As EventArgs)
        Dim control As Control
        For Each control In Controls
            If TypeOf control Is InputPanel Then CType(control, InputPanel).Bind(CType(sender, TextBox))
        Next
    End Sub
    Private Sub SaveValues(ByVal sender As Object, ByVal e As EventArgs)
        Try
            Dim v(9) As Double, i As Integer
            For i = 0 To 9
                v(i) = Double.Parse(inputs(i).Text, CultureInfo.InvariantCulture)
                If Double.IsNaN(v(i)) Or Double.IsInfinity(v(i)) Then Throw New FormatException()
            Next
            feature.X = v(0) : feature.Y = v(1) : feature.Z = v(2)
            feature.P1 = v(3) : feature.P2 = v(4) : feature.P3 = v(5)
            feature.Ref = CInt(v(6)) : feature.R1 = v(7) : feature.R2 = v(8) : feature.R3 = v(9)
            DialogResult = DialogResult.OK
        Catch ex As FormatException
            MessageBox.Show(Me, "Enter numbers only, without units.")
        Catch ex As OverflowException
            MessageBox.Show(Me, "That number is too large.")
        End Try
    End Sub
End Class
Public Class DisplayDialog
    Inherits Form
    Public Event ApplyRequested As EventHandler
    Public ThemeChoice As New ComboBox()
    Public BackgroundChoice As New ComboBox()
    Public AnimationChoice As New CheckBox()
    Public ShadowChoice As New CheckBox()
    Private preview As New Panel()
    Public Sub New()
        Text = "Display Properties" : Size = New Size(410, 380)
        Dim tabs As New TabControl() : tabs.Dock = DockStyle.Top : tabs.Height = 280
        Dim theme As New TabPage("Themes"), background As New TabPage("Background"), appearance As New TabPage("Appearance")
        ThemeChoice.DropDownStyle = ComboBoxStyle.DropDownList
        ThemeChoice.Items.AddRange(New String() {"Meadow Blue", "Olive", "Silver", "SolidCraft Classic"})
        ThemeChoice.Text = SkinForm.Theme : ThemeChoice.SetBounds(15, 15, 300, 25)
        theme.Controls.Add(ThemeChoice)
        preview.SetBounds(15, 55, 320, 150) : AddHandler preview.Paint, AddressOf DrawPreview
        AddHandler ThemeChoice.SelectedIndexChanged, AddressOf PreviewChanged : theme.Controls.Add(preview)
        BackgroundChoice.Items.AddRange(New String() {"Meadow", "Gradient", "None"}) : BackgroundChoice.SelectedIndex = 0 : BackgroundChoice.DropDownStyle = ComboBoxStyle.DropDownList
        background.Controls.Add(BackgroundChoice)
        AnimationChoice.Text = "Animate menus" : AnimationChoice.Checked = True : AnimationChoice.SetBounds(15, 20, 200, 25)
        ShadowChoice.Text = "Show menu shadows" : ShadowChoice.Checked = True : ShadowChoice.SetBounds(15, 55, 200, 25)
        appearance.Controls.Add(AnimationChoice) : appearance.Controls.Add(ShadowChoice)
        tabs.TabPages.Add(theme) : tabs.TabPages.Add(background) : tabs.TabPages.Add(appearance)
        Controls.Add(tabs)
        Dim ok As New Button() : ok.Text = "OK" : ok.DialogResult = DialogResult.OK : ok.SetBounds(210, 290, 80, 28)
        Dim cancel As New Button() : cancel.Text = "Cancel" : cancel.DialogResult = DialogResult.Cancel : cancel.SetBounds(300, 290, 80, 28)
        Dim apply As New Button() : apply.Text = "Apply" : apply.SetBounds(120, 290, 80, 28)
        Controls.Add(apply) : AddHandler apply.Click, AddressOf ApplyChanges
        Controls.Add(ok) : Controls.Add(cancel) : AcceptButton = ok : CancelButton = cancel
    End Sub
    Private Sub ApplyChanges(ByVal sender As Object, ByVal e As EventArgs)
        RaiseEvent ApplyRequested(Me, EventArgs.Empty)
    End Sub
    Private Sub PreviewChanged(ByVal sender As Object, ByVal e As EventArgs)
        preview.Invalidate()
    End Sub
    Private Sub DrawPreview(ByVal sender As Object, ByVal e As PaintEventArgs)
        e.Graphics.Clear(Color.AliceBlue)
        Dim previewColor As Color = Color.RoyalBlue
        If ThemeChoice.Text = "Olive" Then previewColor = Color.OliveDrab
        If ThemeChoice.Text = "Silver" Then previewColor = Color.Silver
        If ThemeChoice.Text = "SolidCraft Classic" Then previewColor = SystemColors.ActiveCaption
        Dim b As New SolidBrush(previewColor) : e.Graphics.FillRectangle(b, 15, 15, 290, 25) : b.Dispose()
        e.Graphics.DrawString("SolidCraft XP", Font, Brushes.White, 20, 20)
    End Sub
End Class

Public Class RenameDialog
    Inherits Form
    Private input As New TextBox()
    Public ReadOnly Property Value() As String
        Get
            Return input.Text
        End Get
    End Property
    Public Sub New(ByVal value As String)
        Text = "Rename feature" : Size = New Size(320, 140)
        input.Name = "FeatureName" : input.Text = value : input.Dock = DockStyle.Top : Controls.Add(input)
        Dim ok As New Button() : ok.Text = "OK" : ok.Dock = DockStyle.Bottom
        ok.DialogResult = DialogResult.OK : Controls.Add(ok) : AcceptButton = ok
    End Sub
End Class
