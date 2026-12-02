Option Strict On
Imports System
Imports System.Drawing
Imports System.Drawing.Imaging
Imports System.Runtime.InteropServices
Imports System.Windows.Forms
Namespace SolidCraft.AppGags
' Per-pixel surface for the caliper. Speech is a separate ordinary owned form.
Public Class LayeredCalvin
 Inherits Form
 <StructLayout(LayoutKind.Sequential)> _
 Private Structure XY
  Public X As Integer
  Public Y As Integer
 End Structure
 <StructLayout(LayoutKind.Sequential)> _
 Private Structure WH
  Public Width As Integer
  Public Height As Integer
 End Structure
 <StructLayout(LayoutKind.Sequential, Pack:=1)> _
 Private Structure Blend
  Public Operation As Byte
  Public Flags As Byte
  Public Alpha As Byte
  Public Format As Byte
 End Structure
 <DllImport("user32.dll")> _
 Private Shared Function UpdateLayeredWindow(ByVal window As IntPtr, ByVal destinationDC As IntPtr, ByRef position As XY, ByRef size As WH, ByVal sourceDC As IntPtr, ByRef source As XY, ByVal key As Integer, ByRef blending As Blend, ByVal flags As Integer) As Boolean
 End Function
 <DllImport("user32.dll")> _
 Private Shared Function GetDC(ByVal window As IntPtr) As IntPtr
 End Function
 <DllImport("user32.dll")> _
 Private Shared Function ReleaseDC(ByVal window As IntPtr, ByVal dc As IntPtr) As Integer
 End Function
 <DllImport("gdi32.dll")> _
 Private Shared Function CreateCompatibleDC(ByVal dc As IntPtr) As IntPtr
 End Function
 <DllImport("gdi32.dll")> _
 Private Shared Function SelectObject(ByVal dc As IntPtr, ByVal item As IntPtr) As IntPtr
 End Function
 <DllImport("gdi32.dll")> _
 Private Shared Function DeleteObject(ByVal item As IntPtr) As Boolean
 End Function
 <DllImport("gdi32.dll")> _
 Private Shared Function DeleteDC(ByVal dc As IntPtr) As Boolean
 End Function
 Public Animation As String = "Idle"
 Private frame As Integer
 Private clock As New Timer()
 Public Sub New()
  FormBorderStyle = FormBorderStyle.None : TopMost = True : ShowInTaskbar = False : Size = New Size(96, 96)
  clock.Interval = 100 : AddHandler clock.Tick, AddressOf Tick
 End Sub
 Protected Overrides ReadOnly Property CreateParams() As CreateParams
  Get
   Dim p As CreateParams = MyBase.CreateParams
   p.ExStyle = p.ExStyle Or &H80000
   Return p
  End Get
 End Property
 Protected Overrides Sub OnShown(ByVal e As EventArgs)
  MyBase.OnShown(e) : clock.Start() : Render()
 End Sub
 Private Sub Tick(ByVal sender As Object, ByVal e As EventArgs)
  frame += 1 : Render()
 End Sub
 Private Sub Render()
  Dim bitmap As New Bitmap(96, 96, PixelFormat.Format32bppArgb)
  Dim g As Graphics = Graphics.FromImage(bitmap)
  Try
   g.SmoothingMode = Drawing2D.SmoothingMode.AntiAlias
   Dim jaw As Integer = 28
   If Animation = "Thinking" Then jaw += frame Mod 20
   If Animation = "GetAttention" Then jaw += (frame Mod 4) * 3
   If Animation = "Goodbye" Then
    Dim scale As Single = CSng(Math.Max(0.1, 1 - (frame Mod 12) / 12.0))
    g.TranslateTransform(48, 48) : g.ScaleTransform(scale, scale) : g.TranslateTransform(-48, -48) : jaw = 65
   End If
   g.FillRectangle(Brushes.Silver, 28, 10, 12, 72)
   g.FillRectangle(Brushes.Gray, 16, jaw, 52, 17)
   g.FillRectangle(Brushes.Silver, 28, 75, 40, 10)
   Dim i As Integer
   For i = 0 To 8
    g.DrawLine(Pens.DimGray, 29, 12 + i * 8, 36, 12 + i * 8)
   Next
   g.FillEllipse(Brushes.White, 18, jaw, 15, 15) : g.FillEllipse(Brushes.White, 38, jaw, 15, 15)
   If frame Mod 60 <> 0 Then
    g.FillEllipse(Brushes.Black, 23, jaw + 4, 5, 6) : g.FillEllipse(Brushes.Black, 43, jaw + 4, 5, 6)
   End If
   g.FillPolygon(Brushes.RoyalBlue, New Point() {New Point(18, 52), New Point(44, 64), New Point(44, 52), New Point(18, 64)})
  Finally
   g.Dispose()
  End Try
  Dim dc As IntPtr = GetDC(IntPtr.Zero)
  Dim memory As IntPtr = CreateCompatibleDC(dc)
  Dim surface As IntPtr = bitmap.GetHbitmap(Color.FromArgb(0))
  Dim old As IntPtr = SelectObject(memory, surface)
  Try
   Dim position As New XY() : position.X = Left : position.Y = Top
   Dim size As New WH() : size.Width = 96 : size.Height = 96
   Dim source As New XY()
   Dim blending As New Blend() : blending.Alpha = 255 : blending.Format = 1
   UpdateLayeredWindow(Handle, dc, position, size, memory, source, 0, blending, 2)
  Finally
   SelectObject(memory, old) : DeleteObject(surface) : DeleteDC(memory) : ReleaseDC(IntPtr.Zero, dc) : bitmap.Dispose()
  End Try
 End Sub
 Protected Overrides Sub Dispose(ByVal disposing As Boolean)
  If disposing Then clock.Dispose()
  MyBase.Dispose(disposing)
 End Sub
End Class
End Namespace
