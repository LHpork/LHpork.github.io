"""The voices of the campaign: takes spoken with ElevenLabs (story.opus and people.opus, with a .txt each that says where every take begins; see ASSETS.md), cut into lines and put where they are heard from:
the loudspeaker, the radio, an old tape, or the room itself."""
import os, re, subprocess
import numpy as np
from dsp import *
HERE = os.path.dirname(os.path.abspath(__file__)); SOLO = os.path.join(HERE, '../../Assets/OUTBREAK/Scripts/Simulation/Solo')
# Which lines each take holds, in the order they are spoken, and how each is heard: p loudspeaker, r radio, t tape, c close by, o the organism.
TAKES = dict(
    admin='p a_morning a_door a_out a_ward a_corridor a_below a_recovered a_buses a_phase | t 3 29 41 47',
    voss1='r v_first v_nine v_hear v_hide v_card v_go v_lab v_formula v_power v_mix v_lie v_down',
    voss2='r v_brute v_lost v_reactor v_rail v_eighty v_hoist v_bloom v_air v_flower v_better',
    voss3='r v_confess v_core', voss4='r v_look v_coolant v_warm v_top v_burn m_alone', voss5='t 12 51',
    mara1='r m_first m_name m_dish m_come m_bloom | c m_door m_free m_look m_hide m_clear m_canteen m_voss',
    mara2='c m_cells m_palms m_now m_warden m_run m_lift m_wait | r m_burn m_lock m_lock2 m_after',
    wren='p w_hello w_way w_open w_nine | t 30', ines='c i_help i_thanks i_truth | t 35', tomas='r t_radio t_stay', men='t 7 18 24', origin='o o_nine o_cold o_hand o_together o_all',
    mara3='c m_back m_kept m_long m_gone m_late m_wreck m_away m_killed m_locker m_loud m_same m_years',
    mara4='c m_above m_dark m_getup m_never m_over m_thanks m_yes m_notyet m_nodeal m_fine m_friend',
    mara5='c m_tip m_tip2 m_hold m_promise x_worked x_and x_scratch x_allright x_radio x_address x_fold',
    ines2='c i_back i_nobody i_hear i_look i_study i_same i_still i_thank i_yes i_no', ines3='c i_fine i_tip i_tip2 i_promise x_with x_nohelp x_hand x_word x_big',
    tomas2='c t_back t_kept t_late t_feed t_hear t_fine t_friend t_no', tomas3='c t_thank t_tip t_promise x_enough x_wrong x_said x_company x_blanket',
    anna='c n_back n_kept n_drawn n_hear n_fine n_no n_thank n_tip n_promise x_left x_yesterday x_coming x_people x_drew x_also', voss6='r v_camera v_killed')
def words():
    """What each line says: a long line has to come out longer than a short one."""
    said = {'vo_' + k: s for k, s in re.findall(r'\["(\w+)"\] = \(\w+, "([^"]*)"\)', open(os.path.join(SOLO, 'Script.cs'), encoding='utf-8').read())}
    f = open(os.path.join(SOLO, 'Finds.cs'), encoding='utf-8').read(); f = f[f.index('static Find()'):]
    for i, m in enumerate(re.finditer(r'^\s+(Doc|Log|Someone|Jar|Plan|Rare)\((.*)', f, re.M)):
        if m[1] == 'Log': said[f'log_{i}'] = re.findall(r'"([^"]*)"', m[2])[2]
    return said
