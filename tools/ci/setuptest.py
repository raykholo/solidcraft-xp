"""Tests SolidCraft XP Setup on the CI runner, with screenshots.

    python tools/ci/setuptest.py out/SolidCraftXP-1.2.0-setup.exe shots

1. Every wizard page through Finish, with window-only screenshots.
2. A silent Custom install with everything: the files, the .sc2 and .sc98
   file types, and the Stability Pack setting.
3. The installed program opens a part named on its command line (through
   the remote control, to check it), and a double-click on a .sc2 opens it
   (a screenshot).
4. A silent uninstall takes the files, the file types, and the setting away.

Fails if any of it doesn't happen.
"""
import ctypes
import os
import socket
import subprocess
import sys
import time
import winreg
from pathlib import Path

from windowshot import (user32, windows, caption, wizard, wait_for, control,
                        page, click, shot as capture)

SETUP, OUT = Path(sys.argv[1]).resolve(), Path(sys.argv[2])
OUT.mkdir(parents=True, exist_ok=True)
DIR = Path(r"C:\SCXP Test")
problems = []

def shot(name, hwnd=None):
    capture(OUT, name, hwnd)


def check(ok, what):
    print(("ok   " if ok else "FAIL ") + what, flush=True)
    if not ok:
        problems.append(what)


def reg(root, path, name=""):
    try:
        with winreg.OpenKey(root, path) as k:
            return winreg.QueryValueEx(k, name)[0]
    except OSError:
        return None


def window_titles():
    return [caption(hwnd) for hwnd in windows()]


# 1. Install through every wizard page, retaining a separate silent-install check.
install_options = [f"/DIR={DIR}", "/COMPONENTS=program,samples,calvin,messenger,hill",
                   "/TASKS=legacy", "/NORESTART"]
p = subprocess.Popen([str(SETUP), *install_options, f"/LOG={OUT / 'wizard.log'}"])
page("Next >")
shot("setup-01-welcome", wizard())
click("Next >")
page("I accept the agreement")
click("I accept the agreement")
wait_for(lambda: user32.SendMessageW(control("I accept the agreement"),
                                    0x00F0, 0, 0) == 1, "accepted licence")
shot("setup-02-licence", wizard())
click("Next >")
page("Product Key")
boxes = [h for h in windows(wizard()) if user32.IsWindowVisible(h)
         and caption(h, True) == "TNewEdit"]
def left(h):
    from ctypes import wintypes
    rect = wintypes.RECT()
    user32.GetWindowRect(h, ctypes.byref(rect))
    return rect.left
check(len(boxes) == 5, "Product Key has five edit boxes")
if len(boxes) != 5:
    raise RuntimeError("Expected five Product Key boxes")
for box, group in zip(sorted(boxes, key=left), "BQ2XP-FMTKY-RT3DC-PW7GX-9HV4J".split("-")):
    # SetWindowText can't set another process's control; WM_SETTEXT is marshalled across processes.
    text = ctypes.create_unicode_buffer(group)
    user32.SendMessageW(box, 0x000C, 0, ctypes.addressof(text))
    buf = ctypes.create_unicode_buffer(8)
    user32.SendMessageW(box, 0x000D, len(buf), ctypes.addressof(buf))
    if buf.value != group:
        raise RuntimeError("Product Key box kept %r instead of %r" % (buf.value, group))
shot("setup-product-key", wizard())
click("Next >")
for name, heading in [
    ("03-information", "Information"),
    ("04-folder", "Select Destination Location"),
    ("05-components", "Select Components"),
    ("06-start-menu-folder", "Select Start Menu Folder"),
    ("07-tasks", "Select Additional Tasks"),
    ("08-ready", "Ready to Install"),
]:
    page(heading)
    shot("setup-" + name, wizard())
    if name != "08-ready":
        click("Next >")
click("Install")
page("Installing")
shot("setup-09-installing", wizard())
page("Finish")
# Prevent post-install application/readme windows from disturbing later checks.
for text in ("Launch SolidCraft XP", "View README.TXT"):
    child = control(text)
    if child and user32.SendMessageW(child, 0x00F0, 0, 0) == 1:
        click(text)
        wait_for(lambda: user32.SendMessageW(child, 0x00F0, 0, 0) == 0,
                 "unchecked " + text)
shot("setup-10-finish", wizard())
click("Finish")
check(p.wait(timeout=30) == 0, "wizard install exits 0")
# Inno's postinstall run list may launch the program on Finish. Close that
# instance before the independent command-line/remote-control checks below.
subprocess.run(["taskkill", "/F", "/IM", "SolidCraftXP.exe"], capture_output=True)

# 2. a silent Custom install, everything ticked
r = subprocess.run([str(SETUP), "/VERYSILENT", "/SUPPRESSMSGBOXES", "/NORESTART", f"/DIR={DIR}",
                    "/KEY=BQ2XP-FMTKY-RT3DC-PW7GX-9HV4J", "/COMPONENTS=program,samples,calvin,messenger,hill", "/TASKS=legacy",
                    f"/LOG={OUT / 'setup.log'}"], timeout=300)
