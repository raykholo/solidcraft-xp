#!/usr/bin/env python3
"""Lexically check the VB 7.1 subset. Strings/comments retain line positions."""
import re
import sys
from pathlib import Path

RULES = [r'\(\s*Of\b', r'\b(?:Using|IsNot|Continue|TryCast|Partial|Operator|Custom\s+Event|UInteger|ULong|UShort|SByte|Nullable|Async|Await|NameOf)\b', r'\b(?:Global|My)\s*\.', r'\?', r'\bFrom\s*\{', r'\b(?:System\.)?(?:Collections\.Generic|Linq|Threading\.Tasks)\b', r'\b(?:ToolStrip\w*|MenuStrip|StatusStrip|ContextMenuStrip|DataGridView|TableLayoutPanel|FlowLayoutPanel|BackgroundWorker|WebBrowser|SplitContainer)\b', r'\b(?:From\s+\w+\s+In|Select\s+Function)\b', r'(?:=|Return|,)\s*(?:Function|Sub)\s*\(', r'=\s*<\w']

def strip(source):
    return re.sub(r'"(?:""|[^"\n])*"|\'.*|(?im:^\s*Rem\s.*)', lambda m: ' ' * len(m[0]), source)

def findings(source):
    code = strip(source)
    found = []
    for rule in RULES:
        for m in re.finditer(rule, code, re.I):
            found.append((code.count('\n', 0, m.start())+1, m[0]))
    for m in re.finditer(r'\$"', source):
        if code[m.start()] == '$': found.append((code.count('\n',0,m.start())+1,'interpolation'))
    # A statement If may put its condition in parentheses. Only commas at
    # the outer call depth make this the newer ternary operator.
    for m in re.finditer(r'\bIf\s*\(', code, re.I):
        depth = 1
        for ch in code[m.end():]:
            if ch == '(' : depth += 1
            if ch == ')' : depth -= 1
            if depth == 0 or ch == '\n': break
            if ch == ',' and depth == 1:
                found.append((code.count('\n', 0, m.start())+1, 'ternary If'))
                break
    lines=code.splitlines()
    for i,line in enumerate(lines):
        if re.search(r'\bProperty\s+\w+\s*(?:\(\s*\))?\s+As\b',line,re.I):
            following='\n'.join(lines[i+1:])
            if not re.match(r'\s*(?:Get|Set)\b',following,re.I): found.append((i+1,'auto-property'))
    return sorted(set(found))

if __name__ == '__main__':
    total=0
    for arg in sys.argv[1:]:
        path=Path(arg)
        for file in sorted(path.rglob('*.vb')) if path.is_dir() else [path]:
            if any(part in ('obj', 'bin') for part in file.parts): continue
            for line,word in findings(file.read_text(encoding='utf-8-sig')):
                print(f'{file}:{line}: VB2003: {word}'); total+=1
    print(f'VB2003: {total} findings')
    sys.exit(bool(total))
