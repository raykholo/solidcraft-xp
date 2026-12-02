Imports System
Imports System.Reflection
<AttributeUsage(AttributeTargets.Method)> Public Class TestAttribute
    Inherits Attribute
End Class
Public Module Runner
    Public Function Main() As Integer
        Dim count As Integer = 0, failures As Integer = 0
        Dim start As DateTime = DateTime.UtcNow
        Dim t As Type, m As MethodInfo
        For Each t In Assembly.GetExecutingAssembly().GetTypes()
            For Each m In t.GetMethods()
                If m.GetCustomAttributes(GetType(TestAttribute), False).Length > 0 Then
                    count += 1
                    Try
                        m.Invoke(Activator.CreateInstance(t), Nothing)
                        Console.Write(".")
                    Catch ex As Exception
                        failures += 1
                        Console.WriteLine("F " & t.Name & "." & m.Name & ": " & ex.GetBaseException().Message)
                    End Try
                End If
            Next
        Next
        Console.WriteLine()
        Console.WriteLine("Tests run: " & count & ", Failures: " & failures & ", Time: " & (DateTime.UtcNow - start).TotalSeconds.ToString("0.000", Globalization.CultureInfo.InvariantCulture) & " seconds")
        Return failures
    End Function
End Module
