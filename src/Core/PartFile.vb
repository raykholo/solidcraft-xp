Imports System
Imports System.IO
Imports System.Text
Imports System.Xml
Imports System.Collections
Imports System.Globalization

Public Class PartFile
    Private Shared ReadOnly Inv As CultureInfo = CultureInfo.InvariantCulture
    Private Shared ReadOnly Fields() As String = {"kind", "name", "x", "y", "z", "p1", "p2", "p3", "ref", "suppressed", "info", "r1", "r2", "r3"}
    Public Shared Function Load(ByVal path As String) As Part
        Dim stream As New FileStream(path, FileMode.Open, FileAccess.Read)
        Return ReadStream(stream, path)
    End Function
    Public Shared Function ReadStream(ByVal stream As Stream, ByVal path As String) As Part
        Try
            Dim signature(3) As Byte
            stream.Read(signature, 0, 4)
            stream.Position = 0
            Dim magic As String = Encoding.ASCII.GetString(signature)
            If magic = "SC98" Or magic = "SC2K" Then Return ReadOld(stream, magic)
            Dim doc As New XmlDocument()
            doc.XmlResolver = Nothing
            Dim reader As New XmlTextReader(stream)
            reader.DtdProcessing = DtdProcessing.Prohibit
            reader.XmlResolver = Nothing
            doc.Load(reader)
            Dim root As XmlElement = doc.DocumentElement
            If root.LocalName <> "part" Or root.NamespaceURI <> "urn:solidcraft-xp:part:1" Then Throw New InvalidDataException()
            Dim p As New Part()
            p.Title = root.GetAttribute("title")
            p.Edition = root.GetAttribute("edition")
            p.Extra("xml") = root.CloneNode(True)
            Dim node As XmlNode
            For Each node In root.ChildNodes
                If node.LocalName = "feature" And node.NamespaceURI = root.NamespaceURI Then
                    If p.Count = 64 Then Throw New InvalidDataException("A part may have at most 64 features.")
                    Dim e As XmlElement = CType(node, XmlElement)
                    Dim f As New Feature()
                    f.Kind = CInt(Number(e, "kind"))
                    f.Name = e.GetAttribute("name")
                    f.X = Number(e, "x") : f.Y = Number(e, "y") : f.Z = Number(e, "z")
                    f.P1 = Number(e, "p1") : f.P2 = Number(e, "p2") : f.P3 = Number(e, "p3")
                    f.Ref = CInt(Number(e, "ref")) : f.Suppressed = Number(e, "suppressed") <> 0
                    f.Info = e.GetAttribute("info")
                    f.R1 = Number(e, "r1") : f.R2 = Number(e, "r2") : f.R3 = Number(e, "r3")
                    f.Extra("xml") = e.CloneNode(True)
                    If Not Known(f.Kind) Then
                        f.Extra("originalKind") = f.Kind
                        f.Kind = 9
                        f.Info = "SolidCraft XP " & e.GetAttribute("kind") & " feature"
                    End If
                    p.Features.Add(f)
                End If
            Next
            Return p
        Catch ex As InvalidDataException
            If ex.Message.StartsWith("This file") Or ex.Message.StartsWith("Versions before") Or ex.Message.StartsWith("A part may") Then Throw
            Throw New InvalidDataException("'" & path & "' is not a SolidCraft XP part.", ex)
        Catch ex As EndOfStreamException
            Throw New InvalidDataException("'" & path & "' is not a SolidCraft XP part.", ex)
        Catch ex As XmlException
            Throw New InvalidDataException("'" & path & "' is not a SolidCraft XP part.", ex)
        Finally
            stream.Close()
        End Try
    End Function
    Private Shared Function Known(ByVal k As Integer) As Boolean
        Return (k >= 1 And k <= 7) Or k = 9 Or (k >= 20 And k <= 22) Or (k >= 30 And k <= 32)
    End Function
    Private Shared Function Number(ByVal e As XmlElement, ByVal key As String) As Double
        If e.GetAttribute(key) = "" Then Return 0
        Return Double.Parse(e.GetAttribute(key), Inv)
    End Function
    Private Shared Function FixedText(ByVal r As BinaryReader, ByVal n As Integer) As String
        ' Decode the 1252 high punctuation without a modern code-page provider.
        Dim b() As Byte = r.ReadBytes(n)
        If b.Length <> n Then Throw New EndOfStreamException()
        Dim s As New StringBuilder()
        Dim c As Byte
        Dim high As String = "€" & ChrW(129) & "‚ƒ„…†‡ˆ‰Š‹Œ" & ChrW(141) & "Ž" & ChrW(143) & ChrW(144) & "‘’“”•–—˜™š›œ" & ChrW(157) & "žŸ"
        For Each c In b
            If c >= 128 And c <= 159 Then
                s.Append(high.Chars(CInt(c) - 128))
            Else
                s.Append(ChrW(c))
            End If
        Next
        Return s.ToString().TrimEnd(" "c, ChrW(0))
    End Function
    Private Shared Function ReadOld(ByVal s As Stream, ByVal magic As String) As Part
        Dim r As New BinaryReader(s)
        r.ReadBytes(4)
        Dim version As Integer = r.ReadInt16()
        If version > 7 Or (magic = "SC98" And version > 5) Then Throw New InvalidDataException("This file was saved by a newer version of SolidCraft.")
        If version < 3 Then Throw New InvalidDataException("Versions before 3 are not supported. They never were.")
        Dim size As Integer = 134
        If version = 3 Then size = 70
        If version = 4 Then size = 102
        If s.Length <> 72 + 64 * size Then Throw New InvalidDataException("Invalid part record size.")
        Dim p As New Part()
        p.Title = FixedText(r, 64)
        Dim count As Integer = r.ReadInt16()
        If count < 0 Or count > 64 Then Throw New InvalidDataException("Invalid feature count.")
        Dim i As Integer
        For i = 0 To count - 1
            s.Position = 72 + i * size
            Dim f As New Feature()
            f.Kind = r.ReadInt16() : f.Name = FixedText(r, 24)
            f.X = r.ReadDouble() : f.Y = r.ReadDouble() : f.Z = r.ReadDouble()
            f.P1 = r.ReadDouble() : f.P2 = r.ReadDouble()
            f.Ref = r.ReadInt16() : f.Suppressed = r.ReadInt16() <> 0
            If version >= 4 Then f.P3 = r.ReadDouble()
            If version >= 5 Then f.Info = FixedText(r, 32)
            If version >= 4 Then
                f.R1 = r.ReadDouble() : f.R2 = r.ReadDouble() : f.R3 = r.ReadDouble()
            End If
            p.Features.Add(f)
        Next
        Return p
    End Function
    Public Shared Sub Save(ByVal p As Part, ByVal path As String)
        If p.Count > 64 Then Throw New InvalidDataException("A part may have at most 64 features.")
        If String.Compare(PathExtension(path), ".sc2", True, Inv) = 0 Then
            Save2000(p, path)
            Return
        End If
        Dim d As New XmlDocument()
        Dim root As XmlElement
        If p.Extra.ContainsKey("xml") Then
            root = CType(d.ImportNode(CType(p.Extra("xml"), XmlNode), True), XmlElement)
        Else
            root = d.CreateElement("part", "urn:solidcraft-xp:part:1")
        End If
        d.AppendChild(root)
        root.SetAttribute("version", "1") : root.SetAttribute("edition", p.Edition) : root.SetAttribute("title", p.Title)
        Dim old As New ArrayList()
        Dim n As XmlNode
        For Each n In root.ChildNodes
            If n.LocalName = "feature" And n.NamespaceURI = root.NamespaceURI Then old.Add(n)
        Next
        Dim index As Integer = 0
        Dim f As Feature
        For Each f In p.Features
            Dim e As XmlElement = d.CreateElement("feature", root.NamespaceURI)
            If f.Extra.ContainsKey("xml") Then e = CType(d.ImportNode(CType(f.Extra("xml"), XmlNode), True), XmlElement)
            Dim kind As Integer = f.Kind
            If f.Extra.ContainsKey("originalKind") Then kind = CInt(f.Extra("originalKind"))
            Dim values() As String = {kind.ToString(Inv), f.Name, Num(f.X), Num(f.Y), Num(f.Z), Num(f.P1), Num(f.P2), Num(f.P3), f.Ref.ToString(Inv), CStr(IIf(f.Suppressed, "1", "0")), f.Info, Num(f.R1), Num(f.R2), Num(f.R3)}
            Dim i As Integer
            For i = 0 To Fields.Length - 1
                ' Keep an unknown feature's original information as well as its kind.
                If Not (Fields(i) = "info" And f.Extra.ContainsKey("originalKind")) Then e.SetAttribute(Fields(i), values(i))
            Next
            If index < old.Count Then
                root.ReplaceChild(e, CType(old(index), XmlNode))
            Else
                root.AppendChild(e)
            End If
            index += 1
        Next
        While index < old.Count
            root.RemoveChild(CType(old(index), XmlNode)) : index += 1
        End While
        Dim w As New XmlTextWriter(path, New UTF8Encoding(True))
        Try
            w.Formatting = Formatting.Indented : w.Indentation = 2
            w.WriteStartDocument()
            w.WriteComment(" Saved by SolidCraft XP 1.0. XML: the format of the future. ")
            root.WriteTo(w)
            w.WriteEndDocument()
        Finally
            w.Close()
        End Try
    End Sub
    Private Shared Function PathExtension(ByVal path As String) As String
        Return System.IO.Path.GetExtension(path)
    End Function
    Private Shared Function Num(ByVal x As Double) As String
        Return x.ToString("R", Inv)
    End Function
    Private Shared Sub TextBytes(ByVal w As BinaryWriter, ByVal value As String, ByVal count As Integer)
        Dim i As Integer
        For i = 0 To count - 1
            Dim code As Integer = 32
            If i < value.Length Then
                code = AscW(value.Chars(i))
                If code > 255 Then
                    Dim high As String = "€" & ChrW(129) & "‚ƒ„…†‡ˆ‰Š‹Œ" & ChrW(141) & "Ž" & ChrW(143) & ChrW(144) & "‘’“”•–—˜™š›œ" & ChrW(157) & "žŸ"
                    Dim position As Integer = high.IndexOf(value.Chars(i))
                    code = 63
                    If position >= 0 Then code = position + 128
                End If
            End If
            w.Write(CByte(code))
        Next
    End Sub
    Public Shared Sub Save2000(ByVal p As Part, ByVal path As String)
        If p.Count > 64 Then Throw New InvalidDataException("A part may have at most 64 features.")
        Dim version As Integer = 6
        Dim f As Feature
        For Each f In p.Features
            If f.Kind >= 30 Or f.Info = "ink" Then Throw New InvalidDataException("SolidCraft 2000 cannot save " & f.Name & ".")
            If f.Kind = 7 Or (f.Kind = 5 And f.P3 >= 2) Or ((f.Kind = 6 Or f.Kind = 7) And (f.R1 <> 0 Or f.R2 <> 0)) Or ((f.Kind = 1 Or f.Kind = 2) And f.R1 <> 0) Then version = 7
        Next
        Dim w As New BinaryWriter(New FileStream(path, FileMode.Create))
        Try
            w.Write(Encoding.ASCII.GetBytes("SC2K")) : w.Write(CShort(version))
            TextBytes(w, p.Title, 64) : w.Write(CShort(p.Count))
            Dim i As Integer
            For i = 0 To 63
                f = New Feature()
                If i < p.Count Then f = CType(p.Features(i), Feature)
                w.Write(CShort(f.Kind)) : TextBytes(w, f.Name, 24)
                w.Write(f.X) : w.Write(f.Y) : w.Write(f.Z) : w.Write(f.P1) : w.Write(f.P2)
                w.Write(CShort(f.Ref)) : w.Write(CShort(IIf(f.Suppressed, 1, 0)))
                w.Write(f.P3) : TextBytes(w, f.Info, 32)
                w.Write(f.R1) : w.Write(f.R2) : w.Write(f.R3)
            Next
        Finally
            w.Close()
        End Try
    End Sub
End Class
