"""Writes the parts of the Unity project that are the same every time: a .meta file for whatever has none (the id is made from the path, so everybody
   gets the same one) and the four scenes.      project.py            existing .meta files are never touched"""
import os, hashlib
root = os.path.realpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..')); os.chdir(root); guid = lambda p: hashlib.md5(('outbreak/' + p.replace(os.sep, '/')).encode()).hexdigest()
def known(p):
    if os.path.exists(p + '.meta'):
        for l in open(p + '.meta'):
            if l.startswith('guid:'): return l.split()[1]
    return guid(p)
def meta(p):
    if os.path.exists(p + '.meta'): return 0
    t = f'fileFormatVersion: 2\nguid: {guid(p)}\n'; end = '  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n'
    if os.path.isdir(p): t += 'folderAsset: yes\nDefaultImporter:\n' + end
    elif p.endswith('.unity'): t += 'DefaultImporter:\n' + end
    elif p.endswith('.asset'): t += 'NativeFormatImporter:\n  externalObjects: {}\n  mainObjectFileID: 11400000\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n'
    open(p + '.meta', 'w').write(t); return 1

HEAD = '%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n'; NONE = '  m_ObjectHideFlags: 0\n  m_CorrespondingSourceObject: {fileID: 0}\n  m_PrefabInstance: {fileID: 0}\n  m_PrefabAsset: {fileID: 0}\n'
def thing(i, name, parts):
    ids = [i + 1 + k for k in range(len(parts) + 1)]; o = f'--- !u!1 &{i}\nGameObject:\n{NONE}  serializedVersion: 6\n  m_Component:\n' + ''.join(f'  - component: {{fileID: {x}}}\n' for x in ids) + f'  m_Layer: 0\n  m_Name: {name}\n  m_TagString: Untagged\n  m_Icon: {{fileID: 0}}\n  m_NavMeshLayer: 0\n  m_StaticEditorFlags: 0\n  m_IsActive: 1\n'
    o += f'--- !u!4 &{ids[0]}\nTransform:\n{NONE}  m_GameObject: {{fileID: {i}}}\n  serializedVersion: 2\n  m_LocalRotation: {{x: 0, y: 0, z: 0, w: 1}}\n  m_LocalPosition: {{x: 0, y: 0, z: 0}}\n  m_LocalScale: {{x: 1, y: 1, z: 1}}\n  m_ConstrainProportionsScale: 0\n  m_Children: []\n  m_Father: {{fileID: 0}}\n  m_LocalEulerAnglesHint: {{x: 0, y: 0, z: 0}}\n'
    for x, (script, cls, values) in zip(ids[1:], parts): o += f'--- !u!114 &{x}\nMonoBehaviour:\n{NONE}  m_GameObject: {{fileID: {i}}}\n  m_Enabled: 1\n  m_EditorHideFlags: 0\n  m_Script: {{fileID: 11500000, guid: {known(script)}, type: 3}}\n  m_Name: \n  m_EditorClassIdentifier: Outbreak.Game::Outbreak.{cls}\n' + ''.join(f'  {k}: {v}\n' for k, v in values)
    return o
def scene(path, start, level):
    o = HEAD + '--- !u!29 &1\nOcclusionCullingSettings:\n  m_ObjectHideFlags: 0\n  serializedVersion: 2\n  m_OcclusionBakeSettings:\n    smallestOccluder: 5\n    smallestHole: 0.25\n    backfaceThreshold: 100\n  m_SceneGUID: 00000000000000000000000000000000\n  m_OcclusionCullingData: {fileID: 0}\n'
    o += '--- !u!104 &2\nRenderSettings:\n  m_ObjectHideFlags: 0\n  serializedVersion: 10\n  m_Fog: 0\n  m_AmbientSkyColor: {r: 0, g: 0, b: 0, a: 1}\n  m_AmbientEquatorColor: {r: 0, g: 0, b: 0, a: 1}\n  m_AmbientGroundColor: {r: 0, g: 0, b: 0, a: 1}\n  m_AmbientIntensity: 0\n  m_AmbientMode: 3\n  m_SkyboxMaterial: {fileID: 0}\n  m_DefaultReflectionMode: 1\n  m_ReflectionIntensity: 0\n  m_CustomReflection: {fileID: 0}\n  m_Sun: {fileID: 0}\n'
    o += '--- !u!157 &3\nLightmapSettings:\n  m_ObjectHideFlags: 0\n  serializedVersion: 13\n  m_BakeOnSceneLoad: 0\n  m_GISettings:\n    serializedVersion: 2\n    m_BounceScale: 1\n    m_IndirectOutputScale: 1\n    m_AlbedoBoost: 1\n    m_EnvironmentLightingMode: 0\n    m_EnableBakedLightmaps: 0\n    m_EnableRealtimeLightmaps: 0\n  m_LightingDataAsset: {fileID: 0}\n  m_LightingSettings: {fileID: 0}\n'
    E = 'Assets/OUTBREAK/Scripts/Engine/Core/'; parts = [(E + 'App.cs', 'App', [('startIn', start)])]
    if level: parts.append((E + 'LevelPreview.cs', 'LevelPreview', [('level', level), ('power', 1), ('brightness', 1.6)]))
    o += thing(1000, 'OUTBREAK', parts) + '--- !u!1660057539 &9223372036854775807\nSceneRoots:\n  m_ObjectHideFlags: 0\n  m_Roots:\n  - {fileID: 1001}\n'
    open(path, 'w').write(o)
if __name__ == '__main__':
    D = 'Assets/OUTBREAK/Scenes/'; scene(D + 'Boot.unity', '', ''); scene(D + 'Lobby.unity', '', 'lobby'); scene(D + 'Training.unity', 'training', 'training'); scene(D + 'QuarantineFacility.unity', 'site09', 'site09')
    b = 'Assets/OUTBREAK/Resources/Config/Balance.asset'      # empty: whatever is not in it has the value that the code gives it
    if not os.path.exists(b): open(b, 'w').write(HEAD + f'--- !u!114 &11400000\nMonoBehaviour:\n{NONE}  m_GameObject: {{fileID: 0}}\n  m_Enabled: 1\n  m_EditorHideFlags: 0\n  m_Script: {{fileID: 11500000, guid: {known("Assets/OUTBREAK/Scripts/Engine/Core/BalanceAsset.cs")}, type: 3}}\n  m_Name: Balance\n  m_EditorClassIdentifier: Outbreak.Game::Outbreak.BalanceAsset\n')
    n = 0
    for p, ds, fs in os.walk('Assets'):
        ds[:] = [d for d in ds if not d.startswith('.') and not d.endswith('~')]; n += sum(meta(os.path.join(p, x)) for x in ds + [f for f in fs if not f.endswith('.meta') and not f.startswith('.')])
    print(n, 'new .meta files')
