"""Recorded takes (takes.opus, made with ElevenLabs sound effects and speech; see ASSETS.md) cut into single sounds."""
import os, subprocess
import numpy as np
from dsp import *
HERE = os.path.dirname(os.path.abspath(__file__)); _all = None
def take(name):
    global _all
    if _all is None:
        x = np.frombuffer(subprocess.run(['ffmpeg', '-v', 'error', '-i', os.path.join(HERE, 'takes.opus'), '-ac', '1', '-ar', str(R), '-f', 'f32le', '-'], capture_output=True, check=True).stdout, '<f4'); _all = (x, {n: (int(a), int(l)) for n, a, l in (q.split(':') for q in open(os.path.join(HERE, 'takes.txt')).read().split())})
    a, l = _all[1][name]; return _all[0][a:a + l].astype('f8')
def loud(x, step=441): n = len(x) // step; return 20 * np.log10(np.sqrt((x[:n * step].reshape(n, step) ** 2).mean(1) + 1e-12))
def events(name, gap=.12, under=30, least=.02, pre=.004, tail=.06, floor=-56):
    """Everything in a take that stands out, one after the other."""
    x = take(name); d = loud(x); hot = d > max(d.max() - under, floor); out = []; i = 0; n = len(hot)
    while i < n:
        if not hot[i]: i += 1; continue
        j = i; q = 0
        while j < n and q <= gap * 100: q = 0 if hot[j] else q + 1; j += 1
        e = j - q
        if (e - i) / 100 >= least: a = max(0, i * 441 - int((pre + .01) * R)); b = min(len(x), e * 441 + round(tail * R)); out.append(x[a:b])
        i = j
    return out
def best(ev, n): return sorted(ev, key=lambda e: -np.abs(e).max())[:n]
def part(name, a, b): x = take(name); return x[round(a * R):round(b * R)]
def trim(x, under=40): d = loud(x); h = np.where(d > d.max() - under)[0]; return x[max(0, h[0] * 441 - 200):(h[-1] + 1) * 441 + 1500]
def snap(x, k=.1, pre=.002):
    """Starts right at the hit."""
    e = np.abs(x); return x[max(0, int(np.argmax(e > e.max() * k)) - round(pre * R)):]
def ring(x, cross=.6):
    """A steady stretch of sound made into a loop: its end is laid over its beginning."""
    c = round(cross * R); k = np.linspace(0, 1, c); y = x[:-c].copy(); y[:c] = x[:c] * np.sqrt(k) + x[-c:] * np.sqrt(1 - k); return y
