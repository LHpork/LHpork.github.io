"""Makes every sound of the game: python3 build.py <Resources/Sound> [cuts.run music.cells ...]. Writes the .ogg files and bank.txt."""
import os, sys
os.environ['OMP_NUM_THREADS'] = '1'
import numpy as np
from concurrent.futures import ProcessPoolExecutor
import dsp
Q = dict(hit=4, voice=5, thing=4, far=4, self=4, room=3, music=4, speech=4, ui=4)
def part(arg):
    mod, fn, out = arg; rows = []; m = __import__(mod)
    def put(name, x, kind, loop=False):
        x = np.asarray(x)
        assert np.isfinite(x).all() and len(x) > 200 and np.abs(x).max() <= 1.0, name
        if kind in ('hit', 'voice', 'thing', 'speech') and x.ndim == 2: x = x.mean(1)
        dsp.save(out, name, x, Q[kind]); rows.append((name, kind, int(loop), len(x) / dsp.R, 1 if x.ndim == 1 else 2, 20 * np.log10(np.sqrt((x ** 2).mean()) + 1e-9), 20 * np.log10(np.abs(x).max() + 1e-9)))
    getattr(m, fn)(put); return rows
if __name__ == '__main__':
    out = sys.argv[1]; mods = sys.argv[2:] or ['music.cells', 'cuts.run', 'story.run', 'story.people', 'field.rooms', 'field.machines', 'field.things', 'field.weapons', 'field.flesh', 'field.dread', 'field.hiding', 'synth.machines', 'music.hits', 'synth.body', 'synth.interface', 'fight.weapons', 'spell.spells', 'arts.small', 'arts.middle', 'arts.great', 'arts.last', 'arts.rest', 'fight.voices', 'fight.dread']; os.makedirs(out, exist_ok=True); bank = os.path.join(out, 'bank.txt'); old = {}
    if os.path.exists(bank): old = {l.split()[0]: l.split() for l in open(bank).read().split('\n')[1:] if l}
    with ProcessPoolExecutor(4) as ex:
        for rows in ex.map(part, [(*m.split('.'), out) for m in mods]): old.update({r[0]: [r[0], r[1], str(r[2]), f'{r[3]:.3f}', str(r[4]), f'{r[5]:.1f}', f'{r[6]:.1f}'] for r in rows})
    open(bank, 'w').write('name kind loop seconds ears rms peak\n' + '\n'.join(' '.join(old[k]) for k in sorted(old)) + '\n'); print(len(old), 'sounds', sum(os.path.getsize(os.path.join(out, f)) for f in os.listdir(out)) >> 10, 'KB')
