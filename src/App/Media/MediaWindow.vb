Imports System
Imports System.Collections
Imports System.Drawing
Imports System.IO
Imports System.Windows.Forms

' A separate owned window leaves the desktop document and its camera untouched.
Public Class MediaWindow
    Inherits Form
    Public Shared Current As MediaWindow
    Private files As New Hashtable()
    Private parts As New ArrayList()
    Private thumbs As New ArrayList()
    Private page As String = "Start"
    Private focusIndex As Integer
    Private selected As Integer
    Private view As New GlView()
    Private clock As New Timer()
    Private began As DateTime
    Private lastTick As DateTime
    Private menus() As String = {"My Parts", "Rotate", "Slideshow"}
    Public Sub New()
        Current = Me
        Text = "SolidCraft XP Media Center"
        FormBorderStyle = FormBorderStyle.None : WindowState = FormWindowState.Maximized
        BackColor = Color.FromArgb(11, 28, 74) : ForeColor = Color.White
        Font = New Font("Arial", 24) : DoubleBuffered = True
        view.Bounds = New Rectangle(40, 150, 800, 500) : view.Visible = False
        Controls.Add(view)
        AddFolder(Path.Combine(Application.StartupPath, "samples"))
        AddFolder(Path.Combine(Environment.CurrentDirectory, "samples"))
        AddFolder(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Personal), "SolidCraft XP"))
        clock.Interval = 40 : AddHandler clock.Tick, AddressOf Tick
        AddHandler FormClosed, AddressOf ClosedMedia
        lastTick = DateTime.UtcNow : clock.Start()
    End Sub
    Private Sub AddFolder(ByVal folder As String)
        If Not Directory.Exists(folder) Then Return
        Dim file As String
        For Each file In Directory.GetFiles(folder)
            Dim ext As String = Path.GetExtension(file).ToLowerInvariant()
            If (ext = ".scxp" Or ext = ".sc2" Or ext = ".sc98") AndAlso Not files.ContainsKey(Path.GetFullPath(file).ToLowerInvariant()) Then
                files(Path.GetFullPath(file).ToLowerInvariant()) = True
                Try
                    Dim p As Part = PartFile.Load(file)
                    Dim renderer As New GlView()
                    Try
                        ' The shared view's off-screen GDI renderer works without a GL context.
                        renderer.ForceFallback = True : renderer.Size = New Size(280, 180)
                        renderer.SetMesh(Builder.Build(p).Mesh)
                        thumbs.Add(renderer.Snapshot()) : parts.Add(p)
                    Finally
                        renderer.Dispose()
                    End Try
                Catch ex As Exception
                    ' One unreadable file must not prevent browsing the other parts.
                End Try
            End If
        Next
    End Sub
    Public Function Status() As String
        Dim result As String = "Media: " & page & "; focus=" & focusIndex & "; part=" & selected & "; count=" & parts.Count
        If parts.Count > 0 Then result &= "; title=" & CType(parts(selected), Part).Title
        Return result
    End Function
    Private Sub ShowPart()
        If parts.Count = 0 Then Return
        view.SetMesh(Builder.Build(CType(parts(selected), Part)).Mesh)
        view.Bounds = New Rectangle(40, 150, Math.Max(1, ClientSize.Width - 80), Math.Max(1, ClientSize.Height - 230))
        view.Visible = True
    End Sub
    Public Sub Navigate(ByVal key As String)
        key = key.ToLowerInvariant()
        If key = "esc" Or key = "escape" Then Close() : Return
        If key = "backspace" Or key = "back" Then
            If page = "Rotate" Then
                page = "My Parts"
            Else
                page = "Start"
            End If
            view.Visible = False : Invalidate() : Return
        End If
        Dim dx As Integer, dy As Integer
        If key = "left" Then dx = -1
        If key = "right" Then dx = 1
        If key = "up" Then dy = -1
        If key = "down" Then dy = 1
        If page = "Start" Then
            focusIndex = MediaLogic.Move(focusIndex, 3, 1, dx, dy)
            If key = "enter" Then
                page = menus(focusIndex) : focusIndex = 0
                If page = "Rotate" Or page = "Slideshow" Then
                    If page = "Slideshow" Then selected = 0
                    began = DateTime.UtcNow : ShowPart()
                End If
            End If
        ElseIf page = "My Parts" Then
            selected = MediaLogic.Move(selected, parts.Count, MediaLogic.Columns(ClientSize.Width), dx, dy)
            If key = "enter" And parts.Count > 0 Then page = "Rotate" : ShowPart()
        ElseIf page = "Rotate" Then
            view.Orbit(dx * 0.15 + dy * 0.15)
        End If
        Invalidate()
    End Sub
    Protected Overrides Function ProcessCmdKey(ByRef msg As Message, ByVal keyData As Keys) As Boolean
        Select Case keyData
            Case Keys.Left, Keys.Right, Keys.Up, Keys.Down, Keys.Enter, Keys.Back, Keys.Escape
                Navigate(keyData.ToString()) : Return True
        End Select
        Return MyBase.ProcessCmdKey(msg, keyData)
    End Function
    Private Sub Tick(ByVal sender As Object, ByVal e As EventArgs)
        Dim now As DateTime = DateTime.UtcNow
        If page = "Slideshow" And parts.Count > 0 Then
            Dim index As Integer = MediaLogic.Slide(now.Subtract(began).TotalSeconds, parts.Count)
            If index <> selected Then selected = index : ShowPart()
            view.Orbit(now.Subtract(lastTick).TotalSeconds * Math.PI / 5)
        End If
        lastTick = now
    End Sub
    Protected Overrides Sub OnPaint(ByVal e As PaintEventArgs)
        MyBase.OnPaint(e)
        e.Graphics.FillEllipse(Brushes.ForestGreen, 30, 20, 100, 100)
        e.Graphics.DrawString("Start", Font, Brushes.White, 36, 50)
        e.Graphics.DrawString(page, Font, Brushes.White, 160, 50)
        e.Graphics.DrawString("Arrows   Enter   Backspace   Esc: desktop", Font, Brushes.White, 30, ClientSize.Height - 60)
        Dim i As Integer
        If page = "Start" Then
            For i = 0 To 2
                Dim brush As Brush = Brushes.White
                If i = focusIndex Then brush = Brushes.Yellow
                e.Graphics.DrawString(menus(i), Font, brush, 160, 180 + i * 90)
            Next
        ElseIf page = "My Parts" Then
            Dim columns As Integer = MediaLogic.Columns(ClientSize.Width)
            Dim rows As Integer = Math.Max(1, (ClientSize.Height - 230) \ 250)
            Dim first As Integer = (selected \ (columns * rows)) * columns * rows
            For i = first To Math.Min(parts.Count - 1, first + columns * rows - 1)
                Dim x As Integer = 20 + ((i - first) Mod columns) * 320
                Dim y As Integer = 150 + ((i - first) \ columns) * 250
                e.Graphics.DrawImage(CType(thumbs(i), Bitmap), x, y, 280, 180)
                Dim brush As Brush = Brushes.White
                If i = selected Then brush = Brushes.Yellow
                e.Graphics.DrawString(CType(parts(i), Part).Title, Font, brush, New RectangleF(x, y + 180, 300, 65))
            Next
        End If
        If page <> "Start" And parts.Count = 0 Then e.Graphics.DrawString("No parts found in samples or My Documents.", Font, Brushes.White, 40, 150)
    End Sub
    Private Sub ClosedMedia(ByVal sender As Object, ByVal e As FormClosedEventArgs)
        clock.Stop() : clock.Dispose()
        Dim image As Bitmap
        For Each image In thumbs
            image.Dispose()
        Next
        Current = Nothing
    End Sub
End Class
