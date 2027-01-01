using System;
using System.Collections;
using System.Collections.Generic;
using Outbreak.Simulation;
using UnityEngine;
using UnityEngine.Rendering;

namespace Outbreak
{
    /// <summary>
    /// Passes a Stage on to the graphics card: rooms, things, bodies, smoke and screens. Nothing here decides what is to be seen. Everything is
    /// drawn from lists every frame, so there are no objects in the scene that could be out of step with the game.
    /// </summary>
    public sealed class Picture
    {
        sealed class Slab { public Mesh mesh; public int version = -1, room; public ushort[] order = Array.Empty<ushort>(); public readonly MaterialPropertyBlock look = new MaterialPropertyBlock(); }

        static readonly int InnerAt = Id("_Inner"), Smear = Id("_Smear"), Wound = Id("_Wound"); readonly Vector4[] wounds = new Vector4[8];
        static readonly int Albedo = Id("_ObAlbedo"), Surface = Id("_ObSurface"), Decals = Id("_ObDecals"), Puffs = Id("_ObPuffs"), LettersAt = Id("_ObLetters"), LightAt = Id("_ObLight"), Mains = Id("_ObReflectMains"), Emergency = Id("_ObReflectEmergency"), Clock = Id("_ObTime"), Fog = Id("_ObFog"), FogColor = Id("_ObFogColor"), Exposure = Id("_ObExposure"), Pages = Id("_ObPages"), LampCount = Id("_ObLamps"), LampAt = Id("_ObLampAt"), LampColor = Id("_ObLampColor");
        static readonly int RoomMin = Id("_RoomMin"), RoomMax = Id("_RoomMax"), RoomEye = Id("_RoomEye"), RoomNo = Id("_Room"), Power = Id("_Power"), Own = Id("_Own"), Cube = Id("_Cube"), Size = Id("_Size"), Bright = Id("_Bright");
        static readonly int Suit = Id("_Suit"), Trim = Id("_Trim"), Glow = Id("_Glow"), GloveL = Id("_GloveL"), GloveR = Id("_GloveR"), Face = Id("_Face"), Face2 = Id("_Face2"), Bone = Id("_Bone"), Pulse = Id("_Pulse"), Infected = Id("_Infected"), Pattern = Id("_Pattern"), Flash = Id("_Flash"), Solid = Id("_Solid"), BodyA = Id("_A"), BodyB = Id("_B"), Mask = Id("_Mask");
        static int Id(string s) => Shader.PropertyToID(s);

