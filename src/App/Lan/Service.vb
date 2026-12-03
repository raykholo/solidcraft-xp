Imports System
Imports System.IO
Imports System.Net
Imports System.Net.Sockets
Imports System.Collections
Imports System.Threading
Imports System.Windows.Forms
Public Class LanService
    Private host As MainWindow
    ' Each enable owns its sockets. Old workers cannot publish into a new session.
    Private Class Session
        Public Owner As LanService
        Public Udp As UdpClient
        Public Tcp As TcpListener
        Public Stopping As Boolean
        Public Ready As Boolean
        Public Sender As String
        Public Machine As String
        Public Sub Run()
            Owner.Run(Me)
        End Sub
        Public Sub Discovery()
            While Owner.Active(Me)
                Try
                    Owner.Discover(Me)
                Catch ex As Exception
                    ' Adapter or broadcast failure must not stop transfers.
                End Try
                Dim i As Integer
                For i = 1 To 50
                    If Not Owner.Active(Me) Then Return
                    Thread.Sleep(100)
                Next
            End While
        End Sub
    End Class
    Private gate As New Object()
    Private current As Session
    Public LastReceived As String = ""
    Public Peers As New Hashtable()
    Private seen As New Hashtable()
    Private WithEvents timer As New System.Windows.Forms.Timer()
    Private Delegate Sub Deliver(ByVal session As Session, ByVal packet As LanPacket, ByVal address As IPAddress)
    Public Sub New(ByVal owner As MainWindow)
        host = owner
    End Sub
    Public ReadOnly Property Enabled() As Boolean
        Get
            SyncLock gate
                Return Not current Is Nothing AndAlso current.Ready AndAlso Not current.Stopping
            End SyncLock
        End Get
    End Property
    Public Sub Start()
        SyncLock gate
            If Not current Is Nothing Then Return
            Dim session As New Session()
            session.Owner = Me
            current = session
            Dim worker As New Thread(AddressOf session.Run)
            worker.IsBackground = True
            worker.Start()
        End SyncLock
        timer.Interval = 5000 : timer.Start()
    End Sub
    Public Sub StopService()
        timer.Stop()
        SyncLock gate
            If Not current Is Nothing Then current.Stopping = True
            current = Nothing
        End SyncLock
        ' Closing sockets and waiting for workers must never hold up the UI.
        Peers.Clear() : seen.Clear()
    End Sub
    Private Function Active(ByVal session As Session) As Boolean
        SyncLock gate
            Return current Is session AndAlso Not session.Stopping
        End SyncLock
    End Function
    Private Sub Run(ByVal session As Session)
        Try
            session.Sender = Environment.UserName
            session.Machine = Environment.MachineName
            session.Udp = New UdpClient(9899)
            session.Udp.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.Broadcast, 1)
            session.Udp.Ttl = 1
            If Not Active(session) Then Return
            session.Tcp = New TcpListener(IPAddress.Any, 9899)
            session.Tcp.Start(4)
            SyncLock gate
                If current Is session Then session.Ready = True
            End SyncLock
            Dim discovery As New Thread(AddressOf session.Discovery)
            discovery.IsBackground = True : discovery.Start()
            Receive(session)
        Catch ex As Exception
            ' Startup failures leave status off; callers may retry enabling.
        Finally
            If Not session.Udp Is Nothing Then session.Udp.Close()
            If Not session.Tcp Is Nothing Then session.Tcp.Stop()
            SyncLock gate
                session.Ready = False
                If current Is session Then current = Nothing
            End SyncLock
        End Try
    End Sub
    Private Function Packet(ByVal session As Session, ByVal kind As Byte) As LanPacket
        Dim p As New LanPacket()
        p.Kind = kind : p.Sender = session.Sender : p.Machine = session.Machine
        Return p
    End Function
    Private Sub Tick(ByVal sender As Object, ByVal e As EventArgs) Handles timer.Tick
        Dim expired As New ArrayList(), key As Object
        For Each key In seen.Keys
            If DateTime.UtcNow.Subtract(CDate(seen(key))).TotalSeconds > 20 Then expired.Add(key)
        Next
        For Each key In expired
            Peers.Remove(key) : seen.Remove(key)
        Next
    End Sub
    Private Sub Discover(ByVal session As Session)
        ' Adapter enumeration and broadcast sends belong to the worker too.
        ' Adapter masks keep discovery on each directly attached private subnet.
        Dim adapter As System.Net.NetworkInformation.NetworkInterface
        For Each adapter In System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces()
            Dim entry As System.Net.NetworkInformation.UnicastIPAddressInformation
            For Each entry In adapter.GetIPProperties().UnicastAddresses
                If LanPacket.PrivateAddress(entry.Address) Then
                    Try
                        Dim b() As Byte = entry.Address.GetAddressBytes(), mask() As Byte = entry.IPv4Mask.GetAddressBytes(), i As Integer
                        For i = 0 To 3
                            b(i) = CByte(CInt(b(i)) Or (255 Xor CInt(mask(i))))
                        Next
                        Dim m As New MemoryStream() : Packet(session, 1).Write(m)
                        Dim data() As Byte = m.ToArray()
                        Dim broadcast As New IPAddress(b)
                        If LanPacket.PrivateAddress(broadcast) And Not broadcast.Equals(entry.Address) And mask(3) < 254 Then session.Udp.Send(data, data.Length, New IPEndPoint(broadcast, 9899))
                    Catch ex As SocketException
                    End Try
                End If
            Next
        Next
    End Sub
    Private Sub Receive(ByVal session As Session)
        While Active(session)
            Try
                If session.Udp.Available > 0 Then
                    Dim endpoint As New IPEndPoint(IPAddress.Any, 0)
                    Dim data() As Byte = session.Udp.Receive(endpoint)
                    If data.Length <= 1024 And LanPacket.PrivateAddress(endpoint.Address) Then
                        Dim p As LanPacket = LanPacket.Read(New MemoryStream(data, False))
                        If p.Kind = 1 Then host.BeginInvoke(New Deliver(AddressOf Incoming), New Object() {session, p, endpoint.Address})
                    End If
                End If
                If session.Tcp.Pending() Then
                    Dim client As TcpClient = session.Tcp.AcceptTcpClient()
                    Try
                        Dim address As IPAddress = CType(client.Client.RemoteEndPoint, IPEndPoint).Address
                        If LanPacket.PrivateAddress(address) Or address.Equals(IPAddress.Loopback) Then
                            client.ReceiveTimeout = 3000
                            Dim p As LanPacket = LanPacket.Read(client.GetStream())
                            If p.Kind <> 1 Then host.BeginInvoke(New Deliver(AddressOf Incoming), New Object() {session, p, address})
                        End If
                    Finally
                        client.Close()
                    End Try
                End If
                Thread.Sleep(30)
            Catch ex As Exception
                If Not Active(session) Then Return
            End Try
        End While
    End Sub
    Private Sub Incoming(ByVal session As Session, ByVal p As LanPacket, ByVal address As IPAddress)
        If Not Active(session) Then Return
        If p.Kind = 1 Then
            Peers(address.ToString()) = p.Sender & " (" & p.Machine & ")"
            seen(address.ToString()) = DateTime.UtcNow
        ElseIf p.Kind = 2 Then
            Dim animation As New SolidCraft.AppGags.NudgeAnimation(host)
        Else
            Dim toast As New Form(), accept As New Button(), decline As New Button(), label As New Label()
            toast.Text = "Send a part" : toast.Size = New Drawing.Size(460, 160)
            label.Text = p.Sender & " wants to send you " & LanPacket.SafeName(p.Filename) & "."
            label.Dock = DockStyle.Top : label.Height = 60
            accept.Text = "Accept" : accept.DialogResult = DialogResult.OK : accept.Dock = DockStyle.Bottom
            decline.Text = "Decline" : decline.DialogResult = DialogResult.Cancel : decline.Dock = DockStyle.Bottom
            toast.Controls.Add(label) : toast.Controls.Add(accept) : toast.Controls.Add(decline)
            If toast.ShowDialog(host) = DialogResult.OK Then
                Dim folder As String = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Personal), "SolidCraft XP\My Received Files")
                Directory.CreateDirectory(folder)
                Dim file As String = Path.Combine(folder, Guid.NewGuid().ToString("N") & "-" & LanPacket.SafeName(p.Filename))
                Dim output As New FileStream(file, FileMode.CreateNew, FileAccess.Write)
                Try
                    output.Write(p.Data, 0, p.Data.Length)
                Finally
                    output.Close()
                End Try
                LastReceived = file
                If MessageBox.Show(host, "Open the received part?", "Send a part", MessageBoxButtons.YesNo) = DialogResult.Yes Then host.OpenPart(file)
            End If
            toast.Dispose()
        End If
    End Sub
    Public Sub Send(ByVal address As String, ByVal kind As Byte)
        If Not Enabled Then Throw New InvalidOperationException("Messenger on your network is off.")
        Dim ip As IPAddress = IPAddress.Parse(address)
        If Not LanPacket.PrivateAddress(ip) And Not ip.Equals(IPAddress.Loopback) Then Throw New InvalidOperationException()
        Dim session As Session
        SyncLock gate
            session = current
        End SyncLock
        Dim p As LanPacket = Packet(session, kind)
        If kind = 3 Then
            Dim part As PartWindow = host.TryPart()
            If part Is Nothing Then Return
            p.Filename = part.Model.Title & ".scxp"
            Dim file As String = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString() & ".scxp")
            Try
                PartFile.Save(part.Model, file)
                If New FileInfo(file).Length > LanPacket.Limit Then Throw New InvalidDataException("Parts must be no larger than 1 MB.")
                p.Data = System.IO.File.ReadAllBytes(file)
            Finally
                If System.IO.File.Exists(file) Then System.IO.File.Delete(file)
            End Try
        End If
        Dim job As New SendJob()
        job.Packet = p : job.Address = ip
        Dim worker As New Thread(AddressOf job.Run)
        worker.IsBackground = True : worker.Start()
    End Sub
    Private Class SendJob
        Public Packet As LanPacket
        Public Address As IPAddress
        Public Sub Run()
            Try
                SendPacket()
            Catch ex As Exception
                ' An unreachable peer must not interrupt editing.
            End Try
        End Sub
        Private Sub SendPacket()
            Dim client As New TcpClient()
            Try
                Dim pending As IAsyncResult = client.BeginConnect(Address, 9899, Nothing, Nothing)
                If Not pending.AsyncWaitHandle.WaitOne(2000, False) Then Throw New IOException("The computer did not answer.")
                client.EndConnect(pending) : client.SendTimeout = 3000
                Packet.Write(client.GetStream())
            Finally
                client.Close()
            End Try
        End Sub
    End Class
End Class
