Imports System
Imports System.Drawing
Imports System.Drawing.Drawing2D
Imports System.Windows.Forms
Public Class SkinForm
    Inherits Form
    ' Filling an MDI client is our maximized presentation. Native MDI
    ' maximization creates a parent menu even when Form.Menu is Nothing.
    Private fillingClient As Boolean
    Private normalBounds As Rectangle
    Public Shadows Property WindowState() As FormWindowState
        Get
            If fillingClient And MyBase.WindowState <> FormWindowState.Minimized Then Return FormWindowState.Maximized
            Return MyBase.WindowState
        End Get
        Set(ByVal value As FormWindowState)
            If Not IsMdiChild Then
                MyBase.WindowState = value
                Return
            End If
            If value = FormWindowState.Maximized Then
                If Not fillingClient Then normalBounds = Bounds
                MyBase.WindowState = FormWindowState.Normal
                fillingClient = True
                Dock = DockStyle.Fill
                BringToFront()
            Else
                Dock = DockStyle.None
                If fillingClient Then
                    fillingClient = False
                    Bounds = normalBounds
                End If
                MyBase.WindowState = value
            End If
            UpdateParentTitle()
        End Set
    End Property
    Private Sub UpdateParentTitle()
        If TypeOf MdiParent Is MainWindow Then CType(MdiParent, MainWindow).RefreshTitle()
    End Sub
    Protected Overrides Sub OnTextChanged(ByVal e As EventArgs)
        MyBase.OnTextChanged(e)
        UpdateParentTitle()
        Invalidate()
    End Sub
    Public Shared Theme As String = "Meadow Blue"
    ' One solid, three faces: our part-shaped mark, at every size.
    Public Shared Sub DrawProductMark(ByVal g As Graphics, ByVal x As Integer, ByVal y As Integer, ByVal size As Integer)
        Dim state As Drawing2D.GraphicsState = g.Save()
        g.TranslateTransform(CSng(x), CSng(y))
        g.ScaleTransform(CSng(size) / 24.0F, CSng(size) / 24.0F)
        g.FillPolygon(Brushes.LightSteelBlue, New Point() {New Point(1, 6), New Point(12, 1), New Point(23, 6), New Point(12, 11)})
        g.FillPolygon(Brushes.SteelBlue, New Point() {New Point(1, 6), New Point(12, 11), New Point(12, 23), New Point(1, 18)})
        g.FillPolygon(Brushes.Teal, New Point() {New Point(12, 11), New Point(23, 6), New Point(23, 18), New Point(12, 23)})
        g.Restore(state)
    End Sub
    Public Shared Function Accent() As Color
        Select Case Theme
            Case "Olive" : Return Color.FromArgb(94, 122, 58)
            Case "Silver" : Return Color.FromArgb(158, 162, 184)
            Case Else : Return Color.FromArgb(15, 63, 166)
        End Select
    End Function
    Private ReadOnly Property CaptionHeight() As Integer
        Get
            If IsMdiChild Then Return 22
            Return 30
        End Get
    End Property
    Protected Overrides Sub OnParentChanged(ByVal e As EventArgs)
        MyBase.OnParentChanged(e)
        ApplyTheme()
    End Sub
    Public Sub New()
        Font = New Font("Tahoma", 8)
        SetStyle(ControlStyles.DoubleBuffer Or ControlStyles.AllPaintingInWmPaint Or ControlStyles.UserPaint, True)
        ApplyTheme()
    End Sub
    Public Sub ApplyTheme()
        If Theme = "SolidCraft Classic" Then
            ControlBox = True
            FormBorderStyle = FormBorderStyle.Sizable : Padding = New Padding(0) : Region = Nothing
        Else
            ' Caption controls belong to the skin; children fill rather than
            ' entering the native maximized MDI state.
            ControlBox = Not IsMdiChild
            FormBorderStyle = FormBorderStyle.None : Padding = New Padding(4, CaptionHeight, 4, 4)
        End If
        Invalidate()
    End Sub
    Protected Overrides Sub OnResize(ByVal e As EventArgs)
        MyBase.OnResize(e)
        If Theme <> "SolidCraft Classic" And Width > 16 And Height > 16 Then
            Dim p As New GraphicsPath()
            p.AddArc(0, 0, 16, 16, 180, 90) : p.AddArc(Width - 17, 0, 16, 16, 270, 90)
            p.AddLine(Width, 8, Width, Height) : p.AddLine(Width, Height, 0, Height) : p.CloseFigure()
            Dim old As Region = Region
            Region = New Region(p) : p.Dispose()
            If Not old Is Nothing Then old.Dispose()
        End If
        Invalidate()
    End Sub
    Protected Overrides Sub OnPaint(ByVal e As PaintEventArgs)
        MyBase.OnPaint(e)
        If Theme = "SolidCraft Classic" Then Return
        Dim topColor As Color = Color.FromArgb(10, 36, 106)
        If Theme = "Olive" Then topColor = Color.FromArgb(139, 161, 105)
        If Theme = "Silver" Then topColor = Color.FromArgb(201, 203, 216)
        Dim b As New LinearGradientBrush(New Rectangle(0, 0, Math.Max(1, Width), CaptionHeight), topColor, Accent(), 90.0F)
        e.Graphics.FillRectangle(b, 0, 0, Width, CaptionHeight) : b.Dispose()
        e.Graphics.DrawLine(Pens.LightBlue, 8, 0, Width - 8, 0)
        Dim titleFont As New Font("Tahoma", 9.5F, FontStyle.Bold)
        Dim ink As Brush = Brushes.White
        If Theme = "Silver" Then ink = Brushes.Black
        e.Graphics.DrawString(Text, titleFont, Brushes.Navy, 25, 5)
        e.Graphics.DrawString(Text, titleFont, ink, 24, 4) : titleFont.Dispose()
        e.Graphics.FillEllipse(Brushes.Gold, 7, 7, 11, 11)
        Dim i As Integer
        For i = 0 To 2
            Dim r As New Rectangle(Width - 26 - i * 24, 4, 21, 21)
            Dim fill As New SolidBrush(Accent())
            If i = 0 Then fill.Color = Color.FromArgb(224, 74, 31)
            If r.Contains(PointToClient(MousePosition)) Then
                If MouseButtons = MouseButtons.Left Then
                    fill.Color = ControlPaint.Dark(fill.Color)
                Else
                    fill.Color = ControlPaint.Light(fill.Color)
                End If
            End If
            e.Graphics.FillRectangle(fill, r) : fill.Dispose()
            e.Graphics.DrawRectangle(Pens.White, r)
            e.Graphics.DrawString(CStr(New String() {"X", "□", "_"}(i)), Font, Brushes.White, r.X + 4, r.Y + 3)
        Next
    End Sub
    Protected Overrides Sub OnMouseMove(ByVal e As MouseEventArgs)
        MyBase.OnMouseMove(e) : Invalidate(New Rectangle(Width - 100, 0, 100, 30))
    End Sub
    Protected Overrides Sub OnMouseDown(ByVal e As MouseEventArgs)
        MyBase.OnMouseDown(e)
        If e.Y < CaptionHeight And Theme <> "SolidCraft Classic" Then
            If e.X > Width - 26 Then
                Close()
            ElseIf e.X > Width - 50 Then
                ToggleMax()
            ElseIf e.X > Width - 74 Then
                WindowState = FormWindowState.Minimized
            ElseIf e.Clicks = 2 Then
                ToggleMax()
            Else
                ReleaseCapture() : SendMessage(Handle, &HA1, New IntPtr(2), IntPtr.Zero)
            End If
        End If
    End Sub
    Private Sub ToggleMax()
        MaximizedBounds = Screen.FromControl(Me).WorkingArea
        If WindowState = FormWindowState.Maximized Then
            WindowState = FormWindowState.Normal
        Else
            WindowState = FormWindowState.Maximized
        End If
    End Sub
    Protected Overrides Sub WndProc(ByRef m As Message)
        ' Classic caption buttons and system-menu commands must use the
        ' same fill/restore path as the painted caption and remote commands.
        If m.Msg = &H112 And IsMdiChild Then
            Dim command As Long = m.WParam.ToInt64() And &HFFF0L
            If command = &HF030 Then
                WindowState = FormWindowState.Maximized : Return
            ElseIf command = &HF120 Then
                WindowState = FormWindowState.Normal : Return
            ElseIf command = &HF020 Then
                WindowState = FormWindowState.Minimized : Return
            End If
        End If
        MyBase.WndProc(m)
        If m.Msg = &H84 And Theme <> "SolidCraft Classic" Then
            Dim p As Point = PointToClient(MousePosition)
            Dim hit As Integer = 1
            If p.X < 4 Then hit = 10
            If p.X >= Width - 4 Then hit = 11
            If p.Y < 4 Then
                hit = 12
                If p.X < 4 Then hit = 13
                If p.X >= Width - 4 Then hit = 14
            End If
            If p.Y >= Height - 4 Then
                hit = 15
                If p.X < 4 Then hit = 16
                If p.X >= Width - 4 Then hit = 17
            End If
            m.Result = New IntPtr(hit)
        End If
    End Sub
    Private Declare Function ReleaseCapture Lib "user32.dll" () As Boolean
    Private Declare Function SendMessage Lib "user32.dll" Alias "SendMessageA" (ByVal h As IntPtr, ByVal msg As Integer, ByVal w As IntPtr, ByVal l As IntPtr) As IntPtr
