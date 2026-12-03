Public Class DxfWriter
 Public Shared Sub Write(ByVal p As Part, ByVal baseFeature As Integer, ByVal path As String)
  If Not modSheetMetal.WriteFlatPattern(p,baseFeature,path) Then Throw New System.IO.IOException("Cannot write flat pattern.")
 End Sub
End Class
