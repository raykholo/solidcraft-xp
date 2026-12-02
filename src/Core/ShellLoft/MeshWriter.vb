Option Strict On
Imports System
Imports System.Collections
Namespace SolidCraft.Core
' Same ring-band diagonal and inward hole winding as modMesh.bas.
Friend Class MeshWriter
 Private v As New ArrayList()
 Private f As New ArrayList()
 Private ids As New ArrayList()
 Public Function Ring(ByVal xy() As Double, ByVal z As Double) As Integer
  Dim start As Integer = v.Count \ 3
  Dim i As Integer
  For i = 0 To xy.Length - 1 Step 2
   v.Add(xy(i)) : v.Add(xy(i + 1)) : v.Add(z)
  Next
  Return start
 End Function
 Public Sub Tri(ByVal a As Integer, ByVal b As Integer, ByVal c As Integer, ByVal reverse As Boolean)
  f.Add(a)
  If reverse Then
   f.Add(c) : f.Add(b)
  Else
   f.Add(b) : f.Add(c)
  End If
  ids.Add(0)
 End Sub
 Public Sub Band(ByVal a As Integer, ByVal b As Integer, ByVal n As Integer, ByVal reverse As Boolean)
  Dim i, j As Integer
  For i = 0 To n - 1
   j = (i + 1) Mod n
   Tri(a + i, a + j, b + j, reverse)
   Tri(a + i, b + j, b + i, reverse)
  Next
 End Sub
 Public Sub Cap(ByVal a As Integer, ByVal n As Integer, ByVal x As Double, ByVal y As Double, ByVal z As Double, ByVal reverse As Boolean)
  Dim c As Integer = v.Count \ 3
  v.Add(x) : v.Add(y) : v.Add(z)
  Dim i As Integer
  For i = 0 To n - 1
   Tri(c, a + i, a + (i + 1) Mod n, reverse)
  Next
 End Sub
 Public Function Finish() As Mesh
  Dim m As New Mesh()
  m.Vertices = DirectCast(v.ToArray(GetType(Double)), Double())
  m.Triangles = DirectCast(f.ToArray(GetType(Integer)), Integer())
  m.FaceIds = DirectCast(ids.ToArray(GetType(Integer)), Integer())
  Return m
 End Function
End Class
End Namespace