End Class
Public Class PaintedMenu
    Inherits MenuItem
    Public Greyed As Boolean
    Public Shared DrawShadows As Boolean = True
    Public Sub New(ByVal caption As String, ByVal handler As EventHandler)
        MyBase.New(caption, handler)
        OwnerDraw = True
    End Sub
    Protected Overrides Sub OnMeasureItem(ByVal e As MeasureItemEventArgs)
        e.ItemHeight = 23 : e.ItemWidth = CInt(e.Graphics.MeasureString(Text, SystemFonts.MenuFont).Width) + 36
    End Sub
    Protected Overrides Sub OnDrawItem(ByVal e As DrawItemEventArgs)
        Dim b As New SolidBrush(Color.FromArgb(244, 245, 252))
        If (e.State And DrawItemState.Selected) <> 0 Then b.Color = SkinForm.Accent()
        e.Graphics.FillRectangle(b, e.Bounds) : b.Dispose()
        Dim ink As Brush = Brushes.Black
        If (e.State And DrawItemState.Selected) <> 0 Then ink = Brushes.White
        If Greyed Then ink = Brushes.Gray
        If DrawShadows Then e.Graphics.DrawLine(Pens.LightGray, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1)
        e.Graphics.DrawString(Text, SystemFonts.MenuFont, ink, e.Bounds.X + 26, e.Bounds.Y + 4)
    End Sub
