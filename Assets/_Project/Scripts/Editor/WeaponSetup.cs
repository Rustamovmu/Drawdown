using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Drawdown.EditorTools
{
    /// <summary>Lays weapons and rounds about Pell Lake, and gives Wren hands for them. Models from ArtSource/Blender/weapons.py; z runs along the barrel.</summary>
    static class WeaponSetup
    {
        const string Folder = "Assets/_Project/Art/Weapons";

        // ---- what lies about ----

        public static void Leave(Transform parent)
        {
            Physics.SyncTransforms();
            // Holt hunts. The rack over the bed has room for three, and one is there.
            OnPegs(parent, Weapon.Kind.Rifle, 5, "Holt cabin", new Vector3(0.22f, 3.63f, 0.5f + 1.15f + 0.42f));
            Box(parent, Weapon.Kind.Rifle, 10, Room("Holt cabin", -0.82f, 0.62f, 1.5f), 24f);
            InTheWood(parent, Weapon.Kind.Hatchet, Room("Holt cabin", -4.30f, 1.20f, 1.2f), Land.Plot.Named("Holt cabin").Yaw + 72f);

            Lying(parent, Weapon.Kind.Pistol, 8, Room("Sheriff", -2.66f, 0.62f, 1.4f), Land.Plot.Named("Sheriff").Yaw + 40f);
            OnPegs(parent, Weapon.Kind.Rifle, 5, "Sheriff", new Vector3(-3.93f, 4.93f, 0.35f + 1.0f + 0.42f));
            Box(parent, Weapon.Kind.Pistol, 16, Room("Sheriff", 0.22f, 1.22f, 1.4f), -14f);

            Lying(parent, Weapon.Kind.Shotgun, 2, Room("Filling station", -3.42f, 6.24f, 1.6f), Land.Plot.Named("Filling station").Yaw - 84f);
            Box(parent, Weapon.Kind.Shotgun, 6, Room("Filling station", 6.30f, 6.60f, 1.5f), 60f);
            Lying(parent, Weapon.Kind.Bat, 0, Room("Diner", -2.30f, 4.80f, 1.6f), Land.Plot.Named("Diner").Yaw - 88f);

            // For gutting fish. Every kitchen by a lake has one.
            Lying(parent, Weapon.Kind.Knife, 0, Room("Lake cabin", 1.20f, 0.42f, 1.8f), Land.Plot.Named("Lake cabin").Yaw + 65f);
            Lying(parent, Weapon.Kind.Knife, 0, Room("Diner", -1.30f, 4.80f, 1.6f), Land.Plot.Named("Diner").Yaw + 110f);

            Box(parent, Weapon.Kind.Shotgun, 8, Room("Marsh house", -2.85f, 0.38f, 1.6f), 35f);
            Box(parent, Weapon.Kind.Pistol, 12, Room("Kline house", 3.45f, 0.52f, 1.6f), -20f);
            Box(parent, Weapon.Kind.Rifle, 8, Room("Lake cabin", 1.55f, 0.42f, 1.8f), 12f);
            Box(parent, Weapon.Kind.Shotgun, 6, Room("Pump station", -3.72f, 5.10f, 1.4f), 70f);

            // Dropped by somebody who was running.
            Lying(parent, Weapon.Kind.Pistol, 3, Out(8.1f, 35.2f), 118f);
            Lying(parent, Weapon.Kind.Shotgun, 1, Out(64f, -31.8f), 205f);
            Lying(parent, Weapon.Kind.Bat, 0, Yard("School", 7.6f, 12.6f), 50f);
            Box(parent, Weapon.Kind.Rifle, 5, Out(-139f, -48.6f), 80f);
        }

        /// <summary>White tape, in the places where one would look for it.</summary>
        public static void LeaveBandages(Transform parent, Wounds hers)
        {
            Physics.SyncTransforms();
            Tape(parent, hers, Room("Sheriff", 0.62f, 1.22f, 1.4f));
            Tape(parent, hers, Room("Diner", -0.90f, 4.80f, 1.6f));
            Tape(parent, hers, Room("Kline house", 3.15f, 0.52f, 1.6f));
            Tape(parent, hers, Room("Marsh house", -2.55f, 0.38f, 1.6f));
            Tape(parent, hers, Room("Pump station", -3.72f, 4.75f, 1.4f));
            Tape(parent, hers, Room("Filling station", 5.70f, 6.60f, 1.5f));
            Tape(parent, hers, Room("Lake cabin", 1.90f, 0.42f, 1.8f));
        }

        internal static void Tape(Transform parent, Wounds hers, Vector3 above)
        {
            RaycastHit hit = Under(above);
            var it = new GameObject("A bandage");
            it.transform.SetParent(parent, false);
            it.transform.SetPositionAndRotation(hit.point, Quaternion.FromToRotation(Vector3.up, hit.normal) * Quaternion.Euler(0f, above.x * 90f, 0f));
            Model("Bandage", it.transform, Town.PellLake);
            it.AddComponent<Bandage>().Configure(hers);
        }

        /// <summary>In a building, measured on the Blender model: x along the front, y into the house, z from the ground.</summary>
        static Vector3 Room(string plotName, float x, float y, float z)
        {
            var plot = Land.Plot.Named(plotName);
            return new Vector3(plot.Centre.x, plot.Height, plot.Centre.y) + Quaternion.Euler(0f, plot.Yaw, 0f) * new Vector3(-x, z, -y);
        }

        static Vector3 Out(float x, float z) => new Vector3(x, VehicleSetup.Ground(new Vector2(x, z)) + 0.4f, z);

        static Vector3 Yard(string plotName, float x, float z)
        {
            var plot = Land.Plot.Named(plotName);
            Vector2 at = plot.Centre + plot.Turned(new Vector2(x, z));
            return Out(at.x, at.y);
        }

        /// <summary>What is uppermost there. A table made of planks has gaps in it, so it feels about a little.</summary>
        static RaycastHit Under(Vector3 from)
        {
            RaycastHit best = default;
            foreach (Vector3 aside in new[] { Vector3.zero, Vector3.right, Vector3.left, Vector3.forward, Vector3.back })
                if (Physics.Raycast(from + aside * 0.025f, Vector3.down, out RaycastHit hit, 1.6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && (best.collider == null || hit.point.y > best.point.y + 0.01f)) best = hit;
            if (best.collider == null) throw new InvalidOperationException("There is nothing to lay it on at " + from);
            best.point = new Vector3(from.x, best.point.y, from.z);
            return best;
        }

        internal static void Lying(Transform parent, Weapon.Kind kind, int rounds, Vector3 above, float yaw)
        {
            RaycastHit hit = Under(above);
            var it = Thing(parent, kind, rounds, false);
            Vector3 along = Vector3.ProjectOnPlane(Quaternion.Euler(0f, yaw, 0f) * Vector3.forward, hit.normal).normalized;
            float half = -ModelOf(kind.ToString()).GetComponentInChildren<MeshFilter>().sharedMesh.bounds.min.x;
            it.GetComponent<Found>().LiesOnItsSide(half);
            it.transform.SetPositionAndRotation(hit.point + hit.normal * (half + 0.002f), Quaternion.LookRotation(along, Vector3.Cross(along, hit.normal))); // on its left side
        }

        static void OnPegs(Transform parent, Weapon.Kind kind, int rounds, string plotName, Vector3 middle)
        {
            var it = Thing(parent, kind, rounds, false);
            it.GetComponent<Found>().StaysThere();
            var plot = Land.Plot.Named(plotName);
            Quaternion along = Quaternion.Euler(0f, plot.Yaw, 0f) * Quaternion.LookRotation(Vector3.left);
            // The pegs are 0.68 apart; it is held behind the trigger and half way along the barrel. Its scope looks up and its bolt into the room.
            it.transform.SetPositionAndRotation(Room(plotName, middle.x, middle.y - 0.075f, middle.z + 0.045f) - along * Vector3.forward * 0.31f, along);
        }

        static void InTheWood(Transform parent, Weapon.Kind kind, Vector3 above, float yaw)
        {
            RaycastHit hit = Under(above);
            var it = Thing(parent, kind, 0, false);
            it.GetComponent<Found>().StaysThere();
            // Its edge has gone three centimetres into the log, and its handle stands up.
            Quaternion way = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(28f, 0f, 0f);
            it.transform.SetPositionAndRotation(hit.point - way * new Vector3(0f, -0.080f, 0.285f), way);
        }

        internal static void Box(Transform parent, Weapon.Kind kind, int rounds, Vector3 above, float yaw)
        {
            RaycastHit hit = Under(above);
            var it = Thing(parent, kind, rounds, true);
            it.transform.SetPositionAndRotation(hit.point, Quaternion.FromToRotation(Vector3.up, hit.normal) * Quaternion.Euler(0f, yaw, 0f));
        }

        /// <summary>A box of rounds that is only to be seen.</summary>
        internal static void Boxed(Transform parent, Vector3 at, float yaw) => Model("AmmoBox", parent, Town.PellLake).transform.SetLocalPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));

        static GameObject Thing(Transform parent, Weapon.Kind kind, int rounds, bool onlyRounds)
        {
            var it = new GameObject(onlyRounds ? "Box of " + Weapon.Of(kind).Rounds.ToLowerInvariant() : "A " + kind.ToString().ToLowerInvariant());
            it.transform.SetParent(parent, false);
            Model(onlyRounds ? "AmmoBox" : kind.ToString(), it.transform, Town.PellLake);
            it.AddComponent<Found>().Configure(kind, rounds, onlyRounds);
            return it;
        }

        // ---- in her hands ----

        public static void Give(GameObject wren)
        {
            var animator = wren.GetComponentInChildren<Animator>();
            Transform chest = animator.GetBoneTransform(HumanBodyBones.UpperChest) ?? animator.GetBoneTransform(HumanBodyBones.Chest), hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            Transform body = animator.transform;

            var thud = RecorderSetup.Cue("Blow", "A THUD", 14f, "Weapons/Hit1", "Weapons/Hit2", "Weapons/Hit3");
            var shot = new[]
            {
                RecorderSetup.Cue("RifleShot", "GUNSHOT", 160f, "Weapons/RifleShot1", "Weapons/RifleShot2", "Weapons/RifleShot3"),
                RecorderSetup.Cue("ShotgunShot", "SHOTGUN", 150f, "Weapons/ShotgunShot1", "Weapons/ShotgunShot2", "Weapons/ShotgunShot3"),
                RecorderSetup.Cue("PistolShot", "PISTOL SHOT", 130f, "Weapons/PistolShot1", "Weapons/PistolShot2"),
            };

            // Where a palm closes round it: forward along her fingers, up out of the back of her hand.
            Vector3 right = Vector3.right, down = Vector3.down;
            var rack = new[]
            {
                Hold(wren, Weapon.Kind.Rifle, shot[0], V(0f, -0.012f, 0.010f), V(-0.10f, -0.50f, 0.86f), right + Vector3.up * 0.35f, V(0f, 0.004f, 0.255f), V(0.55f, 0.18f, 0.80f), down, V(0f, 0.047f, 0.935f)),
                Hold(wren, Weapon.Kind.Shotgun, shot[1], V(0f, 0f, 0f), V(-0.08f, -0.42f, 0.90f), right + Vector3.up * 0.25f, V(0f, 0.004f, 0.300f), V(0.55f, 0.12f, 0.80f), down, V(0f, 0.040f, 0.518f)),
                Hold(wren, Weapon.Kind.Pistol, shot[2], V(0f, 0f, 0f), V(-0.10f, -0.16f, 0.98f), right + Vector3.up * 0.12f, V(-0.016f, -0.026f, 0.018f), V(0.40f, -0.12f, 0.90f), V(-0.85f, -0.45f, 0.20f), V(0f, 0.050f, 0.172f)),
                Hold(wren, Weapon.Kind.Hatchet, thud, Vector3.zero, down, right, V(0f, 0f, -0.05f), down, -right, V(0f, -0.05f, 0.29f)),
                Hold(wren, Weapon.Kind.Bat, thud, Vector3.zero, down, right, V(0f, 0f, -0.082f), down, -right, V(0f, 0f, 0.70f)),
                Hold(wren, Weapon.Kind.Knife, thud, Vector3.zero, down, right, V(0f, 0f, -0.05f), down, -right, V(0f, 0f, 0.183f)),
            }.Concat(ToBeEarned(wren, shot)).ToArray();
            // Slung across her back while she does not need them.
            Slung(rack[0], chest, body, V(0.10f, -0.20f, -0.150f), V(-0.34f, 0.94f, 0f));
            Slung(rack[4], chest, body, V(-0.14f, -0.20f, -0.150f), V(0.42f, 0.90f, 0.02f));
            // The pistol sits in the back of her waistband, the knife at her left hip.
            Slung(rack[2], hips, body, V(0.060f, 0.050f, -0.126f), V(-0.24f, -0.93f, 0.26f));
            Slung(rack[5], hips, body, V(-0.152f, 0.040f, 0.045f), V(0.17f, -0.96f, -0.20f));

            // The recorder hangs from her belt while both her hands are full.
            var belt = new GameObject("Belt").transform;
            belt.SetParent(hips, false);
            belt.SetPositionAndRotation(hips.position + body.rotation * V(0.225f, -0.17f, -0.03f), body.rotation * Quaternion.Euler(0f, 78f, 0f) * Quaternion.Euler(-90f, 0f, 0f));

            Fight(wren, thud, belt);
            var armed = wren.AddComponent<Armed>();
            armed.Configure(rack, wren.GetComponent<RecorderCarrier>(), belt);
            EditorUtility.SetDirty(armed);
            AddView(wren);
            AddFightView(wren);

            var orbit = Object.FindFirstObjectByType<Unity.Cinemachine.CinemachineOrbitalFollow>();
            RecorderSetup.Wire(orbit.gameObject.AddComponent<AimCamera>(), ("armed", armed));
            AddScreen(armed);

            var glint = Particles(wren, "Glints", Puff("Glint", 3, new Color(2.6f, 1.9f, 1.1f), true), 0f, 1f, 1f, 0f);
            var swell = glint.sizeOverLifetime;
            swell.enabled = true;
            swell.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.4f, 1f), new Keyframe(1f, 0f)));
            RecorderSetup.Wire(wren.GetComponent<WeaponView>(), ("flames", Flames(wren)));
            RecorderSetup.Wire(wren.AddComponent<Glints>(), ("wren", wren.transform), ("glint", glint));
        }

        /// <summary>What the ten have kept. Where her hands go was measured on each of them.</summary>
        static Weapon[] ToBeEarned(GameObject wren, SoundCue[] shot)
        {
            Vector3 right = Vector3.right, down = Vector3.down;
            var war = RecorderSetup.Cue("WarShot", "PISTOL SHOT", 130f, "Weapons/WarShot1", "Weapons/WarShot2");
            var burst = RecorderSetup.Cue("BurstShot", "GUNFIRE", 125f, "Weapons/BurstShot1", "Weapons/BurstShot2", "Weapons/BurstShot3");
            var assault = RecorderSetup.Cue("AssaultShot", "GUNFIRE", 160f, "Weapons/AssaultShot1", "Weapons/AssaultShot2", "Weapons/AssaultShot3");
            var flare = RecorderSetup.Cue("FlareShot", "A FLARE", 90f, "Weapons/FlareShot1", "Weapons/FlareShot2");
            var bell = RecorderSetup.Cue("BellShot", "THE BELL GUN", 180f, "Weapons/BellShot1", "Weapons/BellShot2");
            var cut = RecorderSetup.Cue("SwordHit", "A CUT", 8f, "Weapons/SwordHit1", "Weapons/SwordHit2", "Weapons/SwordHit3");
            Weapon Long(Weapon.Make make, SoundCue sound, Vector3 support, Vector3 muzzle) =>
                Hold(wren, Weapon.BuiltOn(make), sound, V(0f, -0.004f, 0.004f), V(-0.10f, -0.42f, 0.90f), right + Vector3.up * 0.28f, support, V(0.55f, 0.16f, 0.80f), down, muzzle, make);
            Weapon Short(Weapon.Make make, SoundCue sound, Vector3 muzzle) =>
                Hold(wren, Weapon.BuiltOn(make), sound, V(0f, 0f, 0f), V(-0.10f, -0.16f, 0.98f), right + Vector3.up * 0.12f, V(-0.016f, -0.026f, 0.018f), V(0.40f, -0.12f, 0.90f), V(-0.85f, -0.45f, 0.20f), muzzle, make);
            return new[]
            {
                Short(Weapon.Make.WarPistol, war, V(0f, 0.065f, 0.184f)),
                Long(Weapon.Make.PumpGun, shot[1], V(0f, -0.003f, 0.390f), V(0f, 0.057f, 0.766f)),
                Long(Weapon.Make.GreaseGun, burst, V(0f, 0.030f, 0.260f), V(0f, 0.105f, 0.508f)),
                Hold(wren, Weapon.Kind.Bat, cut, Vector3.zero, down, right, V(0f, 0f, -0.082f), down, -right, V(0f, 0f, 0.85f), Weapon.Make.Sword),
                Short(Weapon.Make.FlareGun, flare, V(0f, 0.050f, 0.199f)),
                Long(Weapon.Make.LongRifle, shot[0], V(0f, 0.008f, 0.268f), V(0f, 0.065f, 0.824f)),
                Long(Weapon.Make.DrumGun, burst, V(0f, 0.020f, 0.220f), V(0f, 0.072f, 0.599f)),
                Long(Weapon.Make.AssaultRifle, assault, V(0f, 0.043f, 0.320f), V(0f, 0.077f, 0.586f)),
                Hold(wren, Weapon.Kind.Shotgun, bell, V(0f, 0f, 0f), V(-0.08f, -0.42f, 0.90f), right + Vector3.up * 0.25f, V(0f, 0.004f, 0.300f), V(0.55f, 0.12f, 0.80f), down, V(0f, 0.040f, 0.518f), Weapon.Make.BellGun),
            };
        }

        /// <summary>What a flare sets on fire. It is laid on whatever burns.</summary>
        internal static ParticleSystem Flames(GameObject wren, float wide = 0.26f, float many = 13f, float least = 0.45f, float most = 0.95f, Town town = Town.Both)
        {
            const int beside = 16, below = 4;       // pictures on the sheet
            const float lasts = 1.1f, aSecond = 30f; // seconds, pictures
            var it = Particles(wren, "Flames", Fire(town), 0f, 1f, 1f, 0f);
            var main = it.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lasts * 0.7f, lasts);
            main.startSize3D = true;
            main.startSizeX = new ParticleSystem.MinMaxCurve(least * 0.5f, most * 0.5f);
            main.startSizeY = new ParticleSystem.MinMaxCurve(least, most);
            main.startSizeZ = 1f;
            main.maxParticles = 24;
            var emission = it.emission;
            emission.enabled = true;
            emission.rateOverTime = many;
            var shape = it.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = wide;
            var film = it.textureSheetAnimation;
            film.enabled = true;
            film.numTilesX = beside;
            film.numTilesY = below;
            film.startFrame = new ParticleSystem.MinMaxCurve(0f, 0.999f);
            film.frameOverTime = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0f, 1f, lasts * aSecond / (beside * below)));
            var fade = it.colorOverLifetime;
            fade.enabled = true;
            var comes = new Gradient();
            comes.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(1f, 0.65f), new GradientAlphaKey(0f, 1f) });
            fade.color = comes;
            var shown = it.GetComponent<ParticleSystemRenderer>();
            shown.renderMode = ParticleSystemRenderMode.VerticalBillboard;
            shown.pivot = new Vector3(0f, 0.38f, 0f); // it stands on what burns
            shown.SetActiveVertexStreams(new System.Collections.Generic.List<ParticleSystemVertexStream>
                { ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Color, ParticleSystemVertexStream.UV, ParticleSystemVertexStream.UV2, ParticleSystemVertexStream.AnimBlend });
            it.gameObject.SetActive(false);
            return it;
        }

        /// <summary>What she can do without a weapon, and what can be done to her.</summary>
        static void Fight(GameObject wren, SoundCue thud, Transform belt)
        {
            var mouth = RecorderSetup.Source("Breathing", wren.transform, 2f, 20f, 0.75f);
            mouth.transform.localPosition = Vector3.up * 1.42f;
            wren.AddComponent<Breath>().Configure(RecorderSetup.Cue("Panting", "BREATHING", 9f, "Fighting/Pant1", "Fighting/Pant2", "Fighting/Pant3", "Fighting/Pant4"), mouth);
            wren.AddComponent<Wounds>();
            wren.AddComponent<Struggle>();
            wren.AddComponent<Fists>().Configure(thud, wren.GetComponent<RecorderCarrier>(), belt);
        }

        static void AddFightView(GameObject wren)
        {
            Object[] Takes(string name, int count) => Enumerable.Range(1, count).Select(i => (Object)RecorderSetup.Sound("Fighting/" + name + i)).ToArray();
            var body = RecorderSetup.Source("Clothes and falls", wren.transform, 3f, 24f, 0.8f);
            body.transform.localPosition = Vector3.up * 0.9f;
            var mouth = RecorderSetup.Source("Gasps", wren.transform, 3f, 24f, 0.9f);
            mouth.transform.localPosition = Vector3.up * 1.42f;
            RecorderSetup.Wire(wren.AddComponent<FightView>(), ("body", body), ("mouth", mouth), ("blows", RecorderSetup.Source("Blows", wren.transform, 4f, 34f, 1f)),
                ("punches", Takes("Punch", 4)), ("kicks", Takes("Kick", 2)), ("falls", Takes("BodyFall", 3)), ("cloth", Takes("Cloth", 3)), ("stabs", Takes("Stab", 3)), ("gasps", Takes("Gasp", 2)), ("swings", Sounds("Swing", 3)),
                ("roll", RecorderSetup.Sound("Fighting/Roll")), ("bandage", RecorderSetup.Sound("Fighting/Bandage")), ("relief", RecorderSetup.Sound("Fighting/Relief")),
                ("splash", Particles(wren, "Mud and water", Puff("Mud", 0, new Color(0.10f, 0.10f, 0.08f, 0.85f), false), 1f, 1.6f, 1.5f, 0f)));
        }

        public static void Cross(GameObject wren) => RecorderSetup.Wire(wren.GetComponent<WeaponView>(), ("crossing", Object.FindFirstObjectByType<Crossing>()));

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        static Weapon Hold(GameObject wren, Weapon.Kind kind, SoundCue sound, Vector3 grip, Vector3 fingers, Vector3 back, Vector3 support, Vector3 otherFingers, Vector3 otherBack, Vector3 muzzle, Weapon.Make make = Weapon.Make.Plain)
        {
            string name = make == Weapon.Make.Plain ? kind.ToString() : make.ToString();
            var weapon = new GameObject(name).AddComponent<Weapon>();
            weapon.transform.SetParent(wren.transform, false);
            weapon.Configure(kind, sound, make);
            var held = Model(name, weapon.transform, Town.Both);
            held.SetActive(false);
            RecorderSetup.Wire(weapon, ("held", held), ("grip", Point(weapon.transform, "Grip", grip, Quaternion.LookRotation(fingers, back))),
                ("support", Point(weapon.transform, "Support", support, Quaternion.LookRotation(otherFingers, otherBack))), ("muzzle", Point(weapon.transform, "Muzzle", muzzle, Quaternion.identity)));
            return weapon;
        }

        static void Slung(Weapon weapon, Transform chest, Transform body, Vector3 at, Vector3 along)
        {
            var slung = Model(weapon.Is.ToString(), chest, Town.Both);
            slung.name = weapon.Is + " on her back";
            slung.transform.SetPositionAndRotation(chest.position + body.rotation * at, body.rotation * Quaternion.LookRotation(along, Vector3.Cross(along, Vector3.back)));
            slung.SetActive(false);
            RecorderSetup.Wire(weapon, ("slung", slung));
        }

        static Transform Point(Transform parent, string name, Vector3 at, Quaternion turn)
        {
            var point = new GameObject(name).transform;
            point.SetParent(parent, false);
            point.SetLocalPositionAndRotation(at, turn);
            return point;
        }

        // ---- models and pictures ----

        static GameObject ModelOf(string name)
        {
            string path = Folder + "/" + name + ".fbx";
            var importer = (ModelImporter)AssetImporter.GetAtPath(path) ?? throw new FileNotFoundException("Run ArtSource/Blender/weapons.py first", path);
            if (importer.materialImportMode != ModelImporterMaterialImportMode.None || importer.importAnimation)
            {
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.importAnimation = false;
                importer.animationType = ModelImporterAnimationType.None;
                importer.addCollider = false;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        static GameObject Model(string name, Transform parent, Town town)
        {
            Material paint = Paint(name, town);
            var it = (GameObject)PrefabUtility.InstantiatePrefab(ModelOf(name), parent);
            it.name = name;
            foreach (var part in it.GetComponentsInChildren<Renderer>()) part.sharedMaterials = part.sharedMaterials.Select(_ => paint).ToArray();
            return it;
        }

        static Material Paint(string name, Town town)
        {
            string file = Folder + "/" + name;
            foreach (string part in new[] { "_Normal", "_Made" })
            {
                var how = (TextureImporter)AssetImporter.GetAtPath(file + part + ".jpg");
                var type = part == "_Normal" ? TextureImporterType.NormalMap : TextureImporterType.Default;
                if (how.textureType == type && how.sRGBTexture == (type == TextureImporterType.NormalMap && how.sRGBTexture)) continue;
                how.textureType = type;
                how.sRGBTexture = false;
                how.SaveAndReimport();
            }
            var paint = PellLakeArt.MaterialAt(file + (town == Town.Both ? " in her hands" : "") + ".mat", Shader.Find("Drawdown/Lifelike"));
            paint.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(file + ".jpg"));
            paint.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(file + "_Normal.jpg"));
            paint.SetTexture("_MadeMap", AssetDatabase.LoadAssetAtPath<Texture2D>(file + "_Made.jpg"));
            paint.SetFloat("_Made", 1f);
            paint.EnableKeyword("_MADE");
            paint.SetFloat("_Smoothness", 1f);
            paint.SetFloat("_World", (float)town);
            EditorUtility.SetDirty(paint);
            return paint;
        }

        // ---- flash, smoke and noise ----

        static void AddView(GameObject wren)
        {
            var flash = new GameObject("Muzzle flash").AddComponent<Light>();
            flash.transform.SetParent(wren.transform, false);
            flash.type = LightType.Point;
            flash.color = new Color(1f, 0.72f, 0.38f);
            flash.range = 16f;
            flash.intensity = 0f;
            flash.shadows = LightShadows.None;
            flash.enabled = false;

            var fire = Particles(wren, "Fire", Puff("Flash", 1, new Color(9f, 4.6f, 1.5f), true), 0f, 1f, 1f, 0f);
            var smoke = Particles(wren, "Smoke", Puff("Smoke", 0, new Color(0.62f, 0.62f, 0.64f, 0.42f), false), -0.04f, 2.6f, 6f, 1.6f);
            var dust = Particles(wren, "Dust", Puff("Dust", 0, new Color(0.40f, 0.36f, 0.31f, 0.55f), false), 0.12f, 2.4f, 4f, 2.4f);
            var sparks = Particles(wren, "Sparks", Puff("Spark", 3, new Color(7f, 3.6f, 1.2f), true), 0.9f, 0.4f, 1f, 0f);
            var cases = Particles(wren, "Cartridge cases", Brass(), 1f, 1f, 1f, 0f);
            var main = cases.main;
            main.startSize = 1f;
            main.startLifetime = 9f;
            main.startRotation3D = true;
            var bounce = cases.collision;
            bounce.enabled = true;
            bounce.type = ParticleSystemCollisionType.World;
            bounce.mode = ParticleSystemCollisionMode.Collision3D;
            bounce.bounce = 0.32f;
            bounce.dampen = 0.45f;
            bounce.radiusScale = 0.012f;
            bounce.collidesWith = Physics.DefaultRaycastLayers & ~(1 << Townsperson.Layer);
            var look = cases.GetComponent<ParticleSystemRenderer>();
            look.renderMode = ParticleSystemRenderMode.Mesh;
            look.mesh = CaseMesh();
            look.alignment = ParticleSystemRenderSpace.Local;

            var view = wren.AddComponent<WeaponView>();
            RecorderSetup.Wire(view, ("shots", RecorderSetup.Source("Shots", wren.transform, 12f, 300f, 1f)), ("hands", RecorderSetup.Source("Bolt and shells", wren.transform, 4f, 25f, 0.8f)), ("ground", RecorderSetup.Source("Brass", wren.transform, 3f, 18f, 0.5f)),
                ("bolt", RecorderSetup.Sound("Weapons/Bolt")), ("slide", RecorderSetup.Sound("Weapons/Slide")), ("breech", RecorderSetup.Sound("Weapons/Break")), ("dry", RecorderSetup.Sound("Weapons/Dry")),
                ("loads", Sounds("Load", 2)), ("brass", Sounds("Shell", 3)), ("swings", Sounds("Swing", 3)),
                ("flash", flash), ("fire", fire), ("smoke", smoke), ("dust", dust), ("sparks", sparks), ("cases", cases), ("hole", Puff("Hole", 2, Color.white, false)), ("square", Resources.GetBuiltinResource<Mesh>("Quad.fbx")));
        }

        static Object[] Sounds(string name, int count) => Enumerable.Range(1, count).Select(i => (Object)RecorderSetup.Sound("Weapons/" + name + i)).ToArray();

        internal static ParticleSystem Particles(GameObject wren, string name, Material paint, float falls, float grows, float drag, float turbulence)
        {
            var holder = new GameObject(name);
            holder.transform.SetParent(wren.transform, false);
            var it = holder.AddComponent<ParticleSystem>();
            it.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = it.main;
            main.playOnAwake = true;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = falls;
            main.maxParticles = 160;
            main.startSpeed = 0f;
            var emission = it.emission;
            emission.enabled = false;
            var shape = it.shape;
            shape.enabled = false;
            if (grows != 1f)
            {
                var size = it.sizeOverLifetime;
                size.enabled = true;
                size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f, 0f, 4f * (grows - 1f)), new Keyframe(1f, grows)));
            }
            if (drag > 1f)
            {
                var slow = it.limitVelocityOverLifetime;
                slow.enabled = true;
                slow.limit = 0.15f;
                slow.dampen = 0.12f;
                slow.drag = drag * 0.2f;
                var fade = it.colorOverLifetime;
                fade.enabled = true;
                var thin = new Gradient();
                thin.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.6f, 0.25f), new GradientAlphaKey(0f, 1f) });
                fade.color = thin;
            }
            if (turbulence > 0f)
            {
                var stir = it.noise;
                stir.enabled = true;
                stir.strength = 0.12f * turbulence;
                stir.frequency = 0.9f;
            }
            var look = it.GetComponent<ParticleSystemRenderer>();
            look.sharedMaterial = paint;
            look.shadowCastingMode = ShadowCastingMode.Off;
            look.receiveShadows = false;
            look.maxParticleSize = 2f;
            look.SetActiveVertexStreams(new System.Collections.Generic.List<ParticleSystemVertexStream> { ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Color, ParticleSystemVertexStream.UV, ParticleSystemVertexStream.StableRandomX });
            return it;
        }

        static Material Fire(Town town)
        {
            string sheet = Folder + "/FlameSheet.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(sheet) ?? throw new System.IO.FileNotFoundException("Run ArtSource/Fire/flames.py first", sheet);
            if (importer.wrapMode != TextureWrapMode.Clamp || importer.maxTextureSize != 1024)
            {
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.maxTextureSize = 1024;
                importer.alphaSource = TextureImporterAlphaSource.None;
                importer.SaveAndReimport();
            }
            var paint = PellLakeArt.MaterialAt(Folder + (town == Town.Both ? "/Flame.mat" : "/Flame" + town + ".mat"), Shader.Find("Drawdown/Flame"));
            paint.SetFloat("_World", (float)town);
            paint.SetTexture("_Sheet", AssetDatabase.LoadAssetAtPath<Texture2D>(sheet));
            paint.SetColor("_Colour", new Color(1.5f, 1.25f, 1.05f));
            EditorUtility.SetDirty(paint);
            return paint;
        }

        internal static Material Puff(string name, int what, Color colour, bool adds)
        {
            var paint = PellLakeArt.MaterialAt(Folder + "/" + name + ".mat", Shader.Find("Drawdown/Puff"));
            paint.SetFloat("_What", what);
            paint.SetColor("_Colour", colour);
            paint.SetFloat("_Onto", (float)(adds ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            EditorUtility.SetDirty(paint);
            return paint;
        }

        static Material Brass()
        {
            var paint = PellLakeArt.MaterialAt(Folder + "/Brass.mat", Shader.Find("Universal Render Pipeline/Lit"));
            paint.SetColor("_BaseColor", new Color(0.72f, 0.50f, 0.20f));
            paint.SetFloat("_Metallic", 1f);
            paint.SetFloat("_Smoothness", 0.7f);
            EditorUtility.SetDirty(paint);
            return paint;
        }

        /// <summary>A small open tube.</summary>
        static Mesh CaseMesh()
        {
            const string path = Folder + "/Case.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh != null) return mesh;
            const int sides = 8;
            const float radius = 0.0058f, half = 0.021f;
            var corners = new Vector3[sides * 2 + 1];
            var faces = new System.Collections.Generic.List<int>();
            for (int i = 0; i < sides; i++)
            {
                float turn = i * Mathf.PI * 2f / sides;
                corners[i] = new Vector3(Mathf.Cos(turn) * radius, Mathf.Sin(turn) * radius, -half);
                corners[sides + i] = new Vector3(Mathf.Cos(turn) * radius * 0.85f, Mathf.Sin(turn) * radius * 0.85f, half);
                int next = (i + 1) % sides;
                faces.AddRange(new[] { i, next, sides + i, next, sides + next, sides + i, i, sides * 2, next });
                faces.AddRange(new[] { sides + i, next, i, sides + i, sides + next, next });
            }
            corners[sides * 2] = Vector3.back * half;
            mesh = new Mesh { name = "Case", vertices = corners, triangles = faces.ToArray() };
            mesh.normals = corners.Select((c, i) => i == sides * 2 ? Vector3.back : new Vector3(c.x, c.y, 0f).normalized).ToArray();
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        // ---- the screen ----

        static void AddScreen(Armed armed)
        {
            var screen = Object.FindFirstObjectByType<TapeHud>().transform;
            var edge = RecorderSetup.Panel("How badly she is hurt", screen, Vector2.zero, Vector2.zero);
            edge.anchorMin = Vector2.zero;
            edge.anchorMax = Vector2.one;
            edge.SetAsFirstSibling(); // under everything one has to read
            var hurt = edge.gameObject.AddComponent<WoundsView>();
            hurt.color = new Color(0.30f, 0.014f, 0.012f);
            hurt.raycastTarget = false;
            RecorderSetup.Wire(hurt, ("wounds", armed.GetComponent<Wounds>()), ("struggle", armed.GetComponent<Struggle>()));
            var prompt = Group("What she could take", screen, new Vector2(0.5f, 0f), new Vector2(0f, 150f), new Vector2(700f, 40f));
            var promptKey = RecorderSetup.Lettering("Key", prompt, new Vector2(-278f, 0f), new Vector2(120f, 19f), RecorderSetup.Mustard, 1f, 1.2f);
            var promptWords = RecorderSetup.Lettering("Words", prompt, new Vector2(0f, 0f), new Vector2(400f, 16f), RecorderSetup.Bone, 0.5f, 1f);

            var hand = Group("In her hand", screen, new Vector2(1f, 0f), new Vector2(-172f, 124f), new Vector2(260f, 170f));
            var rounds = RecorderSetup.Panel("Rounds", hand, new Vector2(8f, 14f), new Vector2(230f, 52f)).gameObject.AddComponent<RoundsDrawn>();
            rounds.color = RecorderSetup.Bone;
            rounds.raycastTarget = false;
            var label = RecorderSetup.Lettering("Label", hand, new Vector2(8f, 66f), new Vector2(230f, 23f), RecorderSetup.Bone, 1f, 1.15f);
            var spare = RecorderSetup.Lettering("Spare", hand, new Vector2(8f, -32f), new Vector2(230f, 15f), RecorderSetup.Bone, 1f, 0.95f);
            var keys = new HandLettering[4];
            var hints = new HandLettering[4];
            for (int row = 0; row < 4; row++)
            {
                float y = 58f - row * 30f;
                keys[row] = RecorderSetup.Lettering("Key " + (row + 1), hand, new Vector2(-160f, y), new Vector2(80f, 17f), RecorderSetup.Mustard, 0.5f, 1.15f);
                hints[row] = RecorderSetup.Lettering("Hint " + (row + 1), hand, new Vector2(-332f, y), new Vector2(230f, 14f), RecorderSetup.Bone, 1f, 0.95f);
            }

            var aim = Group("Aim", screen, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(90f, 90f));
            var mark = RecorderSetup.Panel("Mark", aim, Vector2.zero, new Vector2(90f, 90f)).gameObject.AddComponent<AimMark>();
            mark.color = RecorderSetup.Bone;
            mark.raycastTarget = false;

            RecorderSetup.Wire(screen.gameObject.AddComponent<WeaponHud>(), ("armed", armed), ("prompt", prompt.GetComponent<CanvasGroup>()), ("hand", hand.GetComponent<CanvasGroup>()), ("aim", aim.GetComponent<CanvasGroup>()),
                ("promptKey", promptKey), ("promptWords", promptWords), ("label", label), ("spare", spare), ("rounds", rounds), ("mark", mark), ("keys", keys), ("hints", hints), ("wounds", armed.GetComponent<Wounds>()), ("struggle", armed.GetComponent<Struggle>()));
        }

        static RectTransform Group(string name, Transform screen, Vector2 corner, Vector2 at, Vector2 size)
        {
            var panel = RecorderSetup.Panel(name, screen, at, size);
            panel.anchorMin = panel.anchorMax = corner;
            panel.anchoredPosition = at;
            panel.gameObject.AddComponent<CanvasGroup>().alpha = 0f;
            return panel;
        }
    }
}
