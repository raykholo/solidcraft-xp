"""Capture isolated release scenes on Windows: shots.py EXE OUTPUT."""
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

    args = parser.parse_args()
    from windowshot import user32 as user, process_windows as windows, shot
    user.SetProcessDPIAware()
    args.out.mkdir(parents=True, exist_ok=True)
    sample = Path(__file__).resolve().parents[2] / 'samples' / 'Filleted Plate.sc2'
    scenes = [('splash', 'gag splash'), ('main-meadow', None),
              ('calvin-bracket', 'gag calvin'), ('activation', 'gag activation'),
              ('security-center', 'gag security'), ('crash', 'gag crash'),
              ('burn-to-cd', 'gag cd'), ('window-trails', 'gag trails hold'),
              ('still-working', 'gag trails hold'),
              ('display-properties', 'menu Design > Display Properties')]
    with (args.out / 'remote.log').open('w', encoding='utf-8') as log:
        for name, command in scenes:
            process = subprocess.Popen([str(args.exe.resolve()), '/REMOTE', '/GAGS:' + ('CALVIN' if name == 'calvin-bracket' else 'NONE'), '/DATE:2026-12-02',
                                        str(sample if name not in ('window-trails', 'still-working') else Path(__file__).resolve().parents[2]/'tests/fixtures/trails.scxp')], creationflags=subprocess.CREATE_NO_WINDOW)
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
                user.SetWindowPos(hwnd, -2, max(0, (user.GetSystemMetrics(0) - 1024) // 2),
                                  max(0, (user.GetSystemMetrics(1) - 768) // 2), 1024, 768, 0x0040)
                user.SetForegroundWindow(hwnd)
                # Allow startup painting before issuing the scene command.
                time.sleep(.5)
                if name in ('window-trails', 'still-working'):
                    remote.say('partbounds 12 12 480 340')
                if command:
                    remote.say(command)
                if name in ('window-trails', 'still-working'):
                    remote.say('partdrag 260 170 25')
                    if name == 'still-working':
                        remote.say('busyclose')
                if name == 'burn-to-cd':
                    deadline = time.monotonic() + 120
                    while True:
                        balloon = remote.say('balloon')
                        if 'files waiting to be written to the cd' in balloon.lower():
                            break
                        if time.monotonic() >= deadline:
                            raise RuntimeError('CD balloon did not appear: ' + balloon)
                        if balloon:
                            remote.say('dismiss balloon ' + balloon)
                        time.sleep(.1)
                time.sleep(.35)
                if name in ('window-trails', 'still-working'):
                    busy = remote.say('busy').strip()
                    if busy != 'True':
                        raise RuntimeError('Fillet not busy before capture of ' + name + ': ' + busy)
                    if name == 'window-trails':
                        trails = int(remote.say('trails').strip())
                        if trails < 10:
                            raise RuntimeError('Too few trails before capture of ' + name + ': ' + str(trails))
                # EnumWindows returns topmost first: dialogs get their own HWND.
                # Main scenes copy the composited screen; dialogs use PrintWindow.
                target = hwnd if name in ('main-meadow', 'calvin-bracket', 'burn-to-cd', 'window-trails') else windows(process.pid)[0]
                shot(args.out, name, target, companions=(name in ('main-meadow', 'calvin-bracket', 'burn-to-cd', 'window-trails')))
                if name in ('window-trails', 'still-working'):
                    remote.say('busyrelease')
            finally:
                if remote:
                    remote.close()
                process.terminate()
                process.wait(timeout=10)


if __name__ == '__main__':
    main()
