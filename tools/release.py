"""release.py [output folder, default dist] : builds the release version of the mod for the three games and packs one zip per game, to be extracted into
the game's folder: loader, mod, speech library, licences and READMEs. Installs nothing. Stops if a file carries test tools or a path of this computer."""
import os, pathlib, re, subprocess, sys, zipfile
root = pathlib.Path(__file__).resolve().parents[1]; out = root / (sys.argv[1] if len(sys.argv) > 1 else 'dist'); out.mkdir(exist_ok=True)
version = re.search(r'Version = "([^"]+)"', (root / 'src/Game/ModEntry.cs').read_text('utf-8'))[1]
loader = root / 'downloads/melonloader/x64'; prism = pathlib.Path(os.environ.get('PRISM', pathlib.Path.home() / 'code/libs/prism/prism-windows-x64')); data = 'UserData/VoiceOfCardsAccessibility'
subprocess.run([sys.executable, str(root / 'tools/check_lang.py')], check=True, stdout=subprocess.DEVNULL)
subprocess.run(['sh', 'tools/build.sh', 'Release', 'isle', 'maiden', 'beasts'], cwd=root, env={**os.environ, 'NoDeploy': 'true'}, check=True)
private = [pathlib.Path.home().name, os.environ.get('COMPUTERNAME', ''), str(root), 'NamedPipeServerStream', 'DevHarness']
def clean(name, b):
    for w in private:
        for enc in ('utf-8', 'utf-16-le'):
            if w and w.lower().encode(enc) in b.lower(): sys.exit(f'{name} contains {w!r}: not packed')
    return b
for line in (root / 'tools/games.txt').read_text('utf-8').split('\n'):
    if not line.strip(): continue
    gid, project = line.split(); built = root / 'src/Games' / project / 'bin/Release'; target = out / f'VoiceOfCardsAccessibility-{project}-{version}.zip'
    with zipfile.ZipFile(target, 'w', zipfile.ZIP_DEFLATED) as z:
        for f in sorted(loader.rglob('*')):
            if f.is_file(): z.write(f, f.relative_to(loader).as_posix())
        z.writestr('Mods/VoiceOfCards.Accessibility.dll', clean(f'{gid} mod', (built / 'VoiceOfCards.Accessibility.dll').read_bytes()))
        z.writestr('UserLibs/VoiceOfCards.Core.dll', clean(f'{gid} core', (built / 'VoiceOfCards.Core.dll').read_bytes()))
        z.writestr('Plugins/', '')
        z.writestr('UserData/Loader.cfg', '[console]\n# the console window would take the keyboard away from the game\nhide_console = true\n')
        z.write(prism / 'dynamic/release/bin/prism.dll', f'{data}/prism.dll'); z.write(prism / 'NOTICE', f'{data}/licences/prism-NOTICE.md')
        for f in sorted((prism / 'LICENSES').rglob('*')):
            if f.is_file(): z.write(f, f'{data}/licences/' + f.relative_to(prism / 'LICENSES').as_posix())
        for f in ('README.md', 'README.es.md', 'THIRD_PARTY.md'): z.write(root / f, f'{data}/{f}')
    print(target.relative_to(root), f'{target.stat().st_size / 1e6:.1f} MB', len(zipfile.ZipFile(target).namelist()), 'files')
