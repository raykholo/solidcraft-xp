Option Explicit On
Option Strict On
Imports System
Imports System.Drawing
Imports System.Drawing.Imaging
Imports System.Windows.Forms

Public Class GlView
    Inherits UserControl
    Implements IPartView
    Private mesh As New Mesh()
    Private edges() As Integer = New Integer() {}
    Private normals() As Double = New Double() {}
    Private rotation() As Double = New Double() {0, 0, 0, 1}
    Private fitBox() As Double = New Double() {0, 0, 0, 1}
    Private panX As Double, panY As Double
    Private dc As IntPtr, rc As IntPtr
    Private initializing As Boolean
    Private mode As ShadingMode = ShadingMode.Smooth
    Private last As Point
    Private downPoint As Point
    Private dragged As Boolean
    Public PartColor As Color = Color.FromArgb(79, 123, 200)
    Public BackgroundMode As String = "Meadow"
    Public ForceFallback As Boolean
    Public Event GraphicsFallback(ByVal message As String)
    Public Event FacePicked(ByVal faceId As Integer)
    Public Event InputReceived()
    Public Pipes As Boolean

    Public Sub New()
        Me.SetStyle(ControlStyles.Opaque Or ControlStyles.UserPaint Or ControlStyles.AllPaintingInWmPaint, True)
        Me.SetStyle(ControlStyles.DoubleBuffer, False)
        Me.TabStop = True
    End Sub
    Protected Overrides ReadOnly Property CreateParams() As CreateParams
        Get
            Dim p As CreateParams = MyBase.CreateParams
            p.ClassStyle = p.ClassStyle Or &H20
            Return p
        End Get
    End Property
    Protected Overrides Sub OnHandleCreated(ByVal e As EventArgs)
        MyBase.OnHandleCreated(e)
        ' RecreateHandle raises OnHandleCreated synchronously. The outer loop owns retries.
        If initializing Then Return
        initializing = True
        Try
            If Not ForceFallback Then InitializeGraphics()
        Catch ex As Exception
            Gl.Log("exception", ex.ToString())
            If rc <> IntPtr.Zero Then
                Gl.wglMakeCurrent(IntPtr.Zero, IntPtr.Zero)
                Gl.wglDeleteContext(rc)
                rc = IntPtr.Zero
            End If
        Finally
            initializing = False
        End Try
        If rc = IntPtr.Zero Then RaiseEvent GraphicsFallback("Your graphics card does not support SolidCraft XP's colour mode. Showing SolidCraft 2000 mode.")
    End Sub
    Private Sub InitializeGraphics()
        dc = Gl.GetDC(Handle)
        Gl.Log("GetDC", dc)
        If dc = IntPtr.Zero Then Return
        Dim p As New Gl.PixelFormat()
        Dim size As Integer = System.Runtime.InteropServices.Marshal.SizeOf(p)
        Gl.Log("PIXELFORMATDESCRIPTOR size", size)
        Dim count As Integer = Gl.DescribePixelFormat(dc, 1, size, p)
        Gl.Log("DescribePixelFormat count", count)
        Dim candidates As New System.Collections.ArrayList()
        Dim tier As Integer, index As Integer
        ' ICD formats first, then generic accelerated, finally GDI Generic software.
        For tier = 0 To 2
            For index = 1 To count
                If Gl.DescribePixelFormat(dc, index, size, p) > 0 Then
                    Dim rank As Integer = 0
                    If (p.Flags And &H1000) <> 0 Then
                        rank = 1
                    ElseIf (p.Flags And &H40) <> 0 Then
                        rank = 2
                    End If
                    If rank = tier And (p.Flags And &H25) = &H25 And p.PixelType = 0 And p.ColorBits >= 16 And p.DepthBits >= 16 And p.LayerType = 0 Then candidates.Add(index)
                End If
            Next
        Next
        Dim attempt As Integer
        For attempt = 0 To candidates.Count - 1
            If attempt > 0 Then
                ' A failed context still leaves the window's pixel format fixed.
                ' Destruction releases its DC; acquire one for the new window only.
                RecreateHandle()
                dc = Gl.GetDC(Handle)
                Gl.Log("GetDC retry", dc)
                If dc = IntPtr.Zero Then Return
            End If
            index = CInt(candidates(attempt))
            If Gl.DescribePixelFormat(dc, index, size, p) > 0 Then
                Gl.Log("Trying pixel format", index.ToString() & " flags=0x" & p.Flags.ToString("X"))
                Dim setOK As Boolean = Gl.SetPixelFormat(dc, index, p)
                Gl.Log("SetPixelFormat", setOK)
                If setOK Then
                    rc = Gl.wglCreateContext(dc)
                    Gl.Log("wglCreateContext", rc)
                    If rc <> IntPtr.Zero Then
                        Dim currentOK As Boolean = Gl.wglMakeCurrent(dc, rc)
                        Gl.Log("wglMakeCurrent", currentOK)
                        If currentOK Then
                            Gl.Log("Chosen pixel format", index.ToString() & " flags=0x" & p.Flags.ToString("X"))
                            Gl.Log("GL_VENDOR", System.Runtime.InteropServices.Marshal.PtrToStringAnsi(Gl.glGetString(&H1F00)))
                            Gl.Log("GL_RENDERER", System.Runtime.InteropServices.Marshal.PtrToStringAnsi(Gl.glGetString(&H1F01)))
                            Gl.Log("GL_VERSION", System.Runtime.InteropServices.Marshal.PtrToStringAnsi(Gl.glGetString(&H1F02)))
                            Return
                        End If
                        Gl.Log("wglDeleteContext", Gl.wglDeleteContext(rc))
                        rc = IntPtr.Zero
                    End If
                End If
            End If
        Next
    End Sub
    Protected Overrides Sub OnHandleDestroyed(ByVal e As EventArgs)
        If rc <> IntPtr.Zero Then
            Gl.Log("wglMakeCurrent release", Gl.wglMakeCurrent(IntPtr.Zero, IntPtr.Zero)) : Gl.Log("wglDeleteContext", Gl.wglDeleteContext(rc)) : rc = IntPtr.Zero
        End If
        If dc <> IntPtr.Zero Then
            Gl.Log("ReleaseDC", Gl.ReleaseDC(Handle, dc)) : dc = IntPtr.Zero
        End If
        MyBase.OnHandleDestroyed(e)
    End Sub
    Public Sub SetMesh(ByVal value As Mesh) Implements IPartView.SetMesh
        If value Is Nothing Then value = New Mesh()
        mesh = value
        normals = ViewMath.Normals(mesh.Vertices, mesh.Triangles)
        edges = ViewMath.Edges(mesh.Vertices, mesh.Triangles)
        Fit()
    End Sub
    Public Sub SetShading(ByVal value As ShadingMode) Implements IPartView.SetShading
        mode = value : Invalidate()
    End Sub
    Public Sub Fit() Implements IPartView.Fit
        fitBox = ViewMath.FitBounds(mesh.Vertices, Width, Height)
        panX = 0 : panY = 0 : Invalidate()
    End Sub
    Public Sub Orbit(ByVal radians As Double)
        rotation = ViewMath.Multiply(New Double() {0, Math.Sin(radians / 2), 0, Math.Cos(radians / 2)}, rotation)
        Invalidate()
    End Sub
    Private Sub Projection()
        Gl.glViewport(0, 0, Width, Height)
        Gl.glMatrixMode(&H1701) : Gl.glLoadIdentity()
        Dim radius As Double = 1, i As Integer
        For i = 0 To mesh.Vertices.Length - 1 Step 3
            Dim x As Double = mesh.Vertices(i) - fitBox(0)
            Dim y As Double = mesh.Vertices(i + 1) - fitBox(1)
            Dim z As Double = mesh.Vertices(i + 2) - fitBox(2)
            radius = Math.Max(radius, Math.Sqrt(x * x + y * y + z * z) * fitBox(3) * 2)
        Next
        Gl.glOrtho(-Width / 2, Width / 2, -Height / 2, Height / 2, -radius, radius)
        Gl.glMatrixMode(&H1700) : Gl.glLoadIdentity()
        Gl.glTranslated(panX, panY, 0)
        Gl.glScaled(fitBox(3), fitBox(3), fitBox(3))
        Gl.glMultMatrixd(ViewMath.Matrix(rotation))
        Gl.glTranslated(-fitBox(0), -fitBox(1), -fitBox(2))
    End Sub
    Private Sub ColorGL(ByVal c As Color)
        Gl.glColor4d(c.R / 255.0, c.G / 255.0, c.B / 255.0, 1)
    End Sub
    Private Sub Background()
        Gl.glDisable(&HB50) : Gl.glDisable(&HB71)
        Gl.glMatrixMode(&H1701) : Gl.glLoadIdentity() : Gl.glOrtho(-1, 1, -1, 1, -10, 10)
        Gl.glMatrixMode(&H1700) : Gl.glLoadIdentity()
        Gl.glShadeModel(&H1D01)
        If BackgroundMode = "None" Then Return
        Gl.glBegin(7)
        ColorGL(Color.FromArgb(169, 203, 242))
        Gl.glVertex3d(-1, -1, 0) : Gl.glVertex3d(1, -1, 0)
        ColorGL(Color.FromArgb(42, 107, 214))
        Gl.glVertex3d(1, 1, 0) : Gl.glVertex3d(-1, 1, 0)
        Gl.glEnd()
        If BackgroundMode <> "Meadow" Then Return
        Dim clouds() As Double = ViewMath.Clouds(), i As Integer, j As Integer, k As Integer
        Gl.glEnable(&HBE2) : Gl.glBlendFunc(&H302, &H303)
        For i = 0 To 2
            Gl.glBegin(6)
            Gl.glColor4d(1, 1, 1, 0.6)
            Gl.glVertex3d(clouds(i * 3), clouds(i * 3 + 1), 0)
            Gl.glColor4d(1, 1, 1, 0)
            For j = 0 To 24
                Dim a As Double = j * Math.PI / 12
                Gl.glVertex3d(clouds(i * 3) + Math.Cos(a) * clouds(i * 3 + 2), clouds(i * 3 + 1) + Math.Sin(a) * 0.09, 0)
            Next
            Gl.glEnd()
        Next
        Gl.glDisable(&HBE2)
        For i = 0 To 47
            For j = 0 To 15
                Gl.glBegin(7)
                For k = 0 To 3
                    Dim ix As Integer = i, iz As Integer = j
                    If k = 1 Or k = 2 Then ix += 1
                    If k >= 2 Then iz += 1
                    Dim x As Double = -2 + ix / 12.0, z As Double = iz / 16.0
                    Dim h As Double = ViewMath.HillHeight(x, z), c() As Double = ViewMath.Grass(h)
                    Dim dx As Double = 0.234 * Math.Cos(1.3 * x + 0.4) + 0.217 * Math.Cos(3.1 * x + 1.2)
                    Dim n() As Double = ViewMath.Unit(New Double() {-dx, 1, 0.5 * z})
                    Dim light() As Double = ViewMath.Unit(New Double() {-0.4, 0.6, 1})
                    Dim intensity As Double = 0.25 + 0.75 * Math.Max(0, ViewMath.Dot(n, light))
                    Gl.glColor4d(c(0) * intensity, c(1) * intensity, c(2) * intensity, 1)
                    Gl.glVertex3d(x / 2, -0.12 + h * 0.5 - z, 0)
                Next
                Gl.glEnd()
            Next
        Next
    End Sub
    Private Sub DrawMesh(ByVal picking As Boolean, ByVal lines As Boolean)
        Dim i As Integer, k As Integer, index As Integer
        For i = 0 To mesh.Triangles.Length \ 3 - 1
            If picking Then
                Dim id As Integer = i + 1
                If i < mesh.FaceIds.Length Then id = mesh.FaceIds(i) + 1
                Gl.glColor4d((id And 255) / 255.0, ((id >> 8) And 255) / 255.0, ((id >> 16) And 255) / 255.0, 1)
            End If
            If lines Then
                Gl.glBegin(2)
            Else
                Gl.glBegin(4)
            End If
            Dim n() As Double = ViewMath.Facet(mesh.Vertices, mesh.Triangles, i)
            For k = 0 To 2
                index = mesh.Triangles(i * 3 + k) * 3
                If mode = ShadingMode.Flat Then
                    Gl.glNormal3d(n(0), n(1), n(2))
                Else
                    Dim offset As Integer = (i * 3 + k) * 3
                    Gl.glNormal3d(normals(offset), normals(offset + 1), normals(offset + 2))
                End If
                Gl.glVertex3d(mesh.Vertices(index), mesh.Vertices(index + 1), mesh.Vertices(index + 2))
            Next
            Gl.glEnd()
        Next
    End Sub
    Private Sub Render(ByVal picking As Boolean)
        Gl.Log("wglMakeCurrent render", Gl.wglMakeCurrent(dc, rc))
        Gl.glDisable(&HBD0) : Gl.glDisable(&HBE2) : Gl.glDisable(&HB50)
        Gl.glClearColor(1, 1, 1, 1)
        If picking Then Gl.glClearColor(0, 0, 0, 1)
        Gl.glClear(&H4100)
        If Not picking Then Background()
        Projection()
        Gl.glEnable(&HB71)
        If Not picking And mode <> ShadingMode.Wireframe Then
            ' Light is in eye space, independent of the model rotation.
            Gl.glLoadIdentity()
            Gl.glLightfv(&H4000, &H1203, New Single() {-0.4F, 0.6F, 1, 0})
            Gl.glLightfv(&H4000, &H1201, New Single() {0.75F, 0.75F, 0.75F, 1})
            Gl.glLightModelfv(&HB53, New Single() {0.25F, 0.25F, 0.25F, 1})
            Projection()
            Gl.glEnable(&HB50) : Gl.glEnable(&H4000) : Gl.glEnable(&HBA1)
            Gl.glEnable(&HB57) : Gl.glColorMaterial(&H408, &H1602)
        End If
        ColorGL(PartColor)
        If mode = ShadingMode.Flat Then
            Gl.glShadeModel(&H1D00)
        Else
            Gl.glShadeModel(&H1D01)
        End If
        If mode = ShadingMode.ShadedWithEdges And Not picking Then
            Gl.glEnable(&H8037) : Gl.glPolygonOffset(1, 1)
        End If
        If Pipes And Not picking Then
            DrawPipes()
        Else
            If mode = ShadingMode.Wireframe And Not picking Then
                DrawEdges()
            Else
                DrawMesh(picking, False)
            End If
        End If
        Gl.glDisable(&H8037)
        If mode = ShadingMode.ShadedWithEdges And Not picking Then
            Gl.glDisable(&HB50) : ColorGL(Color.Black) : DrawEdges()
        End If
    End Sub
    Private Sub DrawEdges()
        Gl.glBegin(1)
        Dim i As Integer
        For i = 0 To edges.Length - 1
            Dim p As Integer = edges(i) * 3
            Gl.glVertex3d(mesh.Vertices(p), mesh.Vertices(p + 1), mesh.Vertices(p + 2))
        Next
        Gl.glEnd()
    End Sub
    Private Sub DrawPipes()
        Dim i As Integer, k As Integer, j As Integer
        For i = 0 To edges.Length - 1 Step 2
            Dim a As Integer = edges(i) * 3
            Dim b As Integer = edges(i + 1) * 3
            Dim ring() As Double = ViewMath.PipeRing(New Double() {mesh.Vertices(a), mesh.Vertices(a + 1), mesh.Vertices(a + 2)}, New Double() {mesh.Vertices(b), mesh.Vertices(b + 1), mesh.Vertices(b + 2)}, 2 / fitBox(3), 12)
            Gl.glBegin(8)
            For j = 0 To 12
                For k = 0 To 1
                    Dim p As Integer = (j Mod 12) * 6 + k * 3
                    Dim center As Integer = a
                    If k = 1 Then center = b
                    Dim n() As Double = ViewMath.Unit(New Double() {ring(p) - mesh.Vertices(center), ring(p + 1) - mesh.Vertices(center + 1), ring(p + 2) - mesh.Vertices(center + 2)})
                    Gl.glNormal3d(n(0), n(1), n(2))
                    Gl.glVertex3d(ring(p), ring(p + 1), ring(p + 2))
                Next
            Next
            Gl.glEnd()
        Next
    End Sub
    Protected Overrides Sub OnPaint(ByVal e As PaintEventArgs)
        If Width < 1 Or Height < 1 Then Return
        If rc = IntPtr.Zero Then
            e.Graphics.Clear(Color.White)
            Dim m() As Double = ViewMath.Matrix(rotation), i As Integer, k As Integer
            For i = 0 To edges.Length - 1 Step 2
                Dim points(1) As PointF
                For k = 0 To 1
                    Dim p As Integer = edges(i + k) * 3
                    Dim v() As Double = ViewMath.Transform(m, mesh.Vertices(p) - fitBox(0), mesh.Vertices(p + 1) - fitBox(1), mesh.Vertices(p + 2) - fitBox(2))
                    points(k) = New PointF(CSng(Width / 2 + panX + v(0) * fitBox(3)), CSng(Height / 2 - panY - v(1) * fitBox(3)))
                Next
                e.Graphics.DrawLine(Pens.Black, points(0), points(1))
            Next
        Else
            Render(False) : Gl.Log("SwapBuffers", Gl.SwapBuffers(dc))
        End If
    End Sub
    Public Function Pick(ByVal x As Integer, ByVal y As Integer) As Integer Implements IPartView.Pick
        If rc = IntPtr.Zero Or x < 0 Or y < 0 Or x >= Width Or y >= Height Then Return -1
        Render(True)
        Dim pixel(3) As Byte
        Gl.glReadBuffer(&H405) : Gl.glPixelStorei(&HD05, 1)
        Gl.glReadPixels(x, Height - 1 - y, 1, 1, &H1907, &H1401, pixel)
        Invalidate()
        Return CInt(pixel(0)) + CInt(pixel(1)) * 256 + CInt(pixel(2)) * 65536 - 1
    End Function
    Public Function Snapshot() As Bitmap Implements IPartView.Snapshot
        Dim result As New Bitmap(Math.Max(1, Width), Math.Max(1, Height))
        If rc = IntPtr.Zero Then
            DrawToBitmap(result, ClientRectangle)
        Else
            Render(False)
            Dim bytes(Width * Height * 3 - 1) As Byte
            Gl.glReadBuffer(&H405) : Gl.glPixelStorei(&HD05, 1)
            Gl.glReadPixels(0, 0, Width, Height, &H1907, &H1401, bytes)
            Dim x As Integer, y As Integer
            For y = 0 To Height - 1
                For x = 0 To Width - 1
                    Dim p As Integer = (y * Width + x) * 3
                    result.SetPixel(x, Height - 1 - y, Color.FromArgb(bytes(p), bytes(p + 1), bytes(p + 2)))
                Next
            Next
        End If
        Return result
    End Function
    Protected Overrides Sub OnMouseDown(ByVal e As MouseEventArgs)
        Focus() : last = e.Location : downPoint = e.Location : dragged = False : Capture = True : RaiseEvent InputReceived()
        MyBase.OnMouseDown(e)
    End Sub
    Protected Overrides Sub OnMouseUp(ByVal e As MouseEventArgs)
        Capture = False
        If e.Button = MouseButtons.Left And Not dragged Then RaiseEvent FacePicked(Pick(e.X, e.Y))
        MyBase.OnMouseUp(e)
    End Sub
    Protected Overrides Sub OnMouseMove(ByVal e As MouseEventArgs)
        If Math.Abs(e.X - downPoint.X) + Math.Abs(e.Y - downPoint.Y) > 3 Then dragged = True
        If e.Button = MouseButtons.Left Then
            Dim size As Double = Math.Max(1, Math.Min(Width, Height))
            rotation = ViewMath.Multiply(ViewMath.Trackball((2 * last.X - Width) / size, (Height - 2 * last.Y) / size, (2 * e.X - Width) / size, (Height - 2 * e.Y) / size), rotation)
            Invalidate()
        ElseIf e.Button = MouseButtons.Right Then
            panX += e.X - last.X : panY -= e.Y - last.Y : Invalidate()
        End If
        If e.Location <> last Then RaiseEvent InputReceived()
        last = e.Location
        MyBase.OnMouseMove(e)
    End Sub
    Private Sub Zoom(ByVal factor As Double, ByVal x As Double, ByVal y As Double)
        Dim nextScale As Double = Math.Max(0.000001, Math.Min(1000000, fitBox(3) * factor))
        factor = nextScale / fitBox(3)
        panX = x - (x - panX) * factor : panY = y - (y - panY) * factor
        fitBox(3) = nextScale : Invalidate()
    End Sub
    Protected Overrides Sub OnMouseWheel(ByVal e As MouseEventArgs)
        Zoom(Math.Pow(1.1, e.Delta / 120.0), e.X - Width / 2, Height / 2 - e.Y)
        RaiseEvent InputReceived()
        MyBase.OnMouseWheel(e)
    End Sub
    Protected Overrides Sub OnDoubleClick(ByVal e As EventArgs)
        Fit() : MyBase.OnDoubleClick(e)
    End Sub
    Protected Overrides Function IsInputKey(ByVal keyData As Keys) As Boolean
        Return True
    End Function
    Protected Overrides Sub OnKeyDown(ByVal e As KeyEventArgs)
        RaiseEvent InputReceived()
        Select Case e.KeyCode
            Case Keys.F : Fit()
            Case Keys.Add, Keys.Oemplus : Zoom(1.1, 0, 0)
            Case Keys.Subtract, Keys.OemMinus : Zoom(1 / 1.1, 0, 0)
            Case Keys.Left : Orbit(-0.1)
            Case Keys.Right : Orbit(0.1)
            Case Keys.Up, Keys.Down
                Dim angle As Double = 0.05
                If e.KeyCode = Keys.Down Then angle = -angle
                rotation = ViewMath.Multiply(New Double() {Math.Sin(angle), 0, 0, Math.Cos(angle)}, rotation)
            Case Keys.D1 To Keys.D7
                Dim angle As Double = 0
                If e.KeyCode = Keys.D2 Then angle = Math.PI
                If e.KeyCode = Keys.D3 Then angle = -Math.PI / 2
                If e.KeyCode = Keys.D4 Then angle = Math.PI / 2
                rotation = New Double() {0, Math.Sin(angle / 2), 0, Math.Cos(angle / 2)}
                If e.KeyCode = Keys.D5 Then rotation = New Double() {Math.Sqrt(0.5), 0, 0, Math.Sqrt(0.5)}
                If e.KeyCode = Keys.D6 Then rotation = New Double() {-Math.Sqrt(0.5), 0, 0, Math.Sqrt(0.5)}
                If e.KeyCode = Keys.D7 Then rotation = ViewMath.Multiply(New Double() {0.279848, 0, 0, 0.960045}, New Double() {0, 0.382683, 0, 0.92388})
        End Select
        Invalidate() : MyBase.OnKeyDown(e)
    End Sub
End Class
