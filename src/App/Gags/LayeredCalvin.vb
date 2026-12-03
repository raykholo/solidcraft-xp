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
 <DllImport("gdi32.dll")> _
 Private Shared Function BitBlt(ByVal destination As IntPtr, ByVal x As Integer, ByVal y As Integer, ByVal width As Integer, ByVal height As Integer, ByVal source As IntPtr, ByVal sourceX As Integer, ByVal sourceY As Integer, ByVal operation As Integer) As Boolean
 End Function
 Private printedSurface As IntPtr = IntPtr.Zero
 ' PrintWindow sends WM_PRINT. Copy the exact UpdateLayeredWindow bitmap,
 ' including alpha, rather than asking WinForms to paint an opaque background.
 Protected Overrides Sub WndProc(ByRef message As Message)
  If message.Msg = &H317 AndAlso Not printedSurface.Equals(IntPtr.Zero) Then
   Dim memory As IntPtr = CreateCompatibleDC(message.WParam)
   Dim old As IntPtr = SelectObject(memory, printedSurface)
   Try
    If Not BitBlt(message.WParam, 0, 0, 96, 96, memory, 0, 0, &HCC0020) Then Throw New System.ComponentModel.Win32Exception()
   Finally
    SelectObject(memory, old) : DeleteDC(memory)
   End Try
   message.Result = New IntPtr(1)
   Return
  End If
  MyBase.WndProc(message)
 End Sub
 Public Animation As String = "Idle"
 Private frame As Integer
 Private clock As New Timer()
 Public Sub New()
  StartPosition = FormStartPosition.Manual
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
   Dim steel As New Drawing2D.LinearGradientBrush(New Rectangle(12, 8, 72, 80), Color.WhiteSmoke, Color.SlateGray, 30.0F)
   Dim edge As New Pen(Color.FromArgb(55, 65, 78), 1.5F)
   Dim beam As New Drawing2D.GraphicsPath()
   beam.AddPolygon(New Point() {New Point(26, 8), New Point(39, 8), New Point(39, 72), New Point(72, 72), New Point(72, 81), New Point(26, 81)})
   g.FillPath(steel, beam) : g.DrawPath(edge, beam)
   g.FillRectangle(steel, 29, 81, 5, 12) : g.DrawRectangle(edge, 29, 81, 5, 12)
   Dim i As Integer
   Dim engraving As New Font("Tahoma", 5)
   For i = 0 To 12
    Dim tick As Integer = 4
    If i Mod 3 = 0 Then tick = 8
    g.DrawLine(Pens.DimGray, 28, 11 + i * 4, 28 + tick, 11 + i * 4)
    If i Mod 3 = 0 Then g.DrawString(CStr(i \ 3), engraving, Brushes.DimGray, 39, 8 + i * 4)
   Next
   Dim slider As New Drawing2D.GraphicsPath()
   slider.AddPolygon(New Point() {New Point(16, jaw - 6), New Point(50, jaw - 6), New Point(50, jaw + 14), New Point(72, jaw + 14), New Point(72, jaw + 23), New Point(16, jaw + 23)})
   g.FillPath(steel, slider) : g.DrawPath(edge, slider)
   g.DrawLine(Pens.WhiteSmoke, 20, jaw + 19, 68, jaw + 19)
   For i = 0 To 1
    Dim x As Integer = 17 + i * 19
    g.FillEllipse(Brushes.White, x, jaw - 10, 18, 21) : g.DrawEllipse(edge, x, jaw - 10, 18, 21)
    g.FillEllipse(Brushes.MidnightBlue, x + 7, jaw - 3, 8, 11)
    g.FillEllipse(Brushes.White, x + 8, jaw - 2, 3, 4)
    g.DrawArc(edge, x, jaw - 16, 17, 9, 205, 125)
   Next
   g.FillPolygon(Brushes.RoyalBlue, New Point() {New Point(18, jaw + 25), New Point(32, jaw + 30), New Point(46, jaw + 25), New Point(46, jaw + 38), New Point(32, jaw + 32), New Point(18, jaw + 38)})
   g.FillEllipse(Brushes.DodgerBlue, 28, jaw + 27, 8, 8)
   beam.Dispose() : slider.Dispose() : steel.Dispose() : edge.Dispose() : engraving.Dispose()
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
   If Not printedSurface.Equals(IntPtr.Zero) Then DeleteObject(printedSurface)
   printedSurface = surface
  Finally
   SelectObject(memory, old)
   If Not surface.Equals(printedSurface) Then DeleteObject(surface)
   DeleteDC(memory) : ReleaseDC(IntPtr.Zero, dc) : bitmap.Dispose()
  End Try
 End Sub
 Protected Overrides Sub Dispose(ByVal disposing As Boolean)
  If disposing Then clock.Dispose()
  If Not printedSurface.Equals(IntPtr.Zero) Then
   DeleteObject(printedSurface) : printedSurface = IntPtr.Zero
  End If
  MyBase.Dispose(disposing)
 End Sub
End Class
End Namespace
