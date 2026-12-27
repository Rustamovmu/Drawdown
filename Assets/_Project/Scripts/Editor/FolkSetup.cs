using System.Linq;
using UnityEngine;
using Doing = Drawdown.Townsperson.Doing;
using Stop = Drawdown.Townsperson.Stop;

namespace Drawdown.EditorTools
{
    /// <summary>Who lives in Pell Lake, where they spend the evening, and what they have to say about it.</summary>
    static class FolkSetup
    {
        public static void Add(Transform parent)
        {
            Physics.SyncTransforms();
            // On the street. The road runs along z, the pavements lie at x = -4.5 and 4.5.
            Person(parent, "June", "JUNE", true, new[] { Street(4.75f, 7.6f, 0f, Doing.Talk1, 24f), Street(4.75f, 7.6f, 0f, Doing.Talk2, 18f) }, Street(4.6f, 2f, 0f).at,
                "DELL SAYS IT'S A PIPE. PIPES DON'T WHISTLE.", "BOSUN BARKED AT THE ROAD ALL NIGHT. AT NOTHING.");
            Person(parent, "Dell", "DELL", false, new[] { Street(4.7f, 8.75f, 180f, Doing.Talk2, 22f), Street(4.7f, 8.75f, 180f, Doing.Wait, 12f) }, Street(4.6f, 12.5f, 0f).at,
                "IT'S A PIPE, JUNE.", "STILL CARRYING THAT TAPE MACHINE, WREN?");
            Person(parent, "Ada", "ADA", true, new[] { Street(-4.6f, 11f, 20f, Doing.Wait, 26f), Street(-4.6f, 18f, 0f, Doing.LookAround, 14f) }, Street(-4.6f, 9f, 90f).at,
                "THAT WATER COVERED MY KITCHEN IN 1954.", "WE LEFT THE LAMPS BURNING, YOU KNOW.", "IF YOU SEE A GREEN LIGHT, KEEP QUIET.");
            Person(parent, "Lyle", "LYLE", false, new[] { Street(4.6f, 56f, 40f, Doing.LookAround, 7f), Street(4.6f, 30f, 200f, Doing.TouchFace, 6f) }, Street(4.6f, 58f, 0f).at,
                "ODELL PLAYS THE SAME SONG AT THREE EVERY NIGHT.", "THERE'S A VOICE UNDER THE MUSIC. YOU HEAR IT?");
            Person(parent, "Odell", "ODELL", false, new[] { Street(8.3f, 60.6f, 72f, Doing.Wait, 26f), Street(8.1f, 57.6f, -80f, Doing.LookAround, 9f) }, Street(8.0f, 54.2f, -90f).at,
                "HE HASN'T STOPPED SINCE TUESDAY.", "MIND THE WIRE. IT'S ALL THAT HOLDS THE AERIAL UP.");
            Person(parent, "Bram", "BRAM", false, new[] { Street(-4.7f, 74.5f, 25f, Doing.Wait, 22f), Street(-4.7f, 80f, 10f, Doing.LookAround, 12f) }, Street(-4.7f, 72f, 0f).at,
                "NOTHING BITES SINCE THEY PULLED THE PLUG.", "SOLD A MAN SOME ROPE. HE PAID IN WET OLD COINS.");

            Person(parent, "Sheriff", "SHERIFF BOYD", false, new[] { Yard("Sheriff", 2.6f, 10.4f, 20f, Doing.LookAround, 14f), Yard("Sheriff", -3.5f, 9.6f, -30f, Doing.Wait, 24f) }, Yard("Sheriff", -5.2f, 7.8f, 0f).at,
                "THE SHORE'S CLOSED AFTER DARK. THAT MEANS YOU TOO.", "SOMEBODY HIT A STAG AT THE BEND. IT GOT UP AGAIN.");
            Person(parent, "Pete", "PETE", false, new[] { Yard("Filling station", -3.4f, 7.4f, 15f, Doing.Wait, 20f), Yard("Filling station", 1.6f, 7.6f, 60f, Doing.Breathe, 12f) }, Yard("Filling station", -5f, 6.6f, 0f).at,
                "KEYS ARE IN THE PICKUP. BRING IT BACK FULL.", "SWITCH YOUR LIGHTS OFF IF SOMETHING STANDS IN THE ROAD.");
            Person(parent, "Hale", "HALE", false, new[] { Yard("Pump station", 3f, 9.5f, 0f, Doing.Wait, 18f), Yard("Pump station", -3f, 9.5f, -20f, Doing.LookAround, 12f) }, Yard("Pump station", 5f, 8.5f, 0f).at,
                "FORTY FEET DOWN AND STILL DROPPING. NOT MY IDEA.", "I DON'T GO OUT ON THE MUD. NOBODY SHOULD.");
            Person(parent, "Holt", "HOLT", false, new[] { Yard("Holt cabin", -3.4f, 7.6f, -40f, Doing.Wait, 24f), Yard("Holt cabin", 1.8f, 8.2f, 10f, Doing.LookAround, 14f) }, Yard("Holt cabin", 3.4f, 7.2f, 0f).at,
                "THAT HILL BEHIND MY PLACE WASN'T THERE IN MAY.", "TAKE THE TRUCK. MIND THE CLUTCH, AND THE NOISE.");

            // In the diner: Rosa behind the counter, Emmett in the corner booth.
            Person(parent, "Rosa", "ROSA", true, new[] { Room("Diner", 2.6f, 4.25f, 0.55f, 0f, Doing.Wait, 16f), Room("Diner", -2.6f, 4.25f, 0.55f, 0f, Doing.LookAround, 10f) }, Room("Diner", 0f, 4.25f, 0.55f, 0f).at,
                "COFFEE'S FRESH. THE PIE ISN'T.", "YOUR FOLKS STILL UP AT THE DAM? TELL THEM TO EAT.");
            var emmett = Person(parent, "Emmett", "EMMETT", false, new[] { Room("Diner", 5.75f, 0.85f, 0.55f, 90f, Doing.SitTable, 20f), Room("Diner", 5.75f, 0.85f, 0.55f, 90f, Doing.Sit, 14f) }, Room("Diner", 5.75f, 0.85f, 0.55f, 90f).at,
                "WHEN THE MUSIC STOPS I CAN HEAR A BELL. YOU TOO?", "TRY THE PIE. I DARE YOU.");
            emmett.Live("EMMETT", emmett.Round, emmett.Refuge, emmett.Lines, true, 0.47f);

// On Main Street.
            Person(parent, "Hollis", "HOLLIS", false, new[] { Shop("Hardware", 3.5f, -6.1f, 180f, Doing.Wait, 26f), Shop("Hardware", 4.6f, -6.1f, 150f, Doing.LookAround, 12f) }, Shop("Hardware", 4.9f, -6.1f, 180f).at,
                "THREE PADLOCKS SOLD SINCE NOON. I HAD FOUR.", "YOUR FOLKS ASKED ME FOR ROPE. ALL OF IT.");
            Person(parent, "Joe", "JOE", false, new[] { Shop("Records", 3.0f, -2.2f, 90f, Doing.Wait, 22f), Shop("Records", 2.6f, -4.6f, 0f, Doing.LookAround, 14f) }, Shop("Records", 2.6f, 3.6f, 0f).at,
                "HAIR KEEPS COMING OUT WET. EVEN MINE.", "SIT DOWN, WREN. NO? NOBODY SITS TODAY.");
            Person(parent, "Vera", "VERA", true, new[] { Street(-7.4f, -106f, 90f, Doing.Wait, 30f), Street(-7.6f, -101.2f, 60f, Doing.TouchFace, 9f) }, Street(-7.6f, -98.6f, 90f).at,
                "SAME PICTURE FIVE WEEKS. THE ENDING CHANGED.", "SOMEBODY SITS IN ROW THREE. HE NEVER PAYS.");
            Person(parent, "Rick", "RICK", false, new[] { Street(-7.7f, -127.5f, 80f, Doing.Wait, 20f), Street(-7.5f, -129.6f, 110f, Doing.Breathe, 12f) }, Street(-7.8f, -130.4f, 90f).at,
                "MACHINE SIX PLAYS BY ITSELF. IT IS WINNING.", "HIGH SCORES ALL SAY 1954. FUNNY, KIDS.");
            Person(parent, "Connie", "NURSE CONNIE", true, new[] { Room("Hospital", 0.6f, -1.05f, 0.31f, 0f, Doing.Wait, 26f), Room("Hospital", -1.6f, -1.05f, 0.31f, 10f, Doing.LookAround, 12f) }, Room("Hospital", 1.8f, -1.05f, 0.31f, 0f).at,
                "THEY COME IN DROWNED. THE LAKE IS A MILE OFF.", "WARD TWO HUMS AT NIGHT. DON'T HUM BACK.");

            // In the garage beside the Tamuras' house, surrounded by boxes.
            Person(parent, "Gus", "GUS", false, new[] { Garage(-0.42f, 0.95f, 8f, Doing.Wait, 22f), Garage(-0.42f, 0.95f, 40f, Doing.LookAround, 9f) }, Garage(-0.42f, 0.95f, 0f).at, 1.42f,
                "DON'T TOUCH THAT BOX. OR THAT ONE. SORRY.", "IT'S ALL IN ORDER. IT'S MY ORDER.");
            Person(parent, "Mina", "MINA", true, new[] { Garage(1.18f, 0.62f, 62f, Doing.Wait, 17f), Garage(1.18f, 0.62f, 20f, Doing.Breathe, 13f) }, Garage(1.18f, 0.62f, 0f).at, 1.52f,
                "I CAN HOLD MY BREATH FOR NINE MINUTES. IT'S TRUE.", "OUR BOAT IS FINE. IT ONLY NEEDS A LAKE.");
            // And one who is there from the second evening on.
            Person(parent, "Crewe", "MR. CREWE", false, new[] { Yard("Water Authority", 0f, 10.3f, 0f, Doing.Wait, 60f) }, Yard("Water Authority", 0f, 10.3f, 0f).at,
                "GOOD EVENING. WE ARE CLOSED.", "DO MIND THE PUDDLE.");

            parent.GetComponent<BelongsTo>().minds = parent.GetComponentsInChildren<Townsperson>().Cast<Behaviour>().ToArray();
        }

