"""Longer sessions: cli.py start isle maiden beasts | cli.py isle "get GameInstance.Singleton *" "key Right" ... | cli.py stop isle
Only ever stops the pid that 'start' recorded."""
import sys; sys.stdout.reconfigure(encoding="utf-8"); import pathlib, re, subprocess, time
sys.path.insert(0, str(pathlib.Path(__file__).parent)); import voc
pid = lambda i: voc.SHOTS / f'{i}.pid'; voc.SHOTS.mkdir(exist_ok=True); a = sys.argv[1:]
if a[0] == 'start':
    def begin(i): g = voc.Game(i).launch(); pid(i).write_text(str(g.proc.pid)); print(i, 'pid', g.proc.pid, g.log[-1], flush=True)
    import threading; ts = [threading.Thread(target=begin, args=(i,)) for i in a[1:] or voc.FOLDER]
    [t.start() for t in ts]; [t.join() for t in ts]
elif a[0] == 'stop':
    for i in a[1:]:
        if not pid(i).exists(): print(i, 'was not started here'); continue
        n = pid(i).read_text()
        try: voc.attach(i).cmd('quit')
        except OSError: pass
        end = time.monotonic() + 20; alive = lambda: n in subprocess.run(['tasklist', '/FI', f'PID eq {n}', '/FI', f'IMAGENAME eq {voc.FOLDER[i]}.exe', '/FO', 'CSV', '/NH'], capture_output=True, text=True).stdout
        while alive() and time.monotonic() < end: time.sleep(.2)
        if alive(): subprocess.run(['taskkill', '/F', '/PID', n])
        pid(i).unlink(); print(i, 'closed')
else:
    g = voc.attach(a[0])
    for c in a[1:]:
        w = c.split()
        if w[0] == 'press': g.press(w[1]); r = 'ok'
        elif w[0] == 'until':  # until TEXT query
            q = ' '.join(w[2:]); seen = []
            def test():
                try: v = g.cmd(q)
                except RuntimeError as e:  # the scene that owns this value is not there yet
                    if not re.search('Missing|NullReference', str(e)): raise
                    v = '(not there yet)'
                if not seen or seen[-1] != v: seen.append(v)
                return w[1] in v
            try: g.until(f'{w[1]} in {q}', test, 60)
            except Exception as e: print(f'> {c}\nFAILED {e}\nvalues seen: {seen[-12:]}'); sys.exit(1)
            r = 'passed through: ' + ' | '.join(seen[-12:])
        elif w[0] == 'arrow': r = g.arrow(*w[1:])
        elif w[0] == 'tomap': r = g.to_map()
        elif w[0] == 'save':  # save [slot] : first out of whatever story or fight is on
            g.play_on(limit=90); r = g.save(int(w[1]) if len(w) > 1 else 1)
        elif w[0] == 'real': r = g.real(*w[1:])
        elif w[0] == 'advance':  # advance N : confirm after each new line; two silent steps in a row stop it with a screenshot
            out, quiet = [], 0
            for n in range(int(w[1])):
                got = []
                def heard(): got.extend(g.spoken()); return got
                try: g.until('speech', heard, 12 if n == 0 else 7, .1); quiet = 0
                except TimeoutError: quiet += 1
                s = g.state(); out.append(f"{n:2} {s['scene']}/{s['screen']} {got or '(silent)'}")
                if quiet:
                    out.append('     ' + g.cmd('layers').replace('\n', '\n     '))
                    shown = [l.split(' = ', 1)[1] for l in g.cmd('texts').split('\n') if ' = ' in l and 'Loading' not in l]
                    out.append(f'     on screen: {shown[:14]} {g.shot(f"advance/{g.id}_{n:02}.png")}')
                if quiet >= 3 or s['screen'] == 'field': break
                if s['screen'] == 'choice':  # pick something first, and say which answer was confirmed
                    out.append('     ' + g.cmd('layers').replace('\n', '\n     ')); g.press('Left'); got = []
                    try: g.until('answer', heard, 4, .05)
                    except TimeoutError: out.append('     choice: no answer was spoken after Left'); break
                    out.append(f'     confirming: {got[-1]}')
                if any('Text box' in x for x in got): g.cmd('submit')
                else: g.confirm()
            r = '\n'.join(out)
        elif w[0] == 'stable': r = g.stable_texts()
        elif w[0] == 'view': r = g.shot(w[1])
        else:
            try: r = g.cmd(c)
            except RuntimeError as e:  # a wrong name must not cost the rest of the session's questions
                if 'pipe closed' in str(e): raise
                r = str(e).split('\n')[0]
        print(f'> {c}\n{r}')
