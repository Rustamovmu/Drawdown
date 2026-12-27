using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using Aim = Drawdown.Story.Aim;
using Fact = Drawdown.Story.Fact;
using Kept = Drawdown.Story.Kept;

namespace Drawdown
{
    /// <summary>Friday, October 23, 1987. Everything that belongs to the third chapter: the lake, the boat, the gate under the dam, the question, and Nell.</summary>
    public class ThirdEvening : MonoBehaviour
    {
        const float SinksFor = 60f, AllOut = 75f;                           // seconds
        const float AtTheStage = 6f, FarFromIt = 15f, OldLineFrom = 10f;    // metres
        const float Behind = 2.6f, HeStands = 1.5f, Blinks = 0.4f;          // seconds
        const float NearTheCottage = 26f, SaysItAgain = 9f;
        const float DeepFrom = 76f, DeepTo = 112f, Passes = 9f, PassesBy = 13f, BelowBy = 2.1f, ItsLight = 60f;
        const float Copies = 2.2f;

        [Header("Who and where")]
        [SerializeField] Townsperson mina;
        [SerializeField] Townsperson crewe;
        [SerializeField] Usable minaTalks, creweTalks, turns, machine;
        [SerializeField] PlayerMotor wren;
        [SerializeField] TapeRecorder recorder;
        [SerializeField] Crossing crossing;
        [SerializeField] WakeOnTheShore wake;
        [SerializeField] Lamplighter it;
        [SerializeField] LamplighterRounds rounds;
        [SerializeField] Drowned[] drowned = new Drowned[0];
        [Tooltip("Where they stand on Friday, between the shore and the deep water.")]
        [SerializeField] Vector3[] theirPlaces = new Vector3[0];

        [Header("The lake")]
        [SerializeField] Lake lake;
        [SerializeField] Rowboat boat;
        [Tooltip("The same boat, when it lay on the lakebed.")]
        [SerializeField] GameObject stranded;
        [SerializeField] Transform shore, shoreBerth, stage, stageBerth, minaStands, creweStands, wakes;
        [SerializeField] GameObject herLantern;
        [SerializeField] HandWheel wheel;
        [SerializeField] Light below;
        [SerializeField] AudioSource deep;

        [Header("Mr. Crewe")]
        [SerializeField] GameObject puddle;
        [SerializeField] AudioSource him;
        [SerializeField] AudioClip steps, stands;
        [SerializeField] CanvasGroup nothing;

        [Header("Nell")]
        [SerializeField] SoundCue nell;
        [SerializeField] AudioSource stolen, reel;
        [SerializeField] AudioClip on, off;
        [SerializeField] Transform cottage;
        [SerializeField] LastRound last;
        [SerializeField] Lanterns lanterns;

        Chapter chapter;
        Roll roll;
        Rider rider;
        Transform usualShore;
        bool minaWaits, heIsHere, copying, saidWater, saidLight, saidLine, saidNell;
        float sinceCloser = 99f;

        public SoundCue Nell => nell;
        public Transform TheStage => stage;
        public Transform TheShore => shore;
        /// <summary>Somebody else's voice, in the set on the doorstep.</summary>
        public bool SomethingCalls => stolen.isPlaying;
        public bool HeIsHimself => last.HeIsHimself;
        public int ComeUp => last.ComeUp;
        public int Lanterns => lanterns.Lit;
        /// <summary>Something is happening that nothing else should come into.</summary>
        public bool Busy { get; private set; }

        public void Belongs(Chapter to, Roll voices)
        {
            chapter = to;
            roll = voices;
            rider = wren.GetComponent<Rider>();
            usualShore = wake.Shore;
            below.enabled = false;
            minaTalks.Used += () => chapter.TalkTo(mina, "Mina", () => GiveNell());
            creweTalks.Used += () =>
            {
                if (chapter.Next == Aim.TellCrewe) chapter.TalkTo(crewe, "CreweCounts", () => StartCoroutine(HeGoes()));
            };
            turns.Used += () => wheel.Turn();
            wheel.Opened += Opens;
            machine.Used += () =>
            {
                if (chapter.Next == Aim.CopyNell && !copying) StartCoroutine(Copy());
            };
            recorder.Played += Played;
            wake.Washed += Washed;
            roll.Learned += OneMore;
            Set(0);
        }