        public static void Connect(Transform parent, GameObject wren)
        {
            foreach (var person in parent.GetComponentsInChildren<Townsperson>()) RecorderSetup.Wire(person, ("wren", wren.transform));

            var screen = Object.FindFirstObjectByType<TapeHud>().transform;
            var panel = RecorderSetup.Panel("What people say", screen, new Vector2(0f, 244f), new Vector2(1100f, 70f));
            panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0f);
            var group = panel.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            var shade = ChapterSetup.Shade(panel);
            var who = RecorderSetup.Lettering("Who", panel, new Vector2(0f, 24f), new Vector2(500f, 15f), RecorderSetup.Mustard, 0.5f, 1.1f);
            var rows = new[] { -8f, -38f, -68f }.Select((y, i) => RecorderSetup.Lettering("Row " + (i + 1), panel, new Vector2(0f, y), new Vector2(1080f, 20f), RecorderSetup.Bone, 0.5f, 0.95f)).ToArray();
            ChapterSetup.Darken(shade, rows.Prepend(who).ToArray());
            RecorderSetup.Wire(screen.gameObject.AddComponent<SpeechHud>(), ("all", group), ("who", who), ("rows", rows));
        }

        static Townsperson Person(Transform parent, string name, string calledBy, bool woman, Stop[] round, Vector3 refuge, params string[] says) => Person(parent, name, calledBy, woman, round, refuge, 1.75f, says);

