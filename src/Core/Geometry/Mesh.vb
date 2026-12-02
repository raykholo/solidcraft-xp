Imports System.Collections
Imports System.Globalization
Public Class Mesh
 Public Vertices() As Double = New Double() {}
 Public Triangles() As Integer = New Integer() {}
 Public FaceIds() As Integer = New Integer() {}
End Class
Public Class BuildResult
 Public Mesh As New Mesh
 ' Keys are 1-based feature numbers.
 Public Errors As New Hashtable
End Class
Public Class Builder
 Public Shared Function Build(ByVal p As Part) As BuildResult
  Dim result As New BuildResult, d As New KernelPart, i As Integer
  d = ToKernel(p)
  Dim additions As New ArrayList
  For i = 1 To p.Count
   Dim feature As Feature = CType(p.Features(i - 1), Feature)
   If Not feature.Suppressed AndAlso (feature.Kind = 30 Or feature.Kind = 31) Then
    Try
     Dim built As Mesh = SolidCraft.Core.ShellLoftBuilder.Build(p, i)
     Dim face As Integer
     For face = 0 To built.FaceIds.Length - 1
      built.FaceIds(face) = i
     Next
     additions.Add(built)
     If feature.Kind = 30 And feature.Ref >= 1 And feature.Ref <= d.Count Then
      d.Features(feature.Ref).Suppressed = True
      Dim related As Integer
      For related = feature.Ref + 1 To d.Count
       If d.Features(related).Ref = feature.Ref Or d.Features(related).Ref = i Then d.Features(related).Suppressed = True
      Next
     End If
    Catch ex As ArgumentException
     result.Errors(i) = ex.Message
    End Try
    d.Features(i).Suppressed = True
   End If
  Next
  SyncLock GetType(Builder)
   For i = 1 To d.Count
    If Not d.Features(i).Suppressed Then
     If Not RefOk(d, i) Then result.Errors(i) = "Invalid feature reference or dimensions."
    End If
   Next
   Dim t() As TTri = Nothing, err As String = "", n As Integer
   n = MeshDesign(d, t, 64, err)
   If err <> "" Then result.Errors(0) = err
   Dim verts As New ArrayList, inds As New ArrayList, ids As New ArrayList, lookup As New Hashtable
   For i = 0 To n - 1
    Dim tri As TTri = t(i)
    AddVertex(verts, inds, lookup, tri.X1, tri.Y1, tri.Z1)
    AddVertex(verts, inds, lookup, tri.X2, tri.Y2, tri.Z2)
    AddVertex(verts, inds, lookup, tri.X3, tri.Y3, tri.Z3)
    ids.Add(tri.Body)
   Next
   result.Mesh.Vertices = CType(verts.ToArray(GetType(Double)), Double())
   result.Mesh.Triangles = CType(inds.ToArray(GetType(Integer)), Integer())
   result.Mesh.FaceIds = CType(ids.ToArray(GetType(Integer)), Integer())
  End SyncLock
  Dim addition As Mesh
  For Each addition In additions
   Dim offset As Integer = result.Mesh.Vertices.Length \ 3
   Dim vertexCount As Integer = result.Mesh.Vertices.Length
   Dim indexCount As Integer = result.Mesh.Triangles.Length
   Dim faceCount As Integer = result.Mesh.FaceIds.Length
   ReDim Preserve result.Mesh.Vertices(vertexCount + addition.Vertices.Length - 1)
   ReDim Preserve result.Mesh.Triangles(indexCount + addition.Triangles.Length - 1)
   ReDim Preserve result.Mesh.FaceIds(faceCount + addition.FaceIds.Length - 1)
   Array.Copy(addition.Vertices, 0, result.Mesh.Vertices, vertexCount, addition.Vertices.Length)
   For i = 0 To addition.Triangles.Length - 1
    result.Mesh.Triangles(indexCount + i) = addition.Triangles(i) + offset
   Next
   Array.Copy(addition.FaceIds, 0, result.Mesh.FaceIds, faceCount, addition.FaceIds.Length)
  Next
  Return result
 End Function
 Friend Shared Function ToKernel(ByVal p As Part) As KernelPart
  Dim d As New KernelPart, i As Integer
  If p.Count > 64 Then Throw New ArgumentException("At most 64 features.")
  d.Count = p.Count
  For i = 1 To p.Count
   Dim f As Feature = CType(p.Features(i - 1), Feature)
   With d.Features(i)
    .Kind = f.Kind : .Name = f.Name : .Ref = f.Ref : .Suppressed = f.Suppressed
    .X = f.X : .Y = f.Y : .Z = f.Z : .P1 = f.P1 : .P2 = f.P2 : .P3 = f.P3
    .R1 = f.R1 : .R2 = f.R2 : .R3 = f.R3 : .Info = f.Info
   End With
  Next
  Return d
 End Function
 Private Shared Sub AddVertex(ByVal v As ArrayList, ByVal indices As ArrayList, ByVal table As Hashtable, ByVal x As Double, ByVal y As Double, ByVal z As Double)
  Dim key As String = Math.Round(x, 9).ToString("R", CultureInfo.InvariantCulture) & "," & Math.Round(y, 9).ToString("R", CultureInfo.InvariantCulture) & "," & Math.Round(z, 9).ToString("R", CultureInfo.InvariantCulture)
  If Not table.ContainsKey(key) Then
   table(key) = v.Count \ 3
   v.Add(x) : v.Add(y) : v.Add(z)
  End If
  indices.Add(table(key))
 End Sub
