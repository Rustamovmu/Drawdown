using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Drawdown
{
    /// <summary>
    /// The Pell Lake Rod and Gun Club. Whoever chooses it from the title has every weapon, rounds that do not run out, and a list
    /// from which everything that lives here can be called. In the story it is only a place in the woods.
    /// </summary>
    public class GunClub : MonoBehaviour
    {
        public enum Guest { Drowned, Dogs, Stag, Giant, Tenant, Echo, Lamplighter, Birds, Deer, Fox, Crows }

        public static string Another => Fingers.On ? "THAT WAS THAT. THE GHOST CALLS THE NEXT ONE." : "THAT WAS THAT. TAB CALLS THE NEXT ONE.";
        const string Calls = "CALL SOMETHING";
        static string Waits => Fingers.On ? "TOUCH THE GHOST, AND CHOOSE WHO SHALL COME." : "PRESS TAB, AND CHOOSE WHO SHALL COME.";
        const int Most = 5, Loads = 6, Bandages = 2;
        const float LiesFor = 5f, Aside = 5f, HearsBetter = 1.3f, WalksFaster = 1.25f, Bells = 10f;

        static readonly (string name, string how)[] Guests =
        {
            ("THE DROWNED", "IT STANDS STILL. STAB IT FROM BEHIND, OR SHOOT TWICE."),
            ("THE DOGS", "WHEN A LEAP MISSES, HIT ONCE. ON THEIR FEET, TWICE."),
            ("THE STAG", "FIRE FROM BEHIND THE CAR. WHEN IT CRASHES, FIRE AGAIN."),
            ("THE MOSS GIANT", "WHEN ITS FISTS STICK, HIT ITS BACK HARD. THREE TIMES."),
            ("THE TENANT", "IT IS IN THE HOUSE. CUT IT WHILE LIGHT FALLS ON IT."),
            ("THE ECHO", "RECORD IT, PLAY IT ITS OWN VOICE, AND STRIKE."),
            ("THE LAMPLIGHTER", "ONLY THE BELL GUN HURTS HIM. SHOOT HIS LAMP OUT FIRST."),
            ("THE WIRE BIRDS", "SHOOT INTO THEM UNTIL SO FEW ARE LEFT THAT THEY GO."),
            ("THREE DEER", "AIM WHERE THE NECK BEGINS. ONE SHOT WITH THE RIFLE."),
            ("A FOX", "ONE SHOT, IF YOU ARE FAST. EVERY NOISE DRIVES IT AWAY."),
            ("CROWS", "THEY FLY AT THE FIRST SHOT. THE SHOTGUN IS FOR THEM.")
        };

        [SerializeField] PlayerMotor wren;
        [SerializeField] WakeOnTheShore wake;
        [SerializeField] Wildlife woods;
        [SerializeField] GoalHud goal;
        [Tooltip("In the order of the guests, as far as they are made anew each time.")]
        [SerializeField] GameObject[] samples = new GameObject[0];
        [SerializeField] WireBirds birds;
        [Tooltip("The middle of the wire they sit on.")]
        [SerializeField] Transform wire;
        [SerializeField] Home house;
        [Tooltip("Where she stands, and what stands far away from there.")]
        [SerializeField] Transform stand, far;
        [SerializeField] Transform[] rounds = new Transform[0];
        [SerializeField] Tin[] tins = new Tin[0];
        [SerializeField] Menu list;
        [SerializeField] HandLettering beside;

        readonly List<GameObject> here = new List<GameObject>();
        readonly List<Guest> which = new List<Guest>();
        Armed armed;
        Wounds wounds;
        Struggle struggle;
        Guest? last;
        bool held, shown, broken;

        public Transform Stand => stand;
        public Home House => house;
        public Menu List => list;
        public bool Choosing => list.IsOpen;
        /// <summary>What stands beside the list.</summary>
        public string Tells => beside.Words;
        /// <summary>Everything that has been called and is still about.</summary>
        public IReadOnlyList<GameObject> Here => here;

        public static string NameOf(Guest who) => Guests[(int)who].name;
        public static string HowItDies(Guest who) => Guests[(int)who].how;

        void Awake()
        {
            armed = wren.GetComponent<Armed>();
            wounds = wren.GetComponent<Wounds>();
            struggle = wren.GetComponent<Struggle>();
        }

        /// <summary>From now on nothing comes that has not been called.</summary>
        public void Begin()
        {
            foreach (GameObject one in samples) one.SetActive(false);
            foreach (IHunter one in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).OfType<IHunter>().ToArray()) ((MonoBehaviour)one).gameObject.SetActive(false);
            woods.SendAway();
            armed.Own(Weapon.Kind.Pistol, Weapon.Of(Weapon.Kind.Pistol).Holds);
            foreach (Weapon one in armed.Rack)
                if (one.Made == Weapon.Make.Plain) armed.Own(one.Is, one.Can.Holds);
                else if (!one.Hers) one.Receive(one.Can.Holds);
            wake.Shore = stand;
            goal.Hint = Calls;
            goal.Aim(Waits, null);
            Refill();
        }

        /// <param name="may">She has nothing else to attend to.</param>
        public void Tick(MenuKeys keys, bool may)
        {
            if (Choosing)
            {
                list.Tick(keys);
                beside.Words = Choosing && list.Selected < Guests.Length ? Guests[list.Selected].how : "";
                if (keys.Back) Close();
                return;
            }
            bool pressed = keys.Goal && !held;
            held = keys.Goal;
            if (pressed && may && !struggle.Held)
            {
                Open();
                return;
            }
            Refill();
            foreach (Tin one in tins) if (one.Lies > LiesFor) one.StandsUp();
            Point();
        }

        // ---- the list ----

        void Open()
        {
            Time.timeScale = 0f;
            AudioListener.pause = true;
            var rows = Enumerable.Range(0, Guests.Length).Select(i => new Menu.Row(Guests[i].name, () =>
            {
                Close();
                Call((Guest)i);
            })).ToList();
            rows.Add(new Menu.Row("SEND THEM ALL AWAY", () =>
            {
                Close();
                SendAway();
            }));
            rows.Add(new Menu.Row("GO ON", Close));
            list.Open(rows.ToArray());
            beside.Words = Guests[0].how;
        }

        void Close()
        {
            list.Close();
            Time.timeScale = 1f;
            AudioListener.pause = false;
        }

        // ---- who comes ----

        public void Call(Guest who)
        {
            last = who;
            shown = false;
            goal.Aim(HowItDies(who), who == Guest.Tenant ? house.transform : null);
            goal.Remind();
            if (who == Guest.Birds)
            {
                birds.gameObject.SetActive(false); // they all sit there again
                birds.gameObject.SetActive(true);
            }
            else if (who >= Guest.Deer) woods.Call(who - Guest.Deer, far.position);
            else
            {
                // One house has one Tenant, and one voice has one Echo: the last one makes room.
                if (who is Guest.Tenant or Guest.Echo && which.Contains(who)) Dismiss(which.IndexOf(who));
                if (here.Count >= Most) Dismiss(0);
                Bring(who);
            }
        }

        void Bring(Guest who)
        {
            Vector3 at = far.position + far.right * (Aside * (here.Count % 3 - 1) * (who == Guest.Giant ? 0f : 1f));
            at = Footpath.OnGround(at, Physics.DefaultRaycastLayers & ~(1 << Townsperson.Layer), true);
            GameObject it = Instantiate(samples[(int)who], who == Guest.Dogs ? Vector3.zero : at, who == Guest.Dogs ? Quaternion.identity : far.rotation, transform);
            it.name = "Called, " + who;
            it.transform.localScale = samples[(int)who].transform.lossyScale;
            // What it has to know before it wakes.
            if (it.TryGetComponent(out Stag stag)) stag.Configure(wren.transform, new[] { new Pose(at, far.rotation), new Pose(at + far.right * Aside, far.rotation) });
            if (it.TryGetComponent(out MossGiant giant)) giant.Lies(new[] { at, stand.position + stand.forward * Aside });
            if (it.TryGetComponent(out Echo echo))
            {
                echo.Called = true;
                echo.Knows = 2;
                echo.Broke += _ => broken = true;
                broken = false;
            }
            if (it.TryGetComponent(out Tenant tenant)) tenant.Called = true;
            if (it.TryGetComponent(out Lamplighter tall)) tall.Harden(Bells);
            it.SetActive(true);
            // And what it does once it is awake.
            if (it.TryGetComponent(out Drowned drowned)) drowned.Sharpen(HearsBetter, WalksFaster);
            if (giant != null) giant.Rouse();
            if (tenant != null) house.Haunted();
            if (it.TryGetComponent(out Lamplighter lamp)) lamp.BeginRounds(rounds.Select(r => r.position).ToArray(), 0);
            if (who == Guest.Dogs) it.GetComponentInChildren<Pack>().ComeFrom(at);
            here.Add(it);
            which.Add(who);
            foreach (IHunter one in Hunting(it)) wake.Include(one);
        }

        static IEnumerable<IHunter> Hunting(GameObject it) => it.GetComponentsInChildren<MonoBehaviour>(true).OfType<IHunter>();

        void Dismiss(int i)
        {
            foreach (IHunter one in Hunting(here[i])) wake.Forget(one);
            here[i].SetActive(false);
            Destroy(here[i]);
            here.RemoveAt(i);
            which.RemoveAt(i);
        }

        public void SendAway()
        {
            while (here.Count > 0) Dismiss(0);
            birds.gameObject.SetActive(false);
            woods.SendAway();
            last = null;
            goal.Aim("", null);
        }

        /// <summary>The last of its kind that has been called.</summary>
        GameObject One(Guest who)
        {
            int i = which.LastIndexOf(who);
            return i < 0 ? null : here[i];
        }

        /// <summary>It is here, and not only on its way.</summary>
        public bool Come(Guest who)
        {
            switch (who)
            {
                case Guest.Birds: return birds.isActiveAndEnabled && birds.Alive(0) > 0;
                case Guest.Deer: return woods.Deer[0].gameObject.activeInHierarchy;
                case Guest.Fox: return woods.Foxes[0].gameObject.activeInHierarchy;
                case Guest.Crows: return woods.Birds[0].gameObject.activeInHierarchy;
            }
            GameObject it = One(who);
            if (it == null) return false;
            if (who == Guest.Dogs) return it.GetComponentInChildren<Pack>().Now != Pack.Mood.Away;
            if (it.TryGetComponent(out Echo echo)) return echo.Now != Echo.Mood.Away;
            return !it.TryGetComponent(out Tenant tenant) || tenant.Now > Tenant.Mood.Near;
        }

        public Transform PlaceOf(Guest who) => who switch
        {
            Guest.Birds => wire,
            Guest.Deer => woods.Deer[0].transform,
            Guest.Fox => woods.Foxes[0].transform,
            Guest.Crows => woods.Birds[0].transform,
            Guest.Tenant => house.transform,
            Guest.Dogs => One(who)?.GetComponentInChildren<Pack>().transform,
            _ => One(who)?.transform
        };

        public bool Dead(Guest who)
        {
            switch (who)
            {
                case Guest.Birds: return birds.isActiveAndEnabled && birds.Of(0) == WireBirds.Mood.Gone;
                case Guest.Deer: return Come(who) && woods.Deer.Any(d => d.Dead);
                case Guest.Fox: return Come(who) && woods.Foxes[0].Dead;
                case Guest.Crows: return Come(who) && woods.Birds[0].Alive == 0;
                case Guest.Tenant: return house.Dead;
            }
            GameObject it = One(who);
            if (it == null) return false;
            if (who == Guest.Dogs) return it.GetComponentInChildren<Pack>().Beaten;
            if (who == Guest.Echo) return broken;
            if (who == Guest.Lamplighter) return it.GetComponent<Lamplighter>().Fallen;
            return it.GetComponent<IMortal>() is IMortal one && one.Dead;
        }

        /// <summary>A ring round it once it is there, and a word when it has fallen.</summary>
        void Point()
        {
            if (last is not Guest who) return;
            if (Dead(who))
            {
                last = null;
                goal.Aim(Another, null);
            }
            else if (!shown && Come(who) && who != Guest.Echo) // that one she has to find by ear
            {
                shown = true;
                goal.Aim(HowItDies(who), PlaceOf(who));
            }
        }

        void Refill()
        {
            foreach (Weapon one in armed.Rack)
                if (one.Hers && !one.Can.Swings && !one.Endless && one.Spare < one.Can.Holds * Loads) one.Find(0, one.Can.Holds * Loads - one.Spare);
            if (wounds.Bandages < Bandages) wounds.Restore(wounds.Level, Bandages);
        }
    }
}
