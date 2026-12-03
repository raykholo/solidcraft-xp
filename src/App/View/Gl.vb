Option Explicit On
Option Strict On
Imports System
Imports System.Runtime.InteropServices
Public Class Gl
    <StructLayout(LayoutKind.Sequential, Pack:=4, Size:=40)> Public Structure PixelFormat
        Public Size As Short
        Public Version As Short
        Public Flags As Integer
        Public PixelType As Byte
        Public ColorBits As Byte
        Public RedBits As Byte
        Public RedShift As Byte
        Public GreenBits As Byte
        Public GreenShift As Byte
        Public BlueBits As Byte
        Public BlueShift As Byte
        Public AlphaBits As Byte
        Public AlphaShift As Byte
        Public AccumBits As Byte
        Public AccumRedBits As Byte
        Public AccumGreenBits As Byte
        Public AccumBlueBits As Byte
        Public AccumAlphaBits As Byte
        Public DepthBits As Byte
        Public StencilBits As Byte
        Public AuxBuffers As Byte
        Public LayerType As Byte
        Public Reserved As Byte
        Public LayerMask As Integer
        Public VisibleMask As Integer
        Public DamageMask As Integer
    End Structure
    <DllImport("opengl32.dll", ExactSpelling:=True, SetLastError:=True)> Public Shared Function wglCreateContext(ByVal dc As IntPtr) As IntPtr
    End Function
    <DllImport("opengl32.dll", ExactSpelling:=True, SetLastError:=True)> Public Shared Function wglMakeCurrent(ByVal dc As IntPtr, ByVal rc As IntPtr) As Boolean
    End Function
    <DllImport("opengl32.dll", ExactSpelling:=True, SetLastError:=True)> Public Shared Function wglDeleteContext(ByVal rc As IntPtr) As Boolean
    End Function
    Public Shared ReadOnly Property LogPath() As String
        Get
            Return System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SolidCraft XP\gl.log")
        End Get
    End Property
    ' Read from the remote worker without touching controls or waiting on the UI.
    Private Shared uiWork As Integer
    Public Shared Sub BeginUiWork()
        System.Threading.Interlocked.Increment(uiWork)
    End Sub
    Public Shared Sub EndUiWork()
        System.Threading.Interlocked.Decrement(uiWork)
    End Sub
    Public Shared ReadOnly Property UiBusy() As Boolean
        Get
            Return System.Threading.Interlocked.CompareExchange(uiWork, 0, 0) > 0
        End Get
    End Property
    Public Shared Sub Log(ByVal callName As String, ByVal result As Object)
        Dim errorCode As Integer = Marshal.GetLastWin32Error()
        If result Is Nothing Then result = "(null)"
        Try
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(LogPath))
            Dim writer As New System.IO.StreamWriter(LogPath, True)
            Try
                writer.WriteLine(DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss.fff") & " " & callName & " = " & result.ToString() & " LastError=" & errorCode.ToString())
            Finally
                writer.Close()
            End Try
        Catch ex As System.IO.IOException
        Catch ex As UnauthorizedAccessException
        End Try
    End Sub
    Public Shared Function ReadLog() As String
        If Not System.IO.File.Exists(LogPath) Then Return "No OpenGL diagnostic log yet."
        Dim reader As New System.IO.StreamReader(LogPath)
        Try
            Return reader.ReadToEnd()
        Finally
            reader.Close()
        End Try
    End Function
    <DllImport("opengl32.dll", ExactSpelling:=True)> Public Shared Function glGetString(ByVal name As Integer) As IntPtr
    End Function
    <DllImport("opengl32.dll", ExactSpelling:=True)> Public Shared Sub glBegin(ByVal mode As Integer)
    End Sub
    <DllImport("opengl32.dll", ExactSpelling:=True)> Public Shared Sub glEnd()
    End Sub
    <DllImport("opengl32.dll", ExactSpelling:=True)> Public Shared Sub glVertex3d(ByVal x As Double, ByVal y As Double, ByVal z As Double)
    End Sub
    <DllImport("opengl32.dll", ExactSpelling:=True)> Public Shared Sub glNormal3d(ByVal x As Double, ByVal y As Double, ByVal z As Double)
    End Sub
    <DllImport("opengl32.dll", ExactSpelling:=True)> Public Shared Sub glColor4d(ByVal r As Double, ByVal g As Double, ByVal b As Double, ByVal a As Double)
    End Sub
    <DllImport("opengl32.dll", ExactSpelling:=True)> Public Shared Sub glEnable(ByVal cap As Integer)
    End Sub
    <DllImport("opengl32.dll", ExactSpelling:=True)> Public Shared Sub glDisable(ByVal cap As Integer)
    End Sub
    <DllImport("opengl32.dll", ExactSpelling:=True)> Public Shared Sub glClear(ByVal mask As Integer)
    End Sub
    <DllImport("opengl32.dll", ExactSpelling:=True)> Public Shared Sub glClearColor(ByVal r As Single, ByVal g As Single, ByVal b As Single, ByVal a As Single)
    End Sub
    <DllImport("opengl32.dll", ExactSpelling:=True)> Public Shared Sub glViewport(ByVal x As Integer, ByVal y As Integer, ByVal w As Integer, ByVal h As Integer)
    End Sub
    <DllImport("opengl32.dll", ExactSpelling:=True)> Public Shared Sub glMatrixMode(ByVal mode As Integer)
    End Sub
    <DllImport("opengl32.dll", ExactSpelling:=True)> Public Shared Sub glLoadIdentity()
    End Sub
    <DllImport("opengl32.dll", ExactSpelling:=True)> Public Shared Sub glOrtho(ByVal l As Double, ByVal r As Double, ByVal b As Double, ByVal t As Double, ByVal n As Double, ByVal f As Double)
    End Sub
    <DllImport("opengl32.dll", ExactSpelling:=True)> Public Shared Sub glTranslated(ByVal x As Double, ByVal y As Double, ByVal z As Double)
    End Sub
    <DllImport("opengl32.dll", ExactSpelling:=True)> Public Shared Sub glScaled(ByVal x As Double, ByVal y As Double, ByVal z As Double)
    End Sub
    <DllImport("opengl32.dll", ExactSpelling:=True)> Public Shared Sub glMultMatrixd(<MarshalAs(UnmanagedType.LPArray)> ByVal m() As Double)
    End Sub
    <DllImport("opengl32.dll", ExactSpelling:=True)> Public Shared Sub glLightfv(light As Integer, name As Integer, <MarshalAs(UnmanagedType.LPArray)> ByVal value() As Single)
    End Sub
    <DllImport("opengl32.dll", ExactSpelling:=True)> Public Shared Sub glLightModelfv(name As Integer, <MarshalAs(UnmanagedType.LPArray)> ByVal value() As Single)
    End Sub
    <DllImport("opengl32.dll", ExactSpelling:=True)> Public Shared Sub glColorMaterial(ByVal face As Integer, ByVal mode As Integer)
    End Sub
    <DllImport("opengl32.dll", ExactSpelling:=True)> Public Shared Sub glShadeModel(ByVal mode As Integer)
    End Sub
    <DllImport("opengl32.dll", ExactSpelling:=True)> Public Shared Sub glPolygonOffset(ByVal factor As Single, ByVal units As Single)
    End Sub
    <DllImport("opengl32.dll", ExactSpelling:=True)> Public Shared Sub glReadBuffer(ByVal mode As Integer)
    End Sub
    <DllImport("opengl32.dll", ExactSpelling:=True)> Public Shared Sub glReadPixels(x As Integer, y As Integer, w As Integer, h As Integer, format As Integer, kind As Integer, <Out(), MarshalAs(UnmanagedType.LPArray)> ByVal data() As Byte)
    End Sub
    <DllImport("opengl32.dll", ExactSpelling:=True)> Public Shared Sub glPixelStorei(ByVal name As Integer, ByVal value As Integer)
    End Sub
    <DllImport("opengl32.dll", ExactSpelling:=True)> Public Shared Sub glBlendFunc(ByVal source As Integer, ByVal destination As Integer)
    End Sub
    <DllImport("gdi32.dll", ExactSpelling:=True, SetLastError:=True)> Public Shared Function DescribePixelFormat(ByVal dc As IntPtr, ByVal index As Integer, ByVal size As Integer, ByRef p As PixelFormat) As Integer
    End Function
    <DllImport("gdi32.dll", ExactSpelling:=True, SetLastError:=True)> Public Shared Function ChoosePixelFormat(ByVal dc As IntPtr, ByRef p As PixelFormat) As Integer
    End Function
    <DllImport("gdi32.dll", ExactSpelling:=True, SetLastError:=True)> Public Shared Function SetPixelFormat(ByVal dc As IntPtr, ByVal index As Integer, ByRef p As PixelFormat) As Boolean
    End Function
    <DllImport("gdi32.dll", ExactSpelling:=True, SetLastError:=True)> Public Shared Function SwapBuffers(ByVal dc As IntPtr) As Boolean
    End Function
    <DllImport("user32.dll", ExactSpelling:=True, SetLastError:=True)> Public Shared Function GetDC(ByVal window As IntPtr) As IntPtr
    End Function
    <DllImport("user32.dll", ExactSpelling:=True, SetLastError:=True)> Public Shared Function ReleaseDC(ByVal window As IntPtr, ByVal dc As IntPtr) As Integer
    End Function
End Class
