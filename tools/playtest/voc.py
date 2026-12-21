"""Drives a Debug build of the mod in a running game through its pipe. Waits on game state, never on fixed sleeps."""
import os, subprocess, threading, time, pathlib
STEAM = (pathlib.Path(__file__).resolve().parents[1] / 'steam.txt').read_text('utf-8').strip()
FOLDER = {'isle': 'VoiceofCardsTheIsleDragonRoars', 'maiden': 'VoiceofCardsTheForsakenMaiden', 'beasts': 'VoiceofCardsTheBeastsofBurden'}
WORDS = os.environ.get('VOC_WORDS', 'en')  # the tools look for the mod's English words; VOC_WORDS=game leaves the mod in the game's language
SHOTS = pathlib.Path(__file__).resolve().parents[2] / 'shots'

class Game:
    def __init__(self, gid):
        self.id, self.dir, self.proc, self.pipe, self.log = gid, os.path.join(STEAM, FOLDER[gid]), None, None, []
    def note(self, *a): self.log.append(f'[{time.monotonic()-self.t0:6.1f}s] ' + ' '.join(map(str, a)))
    def launch(self, timeout=150):
        exe = os.path.join(self.dir, FOLDER[self.id] + '.exe')
        every = subprocess.run(['tasklist', '/FO', 'CSV', '/NH'], capture_output=True, text=True).stdout.lower()
        if FOLDER[self.id].lower() in every: raise RuntimeError(f'{self.id} is already running')
        self.t0 = time.monotonic(); self.proc = subprocess.Popen([exe], cwd=self.dir); self.note('pid', self.proc.pid)
        while time.monotonic() - self.t0 < timeout:
            if self.proc.poll() is not None: raise RuntimeError(f'game exited early, code {self.proc.returncode}')
            try: self.pipe = open(rf'\\.\pipe\voc-{self.id}', 'r+b', buffering=0); self.note('pipe connected'); self.words(); return self
            except OSError: time.sleep(.2)
        raise TimeoutError('mod pipe never appeared')
    def words(self):
        try: self.cmd('words ' + WORDS)
        except RuntimeError as e:
            if 'unknown command' not in str(e): raise  # an older build, about to be closed
    def cmd(self, line):
        self.pipe.write((line + '\n').encode()); buf = b''
        while not buf.endswith(b'\n'):
            c = self.pipe.read(65536)
            if not c: raise RuntimeError('pipe closed')
            buf += c
        r = buf.decode('utf-8').rstrip('\r\n').replace('\x1e', '\n')
        if r.startswith('ERROR'): raise RuntimeError(f'{line}: {r}')
        return r
    def state(self): return dict(p.split('=', 1) for p in self.cmd('state').split(' ') if '=' in p)
    def spoken(self): return [l for l in self.cmd('spoken').split('\n') if l]
    def hear(self, first=2.5, quiet=.5):
        """Lines until nothing new has come for a moment; gives up early when nothing comes at all."""
        r, t = [], time.monotonic(); last = t
        while time.monotonic() - (last if r else t) < (quiet if r else first):
            x = self.spoken()
            if x: r += x; last = time.monotonic()
            time.sleep(.03)
        return r
    WORDS = dict(es='Guardar|Ranura|Sí|No', en='Save|Save|Yes|No', fr='Sauvegarder|Sauvegarde|Oui|Non', de='Speichern|Speicherplatz|Ja|Nein', it='Salva|Salvataggio|Sì|No', jp='セーブ|セーブ|はい|いいえ')
    def word(self, n):
        """The game's own word in the language it is set to: 0 save, 1 a place to save, 2 yes, 3 no."""
        return self.WORDS[self.cmd('get GameSystemInfo.Instance.Language')].split('|')[n]
    def title(self, index):
        """Waits for the title menu and moves to an entry by the game's own index: 0 continue, 1 new game, 2 options."""
        V = 'get BaseSceneManager.Instance.GetActive.view.'
        def there():
            s = self.state()['scene']
            if s == 'NoticeScene' and any('NoticeScene' in x for x in self.spoken()): time.sleep(.5); self.press('A'); time.sleep(1)  # something new was unlocked: one page to confirm
            return s == 'TitleScene' and self.cmd(V + 'isInput') == 'True'
        self.until('the title', there, 60, .05)
        for _ in range(6):
            at = int(self.cmd(V + 'buttonSelectIndex'))
            if at == index: return
            self.press('Right' if at < index else 'Left'); self.until('the title selection', lambda: self.cmd(V + 'buttonSelectIndex') != str(at), 5, .05)
        raise RuntimeError('the title entry was not reached')
    def until(self, what, test, timeout=60, every=.15):
        end = time.monotonic() + timeout
        while time.monotonic() < end:
            v = test()
            if v: return v
            time.sleep(every)
        raise TimeoutError(f'{what} did not happen in {timeout} s; state {self.cmd("state")}')
    def stable_texts(self, timeout=30, need=4):
        """Texts once they have stopped changing for several consecutive reads."""
        last, same = None, 0
        def t():
            nonlocal last, same
            x = self.cmd('texts'); same = same + 1 if x == last and x else 0; last = x
            return x if same >= need else None
        return self.until('stable texts', t, timeout, .25)
    def press(self, button, frames=3):
        f = int(self.state()['frame']); self.cmd(f'key {button} {frames}'); self.note('key', button)
        self.until('key release', lambda: int(self.state()['frame']) > f + frames + 2, 10, .02)
    def confirm(self):
        """A, held long enough when the open choice asks for that."""
        hold = self.state()['screen'] == 'choice' and self.cmd('get VoiceOfCards.Game.Screens.ChoiceReader._cmd.choicesType') == 'Squeeze'
        self.press('A', 120 if hold else 3)
    def to_map(self, limit=1800, stall=30, new=False, slot=None):
        """From the title to the first moment the player can walk: Continue if there is a save (unless new), else a new game. slot: which save, else the first in
        the list, the automatic one. Everything
        said on the way is kept in self.story. Fails as soon as nothing has changed for `stall` seconds."""
        V = 'get BaseSceneManager.Instance.GetActive.view.'; self.story = []
        def ready():
            try:
                if self.state()['scene'] == 'NoticeScene' and self.spoken(): self.press('A')  # something new was unlocked: one page to confirm
                return self.state()['scene'] == 'TitleScene' and self.cmd(V + 'isInput') == 'True'
            except RuntimeError as e:
                if 'pipe closed' in str(e): raise
        self.until('title menu takes input', ready, 60, .1)
        # by the game's own index: 0 continue, 1 new game. The last entry opens the shop for extra content: never land there
        goal = 0 if not new and self.cmd(V + 'existSaveFile') == 'True' else 1
        for _ in range(6):
            at = int(self.cmd(V + 'buttonSelectIndex'))
            if at == goal: break
            self.press('Right' if at < goal else 'Left'); self.until('the title selection', lambda: self.cmd(V + 'buttonSelectIndex') != str(at), 5, .05)
        else: raise RuntimeError('the title entry was not reached')
        for _ in range(3):
            self.press('A')
            try: self.until('leaving the title', lambda: self.state()['scene'] != 'TitleScene' or self.state()['screen'] != 'title', 6, .1); break
            except TimeoutError: pass
        if slot and goal == 0:
            self.until('the list of saves', lambda: self.state()['screen'] == 'save', 20, .1); heard = self.hear(3)
            for k in ('Right', 'Down', 'Left', 'Down', 'Right', 'Up', 'Left', 'Up', ''):  # the slots lie in rows in one game, in a column in another
                if any(x.startswith(f'{self.word(1)} {slot}') or x.startswith(f'{self.word(1)}{slot}') for x in heard[-1:]): break
                self.press(k or 'Right'); heard = self.hear(1.5)
            else: raise RuntimeError(f'slot {slot} was not heard, last {heard}')
        return self.play_on(limit, stall)
    def play_on(self, limit=1800, stall=30, settle=2):
        """Confirms whatever the story shows until the piece can move again. Adds everything heard to self.story."""
        self.story = getattr(self, 'story', [])
        end = time.monotonic() + limit; moved = time.monotonic(); last = None; asked = {}
        while time.monotonic() < end:
            s = self.state(); said = self.spoken(); now = (s['scene'], s['screen'])
            if said or now != last: moved = time.monotonic(); last = now; self.story += [f"{s['scene']}/{s['screen']}: {x}" for x in said]
            if s['screen'] == 'field':  # an event may open at once on arrival: only a piece that stays ready counts
                try: self.until('an event', lambda: self.state()['screen'] != 'field' or self.cmd('get BaseSceneManager.Instance.GetActive.state') != 'MoveSelectLoop', settle, .05)
                except TimeoutError: return f'on the map after {len(self.story)} lines'
                continue
            if time.monotonic() - moved > stall: raise TimeoutError(f'nothing changed for {stall} s at {now}; last heard {self.story[-2:]}')
            if any('Text box' in x for x in said): self.cmd('submit'); self.note('name confirmed'); continue
            if s['screen'] in ('shop', 'menu', 'item') or (s['screen'] == 'save' and s['scene'] not in ('', 'TitleScene')): self.press('B'); time.sleep(.3); continue  # tested by shop.py, crawl.py and menu.py: here only the way out
            if s['screen'] == 'choice':  # a question that comes back gets the next answer, or a wrong one would be given for ever
                for _ in range(3): said = self.hear(.4, .25); self.story += [f"{s['scene']}/choice: {x}" for x in said]
                about = next((x for x in reversed(self.story) if 'options.' not in x and '/none: ' in x), ''); asked[about] = asked.get(about, 0) + 1
                if asked[about] > 12: raise RuntimeError(f'the same question again and again: {about}')
                for _ in range(asked[about]): self.press('Left')
            if s['scene'] not in ('', 'TitleScene'): self.confirm()
            elif s['screen'] == 'save':  # the slot with data is selected; then the question, where No may be
                self.press('Left' if said and said[-1].rstrip('.').endswith(self.word(3)) else 'A')
            time.sleep(.15)
        raise TimeoutError(f'map not reached in {limit} s')
    def save(self, slot=1):
        """Saves from the map through the main menu, by what is heard. False while the story has not unlocked the menu."""
        import re
        def do(k, first=2): self.press(k); return ' '.join(self.hear(first))
        self.spoken(); t = do('Plus', 4)
        if self.state()['screen'] != 'menu': return False
        for _ in range(6):
            if self.word(0) in t: break
            t = do('Right')
        else: raise RuntimeError(f'{self.word(0)} was not heard')
        t = do('A')
        for _ in range(5):
            if f'{self.word(1)} {slot}' in t or f'{self.word(1)}{slot}' in t: break
            t = do('Right')
        else: raise RuntimeError(f'slot {slot} was not heard')
        q = do('A')
        if not q.endswith(self.word(2)): raise RuntimeError(f'not on yes: {q!r}')
        self.press('A'); got = []; self.until('the saved slot', lambda: got.extend(self.spoken()) or any(re.search(r'\d\d:\d\d:\d\d', x) for x in got), 20, .05)
        for _ in range(8):
            if self.state()['screen'] == 'field': break
            do('B', 1.5)
        return got[-1]
    def real(self, key, ms='90'):
        """A real key press through Windows, only while the game's own window is in front."""
        import ctypes; u, k = ctypes.windll.user32, ctypes.windll.kernel32; pid = ctypes.c_ulong()
        u.GetWindowThreadProcessId(u.GetForegroundWindow(), ctypes.byref(pid))
        h = k.OpenProcess(0x1000, False, pid.value); name = ctypes.create_unicode_buffer(1024); n = ctypes.c_ulong(1024)
        k.QueryFullProcessImageNameW(ctypes.c_void_p(h), 0, name, ctypes.byref(n)); k.CloseHandle(ctypes.c_void_p(h))
        if FOLDER[self.id].lower() not in name.value.lower(): return 'SKIPPED: the game is not the front window, no key was sent'
        vk, ext = {'up': (0x26, 1), 'down': (0x28, 1), 'left': (0x25, 1), 'right': (0x27, 1), 'enter': (0x0D, 0), 'space': (0x20, 0), 'esc': (0x1B, 0), 'backspace': (8, 0), 'f1': (0x70, 0), 'f2': (0x71, 0)}.get(key.lower(), (ord(key.upper()[0]), 0))
        sc = u.MapVirtualKeyW(vk, 0); u.keybd_event(vk, sc, ext, 0)
        try: time.sleep(int(ms) / 1000)
        finally: u.keybd_event(vk, sc, ext | 2, 0)
        return 'sent'
    def arrow(self, way, frames=3):
        """What an arrow key does inside the game, without needing the front window."""
        f = int(self.state()['frame']); self.cmd(f'arrow {way} {frames}')
        self.until('key release', lambda: int(self.state()['frame']) > f + frames + 2, 10, .02); return 'ok'
    def shot(self, name):
        p = SHOTS / name; p.parent.mkdir(parents=True, exist_ok=True); p.unlink(missing_ok=True)
        self.cmd(f'shot {p}'); size = -1
        def ready():
            nonlocal size
            n = p.stat().st_size if p.exists() else 0; ok = n > 0 and n == size; size = n; return ok
        self.until('screenshot', ready, 15); return p
    def close(self):
        if not self.proc or self.proc.poll() is not None: return
        try: self.cmd('quit')
        except Exception: pass
        try: self.proc.wait(20); self.note('closed, code', self.proc.returncode)
        except subprocess.TimeoutExpired: self.proc.kill(); self.note('did not quit, killed by pid')

def run_each(ids, body):
    """Runs body(game) in all the games at the same time, each on its own thread. Returns {id: (game, error)}."""
    res = {}
    def one(i):
        g = Game(i); err = None
        try: g.launch(); body(g)
        except Exception as e: err = e
        finally: g.close(); res[i] = (g, err)
    threads = [threading.Thread(target=one, args=(i,)) for i in ids]
    for t in threads: t.start()
    for t in threads: t.join()
    return {i: res[i] for i in ids}

def attach(gid):
    """Talks to a game that cli.py left running for a longer session."""
    g = Game(gid); g.t0 = time.monotonic(); g.pipe = open(rf'\\.\pipe\voc-{gid}', 'r+b', buffering=0); g.words(); return g
