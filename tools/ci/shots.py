"""Capture isolated release scenes on Windows: shots.py EXE OUTPUT --setup SETUP.EXE."""
import argparse
import ctypes
from ctypes import wintypes
from pathlib import Path
import subprocess
import time
from smoke import Remote


def main():
    parser = argparse.ArgumentParser(__doc__)
    parser.add_argument('exe', type=Path)
    parser.add_argument('out', type=Path)
    parser.add_argument('--setup', type=Path, required=True)
    args = parser.parse_args()
    from PIL import ImageGrab
    user = ctypes.windll.user32
    user.SetProcessDPIAware()
    console = ctypes.windll.kernel32.GetConsoleWindow()
    if console:
        user.ShowWindow(console, 6)
    user.SetForegroundWindow.argtypes = [wintypes.HWND]
    user.ShowWindow.argtypes = [wintypes.HWND, ctypes.c_int]
    user.GetWindowRect.argtypes = [wintypes.HWND, ctypes.POINTER(wintypes.RECT)]
    user.GetWindowThreadProcessId.argtypes = [wintypes.HWND, ctypes.POINTER(wintypes.DWORD)]
    user.SetWindowPos.argtypes = [wintypes.HWND, wintypes.HWND, ctypes.c_int, ctypes.c_int,
                                 ctypes.c_int, ctypes.c_int, wintypes.UINT]
    callback_type = ctypes.WINFUNCTYPE(wintypes.BOOL, wintypes.HWND, wintypes.LPARAM)

    def windows(pid):
        found = []
        def visit(hwnd, unused):
            process = wintypes.DWORD()
            user.GetWindowThreadProcessId(hwnd, ctypes.byref(process))
            if process.value == pid and user.IsWindowVisible(hwnd):
                found.append(hwnd)
            return True
        user.EnumWindows(callback_type(visit), 0)
        return found

    args.out.mkdir(parents=True, exist_ok=True)
    sample = Path(__file__).resolve().parents[2] / 'samples' / 'Filleted Plate.sc2'
    scenes = [('splash', 'gag splash'), ('main-meadow', None),
              ('calvin-bracket', 'gag calvin'), ('activation', 'gag activation'),
              ('security-center', 'gag security'), ('crash', 'gag crash'),
              ('burn-to-cd', 'gag cd'),
              ('display-properties', 'menu Design > Display Properties')]
    with (args.out / 'remote.log').open('w', encoding='utf-8') as log:
        for name, command in scenes:
            process = subprocess.Popen([str(args.exe.resolve()), '/REMOTE', '/GAGS:' + ('CALVIN' if name == 'calvin-bracket' else 'NONE'), '/DATE:2026-12-02',
                                        str(sample)], creationflags=subprocess.CREATE_NO_WINDOW)
            remote = None
            try:
                remote = Remote(log)
                deadline = time.monotonic() + 30
                while remote.say('ready') != 'True':
                    look = remote.say('look').lower()
                    if 'activated before' in look or 'recover ' in look:
                        remote.say('no')
                    elif 'disk space' in look or 'upgraded to solidcraft' in look:
                        remote.say('ok')
                    if time.monotonic() > deadline:
                        raise RuntimeError('Startup blocked: ' + look)
                    time.sleep(.1)
                # The largest process window is the main form; keep this console behind it.
                def area(hwnd):
                    rect = wintypes.RECT()
                    user.GetWindowRect(hwnd, ctypes.byref(rect))
                    return (rect.right - rect.left) * (rect.bottom - rect.top)
                hwnd = max(windows(process.pid), key=area)
                user.ShowWindow(hwnd, 9)
                user.SetWindowPos(hwnd, 0, max(0, (user.GetSystemMetrics(0) - 1024) // 2),
                                  max(0, (user.GetSystemMetrics(1) - 768) // 2), 1024, 768, 0x0040)
                user.SetForegroundWindow(hwnd)
                if command:
                    remote.say(command)
                time.sleep(.35)
                remote.say('shot ' + str((args.out / (name + '.png')).resolve()))
            finally:
                if remote:
                    remote.close()
                process.terminate()
                process.wait(timeout=10)
        setup = subprocess.Popen([str(args.setup.resolve())], creationflags=subprocess.CREATE_NO_WINDOW)
        try:
            deadline = time.monotonic() + 15
            while not windows(setup.pid):
                if time.monotonic() > deadline:
                    raise RuntimeError("Setup window did not appear")
                time.sleep(.2)
            time.sleep(1)
            # Welcome, licence, then Product Key. Use the wizard's keyboard contract.
            user.SetForegroundWindow(windows(setup.pid)[0])
            def key(code):
                user.keybd_event(code, 0, 0, 0)
                user.keybd_event(code, 0, 2, 0)
            key(13)
            time.sleep(.3)
            user.keybd_event(0x12, 0, 0, 0)
            key(ord("A"))
            user.keybd_event(0x12, 0, 2, 0)
            key(13)
            time.sleep(.5)
            ImageGrab.grab().save(args.out / 'setup-product-key.png')
        finally:
            setup.terminate()
            setup.wait(timeout=10)


if __name__ == '__main__':
    main()
