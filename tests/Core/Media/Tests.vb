Imports System
Public Class MediaTests
    <Test()> Public Sub NavigationAndTiming()
        If MediaLogic.Move(0, 7, 3, -1, 0) <> 0 Then Throw New Exception("Left boundary")
        If MediaLogic.Move(2, 7, 3, 0, 1) <> 5 Then Throw New Exception("Down")
        If MediaLogic.Move(5, 7, 3, 0, 1) <> 6 Then Throw New Exception("Last row")
        If MediaLogic.Move(0, 0, 3, 1, 0) <> 0 Then Throw New Exception("Empty")
        If MediaLogic.Columns(100) <> 1 Or MediaLogic.Columns(1024) <> 3 Then Throw New Exception("Layout")
        If MediaLogic.Slide(9.999, 3) <> 0 Then Throw New Exception("Early slide")
        If MediaLogic.Slide(10, 3) <> 1 Then Throw New Exception("Ten seconds")
        If MediaLogic.Slide(30, 3) <> 0 Then Throw New Exception("Wrap")
        If MediaLogic.Slide(10, 0) <> 0 Then Throw New Exception("Empty show")
    End Sub
End Class
