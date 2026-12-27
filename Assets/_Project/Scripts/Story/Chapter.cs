using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.SceneManagement;
using Yarn.Unity;
using Aim = Drawdown.Story.Aim;
using Fact = Drawdown.Story.Fact;
using Object = UnityEngine.Object;

namespace Drawdown
{
    /// <summary>
    /// The story, from the title to the last card. It watches what Wren does, remembers what matters,
    /// and lets people call her, talk to her and wait for her. Without it the town is still there, only without a story.
    /// What belongs to the second evening alone is in <see cref="SecondEvening"/>, and to the third in <see cref="ThirdEvening"/>.
    /// </summary>
    [DefaultExecutionOrder(20)] // after her weapon has decided which way she faces
    public class Chapter : MonoBehaviour
    {
        public enum Part { Title, Between, Playing, Ending, Card }

        const float FadesIn = 1.2f, FirstCall = 3.5f, BetweenCalls = 1.6f;
        const float TapeRuns = 6.4f;
        const float ToldOnWednesday = 115f, ToldOnThursday = 240f; // metres from her street, as far as she knows where weapons lie
        const int HerRounds = 24; // eight in the pistol and sixteen in her pocket
        const float DawnLasts = 13f; // seconds: the bell strikes six
        const float EveningIsSaid = 3.6f, EveningFades = 1.4f; // seconds, and a share each second

        /// <summary>What stands on the dark screen before an evening begins, and at the end of it.</summary>
        static readonly string[][] Dates = { null, new[] { "THURSDAY, OCTOBER 22, 1987", "THE LIGHTS COME ON", "CHAPTER TWO" }, new[] { "FRIDAY, OCTOBER 23, 1987", "THE REFILL", "CHAPTER THREE" } };
        /// <summary>Who calls first that evening.</summary>
        static readonly string[] FirstCalls = { "Called", "LampsStayedOn", "WaterIsBack" };
        static readonly string[][] Cards =
        {
            new[] { "END OF CHAPTER ONE", "THE POEM IS CROSSING THE BAR, BY ALFRED TENNYSON.", "IT WAS READ BY DAVID WALES, FOR LIBRIVOX." },
            new[] { "END OF CHAPTER TWO", "THE POEM IS THE LAMPLIGHTER, BY ROBERT LOUIS STEVENSON.", "IT WAS READ BY ARCTURA, FOR LIBRIVOX." }
        };

        /// <summary>Off for looking at the town alone.</summary>
        public static bool Wanted { get; set; } = true;

        [Header("Who and where")]
        [SerializeField] PlayerMotor wren;
        [SerializeField] TapeRecorder recorder;
        [SerializeField] Crossing crossing;
        [SerializeField] WakeOnTheShore wake;
        [SerializeField] Score score;
        [SerializeField] Townsperson odell, ada;
        [SerializeField] Usable odellTalks, adaTalks, notice;
        [SerializeField] Broadcast station, cottage;
        [SerializeField] Toll chapel;
        [SerializeField] SoundCue bell, tune, paper;
        [Tooltip("Every sound a saved tape may have on it.")]
        [SerializeField] SoundCue[] sounds = new SoundCue[0];
        [Tooltip("Where the first steps out on the mud are.")]
        [SerializeField] Transform mud;
        [Tooltip("Where she stands again after a break: at the start, at the radio station, where the road is thin, outside the garage, by the water, and at the foot of the dam.")]
        [SerializeField] Transform[] returns = new Transform[6];
        [SerializeField] SecondEvening thursday;
        [SerializeField] ThirdEvening friday;
        [SerializeField] GunClub club;
        [SerializeField] NightShift night;
        [SerializeField] Shop shop;
        [SerializeField] Hunt hunt;
        [SerializeField] LamplighterRounds rounds;

        [Header("Talking")]
        [SerializeField] DialogueRunner overTheAir;
        [SerializeField] DialogueRunner facing;
        [SerializeField] Talk air, face;
        [SerializeField] FaceToFace shoulders;

        [Header("On the screen")]
        [SerializeField] CanvasGroup game;
        [SerializeField] CanvasGroup title, black, card, veil, evening;
        [SerializeField] HandLettering[] eveningLines = new HandLettering[3], cardLines = new HandLettering[3];
        [SerializeField] Held page, photograph;
        [SerializeField] Sheet noticeSheet;
        [SerializeField] GoalHud goal;
        [SerializeField] SpeechHud heard;
        [SerializeField] PaperMap map;
        [SerializeField] Menu menu;
        [SerializeField] NumberPad digits;
        [SerializeField] SignList signs;
        [SerializeField] CinemachineCamera titleView;
        [SerializeField] Ending ending;
        [SerializeField] AudioSource hands;
        [SerializeField] AudioClip unfold, tear;

        [Header("Fear")]
        [SerializeField] Roll roll;
        [SerializeField] Director director;
        [SerializeField] Static radio;
        [SerializeField] Echo echo;
        [SerializeField] Tenant tenant;
        [SerializeField] Pack pack;
        [SerializeField] VoicePage microphone;
        [SerializeField] SettingsPage settings;
        [SerializeField] KidPage kids;

        static readonly string[] Thoughts = { "Tore", "Murmur", "BrokeOff", "TheTapeRan", "HeIsGone", "UnderTheBoat", "SomebodyIsHere", "OnlyAPuddle", "NotHer", "CloserToTheCottage" }; // nobody hears those

