"""Compiles every shader of the game for Vulkan with the DirectX shader compiler, against the include files of the real render pipeline, as the headset
   would use them (two eyes at once), without starting Unity.      shaders.py <Editor/Data> <dxc> [out]"""
import sys, os, re, glob, subprocess, itertools, tempfile
data, dxc = sys.argv[1:3]; here = os.path.dirname(os.path.abspath(__file__)); folder = os.path.join(here, '..', '..', 'Assets', 'OUTBREAK', 'Resources', 'Shaders'); tmp = sys.argv[3] if len(sys.argv) > 3 else tempfile.mkdtemp(); os.makedirs(tmp, exist_ok=True); packs = data + '/Resources/PackageManager/BuiltInPackages'
link = os.path.join(tmp, 'Packages'); os.path.islink(link) or os.symlink(packs, link); bad = n = 0
# What Unity's own compiler puts in front of every shader.
HEAD = '''#define SHADER_API_VULKAN 1
#define SHADER_API_MOBILE 1
#define UNITY_COMPILER_DXC 1
#define SHADER_TARGET 45
#define UNITY_VERSION 60003028
#define UNITY_NO_DXT5nm 1
'''
for f in sorted(glob.glob(folder + '/*.shader')):
    s = open(f).read(); body = re.search(r'HLSLPROGRAM(.*?)ENDHLSL', s, re.S)[1]; vert, frag = re.search(r'#pragma vertex (\w+)', body)[1], re.search(r'#pragma fragment (\w+)', body)[1]; words = [[w for w in m.split() if w != '_'] for m in re.findall(r'#pragma multi_compile\w* (.*)', body)]
    for stereo in ([], ['STEREO_MULTIVIEW_ON']):
        for on in itertools.product(*[[None] + w for w in words]):
            for stage, entry in (('vs', vert), ('ps', frag)):
                src = HEAD + ('#define SHADER_STAGE_VERTEX 1\n' if stage == 'vs' else '#define SHADER_STAGE_FRAGMENT 1\n') + ''.join(f'#define {k} 1\n' for k in stereo + [x for x in on if x]) + re.sub(r'(?m)^\s*#pragma.*$', '', body); p = os.path.join(tmp, os.path.basename(f) + f'.{stage}.hlsl'); open(p, 'w').write(src); n += 1
                r = subprocess.run([dxc, '-T', stage + '_6_2', '-E', entry, '-spirv', '-fspv-target-env=vulkan1.1', '-fvk-use-dx-layout', '-HV', '2018', '-I', tmp, '-I', folder, '-Wno-conversion', '-Wno-ignored-attributes', '-Wno-macro-redefined', '-Fo', p + '.spv', p], capture_output=True, text=True)
                if r.returncode: bad += 1; print(f'{os.path.basename(f)} {stage} {stereo} {on}: FAILED\n' + '\n'.join(l for l in r.stderr.splitlines() if 'error' in l)[:1800]); break
                elif not stereo and not any(on):
                    w = [l for l in r.stderr.splitlines() if 'warning' in l and packs not in l and '/Packages/' not in l]
                    if w: print(os.path.basename(f), stage, '\n'.join(w)[:800])
print(f'{n} programs, {bad} do not compile'); sys.exit(1 if bad else 0)
