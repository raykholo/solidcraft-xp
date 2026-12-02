Imports System
Imports System.IO
Imports System.Threading
Imports System.Windows.Forms
Public Module Program
    <STAThread()> Public Sub Main()
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException)
        AddHandler Application.ThreadException, AddressOf ThreadFailed
        AddHandler AppDomain.CurrentDomain.UnhandledException, AddressOf DomainFailed
        Try
            Application.Run(New MainWindow())
        Catch ex As Exception
            ReportException(ex)
        End Try
    End Sub

    Private Sub ThreadFailed(ByVal sender As Object, ByVal e As ThreadExceptionEventArgs)
        ReportException(e.Exception)
    End Sub

    Private Sub DomainFailed(ByVal sender As Object, ByVal e As UnhandledExceptionEventArgs)
        ReportException(e.ExceptionObject)
    End Sub

    Private Sub ReportException(ByVal failure As Object)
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
        MessageBox.Show("SolidCraft XP encountered a problem." & vbCrLf & detail, "SolidCraft XP", MessageBoxButtons.OK, MessageBoxIcon.Error)
    End Sub
End Module