        void OnDestroy()
        {
            if (recorder != null) recorder.Played -= Played;
            if (wake != null) wake.Washed -= Washed;
            if (roll != null) roll.Learned -= OneMore;
        }

        static bool Has(Fact happened, Fact what) => happened.HasFlag(what);

        /// <summary>Everything as it has to be after what has happened, when an evening begins or she comes back to it.</summary>
        public void Set(Fact happened)
        {
            bool friday = Story.Evening(happened) == 3, over = Has(happened, Fact.HeNodded), rowing = friday && !over && !Has(happened, Fact.Ashore);
            boat.gameObject.SetActive(friday);
            stranded.SetActive(!friday);
            lake.Stand(!rowing ? Land.WaterY : Has(happened, Fact.GateOpen) ? Lake.LetOut : Lake.Full);
            wake.Shore = rowing ? wakes : usualShore;
            if (friday) Moor(rowing && Has(happened, Fact.AtTheDam) ? stageBerth : shoreBerth);
            wheel.Set(Has(happened, Fact.GateOpen) && rowing);
            Waits(friday && !over);
            puddle.SetActive(rowing && Has(happened, Fact.ToldCrewe));
            heIsHere = false;
            if (friday && !rowing || Has(happened, Fact.ToldCrewe)) crewe.gameObject.SetActive(false);
            if (rowing && Has(happened, Fact.GateOpen) && !Has(happened, Fact.ToldCrewe)) StartCoroutine(HeComes());
            if (rowing)
                for (int i = 0; i < drowned.Length && i < theirPlaces.Length; i++)
                {
                    if (drowned[i].Dead || !drowned[i].gameObject.activeSelf) continue;
                    Vector3 at = theirPlaces[i];
                    drowned[i].ComesUp(new Vector3(at.x, Land.Drawn(at.x, at.z), at.z), Quaternion.Euler(0f, 40f + i * 97f, 0f));
                }
            saidWater = saidLight = Has(happened, Fact.AtTheDam);
            saidLine = Has(happened, Fact.Ashore);
            saidNell = false;
            rounds.enabled = !over;
            it.gameObject.SetActive(!over && !rounds.Gone);
            lanterns.Light(over ? roll.Known.Count + 2 : 0);
        }

        /// <summary>At the water, with a lantern, so that Wren finds her way back.</summary>
        void Waits(bool there)
        {
            herLantern.SetActive(there);
            if (there) mina.Watch(minaStands, wren.transform, WrenBody.EyeLevel);
            else if (minaWaits) mina.Watch(null);
            minaWaits = there;
        }

        void Moor(Transform berth) => boat.Lie(new Pose(berth.position, berth.rotation));

        bool OnFoot => rider.Riding == null && !wake.Happening;
        static float Apart(Vector3 a, Vector3 b) => Vector3.ProjectOnPlane(a - b, Vector3.up).magnitude;

