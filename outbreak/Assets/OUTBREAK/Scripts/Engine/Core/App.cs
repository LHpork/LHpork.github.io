using System;
using System.Collections;
using System.IO;
using Outbreak.Simulation;
using UnityEngine;

namespace Outbreak
{
    /// <summary>
    /// The one object in the scene. Fetches the files, starts the game, and once a frame hands it the movements of the player and passes on what
    /// it wants drawn, heard and felt. Everything that decides anything is in Outbreak.Simulation.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class App : MonoBehaviour
    {
        [Tooltip("Goes straight into this place against bots: site09 or training. Empty starts in the lobby.")] public string startIn = "";
        public Game game { get; private set; } public Stage stage { get; private set; }
        Headset headset; Picture picture; SoundOut sound; VoiceIn microphone; Display display; bool paused;

        IEnumerator Start()
        {
            Application.runInBackground = true; Screen.sleepTimeout = SleepTimeout.NeverSleep; QualitySettings.vSyncCount = 0;
            headset = Headset.Make(transform); headset.Black(1); yield return null;      // the dark is up before anything is slow
            foreach (string id in new[] { "site09", "training" }) { byte[] nav = Files.Bytes("Nav/" + id); if (nav != null) using (var m = new MemoryStream(nav)) MatchWorld.Provide(id, NavGraph.Load(m)); else Debug.LogWarning("Nav/" + id + " is missing, so the paths are worked out now, which takes long."); yield return null; }
            var files = new GameFiles { folder = Application.persistentDataPath, letters = Letters.Parse(Files.Text("Look/letters")), bank = SoundBank.Parse(Files.Text("Sound/bank")), bones = Files.Bones };
            var balance = new Balance(); TextAsset tuned = Resources.Load<TextAsset>("Config/balance"); if (tuned != null) JsonUtility.FromJsonOverwrite(tuned.text, balance);
            IOnline online; try { online = OnlineSetup.Open(); } catch (Exception e) { Debug.LogException(e); online = new NoOnline("Online play could not start: " + e.Message); }
            game = new Game(files, balance, online); stage = new Stage(game); picture = new Picture(game, stage, headset); display = new Display(game, headset); sound = SoundOut.Make(game, headset.Ears); microphone = new VoiceIn(game); game.Moved += Moved; yield return Fetch(game.place.level.id);
            if (startIn == "training") game.Train(); else if (startIn == "site09") game.Solo(GameMode.Outbreak);
        }

        void Moved(string level) => StartCoroutine(Fetch(level));
        int fetching;
        IEnumerator Fetch(string level) { int mine = ++fetching; game.loading = true; yield return picture.Enter(level, () => mine == fetching); if (mine == fetching) game.loading = false; }

        void Update()
        {
            if (game == null) return; float dt = Time.unscaledDeltaTime; RigInput rig = headset.Read(); microphone.Update();
            try { game.Update(dt, rig); } catch (Exception e) { Debug.LogException(e); if (++failures > 20) throw; }      // one bad frame must not end a match for eight people
            headset.Follow(game, stage); picture.Draw(); sound.Follow(); display.Update(dt);
        }
        int failures;

        void OnApplicationPause(bool on) { if (game == null || on == paused) return; paused = on; game.Pause(on); microphone.Pause(on); }
        void OnApplicationQuit() => Close(); void OnDestroy() => Close();
        void Close() { if (game == null) return; microphone.Dispose(); game.Dispose(); game = null; }
    }
}
