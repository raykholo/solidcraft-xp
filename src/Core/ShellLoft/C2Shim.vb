Option Strict On
Imports System
Imports System.Collections
Namespace SolidCraft.Core
Public Class Feature
 Public Kind, Ref As Integer
 Public Name As String = ""
 Public X, Y, Z, P1, P2, P3, R1, R2, R3 As Double
 Public Suppressed As Boolean
 Public Info As String = ""
 Public Extra As New Hashtable()
End Class
Public Class Part
 Public Features As New ArrayList()
End Class
Public Class Mesh
 Public Vertices() As Double
 Public Triangles() As Integer
 Public FaceIds() As Integer
End Class
End Namespace
