"""Draw our ten single-pen digit templates; regenerate DigitTemplates.vb."""
from pathlib import Path
DIGITS = [
[(2,0),(0,2),(0,8),(2,10),(6,10),(8,8),(8,2),(6,0),(2,0)],
[(2,2),(4,0),(4,10)],
[(0,2),(2,0),(6,0),(8,2),(8,4),(0,10),(8,10)],
[(0,0),(8,0),(4,5),(8,6),(8,8),(6,10),(0,10)],
[(6,10),(6,0),(0,6),(8,6)],
[(8,0),(0,0),(0,5),(6,5),(8,7),(8,9),(6,10),(0,10)],
[(8,0),(2,0),(0,4),(0,8),(2,10),(6,10),(8,8),(8,6),(6,4),(0,4)],
[(0,0),(8,0),(2,10)],
[(4,5),(0,2),(2,0),(6,0),(8,2),(4,5),(0,8),(2,10),(6,10),(8,8),(4,5)],
[(8,6),(2,6),(0,4),(0,2),(2,0),(6,0),(8,2),(8,8),(6,10),(0,10)]]
def generate():
    lines=['Option Strict On','Namespace SolidCraft.Core.Tablet','Public Class DigitTemplates',' Public Shared Function GetDigit(ByVal digit As Integer) As Double()','  Select Case digit']
    for i, points in enumerate(DIGITS):
        lines.append('   Case %d : Return New Double() {%s}' % (i, ', '.join(str(v) for p in points for v in p)))
    lines += ['  End Select','  Throw New System.ArgumentOutOfRangeException("digit")',' End Function','End Class','End Namespace']
    Path('src/Core/Tablet/DigitTemplates.vb').write_text('\n'.join(lines)+'\n')
if __name__ == '__main__': generate()