def order(take): return [(p.split()[0], ('log_' + n if n.isdigit() else 'vo_' + n)) for p in TAKES[take].split(' | ') for n in p.split()[1:]]
def loud(x, step=441): n = len(x) // step; return 20 * np.log10(np.sqrt((x[:n * step].reshape(n, step) ** 2).mean(1) + 1e-12))
def cut(x, texts):
    """The pauses between the lines are not always longer than those within them, so the cuts are chosen that fit the lengths of the lines best as well."""
    d = loud(x); quiet = d < np.percentile(d, 95) - 34; gaps = []; i = 0
    while i < len(d):
        j = i
        while j < len(d) and quiet[j] == quiet[i]: j += 1
        if quiet[i] and i > 0 and j < len(d) and j - i >= 18: gaps.append((i, j))
        i = j
    said = np.cumsum([0] + [j - i for i, j in gaps]); first = int(np.argmax(~quiet)); last = len(d) - int(np.argmax(~quiet[::-1])); ends = [first] + [g[0] for g in gaps] + [last]; starts = [first] + [g[1] for g in gaps]
    n, m = len(texts), len(gaps); size = np.array([len(t) + 6 * len(re.findall(r'[.?!]', t)) for t in texts], float); pace = (last - first - n * 80) / size.sum(); best = np.full((n + 1, m + 2), 1e9); back = np.zeros((n + 1, m + 2), int); best[0, 0] = 0
    for k in range(1, n + 1):
        for e in range(k, m + 2):
            if k == n and e != m + 1: continue
            for s in range(k - 1, e):
                have = ends[e] - starts[s]; cost = best[k - 1, s] + 9 * np.log(max(1, have) / (size[k - 1] * pace)) ** 2 - (min(1.3, (gaps[e - 1][1] - gaps[e - 1][0]) / 100) * 2.2 if e <= m else 0)
                if cost < best[k, e]: best[k, e] = cost; back[k, e] = s
    out = []; e = m + 1
    for k in range(n, 0, -1): s = back[k, e]; out.append((starts[s], ends[e])); e = s
    out.reverse(); return [x[max(0, a * 441 - 1300):b * 441 + 3500] for a, b in out], [(b - a) / (size[i] * pace) for i, (a, b) in enumerate(out)]
def radio(x): y = filt(filt(x, 260, 4300, 2), 260, 4300, 1); y = drive(y / np.abs(y).max() * .8, 1.7); h = filt(noise(len(y) / R + .2), 900, 4000)[:len(y)] * .007; c = np.zeros(1800); c[:500] = noise(500 / R) * np.linspace(.13, 0, 500); return np.concatenate([c, y + h, c[:1200] * .8])
def horn(x): y = filt(filt(x, 380, 5200, 3), 380, 5200, 1); y = drive(y / np.abs(y).max() * .9, 2.0) + .2 * filt(y, 900, 2200) / np.abs(y).max(); w = reverb(np.concatenate([y, np.zeros(R // 2)]), .22, 1.1, 3500, tail=False).mean(1); return w
def tape(x):
    n = len(x); k = np.arange(n) + 9 * np.sin(np.arange(n) / R * 2 * pi * .9) + 2.5 * np.sin(np.arange(n) / R * 2 * pi * 6.3); y = np.interp(k, np.arange(n), x); y = drive(filt(y, 180, 6000) / np.abs(x).max(), 1.5); pad = round(.25 * R); y = np.concatenate([np.zeros(pad), y, np.zeros(pad)]); y += filt(noise(len(y) / R + .1), 1500, 8000)[:len(y)] * .012; c = noise(.012) * np.linspace(.3, 0, round(.012 * R)); y[600:600 + len(c)] += c; y[-2500:-2500 + len(c)] += c * .8; return y
def organism(x):
    """Many throats saying the same thing, not quite together."""
    pad = lambda y, at: np.concatenate([np.zeros(round(at * R)), y, np.zeros(round(.8 * R))]); parts = [pad(shift(x, .84), 0), pad(shift(x, .62), .02) * .8, pad(shift(x, 1.12), .05) * .4, pad(shift(x, .42), 0) * .55]; n = max(map(len, parts)); y = sum(np.pad(p, (0, n - len(p))) for p in parts); return reverb(filt(y, 60, 7000), .45, 2.4, 2600, tail=False).mean(1)
HEARD = dict(p=horn, r=radio, t=tape, c=lambda x: filt(x, 80, 14000), o=organism)
def run(put, tapes='story'):
    said = words(); x = np.frombuffer(subprocess.run(['ffmpeg', '-v', 'error', '-i', os.path.join(HERE, tapes + '.opus'), '-ac', '1', '-ar', str(R), '-f', 'f32le', '-'], capture_output=True, check=True).stdout, '<f4').astype('f8')
    for q in open(os.path.join(HERE, tapes + '.txt')).read().split():
        take, a, l = q.split(':'); names = order(take); parts, fit = cut(x[int(a):int(a) + int(l)], [said[n] for _, n in names]); print(take, ' '.join(f'{n[3:]}={len(y) / R:.1f}s/{f:.2f}' for (_, n), y, f in zip(names, parts, fit)))
        for (how, n), y in zip(names, parts): put(n, level(edges(HEARD[how](y), .004, .06), -2, -17 if how != 'o' else -15), 'speech')
def people(put): run(put, 'people')
