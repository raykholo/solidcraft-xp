Public Interface IPartView
    Sub SetMesh(ByVal value As Mesh)
    Sub SetShading(ByVal mode As ShadingMode)
    Sub Fit()
    Function Pick(ByVal x As Integer, ByVal y As Integer) As Integer
    Function Snapshot() As System.Drawing.Bitmap
End Interface