        /// <summary>What she can do just now, and where she is.</summary>
        public void Follow(Aim next, bool here, bool free)
        {
            Fact happened = chapter.Happened;
            if (Story.Evening(happened) != 3) return;
            bool now = here && free && !Busy;
            minaTalks.Words = now && next == Aim.MeetMina ? "TALK TO MINA" : "";
            creweTalks.Words = now && heIsHere && next == Aim.TellCrewe ? "TELL MR. CREWE" : "";
            turns.Words = now && next == Aim.OpenTheGate && !wheel.Turning && !wheel.Open ? "TURN THE WHEEL" : "";
            machine.Words = now && next == Aim.CopyNell && !copying ? "COPY NELL'S TAPE" : "";
            boat.Barred = !Has(happened, Fact.MetMina) || Has(happened, Fact.GateOpen) && !Has(happened, Fact.ToldCrewe) || Has(happened, Fact.Ashore);
            sinceCloser += Time.deltaTime;

            bool calls = !here && !crossing.Underway && next == Aim.LetHimHearHer && chapter.Now == Chapter.Part.Playing;
            if (calls != stolen.isPlaying)
            {
                stolen.volume = stolen.pitch = 1f;
                if (calls) stolen.Play();
                else stolen.Stop();
            }
            if (next == Aim.CopyNell && here && !saidNell)
            {
                saidNell = true;
                chapter.Call("NellIsGone");
            }
            if (!here || Has(happened, Fact.Ashore)) return;

            float fromTheStage = Apart(wren.transform.position, stage.position);
            if (boat.Occupied && !saidWater)
            {
                saidWater = true;
                chapter.Call("OnTheWater");
            }
            if (boat.Occupied && !saidLight && boat.transform.position.x > DeepFrom && boat.transform.position.x < DeepTo)
            {
                saidLight = true;
                StartCoroutine(PassesUnderneath());
            }
            if (Has(happened, Fact.MetMina) && !Has(happened, Fact.AtTheDam) && OnFoot && fromTheStage < AtTheStage)
            {
                chapter.Happen(Fact.AtTheDam);
                chapter.Call("TheWheel");
            }
            if (!Has(happened, Fact.ToldCrewe)) return;
            if (!saidLine && boat.Occupied && fromTheStage > OldLineFrom)
            {
                saidLine = true;
                chapter.Call("TheOldLine");
            }
            if (OnFoot && fromTheStage > FarFromIt) Lands();
        }

        void Lands()
        {
            chapter.Happen(Fact.Ashore);
            lake.Sink(Land.WaterY, AllOut);
            wake.Shore = usualShore;
            chapter.Call("BackOnLand");
        }

        public Transform PlaceOf(Aim aim)
        {
            switch (aim)
            {
                case Aim.MeetMina: return mina.transform;
                case Aim.RowToTheDam: return rider.Riding == null ? boat.transform : wheel.transform;
                case Aim.OpenTheGate: return wheel.transform;
                case Aim.TellCrewe: return crewe.transform;
                case Aim.RowBack: return rider.Riding == null ? boat.transform : mina.transform;
                case Aim.CopyNell: return machine.transform;
                case Aim.PlayNellOutside: return crossing.transform;
                case Aim.LetHimHearHer: return cottage;
                default: return null;
            }
        }

        public Kept Keeps(SoundCue cue) => cue == nell ? Kept.Nell : Kept.Nothing;

        public void Arrive(Town town)
        {
            if (town == Town.LowTown && chapter.Happened.HasFlag(Fact.Ashore) && !chapter.Happened.HasFlag(Fact.HeNodded)) chapter.Call("NotHer");
        }

        // ---- her voice ----

        /// <summary>On an empty tape if she has one, otherwise on the one in the machine.</summary>
        void GiveNell()
        {
            int place = Enumerable.Range(0, TapeRecorder.TapeCount).Select(i => (recorder.Selected + i) % TapeRecorder.TapeCount).FirstOrDefault(i => recorder.TapeAt(i).IsBlank);
            if (!recorder.TapeAt(place).IsBlank) place = recorder.Selected;
            var tape = new Tape();
            tape.Advance(0.06f);
            tape.Write(nell, 0, 1f);
            tape.Advance(nell.clips[0].length);
            recorder.Insert(place, tape);
            recorder.ChangeTape(place - recorder.Selected);
        }

        IEnumerator Copy()
        {
            copying = true;
            reel.PlayOneShot(on);
            yield return new WaitForSeconds(0.7f);
            reel.clip = nell.clips[0];
            reel.Play();
            yield return new WaitForSeconds(Copies);
            reel.Stop();
            reel.PlayOneShot(off);
            GiveNell();
            copying = false;
        }

