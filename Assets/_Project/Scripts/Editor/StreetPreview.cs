using System.Linq;
using System;
using System.IO;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Drawdown.EditorTools
{
    /// <summary>Renders still views of the street to PNG so the layout can be checked without pressing Play.</summary>
    public static class StreetPreview
    {
        const int WarmUpFrames = 4;

        public static void Render()
        {
            string folder = Environment.GetEnvironmentVariable("DRAWDOWN_PREVIEW_DIR");
            if (string.IsNullOrEmpty(folder)) throw new InvalidOperationException("Set DRAWDOWN_PREVIEW_DIR first.");
            Directory.CreateDirectory(folder);
            UnityEditor.ShaderUtil.allowAsyncCompilation = false;
            EditorSceneManager.OpenScene(GreyboxStreetBuilder.ScenePath);

            Shot(folder, "1_player_view", new Vector3(0.6f, 1.9f, -0.6f), new Vector3(0f, 0.6f, 12f));
            Shot(folder, "2_overview", new Vector3(-34f, 26f, -14f), new Vector3(4f, -6f, 62f));
            float h = GreyboxStreetBuilder.GroundY(42f), b = GreyboxStreetBuilder.GroundY(72f);
            Shot(folder, "4_wren_house", new Vector3(-0.5f, h + 1.8f, 41.5f), new Vector3(-12f, h + 1.7f, 49.5f));
            Shot(folder, "5_bait_shop", new Vector3(-1.5f, b + 1.8f, 71f), new Vector3(-11.5f, b + 1.6f, 78.5f));
            Shot(folder, "3_shore", new Vector3(5.5f, -3.4f, 84f), new Vector3(2f, -7f, 150f));
            Street(folder, "6_ada", new Vector2(-1f, 3.5f), new Vector2(-11f, 10.5f), 1.7f);
            Street(folder, "7_farrow", new Vector2(1f, 7f), new Vector2(12.5f, 16.5f), 3.3f);
            Street(folder, "8_archive", new Vector2(1f, 21f), new Vector2(-12.5f, 30f), 2.3f);
            Street(folder, "9_empty", new Vector2(0f, 27.5f), new Vector2(12.5f, 36f), 1.6f);
            Street(folder, "10_radio", new Vector2(-2f, 47f), new Vector2(12f, 58.5f), 2.9f);
            float lake = GreyboxStreetBuilder.LakebedY;
            Shot(folder, "11_jetty", new Vector3(-3f, lake + 1.8f, 119f), new Vector3(8.5f, lake + 2.9f, 105f));
            Shot(folder, "12_old_pell", new Vector3(1f, lake + 1.8f, 133f), new Vector3(-4f, lake + 4.5f, 185f));
            Shot(folder, "13_mercantile", new Vector3(5f, lake + 1.8f, 155f), new Vector3(14f, lake + 2.2f, 170f));
            Shot(folder, "14_chapel", new Vector3(-21f, lake + 1.8f, 174f), new Vector3(-13f, lake + 8.2f, 196f));
            Shot(folder, "15_barn", new Vector3(-20f, lake + 1.8f, 187f), new Vector3(-31f, lake + 1.8f, 202f));
            Shot(folder, "16_cottage", new Vector3(-4.5f, lake + 1.8f, 197f), new Vector3(5f, lake + 1.4f, 205.5f));
            Shot(folder, "17_houses", new Vector3(18f, lake + 1.8f, 176f), new Vector3(31f, lake + 2.6f, 188f));
            Shot(folder, "18_deck", new Vector3(9.3f, lake + 6f, 97f), new Vector3(8.9f, lake + 4.6f, 113f));
            Shot(folder, "19_weathervane", new Vector3(-15.6f, lake + 19.2f, 192f), new Vector3(-13.4f, lake + 20f, 196.5f));
            float yard = GreyboxStreetBuilder.GroundY(16f) + 0.32f;
            Shot(folder, "24_bosun", new Vector3(4.6f, yard + 1.25f, 11.4f), new Vector3(8f, yard + 0.55f, 13f));
            Country(folder);
            Places(folder);
            LowTown(folder);
            foreach (var one in UnityEngine.Object.FindObjectsByType<Vehicle>(FindObjectsSortMode.InstanceID))
            {
                Vector3 at = one.transform.position;
                float away = one.Astride ? 2.1f : 5.6f;
                Shot(folder, "110_" + one.name.ToLowerInvariant().Replace(' ', '_').Replace("'", ""), at + one.transform.rotation * new Vector3(-0.72f, 0f, 0.70f) * away + Vector3.up * (one.Astride ? 1.1f : 1.55f), at + Vector3.up * 0.6f);
            }
        }

        static void Country(string folder)
        {
            Outside(folder, "70_junction", new Vector2(-9f, -31f), new Vector2(40f, -37f), 2.5f);
            Outside(folder, "71_county_road_west", new Vector2(-58f, -36f), new Vector2(-120f, -48f), 3f);
            Outside(folder, "72_in_the_forest", new Vector2(-190f, -150f), new Vector2(-204f, -174f), 2.2f);
            Outside(folder, "73_back_lane", new Vector2(-159f, 20f), new Vector2(-150f, 50f), 2f);
            Outside(folder, "74_the_lake", new Vector2(120f, 90f), new Vector2(90f, 190f), 0.5f);
            Outside(folder, "75_dam_road", new Vector2(170f, -14f), new Vector2(182f, 26f), 2.5f);
            Outside(folder, "76_forest_edge", new Vector2(30f, 20f), new Vector2(60f, 34f), 3f);
            Before(folder, "80_filling_station", "Filling station", new Vector2(-7f, 17f), 2.4f);
            Before(folder, "81_diner", "Diner", new Vector2(8f, 12f), 2f);
            Before(folder, "82_sheriff", "Sheriff", new Vector2(8f, 14f), 2f);
            Before(folder, "83_school", "School", new Vector2(-16f, 25f), 2.5f);
            Before(folder, "84_trailer_park", "Trailer park", new Vector2(-16f, 18f), 1.5f);
            Before(folder, "85_pump_station", "Pump station", new Vector2(11f, 15f), 1.6f);
            Before(folder, "86_holt_cabin", "Holt cabin", new Vector2(8f, 13f), 1.8f);
            Before(folder, "87_marsh_house", "Marsh house", new Vector2(-8f, 14f), 1.8f);
            Before(folder, "88_kline_house", "Kline house", new Vector2(9f, 15f), 2f);
            Before(folder, "89_lake_cabin", "Lake cabin", new Vector2(8f, 12f), 1.6f);
            Outside(folder, "90_water_tower", new Vector2(-42f, -86f), new Vector2(-64f, -108f), 12f);
            Inside(folder, "91_in_the_diner", "Diner", new Vector3(5.2f, 1.75f, 2.25f), new Vector3(-3f, 1.4f, 3f));
            Inside(folder, "92_in_the_cabin", "Holt cabin", new Vector3(-2.6f, 2.15f, -1f), new Vector3(2.2f, 1.5f, 3.4f));
            Inside(folder, "93_at_the_sheriffs", "Sheriff", new Vector3(4.6f, 2f, -1f), new Vector3(-3.6f, 1.4f, 4f));
            Inside(folder, "94_in_the_shop", "Filling station", new Vector3(-0.5f, 1.8f, 3f), new Vector3(-4.2f, 1.2f, 7.8f));
            Shot(folder, "95_the_dam", new Vector3(Land.DamX + 62f, Land.DamCrest + 12f, 176f), new Vector3(Land.DamX, Land.DamCrest - 9f, 200f));
            Shot(folder, "96_on_the_dam", new Vector3(Land.DamX, Land.DamCrest + 1.7f, 124f), new Vector3(Land.DamX - 1.2f, Land.DamCrest + 1.2f, 190f));
            Outside(folder, "97_welcome", new Vector2(-442f, -73f), new Vector2(-429f, -78f), 1.6f);
            Shot(folder, "77_from_the_air", new Vector3(-150f, 95f, -190f), new Vector3(10f, -20f, 60f));
        }

        static void Places(string folder)
        {
            Outside(folder, "120_main_street", new Vector2(1f, -56f), new Vector2(-1f, -130f), 5f);
            Outside(folder, "121_main_street_back", new Vector2(-1.5f, -152f), new Vector2(1f, -80f), 4f);
            Outside(folder, "122_cinema", new Vector2(4.5f, -99f), new Vector2(-12f, -109f), 4f);
            Outside(folder, "123_hotel", new Vector2(-4f, -128f), new Vector2(14f, -146f), 5f);
            Outside(folder, "124_crossing", new Vector2(-1.5f, -147f), new Vector2(3f, -172f), 3f);
            Outside(folder, "125_shops", new Vector2(4f, -68f), new Vector2(-12f, -84f), 3f);
            Outside(folder, "126_drugstore", new Vector2(-4f, -86f), new Vector2(12f, -98f), 3f);
            Before(folder, "127_green", "Green", new Vector2(-12f, 15f), 2.4f);
            Before(folder, "128_church", "Church", new Vector2(9f, 24f), 7f);
            Before(folder, "129_houses", "House A", new Vector2(9f, 17f), 3f);
            Before(folder, "130_hospital", "Hospital", new Vector2(14f, 32f), 4f);
            Before(folder, "131_motel", "Motel", new Vector2(-19f, 22f), 2.5f);
            Before(folder, "132_fair", "Fairground", new Vector2(4f, 31f), 6f);
            Before(folder, "133_big_wheel", "Fairground", new Vector2(-6f, 26f), 7f);
            Before(folder, "134_carousel", "Fairground", new Vector2(6f, 14f), 2f);
            Before(folder, "135_farm", "Farmhouse", new Vector2(9f, 17f), 3f);
            Before(folder, "136_barn", "Barn", new Vector2(9f, 21f), 4f);
            Before(folder, "137_sawmill", "Sawmill", new Vector2(-4f, 22f), 3f);
            Before(folder, "138_cemetery", "Cemetery", new Vector2(4f, 23f), 1.4f);
            Before(folder, "139_camp_lodge", "Camp lodge", new Vector2(9f, 16f), 2.6f);
            Before(folder, "140_cabins", "Cabin 1", new Vector2(6f, 10f), 1.8f);
            Shot(folder, "141_dam_doors", new Vector3(Land.DamX - 14f, Land.Drawn(Land.DamX - 14f, 176f) + 1.75f, 176f), new Vector3(Land.DamX, -10.4f, 162f));
            Inside(folder, "150_in_the_cinema", "Cinema", new Vector3(5.5f, 1.8f, 7.6f), new Vector3(-2f, 2.6f, -12f), 0.1f);
            Inside(folder, "151_in_the_foyer", "Cinema", new Vector3(5.6f, 1.8f, 12.2f), new Vector3(-4f, 1.3f, 8.4f), 0.1f);
            Inside(folder, "152_in_the_arcade", "Arcade", new Vector3(0f, 1.8f, 6.4f), new Vector3(1f, 1.2f, -4f), 0.1f);
            Inside(folder, "153_records", "Records", new Vector3(-1.2f, 1.75f, 5f), new Vector3(-5f, 1.3f, -3f), 0.1f);
            Inside(folder, "154_barber", "Records", new Vector3(1.4f, 1.75f, 4.8f), new Vector3(6f, 1.2f, -1f), 0.1f);
            Inside(folder, "155_hardware", "Hardware", new Vector3(0f, 1.75f, 6.6f), new Vector3(1f, 1.2f, -4f), 0.1f);
            Inside(folder, "156_drugstore", "Drugstore", new Vector3(-0.6f, 1.75f, 5.6f), new Vector3(1f, 1.2f, -5f), 0.1f);
            Inside(folder, "157_launderette", "Launderette", new Vector3(0f, 1.75f, 3.2f), new Vector3(0f, 1.2f, -5f), 0.1f);
            Inside(folder, "158_authority", "Water Authority", new Vector3(0.6f, 1.8f, 6f), new Vector3(-1f, 1.2f, -4f), 0.1f);
            Inside(folder, "159_hospital_hall", "Hospital", new Vector3(3.6f, 2.1f, 8.6f), new Vector3(-3f, 1.6f, 0f));
            Inside(folder, "160_hospital_corridor", "Hospital", new Vector3(18f, 2.1f, 0.4f), new Vector3(-10f, 1.6f, 0f));
            Inside(folder, "161_ward", "Hospital", new Vector3(-15.4f, 2.0f, -0.8f), new Vector3(-20f, 1.0f, -8f));
            Inside(folder, "162_in_house_a", "House A", new Vector3(0.6f, 2.2f, 1.8f), new Vector3(-4f, 1.4f, -1.4f));
            Inside(folder, "163_motel_room", "Motel", new Vector3(-6.6f, 1.9f, 4f), new Vector3(-3.6f, 0.9f, 9f));
            Inside(folder, "164_church", "Church", new Vector3(0f, 2.2f, 6f), new Vector3(0f, 2.2f, -8f));
            Inside(folder, "165_sawmill", "Sawmill", new Vector3(-9f, 1.8f, 11f), new Vector3(4f, 1f, 7f));
            Inside(folder, "166_lodge", "Camp lodge", new Vector3(0f, 2.1f, 3f), new Vector3(3f, 1.4f, -4f));
            Shot(folder, "167_in_the_dam", new Vector3(Land.DamX + 4.6f, -9.5f, 199f), new Vector3(Land.DamX + 1.6f, -10.2f, 180f));
            Shot(folder, "168_gallery", new Vector3(Land.DamX + 1.7f, -9.6f, 180f), new Vector3(Land.DamX + 1.8f, -10f, 156f));
            Outside(folder, "169_corn", new Vector2(-434f, -148f), new Vector2(-470f, -154f), 2f);
            Outside(folder, "170_scarecrow", new Vector2(-462f, -152f), new Vector2(-467f, -154f), 1.8f);
            Shot(folder, "171_farm_from_above", new Vector3(-420f, 48f, -88f), new Vector3(-490f, 14f, -150f));
            Shot(folder, "172_town_from_above", new Vector3(70f, 62f, -28f), new Vector3(-10f, 0f, -150f));
            Inside(folder, "173_nurse", "Hospital", new Vector3(1.6f, 2f, -6f), new Vector3(0f, 1.4f, -1f));
            Inside(folder, "174_hollis", "Hardware", new Vector3(1.6f, 1.8f, -4.4f), new Vector3(3.8f, 1.2f, -6.1f), 0.1f);
        }

        /// <summary>A building from its own front yard. x is to the right of whoever comes out of the door, y is metres in front of the middle of the plot.</summary>
        static void Before(string folder, string name, string plotName, Vector2 stand, float targetHeight)
        {
            var plot = Land.Plot.Named(plotName);
            Vector2 at = plot.Centre + plot.Turned(stand);
            Shot(folder, name, new Vector3(at.x, Mathf.Max(plot.Height, Land.Drawn(at.x, at.y)) + 1.75f, at.y), new Vector3(plot.Centre.x, plot.Height + targetHeight, plot.Centre.y));
        }

        /// <summary>A view in a room, measured on the Blender model: x along the front, y up, z into the house.</summary>
        static void Inside(string folder, string name, string plotName, Vector3 from, Vector3 to, float raise = 0f)
        {
            var plot = Land.Plot.Named(plotName);
            var turn = Quaternion.Euler(0f, plot.Yaw, 0f);
            var middle = new Vector3(plot.Centre.x, plot.Height + raise, plot.Centre.y);
            Shot(folder, name, middle + turn * new Vector3(-from.x, from.y, -from.z), middle + turn * new Vector3(-to.x, to.y, -to.z));
        }

        /// <summary>A view from eye height somewhere in the country.</summary>
        static void Outside(string folder, string name, Vector2 from, Vector2 to, float targetHeight) =>
            Shot(folder, name, new Vector3(from.x, Land.Drawn(from.x, from.y) + 1.75f, from.y), new Vector3(to.x, Land.Drawn(to.x, to.y) + targetHeight, to.y));

        /// <summary>
        /// What one frame costs at 1920 x 1080 from the places where most can be seen, for High, Medium and Low. Writes one line for each place.
        /// The last number is Low in a tiny picture: that much is left for the processor when the graphics card has nothing to do.
        /// </summary>
        [UnityEditor.MenuItem("Drawdown/Measure frame cost")]
        public static void Measure()
        {
            UnityEditor.ShaderUtil.allowAsyncCompilation = false;
            EditorSceneManager.OpenScene(GreyboxStreetBuilder.ScenePath);
            Choices.UseDrawer("measuring ");
            foreach (var (name, from, to) in MeasuredFrom)
            {
                Camera camera = StandAt(name, from, to);
                var mirror = UnityEngine.Object.FindFirstObjectByType<Mirror>();
                var line = new System.Text.StringBuilder();
                foreach (var (level, wide, high) in new[] { (Choices.Quality.High, 1920, 1080), (Choices.Quality.Medium, 1920, 1080), (Choices.Quality.Low, 1920, 1080), (Choices.Quality.Low, 192, 108) })
                {
                    Choices.Picture = level;
                    line.AppendFormat("{0} {1:0.0} ms  ", wide < 1000 ? "tiny" : level.ToString(), Cost(camera, mirror, wide, high));
                }
                Choices.Picture = Choices.Quality.High;
                UnityEngine.Object.DestroyImmediate(camera.gameObject);
                Debug.Log("[Drawdown] Frame cost " + name + ": " + line);
            }
            Choices.UseDrawer("");
        }

        /// <summary>A camera at that place, and around it whatever the name of the place says.</summary>
        static Camera StandAt(string name, Vector3 from, Vector3 to)
        {
            var camera = new GameObject("Measuring camera").AddComponent<Camera>();
            GreyboxStreetBuilder.ConfigureCamera(camera);
            camera.transform.position = from;
            camera.transform.LookAt(to);
            foreach (var pieces in UnityEngine.Object.FindObjectsByType<Pieces>(FindObjectsSortMode.None)) pieces.Look(from, true); // as in the game
            Light beam = UnityEngine.Object.FindFirstObjectByType<Torch>().GetComponentInChildren<Light>(true);
            beam.enabled = name.Contains("torch");
            beam.transform.SetPositionAndRotation(camera.transform.position + camera.transform.right * 0.3f, camera.transform.rotation);
            UnityEngine.Object.FindFirstObjectByType<Lake>().Stand(name.Contains("Friday") ? Lake.Full : Land.WaterY);
            bool dark = name.StartsWith("by night");
            if (dark) UnityEngine.Object.FindFirstObjectByType<NightSky>().Begin();
            foreach (var (post, i) in UnityEngine.Object.FindObjectsByType<KeyPost>(FindObjectsInactive.Include, FindObjectsSortMode.None).OrderBy(p => (p.transform.position - from).sqrMagnitude).Select((p, i) => (p, i)))
                post.gameObject.SetActive(dark && i < NightPlan.Keys);
            int dog = 0;
            foreach (var hound in UnityEngine.Object.FindObjectsByType<Hound>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                hound.gameObject.SetActive(name.Contains("Pack") && dog < 4);
                hound.transform.position = from + camera.transform.forward * 5f + new Vector3(-3f + dog++ * 2f, -1.6f, 0f);
            }
            int deer = 0;
            foreach (var animal in UnityEngine.Object.FindObjectsByType<Animal>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                animal.gameObject.SetActive(name.Contains("deer"));
                Vector3 at = from + camera.transform.forward * (9f + 4f * deer) + camera.transform.right * (deer++ * 2.5f - 4f);
                animal.transform.position = new Vector3(at.x, Land.Drawn(at.x, at.z), at.z);
            }
            return camera;
        }

        static double Cost(Camera camera, Mirror mirror, int wide, int high)
        {
            int samples = ((UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline).msaaSampleCount;
            var target = new RenderTexture(wide, high, 24) { antiAliasing = samples };
            camera.targetTexture = target;
            var pixel = new Texture2D(1, 1, TextureFormat.RGB24, false);
            var times = new System.Collections.Generic.List<double>();
            var clock = new System.Diagnostics.Stopwatch();
            for (int i = 0; i < 50; i++)
            {
                clock.Restart();
                mirror.LookAndDraw(camera);
                camera.Render();
                RenderTexture.active = target;
                pixel.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); // waits until the frame is really finished
                if (i >= 10) times.Add(clock.Elapsed.TotalMilliseconds);
            }
            RenderTexture.active = null;
            camera.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(target);
            UnityEngine.Object.DestroyImmediate(pixel);
            times.Sort();
            return times[times.Count / 2];
        }

        static readonly (string, Vector3, Vector3)[] MeasuredFrom =
        {
            ("top of the street", new Vector3(0.6f, 1.9f, -0.6f), new Vector3(0f, 0.6f, 12f)),
            ("the shore", new Vector3(5.5f, -3.4f, 84f), new Vector3(2f, -7f, 150f)),
            ("deep in the forest", new Vector3(-190f, Land.Drawn(-190f, -150f) + 1.75f, -150f), new Vector3(-204f, Land.Drawn(-204f, -174f) + 2f, -174f)),
            ("deep in the forest, among deer", new Vector3(-190f, Land.Drawn(-190f, -150f) + 1.75f, -150f), new Vector3(-204f, Land.Drawn(-204f, -174f) + 2f, -174f)),
            ("the gun club, with deer", new Vector3(292f, Land.Plot.Named("Gun club").Height + 1.95f, 0.4f), new Vector3(289f, Land.Plot.Named("Gun club").Height + 1.2f, 30f)),
            ("along the county road", new Vector3(-58f, Land.Drawn(-58f, -36f) + 1.75f, -36f), new Vector3(-120f, Land.Drawn(-120f, -48f) + 3f, -48f)),
            ("down Main Street", new Vector3(1f, Land.Drawn(1f, -58f) + 1.75f, -58f), new Vector3(0f, Land.Drawn(0f, -150f) + 3f, -150f)),
            ("up Main Street", new Vector3(-1f, Land.Drawn(-1f, -168f) + 1.75f, -168f), new Vector3(0f, Land.Drawn(0f, -80f) + 3f, -80f)),
            ("at the corn", new Vector3(-434f, Land.Drawn(-434f, -148f) + 1.75f, -148f), new Vector3(-470f, Land.Drawn(-470f, -154f) + 2f, -154f)),
            ("in the corn", new Vector3(-448f, Land.Drawn(-448f, -140f) + 1.75f, -140f), new Vector3(-490f, Land.Drawn(-490f, -165f) + 2f, -165f)),
            ("at the hospital", new Vector3(0f, Land.Drawn(0f, -262f) + 1.75f, -262f), new Vector3(6f, Land.Drawn(6f, -316f) + 3f, -316f)),
            ("under the birds with the Pack", new Vector3(0.5f, -1.2f, 38f), new Vector3(0.5f, -1.4f, 62f)),
            ("the shore on Friday", new Vector3(2f, -6.6f, 92f), new Vector3(9f, -8.9f, 130f)),
            ("out on the lake on Friday", new Vector3(60f, -7.4f, 135f), new Vector3(146f, -7.6f, 192f)),
            ("back to the town on Friday", new Vector3(60f, -7.4f, 135f), new Vector3(0f, -4f, 60f)),
            ("in the farmhouse with her torch", new Vector3(-527f, 22.0f, -121f), new Vector3(-524f, 21.4f, -116f)),
            ("by night down Lake Street", new Vector3(0.6f, 1.9f, -0.6f), new Vector3(0f, -2f, 60f)),
            ("by night down Main Street", new Vector3(1f, Land.Drawn(1f, -58f) + 1.75f, -58f), new Vector3(0f, Land.Drawn(0f, -150f) + 3f, -150f)),
            ("by night with her torch and the Pack", new Vector3(0.5f, -1.2f, 38f), new Vector3(0.5f, -1.4f, 62f)),
        };

        static void LowTown(string folder)
        {
            LowTownSetup.LookAt(Town.LowTown);
            Street(folder, "51_low_town_street", new Vector2(0.8f, 26f), new Vector2(-0.5f, 80f), 6f);
            Street(folder, "52_low_town_wave", new Vector2(-2.4f, 52f), new Vector2(3f, 88f), 8f);
            Street(folder, "53_low_town_chapel", new Vector2(2.8f, 64f), new Vector2(-1f, 80f), 8.5f);
            Street(folder, "54_low_town_runners", new Vector2(-1.8f, 50.5f), new Vector2(1.5f, 60f), 1.2f);
            Street(folder, "55_low_town_left", new Vector2(2.6f, 20f), new Vector2(-12f, 31f), 2.2f);
            Street(folder, "56_low_town_right", new Vector2(-2.6f, 27f), new Vector2(12f, 38f), 2.6f);
            Street(folder, "57_low_town_uphill", new Vector2(1.5f, 66f), new Vector2(-1f, 30f), 2.4f);
            Shot(folder, "58_low_town_above", new Vector3(-30f, 20f, 8f), new Vector3(4f, -4f, 62f));
            LowTownSetup.LookAt(Town.PellLake);
        }

        /// <summary>A view from eye height on the road, given as x and z.</summary>
        static void Street(string folder, string name, Vector2 from, Vector2 to, float targetHeight) =>
            Shot(folder, name, new Vector3(from.x, GreyboxStreetBuilder.GroundY(from.y) + 1.8f, from.y),
                new Vector3(to.x, GreyboxStreetBuilder.GroundY(to.y) + targetHeight, to.y));

        static void Shot(string folder, string name, Vector3 position, Vector3 lookAt)
        {
            string only = Environment.GetEnvironmentVariable("DRAWDOWN_PREVIEW_ONLY");
            if (!string.IsNullOrEmpty(only) && !System.Text.RegularExpressions.Regex.IsMatch(name + ".png", only)) return;
            var camera = new GameObject("Preview camera").AddComponent<Camera>();
            GreyboxStreetBuilder.ConfigureCamera(camera);
            camera.backgroundColor = RenderSettings.fogColor;
            camera.transform.position = position;
            camera.transform.LookAt(lookAt);
            var target = new RenderTexture(1600, 900, 24) { antiAliasing = 4 };
            camera.targetTexture = target;
            for (int i = 0; i < WarmUpFrames; i++) camera.Render();

            RenderTexture.active = target;
            var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            image.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), image.EncodeToPNG());

            camera.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(camera.gameObject);
            Debug.Log("[Drawdown] Preview saved: " + name);
        }
    }
}