        readonly Game game; readonly Stage stage; readonly Headset headset; RoomView[] rooms = Array.Empty<RoomView>(); LevelDef level; Texture2DArray light; Texture2D reflectMains, reflectEmergency; readonly Material facility, facilityMarks, thing, thingMarks, glass, puff, magic, panel, panelOver; readonly Material[] solid = new Material[Files.BodyNames.Length], fading = new Material[Files.BodyNames.Length]; readonly Mesh pane;
        readonly Dictionary<string, (Mesh mesh, Mesh marks)> things = new Dictionary<string, (Mesh, Mesh)>(); readonly MaterialPropertyBlock block = new MaterialPropertyBlock(); readonly Vector4[] cube = new Vector4[6], lampAt = new Vector4[Stage.Lamps], lampColor = new Vector4[Stage.Lamps], bones = new Vector4[BodyShot.Most * 3];
        readonly Mesh smoke, spells; readonly Dictionary<Panel, Slab> slabs = new Dictionary<Panel, Slab>(); readonly Mesh beams; readonly UiPoint[] beam = new UiPoint[8]; static readonly VertexAttributeDescriptor[] puffLayout = { new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3), new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2), new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.UNorm8, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord2, VertexAttributeFormat.Float32, 1) },
            panelLayout = { new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3), new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2), new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.Float32, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord2, VertexAttributeFormat.UNorm8, 4) };
        const MeshUpdateFlags Quiet = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers | MeshUpdateFlags.DontResetBoneBounds; static readonly Bounds Everywhere = new Bounds(Vector3.zero, Vector3.one * 1000);

        public Picture(Game g, Stage s, Headset h)
        {
            game = g; stage = s; headset = h; facility = Files.Material("Facility"); facilityMarks = Files.Material("FacilityDecal"); thing = Files.Material("Thing"); thingMarks = Files.Material("ThingDecal"); glass = Files.Material("Glass"); puff = Files.Material("Puff"); magic = Files.Material("Magic"); panel = Files.Material("Panel"); panelOver = new Material(panel) { renderQueue = (int)RenderQueue.Overlay + 100 }; panelOver.SetFloat("_Test", (float)CompareFunction.Always); pane = Shapes.Pane();
            for (int i = 0; i < solid.Length; i++) { Files.Body b = Files.Figure((Creature)i); solid[i] = Files.Material("Figure"); solid[i].SetTexture(BodyA, b.a); solid[i].SetTexture(BodyB, b.b); solid[i].SetFloat(Mask, i == 0 ? 1 : 0); fading[i] = new Material(solid[i]) { hideFlags = HideFlags.HideAndDontSave }; fading[i].EnableKeyword("OB_FADES"); }
            Shader.SetGlobalTexture(Albedo, Files.Picture<Texture2DArray>("Look/env_albedo")); Shader.SetGlobalTexture(Surface, Files.Picture<Texture2DArray>("Look/env_surface")); Shader.SetGlobalTexture(Decals, Files.Picture<Texture2D>("Look/decals")); Shader.SetGlobalTexture(Puffs, Files.Picture<Texture2D>("Look/puffs")); Shader.SetGlobalTexture(LettersAt, Files.Picture<Texture2D>("Look/letters"));
            smoke = Dynamic("smoke", stage.puffs.Length, puffLayout); smoke.SetIndexBufferParams(stage.puffs.Length / 4 * 6, IndexFormat.UInt16); smoke.SetIndexBufferData(Shapes.Quads(stage.puffs.Length / 4), 0, 0, stage.puffs.Length / 4 * 6, Quiet);
            int most = game.magic.points.Length; spells = Dynamic("spells", most, panelLayout); spells.SetIndexBufferParams(most / 4 * 6, IndexFormat.UInt16); spells.SetIndexBufferData(Shapes.Quads(most / 4), 0, 0, most / 4 * 6, Quiet);
            beams = Dynamic("beams", 8, panelLayout); beams.SetIndexBufferParams(12, IndexFormat.UInt16); beams.SetIndexBufferData(Shapes.Quads(2), 0, 0, 12, Quiet); for (int i = 0; i < 8; i++) { int c = i & 3; beam[i] = new UiPoint { u = c == 1 || c == 2 ? 1 : -1, v = c >= 2 ? 100 : -100, sx = 1, sy = 100, mode = 1 }; }
        }
        static Mesh Dynamic(string name, int points, VertexAttributeDescriptor[] layout) { var m = new Mesh { name = name, hideFlags = HideFlags.HideAndDontSave, bounds = Everywhere }; m.MarkDynamic(); m.subMeshCount = 1; m.SetVertexBufferParams(points, layout); return m; }

        /// <summary>Fetches a place, a little every frame, so that the dark in the headset stays smooth.</summary>
        public IEnumerator Enter(string id, Func<bool> wanted)
        {
            string at = "Levels/" + id + "/"; rooms = Array.Empty<RoomView>(); level = null; foreach (Slab s in slabs.Values) UnityEngine.Object.Destroy(s.mesh); slabs.Clear(); LevelDef l = Levels.Get(id); LevelInfo info = LevelInfo.Parse(Files.Text(at + "info")); yield return null;
            ResourceRequest a = Resources.LoadAsync<Texture2DArray>(at + "light"), b = Resources.LoadAsync<Texture2D>(at + "reflect_mains"), c = Resources.LoadAsync<Texture2D>(at + "reflect_emergency"); var all = new RoomView[l.rooms.Count];
            for (int i = 0; i < all.Length; i++)
            {
                all[i] = RoomView.Fetch(l, info, i, facility, facilityMarks); if (i % 3 == 2) yield return null; if (!wanted()) { Free(all); yield break; }
            }
            yield return a; yield return b; yield return c; if (!wanted()) { Free(all); yield break; }
            Free(shown); shown = all; Texture[] old = { light, reflectMains, reflectEmergency }; light = Need<Texture2DArray>(a, at + "light"); reflectMains = Need<Texture2D>(b, at + "reflect_mains"); reflectEmergency = Need<Texture2D>(c, at + "reflect_emergency"); Shader.SetGlobalTexture(LightAt, light); Shader.SetGlobalTexture(Mains, reflectMains); Shader.SetGlobalTexture(Emergency, reflectEmergency); Shader.SetGlobalFloat(Pages, info.pages);
            foreach (Texture t in old) if (t != null && t != light && t != reflectMains && t != reflectEmergency) Resources.UnloadAsset(t); stage.Enter(id, ProbeFile.Read(Files.Bytes(at + "probes")), info); rooms = all; level = l; yield return null;
            foreach (string n in ThingsOf(l)) { Get(n); if (++fetched % 6 == 0) yield return null; }       // so that nothing has to be fetched while somebody is running
        }
        int fetched; RoomView[] shown = Array.Empty<RoomView>();
        static T Need<T>(ResourceRequest r, string path) where T : Texture => r.asset is T t && t != null ? t : Files.Picture<T>(path);
        static void Free(RoomView[] all) { foreach (RoomView v in all) v?.Free(); }
        static IEnumerable<string> ThingsOf(LevelDef l)
        {
            foreach (DeviceDef d in l.devices) foreach (string k in ThingShow.Fronts(d)) yield return k;
            foreach (string s in new[] { "ventcover", "cabinet", "lever", "valve", "crank", "button", "holdpad", "reader", "socket" }) yield return s;
        }

        (Mesh mesh, Mesh marks) Get(string name)
        {
            if (things.TryGetValue(name, out var t)) return t; t = (Files.Model("Things/" + name), Files.Model("Things/" + name + "_d")); if (t.mesh == null && t.marks == null) Debug.LogWarning("There is no mesh for " + name); return things[name] = t;
        }

        // ---- one frame

        internal static RenderParams With(Material m, MaterialPropertyBlock b, Bounds where) => new RenderParams(m) { matProps = b, worldBounds = where, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false, lightProbeUsage = LightProbeUsage.Off, reflectionProbeUsage = ReflectionProbeUsage.Off, motionVectorMode = MotionVectorGenerationMode.ForceNoMotion };

        public void Draw()
        {
            if (level == null || game.place == null || game.place.level != level) { if (game.loading) Panels(true); return; }
            Shader.SetGlobalFloat(Clock, stage.time); Shader.SetGlobalFloat(Fog, stage.fog); Shader.SetGlobalFloat(Exposure, stage.exposure); Shader.SetGlobalVector(FogColor, stage.fogColor.U4()); int lamps = 0;
            for (int i = 0; i < Stage.Lamps; i++) if (stage.lampAt[i].w > 0) { lampAt[lamps] = stage.lampAt[i].U4(); lampColor[lamps++] = stage.lampColor[i].U4(); } Shader.SetGlobalInteger(LampCount, lamps); Shader.SetGlobalVectorArray(LampAt, lampAt); Shader.SetGlobalVectorArray(LampColor, lampColor);
            Traces t = game.traces; Four(SpotAt, t.spotAt); Four(SpotIs, t.spotIs); Four(ShadeAt, t.shadeAt); Four(ShadeTo, t.shadeTo); Shader.SetGlobalInteger(SpotCount, t.spots); Shader.SetGlobalInteger(ShadeCount, t.shades);
            Rooms(); Things(); Bodies(); Smoke(); Panels(false);
        }

        static readonly int SpotCount = Shader.PropertyToID("_ObSpots"), SpotAt = Shader.PropertyToID("_ObSpotAt"), SpotIs = Shader.PropertyToID("_ObSpotIs"), ShadeCount = Shader.PropertyToID("_ObShades"), ShadeAt = Shader.PropertyToID("_ObShadeAt"), ShadeTo = Shader.PropertyToID("_ObShadeTo"); readonly Vector4[] eight = new Vector4[Traces.Spots], five = new Vector4[Traces.Shades];
        void Four(int name, Vec4[] from) { Vector4[] to = from.Length == eight.Length ? eight : five; for (int i = 0; i < from.Length; i++) to[i] = from[i].U4(); Shader.SetGlobalVectorArray(name, to); }

        void Rooms()
        {
            for (int i = 0; i < rooms.Length; i++)
            {
                if (i < game.sight.seen.Length && game.sight.seen[i]) rooms[i].Draw(stage.power[i]);
            }
        }

        void LitBy(MaterialPropertyBlock b, int room, float[] six, int at)
        {
            if (room < 0 || room >= level.rooms.Count) room = 0; Room r = level.rooms[room]; for (int k = 0; k < 6; k++) cube[k] = new Vector4(six[at + k * 3], six[at + k * 3 + 1], six[at + k * 3 + 2], 0);
            b.SetVectorArray(Cube, cube); b.SetVector(RoomMin, r.box.min.U4()); b.SetVector(RoomMax, r.box.max.U4()); b.SetVector(RoomEye, stage.info.eyes[room].U4()); b.SetFloat(RoomNo, room); b.SetFloat(Power, stage.power[room]);
        }
        static Bounds Around(Bounds b, in Matrix4x4 m) { Vector3 c = m.MultiplyPoint3x4(b.center), e = b.extents; e = new Vector3(Mathf.Abs(m.m00) * e.x + Mathf.Abs(m.m01) * e.y + Mathf.Abs(m.m02) * e.z, Mathf.Abs(m.m10) * e.x + Mathf.Abs(m.m11) * e.y + Mathf.Abs(m.m12) * e.z, Mathf.Abs(m.m20) * e.x + Mathf.Abs(m.m21) * e.y + Mathf.Abs(m.m22) * e.z); return new Bounds(c, e * 2); }

        void Things()
        {
            for (int i = 0; i < stage.parts.Count; i++)
            {
                Part p = stage.parts[i]; Matrix4x4 m = Matrix4x4.TRS(p.at.U(), p.turn.U(), p.scale.U()); block.Clear(); LitBy(block, stage.partRoom[i], stage.partLight, i * 18); block.SetVector(Own, p.lamp.U4());
                if (p.mesh == "glass") { block.SetVector(Size, p.scale.U4()); Graphics.RenderMesh(With(glass, block, Around(pane.bounds, m)), pane, 0, m); continue; }
                (Mesh mesh, Mesh marks) = Get(p.mesh); if (mesh != null) Graphics.RenderMesh(With(thing, block, Around(mesh.bounds, m)), mesh, 0, m); if (marks != null) Graphics.RenderMesh(With(thingMarks, block, Around(marks.bounds, m)), marks, 0, m);
            }
        }

        void Bodies()
        {
            foreach (BodyShot b in stage.bodies)
            {
                if (!b.shown || b.solid < 0.02f) continue; Files.Body f = Files.Figure(b.kind); block.Clear(); LitBy(block, b.room, b.light, 0); for (int i = 0; i < b.count * 3; i++) bones[i] = new Vector4(b.bones[i * 4], b.bones[i * 4 + 1], b.bones[i * 4 + 2], b.bones[i * 4 + 3]); block.SetVectorArray(Bone, bones);
                block.SetVector(Suit, b.suit.U4()); block.SetVector(Trim, b.trim.U4()); block.SetVector(Glow, b.glow.U4()); block.SetVector(GloveL, b.gloveL.U4()); block.SetVector(GloveR, b.gloveR.U4()); block.SetVector(Face, b.face.U4()); block.SetVector(Face2, b.face2.U4()); block.SetFloat(Pulse, b.pulse); block.SetFloat(Infected, b.infected); block.SetFloat(Pattern, b.pattern); block.SetFloat(Flash, b.flash); block.SetFloat(Solid, b.solid); block.SetVector(InnerAt, b.inner.U4()); block.SetVector(Smear, b.smear.U4()); for (int i = 0; i < 8; i++) wounds[i] = new Vector4(b.wounds[i * 4], b.wounds[i * 4 + 1], b.wounds[i * 4 + 2], b.wounds[i * 4 + 3]); block.SetVectorArray(Wound, wounds);
                Graphics.RenderMesh(With(b.solid < 0.995f || (int)b.kind >= Familiar.First ? fading[(int)b.kind] : solid[(int)b.kind], block, new Bounds(b.at.U(), Vector3.one * (b.kind == Creature.Origin ? 40 : b.kind == Creature.Brute || b.kind == Creature.Warden ? 5 : (int)b.kind >= Familiar.First ? 8 : 3.6f))), b.own ? f.arms : f.whole, 0, Matrix4x4.identity);
            }
        }

        void Smoke()
        {
            int f = game.magic.count; if (f > 0) { spells.SetVertexBufferData(game.magic.points, 0, 0, f * 4, 0, Quiet); spells.SetSubMesh(0, new SubMeshDescriptor(0, f * 6) { bounds = Everywhere, vertexCount = f * 4 }, Quiet); Graphics.RenderMesh(With(magic, null, Everywhere), spells, 0, Matrix4x4.identity); }
            int n = stage.puffCount; if (n == 0) return; smoke.SetVertexBufferData(stage.puffs, 0, 0, n * 4, 0, Quiet); smoke.SetSubMesh(0, new SubMeshDescriptor(0, n * 6) { bounds = Everywhere, vertexCount = n * 4 }, Quiet); Graphics.RenderMesh(With(puff, null, Everywhere), smoke, 0, Matrix4x4.identity);
        }

        /// <param name="dark">Nothing else is there yet: only what can be seen in the dark.</param>
        void Panels(bool dark)
        {
            foreach (Panel p in game.screens.panels)
            {
                if (!p.shown || p.bright <= 0.01f || p.ui.Count == 0 || dark && !p.over) continue; if (!p.glass && Vec3.Dot(game.body.pose.head - p.at, p.Facing) < 0) continue; if (!slabs.TryGetValue(p, out Slab s)) { slabs[p] = s = new Slab { mesh = Dynamic(p.id, 4096, panelLayout) }; Room r = p.glass ? null : level.RoomAt(p.at + p.Facing * 0.1f); s.room = r != null ? r.id : -1; }
                if (!p.glass && s.room >= 0 && !game.sight.seen[s.room]) continue; int n = p.ui.Count;
                if (s.version != p.version)
                {
                    s.version = p.version; if (s.mesh.vertexCount < n) s.mesh.SetVertexBufferParams(Mathf.NextPowerOfTwo(n), panelLayout); int q = n / 4 * 6; if (s.order.Length < q) { s.order = Shapes.Quads(Mathf.Min(16384, Mathf.NextPowerOfTwo(n / 4))); s.mesh.SetIndexBufferParams(s.order.Length, IndexFormat.UInt16); s.mesh.SetIndexBufferData(s.order, 0, 0, s.order.Length, Quiet); }
                    s.mesh.SetVertexBufferData(p.ui.points, 0, 0, n, 0, Quiet); s.mesh.SetSubMesh(0, new SubMeshDescriptor(0, q) { vertexCount = n, bounds = new Bounds(Vector3.zero, new Vector3(p.width * p.ui.unit, p.height * p.ui.unit, 0.05f)) }, Quiet);
                }
                Matrix4x4 m = Matrix4x4.TRS(p.at.U(), p.turn.U(), Vector3.one); s.look.SetFloat(Bright, p.bright); Graphics.RenderMesh(With(p.over ? panelOver : panel, s.look, Around(new Bounds(Vector3.zero, new Vector3(p.width * p.ui.unit, p.height * p.ui.unit, 0.05f)), m)), s.mesh, 0, m);
            }
            if (dark) return;
            // The two rays: ribbons that always turn their flat side to the eye.
            Vec3 eye = game.body.pose.head; bool any = false; for (int h = 0; h < 2; h++)
            {
                Beam b = game.screens.beams[h]; Vec3 way = (b.to - b.from).Normalized, wide = Vec3.Cross(way, (b.from - eye).Normalized).Normalized * (b.on ? 0.0014f : 0); any |= b.on; for (int i = 0; i < 4; i++) { ref UiPoint u = ref beam[h * 4 + i]; Vec3 at = (i >= 2 ? b.to : b.from) + (i == 1 || i == 2 ? wide : wide * -1); u.x = at.x; u.y = at.y; u.z = at.z; u.color = Ink.Fade(Ink.Cyan, i >= 2 ? 0.75f : 0.05f); }
            }
            if (!any) return; beams.SetVertexBufferData(beam, 0, 0, 8, 0, Quiet); beams.SetSubMesh(0, new SubMeshDescriptor(0, 12) { bounds = Everywhere, vertexCount = 8 }, Quiet); block.Clear(); block.SetFloat(Bright, 1); Graphics.RenderMesh(With(panel, block, Everywhere), beams, 0, Matrix4x4.identity);
        }
    }
}