        readonly Queue<string> calls = new Queue<string>();
        readonly Queue<string> voices = new Queue<string>(); // whom Odell still has to tell her about; that keeps
        PlayerInputReader input;
        Armed armed;
        WrenBody body;
        MenuKeys keys;
        Fact happened;
        List<string> taken = new List<string>(), fallen = new List<string>();
        Wounds wounds;
        Purse purse;
        Struggle struggle;
        float untilCall, blackGoal;
        bool saidMud, saidMurmur, paused, reading, choosing;
        Action staying; // what happens if she does not leave after all; nothing while nobody asks
        int typed; // the number of a friend's night
        int began = -1; // the frame in which the key opened a talk or a page; the same press must not answer it
        Action putDown; // what happens when she has read it
        Townsperson[] circle = new Townsperson[0];
        CinemachineCamera looksThrough;

        public Part Now { get; private set; } = Part.Title;
        public Aim Next { get; private set; }
        public Fact Happened => happened;
        public bool Paused => paused;
        /// <summary>She is at the gun club to try things out.</summary>
        public bool Practising { get; private set; }
        /// <summary>She is out for one night with the watchman's clock.</summary>
        public bool OnShift { get; private set; }
        /// <summary>Nothing of it is part of any evening, and nothing of it is kept.</summary>
        bool Aside => Practising || OnShift;
        /// <summary>She chooses from a list, at the gun club or at a machine.</summary>
        bool AtAList => club.Choosing || shop.IsOpen;
        public Shop Shop => shop;
        public bool Reading => reading;
        /// <summary>She looks at something from close by, until she has seen enough.</summary>
        public bool Looking => looksThrough != null;
        /// <summary>Somebody shows her a picture while they talk.</summary>
        public bool Showing => photograph.Shown;
        /// <summary>She is in Pell Lake, and not in the town under it.</summary>
        internal bool Here => crossing.Here == Town.PellLake;
        /// <summary>She stands in front of somebody and talks.</summary>
        public bool Talking { get; private set; }
        public Menu Menu => menu;
        public Talk Face => face;
        public Talk Air => air;
        public GoalHud Goal => goal;
        public Crossing Crossing => crossing;
        public VoicePage Microphone => microphone;
        public SettingsPage Settings => settings;

        void Awake()
        {
            if (!Wanted)
            {
                gameObject.SetActive(false);
                return;
            }
            input = wren.GetComponent<PlayerInputReader>();
            armed = wren.GetComponent<Armed>();
            body = wren.GetComponentInChildren<WrenBody>();
            keys = new MenuKeys();
            title.alpha = card.alpha = evening.alpha = 0f;
            thursday.Belongs(this, roll);
            friday.Belongs(this, roll);
            crossing.Sleeping = true;

            facing.AddCommandHandler("happened", (Action<string>)(fact => Happen((Fact)Enum.Parse(typeof(Fact), fact))));
            // As lambdas: a method of a component would want to be told, in the script, whose method it is.
            facing.AddCommandHandler("give", (Action)(() => GiveTune()));
            facing.AddCommandHandler("listen", (Func<IEnumerator>)(() => LetHerListen()));
            facing.AddCommandHandler("show", (Action<string>)(_ => ShowHer()));
            facing.AddCommandHandler("hide", (Action)(() => photograph.Hide()));
            odellTalks.Used += () => TalkTo(odell, Next == Aim.MeetOdell ? "Odell" : "Odell" + Next);
            adaTalks.Used += () => TalkTo(ada, "Ada");
            notice.Used += () => Read(noticeSheet, TearItOff);
            crossing.Crossed += Arrive;
            armed.Took += found =>
            {
                if (!found.OnlyRounds) taken.Add(Found.KeyOf(found)); // rounds lie there again before long
            };
            Coins.Took += Pocket;
            Machine.Asked += Buy;
            purse = wren.GetComponent<Purse>();
            wounds = wren.GetComponent<Wounds>();
            struggle = wren.GetComponent<Struggle>();
            Bandage.Took += Keep;
            Mortals.Died += Remember;
            roll.Learned += Recognise;
            roll.Wrote += Written;
            roll.BrokeOff += () => Call("BrokeOff");
            face.Speaks += Speaking;
            echo.Left += Wonder;
            WireBirds.Told += Birds;
            tenant.Creaks += Boards;
            pack.Says += Dogs;
            night.Says += Call;
            hunt.Won += Rises;
        }

        void OnDestroy()
        {
            Bandage.Took -= Keep;
            Coins.Took -= Pocket;
            Machine.Asked -= Buy;
            Mortals.Died -= Remember;
            echo.Left -= Wonder;
            WireBirds.Told -= Birds;
            tenant.Creaks -= Boards;
            pack.Says -= Dogs;
            hunt.Won -= Rises;
            if (keys == null) return; // it never began
            keys.Dispose();
            // The commands belong to the whole game, not to this street: the next evening brings its own.
            foreach (string command in new[] { "happened", "give", "listen", "show", "hide" }) facing.RemoveCommandHandler(command);
            Time.timeScale = 1f;
            AudioListener.pause = false;
        }

        /// <summary>One of the ten has fallen. That is kept at once.</summary>
        void Rises(HuntLadder.Rung rung)
        {
            if (Now == Part.Playing && !Aside && crossing.Here == Town.PellLake) Save();
        }

        /// <summary>They wait while she is in the other town, on the water in the third night, or in the middle of something.</summary>
        bool Hunts => Now == Part.Playing && !Aside && crossing.Here == Town.PellLake && !crossing.Underway && !thursday.Busy && !friday.Busy
            && !(happened.HasFlag(Fact.AtTheDam) && !happened.HasFlag(Fact.Ashore)) && !(armed.GetComponent<Rider>().Riding is Rowboat);

        void Keep(Bandage one) => taken.Add(Bandage.KeyOf(one));
        void Pocket(Coins one)
        {
            if (one.Lost && !Aside) taken.Add(Coins.KeyOf(one));
        }

        void Buy(Machine from)
        {
            if (Now == Part.Playing && !Talking && !paused && !reading && !Looking && !map.IsOpen && !wake.Happening && !struggle.Held) shop.Open(from);
        }

