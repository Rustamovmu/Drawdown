using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Drawdown.EditorTools
{
    /// <summary>Machines that take coins, crates of the civil defence, and coins that somebody lost. Models from ArtSource/Blender/vending.py and town_props.py.</summary>
    static class MoneySetup
    {
        const float Clear = 0.06f;
        static readonly Vector3 MachineSize = new Vector3(1.10f, 1.96f, 0.88f), CrateSize = new Vector3(1.26f, 0.62f, 0.54f);

        /// <summary>Where a machine is wanted. It stands against the nearest wall that has room for it.</summary>
        static readonly (string name, float x, float z)[] Machines =
        {
            ("Radio station", 11.9f, 58f), ("Garage", -9.4f, 18.9f), ("Filling station", -31f, -52f), ("Hardware", -16.2f, -76.5f), ("Launderette", -15.3f, -136.5f),
            ("Motel", 314f, -66.1f), ("Fairground", 446f, 40f), ("Summer camp", 10f, 440f), ("Sawmill", -322f, 196f), ("Hospital", 0f, -314.8f)
        };

        static readonly (string name, float x, float z)[] Crates =
        {
            ("Bait shop", -10.9f, 78.3f), ("Empty house", 11.5f, 34.6f), ("Diner", 31.5f, -50.6f), ("Sheriff", -85f, -18.5f), ("School", 98.5f, -18.5f), ("Trailer park", -189f, 14f), ("Pump station", 189.4f, 100.6f),
            ("Holt cabin", -115.8f, -72f), ("Marsh house", 104f, -71.8f), ("Kline house", 212f, -40.6f), ("Lake cabin", -103.8f, 79.6f), ("Gun club", 292f, 2f), ("Farmhouse", -526.6f, -117.3f), ("Barn", -531f, -158f),
            ("Cinema", -21f, -106f), ("Water authority", 16.8f, -80f), ("Bank", 14.5f, -111f), ("Hotel", 15.9f, -144.6f), ("Church", -66.2f, -190.5f), ("Hospital", 14f, -300f), ("Sawmill", -300f, 190f), ("Camp", 40f, 440f),
            ("Mercantile", 15.1f, 169.1f), ("Chapel", -14f, 201.1f)
        };

        public static void Add(Transform parent, GameObject wren)
        {
            Physics.SyncTransforms();
            int stood = 0;
            foreach (var (name, x, z) in Machines)
            {
                if (!Room(new Vector2(x, z), MachineSize, true, out Vector3 at, out float yaw)) { Debug.LogWarning("[Drawdown] No wall for a machine near " + name); continue; }
                Machine(parent, name, at, yaw);
                stood++;
            }
            foreach (var (name, x, z) in Crates)
            {
                if (!Room(new Vector2(x, z), CrateSize, true, out Vector3 at, out float yaw) && !Room(new Vector2(x, z), CrateSize, false, out at, out yaw)) { Debug.LogWarning("[Drawdown] No room for a crate near " + name); continue; }
                Crate(parent, name, at, yaw);
            }
            int heaps = Lose(parent);
            Debug.Log($"[Drawdown] {stood} machines, {Crates.Length} crates and {heaps} heaps of coins");

            var spoils = new GameObject("What they leave").AddComponent<Spoils>();
            spoils.transform.SetParent(parent, false);
            var samples = new[] { "CoinsFew", "Coins", "CoinsMany" }.Select(model =>
            {
                Coins one = Heap(spoils.transform, model, 1, false);
                one.gameObject.SetActive(false);
                return (Object)one;
            }).ToArray();
            RecorderSetup.Wire(spoils, ("samples", samples));

            var purse = wren.AddComponent<Purse>();
            var hand = RecorderSetup.Source("Coins in her hand", wren.transform, 2f, 20f, 0.55f);
            hand.transform.localPosition = Vector3.up * 0.9f;
            RecorderSetup.Wire(wren.AddComponent<PurseSounds>(), ("purse", purse), ("hand", hand), ("coins", new Object[] { RecorderSetup.Sound("Money/Coins1"), RecorderSetup.Sound("Money/Coins2"), RecorderSetup.Sound("Money/Coins3") }));
            RecorderSetup.Wire(spoils.gameObject.AddComponent<Restock>(), ("wren", wren.transform));
        }

        // ---- the things ----

        static void Machine(Transform parent, string name, Vector3 at, float yaw)
        {
            var it = PellLakeArt.Place("VendingMachine", parent, at, yaw);
            it.name = "Machine, " + name;
            var root = new GameObject("Machine, " + name).transform;
            root.SetParent(parent, false);
            root.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            it.transform.SetParent(root, true);
            var hum = RecorderSetup.Source("Hum", root, 1.2f, 12f, 0.5f);
            hum.transform.localPosition = Vector3.up;
            root.gameObject.AddComponent<Usable>().Reach = 2f;
            RecorderSetup.Wire(root.gameObject.AddComponent<Machine>(), ("hum", hum), ("takesCoins", RecorderSetup.Sound("Money/Slot")), ("drops", RecorderSetup.Sound("Money/Tray")));
            PlacesSetup.Asleep(it, 160f); // the map has to know of it from anywhere
        }

        static void Crate(Transform parent, string name, Vector3 at, float yaw)
        {
            var root = new GameObject("Crate, " + name).transform;
            root.SetParent(parent, false);
            root.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            Transform crate = PlacesSetup.Thing("SupplyCrate", root, at, yaw);
            var inside = new GameObject("Rounds").transform;
            inside.SetParent(crate, false);
            for (int i = 0; i < 3; i++) WeaponSetup.Boxed(inside, new Vector3(-0.34f + i * 0.31f, 0.462f, 0.05f - 0.07f * (i % 2)), 14f - i * 23f);
            root.gameObject.AddComponent<Usable>().Reach = 1.9f;
            RecorderSetup.Wire(root.gameObject.AddComponent<Supplies>(), ("inside", inside.gameObject));
            PlacesSetup.Asleep(crate.gameObject, 90f);
        }

        static Coins Heap(Transform parent, string model, int worth, bool lost)
        {
            var it = new GameObject("Coins");
            it.transform.SetParent(parent, false);
            var shown = ChapterSetup.Model(model, it.transform, Town.PellLake, PlacesSetup.Town_);
            foreach (var part in it.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(part);
            shown.transform.localPosition = Vector3.zero;
            var coins = it.AddComponent<Coins>();
            coins.Configure(worth, lost);
            EditorUtility.SetDirty(coins);
            return coins;
        }

        /// <summary>Two near every place that has a name, on open ground. Always in the same spots.</summary>
        static int Lose(Transform parent)
        {
            var lots = new Lots(1987);
            var lie = new List<Vector2>();
            foreach (PlaceNames.Place place in PlaceNames.All.Where(p => p.Beside != PlaceNames.Side.On))
                for (int found = 0, tries = 0; found < 2 && tries < 60; tries++)
                {
                    float angle = lots.Between(0f, 2f * Mathf.PI), far = place.Half + lots.Between(2.5f, 13f);
                    Vector2 at = place.At + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * far;
                    int worth = 3 + lots.Below(6);
                    if (lie.Any(l => (l - at).sqrMagnitude < 36f) || !Open(at, out Vector3 floor)) continue;
                    lie.Add(at);
                    found++;
                    Heap(parent, "CoinsFew", worth, true).transform.SetPositionAndRotation(floor, Quaternion.Euler(0f, angle * 57f, 0f));
                }
            return lie.Count;
        }

        // ---- where there is room ----

        static readonly RaycastHit[] above = new RaycastHit[16];

        /// <summary>Under the open sky, on ground that is nearly level.</summary>
        internal static bool Open(Vector2 at, out Vector3 floor)
        {
            floor = default;
            float ground = Mathf.Max(VehicleSetup.Ground(at), Land.Drawn(at.x, at.y));
            if (!Physics.Raycast(new Vector3(at.x, ground + 25f, at.y), Vector3.down, out RaycastHit hit, 30f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return false;
            floor = hit.point;
            return hit.normal.y > 0.95f && Mathf.Abs(hit.point.y - ground) < 0.35f && !Physics.CheckSphere(hit.point + Vector3.up * 0.65f, 0.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        /// <summary>The nearest spot with a wall right behind it, nothing in it, and room for her to stand before it.</summary>
        static bool Room(Vector2 near, Vector3 size, bool wall, out Vector3 at, out float yaw)
        {
            at = default;
            yaw = 0f;
            for (float far = 0f; far < 26f; far += 0.5f)
            {
                int around = Mathf.Max(1, Mathf.CeilToInt(far * 2f * Mathf.PI / 0.7f));
                for (int i = 0; i < around; i++)
                {
                    float angle = i * 2f * Mathf.PI / around;
                    Vector2 middle = near + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * far;
                    if (Land.RoadEdge(middle.x, middle.y) < 0.9f || !Open(middle, out Vector3 floor)) continue;
                    for (int turn = 0; turn < 24; turn++)
                    {
                        yaw = turn * 15f;
                        Vector3 back = Quaternion.Euler(0f, yaw, 0f) * Vector3.back, aside = Quaternion.Euler(0f, yaw, 0f) * Vector3.right;
                        at = floor;
                        if (wall)
                        {
                            if (!Physics.Raycast(floor + Vector3.up * 0.9f, back, out RaycastHit hit, 1.6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || Vector3.Angle(hit.normal, -back) > 9f || hit.collider is not MeshCollider) continue;
                            // The wall may stand at any angle, so it is measured again.
                            Vector3 out_ = Vector3.ProjectOnPlane(hit.normal, Vector3.up).normalized;
                            yaw = Quaternion.LookRotation(out_).eulerAngles.y;
                            back = -out_;
                            aside = Vector3.Cross(Vector3.up, out_);
                            at = hit.point + out_ * (size.z * 0.5f + Clear);
                            at.y = floor.y;
                            if (!Physics.Raycast(at + Vector3.up, Vector3.down, out RaycastHit under, 1.6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || under.normal.y < 0.97f) continue;
                            at.y = under.point.y;
                            if (!Solid(at, back, aside, size)) continue;
                        }
                        if (Level(at, back, aside, size) && Fits(at, yaw, size)) return true;
                    }
                }
            }
            return false;
        }

        /// <summary>No door, no window and no corner behind it.</summary>
        static bool Solid(Vector3 at, Vector3 back, Vector3 aside, Vector3 size)
        {
            foreach (float up in new[] { 0.3f, size.y * 0.5f, size.y - 0.12f })
                foreach (float to in new[] { -0.5f, 0f, 0.5f })
                    if (!Physics.Raycast(at + Vector3.up * up + aside * (to * size.x), back, out RaycastHit hit, size.z * 0.5f + 0.35f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || Vector3.Angle(hit.normal, -back) > 40f) return false;
            return !Object.FindObjectsByType<Door>(FindObjectsInactive.Include, FindObjectsSortMode.None).Any(d => (d.transform.position - at).sqrMagnitude < 5f);
        }

        static bool Level(Vector3 at, Vector3 back, Vector3 aside, Vector3 size)
        {
            foreach (float z in new[] { -0.5f, 0.5f, -1.9f })
                foreach (float x in new[] { -0.5f, 0.5f })
                {
                    Vector3 from = at + aside * (x * size.x) + back * (z * size.z) + Vector3.up;
                    if (!Physics.Raycast(from, Vector3.down, out RaycastHit hit, 2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || Mathf.Abs(hit.point.y - at.y) > (z < -1f ? 0.22f : 0.07f)) return false;
                }
            return true;
        }

        static bool Fits(Vector3 at, float yaw, Vector3 size)
        {
            Quaternion turned = Quaternion.Euler(0f, yaw, 0f);
            bool Taken(Vector3 middle, Vector3 half) => Physics.CheckBox(at + turned * middle, half, turned, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float low = 0.12f;
            return !Taken(new Vector3(0f, low + size.y * 0.5f, 0f), new Vector3(size.x * 0.5f, size.y * 0.5f - 0.01f, size.z * 0.5f))
                && !Taken(new Vector3(0f, 0.3f + 0.75f, size.z * 0.5f + 0.75f), new Vector3(0.6f, 0.75f, 0.72f));
        }

        // ---- on the screen ----

        /// <summary>What a machine sells, on a page like the one of the gun club.</summary>
        public static Shop Screen(Transform screen, Transform sounds)
        {
            var list = ChapterSetup.List(screen, sounds, "What it sells", 14, 250f, 44f);
            HandLettering Words(string name, float up, float tall, Color colour, float pen)
            {
                var words = RecorderSetup.Lettering(name, list.transform, new Vector2(490f, up), new Vector2(840f, tall), colour, 0f, pen);
                words.rectTransform.anchorMin = words.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                return words;
            }
            Words("Title", 334f, 30f, RecorderSetup.Bone, 1.1f).Words = "WHAT DO YOU NEED?";
            var shop = list.gameObject.AddComponent<Shop>();
            var no = RecorderSetup.Source("It says no", sounds, 1f, 10f, 0.5f);
            no.spatialBlend = 0f;
            no.ignoreListenerPause = true;
            RecorderSetup.Wire(shop, ("list", list), ("beside", Words("What it is good for", -334f, 22f, RecorderSetup.Bone, 1f)), ("has", Words("What she has", -296f, 18f, RecorderSetup.Mustard, 1.1f)),
                ("purse", Object.FindFirstObjectByType<Purse>()), ("hand", no), ("no", RecorderSetup.Sound("Weapons/Dry")));
            return shop;
        }

        public static void Count(Purse purse)
        {
            Transform game = Object.FindFirstObjectByType<TapeHud>().transform;
            var panel = ChapterSetup.Corner(game, "Coins she has", Vector2.one, new Vector2(-296f, -50f), new Vector2(180f, 32f));
            var number = RecorderSetup.Lettering("Number", panel, new Vector2(30f, 0f), new Vector2(120f, 24f), RecorderSetup.Bone, 1f, 1.2f);
            var sign = MapSetup.Ring(panel, "A coin", Vector2.zero, 32f, RecorderSetup.Mustard);
            MapSetup.Ring(sign, "Its rim", Vector2.zero, 17f, RecorderSetup.Mustard);
            RecorderSetup.Wire(panel.gameObject.AddComponent<CoinHud>(), ("purse", purse), ("panel", panel), ("sign", sign), ("number", number));
        }
    }
}
