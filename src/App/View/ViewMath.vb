Option Explicit On
Option Strict On
Imports System
Imports System.Collections

Public Enum ShadingMode
    Wireframe
    Flat
    Smooth
    ShadedWithEdges
End Enum

Public Class ViewMath
    ' Identify the front-facing plane from model geometry, independently of GL picking.
    Public Shared Function FrontFace(ByVal vertices() As Double, ByVal triangles() As Integer, ByVal ids() As Integer) As Integer
        Dim best As Double = Double.MinValue, result As Integer = -1, i As Integer
        For i = 0 To triangles.Length \ 3 - 1
            Dim normal() As Double = Facet(vertices, triangles, i)
            If normal(2) > 0.999999 Then
                Dim z As Double = (vertices(triangles(i * 3) * 3 + 2) + vertices(triangles(i * 3 + 1) * 3 + 2) + vertices(triangles(i * 3 + 2) * 3 + 2)) / 3
                If z > best Then
                    best = z : result = i
                    If i < ids.Length Then result = ids(i)
                End If
            End If
        Next
        Return result
    End Function
    Public Shared Function Unit(ByVal a() As Double) As Double()
        Dim n As Double = Math.Sqrt(a(0) * a(0) + a(1) * a(1) + a(2) * a(2))
        If n < 0.000000000001 Then Return New Double() {0, 0, 1}
        Return New Double() {a(0) / n, a(1) / n, a(2) / n}
    End Function
    Public Shared Function Cross(ByVal a() As Double, ByVal b() As Double) As Double()
        Return New Double() {a(1) * b(2) - a(2) * b(1), a(2) * b(0) - a(0) * b(2), a(0) * b(1) - a(1) * b(0)}
    End Function
    Public Shared Function Dot(ByVal a() As Double, ByVal b() As Double) As Double
        Return a(0) * b(0) + a(1) * b(1) + a(2) * b(2)
    End Function
    Public Shared Function Ball(ByVal x As Double, ByVal y As Double) As Double()
        Dim d As Double = x * x + y * y
        If d > 1 Then Return Unit(New Double() {x, y, 0})
        Return New Double() {x, y, Math.Sqrt(1 - d)}
    End Function
    Public Shared Function Trackball(ByVal x As Double, ByVal y As Double, ByVal xx As Double, ByVal yy As Double) As Double()
        Dim a() As Double = Ball(x, y), b() As Double = Ball(xx, yy)
        Dim c() As Double = Cross(a, b)
        Dim w As Double = 1 + Dot(a, b)
        If w < 0.00000001 Then
            c = Unit(Cross(a, New Double() {0, 1, 0}))
            Return New Double() {c(0), c(1), c(2), 0}
        End If
        Dim n As Double = Math.Sqrt(Dot(c, c) + w * w)
        Return New Double() {c(0) / n, c(1) / n, c(2) / n, w / n}
    End Function
    Public Shared Function Multiply(ByVal a() As Double, ByVal b() As Double) As Double()
        Dim c() As Double = Cross(a, b)
        Return New Double() {a(3) * b(0) + b(3) * a(0) + c(0), a(3) * b(1) + b(3) * a(1) + c(1), a(3) * b(2) + b(3) * a(2) + c(2), a(3) * b(3) - Dot(a, b)}
    End Function
    Public Shared Function Matrix(ByVal q() As Double) As Double()
        Dim x As Double = q(0), y As Double = q(1), z As Double = q(2), w As Double = q(3)
        Return New Double() {1 - 2 * (y * y + z * z), 2 * (x * y + z * w), 2 * (x * z - y * w), 0, 2 * (x * y - z * w), 1 - 2 * (x * x + z * z), 2 * (y * z + x * w), 0, 2 * (x * z + y * w), 2 * (y * z - x * w), 1 - 2 * (x * x + y * y), 0, 0, 0, 0, 1}
    End Function
    Public Shared Function Transform(ByVal m() As Double, ByVal x As Double, ByVal y As Double, ByVal z As Double) As Double()
        Return New Double() {m(0) * x + m(4) * y + m(8) * z, m(1) * x + m(5) * y + m(9) * z, m(2) * x + m(6) * y + m(10) * z}
    End Function
    Public Shared Function Facet(ByVal v() As Double, ByVal t() As Integer, ByVal f As Integer) As Double()
        Dim a As Integer = t(f * 3) * 3, b As Integer = t(f * 3 + 1) * 3, c As Integer = t(f * 3 + 2) * 3
        Return Unit(Cross(New Double() {v(b) - v(a), v(b + 1) - v(a + 1), v(b + 2) - v(a + 2)}, New Double() {v(c) - v(a), v(c + 1) - v(a + 1), v(c + 2) - v(a + 2)}))
    End Function
    ' Corner normals, deliberately not one normal per vertex: a cube must stay sharp.
    Public Shared Function Normals(ByVal v() As Double, ByVal t() As Integer) As Double()
        Dim result(t.Length * 3 - 1) As Double
        Dim faces(t.Length \ 3 - 1)() As Double
        Dim adjacency As New Hashtable(), i As Integer, j As Integer, k As Integer
        For i = 0 To faces.Length - 1
            faces(i) = Facet(v, t, i)
            For k = 0 To 2
                Dim id As Integer = t(i * 3 + k)
                If Not adjacency.ContainsKey(id) Then adjacency.Add(id, New ArrayList())
                CType(adjacency(id), ArrayList).Add(i)
            Next
        Next
        For i = 0 To t.Length - 1
            Dim sum() As Double = New Double() {0, 0, 0}
            For Each item As Object In CType(adjacency(t(i)), ArrayList)
                j = CInt(item)
                If Dot(faces(i \ 3), faces(j)) >= Math.Cos(Math.PI / 6) - 0.00000001 Then
                    For k = 0 To 2
                        sum(k) += faces(j)(k)
                    Next
                End If
            Next
            sum = Unit(sum)
            For k = 0 To 2
                result(i * 3 + k) = sum(k)
            Next
        Next
        Return result
    End Function
    Public Shared Function HillHeight(ByVal x As Double, ByVal z As Double) As Double
        Return 0.18 * Math.Sin(1.3 * x + 0.4) + 0.07 * Math.Sin(3.1 * x + 1.2) - 0.25 * z * z
    End Function
    Public Shared Function Grass(ByVal h As Double) As Double()
        Dim a As Double = Math.Max(0, Math.Min(1, (h + 0.5) / 0.75))
        Return New Double() {(79 + 61 * a) / 255, (154 + 49 * a) / 255, (46 + 28 * a) / 255}
    End Function
    Public Shared Function Clouds() As Double()
        Dim r As New Random(2002), a(8) As Double, i As Integer
        For i = 0 To 2
            a(i * 3) = -0.8 + i * 0.7 + r.NextDouble() * 0.1
            a(i * 3 + 1) = 0.55 + r.NextDouble() * 0.25
            a(i * 3 + 2) = 0.16 + r.NextDouble() * 0.06
        Next
        Return a
    End Function
    ' Bounding sphere gives rotation-independent fit with 20 percent margin.
    Public Shared Function FitBounds(ByVal v() As Double, ByVal width As Double, ByVal height As Double) As Double()
        If v.Length = 0 Then Return New Double() {0, 0, 0, 1}
        Dim lo() As Double = New Double() {v(0), v(1), v(2)}, hi() As Double = CType(lo.Clone(), Double())
        Dim i As Integer, k As Integer
        For i = 0 To v.Length - 1 Step 3
            For k = 0 To 2
                lo(k) = Math.Min(lo(k), v(i + k)) : hi(k) = Math.Max(hi(k), v(i + k))
            Next
        Next
        Dim c() As Double = New Double() {(lo(0) + hi(0)) / 2, (lo(1) + hi(1)) / 2, (lo(2) + hi(2)) / 2, 1}
        Dim radius As Double
        For k = 0 To 2
            radius += (hi(k) - lo(k)) * (hi(k) - lo(k)) / 4
        Next
        c(3) = 0.4 * Math.Max(1, Math.Min(width, height)) / Math.Max(0.001, Math.Sqrt(radius))
        Return c
    End Function
    Public Shared Function PipeRing(ByVal a() As Double, ByVal b() As Double, ByVal radius As Double, ByVal segments As Integer) As Double()
        Dim axis() As Double = Unit(New Double() {b(0) - a(0), b(1) - a(1), b(2) - a(2)})
        Dim helper() As Double = New Double() {0, 0, 1}
        If Math.Abs(axis(2)) > 0.9 Then helper = New Double() {0, 1, 0}
        Dim u() As Double = Unit(Cross(axis, helper)), v() As Double = Cross(axis, u)
        Dim result(segments * 6 - 1) As Double, i As Integer, k As Integer
        For i = 0 To segments - 1
            For k = 0 To 2
                Dim d As Double = radius * (u(k) * Math.Cos(i * 2 * Math.PI / segments) + v(k) * Math.Sin(i * 2 * Math.PI / segments))
                result(i * 6 + k) = a(k) + d : result(i * 6 + 3 + k) = b(k) + d
            Next
        Next
        Return result
    End Function
    Public Shared Function Edges(ByVal v() As Double, ByVal t() As Integer) As Integer()
        Dim map As New Hashtable(), result As New ArrayList()
        Dim i As Integer, k As Integer
        For i = 0 To t.Length - 1 Step 3
            For k = 0 To 2
                Dim a As Integer = t(i + k), b As Integer = t(i + (k + 1) Mod 3)
                Dim key As String = Math.Min(a, b).ToString() & ":" & Math.Max(a, b).ToString()
                If Not map.ContainsKey(key) Then map.Add(key, New ArrayList())
                CType(map(key), ArrayList).Add(i \ 3)
            Next
        Next
        For Each key As Object In map.Keys
            Dim faces As ArrayList = CType(map(key), ArrayList)
            Dim keep As Boolean = faces.Count <> 2
            If faces.Count = 2 Then keep = Dot(Facet(v, t, CInt(faces(0))), Facet(v, t, CInt(faces(1)))) < Math.Cos(Math.PI / 6)
            If keep Then
                Dim parts() As String = CStr(key).Split(":"c)
                result.Add(Integer.Parse(parts(0))) : result.Add(Integer.Parse(parts(1)))
            End If
        Next
        Return CType(result.ToArray(GetType(Integer)), Integer())
    End Function
End Class
