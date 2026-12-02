Imports System.IO
Imports System.Text
Imports System.Globalization
Public Class StlWriter
 Public Shared Sub Write(ByVal m As Mesh, ByVal path As String, ByVal title As String)
  Dim w As New BinaryWriter(File.Create(path))
  Try
   Dim header(79) As Byte, text() As Byte = Encoding.ASCII.GetBytes("SolidCraft XP STL " & title)
   Array.Copy(text,header,Math.Min(80,text.Length)) : w.Write(header)
   ' BinaryWriter's signed integer has the same little-endian representation.
   w.Write(m.Triangles.Length \ 3)
   Dim i,j,k As Integer
   For i = 0 To m.Triangles.Length - 1 Step 3
    Dim n() As Double = FacetNormal(m,i)
    For j = 0 To 2 : w.Write(CSng(n(j))) : Next
    For j = 0 To 2
     For k = 0 To 2 : w.Write(CSng(m.Vertices(3*m.Triangles(i+j)+k))) : Next
    Next
    w.Write(CShort(0))
   Next
  Finally
   w.Close()
  End Try
 End Sub
 Public Shared Function FacetNormal(ByVal m As Mesh, ByVal i As Integer) As Double()
  Dim a As Integer = m.Triangles(i)*3, b As Integer = m.Triangles(i+1)*3, c As Integer = m.Triangles(i+2)*3
  Dim ux As Double = m.Vertices(b)-m.Vertices(a), uy As Double = m.Vertices(b+1)-m.Vertices(a+1), uz As Double = m.Vertices(b+2)-m.Vertices(a+2)
  Dim vx As Double = m.Vertices(c)-m.Vertices(a), vy As Double = m.Vertices(c+1)-m.Vertices(a+1), vz As Double = m.Vertices(c+2)-m.Vertices(a+2)
  Dim n() As Double = {uy*vz-uz*vy,uz*vx-ux*vz,ux*vy-uy*vx}
  Dim length As Double = Math.Sqrt(n(0)^2+n(1)^2+n(2)^2), j As Integer
  If length > 0 Then
   For j = 0 To 2 : n(j) /= length : Next
  End If
  Return n
 End Function
End Class
Public Class VrmlWriter
 Public Shared Sub Write(ByVal m As Mesh, ByVal path As String, ByVal red As Double, ByVal green As Double, ByVal blue As Double)
  Dim w As New StreamWriter(path,False,Encoding.ASCII), i As Integer
  Try
   w.WriteLine("#VRML V2.0 utf8")
   w.WriteLine("# Best viewed with a VRML plug-in. Any VRML plug-in.")
   w.WriteLine("Viewpoint { description ""Front"" position 0 -100 50 }")
   w.WriteLine("NavigationInfo { type ""EXAMINE"" }")
   w.WriteLine("Shape { appearance Appearance { material Material { diffuseColor " & N(red) & " " & N(green) & " " & N(blue) & " } } geometry IndexedFaceSet { solid TRUE normalPerVertex FALSE coord Coordinate { point [")
   For i = 0 To m.Vertices.Length - 1 Step 3
    w.WriteLine(N(m.Vertices(i)) & " " & N(m.Vertices(i+1)) & " " & N(m.Vertices(i+2)) & ",")
   Next
   w.WriteLine("] } coordIndex [")
   For i = 0 To m.Triangles.Length - 1 Step 3
    w.WriteLine(m.Triangles(i).ToString(CultureInfo.InvariantCulture) & ", " & m.Triangles(i+1).ToString(CultureInfo.InvariantCulture) & ", " & m.Triangles(i+2).ToString(CultureInfo.InvariantCulture) & ", -1,")
   Next
   w.WriteLine("] normal Normal { vector [")
   For i = 0 To m.Triangles.Length - 1 Step 3
    Dim normal() As Double = StlWriter.FacetNormal(m,i)
    w.WriteLine(N(normal(0)) & " " & N(normal(1)) & " " & N(normal(2)) & ",")
   Next
   w.WriteLine("] } } }")
  Finally
   w.Close()
  End Try
 End Sub
 Private Shared Function N(ByVal value As Double) As String
  Return value.ToString("R",CultureInfo.InvariantCulture)
 End Function
End Class
