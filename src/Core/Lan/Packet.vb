Imports System
Imports System.IO
Imports System.Net
Imports System.Text
Public Class LanPacket
    Public Const Limit As Integer = 1048576
    Public Kind As Byte
    Public Sender As String = ""
    Public Machine As String = ""
    Public Filename As String = ""
    Public Data() As Byte = New Byte() {}
    Public Shared Function PrivateAddress(ByVal address As IPAddress) As Boolean
        Dim b() As Byte = address.GetAddressBytes()
        If b.Length <> 4 Then Return False
        Return b(0) = 10 Or (b(0) = 172 And b(1) >= 16 And b(1) <= 31) Or (b(0) = 192 And b(1) = 168) Or (b(0) = 169 And b(1) = 254)
    End Function
    Public Shared Function SafeName(ByVal name As String) As String
        Dim result As New StringBuilder(), c As Char
        For Each c In name
            If AscW(c) >= 32 And AscW(c) < 127 And "\/:*?""<>|".IndexOf(c) < 0 Then result.Append(c)
            If result.Length = 80 Then Exit For
        Next
        Dim value As String = result.ToString().Trim().Trim("."c)
        If value.ToLowerInvariant().EndsWith(".scxp") Then value = value.Substring(0, value.Length - 5)
        ' Prefix also excludes device names such as CON and LPT1.
        Dim stem As String = value.Split("."c)(0).ToUpperInvariant()
        If value = "" Or stem = "CON" Or stem = "PRN" Or stem = "AUX" Or stem = "NUL" Or stem.StartsWith("COM") Or stem.StartsWith("LPT") Then value = "Part-" & value
        Return value & ".scxp"
    End Function
    Public Sub Write(ByVal stream As Stream)
        If Kind < 1 Or Kind > 3 Or Data.Length > Limit Then Throw New InvalidDataException()
        Dim w As New BinaryWriter(stream, Encoding.UTF8)
        w.Write(Encoding.ASCII.GetBytes("SCXPLAN"))
        w.Write(CByte(1)) : w.Write(Kind)
        WriteText(w, Sender) : WriteText(w, Machine) : WriteText(w, Filename)
        w.Write(Data.Length) : w.Write(Data) : w.Flush()
    End Sub
    Private Shared Sub WriteText(ByVal w As BinaryWriter, ByVal value As String)
        Dim b() As Byte = Encoding.UTF8.GetBytes(value)
        If b.Length > 256 Then Throw New InvalidDataException()
        w.Write(CShort(b.Length)) : w.Write(b)
    End Sub
    Private Shared Function Text(ByVal r As BinaryReader) As String
        Dim n As Integer = r.ReadInt16()
        If n < 0 Or n > 256 Then Throw New InvalidDataException()
        Return Encoding.UTF8.GetString(Exact(r, n))
    End Function
    Private Shared Function Exact(ByVal r As BinaryReader, ByVal n As Integer) As Byte()
        Dim b() As Byte = r.ReadBytes(n)
        If b.Length <> n Then Throw New EndOfStreamException()
        Return b
    End Function
    Public Shared Function Read(ByVal stream As Stream) As LanPacket
        Dim r As New BinaryReader(stream, Encoding.UTF8)
        If Encoding.ASCII.GetString(Exact(r, 7)) <> "SCXPLAN" Or r.ReadByte() <> 1 Then Throw New InvalidDataException()
        Dim p As New LanPacket()
        p.Kind = r.ReadByte()
        If p.Kind < 1 Or p.Kind > 3 Then Throw New InvalidDataException()
        p.Sender = Text(r) : p.Machine = Text(r) : p.Filename = Text(r)
        Dim n As Integer = r.ReadInt32()
        If n < 0 Or n > Limit Or (p.Kind <> 3 And n <> 0) Then Throw New InvalidDataException()
        p.Data = Exact(r, n)
        If p.Kind = 3 Then
            If p.Data.Length >= 4 Then
                Dim signature As String = Encoding.ASCII.GetString(p.Data, 0, 4)
                If signature = "SC98" Or signature = "SC2K" Then Throw New InvalidDataException("Only XML parts can be received.")
            End If
            Dim memory As New MemoryStream(p.Data, False)
            PartFile.ReadStream(memory, p.Filename)
        End If
        Return p
    End Function
End Class
