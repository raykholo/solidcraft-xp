"""XP remote acceptance driver. Replies are Latin-1 lines terminated by a dot."""
import argparse
import os
import colorsys
import math
import re
import socket
import subprocess
import time
from pathlib import Path

class Remote:
    def __init__(self, log):
        self.log = log
        self.sock = None
        for _ in range(60):
            try:
                self.sock = socket.create_connection(('127.0.0.1',9898),timeout=30)
                break
            except OSError:
                time.sleep(.5)
        if self.sock is None:
            raise RuntimeError('No remote listener')
        self.reader = self.sock.makefile('rb')

    def say(self, command):
        self.sock.sendall(command.encode('utf-8')+b'\r\n')
        lines = []
        while True:
            raw = self.reader.readline()
            if not raw:
                raise RuntimeError('Remote closed during '+command)
            line = raw.decode('utf-8').rstrip('\r\n')
            if line == '.': break
            lines.append(line[1:] if line.startswith('..') else line)
        text = '\n'.join(lines)
        self.log.write('> '+command+'\n'+text+'\n'); self.log.flush()
        if text.lower().startswith('error'):
            raise AssertionError(command+': '+text)
        return text

    def close(self):
        self.reader.close()
        self.sock.close()

def contains(text, expected):
    assert expected.lower() in text.lower(), (expected, text)

