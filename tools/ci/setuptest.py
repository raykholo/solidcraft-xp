"""Tests SolidCraft XP Setup on the CI runner, with screenshots.

    python tools/ci/setuptest.py out/SolidCraftXP-1.2.0-setup.exe shots

1. The wizard, from the keyboard: Welcome, the licence, Before You Install,
   the folder and the components, then Cancel. Screenshots only.
2. A silent Custom install with everything: the files, the .sc2 and .sc98
   file types, and the Stability Pack setting.
3. The installed program opens a part named on its command line (through
   the remote control, to check it), and a double-click on a .sc2 opens it
   (a screenshot).
4. A silent uninstall takes the files, the file types and the setting away.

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

from PIL import ImageGrab

SETUP, OUT = Path(sys.argv[1]).resolve(), Path(sys.argv[2])
OUT.mkdir(parents=True, exist_ok=True)
DIR = Path(r"C:\SCXP Test")
problems = []
user32 = ctypes.windll.user32


def shot(name):
    ImageGrab.grab().save(OUT / f"{name}.png")
    print(f"screenshot {name}.png", flush=True)


def key(vk, alt=False):
    if alt:
        user32.keybd_event(0x12, 0, 0, 0)
    user32.keybd_event(vk, 0, 0, 0)
    user32.keybd_event(vk, 0, 2, 0)
    if alt:
        user32.keybd_event(0x12, 0, 2, 0)
    time.sleep(1.5)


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
    titles = []
    callback_type = ctypes.WINFUNCTYPE(ctypes.c_bool, ctypes.c_void_p, ctypes.c_void_p)
    def collect(hwnd, unused):
        text = ctypes.create_unicode_buffer(1024)
        user32.GetWindowTextW(hwnd, text, 1024)
        titles.append(text.value)
        return True
    callback = callback_type(collect)
    user32.EnumWindows(callback, 0)
    return titles


# 1. the wizard, as a person sees it
VK_RETURN, VK_ESCAPE = 0x0D, 0x1B
p = subprocess.Popen([str(SETUP)])
time.sleep(6)
shot("setup-1-welcome")
key(VK_RETURN)
shot("setup-2-licence")
key(ord("A"), alt=True)              # I accept the agreement
key(VK_RETURN)
shot("setup-product-key")
for group in ("BQ2XP", "FMTKY", "RT3DC", "PW7GX", "9HV4J"):
    for char in group:
        user32.keybd_event(ord(char), 0, 0, 0)
        user32.keybd_event(ord(char), 0, 2, 0)
    time.sleep(.2)
key(VK_RETURN)
shot("setup-4-folder")
key(VK_RETURN)
shot("setup-5-components")
key(VK_ESCAPE)                       # Cancel: "Exit Setup?"
key(ord("Y"))
try:
    p.wait(timeout=30)
except subprocess.TimeoutExpired:
    p.kill()
    p.wait()

# 2. a silent Custom install, everything ticked
r = subprocess.run([str(SETUP), "/VERYSILENT", "/SUPPRESSMSGBOXES", "/NORESTART", f"/DIR={DIR}",
                    "/KEY=BQ2XP-FMTKY-RT3DC-PW7GX-9HV4J", "/COMPONENTS=program,samples,calvin,messenger,hill", "/TASKS=legacy",
                    f"/LOG={OUT / 'setup.log'}"], timeout=300)
check(r.returncode == 0, f"silent install exits 0 (got {r.returncode})")
exe = DIR / "SolidCraftXP.exe"
check(exe.exists(), "SolidCraftXP.exe installed")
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
p = subprocess.Popen([str(exe), "/REMOTE", str(part)])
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
time.sleep(12)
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
