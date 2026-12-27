using System.IO;
using System.Linq;
using Unity.Cinemachine;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using Yarn.Unity;

namespace Drawdown.EditorTools
{
    /// <summary>Puts the story into the street: Odell's loudspeaker, what Elias left behind, the chapel bell, the talks, and everything written on the screen.</summary>
    static class ChapterSetup
    {
        const string Art = "Assets/_Project/Art/Story";
        const string Script = "Assets/_Project/Dialogue/Drawdown.yarnproject";
        static readonly Vector3 Ledge = new Vector3(9.27f, 1.2f, 61.7f);      // the counter where they used to sell ferry tickets
        static readonly Vector3 Doorstep = new Vector3(-10.15f, 0.37f, 11.82f), Wall = new Vector3(-10.5f, 1.66f, 12.52f);

        static float Ground(float z) => GreyboxStreetBuilder.GroundY(z);

        // ---- things ----

        /// <summary>On the old ticket counter, so that everybody on the road can hear him.</summary>
        public static void Loudspeaker(Transform corner)
        {
            Physics.SyncTransforms();
            var above = new Vector3(Ledge.x, Ground(58f) + 0.48f + Ledge.y + 0.5f, Ledge.z);
            if (!Physics.Raycast(above, Vector3.down, out RaycastHit ledge, 1f)) throw new System.InvalidOperationException("There is no counter to put the loudspeaker on");
            var it = Model("Loudspeaker", corner, Town.PellLake);
            it.transform.SetPositionAndRotation(ledge.point, Quaternion.Euler(0f, -84f, 0f));
            it.name = "Odell's loudspeaker";
        }

        /// <summary>A set that is still switched on, a stool, and a notice beside the door.</summary>
        public static void LeftBehind(Transform town)
        {
            Physics.SyncTransforms();
            float yard = Ground(10f) + 0.32f;
            var set = Model("OldSet", town, Town.LowTown);
            set.name = "The set on the doorstep";
            set.transform.SetPositionAndRotation(OnTo(town, new Vector3(Doorstep.x, yard + Doorstep.y + 0.4f, Doorstep.z), Vector3.down).point, Quaternion.Euler(0f, 68f, 0f));
            GreyboxStreetBuilder.PointLight(town, "The light of its dial", set.transform.position + new Vector3(0.45f, 0.35f, 0.05f), GreyboxStreetBuilder.Green, 1.3f, 2.4f);
            var stool = Model("Stool", town, Town.LowTown);
            stool.name = "Where he sat";
            stool.transform.SetPositionAndRotation(new Vector3(-9.95f, yard, 13.35f), Quaternion.Euler(0f, 23f, 0f));

            RaycastHit wall = OnTo(town, new Vector3(Wall.x + 1f, yard + Wall.y, Wall.z), Vector3.left);
            var notice = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(notice.GetComponent<Collider>());
            notice.name = "The notice";
            notice.transform.SetParent(town, false);
            notice.transform.SetPositionAndRotation(wall.point + Vector3.right * 0.03f, Quaternion.Euler(0f, -90f, 1.6f)); // a quad is seen from behind
            notice.transform.localScale = new Vector3(0.36f, 0.51f, 1f);
            var paper = PellLakeArt.MaterialAt(Art + "/Notice.mat", Shader.Find("Drawdown/Lifelike"));
            paper.SetTexture("_BaseMap", Picture());
            paper.SetTexture("_BumpMap", Bumps("Notice"));
            paper.SetFloat("_Cutoff", 0.5f);
            paper.SetFloat("_Smoothness", 0.22f);
            paper.SetFloat("_World", (float)Town.LowTown);
            paper.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
            EditorUtility.SetDirty(paper);
            notice.GetComponent<MeshRenderer>().sharedMaterial = paper;
            notice.AddComponent<Usable>();
        }

        static RaycastHit OnTo(Transform town, Vector3 from, Vector3 way)
        {
            var hits = Physics.RaycastAll(from, way, 3f).Where(h => h.collider.transform.IsChildOf(town)).OrderBy(h => h.distance).ToArray();
            if (hits.Length == 0) throw new System.InvalidOperationException("Nothing of Low Town is at " + from);
            return hits[0];
        }

