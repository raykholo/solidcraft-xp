"""Windows acceptance: default Messenger never opens port 9899.
Run with the built executable; smoke drives all gags through loopback remote.
"""
import subprocess
import sys
import time
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parents[1] / 'tools' / 'ci'))
from smoke import Remote

def wait_ready(remote):
    # As smoke.py's dismiss_startup: answer the start-up boxes, then wait for the main window.
    deadline = time.monotonic() + 30
    while time.monotonic() < deadline:
        text = remote.say('look').lower()
        if 'activated before you can continue' in text or 'recover ' in text:
            remote.say('no')
        elif 'disk space' in text or 'upgraded to solidcraft' in text:
            remote.say('ok')
        if remote.say('ready') == 'True':
            return
        time.sleep(.1)
    raise AssertionError('Startup did not finish: ' + remote.say('look'))

def main():
    with Path(sys.argv[2]).open('w', encoding='utf-8') as log:
        app = subprocess.Popen([sys.argv[1], '/REMOTE', '/FAST', '/GAGS:ALL'])
        remote = None
        try:
            remote = Remote(log)
            wait_ready(remote)
            assert remote.say('lan status').strip() == 'False'
            remote.say('menu Help > Messenger')
            time.sleep(1)
            rows = subprocess.check_output(['netstat', '-ano'], text=True)
            for row in rows.splitlines():
                fields = row.split()
                if fields and fields[-1] == str(app.pid):
                    assert fields[0] == 'TCP' and fields[1] == '127.0.0.1:9898', row
        finally:
            if remote:
                remote.close()
            app.terminate()
            app.wait(timeout=10)
if __name__ == '__main__':
    main()