        void Remember(IMortal one)
        {
            if (Aside || one is IHunted { Hunted: true }) return; // the ten are counted by themselves
            fallen.Add(one.name);
            if (saidMurmur || roll.Known.Count > 0 || Lost.Of(one.name) == null) return; // the others leave no voice behind
            saidMurmur = true;
            Call("Murmur");
        }

        /// <summary>That was Odell, and it was not.</summary>
        void Wonder() => First(Fact.HeardTheEcho, "ItWasNotMe");

        void Birds(Vector3 about) => First(Fact.HeardTheBirds, "TheBirds");
        void Boards(Vector3 at, int take) => First(Fact.MetTheTenant, "TheHouse");
        void Dogs(SoundCue what, int take, Vector3 at) => First(Fact.HeardThePack, "TheDogs");

        /// <summary>The first time she comes across something, somebody has a word to say about it.</summary>
        void First(Fact what, string node)
        {
            if (Now != Part.Playing || Aside || happened.HasFlag(what)) return;
            Happen(what);
            Call(node);
        }

        void Recognise(Lost one)
        {
            voices.Enqueue(one.Node);
            if (roll.Known.Count == 1) voices.Enqueue("TheStone");
            KeepWhatCanBeKept();
        }

        void Written(Lost one)
        {
            if (roll.Written.Count == Lost.All.Length) voices.Enqueue("AllOfThem");
            KeepWhatCanBeKept();
        }

        /// <summary>What comes after the town has been loaded again.</summary>
        enum Then { Title, GoOn, Begin, Practise }
        static Then then;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Fresh() => then = Then.Title;

        void Start()
        {
            int next = NightShift.Next;
            Then now = then;
            NightShift.Next = 0;
            then = Then.Title;
            SavedGame saved = now == Then.GoOn ? SavedGame.Load() : null;
            if (next > 0) GoOut(next);
            else if (saved != null) Continue(saved);
            else if (now == Then.Practise) Practise();
            else if (now == Then.Title) ShowTitle();
            else Begin();
        }

        void ShowTitle()
        {
            Now = Part.Title;
            titleView.gameObject.SetActive(true);
            title.alpha = 1f;
            black.alpha = 1f;
            blackGoal = 0f;
            ShowTheList();
        }

        void ShowTheList()
        {
            SavedGame saved = SavedGame.Load();
            var rows = new List<Menu.Row>();
            if (saved != null) rows.Add(new Menu.Row("GO ON", () => Continue(saved)));
            rows.Add(saved != null ? new Menu.Row("START AGAIN", AskWhetherToForget) : new Menu.Row("START", Begin));
            rows.Add(new Menu.Row(KidPage.Row, MeetThem));
            rows.Add(new Menu.Row("NIGHT SHIFT", ShowTheNights));
            rows.Add(new Menu.Row("SHOOTING RANGE", Practise));
            rows.Add(new Menu.Row(SettingsRow, () => settings.Open(() =>
            {
                ShowTheList();
                menu.Select(SettingsRow);
            })));
            rows.Add(new Menu.Row(LeaveRow, Leave));
            menu.Open(rows.ToArray());
            choosing = false;
        }

        void AskWhetherToForget()
        {
            Action back = menu.Aside();
            menu.Open(Menu.Row.Question("THROW YOUR GAME AWAY?"), new Menu.Row("KEEP MY GAME", back), new Menu.Row("START FROM NOTHING", Begin));
        }

        /// <summary>The picture leaves the lake and finds her where she will begin. Both times it is dark for a moment.</summary>
        void MeetThem()
        {
            foreach (Pieces around in FindObjectsByType<Pieces>(FindObjectsSortMode.None)) around.Look(wren.transform.position, true);
            black.alpha = 1f;
            kids.Open(() =>
            {
                black.alpha = 1f;
                ShowTheList();
                menu.Select(KidPage.Asks);
                Forget();
            });
            Forget();
        }

        // ---- the night shift ----

        /// <summary>Tonight is the same for everybody. Any other night can be called by its number.</summary>
        void ShowTheNights()
        {
            int tonight = NightPlan.Tonight(DateTime.Now);
            NightResult best = NightBook.Load().Best;
            var rows = new List<Menu.Row>
            {
                new Menu.Row("TONIGHT, NUMBER " + tonight, () => GoOut(tonight)),
                new Menu.Row("ANY OTHER NIGHT", () => GoOut(AnyNight)),
                new Menu.Row(() => typed == 0 ? "A FRIEND'S NIGHT, NUMBER ..." : "A FRIEND'S NIGHT, NUMBER " + typed, () => { if (typed > 0) GoOut(typed); })
                {
                    Changed = by => typed = Mathf.Clamp(typed + by, 1, NightPlan.Most) // for whoever has no keys with numbers on them
                }
            };
            if (best != null) rows.Add(new Menu.Row("BEST, " + best.InShort, () => GoOut(best.number)));
            rows.Add(new Menu.Row("BACK", ShowTheList));
            menu.Open(rows.ToArray());
            choosing = true;
        }

        static int AnyNight => UnityEngine.Random.Range(1, NightPlan.Most + 1);

        void Type()
        {
            if (keys.Back) ShowTheList();
            if (keys.Rub || digits.Rub) typed /= 10;
            int digit = Mathf.Max(keys.Digit, digits.Digit);
            if (digit < 0) return;
            if (typed * 10 + digit <= NightPlan.Most) typed = typed * 10 + digit;
            menu.Select("A FRIEND");
        }

        /// <summary>One night with the watchman's clock. The evening that is kept stays as it is.</summary>
        public void GoOut(int number)
        {
            OnShift = true;
            choosing = false;
            happened = 0;
            thursday.Set(happened);
            friday.Set(happened);
            StandAt(returns[0]);
            night.Begin(number, goal);
            untilCall = FirstCall;
            Play();
            Call("NightBegins");
        }

