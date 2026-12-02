Imports System
Imports System.IO
Imports System.Net
Imports System.Net.Sockets
Imports System.Text
Public Class LanTests
    <Test()> Public Sub PrivateRanges()
        Dim value As String
        For Each value In New String() {"10.0.0.1", "172.16.0.1", "172.31.255.254", "192.168.1.1", "169.254.1.1"}
            If Not LanPacket.PrivateAddress(IPAddress.Parse(value)) Then Throw New Exception(value)
        Next
        For Each value In New String() {"127.0.0.1", "8.8.8.8", "172.32.0.1", "172.15.0.1", "::1"}
            If LanPacket.PrivateAddress(IPAddress.Parse(value)) Then Throw New Exception(value)
        Next
    End Sub
    <Test()> Public Sub PacketRoundTripAndLoopback()
        Dim p As New LanPacket()
        p.Kind = 3 : p.Sender = "Calvin" : p.Machine = "Bench"
        p.Filename = "Plate.scxp"
        p.Data = Encoding.UTF8.GetBytes("<part xmlns=""urn:solidcraft-xp:part:1"" title=""Plate"" version=""1""/>")
        Dim m As New MemoryStream()
        p.Write(m) : m.Position = 0
        If LanPacket.Read(m).Sender <> "Calvin" Then Throw New Exception("round trip")
        Dim listener As TcpListener = Nothing
        Try
            listener = New TcpListener(IPAddress.Loopback, 0)
            listener.Start()
        Catch ex As SocketException
            If ex.SocketErrorCode <> SocketError.AccessDenied Or Environment.OSVersion.Platform <> PlatformID.Unix Then Throw
            Console.WriteLine("LAN loopback skipped: sandbox denies sockets; Windows CI must run this check.")
            Return
        End Try
        Dim client As New TcpClient()
        Try
            client.Connect(IPAddress.Loopback, CType(listener.LocalEndpoint, IPEndPoint).Port)
            Dim receiver As TcpClient = listener.AcceptTcpClient()
            Try
                p.Write(client.GetStream())
                receiver.ReceiveTimeout = 1000
                If LanPacket.Read(receiver.GetStream()).Data.Length <> p.Data.Length Then Throw New Exception("loopback")
            Finally
                receiver.Close()
            End Try
        Finally
            client.Close() : listener.Stop()
        End Try
    End Sub
    <Test()> Public Sub BadHeaderAndTruncation()
        Dim data() As Byte
        For Each data In New Byte()() {Encoding.ASCII.GetBytes("NOTPLAN"), Encoding.ASCII.GetBytes("SCXPLAN" & ChrW(2)), Encoding.ASCII.GetBytes("SCXPLAN" & ChrW(1))}
            Dim refused As Boolean = False
            Try
                LanPacket.Read(New MemoryStream(data))
            Catch ex As InvalidDataException
                refused = True
            Catch ex As IOException
                refused = True
            End Try
            If Not refused Then Throw New Exception("Bad header accepted")
        Next
    End Sub
    <Test()> Public Sub RejectMalformed()
        Dim p As New LanPacket()
        p.Kind = 3 : p.Data = Encoding.UTF8.GetBytes("<wrong/>")
        Dim m As New MemoryStream()
        p.Write(m) : m.Position = 0
        Dim refused As Boolean = False
        Try
            LanPacket.Read(m)
        Catch ex As InvalidDataException
            refused = True
        End Try
        If Not refused Then Throw New Exception("Invalid XML accepted")
        p.Data = New Byte(LanPacket.Limit) {}
        refused = False
        Try
            p.Write(New MemoryStream())
        Catch ex As InvalidDataException
            refused = True
        End Try
        If Not refused Then Throw New Exception("Oversize accepted")
        If LanPacket.SafeName("../CON:*?.scxp").IndexOf("/"c) >= 0 Then Throw New Exception("unsafe filename")
    End Sub
End Class