End Class
Public Class MeshCheck
 Public Shared Function Volume(ByVal m As Mesh) As Double
  Dim i, a, b, c As Integer, v As Double
  For i = 0 To m.Triangles.Length - 1 Step 3
   a = 3 * m.Triangles(i) : b = 3 * m.Triangles(i + 1) : c = 3 * m.Triangles(i + 2)
   v += m.Vertices(a) * (m.Vertices(b+1)*m.Vertices(c+2)-m.Vertices(b+2)*m.Vertices(c+1)) - m.Vertices(a+1)*(m.Vertices(b)*m.Vertices(c+2)-m.Vertices(b+2)*m.Vertices(c)) + m.Vertices(a+2)*(m.Vertices(b)*m.Vertices(c+1)-m.Vertices(b+1)*m.Vertices(c))
  Next
  Return v / 6
 End Function
 Private Shared Function Edges(ByVal m As Mesh, ByVal directed As Boolean) As Hashtable
  Dim h As New Hashtable, i,j,a,b As Integer, key As String
  For i = 0 To m.Triangles.Length - 1 Step 3
   For j = 0 To 2
    a = m.Triangles(i+j) : b = m.Triangles(i+(j+1) Mod 3)
    key = Math.Min(a,b).ToString() & ":" & Math.Max(a,b).ToString()
    If Not h.ContainsKey(key) Then h(key) = New Integer() {0,0}
    Dim counts() As Integer = CType(h(key), Integer())
    counts(0) += 1
    If a < b Then counts(1) += 1 Else counts(1) -= 1
   Next
  Next
  Return h
 End Function
 Public Shared Function OpenEdgeCount(ByVal m As Mesh) As Integer
  Dim count As Integer, edge() As Integer
  For Each edge In Edges(m, True).Values
   If edge(0) <> 2 Then count += 1
  Next
  Return count
 End Function
 Public Shared Function InsideOutFaceCount(ByVal m As Mesh) As Integer
  If Volume(m) < 0 Then Return m.Triangles.Length \ 3
  Dim count As Integer, edge() As Integer
  For Each edge In Edges(m, True).Values
   If edge(0) = 2 And edge(1) <> 0 Then count += 1
  Next
  Return count
 End Function
 Public Shared Function IsClosed(ByVal m As Mesh) As Boolean
  If m.Triangles.Length = 0 Then Return False
  Dim counts() As Integer
  For Each counts In Edges(m,True).Values
   If counts(0) <> 2 Or counts(1) <> 0 Then Return False
  Next
  Return True
 End Function
 Public Shared Function EulerCharacteristic(ByVal m As Mesh) As Integer
  Return m.Vertices.Length \ 3 - Edges(m,False).Count + m.Triangles.Length \ 3
 End Function
 Public Shared Function BoundingBox(ByVal m As Mesh) As Double()
  Dim bounds() As Double = {Double.PositiveInfinity,Double.PositiveInfinity,Double.PositiveInfinity,Double.NegativeInfinity,Double.NegativeInfinity,Double.NegativeInfinity}
  Dim i,j As Integer
  For i = 0 To m.Vertices.Length - 1 Step 3
   For j = 0 To 2
    bounds(j) = Math.Min(bounds(j),m.Vertices(i+j))
    bounds(j+3) = Math.Max(bounds(j+3),m.Vertices(i+j))
   Next
  Next
  Return bounds
 End Function
End Class