        /// <summary>The town goes dark, and the clock lies on a table with what the paper in it has to say.</summary>
        IEnumerator TheNightEnds()
        {
            Now = Part.Ending;
            HangUp();
            NightResult result = night.Result;
            if (result.lived)
            {
                night.SendThemHome();
                yield return new WaitForSeconds(DawnLasts);
            }
            else yield return new WaitForSeconds(night.HoldsFor);
            yield return Darken(1f);
            night.SendThemHome();
            NightBook.Load().Add(result);
            night.ShowWhatIsLeft();
            Now = Part.Card;
            string kept = "KEEP THE PICTURE";
            menu.Open(new Menu.Row(() => kept, () => kept = KeepThePicture(result)), new Menu.Row("ANOTHER NIGHT", () => Again(AnyNight)),
                new Menu.Row("THE SAME NIGHT AGAIN", () => Again(result.number)), new Menu.Row(HomeRow, GoHome), new Menu.Row(LeaveRow, Leave));
        }

        /// <summary>Beside the other pictures, and the words that go with it can be pasted into a message.</summary>
        string KeepThePicture(NightResult result)
        {
            try
            {
                string path = night.Keep(result, System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "Drawdown"));
                GUIUtility.systemCopyBuffer = NightResult.Tell(result);
                Debug.Log("[Drawdown] Kept as " + path);
                return "KEPT IN PICTURES, DRAWDOWN";
            }
            catch (Exception e) when (e is System.IO.IOException || e is UnauthorizedAccessException)
            {
                Debug.LogWarning("The picture could not be kept: " + e.Message);
                return "IT COULD NOT BE KEPT";
            }
        }

        void Again(int number)
        {
            NightShift.Next = number;
            GoHome();
        }

        public void Begin()
        {
            SavedGame.Forget();
            happened = 0;
            hunt.Restore(0);
            HerOwn();
            thursday.Set(happened);
            friday.Set(happened);
            untilCall = FirstCall;
            Play();
            Call("Called");
        }

        /// <summary>The gun club, where everything can be called and tried out. The evening that is kept stays as it is.</summary>
        public void Practise()
        {
            Practising = true;
            happened = 0;
            thursday.Set(happened);
            friday.Set(happened);
            StandAt(club.Stand);
            Play();
            club.Begin();
        }

