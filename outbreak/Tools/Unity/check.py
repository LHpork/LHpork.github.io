"""Compiles the project's assemblies and the packages they need with the compiler and the assemblies of a Unity editor, without starting it.
   check.py <Editor/Data> <folder with unpacked packages> <out> [player|editor ...] [-- assembly ...]
It answers one question: would the scripts compile, for the headset and in the editor. It runs nothing."""
import sys, os, re, json, glob, subprocess, hashlib, concurrent.futures as cf
data, packs, out = sys.argv[1:4]; rest = sys.argv[4:]; wanted = rest[rest.index('--') + 1:] if '--' in rest else []; kinds = [a for a in rest if a in ('player', 'editor')] or ['player', 'editor']; here = os.path.dirname(os.path.abspath(__file__)); project = os.path.join(here, '..', '..', 'Assets'); VERSION = '6000.3.28f1'
def number(v):
    m = re.match(r'(\d+)(?:\.(\d+))?(?:\.(\d+))?(?:([abfp]|-[a-z.]*)(\d+)?)?', v.strip()); return None if not m else (int(m[1]), int(m[2] or 0), int(m[3] or 0), {'a': 0, 'b': 1, 'f': 2, 'p': 3}.get((m[4] or 'f')[-1:], -1) if m[4] else 2, int(m[5] or 0))
def within(v, e):
    v, e = number(v), e.strip()
    if not e: return True
    if e[0] in '[(':
        a = [x.strip() for x in e[1:-1].split(',')]
        if len(a) == 1: return v == number(a[0])
        return (not a[0] or (v >= number(a[0]) if e[0] == '[' else v > number(a[0]))) and (not a[1] or (v <= number(a[1]) if e[-1] == ']' else v < number(a[1])))
    return v >= number(e)
def managed(p):      # has it a header for the common language runtime?
    b = open(p, 'rb').read(1024)
    if b[:2] != b'MZ': return False
    o = int.from_bytes(b[60:64], 'little') + 24; wide = b[o:o + 2] == b'\x0b\x02'; d = o + (112 if wide else 96) + 14 * 8; return int.from_bytes(b[d:d + 4], 'little') != 0
strip = lambda s: re.sub(r',(\s*[}\]])', r'\1', re.sub(r'(?m)^\s*//.*$', '', s))
versions, roots = {}, []
manifest = json.load(open(os.path.join(here, '..', '..', 'Packages', 'manifest.json')))['dependencies'] if os.path.exists(os.path.join(here, '..', '..', 'Packages', 'manifest.json')) else {}
for d in glob.glob(packs + '/*') + glob.glob(data + '/Resources/PackageManager/BuiltInPackages/*'):
    p = os.path.join(d, 'package.json')
    if os.path.isdir(d) and os.path.exists(p): j = json.load(open(p, encoding='utf-8-sig')); versions[j['name']] = j['version']; roots.append(d)
asm, guid, dlls, refs_ = {}, {}, [], []
SKIP = {'com.unity.visualeffectgraph', 'com.unity.render-pipelines.high-definition', 'com.unity.render-pipelines.high-definition-config', 'com.unity.sentis', 'com.unity.path-tracing', 'com.unity.2d.sprite', 'com.unity.2d.tilemap', 'com.unity.modules.uielementsnative', 'com.unity.multiplayer.center', 'com.unity.xr.compositionlayers', 'com.unity.textmeshpro'}      # not in this project
for n in SKIP: versions.pop(n, None)
for r in [project] + [r for r in roots if os.path.basename(r) not in SKIP]:
    for path, ds, fs in os.walk(r):
        ds[:] = [d for d in ds if not d.endswith('~') and not d.startswith('.')]
        for f in fs:
            p = os.path.join(path, f)
            if f.endswith('.asmdef'):
                j = json.loads(strip(open(p, encoding='utf-8-sig').read())); j['dir'] = path; j['mine'] = r == project; asm[j['name']] = j; m = p + '.meta'
                if os.path.exists(m): guid[re.search(r'guid: (\w+)', open(m).read())[1]] = j['name']
            elif f.endswith('.asmref'): refs_.append((json.loads(strip(open(p, encoding='utf-8-sig').read()))['reference'], path))
            elif f.endswith('.dll') and os.path.exists(p + '.meta'):
                m = open(p + '.meta').read()
                if 'PluginImporter' in m and 'RoslynAnalyzer' not in m and managed(p): dlls.append((p, 'isExplicitlyReferenced: 1' in m, 'Editor' in p or bool(re.search(r'Any:\s*\n\s*second:\s*\n\s*enabled: 0', m)) and not re.search(r'Android: Android\s*\n\s*second:\s*\n\s*enabled: 1', m)))