def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('exe',type=Path)
    parser.add_argument('out',type=Path,nargs='?',default=Path('shots'))
    parser.add_argument('--media', action='store_true', help='Check keyboard Media Center navigation')
    parser.add_argument('--full', action='store_true', help='Include lane D gag acceptance checks')
    parser.add_argument('--lan', action='store_true', help='Opt-in loopback Messenger transfer')
    parser.add_argument('--tablet', action='store_true', help='Exercise Tablet ink and dimension pad')
    args = parser.parse_args()
    from PIL import ImageGrab, Image
    args.out.mkdir(parents=True,exist_ok=True)
    root = Path(__file__).resolve().parents[2]
    exe = args.exe.resolve()
    with (args.out/'remote.log').open('w',encoding='utf-8') as log:
        command = [str(exe), '/REMOTE', '/FAST']
        command += ['/MEDIA'] if args.media else ['/GAGS:ALL']
        command += ['/TABLET'] if args.tablet else []
        p = subprocess.Popen(command)
        r = None
        try:
            r = Remote(log)
            say = r.say
            def shot(name):
                ImageGrab.grab().save(args.out/(name+'.png'))
                say('shot '+str((args.out/(name+'-app.png')).resolve()))
            def wait_ready(command):
                deadline = time.monotonic() + 60
                while say('ready') != 'True':
                    assert time.monotonic() < deadline, 'UI did not become ready: '+command
                    time.sleep(.1)
            def action(command):
                # /FAST keeps the scheduled crash enabled throughout the run.
                # Dismiss that unrelated dialog as a user would, checking that
                # it leaves the document intact, before attempting another gag.
                wait_ready(command)
                deadline = time.monotonic() + 15
                while time.monotonic() < deadline:
                    status = say('gagstatus')
                    if status.startswith('CrashDialog:'):
                        report = say('crashinfo')
                        (args.out/'crash-details.txt').write_text(report, encoding='utf-8')
                        assert report.startswith('Crash kind: scheduled'), 'Unexpected application exception:\n'+report
                        before = say('features')
                        click("Keep It")
                        assert say('features') == before, 'Scheduled crash changed part'
                        continue
                    if status == 'ready':
                        try:
                            answer = say(command)
                            wait_ready(command)
                            return answer
                        except AssertionError as error:
                            if 'error: Action refused:' not in str(error):
                                raise
                            # A scheduled dialog can arrive between status and action.
                    time.sleep(.1)
                raise AssertionError('Action blocked: '+command+'\n'+say('gagstatus')+'\n'+say('look'))
            def menu(path): action('menu '+path)
            def click(label): say('click '+label)
            def gag(name): action('gag '+name)
            def scan_report():
                title = say('document')
                gag('scan')
                deadline = time.monotonic() + 15
                report = ''
                while time.monotonic() < deadline:
                    report = say('look')
                    # Modal actions acknowledge before showing their window so
                    # remote can dismiss them. Wait for this part's complete
                    # report, without accepting absent counts as zero or reading
                    # a cached report for the previously scanned document.
                    if ('Scan this part - '+title in report and
                            re.search(r'\b\d+ viruses found\. \d+ open edges\. \d+ inside-out faces\. \d+ features with rebuild errors\.', report)):
                        return report
                    time.sleep(.1)
                raise AssertionError('Scan report did not appear for '+title+'\n'+report)
            def dismiss_startup(expect_activation=False):
                saw_activation = False
                deadline = time.monotonic() + 30
                while time.monotonic() < deadline:
                    text = say('look').lower()
                    if 'activated before you can continue' in text:
                        saw_activation = True
                        say('no')
                    elif 'recover ' in text:
                        say('no')
                    elif 'disk space' in text or 'upgraded to solidcraft' in text:
                        say('ok')
                    if say('ready') == 'True':
                        assert not expect_activation or saw_activation, 'Expired activation prompt was not shown'
                        return
                    time.sleep(.1)
                raise AssertionError('Startup did not finish: '+say('look'))
            def openpart(path):
                if not path.is_file():
                    raise FileNotFoundError("Smoke part does not exist: "+str(path))
                expected_title = path.stem
                if path.suffix.lower() == '.scxp':
                    import xml.etree.ElementTree as ET
                    expected_title = ET.parse(path).getroot().attrib['title']
                say('open '+str(path.resolve()))
                deadline = time.monotonic() + 30
                while time.monotonic() < deadline:
                    text = say('look')
                    if 'upgraded to SolidCraft XP' in text:
                        say('ok')
                    elif '#32770:' in text:
                        raise AssertionError('Opening '+str(path)+' was blocked by a dialog:\n'+text)
                    # Wait for the upgrade notice to finish before continuing commands.
                    if expected_title.lower() in text.lower() and 'upgraded to SolidCraft XP' not in text:
                        if say('document') == expected_title:
                            return
                    time.sleep(.1)
                raise AssertionError('Part did not open: '+str(path)+'\n'+say('look'))
            dismiss_startup()
            # LAN actions require a shown main window and answered startup boxes.
            assert say('lan status').strip() == 'False'
            if args.lan:
                menu('File > New')
                say('lan on')
                deadline = time.monotonic() + 30
                while say('lan status').strip() != 'True':
                    assert time.monotonic() < deadline, 'LAN startup did not complete'
                    time.sleep(.1)
                say('lan self')
                deadline = time.monotonic() + 30
                while 'wants to send you' not in say('look'):
                    assert time.monotonic() < deadline, 'LAN offer did not arrive'
                    time.sleep(.1)
                say('click Accept')
                say('wait 500')
                say('yes')
                received = Path(say('lan received').strip())
                assert received.suffix == '.scxp' and received.is_file(), received
                original_rect = say('rect')
                say('lan nudge')
                say('wait 1500')
                assert say('rect') == original_rect
                say('lan off')
                assert say('lan status').strip() == 'False'

            if args.media:
                contains(say('media'), 'Media: Start')
                say('key enter')
                contains(say('media'), 'Media: My Parts')
                say('key right')
                say('key down')
                say('key enter')
                contains(say('media'), 'Media: Rotate')
                shot('media-rotate')
                say('key left')
                say('key backspace')
                contains(say('media'), 'Media: My Parts')
                say('key backspace')
                say('key down')
                say('key enter')
                contains(say('media'), 'Media: Rotate')
                say('key backspace')
                say('key backspace')
                say('key down')
                say('key down')
                say('key enter')
                contains(say('media'), 'Media: Slideshow')
                before = say('media')
                time.sleep(10.2)
                after = say('media')
                assert before != after, (before, after)
                shot('media-slideshow')
                say('key backspace')
                contains(say('media'), 'Media: Start')
                say('key esc')
                contains(say('media'), 'Media: desktop')
            contains(say('look'), 'SolidCraft XP')
            shot('splash')
            if args.tablet:
                import sys
                sys.path.insert(0, str(root/'tools'))
                from mkdigits import DIGITS
                menu('File > New')
                say('ink 0,0;10,0;20,0;20,10;20,20;10,20;0,20;0,10;0,0')
                contains(say('features'), 'Ink')
                menu('Sketch > Rectangle')
                say('click P1')
                for digit, points in enumerate(DIGITS):
                    say('click P1')
                    assert say('pad '+';'.join(f'{x*5+10},{y*5+10}' for x,y in points)) == str(digit)
                    contains(say('look'), 'Field P1: '+str(digit))
                click('Cancel')
                before = say('features')
                say('ink 0,0;20,0;1,19;17,4;3,16')
                contains(say('look'), 'Did you mean: Rectangle?')
                click('No')
                assert say('features') == before
                say('ink 0,0;20,0;1,19;17,4;3,16')
                click('Yes')
                assert say('features') != before
                shot('tablet')
            # Expected fixture syntax: filename (spaces allowed), whitespace, volume.
            entries = []
            for line in (root/'tests/fixtures/volumes.txt').read_text().splitlines():
                line = line.strip()
                if not line or line.startswith('#'): continue
                match = re.match(r'(.+?)\s*[|=\t ]\s*([-+0-9.eE]+)$',line)
                if not match: raise AssertionError('Unknown volume fixture: '+line)
                entries.append((match[1].strip(),float(match[2])))
            assert entries, 'No volume fixtures'
            for name, expected in entries:
                if not (root/'samples'/name).exists():
                    continue  # Synthetic XP cases are covered by the Core runner.
                openpart(root/'samples'/name)
                answer = say('volume')
                actual = float(re.findall(r'[-+]?\d+(?:\.\d*)?(?:[eE][-+]?\d+)?',answer)[-1])
                assert math.isclose(actual,expected,rel_tol=1e-6,abs_tol=1e-9), (name,actual,expected)
                assert 'error' not in say('features').lower()
                if say('theme') != 'SolidCraft Classic':
                    assert say('controlrow') == 'False', 'Native MDI control row above skin'
                    assert say('menurow') == 'File|Edit|Sketch|Features|View|Tools|Help'
                    assert say('title').endswith(' - ['+say('document')+']')
                shot(Path(name).stem)
            if say('theme') != 'SolidCraft Classic':
                for window in ('part', 'main'):
                    for action_name, state_name in (('restore', 'Normal'), ('maximize', 'Maximized'),
                                                    ('minimize', 'Minimized'), ('restore', 'Normal'),
                                                    ('maximize', 'Maximized')):
                        assert say('window '+window+' '+action_name) == state_name
                        assert say('menurow') == 'File|Edit|Sketch|Features|View|Tools|Help'
                        if window == 'part' and state_name != 'Minimized':
                            suffix = ' - ['+say('document')+']'
                            assert say('title').endswith(suffix) == (state_name == 'Maximized')
                            if state_name == 'Normal':
                                assert ' - [' not in say('title')
                        if state_name != 'Minimized':
                            assert say('controlrow') == 'False', (window, action_name)
                say('window main restore')
            say('view size 800 600'); say('view cube'); say('key 1'); say('view fit')
            info = say('view info')
            assert info == '800 600 OpenGL', 'Expected a real 800x600 GL drawable: '+info+'\n'+say('gl')
            front_face = int(say('view frontface'))
            assert front_face >= 0, 'Cube model has no front-facing plane'
            say('view background None')
            for mode in range(4):
                say('view mode '+str(mode))
                picked = int(say('view pick 400 300'))
                assert picked == front_face, (mode, picked, front_face, say('view info'), say('gl'))
                assert say('view pick 0 0') == '-1'
                say('view snapshot '+str((args.out/('mode-'+str(mode)+'.png')).resolve()))
            say('view mode 1')
            rgb = [int(v) for v in say('view pixel 400 300').split()]
            assert all(abs(a-b) <= 10 for a,b in zip(rgb,(68,106,172))), rgb
            say('view background Meadow')
            say('view snapshot '+str((args.out/'meadow.png').resolve()))
            image = Image.open(args.out/'meadow.png').convert('RGB')
            w,h=image.size
            for y0,y1,lo,hi in ((0,h//3,.52,.68),(2*h//3,h,.20,.46)):
                pixels=list(image.crop((0,y0,w,y1)).getdata())
                count=sum(lo <= colorsys.rgb_to_hsv(*(v/255 for v in pixel))[0] <= hi
                          and colorsys.rgb_to_hsv(*(v/255 for v in pixel))[1] > .25 for pixel in pixels)
                assert count/len(pixels) > .30, 'Meadow hue coverage'
            assert (w, h) == (800, 600), (w, h)
            say('view close')
            if not args.full:
                return
            menu('File > New')
            menu('Sketch > Rectangle')
            click('OK')
            deadline = time.monotonic() + 10
            while time.monotonic() < deadline:
                state = say('calvin')
                if 'bracket' in state.lower():
                    break
                time.sleep(.1)
            contains(say('features'), '1 Rectangle')
            contains(state,'bracket'); shot('calvin-bracket')
            click('Get help with designing the bracket')
            # Use a valid hole smaller than the bracket thickness.
            for value in ('40','30','4','2'):
                say('type '+value); click('Next >')
            features = say('features')
            contains(features,'Hole')
            kinds = [int(line.split()[0]) for line in features.splitlines() if line.strip()]
            assert kinds.count(3) == 2 and kinds.count(5) == 2, features
            gag('balloons'); contains(say('balloon'),'unused')
            before=say('look'); click('balloon'); hidden=say('look')
            assert before != hidden, 'Toolbar did not hide buttons'
            menu('View > Toolbars > Show all buttons')
            assert say('look') != hidden
            recover = Path(os.environ['APPDATA'])/'SolidCraft XP/AutoRecover'
            old_recovery = {f: f.stat().st_mtime_ns for f in recover.glob('*.scxp')}
            active_features = say('features')
            gag('autorecover')
            # This UI-thread query also waits for the acknowledged save action.
            contains(say('balloon'),'Your part has been saved.')
            contains(say('look'),'saved')
            saved = [f for f in recover.glob('*.scxp')
                     if old_recovery.get(f) != f.stat().st_mtime_ns]
            assert saved, 'Forced AutoRecover did not write a recovery part'
            import xml.etree.ElementTree as ET
            expected_features = [(int(line.split(' ', 1)[0]), line.split(' ', 1)[1])
                                 for line in active_features.splitlines() if line.strip()]
            recovered_features = [[(int(node.attrib['kind']), node.attrib['name'])
                                   for node in ET.parse(f).getroot().findall('{urn:solidcraft-xp:part:1}feature')]
                                  for f in saved]
            assert expected_features in recovered_features, (expected_features, recovered_features)
            menu('Help > Activate SolidCraft XP')
            click("Yes, let's activate SolidCraft over the Internet now")
            click('Next >')
            deadline = time.monotonic() + 15
            while time.monotonic() < deadline:
                activation_page = say('look')
                if 'successfully activated' in activation_page.lower():
                    break
                time.sleep(.1)
            contains(activation_page,'successfully activated'); shot('activation')
            click('Finish')
            menu('Help > Install Service Pack 2')
            click('Next >'); click('I Agree'); click('Next >')
            time.sleep(1); click('Finish')
            contains(say('look'),'Service Pack 2')
            menu('Design > Security Center'); shot('security-center')
            contains(say('tray'),'red')
            click('Cancel')  # Close Security Center before invoking another gag.
            openpart(root/'tests/fixtures/firewall.scxp')
            gag('firewall')
            before=say('features'); say('yes')  # Alert: Yes means Keep Blocking.
            assert say('features') == before
            gag('firewall'); say('no')  # Alert: No means Unblock.
            click('Ref'); say('type 2')  # Extrude1 in the firewall fixture.
            click('P1'); say('type 1')   # Radius fits the 10 mm box.
            click('OK')  # Accept the Fillet parameters after unblocking.
            after = say('features')
            assert after != before
            assert len(after.splitlines()) == len(before.splitlines()) + 1, (before, after)
            assert 'error' not in after.lower(), after
            # The contract's clean scan is of a known-good sample part.
            openpart(root/'samples/Filleted Plate.sc2')
            report = scan_report()
            contains(report,'0 viruses found. 0 open edges. 0 inside-out faces. 0 features with rebuild errors.')
            click('OK')
            gag('messenger'); contains(say('balloon'),'signed in')
            rect=say('rect'); gag('nudge'); time.sleep(1.5)
            assert say('rect') == rect, 'Nudge displaced window'
            menu('Design > SolidCraft Messenger')
            say('doubleclick Calvin the Caliper')
            say('type Hello'); click('Send')
            chat = say('look')
            contains(chat,'Calvin')
            contains(chat,'You: Hello')
            contains(chat,"It looks like you're designing a bracket")
            click('Cancel')  # Close chat before continuing with document commands.
            click('Close')   # Close the contacts window too.
            menu('File > Send To > CD Drive')
            staged = Path(say('cdpath'))
            staged_part = staged/'Part.scxp'
            staged_stl = staged/'Part.stl'
            assert staged_part.is_file() and staged_stl.is_file(), staged
            import xml.etree.ElementTree as ET
            staged_features = [(int(n.attrib['kind']), n.attrib['name'])
                               for n in ET.parse(staged_part).getroot().findall('{urn:solidcraft-xp:part:1}feature')]
            expected_staged = [(int(line.split(' ', 1)[0]), line.split(' ', 1)[1])
                               for line in say('features').splitlines() if line.strip()]
            assert staged_features == expected_staged, (staged_features, expected_staged)
            import struct
            stl_data = staged_stl.read_bytes()
            assert len(stl_data) >= 84 and stl_data.startswith(b'SolidCraft XP STL ')
            assert len(stl_data) == 84 + 50 * struct.unpack_from('<I', stl_data, 80)[0]
            # Notifications queue and remain visible for ten seconds. Let the
            # earlier sign-in and startup messages finish instead of assuming
            # the CD notification replaces the currently visible balloon.
            deadline = time.monotonic() + 120
            while time.monotonic() < deadline:
                # Keep /FAST scheduled-crash handling and part invariants active
                # during the wait; a crash dialog pauses the notification timer.
                cd_balloon = action('balloon')
                if 'files waiting to be written to the cd' in cd_balloon.lower():
                    break
                if cd_balloon:
                    # Close the preceding toast without activating its tour,
                    # update or other action. The next queued notice keeps its turn.
                    say('dismiss balloon '+cd_balloon)
                time.sleep(.2)
            contains(cd_balloon,'waiting')
            contains(cd_balloon,'You have files waiting to be written to the CD.')
            shot('burn-to-cd')
            openpart(root/'tests/fixtures/trails.scxp')
            say('partbounds 12 12 480 340')
            original_volume = float(say('volume'))
            original_title = say('title')
            gag('trails')
            assert say('busy') == 'True'
            assert say('title').endswith('(Thinking very hard)')
            say('partdrag 260 170 25')
            assert int(say('trails')) >= 10
            say('busyclose')
            time.sleep(.2)
            look = say('look')
            contains(look, 'SolidCraft XP is still working on that fillet.')
            contains(look, "It might finish in a moment. It might finish next week. If you close it now, the fillet and anything you haven't saved go with it.")
            for forbidden in ('End Program', 'Not Responding', 'Microsoft'):
                assert forbidden.lower() not in look.lower(), look
            click('Wait for It')
            assert say('busy') == 'True'
            deadline = time.monotonic() + 30
            while say('busy') == 'True':
                assert time.monotonic() < deadline
                time.sleep(.1)
            assert say('trails') == '0'
            assert say('title') == original_title
            contains(say('features'), 'Fillet')
            assert float(say('volume')) != original_volume
            # A held fillet stays busy until released, however long the work takes.
            say('partbounds 12 12 480 340')
            gag('trails hold')
            say('partdrag 260 170 25')
            time.sleep(12)
            assert say('busy') == 'True', 'Held fillet finished without release'
            say('busyrelease')
            deadline = time.monotonic() + 15
            while say('busy') == 'True':
                assert time.monotonic() < deadline, 'Released fillet stayed busy'
                time.sleep(.1)
            assert '(Thinking very hard)' not in say('title')
            for button in ('Send Report',"Keep It"):
                before=say('features'); gag('crash'); shot('crash')
                click(button); time.sleep(1.5)
                assert say('features') == before, 'Crash gag changed part'
            # Broken mesh and letter/undo/refusal paths must be observable.
            openpart(root/'tests/fixtures/invalid/broken.scxp')
            report = scan_report()
            match = re.search(r'(\d+) open edges', report)
            assert match and int(match[1]) > 0, report
            click('OK')
            menu('File > New')
            menu('Sketch > Rectangle')
            click('OK')
            def wait_for_calvin():
                # The spec permits one tip per minute, even when actions are
                # driven rapidly. Observe the real limiter without resetting it.
                deadline = time.monotonic() + 90
                while time.monotonic() < deadline:
                    remaining = float(action('calvincooldown'))
                    if remaining <= 0:
                        return
                    time.sleep(min(.5, remaining))
                raise AssertionError('Calvin cooldown did not expire: '+say('calvincooldown'))
            wait_for_calvin()
            click('Rectangle1')
            menu('Edit > Rename')
            click('FeatureName'); say('type Dear Calvin'); click('OK')
            contains(say('features'),'1 Dear Calvin')
            contains(say('calvin'),'letter')
            wait_for_calvin()
            for _ in range(3): menu('Edit > Undo')
            contains(say('calvin'),'Undo')
            gag('calvin'); contains(say('look'),'blocked')
            gag('updates'); contains(say('balloon'),'Updates')
            click('balloon'); click('Install')
            deadline = time.monotonic() + 15
            while time.monotonic() < deadline:
                update_page = say('look')
                if 'Installed Updates' in update_page and 'KB300017' in update_page:
                    break
                time.sleep(.1)
            contains(update_page,'Installed Updates')
            contains(update_page,'KB300017')
            click('Close')
            menu('Help > About'); contains(say('look'),'KB300017'); say('ok')
            menu('Help > Help and Support Center')
            say('type shell')
            deadline = time.monotonic() + 10
            while time.monotonic() < deadline:
                help_page = say('look')
                items = [line[6:] for line in help_page.splitlines() if line.startswith('Item: ')]
                if items:
                    break
                time.sleep(.1)
            contains(help_page,'Shell')
            assert items and items[0].startswith('Shell:'), items
            click('Close')
            menu('Design > Display Properties'); shot('display-properties')
            for theme in ('Olive','Silver','SolidCraft Classic','Meadow Blue'):
                click(theme); click('Apply')
                # Confirm the applied shell theme, not only the combo selection.
                assert say('theme') == theme, 'Theme was not applied: '+theme
                deadline = time.monotonic() + 5
                while time.monotonic() < deadline:
                    display_page = say('look')
                    if theme.lower() in display_page.lower():
                        break
                    time.sleep(.1)
                contains(display_page,theme)
            click('OK')
            connections = subprocess.check_output(['netstat','-ano','-n'],text=True)
            for line in connections.splitlines():
                fields = line.split()
                if fields and fields[-1] == str(p.pid):
                    assert fields[0] == 'TCP' and fields[1] == '127.0.0.1:9898', line
            # Verify persistent state in a real second process.
            r.close(); r = None
            p.terminate(); p.wait(timeout=15)
            # Corrupt the checksum intentionally: the contract resets it to expired.
            activation_file = Path(os.environ['APPDATA'])/'SolidCraft XP/activation.xml'
            import xml.etree.ElementTree as ET
            tree = ET.parse(activation_file)
            activation_state = tree.getroot()
            assert activation_state.tag == 'activation' and 'checksum' in activation_state.attrib
            activation_state.set('active', 'False')
            activation_state.set('checksum', 'smoke-invalid')
            tree.write(activation_file,encoding='utf-8',xml_declaration=True)
            p = subprocess.Popen([str(exe),'/REMOTE','/FAST','/GAGS:SP2','/DATE:2099-12-31','/IDLE:5'])
            r = Remote(log); say = r.say
            dismiss_startup(expect_activation=True)
            contains(say('look'),'Not activated')
            contains(say('look'),'Service Pack 2')
            # Pipes belongs to a part view; the restarted process has no parts.
            openpart(root/'samples/Filleted Plate.sc2')
            deadline = time.monotonic() + 15
            while time.monotonic() < deadline:
                idle_page = say('look')
                if 'Pipes' in idle_page:
                    break
                time.sleep(.1)
            contains(idle_page,'Pipes')
            say('key escape')
            deadline = time.monotonic() + 3
            while time.monotonic() < deadline:
                awake_page = say('look')
                if 'Pipes' not in awake_page:
                    break
                time.sleep(.1)
            assert 'Pipes' not in awake_page, awake_page
            menu('Help > Activate SolidCraft XP')
            click('Yes, I want to telephone a customer service representative')
            click('Next >')
            contains(say('look'), 'Choose your location')
            click('Next >')
            contains(say('look'), '1-800-SOLIDXP')
            click('Next >')
            text = say('look')
            digits = re.findall(r'\b\d{6}\b',text)
            assert len(digits) == 8, 'Installation ID must have eight groups'
            click('Next >'); click('Next >')
            contains(say('look'),'activated')
            contains(say('look'),'successfully activated')
            click('Finish')
            # An actual exception must exit and leave loadable recovery data.
            recover = Path(__import__('os').environ['APPDATA'])/'SolidCraft XP/AutoRecover'
            old = {f: f.stat().st_mtime_ns for f in recover.glob('*')}
            expected_recovery_features = say('features')
            try: say('crash real')
            except (OSError, RuntimeError): pass
            contains(say('crashinfo'), 'Crash kind: real')
            click("Keep It")
            p.wait(timeout=30)
            saved = [f for f in recover.glob('*') if old.get(f) != f.stat().st_mtime_ns]
            assert saved, 'Real crash wrote no AutoRecover part'
            r.close(); r = None
            # An explicit legacy part must already be open while AutoRecover is
            # pending, and remain open whether recovery is accepted or declined.
            requested = root/'samples/Filleted Plate.sc2'
            for answer in ('no', 'yes'):
                p = subprocess.Popen([str(exe), '/REMOTE', '/FAST', '/GAGS:NONE', str(requested)])
                r = Remote(log); say = r.say
                deadline = time.monotonic() + 30
                while time.monotonic() < deadline:
                    text = say('look')
                    if 'Recover ' in text:
                        assert say('document') == 'Filleted Plate', text
                        break
                    if 'upgraded to SolidCraft XP' in text or 'disk space' in text:
                        say('ok')
                    elif 'activated before you can continue' in text:
                        say('no')
                    time.sleep(.1)
                else:
                    raise AssertionError('Expected pending AutoRecover: '+say('look'))
                say(answer)
                dismiss_startup()
                contains(say('look'), 'Filleted Plate')
                assert 'Rebuild error' not in say('look')
                r.close(); r = None
                p.terminate(); p.wait(timeout=15)
            p = subprocess.Popen([str(exe),'/REMOTE','/FAST','/GAGS:NONE'])
            r = Remote(log); say = r.say
            dismiss_startup()
            openpart(saved[-1]); assert 'error' not in say('features').lower()
            assert say('features') == expected_recovery_features, 'Recovered part differs from crashed part'
        except BaseException:
            log.write('Process exit status at failure: '+str(p.poll())+'\n')
            log.flush()
            raise
        finally:
            # Keep real exception evidence even when the process exits before a reply.
            crash_log = Path(os.environ.get('APPDATA', ''))/'SolidCraft XP/crash.log'
            try:
                if crash_log.is_file():
                    (args.out/'application-crash.log').write_bytes(crash_log.read_bytes())
            except OSError as error:
                log.write('Could not preserve application crash log: '+str(error)+'\n')
                log.flush()
            gl_log = Path(os.environ.get('APPDATA', ''))/'SolidCraft XP/gl.log'
            try:
                if gl_log.is_file():
                    (args.out/'gl.log').write_bytes(gl_log.read_bytes())
            except OSError as error:
                log.write('Could not preserve GL log: '+str(error)+'\n')
                log.flush()
            if r: r.close()
            if p.poll() is None: p.terminate()
            p.wait(timeout=15)

if __name__ == '__main__': main()
