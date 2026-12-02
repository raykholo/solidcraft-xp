Option Strict On
Imports System
Imports System.IO
Imports System.Text
Imports System.Collections
Namespace SolidCraft.Core
Public Class IsoWriter
 Private Const Sector As Integer = 2048
 Private Shared Sub Both32(ByVal b() As Byte, ByVal offset As Integer, ByVal value As Integer)
  Dim v() As Byte = BitConverter.GetBytes(value)
  Array.Copy(v, 0, b, offset, 4)
  Array.Reverse(v)
  Array.Copy(v, 0, b, offset + 4, 4)
 End Sub
 Private Shared Sub Both16(ByVal b() As Byte, ByVal offset As Integer, ByVal value As Integer)
  b(offset) = CByte(value Mod 256) : b(offset + 1) = CByte(value \ 256)
  b(offset + 2) = b(offset + 1) : b(offset + 3) = b(offset)
 End Sub
 Private Shared Function Record(ByVal name() As Byte, ByVal extent As Integer, ByVal length As Integer, ByVal directory As Boolean) As Byte()
  Dim size As Integer = 33 + name.Length
  If size Mod 2 <> 0 Then size += 1
  Dim b(size - 1) As Byte
  b(0) = CByte(size)
  Both32(b, 2, extent) : Both32(b, 10, length)
  b(18) = 126 : b(19) = 12 : b(20) = 2
  If directory Then b(25) = 2
  Both16(b, 28, 1)
  b(32) = CByte(name.Length)
  Array.Copy(name, 0, b, 33, name.Length)
  Return b
 End Function
 Private Shared Sub Place(ByVal target() As Byte, ByVal offset As Integer, ByVal source() As Byte)
  Array.Copy(source, 0, target, offset, source.Length)
 End Sub
 Public Shared Sub Write(ByVal path As String, ByVal label As String, ByVal files As SortedList)
  Dim directorySizes(1) As Integer
  Dim j, k As Integer
  For j = 0 To 1
   Dim used As Integer = 68
   For k = 0 To files.Count - 1
    Dim n As Integer = 14
    If j = 1 Then n = CStr(files.GetKey(k)).Length * 2
    Dim size As Integer = 33 + n
    If size Mod 2 <> 0 Then size += 1
    If used Mod Sector + size > Sector Then used = ((used + Sector - 1) \ Sector) * Sector
    used += size
   Next
   directorySizes(j) = ((used + Sector - 1) \ Sector) * Sector
  Next
  Dim extents(files.Count - 1) As Integer
  Dim nextSector As Integer = 23 + (directorySizes(0) + directorySizes(1)) \ Sector
  Dim i As Integer
  For i = 0 To files.Count - 1
   Dim name As String = CStr(files.GetKey(i))
   If name.Length = 0 Or name.Length > 64 Or name.IndexOf("/"c) >= 0 Or name.IndexOf("\"c) >= 0 Then Throw New ArgumentException("Use a file name, without a folder.")
   extents(i) = nextSector
   nextSector += Math.Max(1, (CType(files.GetByIndex(i), Byte()).Length + Sector - 1) \ Sector)
  Next
  Dim image(nextSector * Sector - 1) As Byte
  Dim joliet As Integer
  For joliet = 0 To 1
   Dim descriptor(Sector - 1) As Byte
   descriptor(0) = CByte(1 + joliet)
   Place(descriptor, 1, Encoding.ASCII.GetBytes("CD001")) : descriptor(6) = 1
   Dim volume As String = label.ToUpperInvariant().PadRight(32).Substring(0, 32)
   Place(descriptor, 8, Encoding.ASCII.GetBytes("SOLIDCRAFT".PadRight(32)))
   If joliet = 0 Then
    Place(descriptor, 40, Encoding.ASCII.GetBytes(volume))
   Else
    Place(descriptor, 40, Encoding.BigEndianUnicode.GetBytes(volume.Substring(0, 16)))
    Place(descriptor, 88, Encoding.ASCII.GetBytes("%/E"))
   End If
   Both32(descriptor, 80, nextSector) : Both16(descriptor, 120, 1) : Both16(descriptor, 124, 1) : Both16(descriptor, 128, Sector)
   Both32(descriptor, 132, 10)
   Dim tableSector As Integer = 19 + joliet * 2
   Place(descriptor, 140, BitConverter.GetBytes(tableSector))
   Dim big() As Byte = BitConverter.GetBytes(tableSector + 1)
   Array.Reverse(big) : Place(descriptor, 148, big)
   Dim dirSector As Integer = 23
   If joliet = 1 Then dirSector += directorySizes(0) \ Sector
   Place(descriptor, 156, Record(New Byte() {0}, dirSector, directorySizes(joliet), True))
   Dim stamp As Integer
   For stamp = 813 To 880
    descriptor(stamp) = 48
   Next
   descriptor(829) = 0 : descriptor(846) = 0 : descriptor(863) = 0 : descriptor(880) = 0
   descriptor(881) = 1
   Place(image, (16 + joliet) * Sector, descriptor)
   Dim table(9) As Byte
   table(0) = 1 : Place(table, 2, BitConverter.GetBytes(dirSector)) : table(6) = 1
   Place(image, tableSector * Sector, table)
   Array.Reverse(table, 2, 4) : table(6) = 0 : table(7) = 1
   Place(image, (tableSector + 1) * Sector, table)
   Dim directory(directorySizes(joliet) - 1) As Byte
   Dim rec() As Byte = Record(New Byte() {0}, dirSector, directorySizes(joliet), True)
   Place(directory, 0, rec)
   Dim offset As Integer = rec.Length
   rec = Record(New Byte() {1}, dirSector, directorySizes(joliet), True) : Place(directory, offset, rec) : offset += rec.Length
   For i = 0 To files.Count - 1
    Dim name As String = CStr(files.GetKey(i))
    Dim bytes() As Byte
    If joliet = 1 Then
     bytes = Encoding.BigEndianUnicode.GetBytes(name)
    Else
     ' Unique level-1 aliases; Joliet retains the original names.
     bytes = Encoding.ASCII.GetBytes("F" & (i + 1).ToString("0000000") & ".DAT;1")
    End If
    rec = Record(bytes, extents(i), CType(files.GetByIndex(i), Byte()).Length, False)
    If offset Mod Sector + rec.Length > Sector Then offset = ((offset + Sector - 1) \ Sector) * Sector
    Place(directory, offset, rec) : offset += rec.Length
   Next
   Place(image, dirSector * Sector, directory)
  Next
  image(18 * Sector) = 255 : Place(image, 18 * Sector + 1, Encoding.ASCII.GetBytes("CD001")) : image(18 * Sector + 6) = 1
  For i = 0 To files.Count - 1
   Place(image, extents(i) * Sector, CType(files.GetByIndex(i), Byte()))
  Next
  Dim stream As New FileStream(path, FileMode.Create, FileAccess.Write)
  Try
   stream.Write(image, 0, image.Length)
  Finally
   stream.Close()
  End Try
 End Sub
End Class

End Namespace
