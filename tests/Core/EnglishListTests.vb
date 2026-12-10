Imports System
Public Class EnglishListTests
    Private Function Sides(ByVal mask As Integer) As String
        Dim kernel As Type = GetType(Part).Assembly.GetType("modKernel")
        Return CStr(kernel.GetMethod("SidesText").Invoke(Nothing, New Object() {mask}))
    End Function
    <Test()> Public Sub CardinalitiesAndConjunctions()
        If EnglishList.Join(New String() {}) <> "" Then Throw New Exception("Empty")
        If EnglishList.Join(New String() {"front"}) <> "front" Then Throw New Exception("Single")
        If EnglishList.Join(New String() {"front", "back"}) <> "front and back" Then Throw New Exception("Pair")
        If EnglishList.Join(New String() {"front", "right", "back"}) <> "front, right, and back" Then Throw New Exception("Three")
        If EnglishList.Join(New String() {"a", "b", "c", "d"}, "or") <> "a, b, c, or d" Then Throw New Exception("Four alternatives")
        If Sides(7) <> " front, right, and back" Then Throw New Exception("Side description")
        If Sides(5) <> " front and back" Then Throw New Exception("Two sides")
        If Sides(0) <> Nothing Then Throw New Exception("No sides")
    End Sub
End Class
