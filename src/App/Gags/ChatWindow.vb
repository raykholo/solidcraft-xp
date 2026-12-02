Option Strict On
Imports System
Imports System.Drawing
Imports System.Windows.Forms
Imports SolidCraft.Core
Namespace SolidCraft.AppGags
Public Class ChatWindow
 Inherits GagDialog
 Private state As MessengerState
 Private contact As Integer
 Private input As New TextBox()
 Private nudge As New Button()
 Private main As Form
 Public Sub New(ByVal messenger As MessengerState, ByVal index As Integer, ByVal mainWindow As Form)
  MyBase.New(messenger.Contacts(index), "")
  state = messenger : contact = index : main = mainWindow
  input.SetBounds(20, 240, 460, 24) : Controls.Add(input) : ActiveControl = input
  nudge.Text = "Nudge" : nudge.SetBounds(20, 290, 80, 28) : Controls.Add(nudge)
  NextButton.Text = "Send"
  AddHandler NextButton.Click, AddressOf Send
  AddHandler nudge.Click, AddressOf Shake
 End Sub
 Protected Overrides Sub OnShown(ByVal e As EventArgs)
  MyBase.OnShown(e) : ActiveControl = input : input.Focus()
 End Sub
 Private Sub Send(ByVal sender As Object, ByVal e As EventArgs)
  Body.Text &= Environment.NewLine & "You: " & input.Text & Environment.NewLine & state.Reply(contact)
  input.Clear()
 End Sub
 Private Sub Shake(ByVal sender As Object, ByVal e As EventArgs)
  If main Is Nothing Then main = Me
  Dim animation As New NudgeAnimation(main)
 End Sub
End Class
End Namespace
