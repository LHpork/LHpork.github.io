# Building OUTBREAK

## What you need

- **Unity 6000.3.28f1** (Unity 6.3 LTS) with *Android Build Support*, *OpenJDK* and *Android SDK & NDK Tools*, installed through Unity Hub. A newer 6000.3 version works too; Unity then asks once whether to upgrade.
- A **Unity licence**. The free Personal one is enough. Unity Hub sets it up when you sign in.
- A Quest 3 or 3S in developer mode with a USB cable, to put the game on it.

Packages are fetched by Unity on the first start ([list](#packages)). Nothing has to be downloaded by hand.

## In the editor

1. Unity Hub > *Add project from disk* > the folder `outbreak`.
2. The first start imports the art and then runs **OUTBREAK > Set Up Project** by itself: Vulkan, ARM64, IL2CPP, URP without post effects, OpenXR with the Quest controllers, single-pass stereo, foveated rendering, the icon and the four scenes. You can run it again at any time; it changes only what differs.
3. **OUTBREAK > Check Project** looks for everything the game needs and says what is missing.
4. Open `Assets/OUTBREAK/Scenes/Boot.unity` and press Play. Without a headset you walk with keyboard and mouse (keys in the [README](../README.md#controls)).
5. **OUTBREAK > Build and Run on Headset**, or **OUTBREAK > Build APK**. The file is `Builds/outbreak-<version>.apk`.

To install an APK that is already built:

```bash
adb install -r Builds/outbreak-0.9.0.apk
```

## From a command line

```bash
Unity -batchmode -quit -projectPath outbreak -buildTarget Android -executeMethod Outbreak.EditorTools.Build.Android -logFile -
```

| Environment variable | What it does |
|---|---|
| `OUTBREAK_OUT` | where the APK goes |
| `OUTBREAK_VERSION_CODE` | Android version code; the store wants a higher one each time |
| `OUTBREAK_CLOUD_PROJECT_ID`, `OUTBREAK_CLOUD_ORGANISATION` | the Unity Cloud project for play over the internet ([ONLINE.md](ONLINE.md)) |
| `OUTBREAK_KEYSTORE`, `OUTBREAK_KEYSTORE_PASS`, `OUTBREAK_KEY_ALIAS`, `OUTBREAK_KEY_PASS` | signing for the store. Without them the APK carries Unity's debug key, which is fine for your own headset |

No secret is ever written into the project. The version itself is `bundleVersion` in Project Settings > Player.

## On GitHub, without installing anything

[`.github/workflows/outbreak.yml`](../../.github/workflows/outbreak.yml) runs the tests and builds the APK. It never starts by itself. It has not been run yet.

1. Get a licence file: install Unity Hub on any computer, sign in, activate *Personal*, and find the file `Unity_lic.ulf`:
   - Windows: `C:\ProgramData\Unity\Unity_lic.ulf`
   - macOS: `/Library/Application Support/Unity/Unity_lic.ulf`
   - Linux: `~/.local/share/unity3d/Unity/Unity_lic.ulf`
2. In the repository, *Settings > Secrets and variables > Actions*, add three **secrets**: `UNITY_LICENSE` (everything in that file), `UNITY_EMAIL`, `UNITY_PASSWORD`.
3. *Actions > OUTBREAK > Run workflow*. GitHub shows that button once the workflow is on the default branch. The APK is attached to the finished run.

Optional: secrets `ANDROID_KEYSTORE_BASE64`, `ANDROID_KEYSTORE_PASS`, `ANDROID_KEYALIAS_NAME`, `ANDROID_KEYALIAS_PASS` for signing, and the *variable* `OUTBREAK_CLOUD_PROJECT_ID`.

These secrets belong in GitHub's settings only. Never commit them or send them to anyone.

## The browser version

Needs the .NET 8 SDK and, once:

```bash
dotnet workload install wasm-tools
```

Then:

```bash
outbreak/Tools/Web/build.sh
```

It compiles `Outbreak.Simulation` into `play/_framework`. The page reads meshes, textures and sounds straight from `Assets/OUTBREAK/Resources`, so there is one set of assets. `build.sh quick` compiles in seconds, for trying things out; the result runs slower. Any web server that serves this repository serves the game. WebXR and the microphone need `https` or `localhost`.

## Tests

```bash
outbreak/Tools/Sim/t.sh
```

runs every test of the rules with the .NET 8 SDK, without Unity. `t.sh NetTests` or `t.sh A_Whole_Match_Can` runs a part. In Unity the same tests are in *Window > General > Test Runner > EditMode*, and *PlayMode* starts the real game and walks through the lobby.

```bash
outbreak/Tools/Sim/net-test.sh
```

lets eight processes play over real sockets and kills the host in the middle.

## Packages

| Package | Version | For |
|---|---|---|
| com.unity.render-pipelines.universal | 17.3.0 | rendering |
| com.unity.xr.management, com.unity.xr.openxr | 4.6.1, 1.16.1 | the headset (with OpenXR's own Meta Quest features) |
| com.unity.inputsystem | 1.20.1 | controllers, keyboard |
| com.unity.transport, com.unity.services.multiplayer | 2.7.4, 2.4.1 | relay and lobbies |
| com.unity.services.core, .authentication, .friends, .cloudsave, .leaderboards, .moderation | see `Packages/manifest.json` | accounts, friends, cloud save, boards, reports |
| com.unity.services.deployment | 1.7.2 | sends the leaderboards to the Unity Cloud |
| com.unity.test-framework | 1.6.0 | tests |

**Meta XR Core SDK is not among them.** Everything the game asks of the headset (controllers, haptics, refresh rate, foveation, performance levels, recentring) is there through Unity's OpenXR plug-in. The Meta SDK would be needed for platform features: store entitlement checks, Meta friends and invitations. To add it, install *Meta XR Core SDK* from the Asset Store; nothing in the project conflicts with it.