def defines(kind):
    d = ['UNITY_6000_3_28', 'UNITY_6000_3', 'UNITY_6000', 'UNITY_5_3_OR_NEWER', 'UNITY_5_4_OR_NEWER', 'UNITY_5_5_OR_NEWER', 'UNITY_5_6_OR_NEWER', 'UNITY_ANDROID', 'UNITY_ANDROID_API', 'PLATFORM_ANDROID', 'ENABLE_INPUT_SYSTEM', 'ENABLE_VR', 'ENABLE_AUDIO', 'ENABLE_MICROPHONE', 'ENABLE_UNITYWEBREQUEST', 'ENABLE_PROFILER', 'CSHARP_7_OR_LATER', 'CSHARP_7_3_OR_NEWER', 'NET_STANDARD_2_1', 'NET_STANDARD', 'NETSTANDARD', 'NETSTANDARD2_1', 'NETSTANDARD2_1_OR_GREATER', 'TRACE', 'ENABLE_VIDEO', 'ENABLE_TEXTURE_STREAMING', 'INCLUDE_DYNAMIC_GI', 'ENABLE_SCRIPTING_GC_WBARRIERS', 'PLATFORM_SUPPORTS_MONO', 'UNITY_ASSERTIONS', 'ENABLE_MONO_BDWGC']
    for y in range(2017, 2024): d += [f'UNITY_{y}_{k}_OR_NEWER' for k in (1, 2, 3, 4)]
    d += [f'UNITY_6000_{k}_OR_NEWER' for k in range(4)]; return d + (['UNITY_EDITOR', 'ENABLE_UNITY_COLLECTIONS_CHECKS', 'UNITY_EDITOR_64', 'UNITY_EDITOR_WIN', 'UNITY_INCLUDE_TESTS', 'ENABLE_MONO', 'DEBUG'] if kind == 'editor' else ['ENABLE_IL2CPP', 'PLATFORM_HAS_CUSTOM_MUTEX'])
def files(j):
    r = []
    for root in [j['dir']] + [p for n, p in refs_ if (guid.get(n[5:]) if n.startswith('GUID:') else n) == j['name']]:
        for path, ds, fs in os.walk(root):
            if path != root and any(f.endswith(('.asmdef', '.asmref')) for f in fs): ds[:] = []; continue
            ds[:] = [d for d in ds if not d.endswith('~') and not d.startswith('.')]; r += [os.path.join(path, f) for f in fs if f.endswith('.cs')]
    return sorted(r)
