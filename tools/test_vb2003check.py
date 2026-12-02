import unittest
from pathlib import Path
from vb2003check import findings
class CheckerTest(unittest.TestCase):
    def test_fixtures(self):
        for p in Path(__file__).with_name('vb2003check-fixtures').glob('*.vb'):
            with self.subTest(p=p): self.assertTrue(findings(p.read_text()))
    def test_quoted_and_comments(self):
        for p in Path(__file__).with_name('vb2003check-fixtures').glob('*.vb'):
            s=p.read_text().strip()
            self.assertFalse(findings("' "+s))
            self.assertFalse(findings('Dim s As String = "'+s.replace('"','""')+'"'))
    def test_legal(self):
        self.assertFalse(findings('Public ReadOnly Property Count() As Integer\nGet\nReturn 1\nEnd Get\nEnd Property'))
if __name__=='__main__': unittest.main()
