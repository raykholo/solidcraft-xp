Imports System
Imports System.IO
Imports System.Reflection
Imports System.Globalization
Imports SolidCraft.Core
<AttributeUsage(AttributeTargets.Method)> Public Class TestAttribute
 Inherits Attribute
End Class
Module Tests
 Private Sub Assert(ByVal value As Boolean, ByVal message As String)
  If Not value Then Throw New Exception(message)
 End Sub
 Private Sub Near(ByVal actual As Double, ByVal expected As Double)
  Assert(Math.Abs(actual-expected) <= Math.Max(1,Math.Abs(expected))*0.000001,actual.ToString("R") & " <> " & expected.ToString("R"))
 End Sub
 Public Function F(ByVal kind As Integer, ByVal reference As Integer, ByVal p1 As Double, ByVal p2 As Double) As Feature
  Dim feature As New Feature
  feature.Kind = kind : feature.Ref = reference : feature.P1 = p1 : feature.P2 = p2 : feature.Name = "Feature" & kind.ToString()
  Return feature
 End Function
 Private Function Box() As Part
  Dim p As New Part
  p.Features.Add(F(1,0,40,30)) : p.Features.Add(F(3,1,20,0))
  Return p
 End Function
 Private Function Check(ByVal p As Part) As Mesh
  Dim result As BuildResult = Builder.Build(p)
  Assert(result.Errors.Count = 0,"Rebuild errors")
  Assert(MeshCheck.IsClosed(result.Mesh),"Open mesh: " & p.Title)
  Return result.Mesh
 End Function
 <Test()> Public Sub CubeExports()
  Dim p As New Part
  p.Features.Add(F(1,0,10,10)) : p.Features.Add(F(3,1,10,0))
  Dim m As Mesh = Check(p)
  Near(MeshCheck.Volume(m),1000) : Assert(MeshCheck.EulerCharacteristic(m)=2,"Euler")
  Assert(m.Vertices.Length=24 And m.Triangles.Length=36,"Cube topology")
  StlWriter.Write(m,".lane/cube.stl","Cube") : VrmlWriter.Write(m,".lane/cube.wrl",0.4,0.6,0.7)
  Assert(New FileInfo(".lane/cube.stl").Length=684,"STL size")
  Dim r As New BinaryReader(File.OpenRead(".lane/cube.stl")), recovered As New Mesh, i,j As Integer
  r.ReadBytes(80) : Assert(r.ReadInt32()=12,"STL count")
  ReDim recovered.Vertices(107) : ReDim recovered.Triangles(35)
  For i = 0 To 11
   r.ReadBytes(12)
   For j = 0 To 8 : recovered.Vertices(i*9+j)=r.ReadSingle() : Next
   r.ReadInt16()
  Next
  r.Close()
  For i = 0 To 35 : recovered.Triangles(i)=i : Next
  Near(MeshCheck.Volume(recovered),1000)
 End Sub
 <Test()> Public Sub XPExamples()
  Dim p As Part = Box(), finish As Feature = F(6,2,2,0), m As Mesh
  p.Features.Add(finish) : m=Check(p)
  ' Polygonal bands: integrate each pair of rectangular rings using the
  ' exact frustum polynomial A + B*t + C*t^2, not the mesh triangles.
  Dim volume As Double = 40*30*18, k As Integer, za As Double = 18, ia As Double = 0
  For k = 1 To 16
   Dim angle As Double = k*Math.PI/32, zb As Double = 18+2*Math.Sin(angle), ib As Double = 2*(1-Math.Cos(angle)), delta As Double = ib-ia
   volume += (zb-za)*((40-2*ia)*(30-2*ia)-delta*(70-4*ia)+4*delta*delta/3)
   za=zb : ia=ib
  Next
  Near(MeshCheck.Volume(m),volume) : Assert(volume>24000-4*70+32/3 And volume<24000,"Fillet bounds")
  p=Box() : p.Features.RemoveAt(1) : p.Features.Add(F(4,1,360,0))
  CType(p.Features(0),Feature).X=5
  m=Check(p) : Near(MeshCheck.Volume(m),64*Math.Sin(2*Math.PI/64)/2*(45^2-5^2)*30)
  p=Box() : Dim hole As Feature=F(5,2,4,0)
  hole.X=8 : hole.Y=15 : hole.P3=3 : hole.R2=10 : p.Features.Add(hole)
  m=Check(p) : Near(MeshCheck.Volume(m),24000-3*64*Math.Sin(2*Math.PI/64)/2*4*20)
  p=Box() : finish=F(7,2,2,0) : finish.R1=14 : p.Features.Add(finish)
  m=Check(p) : Near(MeshCheck.Volume(m),24000-40*2^2/2)
  p=Tray() : m=Check(p)
  Near(MeshCheck.Volume(m),Expected("XP tray"))
  Near(MeshCheck.Volume(m),4800+264*(15+8*Math.Sin(Math.PI/16)*5/2))
  DxfWriter.Write(p,2,".lane/tray.dxf")
  Dim dxf As String=File.ReadAllText(".lane/tray.dxf")
  Assert(dxf.IndexOf("BEND")>=0 And dxf.IndexOf("OUTLINE")>=0 And dxf.IndexOf("EOF")>=0,"DXF layers")
  p.Features.Add(F(22,2,0,0)) : m=Check(p)
  Near(MeshCheck.Volume(m),4800+264*(15+Math.PI/2*(2+0.44)))
 End Sub
 Private Function Tray() As Part
  Dim p As New Part
  p.Features.Add(F(1,0,80,60)) : p.Features.Add(F(20,1,1,2)) : CType(p.Features(1),Feature).P3=0.44
  Dim i As Integer
  For i=0 To 3
   Dim edge As Feature=F(21,2,15,90)
   edge.X=i : edge.P3=1 : p.Features.Add(edge)
  Next
  Return p
 End Function
 <Test()> Public Sub LegacySamples()
  Dim path As String
  For Each path In Directory.GetFiles("tests/fixtures","*.sc*")
   Dim p As Part=SampleReader.Read(path), m As Mesh=Check(p)
   Near(MeshCheck.Volume(m),Expected(System.IO.Path.GetFileName(path)))
   If path.EndsWith("Mounting Plate.sc98") Then StlWriter.Write(m,".lane/mounting.stl",p.Title)
  Next
 End Sub
 Private Function Expected(ByVal name As String) As Double
  Dim line As String
  For Each line In File.ReadAllLines("tests/fixtures/volumes.txt")
   If line.StartsWith(name & " = ") Then Return Double.Parse(line.Substring(line.IndexOf("=")+1),CultureInfo.InvariantCulture)
  Next
  Throw New Exception("Missing volume " & name)
 End Function
 <Test()> Public Sub Profiles()
  Dim p As New Part, sketch As Feature=F(2,0,10,0)
  p.Features.Add(sketch) : p.Features.Add(F(3,1,12,0))
  Near(MeshCheck.Volume(Check(p)),64*Math.Sin(2*Math.PI/64)*100*12/2)
  p=Box() : sketch=CType(p.Features(0),Feature) : sketch.P3=5
  ' Four quarter circles, each with sixteen chords.
  Near(MeshCheck.Volume(Check(p)),(1200-100+32*25*Math.Sin(Math.PI/32))*20)
 End Sub
 <Test()> Public Sub SideFramesAndChecks()
  Dim p As Part=Box(), sketch As Feature=F(1,2,5,6)
  sketch.X=10 : sketch.Y=5 : sketch.R1=1 : p.Features.Add(sketch) : p.Features.Add(F(3,3,4,0))
  Dim m As Mesh=Check(p), bounds() As Double=MeshCheck.BoundingBox(m)
  Near(MeshCheck.Volume(m),24120) : Near(bounds(1),-4)
  Dim broken As New Mesh
  broken.Vertices=New Double() {0,0,0,1,0,0,0,1,0} : broken.Triangles=New Integer() {0,1,2}
  Assert(Not MeshCheck.IsClosed(broken),"Broken triangle accepted")
  p=Box() : CType(p.Features(1),Feature).Ref=9
  Assert(Builder.Build(p).Errors.ContainsKey(2),"Reference error missing")
 End Sub
 Public Function Main() As Integer
  Dim start As DateTime=DateTime.UtcNow, n As Integer=0, failures As Integer=0, method As MethodInfo
  For Each method In GetType(Tests).GetMethods(BindingFlags.Public Or BindingFlags.Static)
   If method.IsDefined(GetType(TestAttribute),False) Then
    n+=1
    Try
     method.Invoke(Nothing,Nothing)
    Catch ex As Exception
     failures+=1 : Console.WriteLine(method.Name & ": " & ex.ToString())
    End Try
   End If
  Next
  Console.WriteLine("Tests run: " & n.ToString() & ", Failures: " & failures.ToString() & ", Time: " & (DateTime.UtcNow-start).TotalSeconds.ToString("F3",CultureInfo.InvariantCulture) & " seconds")
  Return failures
 End Function
End Module
