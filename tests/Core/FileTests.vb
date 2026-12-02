Imports System
Imports System.IO
Imports System.Globalization
Public Class FileTests
    Private Shared Function Scratch(ByVal name As String) As String
        Directory.CreateDirectory(".lane/filetests")
        Return ".lane/filetests/" & name
    End Function
    Private Shared Sub Check(ByVal value As Boolean, ByVal message As String)
        If Not value Then Throw New Exception(message)
    End Sub
    <Test()> Public Sub BrokenScanSmokeFixture()
        Dim p As Part = PartFile.Load("tests/fixtures/invalid/broken.scxp")
        Dim built As BuildResult = Builder.Build(p)
        Check(p.Title = "broken", "Broken scan fixture must open with its expected title")
        Check(built.Mesh.Triangles.Length > 0, "Broken scan fixture must contain actual geometry")
        Check(MeshCheck.OpenEdgeCount(built.Mesh) > 0, "Broken scan must report real open edges")
        Check(built.Errors.ContainsKey(8), "Broken scan must report the invalid fillet")
    End Sub
    <Test()> Public Sub FirewallSmokeFixture()
        Dim p As Part = PartFile.Load("tests/fixtures/firewall.scxp")
        Dim built As BuildResult = Builder.Build(p)
        Check(built.Errors.Count = 0 And MeshCheck.IsClosed(built.Mesh), "Firewall box must be clean")
        Check(Math.Abs(MeshCheck.Volume(built.Mesh) - 1000) < 0.000001, "Firewall box volume")
        Dim f As New Feature()
        f.Kind = 6 : f.Name = "Fillet3" : f.Ref = 2 : f.P1 = 1
        p.Features.Add(f) : built = Builder.Build(p)
        Check(built.Errors.Count = 0, "Unblocked smoke fillet must rebuild")
        Check(MeshCheck.IsClosed(built.Mesh), "Unblocked smoke fillet must remain closed")
        Check(MeshCheck.Volume(built.Mesh) > 900 And MeshCheck.Volume(built.Mesh) < 1000, "Fillet must remove material")
    End Sub
    <Test()> Public Sub Samples()
        Dim lines() As String = File.ReadAllLines("tests/fixtures/samples.rows.txt")
        Dim p As Part = Nothing, index As Integer
        Dim line As String
        For Each line In lines
            Dim a() As String = line.Split("|"c)
            If a(0) = "PART" Then
                p = PartFile.Load("samples/" & a(1)) : index = 0
                Check(p.Count = Integer.Parse(a(2)), "Count")
            Else
                Dim f As Feature = CType(p.Features(index), Feature)
                Check(f.Kind = Integer.Parse(a(0)) And f.Name = a(1) And f.P1 = Double.Parse(a(2), CultureInfo.InvariantCulture) And f.P2 = Double.Parse(a(3), CultureInfo.InvariantCulture) And f.P3 = Double.Parse(a(4), CultureInfo.InvariantCulture) And f.Ref = Integer.Parse(a(5)), "Feature " & index)
                index += 1
            End If
        Next
    End Sub
    <Test()> Public Sub OlderVersions()
        Dim version As Integer
        Dim b() As Byte = File.ReadAllBytes("samples/Filleted Plate.sc2")
        For version = 3 To 4
            Dim dest As String = Scratch("v" & version & ".sc2")
            Dim w As New BinaryWriter(File.Create(dest))
            w.Write(b, 0, 4) : w.Write(CShort(version)) : w.Write(b, 6, 66)
            Dim i As Integer
            For i = 0 To 63
                w.Write(b, 72 + i * 134, 70)
                If version = 4 Then
                    w.Write(b, 72 + i * 134 + 70, 8)
                    w.Write(b, 72 + i * 134 + 110, 24)
                End If
            Next
            w.Close()
            Dim p As Part = PartFile.Load(dest), original As Part = PartFile.Load("samples/Filleted Plate.sc2")
            Check(p.Count = original.Count, "Old count")
            For i = 0 To p.Count - 1
                Dim f As Feature = CType(p.Features(i), Feature), g As Feature = CType(original.Features(i), Feature)
                Check(f.Kind = g.Kind And f.Name = g.Name And f.P1 = g.P1 And f.P2 = g.P2 And f.Ref = g.Ref, "Old feature")
            Next
        Next
    End Sub
    <Test()> Public Sub BadVersions()
        Dim version As Integer
        For Each version In New Integer() {2, 8}
            Dim b() As Byte = File.ReadAllBytes("samples/Filleted Plate.sc2")
            b(4) = CByte(version)
            Dim dest As String = Scratch("bad.sc2")
            File.WriteAllBytes(dest, b)
            Try
                PartFile.Load(dest)
                Throw New Exception("Accepted bad version")
            Catch ex As InvalidDataException
                If version = 8 Then
                    Check(ex.Message = "This file was saved by a newer version of SolidCraft.", "New message")
                Else
                    Check(ex.Message = "Versions before 3 are not supported. They never were.", "Old message")
                End If
            End Try
        Next
    End Sub
    <Test()> Public Sub RoundTrip()
        Dim p As Part = PartFile.Load("samples/Filleted Plate.sc2")
        Dim a As String = Scratch("a.scxp"), b As String = Scratch("b.scxp")
        PartFile.Save(p, a)
        Dim q As Part = PartFile.Load(a)
        PartFile.Save(q, b)
        Check(Convert.ToBase64String(File.ReadAllBytes(a)) = Convert.ToBase64String(File.ReadAllBytes(b)), "Stable XML")
        Dim old As String = Scratch("plate.sc2")
        PartFile.Save2000(q, old)
        Check(Convert.ToBase64String(File.ReadAllBytes(old)) = Convert.ToBase64String(File.ReadAllBytes("samples/Filleted Plate.sc2")), "Exact legacy bytes")
    End Sub
    <Test()> Public Sub UnknownXml()
        Dim a As String = Scratch("unknown.scxp"), b As String = Scratch("unknown2.scxp")
        File.WriteAllText(a, "<part xmlns=""urn:solidcraft-xp:part:1"" title=""Future"" edition=""Professional"" future=""yes""><before/><feature kind=""99"" custom=""kept"" info=""original""><child/></feature><after/></part>")
        Dim p As Part = PartFile.Load(a)
        Check(CType(p.Features(0), Feature).Kind = 9, "Foreign")
        PartFile.Save(p, b)
        Dim text As String = File.ReadAllText(b)
        Check(text.IndexOf("kind=""99""") >= 0 And text.IndexOf("custom=""kept""") >= 0 And text.IndexOf("<child") >= 0 And text.IndexOf("future=""yes""") >= 0, "Preserve XML")
    End Sub
    <Test()> Public Sub RejectShell()
        Dim p As New Part(), f As New Feature()
        f.Kind = 30 : f.Name = "Shell1" : p.Features.Add(f)
        Try
            PartFile.Save2000(p, Scratch("shell.sc2"))
            Throw New Exception("Saved shell")
        Catch ex As InvalidDataException
            Check(ex.Message.IndexOf("Shell1") >= 0, "Shell name")
        End Try
    End Sub
    <Test()> Public Sub CultureAndLimit()
        Dim saved As CultureInfo = System.Threading.Thread.CurrentThread.CurrentCulture
        Try
            System.Threading.Thread.CurrentThread.CurrentCulture = New CultureInfo("fr-FR")
            Dim p As New Part(), f As New Feature()
            f.Kind = 1 : f.Name = "Café €" : f.P1 = 1.2345678901234567 : p.Features.Add(f)
            Dim path As String = Scratch("culture.scxp")
            PartFile.Save(p, path)
            Dim q As Part = PartFile.Load(path)
            Check(CType(q.Features(0), Feature).P1 = f.P1, "Invariant exact double")
            PartFile.Save2000(p, Scratch("encoding.sc2"))
            Check(CType(PartFile.Load(Scratch("encoding.sc2")).Features(0), Feature).Name = f.Name, "1252 text")
            Dim i As Integer
            For i = 1 To 64
                p.Features.Add(New Feature())
            Next
            Try
                PartFile.Save(p, path)
                Throw New Exception("Accepted 65 features")
            Catch ex As InvalidDataException
            End Try
        Finally
            System.Threading.Thread.CurrentThread.CurrentCulture = saved
        End Try
    End Sub
End Class
