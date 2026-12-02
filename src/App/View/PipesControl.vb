Option Explicit On
Option Strict On
Imports System
Imports System.Windows.Forms
' Shell calls NotifyInput for all application input, and sets IdleSeconds from settings.
Public Class PipesControl
    Inherits GlView
    Private WithEvents clock As New Timer()
    Private lastInput As DateTime = DateTime.UtcNow
    Public IdleSeconds As Integer = 300
    Public Event SaverChanged(ByVal active As Boolean)
    Public Sub New()
        clock.Interval = 40 : clock.Start()
    End Sub
    Public Sub NotifyInput()
        lastInput = DateTime.UtcNow
        If Pipes Then
            Pipes = False : RaiseEvent SaverChanged(False) : Invalidate()
        End If
    End Sub
    Private Sub GotInput() Handles Me.InputReceived
        NotifyInput()
    End Sub
    Private Sub Tick(ByVal sender As Object, ByVal e As EventArgs) Handles clock.Tick
        If Not Pipes And IdleSeconds > 0 And (DateTime.UtcNow - lastInput).TotalSeconds >= IdleSeconds Then
            Pipes = True : RaiseEvent SaverChanged(True)
        End If
        If Pipes Then Orbit(0.004)
    End Sub
    Protected Overrides Sub Dispose(ByVal disposing As Boolean)
        If disposing Then clock.Dispose()
        MyBase.Dispose(disposing)
    End Sub
End Class
