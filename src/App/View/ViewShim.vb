' Merge: remove this file and bind to Core.Mesh and the shell's IPartView.
Public Class Mesh
    Public Vertices() As Double = New Double() {}
    Public Triangles() As Integer = New Integer() {}
    Public FaceIds() As Integer = New Integer() {}
End Class
Public Interface IPartView
    Sub SetMesh(ByVal value As Mesh)
    Sub SetShading(ByVal mode As ShadingMode)
    Sub Fit()
    Function Pick(ByVal x As Integer, ByVal y As Integer) As Integer
    Function Snapshot() As System.Drawing.Bitmap
End Interface
