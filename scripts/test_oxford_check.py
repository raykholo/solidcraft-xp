#!/usr/bin/env python3
"""Small regression tests for the serial-comma detector."""
import importlib.util
from pathlib import Path
import unittest

spec = importlib.util.spec_from_file_location('oxford', Path(__file__).with_name('oxford-check.py'))
oxford = importlib.util.module_from_spec(spec)
spec.loader.exec_module(oxford)


class OxfordTests(unittest.TestCase):
    def test_missing(self):
        for conjunction in ('and', 'or'):
            self.assertEqual(len(list(oxford.hits('alpha, beta ' + conjunction + ' gamma'))), 1)

    def test_correct(self):
        for text in ('alpha',
                     'alpha and beta',
                     'alpha, beta, and gamma', 'alpha, beta, or gamma'):
            self.assertEqual(list(oxford.hits(text)), [])

    def test_vb_and_xml(self):
        text = 'alpha, beta ' + 'and gamma'
        self.assertEqual(len(list(oxford.hits('Text = "' + text + '"'))), 1)
        self.assertEqual(len(list(oxford.hits('<topic>' + text + '</topic>'))), 1)


if __name__ == '__main__':
    unittest.main()