        internal static GameObject Model(string name, Transform parent, Town town, string folder = Art)
        {
            string path = folder + "/" + name + ".fbx";
            var importer = (ModelImporter)AssetImporter.GetAtPath(path) ?? throw new FileNotFoundException("Run ArtSource/Blender/story_props.py first", path);
            if (importer.materialImportMode != ModelImporterMaterialImportMode.None || importer.importAnimation)
            {
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.importAnimation = false;
                importer.animationType = ModelImporterAnimationType.None;
                importer.addCollider = false;
                importer.SaveAndReimport();
            }
            var paint = PellLakeArt.MaterialAt(folder + "/" + name + ".mat", Shader.Find("Drawdown/Lifelike"));
            bool holes = File.Exists(folder + "/" + name + ".png"); // leaves, and crates one can look through
            paint.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(folder + "/" + name + (holes ? ".png" : ".jpg")));
            if (holes)
            {
                var leaves = (TextureImporter)AssetImporter.GetAtPath(folder + "/" + name + ".png");
                if (!leaves.mipMapsPreserveCoverage)
                {
                    leaves.mipMapsPreserveCoverage = true;
                    leaves.alphaTestReferenceValue = 0.45f;
                    leaves.SaveAndReimport();
                }
                paint.SetFloat("_Cutoff", 0.45f);
                paint.SetFloat("_Sides", (float)UnityEngine.Rendering.CullMode.Off);
                paint.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
            }
            paint.SetTexture("_BumpMap", Bumps(name, folder));
            var made = (TextureImporter)AssetImporter.GetAtPath(folder + "/" + name + "_Made.jpg");
            if (made.sRGBTexture)
            {
                made.sRGBTexture = false;
                made.SaveAndReimport();
            }
            paint.SetTexture("_MadeMap", AssetDatabase.LoadAssetAtPath<Texture2D>(folder + "/" + name + "_Made.jpg"));
            paint.SetFloat("_Made", 1f);
            paint.EnableKeyword("_MADE");
            paint.SetFloat("_Smoothness", 1f);
            paint.SetFloat("_World", (float)town);
            EditorUtility.SetDirty(paint);

