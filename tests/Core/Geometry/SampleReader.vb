' Test-only reader, replaced by lane A PartFile at merge.
Imports System.IO
Imports System.Text
Imports SolidCraft.Core
Public Class SampleReader
 Public Shared Function Read(ByVal path As String) As Part
  Dim r As New BinaryReader(File.OpenRead(path)), p As New Part
  Try
   Dim magic As String = Encoding.ASCII.GetString(r.ReadBytes(4)), version As Integer = r.ReadInt16()
   If magic <> "SC98" And magic <> "SC2K" Then Throw New InvalidDataException("Magic")
   If version < 3 Or version > 7 Then Throw New InvalidDataException("Version")
   p.Title = Encoding.GetEncoding(28591).GetString(r.ReadBytes(64)).TrimEnd()
   Dim count As Integer = r.ReadInt16(), i As Integer
   If count < 0 Or count > 64 Then Throw New InvalidDataException("Count")
   For i = 1 To count
    Dim f As New Feature
    f.Kind = r.ReadInt16() : f.Name = Encoding.GetEncoding(28591).GetString(r.ReadBytes(24)).TrimEnd()
    f.X = r.ReadDouble() : f.Y = r.ReadDouble() : f.Z = r.ReadDouble() : f.P1 = r.ReadDouble() : f.P2 = r.ReadDouble()
    f.Ref = r.ReadInt16() : f.Suppressed = r.ReadInt16() <> 0
    If version >= 4 Then
     f.P3 = r.ReadDouble()
     If version >= 5 Then f.Info = Encoding.GetEncoding(28591).GetString(r.ReadBytes(32)).TrimEnd()
     f.R1 = r.ReadDouble() : f.R2 = r.ReadDouble() : f.R3 = r.ReadDouble()
    End If
    p.Features.Add(f)
   Next
  Finally
   r.Close()
  End Try
  Return p
 End Function
End Class
