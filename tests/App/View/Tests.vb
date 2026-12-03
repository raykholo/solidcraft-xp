Option Strict On
Imports System
Public Class ViewTests
    Private count As Integer
    Private Sub Check(ByVal ok As Boolean)
        count += 1
        If Not ok Then Throw New Exception("Check " & count & " failed")
    End Sub
    <Test()> Public Sub FrontFaceUsesModelIds()
        Dim vertices() As Double = New Double() {-1, -1, -1, 1, -1, -1, 0, 1, -1, -1, -1, 1, 1, -1, 1, 0, 1, 1}
        Dim triangles() As Integer = New Integer() {0, 1, 2, 3, 4, 5}
        Check(ViewMath.FrontFace(vertices, triangles, New Integer() {42, 73}) = 73)
        Check(ViewMath.FrontFace(vertices, New Integer() {3, 4, 5, 0, 1, 2}, New Integer() {73, 42}) = 73)
        Check(ViewMath.FrontFace(vertices, triangles, New Integer() {}) = 1)
        Check(ViewMath.FrontFace(vertices, New Integer() {2, 1, 0}, New Integer() {42}) = -1)
    End Sub
    <Test()> Public Sub FeatureEdges()
        Dim v() As Double = New Double() {0, 0, 0, 1, 0, 0, 0, 1, 0, 0, -1, 0}
        Dim t() As Integer = New Integer() {0, 1, 2, 1, 0, 3}
        Check(ViewMath.Edges(v, t).Length = 8)
        v(11) = 0.2
        Check(ViewMath.Edges(v, t).Length = 8)
        v(11) = 1
        Check(ViewMath.Edges(v, t).Length = 10)
        Check(ViewMath.Edges(v, New Integer() {0, 1, 2}).Length = 6)
    End Sub
    <Test()> Public Sub ViewMathChecks()
        Dim q() As Double = ViewMath.Trackball(0, 0, 0.5, 0)
        Check(Math.Abs(q(3) * q(3) + ViewMath.Dot(q, q) - 1) < 0.00000001)
        Dim v() As Double = ViewMath.Transform(ViewMath.Matrix(q), 0, 0, 1)
        Check(Math.Abs(v(0) - 0.5) < 0.00000001)
        Check(Math.Abs(v(2) - Math.Sqrt(0.75)) < 0.00000001)
        q = ViewMath.Trackball(0, 0, 0, 0)
        Check(q(3) = 1)
        Dim vertices() As Double = New Double() {0, 0, 0, 1, 0, 0, 0, 1, 0, 0, 0, 1}
        Dim normals() As Double = ViewMath.Normals(vertices, New Integer() {0, 1, 2, 0, 3, 1})
        Check(normals(2) = 1 And normals(10) = 1 And normals(11) = 0)
        Dim b() As Double = ViewMath.FitBounds(vertices, 800, 600)
        Check(b(0) = 0.5 And b(1) = 0.5 And b(2) = 0.5)
        Check(b(3) * Math.Sqrt(0.75) <= 240.0000001)
        Check(Math.Abs(ViewMath.HillHeight(0, 0) - (0.18 * Math.Sin(0.4) + 0.07 * Math.Sin(1.2))) < 0.00000001)
        Dim c() As Double = ViewMath.Clouds(), d() As Double = ViewMath.Clouds(), i As Integer
        For i = 0 To c.Length - 1
            Check(c(i) = d(i))
        Next
        Dim ring() As Double = ViewMath.PipeRing(New Double() {0, 0, 0}, New Double() {0, 0, 10}, 2, 12)
        For i = 0 To 11
            Check(Math.Abs(ring(i * 6) ^ 2 + ring(i * 6 + 1) ^ 2 - 4) < 0.0000001)
            Check(ring(i * 6 + 2) = 0 And ring(i * 6 + 5) = 10)
        Next
        Dim edge() As Integer = ViewMath.Edges(New Double() {0, 0, 0, 1, 0, 0, 1, 1, 0, 0, 1, 0}, New Integer() {0, 1, 2, 0, 2, 3})
        Check(edge.Length = 8)
        Dim smooth() As Double = ViewMath.Normals(New Double() {0, 0, 0, 1, 0, 0, 0, 1, 0, 0, -1, 0.2}, New Integer() {0, 1, 2, 1, 0, 3})
        Check(smooth(1) > 0 And smooth(2) > 0.98)
        Dim grass() As Double = ViewMath.Grass(0.1)
        Check(grass(1) > grass(0) And grass(1) > grass(2))

    End Sub
End Class