            var it = new GameObject(name);
            var shape = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), it.transform);
            var parts = shape.GetComponentsInChildren<MeshRenderer>();
            var bounds = parts[0].bounds; // measured before it goes anywhere, so that the world's numbers are also its own
            foreach (var part in parts)
            {
                part.sharedMaterials = part.sharedMaterials.Select(_ => paint).ToArray();
                bounds.Encapsulate(part.bounds);
            }
            it.transform.SetParent(parent, false);
            var solid = it.AddComponent<BoxCollider>();
            solid.center = bounds.center;
            solid.size = folder == Art ? Vector3.Min(bounds.size, new Vector3(0.7f, 0.6f, 0.4f)) : bounds.size; // nobody bumps into an aerial
            return it;
        }

        static Texture2D Bumps(string name, string folder = Art)
        {
            string path = folder + "/" + name + "_Normal.jpg";
            var how = (TextureImporter)AssetImporter.GetAtPath(path);
            if (how.textureType != TextureImporterType.NormalMap)
            {
                how.textureType = TextureImporterType.NormalMap;
                how.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Texture2D Picture()
        {
            string path = Art + "/Notice.png";
            var how = (TextureImporter)AssetImporter.GetAtPath(path);
            if (!how.alphaIsTransparency || how.npotScale != TextureImporterNPOTScale.None)
            {
                how.alphaIsTransparency = true;
                how.npotScale = TextureImporterNPOTScale.None;
                how.mipMapsPreserveCoverage = true;
                how.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // ---- the chapter ----

        public static void Add(GameObject wren)
        {
            var root = new GameObject("The story");
            var chapter = root.AddComponent<Chapter>();
            var people = Object.FindObjectsByType<Townsperson>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Townsperson odell = people.Single(p => p.name == "Odell"), ada = people.Single(p => p.name == "Ada");
            var notice = Object.FindObjectsByType<Usable>(FindObjectsSortMode.None).Single(u => u.name == "The notice");
            var odellTalks = odell.gameObject.AddComponent<Usable>();
            var adaTalks = ada.gameObject.AddComponent<Usable>();
            var crossing = Object.FindFirstObjectByType<Crossing>();
            var score = Object.FindFirstObjectByType<Score>();

            var handy = wren.AddComponent<Handy>();
            RecorderSetup.Wire(Object.FindFirstObjectByType<WeaponHud>(), ("handy", handy));
            RecorderSetup.Wire(Object.FindFirstObjectByType<RideHud>(), ("handy", handy));

            // What can be heard, and kept.
            var poem = RecorderSetup.Cue("TheVoice", "A MAN READING", 34f, Enumerable.Range(1, Broadcast.Poem.Length).Select(i => "Story/Voice" + i).ToArray());
            var tune = RecorderSetup.MadeIn(Town.PellLake, RecorderSetup.Cue("OdellsTune", "ODELL'S TUNE", 34f, "Story/OdellsTune"));
            var paper = RecorderSetup.Cue("Paper", "PAPER", 16f, "Story/Tear");
            var bell = AssetDatabase.LoadAssetAtPath<SoundCue>("Assets/_Project/Audio/Recordings/ChapelBell.asset");
            EveningSetup.Cues();
            RefillSetup.Cues();
            var sounds = AssetDatabase.FindAssets("t:SoundCue").Select(id => AssetDatabase.LoadAssetAtPath<SoundCue>(AssetDatabase.GUIDToAssetPath(id))).OrderBy(c => c.name).ToArray();

            var station = Speaker(root.transform, "The voice at the radio station", GameObject.Find("Odell's loudspeaker").transform.position + Vector3.up * 0.2f, poem, wren, 3f, 42f);
            var cottage = Speaker(root.transform, "The voice on the doorstep", GameObject.Find("The set on the doorstep").transform.position + Vector3.up * 0.2f, poem, wren, 6f, 75f);
            var tower = RecorderSetup.Source("The bell of the old chapel", root.transform, 14f, 160f, 0.9f);
            tower.transform.position = new Vector3(-13.2f, GreyboxStreetBuilder.LakebedY + 0.05f, 190.2f);
            tower.gameObject.AddComponent<AudioReverbFilter>().reverbPreset = AudioReverbPreset.Mountains;
            var toll = tower.gameObject.AddComponent<Toll>();
            RecorderSetup.Wire(toll, ("bell", bell), ("source", tower));

            var mud = Place(root.transform, "Out on the mud", new Vector3(0f, GreyboxStreetBuilder.LakebedY, 111f), 0f);
            var returns = new[]
            {
                Place(root.transform, "At the start", wren.transform.position, 0f),
                Place(root.transform, "Outside the radio station", new Vector3(4.6f, Ground(59f) + 0.2f, 59f), 0f),
                Place(root.transform, "Beside the thin place", new Vector3(1.4f, Ground(38f) + 0.1f, 38f), 180f),
                Place(root.transform, "Outside the garage", new Vector3(-4.3f, Ground(20.4f) + 0.2f, 20.4f), -110f)
            }.Concat(RefillSetup.Returns(root.transform)).ToArray();

            Transform screen = Screen(root.transform);
            var goal = Goals(screen, wren);
            var map = MapSetup.Add(wren, goal);
            var walkie = RecorderSetup.Source("Walkie-talkie", root.transform, 1f, 10f, 0.45f);
            walkie.spatialBlend = 0f;
            var ether = Everywhere(root.transform, "Its hiss", "Story/Ether", 0.05f);
            var air = Words(screen, "Over the air", 240f, 20f, 1080f, false);
            RecorderSetup.Wire(air, ("keys", walkie), ("bed", ether), ("pressed", RecorderSetup.Sound("Story/WalkieOn")), ("released", RecorderSetup.Sound("Story/WalkieOff")));
            var photograph = Hands(screen, "A photograph in her hands", 0.55f, new Vector2(0f, 118f), 1.6f, false);
            var face = Words(screen, "Face to face", 150f, 23f, 1240f, true);

            var project = AssetDatabase.LoadAssetAtPath<YarnProject>(Script) ?? throw new FileNotFoundException("There is no script", Script);
            var overTheAir = Runner(root.transform, "Over the air", project, air);
            var facing = Runner(root.transform, "Face to face", project, face);

            var talkView = View(root.transform, "Over their shoulders", 50, 36f);
            var shoulders = talkView.gameObject.AddComponent<FaceToFace>();
            RecorderSetup.Wire(shoulders, ("view", talkView));

            float bed = GreyboxStreetBuilder.LakebedY;
            var titleView = View(root.transform, "The lake before it begins", 100, 42f);
            titleView.gameObject.AddComponent<Drift>().Configure(new Vector3(9f, bed + 5.2f, 124f), new Vector3(-7f, bed + 3.4f, 138f), new Vector3(-31.8f, bed + 5.4f, 190f), new Vector3(-27f, bed + 5.8f, 196f), 70f);

            // From the back to the front of the screen.
            var nothing = Dark(screen, "No light at all", 1f);
            var veil = Dark(screen, "Veil", 0.62f);
            Keys(veil.transform);
            var page = Hands(screen, "A page in her hands", 0.8f, Vector2.zero, -1.2f, true);
            var black = Dark(screen, "Black", 1f);
            var title = Title(screen);
            var (card, cardLines) = Card(screen);
            var (date, dateLines) = Date(screen);
            var menu = List(screen, root.transform);
            RecorderSetup.Wire(menu, ("above", title.GetComponent<RectTransform>()));

            var microphone = EchoSetup.Ask(screen, menu);
            var settings = menu.gameObject.AddComponent<SettingsPage>();
            RecorderSetup.Wire(settings, ("menu", menu), ("microphone", microphone), ("brightness", LowTownSetup.Volume("As bright as the player likes it", root.transform, 10f, "Brightness", profile => profile.Add<LiftGammaGain>(true), 1f)));

            RecorderSetup.Wire(chapter, ("kids", WhoIsIt(menu, root.transform, wren)));

            var hands = RecorderSetup.Source("Her hands", root.transform, 1f, 10f, 0.7f);
            hands.spatialBlend = 0f;
            var ending = End(root.transform, bell);
            var thursday = EveningSetup.Add(root.transform, screen, wren, people, nothing);
            var friday = RefillSetup.Add(root.transform, wren, people, nothing, ending);

            RecorderSetup.Wire(chapter, ("wren", wren.GetComponent<PlayerMotor>()), ("recorder", Object.FindFirstObjectByType<TapeRecorder>()), ("crossing", crossing),
                ("wake", Object.FindFirstObjectByType<WakeOnTheShore>()), ("score", score), ("odell", odell), ("ada", ada), ("odellTalks", odellTalks), ("adaTalks", adaTalks), ("notice", notice),
                ("station", station), ("cottage", cottage), ("chapel", toll), ("bell", bell), ("tune", tune), ("paper", paper), ("sounds", sounds), ("mud", mud), ("returns", returns),
                ("overTheAir", overTheAir), ("facing", facing), ("air", air), ("face", face), ("shoulders", shoulders),
                ("game", GameScreen()), ("map", map), ("title", title), ("page", page), ("photograph", photograph), ("black", black), ("card", card), ("cardLines", cardLines), ("evening", date), ("eveningLines", dateLines), ("thursday", thursday), ("friday", friday), ("veil", veil), ("goal", goal), ("heard", Object.FindFirstObjectByType<SpeechHud>()), ("menu", menu), ("titleView", titleView), ("ending", ending),
                ("hands", hands), ("roll", Object.FindFirstObjectByType<Roll>()), ("director", Object.FindFirstObjectByType<Director>()), ("radio", Object.FindFirstObjectByType<Static>()), ("echo", Object.FindFirstObjectByType<Echo>()), ("tenant", Object.FindFirstObjectByType<Tenant>()), ("pack", Object.FindFirstObjectByType<Pack>()), ("microphone", microphone), ("settings", settings), ("unfold", RecorderSetup.Sound("Story/Unfold")), ("tear", RecorderSetup.Sound("Story/Tear")));

            RecorderSetup.Wire(chapter, ("club", RangeSetup.Screen(screen, root.transform, goal)), ("night", NightSetup.Connect(screen, root.transform, wren)), ("shop", MoneySetup.Screen(screen, root.transform)),
                ("hunt", Object.FindFirstObjectByType<Hunt>()), ("rounds", Object.FindFirstObjectByType<LamplighterRounds>()));
            MoneySetup.Count(wren.GetComponent<Purse>());
            HuntSetup.Screen(Object.FindFirstObjectByType<Hunt>(), root.transform);
            Paper(chapter, "noticeSheet", Picture(), new Vector2(608f, 860f), "TAKE IT");
            Object.FindFirstObjectByType<CinemachineBrain>().DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, 1.1f);
        }

        /// <summary>Where the player says who they want to be.</summary>
        static KidPage WhoIsIt(Menu menu, Transform root, GameObject wren)
        {
            var view = View(root, "Before whoever was chosen", 120, 34f);
            var lamp = new GameObject("A light to see them by").AddComponent<Light>();
            lamp.transform.SetParent(root, false);
            lamp.type = LightType.Spot;
            lamp.color = new Color(1f, 0.93f, 0.84f);
            lamp.intensity = 9f;
            lamp.range = 7f;
            lamp.spotAngle = 62f;
            lamp.innerSpotAngle = 20f;
            lamp.shadows = LightShadows.None;
            var page = menu.gameObject.AddComponent<KidPage>();
            RecorderSetup.Wire(page, ("menu", menu), ("body", wren.GetComponentInChildren<WrenBody>()), ("view", view), ("lamp", lamp));
            return page;
        }

        static Transform Place(Transform parent, string name, Vector3 at, float yaw)
        {
            var place = new GameObject(name).transform;
            place.SetParent(parent, false);
            place.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            return place;
        }

        internal static AudioSource Everywhere(Transform parent, string name, string clip, float volume)
        {
            var source = RecorderSetup.Source(name, parent, 1f, 10f, volume);
            source.spatialBlend = 0f;
            source.clip = RecorderSetup.Sound(clip);
            source.loop = true;
            return source;
        }

        static Broadcast Speaker(Transform parent, string name, Vector3 at, SoundCue poem, GameObject wren, float nearest, float furthest)
        {
            var voice = RecorderSetup.Source(name, parent, nearest, furthest, 1f);
            voice.transform.position = at;
            var ether = RecorderSetup.Source("What lies under it", voice.transform, nearest * 0.6f, furthest * 0.5f, 0.2f);
            ether.clip = RecorderSetup.Sound("Story/Ether");
            ether.loop = true;
            var it = voice.gameObject.AddComponent<Broadcast>();
            RecorderSetup.Wire(it, ("poem", poem), ("voice", voice), ("ether", ether), ("searching", RecorderSetup.Sound("Story/Searching")), ("wren", wren.transform));
            return it;
        }

        static DialogueRunner Runner(Transform parent, string name, YarnProject project, Talk talk)
        {
            var runner = new GameObject("Talks " + name.ToLowerInvariant()).AddComponent<DialogueRunner>();
            runner.transform.SetParent(parent, false);
            RecorderSetup.Wire(runner, ("yarnProject", project), ("variableStorage", runner.gameObject.AddComponent<InMemoryVariableStorage>()), ("dialoguePresenters", new Object[] { talk }));
            var settings = new SerializedObject(runner);
            settings.FindProperty("verboseLogging").boolValue = false;
            settings.ApplyModifiedPropertiesWithoutUndo();
            return runner;
        }

        internal static CinemachineCamera View(Transform parent, string name, int priority, float wide)
        {
            var view = new GameObject(name).AddComponent<CinemachineCamera>();
            view.transform.SetParent(parent, false);
            view.Priority = priority;
            view.Lens.FieldOfView = wide;
            view.Lens.FarClipPlane = 400f;
            return view;
        }

        static Ending End(Transform root, SoundCue bell)
        {
            var parent = GreyboxStreetBuilder.Group("The last lamps", root);
            var poles = GameObject.Find("Streetlamps").GetComponentsInChildren<MeshRenderer>().Where(r => r.transform.root != r.transform && r.sharedMaterials.Any(m => m != null && m.name == "Glow")).OrderByDescending(r => r.bounds.center.z).ToArray();
            var lamps = GameObject.Find("Streetlamps").GetComponentsInChildren<Light>().OrderByDescending(l => l.transform.position.z).ToArray();
            if (poles.Length != lamps.Length) throw new System.InvalidOperationException($"{lamps.Length} lamps burn on {poles.Length} poles");

            // The two of them in the middle of the road outside Ada's house, looking down to the lake. No car comes at this hour.
            float z = 15f, y = Ground(z) + 0.03f;
            var view = View(parent, "Down the road", 60, 40f);
            view.transform.position = new Vector3(0.4f, Ground(10.2f) + 1.72f, 10.2f);
            view.transform.rotation = Quaternion.LookRotation(new Vector3(-4.8f, Ground(60f) + 3.6f, 60f) - view.transform.position);

            var voice = RecorderSetup.Source("The last verse", parent, 1f, 10f, 0.9f);
            voice.spatialBlend = 0f;
            var toll = RecorderSetup.Source("The bell, one more time", parent, 1f, 10f, 0.5f);
            toll.spatialBlend = 0f;
            var catches = RecorderSetup.Source("A lamp catches", parent, 9f, 140f, 1f);
            catches.spatialBlend = 0.7f;
            var ending = parent.gameObject.AddComponent<Ending>();
            RecorderSetup.Wire(ending, ("lamps", lamps), ("poles", poles), ("green", PellLakeArt.Paint("OldGlow", Town.PellLake)), ("amber", PellLakeArt.Paint("Glow", Town.PellLake)), ("view", view),
                ("wrenStands", Place(parent, "Wren stands here", new Vector3(1.75f, y, z), -4f)), ("adaStands", Place(parent, "Ada stands here", new Vector3(0.85f, y, z + 0.3f), 2f)),
                ("voice", voice), ("bell", toll), ("catches", catches), ("toll", bell.clips[0]), ("lastVerse", RecorderSetup.Sound("Story/VoiceLast")), ("catching", RecorderSetup.Sound("Story/LampCatches")),
                ("rounds", Object.FindFirstObjectByType<LamplighterRounds>()));
            Colours(ending, ("ofOldPell", GreyboxStreetBuilder.Green));
            return ending;
        }

        // ---- the screen ----

        static Transform Screen(Transform parent)
        {
            var screen = new GameObject("Story screen", typeof(Canvas), typeof(CanvasScaler));
            screen.transform.SetParent(parent, false);
            var canvas = screen.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 5;
            FingerSetup.Fit(screen.GetComponent<CanvasScaler>());
            return screen.transform;
        }

        /// <summary>Everything the game itself writes on the screen, so that it can be taken away while somebody talks.</summary>
        static CanvasGroup GameScreen()
        {
            var screen = Object.FindFirstObjectByType<TapeHud>().gameObject;
            return screen.TryGetComponent(out CanvasGroup group) ? group : screen.AddComponent<CanvasGroup>();
        }

        internal static RectTransform Corner(Transform screen, string name, Vector2 anchor, Vector2 at, Vector2 size)
        {
            var panel = RecorderSetup.Panel(name, screen, at, size);
            panel.anchorMin = panel.anchorMax = anchor;
            return panel;
        }

        internal static CanvasGroup Faded(RectTransform panel)
        {
            var group = panel.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            return group;
        }

        static GoalHud Goals(Transform screen, GameObject wren)
        {
            var panel = Corner(screen, "What she wants to do", new Vector2(0f, 1f), new Vector2(480f, -74f), new Vector2(840f, 60f));
            var shade = Shade(panel);
            var words = RecorderSetup.Lettering("Goal", panel, new Vector2(0f, 10f), new Vector2(840f, 21f), RecorderSetup.Bone, 0f, 1.0f);
            var below = RecorderSetup.Lettering("Goal, second row", panel, new Vector2(0f, -20f), new Vector2(840f, 21f), RecorderSetup.Bone, 0f, 1.0f);
            var away = RecorderSetup.Lettering("How far", panel, new Vector2(0f, -20f), new Vector2(840f, 21f), RecorderSetup.Mustard, 0f, 1.0f);
            var key = RecorderSetup.Lettering("Key", panel, new Vector2(-392f, -22f), new Vector2(56f, 13f), RecorderSetup.Mustard, 0f, 1.1f);
            key.Words = "TAB";
            var hint = RecorderSetup.Lettering("Hint", panel, new Vector2(-255f, -22f), new Vector2(200f, 12f), RecorderSetup.Bone, 0f, 0.95f);
            hint.Words = "LOOK IT UP AGAIN";
            shade.Behind(new[] { words, below, away, key, hint });
            var over = RecorderSetup.Panel("Where that is", screen, Vector2.zero, Vector2.zero);
            over.anchorMin = Vector2.zero;
            over.anchorMax = Vector2.one;
            var ring = RecorderSetup.Panel("Ring", over, Vector2.zero, new Vector2(58f, 54f));
            var drawn = ring.gameObject.AddComponent<RingDrawn>();
            drawn.color = RecorderSetup.Mustard;
            drawn.raycastTarget = false;
            var far = RecorderSetup.Lettering("Far", ring, new Vector2(0f, -44f), new Vector2(110f, 14f), RecorderSetup.Bone, 0.5f, 1f);
            var pencil = RecorderSetup.Source("Her pencil", screen.parent, 1f, 10f, 0.32f);
            pencil.spatialBlend = 0f;
            var goal = panel.gameObject.AddComponent<GoalHud>();
            RecorderSetup.Wire(goal, ("all", Faded(panel)), ("mark", Faded(over)), ("words", words), ("below", below), ("far", far), ("away", away), ("key", key), ("hint", hint), ("ring", ring), ("pencil", pencil), ("wren", wren.transform),
                ("writing", Enumerable.Range(1, 3).Select(i => RecorderSetup.Sound("Story/Pencil" + i)).ToArray()));
            return goal;
        }

        /// <summary>Something dark that lies behind words which stand on whatever the picture shows. Made before them, so that it is behind.</summary>
        internal static WordShade Shade(Transform panel) => RecorderSetup.Panel("Dark behind it", panel, Vector2.zero, Vector2.zero).gameObject.AddComponent<WordShade>();

        const float SpeechEdge = 44f, SpeechDark = 0.66f;

        /// <summary>The same for what is said. That can be anywhere in the picture, so it is thinner.</summary>
        internal static void Darken(WordShade shade, params HandLettering[] rows) => shade.Behind(rows, SpeechEdge, SpeechDark);

        static Talk Words(Transform screen, string name, float up, float tall, float wide, bool waits)
        {
            var panel = Corner(screen, name, new Vector2(0.5f, 0f), new Vector2(0f, up), new Vector2(wide, 110f));
            WordShade behindWords = Shade(panel), behindAnswers = Shade(panel);
            var who = RecorderSetup.Lettering("Who", panel, new Vector2(0f, 46f), new Vector2(500f, tall * 0.76f), RecorderSetup.Mustard, 0.5f, 1.1f);
            var rows = Enumerable.Range(0, 3).Select(i => RecorderSetup.Lettering("Row " + (i + 1), panel, new Vector2(0f, 12f - i * tall * 1.62f), new Vector2(wide, tall), RecorderSetup.Bone, 0.5f, 0.95f)).ToArray();
            var numbers = new HandLettering[3];
            var choices = new HandLettering[3];
            for (int i = 0; i < 3; i++)
            {
                float y = 196f - i * 40f;
                numbers[i] = RecorderSetup.Lettering("Number " + (i + 1), panel, new Vector2(-190f, y), new Vector2(24f, 21f), RecorderSetup.Mustard, 0.5f, 1.15f);
                choices[i] = RecorderSetup.Lettering("Choice " + (i + 1), panel, new Vector2(100f, y), new Vector2(520f, 21f), RecorderSetup.Bone, 0f, 1f);
            }
            Darken(behindWords, rows.Prepend(who).ToArray());
            Darken(behindAnswers, numbers.Concat(choices).ToArray());
            var talk = panel.gameObject.AddComponent<Talk>();
            RecorderSetup.Wire(talk, ("all", Faded(panel)), ("who", who), ("rows", rows), ("numbers", numbers), ("choices", choices));
            if (waits) RecorderSetup.Wire(talk, ("more", RecorderSetup.Lettering("More", panel, new Vector2(0f, -66f), new Vector2(110f, 16f), RecorderSetup.Mustard, 0.5f, 1.15f)));
            Colours(talk, ("plain", RecorderSetup.Bone), ("chosen", RecorderSetup.Mustard));
            var settings = new SerializedObject(talk);
            settings.FindProperty("waits").boolValue = waits;
            settings.ApplyModifiedPropertiesWithoutUndo();
            return talk;
        }

        static RectTransform Whole(Transform screen, string name)
        {
            var panel = RecorderSetup.Panel(name, screen, Vector2.zero, Vector2.zero);
            panel.anchorMin = Vector2.zero;
            panel.anchorMax = Vector2.one;
            return panel;
        }

        internal static CanvasGroup Dark(Transform screen, string name, float thick)
        {
            var panel = Whole(screen, name);
            var image = panel.gameObject.AddComponent<Image>();
            image.color = new Color(0.012f, 0.028f, 0.024f, thick);
            image.raycastTarget = false;
            return Faded(panel);
        }

        /// <summary>Which key does what, on the right, where the list to choose from is not.</summary>
        static void Keys(Transform veil)
        {
            var panel = RecorderSetup.Panel("Keys", veil, new Vector2(380f, 96f), new Vector2(620f, 500f));
            panel.gameObject.AddComponent<KeyList>();
            for (int i = 0; i < KeyList.Lines.Length; i++)
            {
                float y = 236f - i * 33f;
                RecorderSetup.Lettering("Key " + (i + 1), panel, new Vector2(-180f, y), new Vector2(210f, 16f), RecorderSetup.Mustard, 1f, 1.1f).Words = KeyList.Lines[i].Key;
                RecorderSetup.Lettering("Does " + (i + 1), panel, new Vector2(110f, y), new Vector2(320f, 16f), RecorderSetup.Bone, 0f, 1f).Words = KeyList.Lines[i].Does;
            }
        }

        /// <summary>Something flat, held up in front of a darker world.</summary>
        static Held Hands(Transform screen, string name, float dark, Vector2 at, float lean, bool sheTakesIt)
        {
            var group = Dark(screen, name, dark);
            var sheet = RecorderSetup.Panel("Sheet", group.transform, at, new Vector2(608f, 860f));
            sheet.localRotation = Quaternion.Euler(0f, 0f, lean);
            var picture = sheet.gameObject.AddComponent<RawImage>();
            picture.color = new Color(0.90f, 0.93f, 0.88f);
            picture.raycastTarget = false;
            var held = group.gameObject.AddComponent<Held>();
            RecorderSetup.Wire(held, ("all", group), ("picture", picture));
            if (!sheTakesIt) return held;
            var key = RecorderSetup.Lettering("Key", group.transform, new Vector2(420f, -420f), new Vector2(104f, 21f), RecorderSetup.Mustard, 1f, 1.15f);
            var hint = RecorderSetup.Lettering("Hint", group.transform, new Vector2(640f, -420f), new Vector2(300f, 18f), RecorderSetup.Bone, 0f, 1f);
            RecorderSetup.Wire(held, ("key", key), ("hint", hint));
            return held;
        }

        internal static void Paper(Component on, string field, Texture picture, Vector2 size, string hint)
        {
            var data = new SerializedObject(on);
            var sheet = data.FindProperty(field);
            sheet.FindPropertyRelative("picture").objectReferenceValue = picture;
            sheet.FindPropertyRelative("size").vector2Value = size;
            sheet.FindPropertyRelative("hint").stringValue = hint;
            data.ApplyModifiedPropertiesWithoutUndo();
        }

        static CanvasGroup Title(Transform screen)
        {
            var panel = Whole(screen, "Title");
            panel.gameObject.AddComponent<FromTheEdge>();
            var name = RecorderSetup.Lettering("Name", panel, new Vector2(480f, -66f), new Vector2(820f, 112f), RecorderSetup.Bone, 0f, 0.82f);
            name.Words = "DRAWDOWN";
            var when = RecorderSetup.Lettering("When", panel, new Vector2(480f, -154f), new Vector2(820f, 19f), RecorderSetup.Mustard, 0f, 1f);
            when.Words = "PELL LAKE, OCTOBER 1987";
            // The mist over the lake is as bright as the letters. Something soft and dark lies under them and under the list.
            var shade = RecorderSetup.Panel("Dark behind it", panel, new Vector2(440f, -220f), new Vector2(1300f, 720f)).gameObject.AddComponent<WordShade>();
            shade.Behind(name, 330f, 0.62f);
            shade.transform.SetAsFirstSibling();
            foreach (var line in new[] { name.rectTransform, when.rectTransform, shade.rectTransform }) line.anchorMin = line.anchorMax = new Vector2(0f, 0.5f);
            return Faded(panel);
        }

        /// <summary>Which evening it is, on a dark screen before it begins.</summary>
        static (CanvasGroup, HandLettering[]) Date(Transform screen)
        {
            var panel = Whole(screen, "Which evening it is");
            var date = RecorderSetup.Lettering("Date", panel, new Vector2(0f, -62f), new Vector2(1000f, 19f), RecorderSetup.Mustard, 0.5f, 1f);
            var name = RecorderSetup.Lettering("Name", panel, new Vector2(0f, 14f), new Vector2(1400f, 58f), RecorderSetup.Bone, 0.5f, 0.9f);
            var number = RecorderSetup.Lettering("Number", panel, new Vector2(0f, 92f), new Vector2(1000f, 19f), RecorderSetup.Mustard, 0.5f, 1f);
            return (Faded(panel), new[] { date, name, number });
        }

        static (CanvasGroup, HandLettering[]) Card(Transform screen)
        {
            var panel = Whole(screen, "End card");
            var lines = new[]
            {
                (y: 140f, tall: 40f, colour: RecorderSetup.Bone, words: "END OF CHAPTER ONE"),
                (y: 66f, tall: 16f, colour: RecorderSetup.Mustard, words: "THE POEM IS CROSSING THE BAR, BY ALFRED TENNYSON."),
                (y: 34f, tall: 16f, colour: RecorderSetup.Mustard, words: "IT WAS READ BY DAVID WALES, FOR LIBRIVOX."),
                (y: 2f, tall: 16f, colour: RecorderSetup.Mustard, words: "EVERYBODY ELSE WHO HELPED IS NAMED IN LICENSES.MD.")
            };
            var written = new HandLettering[lines.Length];
            for (int i = 0; i < lines.Length; i++)
            {
                var line = lines[i];
                var words = RecorderSetup.Lettering("Line", panel, new Vector2(580f, line.y), new Vector2(1020f, line.tall), line.colour, 0f, 1f);
                words.Words = line.words;
                words.rectTransform.anchorMin = words.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                written[i] = words;
            }
            return (Faded(panel), written.Take(3).ToArray());
        }

        internal static Menu List(Transform screen, Transform sounds, string name = "List", int many = 12, float top = -190f, float apart = 45f)
        {
            var panel = Whole(screen, name);
            panel.gameObject.AddComponent<FromTheEdge>();
            var rows = Enumerable.Range(0, many).Select(i =>
            {
                var row = RecorderSetup.Lettering("Choice " + (i + 1), panel, new Vector2(290f, top - i * apart), new Vector2(440f, 25f), RecorderSetup.Bone, 0f, 1.05f);
                row.rectTransform.anchorMin = row.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                return row;
            }).ToArray();
            HandLettering[] AtTheEnd(string sign) => Enumerable.Range(0, many).Select(i =>
            {
                var end = RecorderSetup.Lettering(sign + " " + (i + 1), panel, new Vector2(600f, top - i * apart), new Vector2(30f, 30f), RecorderSetup.Bone, 0.5f, 1.05f);
                end.rectTransform.anchorMin = end.rectTransform.anchorMax = new Vector2(0f, 0.5f);
                return end;
            }).ToArray();
            var pencil = RecorderSetup.Source("The pencil for " + name, sounds, 1f, 10f, 0.4f);
            pencil.spatialBlend = 0f;
            pencil.ignoreListenerPause = true;
            var menu = panel.gameObject.AddComponent<Menu>();
            RecorderSetup.Wire(menu, ("all", Faded(panel)), ("rows", rows), ("less", AtTheEnd("Less")), ("more", AtTheEnd("More")), ("pencil", pencil), ("stroke", RecorderSetup.Sound("Story/Stroke")));
            Colours(menu, ("plain", RecorderSetup.Bone), ("chosen", RecorderSetup.Mustard));
            var places = new SerializedObject(menu);
            places.FindProperty("top").floatValue = top;
            places.FindProperty("apart").floatValue = apart;
            places.ApplyModifiedPropertiesWithoutUndo();
            return menu;
        }

        static void Colours(Component on, params (string field, Color colour)[] list)
        {
            var data = new SerializedObject(on);
            foreach (var (field, colour) in list) data.FindProperty(field).colorValue = colour;
            data.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
