using System.Collections.Generic;
using Outbreak.Simulation;
using UnityEngine;
using Pose = Outbreak.Simulation.Pose;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR;
using UnityEngine.XR.OpenXR.Input;

namespace Outbreak
{
    /// <summary>
    /// Eyes, ears and hands: reads the headset and its controllers, puts the camera where the body of the player is, and shakes the controllers.
    /// The camera is never turned or shaken by the game; only turning on purpose turns the room.
    /// </summary>
    public sealed class Headset : MonoBehaviour
    {
        public Camera Eye { get; private set; } public GameObject Ears => Eye.gameObject; /// <summary>No headset: played with mouse and keys, to try things out at a desk.</summary>
        public bool Flat { get; private set; }
        sealed class Hand { public InputAction at, turn, aim, grip, trigger, low, high, stick, press, menu, buzz; } readonly Hand[] hands = new Hand[2]; InputAction headAt, headTurn, worn; Transform room; Desk desk; Material veil; GameObject veilBowl; float black; readonly List<XRInputSubsystem> trackers = new List<XRInputSubsystem>(); bool floor, centred;
        static readonly int Edge = Shader.PropertyToID("_Edge"), Dark = Shader.PropertyToID("_Dark"), Hurt = Shader.PropertyToID("_Hurt");

        public static Headset Make(Transform under)
        {
            var g = new GameObject("Headset"); g.transform.SetParent(under, false); Headset h = g.AddComponent<Headset>(); h.Build(); return h;
        }

        void Build()
        {
            room = new GameObject("Room").transform; room.SetParent(transform, false); var e = new GameObject("Eyes") { tag = "MainCamera" }; e.transform.SetParent(room, false); e.transform.localPosition = new Vector3(0, 1.6f, 0); Eye = e.AddComponent<Camera>(); e.AddComponent<AudioListener>();
            Eye.clearFlags = CameraClearFlags.SolidColor; Eye.backgroundColor = Color.black; Eye.nearClipPlane = 0.03f; Eye.farClipPlane = 120; Eye.allowHDR = false; Eye.allowMSAA = true; Eye.useOcclusionCulling = false; Eye.fieldOfView = 85;
            UniversalAdditionalCameraData d = Eye.GetUniversalAdditionalCameraData(); d.renderPostProcessing = false; d.renderShadows = false; d.requiresColorOption = CameraOverrideOption.Off; d.requiresDepthOption = CameraOverrideOption.Off; d.antialiasing = AntialiasingMode.None; d.dithering = false; d.stopNaN = false;
            headAt = Value("<XRHMD>/centerEyePosition", "Vector3"); headTurn = Value("<XRHMD>/centerEyeRotation", "Quaternion"); worn = new InputAction("worn", InputActionType.Button, "<XRHMD>/userPresence"); worn.Enable();
            for (int i = 0; i < 2; i++)
            {
                string c = i == 0 ? "<XRController>{LeftHand}/" : "<XRController>{RightHand}/"; InputAction Key(params string[] names) { var a = new InputAction(names[0], InputActionType.Button); foreach (string n in names) a.AddBinding(c + n); a.Enable(); return a; }
                hands[i] = new Hand { at = Value(c + "devicePosition", "Vector3"), turn = Value(c + "deviceRotation", "Quaternion"), aim = Value(c + "pointerRotation", "Quaternion"), grip = Value(c + "grip", "Axis"), trigger = Value(c + "trigger", "Axis"), stick = Value(c + "thumbstick", "Vector2"), low = Key("primaryButton"), high = Key("secondaryButton"), press = Key("thumbstickClicked", "thumbstickClick"), menu = Key("menu", "menuButton"), buzz = new InputAction("buzz", InputActionType.PassThrough, c + "*") };
            }
            Flat = !XRSettings.enabled || !XRSettings.isDeviceActive; if (Flat) { desk = new Desk(); }
            else { TrackedPoseDriver p = e.AddComponent<TrackedPoseDriver>(); p.trackingType = TrackedPoseDriver.TrackingType.RotationAndPosition; p.updateType = TrackedPoseDriver.UpdateType.UpdateAndBeforeRender; p.ignoreTrackingState = true; p.positionInput = new InputActionProperty(headAt); p.rotationInput = new InputActionProperty(headTurn); }
            veil = Files.Material("Veil"); veilBowl = new GameObject("Veil"); veilBowl.transform.SetParent(e.transform, false); veilBowl.AddComponent<MeshFilter>().sharedMesh = Shapes.Bowl(0.4f); MeshRenderer r = veilBowl.AddComponent<MeshRenderer>(); r.sharedMaterial = veil; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; Black(1);
        }
        static InputAction Value(string path, string type) { var a = new InputAction(path, InputActionType.Value, path, expectedControlType: type); a.Enable(); return a; }