        public void Continue(SavedGame saved)
        {
            happened = saved.happened;
            for (int i = 0; i < saved.tapes.Length && i < TapeRecorder.TapeCount; i++)
                recorder.Insert(i, SavedGame.Unpack(saved.tapes[i], name => sounds.FirstOrDefault(s => s.name == name)));
            recorder.ChangeTape(saved.selected - recorder.Selected);
            foreach (SavedGame.Arm arm in saved.weapons)
            {
                Weapon weapon = Array.Find(armed.Rack, w => w.Is == arm.kind && w.Made == arm.make);
                if (weapon == null) continue;
                if (!arm.onlyRounds) weapon.Receive(0);
                weapon.Find(arm.loaded, arm.spare);
            }
            HerOwn();
            taken = saved.taken.ToList();
            foreach (Found found in Found.Everywhere.Where(f => !f.OnlyRounds && taken.Contains(Found.KeyOf(f))).ToArray()) found.Take();
            foreach (Bandage one in Bandage.Everywhere.Where(b => taken.Contains(Bandage.KeyOf(b))).ToArray()) one.Take();
            foreach (Coins one in Coins.Everywhere.Where(c => c.Lost && taken.Contains(Coins.KeyOf(c))).ToArray()) Coins.Forget(one);
            purse.Restore(saved.coins);
            hunt.Restore(saved.level);
            rounds.Gone = hunt.Done;
            fallen = saved.fallen.ToList();
            foreach (IMortal one in FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None).OfType<IMortal>())
                if (fallen.Contains(one.name) && ((Component)one).GetComponentInParent<Hunt>(true) == null) one.Gone();
            wounds.Restore(saved.hurt, saved.bandages);
            roll.Restore(saved.known, saved.written);
            director.Remember(saved.places);
            echo.Before = happened.HasFlag(Fact.HeardTheEcho);
            crossing.Sleeping = !happened.HasFlag(Fact.HasTheBell);
            saidMud = happened.HasFlag(Fact.HasTheBell);
            thursday.Set(happened);
            friday.Set(happened);
            if (happened.HasFlag(Fact.ToldAda) && !happened.HasFlag(Fact.HeNodded)) ending.LeaveTheLampsGreen();
            if (happened.HasFlag(Fact.ToldAda) && !happened.HasFlag(Fact.MetGus) || happened.HasFlag(Fact.HeardNell) && !happened.HasFlag(Fact.MetMina))
            {
                StartCoroutine(NextEvening());
                return;
            }
            StandAt(returns[happened.HasFlag(Fact.Ashore) ? 2 : happened.HasFlag(Fact.AtTheDam) ? 5 : happened.HasFlag(Fact.HeardNell) ? 4 : happened.HasFlag(Fact.MetGus) ? 3 : happened.HasFlag(Fact.HasTheNotice) ? 2 : happened.HasFlag(Fact.MetOdell) ? 1 : 0]);
            untilCall = FirstCall;
            Play();
            if (happened == 0) Call("Called");
        }

        /// <summary>The pistol Odell has lent her, and the knife out of her own kitchen.</summary>
        void HerOwn()
        {
            armed.Own(Weapon.Kind.Pistol, HerRounds);
            armed.Own(Weapon.Kind.Knife, 0);
        }

        void StandAt(Transform where)
        {
            Put(wren.transform, where.position, where.rotation);
            input.LookAlong(where.eulerAngles.y);
            foreach (Pieces around in FindObjectsByType<Pieces>(FindObjectsSortMode.None)) around.Look(where.position, true); // it is dark, so all of it may wake at once
        }

        /// <summary>A dark screen, and which evening it is. Then she stands outside her house, and Odell calls.</summary>
        IEnumerator NextEvening()
        {
            Now = Part.Between;
            menu.Close();
            titleView.gameObject.SetActive(false);
            title.alpha = 0f;
            black.alpha = blackGoal = 1f;
            string[] lines = Dates[Story.Evening(happened) - 1];
            for (int i = 0; i < eveningLines.Length; i++) eveningLines[i].Words = lines[i];
            StandAt(returns[0]);
            thursday.Set(happened);
            friday.Set(happened);
            for (; evening.alpha < 1f; evening.alpha += EveningFades * Time.deltaTime) yield return null;
            yield return new WaitForSeconds(EveningIsSaid);
            for (; evening.alpha > 0f; evening.alpha -= EveningFades * Time.deltaTime) yield return null;
            untilCall = FirstCall;
            Play();
            Call(FirstCalls[Story.Evening(happened) - 1]);
        }

        void Play()
        {
            Now = Part.Playing;
            menu.Close();
            black.alpha = 1f;
            blackGoal = 0f;
            titleView.gameObject.SetActive(false);
            title.alpha = 0f;
            Forget();
        }

        /// <summary>The camera does not fly from the lake to her: the picture is dark, so it can simply be there.</summary>
        static void Forget()
        {
            foreach (CinemachineBrain brain in Object.FindObjectsByType<CinemachineBrain>(FindObjectsSortMode.None)) brain.ResetState();
        }

        // ---- every frame ----

        void Update()
        {
            float dt = Time.deltaTime;
            black.alpha = Mathf.MoveTowards(black.alpha, blackGoal, Drawdown.Menu.Passing / FadesIn);
            menu.Tick(keys);
            Hold(dt);
            bool screen = Now == Part.Playing && !Talking && !paused && !reading && !Looking && !map.IsOpen && !AtAList;
            map.Allowed = screen && !wake.Happening && !struggle.Held && !thursday.Busy && !friday.Busy;
            veil.alpha = Mathf.MoveTowards(veil.alpha, paused || AtAList ? 1f : 0f, Drawdown.Menu.Passing * 5f);
            game.alpha = Mathf.MoveTowards(game.alpha, screen || wake.Happening ? 1f : 0f, Drawdown.Menu.Passing * 4f);
            night.Quiet = !screen && !wake.Happening;
            goal.Asked = keys.Goal && screen && !Practising;
            goal.Quiet = map.IsOpen || Talking || reading || paused || Looking || AtAList;
            air.Quiet = map.IsOpen || paused || AtAList;
            hunt.Open = Hunts;
            rounds.Gone = hunt.Done || hunt.Out && hunt.Next.Who == GunClub.Guest.Lamplighter; // there is only one of him
            heard.Quiet = Talking || air.Speaker != "";
            Cursor.visible = menu.IsOpen || AtAList || Fingers.On;
            digits.Wanted = choosing && Now == Part.Title;
            if (paused || AtAList) signs.Quiet = shop.IsOpen || (AtAList || settings.IsOpen) && (Choices.Large || Fingers.On);
            Listen();
            Frighten();
            microphone.Voice.Quiet = !screen || wake.Happening;
            if (microphone.IsOpen)
            {
                if (keys.Back) microphone.Close();
                return;
            }
            if (settings.IsOpen)
            {
                if (keys.Back) settings.Close();
                return;
            }
            if (kids.IsOpen)
            {
                if (keys.Back) kids.Close();
                return;
            }
            if (choosing && Now == Part.Title) Type();
            else if (keys.PhonesBack && (Now == Part.Title || Now == Part.Card)) PhonesBack();
            if (OnShift && Now == Part.Playing)
            {
                night.Tick(dt);
                if (night.Over) StartCoroutine(TheNightEnds());
            }
            if (Now != Part.Playing || map.Busy) return;

            if (Looking)
            {
                if (Time.frameCount > began && (keys.Choose || keys.Click || keys.Back)) LookAt(null);
                return;
            }
            if (keys.PhonesBack && !reading && !AtAList) PhonesBack();
            else if (keys.Back && !reading && !AtAList) Pause(!paused);
            if (paused) return;
            if (shop.IsOpen)
            {
                shop.Tick(keys);
                return;
            }
            if (Practising)
            {
                club.Tick(keys, screen && !wake.Happening);
                return;
            }
            if (OnShift)
            {
                Ring(dt);
                return;
            }
            if (reading)
            {
                if (Time.frameCount > began && (keys.Choose || keys.Click || keys.Back)) TakeIt();
                return;
            }
            if (Talking && Time.frameCount > began) Answer();
            Follow();
            Ring(dt);
        }

        /// <summary>While something else has her attention she stands where she is, with her feet on the ground.</summary>
        void Hold(float dt)
        {
            bool free = Now == Part.Playing && !paused && !AtAList && !reading && !Talking && !Looking && !wake.Happening && !map.IsOpen;
            if (input.enabled != free) input.enabled = free;
            if (free || wake.Happening) return;
            if (Talking) wren.Facing = Quaternion.LookRotation(Vector3.ProjectOnPlane(Partner.position - wren.transform.position, Vector3.up)).eulerAngles.y;
            var rider = wren.GetComponent<Rider>();
            if (rider == null || rider.Riding == null) wren.Tick(Vector2.zero, false, false, 0f, dt);
        }

        Transform Partner { get; set; }

        void Answer()
        {
            if (keys.UpOrDown != 0) face.Select(keys.UpOrDown);
            int pointed = face.Choosing && keys.Click ? face.AnswerAt(keys.Pointer) : -1;
            if (keys.Number >= 0) face.Pick(keys.Number);
            else if (pointed >= 0) face.Pick(pointed);
            else if (keys.Choose || keys.Click && !(face.Choosing && Fingers.On)) face.Next(); // a finger beside the answers is no answer
        }

        /// <summary>Works out what comes next from what she has and where she is.</summary>
        void Follow()
        {
            bool here = crossing.Here == Town.LowTown;
            if (!here && happened.HasFlag(Fact.MetOdell) && !happened.HasFlag(Fact.HasTheBell) && HasOnTape(bell))
            {
                crossing.Sleeping = false;
                Happen(Fact.HasTheBell);
                calls.Clear();
                Call("BellOnTape");
            }
            MapPage.Told = !happened.HasFlag(Fact.MetOdell) ? 0f : Story.Evening(happened) == 1 ? ToldOnWednesday : Story.Evening(happened) == 2 ? ToldOnThursday : float.MaxValue;
            Next = Story.Next(happened, here, OnTape());
            goal.Aim(Talking ? goal.Words : Story.Words(Next, !crossing.Sleeping), PlaceOf(Next));

            odellTalks.Words = !Talking && !here && (Next == Aim.MeetOdell || Next == Aim.RecordTheBell || Next == Aim.PlayTheBell || Next == Aim.ShowAda) ? "TALK TO ODELL" : "";
            adaTalks.Words = !Talking && Next == Aim.ShowAda ? "SHOW ADA THE NOTICE" : "";
            notice.Words = here && Next == Aim.FollowTheVoice ? "READ THE NOTICE" : "";
            thursday.Follow(Next, !here, !Talking);
            friday.Follow(Next, !here, !Talking);
            if (!saidMud && Next == Aim.RecordTheBell && wren.transform.position.z > mud.position.z)
            {
                saidMud = true;
                Call("Lakebed");
            }
        }

        void Listen()
        {
            bool notYet = !happened.HasFlag(Fact.HasTheNotice);
            station.OnAir = notYet && !OnShift && Now == Part.Playing && crossing.Here == Town.PellLake;
            cottage.OnAir = notYet && Now == Part.Playing && crossing.Here == Town.LowTown;
            station.Share = Talking && !listening ? 0.22f : 1f;
            chapel.Rings = Now == Part.Playing && crossing.Here == Town.PellLake && happened.HasFlag(Fact.MetOdell) && !happened.HasFlag(Fact.ToldAda);
            score.Hushed = Now == Part.Ending || Now == Part.Card || Now == Part.Between || Talking || thursday.Busy || friday.Busy;
        }

        /// <summary>Whoever is listened to is not frightened. And nobody comes for her before Odell has warned her.</summary>
        void Frighten()
        {
            bool alone = Now == Part.Playing && !paused && !reading && !Talking && !Looking && !wake.Happening && !thursday.Busy && !friday.Busy;
            radio.Quiet = !alone || air.Speaker != "";
            director.Bold = OnShift || happened.HasFlag(Fact.MetOdell);
            echo.Knows = OnShift || happened.HasFlag(Fact.HasTheBell) ? 2 : 1; // whoever has been about for so long has talked to Ada over the fence
            director.Busy = !alone;
            director.Watching = Director.Wanted && alone && calls.Count == 0 && !overTheAir.IsDialogueRunning;
        }

        Transform PlaceOf(Aim aim)
        {
            switch (aim)
            {
                case Aim.MeetOdell: return odell.transform;
                case Aim.RecordTheBell: return crossing.Sleeping ? chapel.transform : crossing.transform;
                case Aim.PlayTheBell:
                case Aim.PlaySomethingFromHome:
                case Aim.RecordSomethingFromHome: return crossing.transform;
                case Aim.ShowAda: return ada.transform;
                default: return Story.Evening(happened) == 3 ? friday.PlaceOf(aim) : thursday.PlaceOf(aim); // or she has to follow her ears
            }
        }

        bool HasOnTape(SoundCue cue)
        {
            for (int i = 0; i < TapeRecorder.TapeCount; i++)
                if (recorder.TapeAt(i).Holds(cue)) return true;
            return false;
        }

        /// <summary>What she could play, if she had to.</summary>
        Story.Kept OnTape()
        {
            var kept = Story.Kept.Nothing;
            for (int i = 0; i < TapeRecorder.TapeCount; i++)
                foreach (Tape.Mark mark in recorder.TapeAt(i).Marks)
                    kept |= thursday.Keeps(mark.Cue) | friday.Keeps(mark.Cue) | (mark.Cue.town == Town.LowTown ? Story.Kept.Bell : mark.Cue.town == Town.PellLake ? Story.Kept.Home : Story.Kept.Nothing);
            return kept;
        }

        // ---- what happens ----

        internal void Happen(Fact fact)
        {
            if (happened.HasFlag(fact) || Aside) return;
            happened |= fact;
            if (crossing.Here == Town.PellLake) Save();
        }

        void Save()
        {
            new SavedGame
            {
                happened = happened,
                selected = recorder.Selected,
                tapes = Enumerable.Range(0, TapeRecorder.TapeCount).Select(i => SavedGame.Pack(recorder.TapeAt(i))).ToArray(),
                weapons = armed.Rack.Where(w => w.Hers || w.Spare > 0).Select(w => new SavedGame.Arm { kind = w.Is, make = w.Made, loaded = w.Loaded, spare = w.Spare, onlyRounds = !w.Hers }).ToArray(),
                coins = purse.Coins,
                level = hunt.Level,
                taken = taken.ToArray(),
                fallen = fallen.ToArray(),
                known = roll.Known.ToArray(),
                written = roll.Written.ToArray(),
                places = director.Places.ToArray(),
                hurt = wounds.Level,
                bandages = wounds.Bandages
            }.Store();
        }

        void Arrive(Town town)
        {
            if (Now != Part.Playing) return;
            HangUp();
            if (town == Town.LowTown)
            {
                if (!happened.HasFlag(Fact.WasInLowTown)) Call("OverThere");
                Happen(Fact.WasInLowTown);
            }
            else if (happened.HasFlag(Fact.HasTheNotice) && !happened.HasFlag(Fact.CameHome))
            {
                Happen(Fact.CameHome);
                Call("Home");
            }
            friday.Arrive(town);
            goal.Remind();
        }

        void GiveTune()
        {
            var tape = new Tape();
            tape.Advance(0.4f);
            tape.Write(tune, 0, 1f);
            tape.Advance(TapeRuns);
            recorder.Insert(1, tape);
            hands.PlayOneShot(unfold, 0.4f);
        }

        // ---- over the air ----

        internal void Call(string node) => calls.Enqueue(node);

        void Ring(float dt)
        {
            if (Talking || Looking || thursday.Busy || friday.Busy || wake.Happening || overTheAir.IsDialogueRunning)
            {
                untilCall = Mathf.Max(untilCall, BetweenCalls);
                return;
            }
            untilCall -= dt;
            if (untilCall > 0f) return;
            string node;
            if (calls.Count > 0) node = calls.Dequeue();
            else if (voices.Count > 0 && crossing.Here == Town.PellLake && recorder.Mode == TapeRecorder.State.Stopped) node = voices.Dequeue();
            else return;
            if (!Thoughts.Contains(node)) air.PressTheKey();
            Run(overTheAir, node, null);
        }

        static async void Run(DialogueRunner runner, string node, Action afterwards)
        {
            try
            {
                await runner.RunDialogue(node);
            }
            catch (OperationCanceledException)
            {
                // Somebody walked away, or the game was closed in the middle of a sentence.
            }
            if (runner != null) afterwards?.Invoke();
        }

        /// <summary>Whatever Odell still wanted to say belongs to before.</summary>
        void HangUp()
        {
            calls.Clear();
            air.HangUp();
        }

        // ---- face to face ----

        /// <param name="then">What happens when they have finished.</param>
        /// <param name="others">Who stands with them and joins in.</param>
        internal void TalkTo(Townsperson person, string node, Action then = null, params Townsperson[] others)
        {
            if (Talking || Now != Part.Playing) return;
            Fact before = happened;
            circle = others.Prepend(person).ToArray();
            Talking = true;
            began = Time.frameCount;
            Partner = person.transform;
            HangUp();
            armed.PutAway();
            recorder.StopRecording();
            foreach (Townsperson one in circle) one.Converse(true);
            shoulders.Begin(wren.transform, person.transform);
            body.Regards = person.transform;
            Run(facing, node, () =>
            {
                foreach (Townsperson one in circle) one.Converse(false);
                photograph.Hide();
                shoulders.End();
                body.Regards = null;
                face.Clear();
                Talking = false;
                wren.Facing = null;
                untilCall = BetweenCalls;
                then?.Invoke();
                if (happened.HasFlag(Fact.ToldAda) && !before.HasFlag(Fact.ToldAda)) EndIt();
            });
        }

        void Speaking(string who, float seconds)
        {
            if (!Talking) return;
            if (who == Hero.Name)
            {
                shoulders.Look(wren.transform);
                return;
            }
            Townsperson one = Array.Find(circle, c => string.Equals(c.CalledBy, who, StringComparison.OrdinalIgnoreCase));
            if (one == null) return; // the voice on the radio has no face
            Partner = body.Regards = one.transform;
            shoulders.Look(one.transform);
            one.Speak(seconds);
        }

        bool listening;

        /// <summary>Nobody says a word until he has stopped.</summary>
        IEnumerator LetHerListen()
        {
            listening = true;
            float takes = station.SkipTo(Broadcast.Poem.Length - 1);
            face.Show("The voice", Broadcast.Poem[Broadcast.Poem.Length - 1], takes);
            yield return new WaitForSeconds(takes);
            listening = false;
        }

        // ---- things to look at ----

        void ShowHer()
        {
            photograph.Show(thursday.Photograph);
            hands.PlayOneShot(unfold, 0.6f);
        }

        /// <summary>Through this, until she has seen enough. Nothing puts her back.</summary>
        internal void LookAt(CinemachineCamera view)
        {
            if (looksThrough != null) looksThrough.gameObject.SetActive(false);
            looksThrough = view;
            began = Time.frameCount;
            if (view != null) view.gameObject.SetActive(true);
        }

        internal void Read(Sheet sheet, Action afterwards)
        {
            if (reading) return;
            reading = true;
            putDown = afterwards;
            began = Time.frameCount;
            Time.timeScale = 0f; // nothing should creep up on her while the player reads
            page.Show(sheet);
            hands.PlayOneShot(unfold);
        }

        /// <summary>She has read it.</summary>
        public void TakeIt()
        {
            if (!reading) return;
            reading = false;
            Time.timeScale = 1f;
            page.Hide();
            HangUp();
            untilCall = BetweenCalls;
            putDown?.Invoke();
        }

        /// <summary>She pulls it off the nail. That stops him in the middle of a word, and it can be heard.</summary>
        void TearItOff()
        {
            notice.gameObject.SetActive(false);
            hands.PlayOneShot(tear);
            Happen(Fact.HasTheNotice);
            Listen();
            WorldSound.Make(new WorldSound(paper, 0, notice.transform.position, paper.carry));
            Call("Tore");
        }

        // ---- the end ----

        internal void EndIt()
        {
            if (Now == Part.Playing) StartCoroutine(End());
        }

        /// <summary>Which chapter it is the end of: the first ends when Ada has heard everything, the second when Nell has been heard, and the third when he has heard her.</summary>
        IEnumerator End()
        {
            int which = !happened.HasFlag(Fact.MetGus) ? 1 : !happened.HasFlag(Fact.HeardNell) ? 2 : 3;
            Now = Part.Ending;
            if (which == 3) friday.Hush();
            HangUp();
            armed.PutAway();
            calls.Clear();
            goal.Aim("", null);
            yield return Darken(1f);
            if (which == 1) yield return ending.Play(wren, ada, air, () => blackGoal = 0f);
            else if (which == 2) yield return thursday.End(ada, air, () => blackGoal = 0f);
            else yield return friday.End(ada, air, Darken, () => blackGoal = 0f);
            yield return Darken(1f);
            if (which == 2) Happen(Fact.HeardNell);
            if (which == 3) Happen(Fact.HeNodded);
            string[] lines = which == 3 ? Story.LastCard(roll.Known.Count) : Cards[which - 1];
            for (int i = 0; i < cardLines.Length; i++) cardLines[i].Words = lines[i];
            Now = Part.Card;
            card.alpha = 1f;
            menu.Open(which < 3 ? new Menu.Row("GO ON", GoOn) : new Menu.Row("WALK ON", WalkOn), new Menu.Row(HomeRow, GoHome), new Menu.Row(LeaveRow, Leave));
        }

        IEnumerator Darken(float to)
        {
            blackGoal = to;
            while (!Mathf.Approximately(black.alpha, to)) yield return null;
        }

        /// <summary>To the next evening.</summary>
        public void GoOn()
        {
            card.alpha = 0f;
            if (happened.HasFlag(Fact.HeardNell)) thursday.Finish();
            else ending.Finish(ada);
            StartCoroutine(NextEvening());
        }

        /// <summary>The chapter is over, the town is not.</summary>
        public void WalkOn()
        {
            card.alpha = 0f;
            friday.Finish(ada);
            input.LookAlong(wren.transform.eulerAngles.y);
            untilCall = FirstCall;
            Play();
            Call("TheLanterns");
        }

        // ---- stopping for a while ----

        public void Pause(bool wanted)
        {
            if (paused == wanted || Now != Part.Playing) return;
            paused = wanted;
            Time.timeScale = paused ? 0f : 1f;
            AudioListener.pause = paused;
            if (!paused)
            {
                staying = null;
                menu.Close();
                return;
            }
            ShowTheStops();
        }

        /// <summary>Somebody calls, or another program comes to the front. Nobody knows whether it comes back, so everything is kept.</summary>
        void OnApplicationPause(bool away)
        {
            if (!away || menu == null) return;
            KeepWhatCanBeKept();
            PlayerPrefs.Save();
            if (!map.IsOpen && !AtAList && !reading && !Looking) Pause(true);
        }

        void ShowTheStops() => menu.Open(
            new Menu.Row("GO ON", () => Pause(false)),
            new Menu.Row("RESTART", Restart),
            new Menu.Row(HomeRow, GoHome),
            new Menu.Row(SettingsRow, () => settings.Open(() =>
            {
                ShowTheStops();
                menu.Select(SettingsRow);
            })),
            new Menu.Row(LeaveRow, Leave));

        const string SettingsRow = "SETTINGS", HomeRow = "HOME", LeaveRow = "LEAVE THE GAME";

        /// <summary>At the range and on a night there is only one beginning. An evening has two, and one of them forgets everything.</summary>
        void Restart()
        {
            if (Practising) Again(Then.Practise);
            else if (OnShift) Again(night.Plan.Number);
            else menu.Open(Menu.Row.Question("RESTART FROM WHERE?"), new Menu.Row("FROM MY LAST STOP", () => Again(Then.GoOn)),
                new Menu.Row("FROM THE VERY BEGINNING", () => Again(Then.Begin)), new Menu.Row("GO ON PLAYING", () => Pause(false)));
        }

        void Again(Then what)
        {
            then = what;
            GoHome();
        }

        /// <summary>A computer has a mouse, and nobody hits this by accident. A thumb is asked first.</summary>
        void Leave()
        {
            if (Phone.Here) AskWhetherToLeave(menu.Aside());
            else Quit();
        }

        void AskWhetherToLeave(Action stay)
        {
            staying = stay;
            menu.Open(Menu.Row.Question("LEAVE THE GAME?"), new Menu.Row("STAY", Stay), new Menu.Row("LEAVE", Quit));
        }

        void Stay()
        {
            Action stay = staying;
            staying = null;
            stay?.Invoke();
        }

        /// <summary>Somebody has swiped from the edge of a phone, or touched its own button. Back from that question is staying.</summary>
        void PhonesBack()
        {
            if (staying != null) Stay();
            else if (menu.IsOpen && !paused) AskWhetherToLeave(menu.Aside());
            else if (paused) Pause(false);
            else
            {
                Pause(true);
                if (paused) AskWhetherToLeave(() => Pause(false));
            }
        }

        void GoHome()
        {
            KeepWhatCanBeKept();
            Time.timeScale = 1f;
            AudioListener.pause = false;
            SceneManager.LoadScene(gameObject.scene.name);
        }

        void Quit()
        {
            KeepWhatCanBeKept();
            Application.Quit();
        }

        /// <summary>Nobody can come back into the middle of Low Town: there the last evening in Pell Lake counts.</summary>
        void KeepWhatCanBeKept()
        {
            if (Now != Part.Title && happened != 0 && crossing.Here == Town.PellLake) Save();
        }

        static void Put(Transform who, Vector3 where, Quaternion facing)
        {
            var body = who.GetComponent<CharacterController>();
            if (body != null) body.enabled = false;
            who.SetPositionAndRotation(where, facing);
            if (who.TryGetComponent(out PlayerMotor motor)) motor.Rest();
            if (body != null) body.enabled = true;
        }
    }
}