def lines(name, count):
    """A spoken take cut at its longest pauses into so many lines."""
    x = take(name); d = loud(x); quiet = d < d.max() - 36; gaps = []; i = 0
    while i < len(d):
        if quiet[i]:
            j = i
            while j < len(d) and quiet[j]: j += 1
            if i > 0 and j < len(d): gaps.append((j - i, i, j))
            i = j
        else: i += 1
    cut = sorted(sorted(gaps, reverse=True)[:count - 1], key=lambda g: g[1]); marks = [0] + [(g[1] + g[2]) // 2 for g in cut] + [len(d)]; return [trim(x[marks[k] * 441:marks[k + 1] * 441], 38) for k in range(count)], [g[0] / 100 for g in cut]
def speaker(x):
    """A voice out of a horn loudspeaker in a corridor."""
    y = filt(filt(x, 380, 5200, 3), 380, 5200, 1); y = drive(y / np.abs(y).max() * .9, 2.2) + .25 * filt(y, 900, 2200) / np.abs(y).max(); click = np.zeros(round(.09 * R)); click[:300] = noise(300 / R) * np.linspace(.12, 0, 300); return np.concatenate([click, y, click * .7])

PA = ['breach', 'chamber', 'dark', 'power', 'lockdown', 'lockdown_over', 'gas', 'gas_over', 'flood', 'flood_over', 'fault', 'alarm', 'wall', 'growth'], ['done', 'two_left', 'one_left', 'all_done', 'called', 'open', 'closed', 'three_minutes', 'sixty', 'thirty', 'ten', 'last', 'contact_lost', 'lost', 'won', 'depart']
def run(put):
    """put(name, sound, loudness, loop=False, quality)"""
    hits = dict(concrete=best(events('concrete1') + events('concrete2'), 7), metal=events('metal1', tail=.25) + events('metal2', tail=.25), grating=best(events('grating1', tail=.2), 7) + best(events('grating2', tail=.2), 2), wood=best(events('wood1', gap=.05, tail=.04) + events('wood2', gap=.05, tail=.04), 8), organic=best(events('organic1', gap=.05, least=.03) + events('organic2', gap=.05, least=.03), 7), wet=[trim(take('puddle1')), trim(take('puddle2'))]); short = lambda e, s: edges(e[:round(s * R)], .001, min(.08, len(e[:round(s * R)]) / R * .4))
    for k, l in hits.items():
        l = [short(snap(e), .9 if k in ('metal', 'grating') else .45) for e in l]
        if k == 'wet': l += [shift(l[0], .9), shift(l[1], 1.12), shift(l[0], 1.2)]
        for i, e in enumerate(l[:8]): put(f'hand_{k}_{i}', level(e, -3), 'hit')
    soft = [short(snap(e), .3) for e in hits['concrete']]
    for i, e in enumerate(soft[:5]): put(f'hand_fabric_{i}', level(filt(e, 60, 900), -6), 'hit'); put(f'hand_rubber_{i}', level(filt(e, 70, 2200) + .4 * shift(np.pad(filt(e, 100, 1500), (0, 2000)), .8)[:len(e)], -4), 'hit'); put(f'hand_plastic_{i}', level(shift(short(snap(hits['wood'][i % len(hits['wood'])]), .3), 1.35), -4), 'hit'); g = modes(.35, [(2310, .5, .05), (3720, .35, .035), (5150, .2, .02), (812, .5, .06)]); e = e[:len(g)]; g[:len(e)] += e * .8; put(f'hand_glass_{i}', level(g, -5), 'hit')
    for i in range(4): e = snap(hits['concrete'][i]); n = round(.5 * R); b = np.sin(sweep(np.linspace(95, 44, n))) * env(n, .002, .09); y = b * .8; s = shift(e, .62)[:n]; y[:len(s)] += s / np.abs(s).max() * .55; put(f'land_{i}', level(edges(y), -2), 'hit')
    for i, (a, b) in enumerate(((.6, 5.6), (6.4, 11))): put(f'stalker_idle_{i}', level(edges(part('stalker_idle1', a, b), .3, .5), -4, -20), 'voice')
    put('stalker_idle_2', level(edges(part('stalker_idle2', .5, 6.8), .3, .6), -4, -20), 'voice'); put('stalker_idle_3', level(edges(part('stalker_idle3', .6, 7), .3, .6), -4, -20), 'voice')
    for i in (1, 2, 3): put(f'stalker_leap_{i - 1}', level(edges(trim(take(f'stalker_leap{i}')), .005, .15), -1.5), 'voice'); put(f'howler_scream_{i - 1}', level(edges(drive(level(trim(take(f'howler_scream{i}')) + 0, -1), 1.6), .003, .3), -.8), 'voice'); put(f'brute_roar_{i - 1}', level(edges(trim(take(f'brute_roar{i}')), .004, .2), -1), 'voice'); put(f'strike_{i - 1}', level(edges(trim(take(f'strike{i}'), 30), .002, .15), -2), 'voice')
    for i, (n, a, b) in enumerate((('howler_idle1', .8, 9.6), ('howler_idle2', 2, 8.6), ('howler_idle2', 9.8, 14.6), ('howler_idle3', .8, 7.2))): put(f'howler_idle_{i}', level(edges(shift(part(n, a, b), .9), .3, .5), -4, -20), 'voice')
    for i in (1, 2): x = trim(take(f'howler_inhale{i}')); n = round(2.3 * R); k = len(x) // n; y = shift(x[:round(4.4 * R)], 1.9) if True else x; y = y[:n]; put(f'howler_inhale_{i - 1}', level(edges(y * np.linspace(.35, 1, len(y)), .05, .04), -3), 'voice')
    for i, (n, a, b) in enumerate((('brute_idle1', .4, 4.3), ('brute_idle1', 4.4, 11.6), ('brute_idle2', .4, 6.6), ('brute_idle2', 6.7, 11.8), ('brute_idle3', 1.4, 7.3), ('brute_idle3', 7.4, 11.8))): put(f'brute_idle_{i}', level(edges(part(n, a, b), .15, .4), -4, -18), 'voice')
    for i in (1, 2, 3): put(f'spore_idle_{i - 1}', level(edges(shift(part(f'spore_idle{i}', .8, 7.6), .86), .2, .5), -5, -22), 'voice')
    for i in (1, 2): h = trim(take(f'spore_burst{i}'))[:round(2.6 * R)]; h = h / np.abs(h).max(); n = len(h); k = np.arange(n) / R; w = np.interp(np.arange(n), np.arange(len(hits['organic'][i])), hits['organic'][i], right=0); w2 = shift(hits['organic'][i + 1], .5); y = h * np.exp(-k / 1.1) * .7; y[:len(w2)] += w2 / np.abs(w2).max(); y += np.sin(sweep(np.linspace(120, 38, n))) * np.exp(-k / .1) * .8; put(f'spore_burst_{i - 1}', level(edges(y, .002, .4), -2), 'voice'); put(f'stunned_{i - 1}', level(edges(trim(take(f'stunned{i}')), .01, .3), -3), 'voice'); put(f'turning_{i - 1}', level(edges(trim(take(f'turning{i}')), .05, .3), -2, -19), 'voice')
    for i in range(3): x = trim(take(f'distant{i + 1}'), 44); put(f'distant_{i}', level(edges(shift(x, .72), .1, 1), -3), 'far'); put(f'distant_{i + 3}', level(edges(shift(x, .5 + .06 * i), .1, 1), -3), 'far')
    for i in (1, 2): put(f'mask_breath_{i - 1}', level(ring(part(f'mask_breath{i}', .5, 7.5)), -6, -24), 'voice', loop=True)
    co = [e for n in ('cough1', 'cough2') for e in events(n, gap=.25, under=26)]; [put(f'cough_{i}', level(edges(snap(e, .1, .01), .004, .08), -4), 'voice') for i, e in enumerate(best(co, 4))]
    gr = events('grunt1', gap=.2, under=30); [put(f'grunt_{i}', level(edges(e, .004, .1), -4), 'voice') for i, e in enumerate(best(gr, 2))]; put('grunt_2', level(edges(shift(best(gr, 1)[0], .88), .004, .1), -4), 'voice')
    for i in (1, 2): put(f'door_{i - 1}', level(edges(trim(take(f'door{i}')), .02, .25), -3), 'thing'); put(f'doorbreak_{i - 1}', level(edges(snap(take(f'doorbreak{i}')), .002, .5), -1), 'thing'); put(f'glass_{i - 1}', level(edges(snap(take(f'glass{i}')), .002, .4), -1.5), 'thing'); g = snap(take(f'generator{i}'), .15, .05); put(f'generator_start_{i - 1}', level(edges(g[:round(4.5 * R)], .01, 1.2), -3, -17), 'thing'); put(f'switch_{i - 1}', level(edges(snap(take(f'switch{i}'))[:round(1.6 * R)], .001, .5), -2), 'thing'); put(f'flare_start_{i - 1}', level(edges(snap(take(f'flare{i}'))[:round(1.6 * R)], .002, .5), -4), 'thing')
    put('generator_loop', level(ring(part('generator2', 3, 7.6), .8), -6, -19), 'thing', loop=True); put('flare_loop', level(ring(part('flare1', 3, 9.5), .8), -7, -23), 'thing', loop=True); put('gas_loop', level(ring(part('gas1', 5, 9.6), .8), -7, -21), 'thing', loop=True); put('gas_burst_0', level(edges(snap(part('gas1', 0.9, 2.6)), .002, .3), -1.5), 'thing'); put('gas_burst_1', level(edges(part('gas2', 0, 2.4), .002, .6), -3), 'thing')
    po = events('pound1', gap=.10, tail=.45) + events('pound2', gap=.06, tail=.3); [put(f'pound_{i}', level(edges(snap(e)[:round(1.2 * R)], .001, .25), -1.5), 'thing') for i, e in enumerate(best(po, 7))]
    sq = events('valve1', gap=.10, under=24, floor=-60) + events('valve2', gap=.10, under=30, floor=-60); sq = [e for e in sq if .08 < len(e) / R]; [put(f'valve_{i}', level(edges(snap(e, .15, .02)[:round(1.1 * R)], .01, .12), -6), 'thing') for i, e in enumerate(best(sq, 6))]
    a = np.concatenate([take('arc1'), take('arc2')]); [put(f'arc_{i}', level(edges(filt(a[round(s * R):round(s * R) + 30870], 120), .001, .3) * np.exp(-np.arange(30870) / R / .22), -2), 'thing') for i, s in enumerate((.42, 6.98, 9.0 + .55, 2.1, 4.2))]
    put('vent_0', level(edges(part('vent1', .2, 5.5), .1, .8), -4, -20), 'thing'); put('vent_1', level(edges(part('vent1', 4.4, 9.6), .1, .8), -4, -20), 'thing'); put('vent_2', level(edges(part('vent2', 1, 7.4), .1, .8), -4, -20), 'thing')
    put('groan_0', level(edges(trim(part('groan1', 1.5, 14), 40), .1, 1.5), -4, -21), 'far'); put('groan_1', level(edges(part('groan2', 1.1, 7), .1, 1.2), -4, -21), 'far'); put('groan_2', level(edges(part('groan2', 7.2, 14), .05, 1.5), -4, -21), 'far'); put('groan_3', level(edges(shift(part('groan1', 2, 11), .7), .3, 2), -4, -21), 'far')
    ha = best(events('handling1', gap=.12, under=34) + events('handling2', gap=.12, under=34), 9); [put(f'{"drop" if i < 4 else "pickup"}_{i if i < 4 else i - 4}', level(edges(snap(e)[:round(.7 * R)], .002, .1), -5), 'thing') for i, e in enumerate(ha)]
    put('splash_0', level(edges(snap(take('water1'))[:round(2.2 * R)], .002, .8), -3), 'thing'); put('splash_1', level(edges(snap(take('water2'))[:round(2.0 * R)], .002, .8), -3), 'thing'); w = take('water2'); [put(f'stroke_{i}', level(edges(w[round(s * R):int((s + .85) * R)], .06, .35), -6), 'thing') for i, s in enumerate((3.1, 4.6, 6.0, 7.7, 9.4))]
    for v, names in ((1, PA[0]), (2, PA[1])):
        l, g = lines(f'voice{v}', len(names)); print(f'voice{v}: pauses {min(g):.2f}..{max(g):.2f}', ' '.join(f'{n}={len(x) / R:.1f}' for n, x in zip(names, l))); [put(f'pa_{n}', level(speaker(x), -2, -15), 'speech') for n, x in zip(names, l)]
    l, g = lines('voice3', 13); print(f'voice3: pauses {min(g):.2f}..{max(g):.2f}', ' '.join(f'{len(x) / R:.1f}' for x in l)); [put(f'lesson_{i}', level(edges(filt(x, 90, 12000), .01, .05), -2, -17), 'speech') for i, x in enumerate(l)]