End Class

Public Class GradientPanel
    Inherits Panel
    Protected Overrides Sub OnPaintBackground(ByVal e As PaintEventArgs)
        Dim b As New LinearGradientBrush(ClientRectangle, Color.FromArgb(210, 228, 252), Color.FromArgb(190, 190, 232), 90.0F)
        e.Graphics.FillRectangle(b, ClientRectangle) : b.Dispose()
    End Sub
End Class

Public Class TaskHeader
    Inherits Button
    Protected Overrides Sub OnPaint(ByVal e As PaintEventArgs)
        e.Graphics.Clear(Parent.BackColor)
        Dim path As New GraphicsPath()
        path.AddArc(0, 0, 12, 12, 180, 90)
        path.AddArc(Width - 13, 0, 12, 12, 270, 90)
        path.AddLine(Width - 1, 6, Width - 1, Height)
        path.AddLine(Width - 1, Height, 0, Height) : path.CloseFigure()
        Dim fill As New LinearGradientBrush(ClientRectangle, Color.White, Color.FromArgb(220, 231, 250), 0.0F)
        e.Graphics.FillPath(fill, path) : fill.Dispose() : path.Dispose()
        e.Graphics.DrawString(Text.TrimEnd(" "c, "^"c), Font, Brushes.MidnightBlue, 10, 6)
        e.Graphics.FillEllipse(Brushes.White, Width - 23, 5, 17, 17)
        Dim pen As New Pen(Color.SteelBlue, 2)
        Dim y As Integer = 13
        If Parent.Height <= 26 Then y = 9
        e.Graphics.DrawLines(pen, New Point() {New Point(Width - 19, y), New Point(Width - 15, 22 - y), New Point(Width - 11, y)})
        pen.Dispose()
    End Sub
End Class

Public Class CommandMenuButton
    Inherits Button
    Public MenuOpen As Boolean
    Private hovering As Boolean
    Protected Overrides Sub OnMouseEnter(ByVal e As EventArgs)
        hovering = True : Invalidate() : MyBase.OnMouseEnter(e)
    End Sub
    Protected Overrides Sub OnMouseLeave(ByVal e As EventArgs)
        hovering = False : Invalidate() : MyBase.OnMouseLeave(e)
    End Sub
    Protected Overrides Sub OnPaint(ByVal e As PaintEventArgs)
        Dim selected As Boolean = hovering Or MenuOpen Or Focused
        Dim fill As Color = Parent.BackColor
        If selected Then fill = SkinForm.Accent()
        e.Graphics.Clear(fill)
        Dim ink As Brush = Brushes.Black
        If selected Then ink = Brushes.White
        Dim format As New StringFormat()
        format.Alignment = StringAlignment.Center : format.LineAlignment = StringAlignment.Center
        format.HotkeyPrefix = System.Drawing.Text.HotkeyPrefix.Show
        e.Graphics.DrawString(Text, Font, ink, New RectangleF(0, 0, Width, Height), format)
        format.Dispose()
    End Sub
End Class

Public Class PartTaskButton
    Inherits Button
    Protected Overrides Sub OnPaint(ByVal e As PaintEventArgs)
        Dim state As ButtonState = ButtonState.Normal
        If Capture And MouseButtons = MouseButtons.Left Then state = ButtonState.Pushed
        ControlPaint.DrawButton(e.Graphics, ClientRectangle, state)
        Dim child As Form = CType(Tag, Form)
        e.Graphics.FillRectangle(Brushes.SteelBlue, 6, 8, 13, 12)
        e.Graphics.FillPolygon(Brushes.LightSteelBlue, New Point() {New Point(6, 8), New Point(11, 4), New Point(23, 4), New Point(19, 8)})
        e.Graphics.FillPolygon(Brushes.MidnightBlue, New Point() {New Point(19, 8), New Point(23, 4), New Point(23, 16), New Point(19, 20)})
        Dim format As New StringFormat()
        format.FormatFlags = StringFormatFlags.NoWrap
        format.Trimming = StringTrimming.EllipsisCharacter
        format.LineAlignment = StringAlignment.Center
        Dim ink As New SolidBrush(ForeColor)
        e.Graphics.DrawString(child.Text, Font, ink, New RectangleF(26, 3, Math.Max(1, Width - 32), Height - 6), format)
        ink.Dispose() : format.Dispose()
    End Sub
End Class
