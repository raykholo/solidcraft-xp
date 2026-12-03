Imports System
Imports System.IO
Imports System.Threading
Imports System.Windows.Forms
Public Module Program
    Public MainShell As MainWindow
    Public RecoveredPart As PartWindow
    <STAThread()> Public Sub Main()
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException)
        AddHandler Application.ThreadException, AddressOf ThreadFailed
        AddHandler AppDomain.CurrentDomain.UnhandledException, AddressOf DomainFailed
        Try
            Dim arg As String
            For Each arg In Environment.GetCommandLineArgs()
                If arg.ToUpperInvariant() = "/TABLET" Then TabletEdition.Enabled = True
            Next
            MainShell = New MainWindow()
            AddHandler MainShell.Shown, AddressOf OpenMedia
            If TabletEdition.Enabled Then MainShell.Tablet = New TabletEdition(MainShell)
            Application.Run(MainShell)
        Catch ex As Exception
            ReportException(ex)
        End Try
    End Sub

    Private Sub OpenMedia(ByVal sender As Object, ByVal e As EventArgs)
        Dim argument As String
        For Each argument In Environment.GetCommandLineArgs()
        If String.Compare(argument, "/MEDIA", True) = 0 Then
            Dim window As New MediaWindow()
            window.Show(MainShell)
        End If
        Next
    End Sub

    Private Sub ThreadFailed(ByVal sender As Object, ByVal e As ThreadExceptionEventArgs)
        ReportException(e.Exception)
    End Sub

    Private Sub DomainFailed(ByVal sender As Object, ByVal e As UnhandledExceptionEventArgs)
        ReportException(e.ExceptionObject)
    End Sub

    Private Function TryException(ByVal failure As Object) As Exception
        If TypeOf failure Is Exception Then Return CType(failure, Exception)
        Return New Exception(Convert.ToString(failure))
    End Function
    Public Sub ReportException(ByVal failure As Object)
        Dim detail As String = "Unknown exception."
        If Not failure Is Nothing Then detail = failure.ToString()
        Try
            Dim folder As String = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SolidCraft XP")
            Directory.CreateDirectory(folder)
            Dim writer As New StreamWriter(Path.Combine(folder, "crash.log"), True)
            Try
                writer.WriteLine(DateTime.Now.ToString("s"))
                writer.WriteLine(detail)
            Finally
                writer.Close()
            End Try
        Catch ex As Exception
            ' A full disk must not send reporting back into the exception handler.
        End Try
        If Not MainShell Is Nothing AndAlso Not MainShell.GagHost Is Nothing Then
            MainShell.GagHost.ShowCrash(TryException(failure))
            RecoveredPart = MainShell.TryPart()
        Else
            Dim dialog As New SolidCraft.AppGags.CrashDialog(detail, True)
            dialog.ShowDialog()
        End If
    End Sub
End Module