        void Played(Tape.Mark mark)
        {
            if (mark.Cue != nell || chapter.Here || crossing.Underway || chapter.Next != Aim.LetHimHearHer || wake.Happening) return;
            if (Apart(wren.transform.position, cottage.position) < NearTheCottage) chapter.EndIt();
            else if (sinceCloser > SaysItAgain)
            {
                sinceCloser = 0f;
                chapter.Call("CloserToTheCottage");
            }
        }

        // ---- out there ----

        /// <summary>Caught on the way there or back, she lies on the shore, and the boat has come home by itself.</summary>
        void Washed()
        {
            if (boat.gameObject.activeSelf && !Has(chapter.Happened, Fact.Ashore)) Moor(shoreBerth);
        }

        IEnumerator PassesUnderneath()
        {
            chapter.Call("UnderTheBoat");
            Vector3 aside = boat.transform.right;
            below.enabled = true;
            deep.Play();
            bool rocked = false;
            for (float t = 0f; t < 1f; t += Time.deltaTime / Passes)
            {
                Vector3 at = boat.transform.position + aside * Mathf.Lerp(-PassesBy, PassesBy, t);
                at.y = Mathf.Max(lake.Level - BelowBy, Land.Drawn(at.x, at.z) + 0.6f);
                below.transform.position = at;
                deep.transform.position = at;
                below.intensity = ItsLight * Mathf.Sin(t * Mathf.PI) * (0.85f + 0.3f * Mathf.PerlinNoise(Time.time * 4f, 2f));
                if (!rocked && t > 0.5f)
                {
                    rocked = true;
                    boat.Rock(0.75f);
                }
                yield return null;
            }
            below.enabled = false;
        }

        // ---- the gate, and who owns it ----

        void Opens()
        {
            lake.Sink(Lake.LetOut, SinksFor);
            chapter.Happen(Fact.GateOpen);
            StartCoroutine(HeComes());
        }

        IEnumerator HeComes()
        {
            yield return new WaitForSeconds(0.6f);
            chapter.Call("SomebodyIsHere");
            him.transform.position = creweStands.position + Vector3.up;
            him.PlayOneShot(steps);
            yield return new WaitForSeconds(Behind);
            puddle.SetActive(true);
            crewe.gameObject.SetActive(true);
            crewe.Watch(creweStands, wren.transform, HeStands);
            heIsHere = true;
        }

        IEnumerator HeGoes()
        {
            if (Torch.Hers != null) Torch.Hers.Fail(1.2f);
            him.PlayOneShot(stands, 0.6f);
            nothing.alpha = 1f;
            heIsHere = false;
            crewe.Watch(null);
            crewe.gameObject.SetActive(false);
            yield return new WaitForSeconds(Blinks);
            nothing.alpha = 0f;
            chapter.Call("OnlyAPuddle");
        }

        // ---- the end ----

        /// <summary>From now on nothing takes her any more.</summary>
        public void Hush()
        {
            wake.Off = true;
            it.LetGo();
            it.enabled = false;
        }

        public IEnumerator End(Townsperson ada, Talk words, Func<float, IEnumerator> darken, Action lighten)
        {
            yield return last.HearsHer(wren, words, lighten);
            yield return darken(1f);
            words.Clear();
            crossing.SnapTo(Town.PellLake);
            last.TakeAway();
            rounds.enabled = false;
            stolen.Stop();
            lake.Stand(Land.WaterY);
            herLantern.SetActive(false);
            yield return last.GoesUp(wren, ada, words, roll.Known, lighten);
        }

        public void Finish(Townsperson ada)
        {
            last.Finish(ada);
            minaWaits = false;
            wake.Off = false;
            Set(chapter.Happened);
        }

        void OneMore(Lost one)
        {
            if (chapter.Happened.HasFlag(Fact.HeNodded)) lanterns.Light(roll.Known.Count + 2);
        }
    }
}