        /// <summary>Closes the eyes: 1 = dark.</summary>
        public void Black(float dark, float vignette = 0, float hurt = 0)
        {
            black = dark; bool on = dark > 0.004f || vignette > 0.01f || hurt > 0.01f; if (veilBowl.activeSelf != on) veilBowl.SetActive(on); if (!on) return; veil.SetFloat(Dark, dark); veil.SetFloat(Hurt, hurt); veil.SetFloat(Edge, vignette > 0.01f ? Mathf.Cos(Mathf.Lerp(62, 26, vignette) * Mathf.Deg2Rad) : -2);
        }

        public RigInput Read(Game game, ref float dt)
        {
            if (Flat) return desk.Read(Eye, game, ref dt); game.desk = null; if (!floor) { SubsystemManager.GetSubsystems(trackers); foreach (XRInputSubsystem s in trackers) if (s.TrySetTrackingOriginMode(TrackingOriginModeFlags.Floor)) { floor = true; s.trackingOriginUpdated += _ => centred = true; } }
            var r = new RigInput(); r.body.head = headAt.ReadValue<Vector3>().G(); r.body.headRot = headTurn.ReadValue<Quaternion>().G().Safe(); if (r.body.head.SqrLength < 1e-6f) r.body.head = new Vec3(0, 1.6f, 0);
            for (int i = 0; i < 2; i++)
            {
                Hand h = hands[i]; Vec3 at = h.at.ReadValue<Vector3>().G(); Quaternion aim = h.aim.ReadValue<Quaternion>(); if (aim.x == 0 && aim.y == 0 && aim.z == 0) aim = h.turn.ReadValue<Quaternion>() * Quaternion.Euler(35, 0, 0);       // some controllers do not say where they point
                if (at.SqrLength < 1e-6f) at = r.body.head + Quat.FromYaw(r.body.headRot.Yaw) * new Vec3(i == 0 ? -0.25f : 0.25f, -0.45f, 0.25f); Quat q = RigInput.Around(aim.G().Safe(), i); Vector2 s = h.stick.ReadValue<Vector2>(); bool grip = Held(ref gripWas[i], h.grip.ReadValue<float>()), pull = Held(ref pullWas[i], h.trigger.ReadValue<float>());
                if (i == 0) { r.body.left = at; r.body.leftRot = q; r.body.leftGrip = grip; r.leftTrigger = pull; r.leftLow = h.low.IsPressed(); r.leftHigh = h.high.IsPressed(); r.leftStick = h.press.IsPressed(); r.leftX = s.x; r.leftY = s.y; }
                else { r.body.right = at; r.body.rightRot = q; r.body.rightGrip = grip; r.rightTrigger = pull; r.rightLow = h.low.IsPressed(); r.rightHigh = h.high.IsPressed(); r.rightStick = h.press.IsPressed(); r.rightX = s.x; r.rightY = s.y; }
                r.menu |= h.menu.IsPressed();
            }
            return r;
        }
        /// <summary>True once after the player has centred the view. The room starts anew from there, and nothing is thrown.</summary>
        public bool Centred { get { bool c = centred; centred = false; return c; } }
        readonly bool[] gripWas = new bool[2], pullWas = new bool[2]; static bool Held(ref bool was, float v) => was = v > (was ? 0.35f : 0.55f);

        /// <summary>After the game has moved the player: the room follows, and the hands feel what happened.</summary>
        public void Follow(Game g, Stage s)
        {
            ArmLocomotion a = g.body.arms; if (Flat) { Pose p = g.body.pose; Eye.transform.SetPositionAndRotation(p.head.U(), (p.headRot * g.magic.Tremble).U()); } else room.SetPositionAndRotation(a.rig.U(), Quaternion.Euler(0, a.yaw * Mathf.Rad2Deg, 0));
            Black(s.Dark, s.Vignette, g.Pain); if (!Flat) foreach (Buzz b in g.body.buzzes) { if (b.hand != 1) Shake(0, b); if (b.hand != 0) Shake(1, b); }
        }
        static void Shake(int h, Buzz b) { UnityEngine.XR.InputDevice d = InputDevices.GetDeviceAtXRNode(h == 0 ? XRNode.LeftHand : XRNode.RightHand); if (d.isValid) d.SendHapticImpulse(0, Mathf.Clamp01(b.strength), Mathf.Max(0.01f, b.seconds)); }
    }
}