        static Townsperson Person(Transform parent, string name, string calledBy, bool woman, Stop[] round, Vector3 refuge, float tall, params string[] says)
        {
            var it = FolkArt.Person(name, woman, parent);
            it.layer = Townsperson.Layer;
            var person = it.AddComponent<Townsperson>();
            person.Live(calledBy, round, refuge, says);
            RecorderSetup.Wire(person, ("face", it.GetComponentsInChildren<SkinnedMeshRenderer>().First(s => s.sharedMesh.blendShapeCount > 0)));
            person.Grows(tall > 1.6f);
            if (tall > 1.6f) it.AddComponent<InTheRoad>().Configure(78f, 0.3f);
            var solid = it.AddComponent<CapsuleCollider>();
            solid.radius = 0.24f;
            solid.height = tall;
            solid.center = Vector3.up * (tall * 0.5f + 0.025f);
            GroundShade.Under(it.transform, new Vector2(0.95f, 0.85f), 0.5f, Town.PellLake);
            return person;
        }

        // ---- places ----

        static Stop Street(float x, float z, float yaw, Doing doing = Doing.Idle, float seconds = 10f) => Here(new Vector2(x, z), yaw, doing, seconds);

        /// <summary>In a shop in Main Street, measured on the Blender model.</summary>
        static Stop Shop(string plotName, float x, float y, float yaw, Doing doing = Doing.Idle, float seconds = 10f) => Room(plotName, x, y, 0.14f, yaw, doing, seconds);

        static Stop Garage(float x, float y, float yaw, Doing doing = Doing.Idle, float seconds = 10f)
        {
            var (at, turned) = EveningSetup.InTheGarage(x, y, yaw);
            return new Stop { at = at, yaw = turned, doing = doing, seconds = seconds };
        }

        /// <summary>In front of a building: x to the right of whoever comes out of the door, z metres in front of the middle of the plot.</summary>
        static Stop Yard(string plotName, float x, float z, float yaw, Doing doing = Doing.Idle, float seconds = 10f)
        {
            var plot = Land.Plot.Named(plotName);
            return Here(plot.Centre + plot.Turned(new Vector2(x, z)), plot.Yaw + yaw, doing, seconds);
        }

        static Stop Here(Vector2 at, float yaw, Doing doing, float seconds) =>
            new Stop { at = new Vector3(at.x, VehicleSetup.Ground(at), at.y), yaw = yaw, doing = doing, seconds = seconds };

        /// <summary>In a building, measured on the Blender model: x along the front, y into the house, z up.</summary>
        static Stop Room(string plotName, float x, float y, float floor, float yaw, Doing doing = Doing.Idle, float seconds = 10f)
        {
            var plot = Land.Plot.Named(plotName);
            var turn = Quaternion.Euler(0f, plot.Yaw, 0f);
            return new Stop { at = new Vector3(plot.Centre.x, plot.Height, plot.Centre.y) + turn * new Vector3(-x, floor, -y), yaw = plot.Yaw + yaw, doing = doing, seconds = seconds };
        }
    }
}
