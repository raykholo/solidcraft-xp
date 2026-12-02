Option Strict On
Imports System
Imports System.Text
Imports System.Security.Cryptography
Imports System.Globalization
Imports System.Xml
Namespace SolidCraft.Core
Public Class ProductKeys
 Public Const Sticker As String = "BQ2XP-FMTKY-RT3DC-PW7GX-9HV4J"
 Public Shared Function Valid(ByVal key As String) As Boolean
  If key Is Nothing Then Return False
  If key.Length <> 29 Then Return False
  Dim i As Integer
  For i = 0 To 28
   If (i + 1) Mod 6 = 0 Then
    If key.Chars(i) <> "-"c Then Return False
   Else
    If "BCDFGHJKMPQRTVWXY2346789".IndexOf(key.Chars(i)) < 0 Then Return False
   End If
  Next
  Return True
 End Function
 Public Shared Function Edition(ByVal key As String) As String
  If Not Valid(key) Then Throw New ArgumentException("The product key you typed is invalid.")
  If key.StartsWith("H") Then Return "Home Edition"
  Return "Professional"
 End Function
 Public Shared Function InstallationId(ByVal key As String, ByVal machine As String) As String
  If Not Valid(key) Then Throw New ArgumentException("The product key you typed is invalid.")
  Dim sha As SHA1 = SHA1.Create()
  Dim bytes() As Byte = sha.ComputeHash(Encoding.UTF8.GetBytes(key & "|" & machine))
  sha.Clear()
  Dim result As New StringBuilder()
  Dim i As Integer
  For i = 0 To 47
   result.Append((CInt(bytes(i Mod bytes.Length)) Mod 10).ToString(CultureInfo.InvariantCulture))
  Next
  Return result.ToString()
 End Function
End Class
Public Class ActivationClock
 Public FirstRun As DateTime
 Public Activated As Boolean
 Public Tampered As Boolean
 Public Sub New(ByVal today As DateTime)
  FirstRun = today.Date
 End Sub
 Public Function DaysLeft(ByVal today As DateTime) As Integer
  If Tampered Then Return 0
  Return Math.Max(0, Math.Min(30, 30 - CInt(Math.Floor((today.Date - FirstRun).TotalDays))))
 End Function
 Private Function Checksum() As String
  Dim sha As SHA1 = SHA1.Create()
  Dim answer As String = Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(FirstRun.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) & "|" & Activated.ToString() & "|SolidCraft activation")))
  sha.Clear()
  Return answer
 End Function
 Public Sub Save(ByVal path As String)
  If Tampered Then FirstRun = New DateTime(2000, 1, 1)
  Dim w As New XmlTextWriter(path, Encoding.UTF8)
  Try
   w.WriteStartElement("activation")
   w.WriteAttributeString("first", FirstRun.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture))
   w.WriteAttributeString("active", Activated.ToString())
   w.WriteAttributeString("checksum", Checksum())
   w.WriteEndElement()
  Finally
   w.Close()
  End Try
 End Sub
 Public Sub Load(ByVal path As String)
  Try
   Dim d As New XmlDocument()
   d.Load(path)
   FirstRun = DateTime.ParseExact(d.DocumentElement.GetAttribute("first"), "yyyy-MM-dd", CultureInfo.InvariantCulture)
   Activated = Boolean.Parse(d.DocumentElement.GetAttribute("active"))
   Tampered = d.DocumentElement.GetAttribute("checksum") <> Checksum()
  Catch
   Tampered = True
  End Try
  If Tampered Then Activated = False
 End Sub
 Public Function Confirm(ByVal digits As String) As Boolean
  digits = digits.Replace(" ", "").Replace("-", "")
  If digits.Length <> 0 And digits.Length <> 48 Then Return False
  Dim c As Char
  For Each c In digits
   If c < "0"c Or c > "9"c Then Return False
  Next
  Activated = True
  Return True
 End Function
End Class

End Namespace