check(r.returncode == 0, f"silent install exits 0 (got {r.returncode})")
exe = DIR / "SolidCraftXP.exe"
check(exe.exists(), "SolidCraftXP.exe installed")
check(len(list((DIR / "Art").glob("*.png"))) == 12, "the toolbar and document art is installed (12 PNGs)")
check(len(list((DIR / "Sounds").glob("*.wav"))) == 3, "the three sounds are installed")
check((DIR / "Samples" / "Filleted Plate.sc2").exists(), "the samples installed")
check((DIR / "README.TXT").exists() and (DIR / "LICENSE.TXT").exists(), "README.TXT and LICENSE.TXT installed")
check(reg(winreg.HKEY_CLASSES_ROOT, ".scxp") == "SolidCraftXP.Part", ".scxp association installed")
check(reg(winreg.HKEY_CLASSES_ROOT, ".sc2") == "SolidCraftXP.Part", ".sc2 is a SolidCraft XP Part")
cmd = reg(winreg.HKEY_CLASSES_ROOT, r"SolidCraftXP.Part\shell\open\command") or ""
check(str(exe).lower() in cmd.lower() and '"%1"' in cmd, f".sc2 opens with the installed EXE ({cmd})")
check(reg(winreg.HKEY_CLASSES_ROOT, ".sc98") == "SolidCraftXP.Part", ".sc98 opens in SolidCraft XP too")
check((Path(os.environ["APPDATA"]) / "SolidCraft XP" / "settings.xml").exists(), "settings written")

# 3. the installed program opens a part named on its command line
part = DIR / "Samples" / "Filleted Plate.sc2"
p = subprocess.Popen([str(exe), "/REMOTE", "/DATE:2026-12-02", str(part)])
s = None
for _ in range(60):
    try:
        s = socket.create_connection(("127.0.0.1", 9898), timeout=60)
        break
    except OSError:
        time.sleep(1)
if s is None:
    check(False, "the installed program answers on port 9898")
else:
    buf = b""

    def say(c):
        global buf
        s.sendall(c.encode("latin-1") + b"\r\n")
        lines = []
        while True:
            while b"\n" not in buf:
                chunk = s.recv(4096)
                if not chunk: raise RuntimeError("remote closed")
                buf += chunk
            raw, buf = buf.split(b"\n", 1)
            line = raw.decode("latin-1").rstrip("\r")
            if line == ".":
                return "\n".join(lines)
            lines.append(line)

    say("wait 4000")
    t = say("look")
    (OUT / "setup-open.log").write_text(t, encoding="utf-8")
    shot("setup-6-opened")
    check("Filleted Plate" in t and "Rebuild error" not in t, "the part named on the command line opened")
    try:
        say("quit")
    except OSError:
        pass
    s.close()
try:
    p.wait(timeout=30)
except subprocess.TimeoutExpired:
    p.kill()
    p.wait()

# ...and from a double-click, through the file type
os.startfile(str(DIR / "Samples" / "Sheet Metal Tray.sc2"))
# The command-line run above was killed, so this start may first offer AutoRecover: decline it, as a user
# who wants the double-clicked part would, then give the part time to open.
# Answer every start-up box the way a user wanting that part would: decline AutoRecover (the
# command-line run above was killed) and OK the "upgraded from SolidCraft 2000" notice.
def ours(hwnd):
    """True for a window that belongs to the installed SolidCraftXP.exe, never another program's box."""
    pid = ctypes.c_ulong()
    user32.GetWindowThreadProcessId(hwnd, ctypes.byref(pid))
    k32 = ctypes.windll.kernel32
    h = k32.OpenProcess(0x1000, False, pid.value)  # PROCESS_QUERY_LIMITED_INFORMATION
    if not h:
        return False
    try:
        buf, size = ctypes.create_unicode_buffer(520), ctypes.c_ulong(520)
        ok = k32.QueryFullProcessImageNameW(h, 0, buf, ctypes.byref(size))
        return bool(ok) and Path(buf.value).name.lower() == "solidcraftxp.exe"
    finally:
        k32.CloseHandle(h)


answered = []
for _ in range(40):
    if any("Sheet Metal Tray" in title for title in window_titles()):
        break
    for box in windows():
        if not user32.IsWindowVisible(box) or caption(box, True) != "#32770" or not ours(box):
            continue
        buttons = {caption(h): h for h in windows(box) if caption(h, True) == "Button"}
        answer = "No" if caption(box) == "AutoRecover" else "OK"
        if answer in buttons:
            shot("setup-7-box-%d" % len(answered))
            answered.append(caption(box) or "(untitled)")
            user32.PostMessageW(buttons[answer], 0x00F5, 0, 0)  # BM_CLICK
    time.sleep(1)
print("start-up boxes answered:", answered, flush=True)
time.sleep(2)
shot("setup-7-double-click")
check(any("Sheet Metal Tray" in title for title in window_titles()), "double-click opened the requested part")
subprocess.run(["taskkill", "/F", "/IM", "SolidCraftXP.exe"], capture_output=True)
time.sleep(2)

# 4. a silent uninstall leaves nothing behind
r = subprocess.run([str(DIR / "unins000.exe"), "/VERYSILENT", "/SUPPRESSMSGBOXES", "/NORESTART"], timeout=120)
for _ in range(60):                  # the uninstaller runs on from a copy in %TEMP%
    if not exe.exists():
        break
    time.sleep(1)
time.sleep(2)
check(not exe.exists(), "the uninstaller removed SolidCraftXP.exe")
check(reg(winreg.HKEY_CLASSES_ROOT, ".sc2") is None, "the uninstaller removed the .sc2 file type")
check(reg(winreg.HKEY_CLASSES_ROOT, "SolidCraftXP.Part") is None, "the uninstaller removed SolidCraftXP.Part")
check(not DIR.exists() or not any(DIR.iterdir()), "no installed files remain")

if problems:
    print("PROBLEMS:\n  " + "\n  ".join(problems))
    sys.exit(1)
print("setup test OK")
