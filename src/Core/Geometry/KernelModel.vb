' Value records retain VB6 copy semantics inside the translated kernel.
Public Structure KernelFeature
 Public Kind, Ref As Integer
 Public Name, Info As String
 Public X, Y, Z, P1, P2, P3, R1, R2, R3 As Double
 Public Suppressed As Boolean
End Structure
Public Class KernelPart
 Public Count As Integer
 Public Features(64) As KernelFeature
End Class
Module KernelModel
 Public Const MAX_FEATURES As Integer = 64
 Public Const FK_SKETCH_RECT As Integer = 1
 Public Const FK_SKETCH_CIRCLE As Integer = 2
 Public Const FK_EXTRUDE As Integer = 3
 Public Const FK_REVOLVE As Integer = 4
 Public Const FK_HOLE As Integer = 5
 Public Const FK_FILLET As Integer = 6
 Public Const FK_CHAMFER As Integer = 7
 Public Const FK_FOREIGN As Integer = 9
 Public Function IsSketch(ByVal k As Integer) As Boolean
 Return k = 1 Or k = 2
 End Function
 Public Function FeatureName(ByVal p As KernelPart, ByVal i As Integer) As String
 Return p.Features(i).Name
 End Function
Public Function IsEdgeFinish(ByVal k As Integer) As Boolean
Return k = 6 Or k = 7
End Function
End Module
