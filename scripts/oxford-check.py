#!/usr/bin/env python3
"""Check English serial commas in repository text (including VB and XML).

Allow entries are path | exact matched text | reason. Binary files are skipped.
The intentionally broad pattern requires human review of new candidates.
"""
from pathlib import Path
import re
import subprocess

PAT = re.compile(r"\b[\w'-]+, [\w' -]{1,40}? (and|or) [\w'-]+")
ROOT = Path(__file__).resolve().parents[1]


def hits(text):
    for number, line in enumerate(text.splitlines(), 1):
        for match in PAT.finditer(line):
            yield number, match.group()


def main():
    allowed = set()
    for line in (ROOT / 'scripts/oxford-allow.txt').read_text().splitlines():
        if not line.strip() or line.startswith('#'):
            continue
        path, match, reason = (part.strip() for part in line.split(' | ', 2))
        if not reason:
            raise ValueError('Allowlist entries need a reason')
        allowed.add((path, match))
    paths = subprocess.check_output(
        ['git', 'ls-files', '--cached', '--others', '--exclude-standard', '-z'],
        cwd=ROOT).decode().split('\0')
    failures = 0
    for path in sorted(set(paths)):
        if not path or path in {'scripts/oxford-allow.txt', 'COMMIT_MSG.txt'}:
            continue
        try:
            text = (ROOT / path).read_text(encoding='utf-8')
        except (UnicodeError, OSError):
            continue
        for number, match in hits(text):
            if (path, match) not in allowed:
                print(f'{path}:{number}: {match}')
                failures += 1
    print(f'Oxford check: {failures} unreviewed hits; {len(allowed)} allowlist entries')
    return bool(failures)


if __name__ == '__main__':
    raise SystemExit(main())
