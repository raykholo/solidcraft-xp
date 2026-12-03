Imports System
Imports System.Windows.Forms
Imports System.Runtime.InteropServices

' A pixel format can only be set once per window, even when context creation fails.
Public Class GlProbe
    Inherits NativeWindow
    Private Shared tested As Boolean
    Private Shared chosen As Integer
    Private Shared chosenFlags As Integer

    Private Sub New()
        Dim p As New CreateParams()
        p.Width = 1 : p.Height = 1
        p.Style = Integer.MinValue ' WS_POPUP, without WS_VISIBLE
        p.ClassStyle = &H20 ' CS_OWNDC
        CreateHandle(p)
    End Sub

    Public Shared Function SelectedFormat() As Integer
        SyncLock GetType(GlProbe)
            If Not tested Then
                tested = True
                Dim started As DateTime = DateTime.UtcNow
                Gl.Log("Probe begin", "once per process")
                Try
                    ProbeFormats()
                Catch ex As Exception
                    Gl.Log("Probe exception", ex.ToString())
                End Try
                Gl.Log("Probe elapsed ms", DateTime.UtcNow.Subtract(started).TotalMilliseconds)
                Gl.Log("Probe cached format", chosen.ToString() & " flags=0x" & chosenFlags.ToString("X"))
            End If
            Return chosen
        End SyncLock
    End Function

    Private Shared Sub ProbeFormats()
        Dim window As New GlProbe()
        Dim dc As IntPtr = IntPtr.Zero
        Dim p As New Gl.PixelFormat()
        Dim size As Integer = Marshal.SizeOf(p)
        Dim count As Integer
        Dim candidates As System.Collections.ArrayList
        Try
            dc = Gl.GetDC(window.Handle)
            Gl.Log("Probe enumeration GetDC", dc)
            If dc = IntPtr.Zero Then Return
            count = Gl.DescribePixelFormat(dc, 1, size, p)
            Gl.Log("Probe format count", count)
            candidates = New System.Collections.ArrayList()
            Dim tiers() As System.Collections.ArrayList = New System.Collections.ArrayList() {New System.Collections.ArrayList(), New System.Collections.ArrayList(), New System.Collections.ArrayList()}
            Dim tier As Integer, index As Integer
            ' Describe each format once, preserving ICD / accelerated / software order.
            For index = 1 To count
                If Gl.DescribePixelFormat(dc, index, size, p) > 0 Then
                    Dim rank As Integer = 0
                    If (p.Flags And &H1000) <> 0 Then
                        rank = 1
                    ElseIf (p.Flags And &H40) <> 0 Then
                        rank = 2
                    End If
                    If (p.Flags And &H25) = &H25 And p.PixelType = 0 And p.ColorBits >= 16 And p.DepthBits >= 16 And p.LayerType = 0 Then tiers(rank).Add(index)
                End If
            Next
            For tier = 0 To 2
                candidates.AddRange(tiers(tier))
            Next
        Finally
            If dc <> IntPtr.Zero Then Gl.Log("Probe enumeration ReleaseDC", Gl.ReleaseDC(window.Handle, dc))
            window.DestroyHandle()
        End Try
        Dim candidate As Object
        For Each candidate In candidates
            Try
                If TryFormat(CInt(candidate)) Then Return
            Catch ex As Exception
                Gl.Log("Probe candidate exception", ex.ToString())
            End Try
        Next
    End Sub

    Private Shared Function TryFormat(ByVal index As Integer) As Boolean
        Dim started As DateTime = DateTime.UtcNow
        Gl.Log("Probe trying pixel format", index)
        Dim window As New GlProbe()
        Dim dc As IntPtr = IntPtr.Zero
        Dim rc As IntPtr = IntPtr.Zero
        Try
            dc = Gl.GetDC(window.Handle)
            Gl.Log("Probe GetDC", dc)
            If dc = IntPtr.Zero Then Return False
            Dim p As New Gl.PixelFormat()
            If Gl.DescribePixelFormat(dc, index, Marshal.SizeOf(p), p) = 0 Then Return False
            Gl.Log("Probe flags", "0x" & p.Flags.ToString("X"))
            Dim ok As Boolean = Gl.SetPixelFormat(dc, index, p)
            Gl.Log("Probe SetPixelFormat", ok)
            If Not ok Then Return False
            rc = Gl.wglCreateContext(dc)
            Gl.Log("Probe wglCreateContext", rc)
            If rc = IntPtr.Zero Then Return False
            ok = Gl.wglMakeCurrent(dc, rc)
            Gl.Log("Probe wglMakeCurrent", ok)
            If Not ok Then Return False
            Dim renderer As String = Marshal.PtrToStringAnsi(Gl.glGetString(&H1F01))
            Gl.Log("Probe GL_RENDERER", renderer)
            If renderer Is Nothing Then Return False
            chosen = index : chosenFlags = p.Flags
            Return True
        Finally
            If rc <> IntPtr.Zero Then
                Gl.Log("Probe release current", Gl.wglMakeCurrent(IntPtr.Zero, IntPtr.Zero))
                Gl.Log("Probe delete context", Gl.wglDeleteContext(rc))
            End If
            If dc <> IntPtr.Zero Then Gl.Log("Probe ReleaseDC", Gl.ReleaseDC(window.Handle, dc))
            window.DestroyHandle()
            Gl.Log("Probe candidate elapsed ms", DateTime.UtcNow.Subtract(started).TotalMilliseconds)
        End Try
    End Function
End Class
