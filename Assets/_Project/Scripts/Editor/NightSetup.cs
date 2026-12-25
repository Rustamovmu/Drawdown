using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Drawdown.EditorTools
{
    /// <summary>
    /// The Night Shift: posts for the watchman's keys all over the town, more places for the hill to sleep and for the stag to stand, the sky of the night,
    /// and the clock on the screen. The posts and the photograph are made by ArtSource/Blender/watch.py and watch_photo.py.
    /// </summary>
    static class NightSetup
    {
        const string Art = "Assets/_Project/Art/Night", Surfaces = "Assets/_Project/Art/PellLake/Surfaces";
        const float MoonInPhoto = 0.5991f, MoonAt = -20f, MoonHigh = 24f; // turns, degrees from north, degrees up
        const float OffTheWall = 0.14f;

        /// <summary>What is on the map, and how one says it. All of it lies where the streets are mapped: whoever comes for her has to find the way too.</summary>
        static readonly (string onTheMap, string said)[] Names =
        {
            ("ADA'S HOUSE", "ADA'S HOUSE"), ("ARCHIVE", "THE ARCHIVE"), ("HOME", "HOME"), ("BAIT SHOP", "THE BAIT SHOP"), ("EMPTY HOUSE", "THE EMPTY HOUSE"), ("RADIO STATION", "THE RADIO STATION"),
            ("FILLING STATION", "THE FILLING STATION"), ("DINER", "THE DINER"), ("SHERIFF", "THE SHERIFF'S OFFICE"), ("SCHOOL", "THE SCHOOL"),
            ("MARSH HOUSE", "THE MARSH HOUSE"), ("LAKE CABIN", "THE LAKE CABIN"),
            ("WATER TOWER", "THE WATER TOWER"), ("HARDWARE", "THE HARDWARE STORE"), ("RECORDS", "THE RECORD SHOP"), ("CINEMA", "THE CINEMA"),
            ("ARCADE", "THE ARCADE"), ("LAUNDERETTE", "THE LAUNDERETTE"), ("WATER AUTHORITY", "THE WATER AUTHORITY"), ("DRUGSTORE", "THE DRUGSTORE"), ("BANK", "THE BANK"), ("HOTEL", "THE HOTEL"),
            ("THE GREEN", "THE GREEN"), ("CHURCH", "THE CHURCH"), ("HOSPITAL", "THE HOSPITAL")
        };

        /// <summary>It is only painted on the wall, so nothing else can tell that it is one.</summary>
        static readonly Rect AdasDoor = Rect.MinMaxRect(-12f, 7.4f, -8f, 9.68f);

        static NightShift night;

        /// <summary>Everything that stands about in the town. To be called when one can walk there already, and before the chapter is put together.</summary>
        public static void Add(Transform parent, GameObject wren)
        {
            Physics.SyncTransforms();
            var path = new NavMeshPath();
            Vector3 start = wren.transform.position;
            var turning = RecorderSetup.Cue("NightKey", "A KEY IN A LOCK", 38f, "Night/Key1", "Night/Key2", "Night/Key3");
            Material burning = PellLakeArt.LitToday("WatchGlass", new Color(0.55f, 0.36f, 0.17f), 0.7f, new Color(1f, 0.58f, 0.22f) * 5.5f), dark = PellLakeArt.LitToday("WatchGlassOut", new Color(0.20f, 0.19f, 0.16f), 0.75f, Color.black);
            var posts = new List<KeyPost>();
            foreach (var (onTheMap, said) in Names)
            {
                PlaceNames.Place place = PlaceNames.All.Single(p => p.Name == onTheMap);
                if (!Stands(place, start, path, posts, out Vector3 at, out float yaw, out string how))
                {
                    Debug.LogWarning("[Drawdown] There is no room for a key at " + said + ": " + how);
                    continue;
                }
                Debug.Log($"[night] {said} {how} at {at.x:F1}, {at.z:F1} turned {yaw:F0}");
                posts.Add(Post(parent, said, at, yaw, turning, burning, dark));
            }

            Physics.SyncTransforms();
            night = parent.gameObject.AddComponent<NightShift>();
            NightShift.Way[] beds = Beds(start).Select(w => new NightShift.Way { steps = w }).ToArray();
            Pose[] bends = Bends(start, beds);
            Debug.Log("[night] beds " + string.Join(" | ", beds.Select(b => $"{b.steps[0].x:F0},{b.steps[0].z:F0}")) + " bends " + string.Join(" | ", bends.Select(b => $"{b.position.x:F0},{b.position.z:F0}")));
            var data = new SerializedObject(night);
            SerializedProperty all = data.FindProperty("beds");
            all.arraySize = beds.Length;
            for (int i = 0; i < beds.Length; i++)
            {
                SerializedProperty steps = all.GetArrayElementAtIndex(i).FindPropertyRelative("steps");
                steps.arraySize = beds[i].steps.Length;
                for (int k = 0; k < beds[i].steps.Length; k++) steps.GetArrayElementAtIndex(k).vector3Value = beds[i].steps[k];
            }
            all = data.FindProperty("bends");
            all.arraySize = bends.Length;
            for (int i = 0; i < bends.Length; i++)
            {
                all.GetArrayElementAtIndex(i).FindPropertyRelative("position").vector3Value = bends[i].position;
                all.GetArrayElementAtIndex(i).FindPropertyRelative("rotation").quaternionValue = bends[i].rotation;
            }
            data.ApplyModifiedPropertiesWithoutUndo();
            RecorderSetup.Wire(night, ("posts", posts.ToArray()), ("figures", Enumerable.Range(1, NightPlan.Keys).Select(Figure).ToArray()));
        }

        /// <summary>By day nobody sees them. To be called when everything else has found their lamps.</summary>
        public static void PutAway()
        {
            foreach (KeyPost post in Object.FindObjectsByType<KeyPost>(FindObjectsSortMode.None)) post.gameObject.SetActive(false);
        }

        // ---- a post ----

        static Mesh Figure(int number)
        {
            GameObject model = PellLakeArt.Place("KeyPlate" + number, null, Vector3.zero, 0f);
            Mesh mesh = model.GetComponentInChildren<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(model);
            return mesh;
        }

        static KeyPost Post(Transform parent, string place, Vector3 at, float yaw, SoundCue turning, Material burning, Material dark)
        {
            var root = new GameObject("Key at " + place.ToLowerInvariant()).transform;
            root.SetParent(parent, false);
            root.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            Transform Put(string model, Transform on, Vector3 local, bool solid = false)
            {
                GameObject it = PellLakeArt.Place(model, on, root.TransformPoint(local), yaw, solid ? Surface.Wood : Surface.Road);
                if (!solid)
                    foreach (Collider part in it.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(part);
                return it.transform;
            }
            Put("KeyPost", root, Vector3.zero, true);
            Vector3 hook = new Vector3(0.055f, 1.424f, 0.143f), hole = new Vector3(-0.055f, 1.295f, 0.215f);
            var key = new GameObject("The key").transform;
            key.SetParent(root, false);
            key.localPosition = hook;
            Put("WatchKey", key, hook);
            MeshFilter plate = Put("KeyPlate1", root, new Vector3(0f, 1.74f, 0.094f)).GetComponentInChildren<MeshFilter>();
            Transform lamp = PlacesSetup.Thing("WatchLamp", root, root.TransformPoint(new Vector3(0f, 2.0f, 0.097f)), yaw);
            foreach (Collider part in lamp.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(part);
            Renderer glass = Put("WatchGlass", root, new Vector3(0f, 2.19f, 0.125f)).GetComponentInChildren<Renderer>();
            glass.sharedMaterials = Enumerable.Repeat(burning, glass.sharedMaterials.Length).ToArray();
            Light light = GreyboxStreetBuilder.PointLight(root, "Watch light", root.TransformPoint(new Vector3(0f, 2.12f, 0.42f)), new Color(1f, 0.66f, 0.34f), 9f, 13f);
            AudioSource sound = RecorderSetup.Source("The lock", root, 2.5f, 45f, 0.9f);
            sound.transform.localPosition = hole;

            root.gameObject.AddComponent<Usable>().Reach = 1.7f;
            var post = root.gameObject.AddComponent<KeyPost>();
            RecorderSetup.Wire(post, ("lamp", light), ("glass", glass), ("burning", burning), ("dark", dark), ("key", key), ("plate", plate), ("sound", sound), ("turning", turning));
            var data = new SerializedObject(post);
            data.FindProperty("place").stringValue = place;
            data.FindProperty("hook").vector3Value = hook;
            data.FindProperty("hole").vector3Value = hole;
            data.ApplyModifiedPropertiesWithoutUndo();
            return post;
        }

        // ---- where a post can stand ----

        static bool Ray(Vector3 from, Vector3 way, float far, out RaycastHit hit) => Physics.Raycast(from, way, out hit, far, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

        /// <summary>With its back to an outer wall, near the road. Where there is no such wall it stands on its own.</summary>
        static bool Stands(PlaceNames.Place place, Vector3 start, NavMeshPath path, List<KeyPost> others, out Vector3 at, out float yaw, out string how)
        {
            (at, yaw, how) = (default, 0f, "");
            var good = new List<(float worth, Vector3 at, float yaw)>();
            var middle = new Vector3(place.At.x, 0f, place.At.y);
            for (int a = 0; a < 360; a += 5)
                for (float aside = -6f; aside <= 6f; aside += 0.75f)
                {
                    Vector3 way = Quaternion.Euler(0f, a, 0f) * Vector3.forward, from = middle + way * (place.Half + 9f) + Vector3.Cross(Vector3.up, way) * aside;
                    if (!Ray(from + Vector3.up * 60f, Vector3.down, 120f, out RaycastHit below)) continue;
                    from.y = below.point.y + 1.3f;
                    if (!Ray(from, -way, place.Half + 9f, out RaycastHit wall) || wall.distance < 1.2f || Mathf.Abs(wall.normal.y) > 0.05f) continue;
                    Vector3 back = Footpath.Flat(wall.normal).normalized;
                    if (Flat(wall, back, out float ground) && Fits(new Vector3(wall.point.x, ground, wall.point.z) + back * OffTheWall, back, out Vector3 here, out float worth))
                        good.Add((worth + 0.3f * Vector2.Distance(place.At, new Vector2(here.x, here.z)), here, Quaternion.LookRotation(back).eulerAngles.y));
                }
            if (First(good, start, path, others, ref at, ref yaw))
            {
                how = "by a wall";
                return true;
            }
            int walls = good.Count;
            good.Clear();
            for (int a = 0; a < 360; a += 10)
                for (float r = 1f; r < place.Half + 12f; r += 1f)
                {
                    Vector3 way = Quaternion.Euler(0f, a, 0f) * Vector3.forward, from = middle + way * r;
                    if (!Ray(from + Vector3.up * 60f, Vector3.down, 120f, out RaycastHit below) || below.normal.y < 0.95f || Land.RoadEdge(from.x, from.z) < 0.8f) continue;
                    if (Fits(below.point, way, out Vector3 here, out float worth)) good.Add((worth, here, a));
                }
            how = $"on its own, {walls} walls were out of reach, {good.Count} places";
            return First(good, start, path, others, ref at, ref yaw);
        }

        /// <summary>The best one that a way leads to.</summary>
        static bool First(List<(float worth, Vector3 at, float yaw)> good, Vector3 start, NavMeshPath path, List<KeyPost> others, ref Vector3 at, ref float yaw)
        {
            foreach (var one in good.OrderBy(g => g.worth).Take(120))
            {
                Vector3 front = one.at + Quaternion.Euler(0f, one.yaw, 0f) * Vector3.forward * 0.95f;
                if (others.Any(o => Footpath.Flat(o.transform.position - one.at).magnitude < 8f) || !Footpath.Leads(start, front, 1f, path, out _)) continue;
                (at, yaw) = (one.at, one.yaw);
                return true;
            }
            return false;
        }

        /// <summary>The wall is flat where the post and its boards touch it, all the way up.</summary>
        static bool Flat(RaycastHit wall, Vector3 back, out float ground)
        {
            ground = 0f;
            Vector3 side = Vector3.Cross(Vector3.up, back);
            if (!Ray(wall.point + back * OffTheWall + Vector3.up * 0.6f, Vector3.down, 2.6f, out RaycastHit foot)) return false;
            ground = foot.point.y;
            foreach (float x in new[] { -0.2f, 0f, 0.2f })
                foreach (float up in new[] { 0.7f, 1.3f, 1.9f, 2.4f })
                {
                    Vector3 from = new Vector3(wall.point.x, ground + up, wall.point.z) + side * x + back;
                    if (!Ray(from, -back, 1.3f, out RaycastHit hit) || Mathf.Abs(hit.distance - 1f) > 0.05f || hit.collider.GetComponentInParent<Door>() != null) return false;
                }
            return true;
        }

        /// <summary>One can stand before it under the open sky, it blocks no door, and it is not far from the road.</summary>
        static bool Fits(Vector3 at, Vector3 way, out Vector3 here, out float worth)
        {
            here = at;
            worth = 0f;
            Vector3 front = at + way * 0.95f;
            if (!Ray(front + Vector3.up * 1.4f, Vector3.down, 2.5f, out RaycastHit floor) || Mathf.Abs(floor.point.y - at.y) > 0.16f || floor.normal.y < 0.95f) return false;
            here.y = Mathf.Min(at.y, floor.point.y + 0.06f);
            if (Physics.CheckBox(here + Vector3.up * 1.42f, new Vector3(0.11f, 0.98f, 0.055f), Quaternion.LookRotation(way), Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return false;
            if (Physics.CheckBox(here + way * 0.75f + Vector3.up * 1.35f, new Vector3(0.45f, 0.95f, 0.55f), Quaternion.LookRotation(way), Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return false;
            if (Ray(front + Vector3.up, Vector3.up, 40f, out _)) return false;
            foreach (Collider near in Physics.OverlapSphere(here + Vector3.up, 1.7f))
                if (near.GetComponentInParent<Door>() != null || near.GetComponentInParent<Usable>() != null) return false;
            if (Forest.Thickness(here.x, here.z) > 0.05f || AdasDoor.Contains(new Vector2(here.x, here.z))) return false;
            // Whoever comes along the road sees it.
            float edge = Mathf.Max(0f, Land.RoadEdge(front.x, front.z));
            worth = edge < 0.6f ? 30f : edge;
            if (Physics.Linecast(front + Vector3.up * 1.6f, front + way * 6f + Vector3.up * 1.6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) worth += 6f;
            return true;
        }

        // ---- where the hill can sleep, and the stag can stand ----

        /// <summary>Behind Holt's, and wherever else there is room for a hill and for its first steps towards a road.</summary>
        static List<Vector3[]> Beds(Vector3 start)
        {
            const int steps = 5;
            const float stride = 13f, apart = 85f, fromHome = 75f;
            Vector3 On(Vector2 p) => new Vector3(p.x, Land.Drawn(p.x, p.y), p.y);
            var beds = new List<Vector3[]> { Haunts.Way.Select(On).ToArray() };
            var places = new List<Vector2> { new Vector2(-64f, 158f) }; // one on the bottom of the lake
            for (float z = -300f; z <= 100f; z += 10f)
                for (float x = -300f; x <= 300f; x += 10f) places.Add(new Vector2(x, z));
            foreach (Vector2 bed in places)
            {
                bool wet = Land.Inshore(bed.x, bed.y) > -3f;
                if (wet && bed != places[0] || Vector2.Distance(bed, new Vector2(start.x, start.z)) < fromHome || beds.Any(b => Vector2.Distance(bed, new Vector2(b[0].x, b[0].z)) < apart)) continue;
                if (Land.RoadEdge(bed.x, bed.y) < 11f || !wet && Land.RoadEdge(bed.x, bed.y) > 60f || !Clear(bed, 6.5f)) continue;
                for (int a = 0; a < 360; a += 15)
                {
                    var way = new List<Vector2> { bed };
                    for (int k = 1; k < steps; k++)
                    {
                        float turn = (a + (k % 2 == 0 ? 9f : -9f)) * Mathf.Deg2Rad;
                        Vector2 next = way[k - 1] + new Vector2(Mathf.Sin(turn), Mathf.Cos(turn)) * stride;
                        if (!Walks(On(way[k - 1]), On(next))) break;
                        way.Add(next);
                    }
                    if (way.Count < steps || !wet && Land.RoadEdge(way[steps - 1].x, way[steps - 1].y) > 14f) continue;
                    beds.Add(way.Select(On).ToArray());
                    break;
                }
                if (beds.Count >= 7) break;
            }
            return beds;
        }

        static bool Walks(Vector3 from, Vector3 to)
        {
            for (int i = 1; i <= 4; i++)
            {
                Vector3 at = Vector3.Lerp(from, to, i / 4f);
                if (Forest.Thickness(at.x, at.z) > 0.12f || Mathf.Abs(Land.Drawn(at.x, at.z) - at.y) > 1.2f) return false;
            }
            Vector3 up = Vector3.up * 3.1f;
            return Vector3.Angle(to - from, Footpath.Flat(to - from)) < 16f && !Physics.SphereCast(from + up, 1.95f, to - from, out _, (to - from).magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        /// <summary>No tree, no house, no fence, and nearly level.</summary>
        static bool Clear(Vector2 at, float radius)
        {
            float low = float.MaxValue, high = float.MinValue;
            for (int i = 0; i < 16; i++)
            {
                Vector2 p = at + new Vector2(Mathf.Sin(i * Mathf.PI / 8f), Mathf.Cos(i * Mathf.PI / 8f)) * (i % 2 == 0 ? radius : radius * 0.55f);
                float y = Land.Drawn(p.x, p.y);
                low = Mathf.Min(low, y);
                high = Mathf.Max(high, y);
                if (Forest.Thickness(p.x, p.y) > 0.08f || Land.RoadEdge(p.x, p.y) < 1.5f) return false;
            }
            var middle = new Vector3(at.x, high + 1.2f, at.y);
            return high - low < radius * 0.35f && !Physics.CheckCapsule(middle + Vector3.up * (radius * 0.5f + 0.2f), middle + Vector3.up * (radius + 3f), radius * 0.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                && !Physics.CheckBox(middle + Vector3.up, new Vector3(radius, 0.8f, radius), Quaternion.identity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        /// <summary>Beside the roads, where the light of a car or a torch finds it, looking across the road.</summary>
        static Pose[] Bends(Vector3 start, NightShift.Way[] beds)
        {
            const float apart = 75f, fromHome = 70f;
            var bends = Haunts.Bends.Select((b, i) => new Pose(new Vector3(b.x, Land.Drawn(b.x, b.y), b.y), Quaternion.Euler(0f, Haunts.BendYaws[i], 0f))).ToList();
            foreach (Land.Road road in Land.Roads)
                for (int i = 2; i < road.Points.Length - 2 && bends.Count < 9; i += 2)
                    foreach (int side in new[] { -1, 1 })
                    {
                        Vector3 along = Footpath.Flat(road.Points[i + 1] - road.Points[i - 1]).normalized, out_ = Vector3.Cross(Vector3.up, along) * side;
                        Vector3 at = road.Points[i] + out_ * (road.Width * 0.5f + 6.5f);
                        at.y = Land.Drawn(at.x, at.z);
                        float home = Footpath.Flat(at - start).magnitude;
                        if (home < fromHome || home > 330f || Land.Inshore(at.x, at.z) > -4f || Mathf.Abs(at.y - road.Points[i].y) > 1.4f) continue;
                        if (beds.Any(b => b.steps.Any(s => Footpath.Flat(s - at).magnitude < 20f)) || bends.Any(b => Footpath.Flat(b.position - at).magnitude < apart) || !Clear(new Vector2(at.x, at.z), 3f)) continue;
                        if (Physics.CheckCapsule(at + Vector3.up * 1.9f, road.Points[i] + Vector3.up * 1.9f, 0.9f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                        bends.Add(new Pose(at, Quaternion.LookRotation(-out_ + along * 0.7f)));
                        break;
                    }
            return bends.ToArray();
        }

        // ---- the sky ----

        static NightSky Sky(Transform parent)
        {
            string photo = Surfaces + "/NightSky.hdr", round = Surfaces + "/NightReflections.hdr";
            PellLakeArt.AllTheWayRound(photo);
            PellLakeArt.AsReflections(round);
            var sky = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/PellLake/Sky.mat");
            sky.SetTexture("_Night", AssetDatabase.LoadAssetAtPath<Texture2D>(photo));
            sky.SetFloat("_NightTurn", Mathf.Repeat(MoonInPhoto - MoonAt / 360f, 1f));
            sky.SetFloat("_NightBright", 0.115f);
            EditorUtility.SetDirty(sky);

            var volume = LowTownSetup.Volume("The night's volume", parent, 0.5f, "Night", profile =>
            {
                var colour = profile.Add<ColorAdjustments>(true);
                colour.postExposure.value = 0.25f;
                colour.contrast.value = 6f;
                colour.saturation.value = -14f;
                colour.colorFilter.value = Color.white;
                profile.Add<Vignette>(true).intensity.value = 0.34f;
            });
            var air = ChapterSetup.Everywhere(parent, "The country at night", "Night/Air", 0.35f);
            var it = parent.gameObject.AddComponent<NightSky>();
            RecorderSetup.Wire(it, ("skies", Object.FindFirstObjectByType<TwoSkies>()), ("volume", volume), ("reflections", AssetDatabase.LoadAssetAtPath<Cubemap>(round)), ("air", air),
                ("owls", new[] { RecorderSetup.Sound("Night/Owl1"), RecorderSetup.Sound("Night/Owl2") }));
            it.Configure(new TwoSkies.Sky
            {
                sun = new Color(0.62f, 0.75f, 1f), sunStrength = 0.62f, sunAngles = new Vector3(MoonHigh, MoonAt + 180f, 0f),
                above = new Color(0.050f, 0.070f, 0.115f), around = new Color(0.034f, 0.048f, 0.078f), below = new Color(0.016f, 0.021f, 0.030f),
                fog = new Color(0.030f, 0.043f, 0.066f), fogThickness = RenderSettings.fogDensity, reflections = 0.35f
            });
            EditorUtility.SetDirty(it);
            return it;
        }

        // ---- on the screen ----

        /// <summary>Everything that needs the chapter to be there. Returns what the chapter has to know.</summary>
        public static NightShift Connect(Transform screen, Transform sounds, GameObject wren)
        {
            var toll = Object.FindFirstObjectByType<Toll>();
            var ticks = ChapterSetup.Everywhere(sounds, "Her clock ticks", "Night/Ticks", 0.16f);
            var chapel = toll.GetComponent<AudioSource>();
            var (left, picture, lines) = WhatIsLeft(screen);
            RecorderSetup.Wire(night, ("wren", wren.GetComponent<PlayerMotor>()), ("eyes", Camera.main.transform), ("photo", Photo()), ("sky", Sky(night.transform)), ("watch", Watch(screen)),
                ("chapel", chapel), ("ticks", ticks), ("bell", AssetDatabase.LoadAssetAtPath<SoundCue>("Assets/_Project/Audio/Recordings/ChapelBell.asset")),
                ("director", Object.FindFirstObjectByType<Director>()), ("crossing", Object.FindFirstObjectByType<Crossing>()), ("wake", Object.FindFirstObjectByType<WakeOnTheShore>()),
                ("lamplighter", Object.FindFirstObjectByType<Lamplighter>(FindObjectsInactive.Include)), ("echo", Object.FindFirstObjectByType<Echo>(FindObjectsInactive.Include)),
                ("pack", Object.FindFirstObjectByType<Pack>(FindObjectsInactive.Include)), ("stag", Object.FindFirstObjectByType<Stag>(FindObjectsInactive.Include)),
                ("hill", Object.FindFirstObjectByType<MossGiant>(FindObjectsInactive.Include)), ("left", left), ("picture", picture), ("lines", lines));
            return night;
        }

        static Texture2D Photo()
        {
            const string path = Art + "/WatchPhoto.jpg";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (!importer.isReadable || importer.mipmapEnabled)
            {
                importer.isReadable = true; // the night is written on it
                importer.mipmapEnabled = false;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static NightWatch Watch(Transform screen)
        {
            RectTransform panel = ChapterSetup.Corner(screen, "Her clock", Vector2.one, new Vector2(-170f, -92f), new Vector2(280f, 140f));
            var all = ChapterSetup.Faded(panel);
            Color faint = new Color(RecorderSetup.Bone.r, RecorderSetup.Bone.g, RecorderSetup.Bone.b, 0.85f);
            var dial = RecorderSetup.Panel("Dial", panel, new Vector2(92f, 14f), new Vector2(82f, 82f));
            Line(dial, "Rim", faint).Drawn(Circle(37f), 2.4f);
            for (int i = 0; i < 12; i++)
            {
                Vector2 way = new Vector2(Mathf.Sin(i * Mathf.PI / 6f), Mathf.Cos(i * Mathf.PI / 6f));
                Line(dial, "Hour", faint).Drawn(new[] { way * (i % 3 == 0 ? 27f : 31f), way * 34f }, i % 3 == 0 ? 2.6f : 1.6f);
            }
            var hour = RecorderSetup.Panel("Hour hand", dial, Vector2.zero, new Vector2(82f, 82f));
            Line(hour, "Hand", RecorderSetup.Bone).Drawn(new[] { new Vector2(0f, -4f), new Vector2(0f, 17f) }, 4f);
            var minute = RecorderSetup.Panel("Minute hand", dial, Vector2.zero, new Vector2(82f, 82f));
            Line(minute, "Hand", RecorderSetup.Bone).Drawn(new[] { new Vector2(0f, -6f), new Vector2(0f, 28f) }, 2.4f);
            var words = RecorderSetup.Lettering("The time", panel, new Vector2(-66f, 26f), new Vector2(210f, 15f), RecorderSetup.Bone, 1f, 1f);
            var round = RecorderSetup.Lettering("The round", panel, new Vector2(-66f, 2f), new Vector2(210f, 12f), RecorderSetup.Mustard, 1f, 1f);
            HandLettering[] numbers = Enumerable.Range(0, NightPlan.Keys).Select(i =>
            {
                var number = RecorderSetup.Lettering("Key " + (i + 1), panel, new Vector2(16f + i * 23f, -46f), new Vector2(20f, 18f), RecorderSetup.Mustard, 0.5f, 1.3f);
                number.Words = (i + 1).ToString();
                return number;
            }).ToArray();
            var watch = panel.gameObject.AddComponent<NightWatch>();
            RecorderSetup.Wire(watch, ("all", all), ("hour", hour), ("minute", minute), ("words", words), ("round", round), ("numbers", numbers));
            var data = new SerializedObject(watch);
            data.FindProperty("burning").colorValue = RecorderSetup.Mustard;
            data.FindProperty("done").colorValue = new Color(0.55f, 0.55f, 0.52f, 0.35f);
            data.ApplyModifiedPropertiesWithoutUndo();
            return watch;
        }

        static PencilLine Line(Transform on, string name, Color colour)
        {
            var line = RecorderSetup.Panel(name, on, Vector2.zero, new Vector2(82f, 82f)).gameObject.AddComponent<PencilLine>();
            line.color = colour;
            line.raycastTarget = false;
            return line;
        }

        static Vector2[] Circle(float radius) =>
            Enumerable.Range(0, 41).Select(i => new Vector2(Mathf.Sin(i / 40f * 6.45f), Mathf.Cos(i / 40f * 6.45f)) * (radius * (1f + 0.02f * Mathf.Sin(i * 0.5f)))).ToArray();

        /// <summary>The photograph on the right, three lines on the left over the list to choose from.</summary>
        static (CanvasGroup, RawImage, HandLettering[]) WhatIsLeft(Transform screen)
        {
            var panel = RecorderSetup.Panel("What is left of the night", screen, Vector2.zero, Vector2.zero);
            panel.anchorMin = Vector2.zero;
            panel.anchorMax = Vector2.one;
            panel.SetSiblingIndex(screen.Find("List").GetSiblingIndex());
            var sheet = RecorderSetup.Panel("The clock", panel, new Vector2(-330f, 6f), new Vector2(518f, 647.5f));
            sheet.anchorMin = sheet.anchorMax = new Vector2(1f, 0.5f);
            sheet.localRotation = Quaternion.Euler(0f, 0f, -1.4f);
            var picture = sheet.gameObject.AddComponent<RawImage>();
            picture.raycastTarget = false;
            HandLettering[] lines = new[] { (170f, 34f, RecorderSetup.Bone), (112f, 20f, RecorderSetup.Mustard), (78f, 20f, RecorderSetup.Mustard) }.Select(l =>
            {
                var words = RecorderSetup.Lettering("Line", panel, new Vector2(390f, l.Item1), new Vector2(640f, l.Item2), l.Item3, 0f, 1f);
                words.rectTransform.anchorMin = words.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                return words;
            }).ToArray();
            return (ChapterSetup.Faded(panel), picture, lines);
        }
    }
}