def build(kind):
    od = os.path.join(out, kind); os.makedirs(od, exist_ok=True); base = defines(kind); ed = kind == 'editor'; done = {}
    engine = glob.glob(data + '/Managed/UnityEngine/*.dll') + ([data + '/Managed/UnityEditor.Graphs.dll'] if ed else []) if ed else glob.glob(data + '/PlaybackEngines/AndroidPlayer/Variations/il2cpp/Managed/*.dll'); engine = [e for e in engine if re.match(r'Unity(Engine|Editor)', os.path.basename(e)) and (ed or 'UnityEditor' not in e)]
    if ed: engine += [data + '/PlaybackEngines/AndroidPlayer/' + x for x in ('UnityEditor.Android.Extensions.dll', 'Unity.Android.Types.dll', 'Unity.Android.Gradle.dll')]
    lib = [data + '/NetStandard/ref/2.1.0/netstandard.dll'] + glob.glob(data + '/NetStandard/compat/2.1.0/shims/netfx/*.dll') + glob.glob(data + '/NetStandard/compat/2.1.0/shims/netstandard/*.dll') + (glob.glob(data + '/NetStandard/EditorExtensions/*.dll') if ed else []) + glob.glob(data + '/NetStandard/Extensions/2.0.0/*.dll')
    def fits(j):
        inc, exc = j.get('includePlatforms') or [], j.get('excludePlatforms') or []; here = 'Editor' if ed else 'Android'
        return (here in inc if inc else here not in exc)
    def defs(j):
        d = list(base)
        for v in j.get('versionDefines') or []:
            have = VERSION if v['name'] == 'Unity' else versions.get(v['name']); 
            if have and within(have, v['expression']): d.append(v['define'])
        return d
    def need(name, chain=()):
        if name in done: return done[name]
        j = asm.get(name)
        if j is None or not fits(j) or name in chain: return None
        d = defs(j)
        for c in j.get('defineConstraints') or []:
            if not any((x.strip()[1:] not in d) if x.strip().startswith('!') else x.strip() in d for x in c.split('||')): done[name] = None; return None
        refs, broken = [], False
        for r in (j.get('references') or []) + ([] if '/com.unity.ugui' in j['dir'] or j.get('noEngineReferences') else ['Unity.ugui']):      # Unity gives everybody the old interface
            n = guid.get(r[5:]) if r.startswith('GUID:') else r
            for m in ['UnityEngine.UI', 'UnityEditor.UI'] if n == 'Unity.ugui' else [n]:
                k = need(m, chain + (name,)) if m else None
                if k is True: broken = True
                elif k: refs.append(k)
        refs = list(dict.fromkeys(refs))
        if broken: done[name] = True; fails.append(name + ' (waits)'); return True
        src = files(j)
        if not src: done[name] = None; return None
        over, pre = j.get('overrideReferences'), set(j.get('precompiledReferences') or []); extra = {}
        for p, explicit, editor in dlls:
            if (os.path.basename(p) in pre if over else not explicit) and (ed or not editor): extra.setdefault(os.path.basename(p), p)
        dll = os.path.join(od, name + '.dll'); key = hashlib.sha1((repr(sorted(set(d))) + repr(refs) + ''.join(f'{f}{os.path.getmtime(f)}' for f in src) + ''.join(str(os.path.getmtime(r)) for r in refs)).encode()).hexdigest(); stamp = dll + '.key'
        if os.path.exists(dll) and os.path.exists(stamp) and open(stamp).read() == key: done[name] = dll; return dll
        rsp = dll + '.rsp'; ref = lib + ([] if j.get('noEngineReferences') else engine) + refs + list(extra.values())
        with open(rsp, 'w') as f: f.write('\n'.join(['-target:library', '-nostdlib', '-langversion:9.0', '-nologo', '-deterministic', '-optimize+', '-nowarn:0169,0649,0282,1701,1702,0618,0612,0414,0067,8632,0436,CS1591', f'-out:"{dll}"'] + (['-unsafe+'] if j.get('allowUnsafeCode') else []) + (['-warn:4'] if j['mine'] else ['-warn:0']) + ['-define:' + ';'.join(dict.fromkeys(d))] + [f'-r:"{x}"' for x in dict.fromkeys(ref)] + [f'"{s}"' for s in src]))
        p = subprocess.run(['dotnet', data + '/DotNetSdkRoslyn/csc.dll', '-noconfig', '@' + rsp], capture_output=True, text=True); msg = (p.stdout + p.stderr).strip()
        if p.returncode: print(f'== {kind} {name}: FAILED\n' + '\n'.join(l.replace(packs + '/', '').replace(data + '/Resources/PackageManager/BuiltInPackages/', '')[:230] for l in msg.splitlines()[:int(os.environ.get('LINES', 12))])); done[name] = True; fails.append(name); return True
        if msg and j['mine']: print(f'== {kind} {name}:\n' + '\n'.join(msg.splitlines()[:40]))
        open(stamp, 'w').write(key); done[name] = dll; print(f'   {kind} {name}: {len(src)} files'); return dll
    fails = []; names = wanted or [n for n, j in asm.items() if j['mine']]
    for n in names:
        if need(n) is None: print(f'   {kind} {n}: not for this platform')
    return fails
if __name__ == '__main__':
    bad = []
    with cf.ThreadPoolExecutor(2) as ex: [bad.extend(f) for f in ex.map(build, kinds)]
    print('all compile' if not bad else 'failed: ' + ', '.join(bad)); sys.exit(1 if bad else 0)
