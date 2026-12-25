using System.Collections;
using System.Linq;
using UnityEngine;
using Aim = Drawdown.Story.Aim;
using Fact = Drawdown.Story.Fact;
using Kept = Drawdown.Story.Kept;

namespace Drawdown
{
    /// <summary>Thursday, October 22, 1987. Everything that belongs to the second chapter: Gus and Mina, Mr. Crewe, the siren, the gate book, and what stands behind her.</summary>
    public class SecondEvening : MonoBehaviour
    {
        const float NearHim = 26f, HearsIt = 0.1f;                       // metres, loudness
        const float SirenFirst = 0.8f, Blinks = 0.45f;                   // seconds until he goes, and without any light at all
        const float NotBefore = 2.4f, AtTheLatest = 8f, Turned = 35f;    // seconds and degrees until she sees him
        const float SheIsIn = 1.7f;                                      // metres: she stands where he wanted to
        const float SheSeesHim = 1.05f, DarkAgain = 1f;
        const float Brightest = 9f, Weak = 5f;

        [Header("Who and where")]
        [SerializeField] Townsperson gus;
        [SerializeField] Townsperson mina, crewe;
        [SerializeField] Usable gusTalks, creweTalks, looksAtTheBoard, book, machine;
        [Tooltip("The box of the tape, once it lies beside the machine.")]
        [SerializeField] GameObject box;
        [SerializeField] PlayerMotor wren;
        [SerializeField] TapeRecorder recorder;

        [Header("Mr. Crewe")]
        [SerializeField] SoundCue water;
        [SerializeField] GameObject puddle, shoes;
        [Tooltip("The two halves of the front door. They are locked while he stands there.")]
        [SerializeField] Door[] doors = new Door[0];
        [SerializeField] Door backDoor;
        [SerializeField] PowerCut office;
        [Tooltip("In the doorway of the back room, and beside the desk if she stands in the doorway herself.")]
        [SerializeField] Transform inTheDoorway, besideTheDesk;
        [SerializeField] Light behindHim, onHim;
        [SerializeField] AudioSource him;
        [SerializeField] AudioClip steps, stands;
        [Tooltip("The picture without any light at all.")]
        [SerializeField] CanvasGroup nothing;

        [Header("The siren and the book")]
        [SerializeField] SoundCue siren;
        [SerializeField] Toll pump;
        [SerializeField] Sheet pages, photograph;

        [Header("The garage")]
        [SerializeField] ClueBoard clues;
        [SerializeField] Unity.Cinemachine.CinemachineCamera atTheBoard;
        [SerializeField] NellsReel reel;

        Chapter chapter;
        Roll roll;
        bool saidTape, saidSiren, leaving, cut;
        Transform waits;

        public Door[] Doors => doors;
        public GameObject Shoes => shoes;
        public SoundCue Siren => siren;
        public SoundCue Water => water;
        public Sheet Photograph => photograph;
        public Unity.Cinemachine.CinemachineCamera AtTheBoard => atTheBoard;
        public Transform WhereHeWaits => waits != null ? waits : inTheDoorway;
        public Townsperson[] InTheGarage => new[] { gus, mina };
        /// <summary>Something is happening that nothing else should come into.</summary>
        public bool Busy { get; private set; }

        public void Belongs(Chapter to, Roll voices)
        {
            chapter = to;
            roll = voices;
            nothing.alpha = 0f;
            behindHim.intensity = onHim.intensity = 0f;
            atTheBoard.gameObject.SetActive(false);
            gusTalks.Used += () => chapter.TalkTo(gus, chapter.Next == Aim.ShowGusTheBook ? "GusBook" : "Gus", null, mina);
            creweTalks.Used += () =>
            {
                if (Story.Evening(chapter.Happened) == 2) chapter.TalkTo(crewe, chapter.Happened.HasFlag(Fact.MetCrewe) ? "CreweAgain" : "Crewe", TheTapeRan);
            };
            looksAtTheBoard.Used += () =>
            {
                atTheBoard.Lens.FieldOfView = clues.Fits(Camera.main, atTheBoard.transform.position);
                chapter.LookAt(atTheBoard);
            };
            book.Used += () => chapter.Read(pages, TakeTheBook);
            machine.Used += () =>
            {
                if (chapter.Next == Aim.PlayNell) chapter.EndIt();
            };
            recorder.Played += Played;
            WorldSound.Made += Hear;
            Set(0);
        }

        void OnDestroy()
        {
            if (recorder != null) recorder.Played -= Played;
            WorldSound.Made -= Hear;
        }

        /// <summary>Everything as it has to be after what has happened, when an evening begins or she comes back to it.</summary>
        public void Set(Fact happened)
        {
            bool thursday = Story.Evening(happened) == 2, gone = happened.HasFlag(Fact.CreweLeft) || happened.HasFlag(Fact.HasTheGateBook);
            crewe.gameObject.SetActive(thursday && !gone);
            puddle.SetActive(thursday);
            foreach (Door door in doors) door.Set(locked: thursday && !gone, open: false);
            if (thursday && gone) doors[0].Set(locked: false, open: true);
            cut = thursday && gone;
            office.Level = cut ? 0f : 1f;
            book.gameObject.SetActive(!happened.HasFlag(Fact.HasTheGateBook));
            shoes.SetActive(happened.HasFlag(Fact.HasTheGateBook));
            saidTape = happened.HasFlag(Fact.HeardTheWater);
            saidSiren = gone;
            clues.Show(happened, roll.Known);
        }

        /// <summary>What she can do just now, and whether the siren runs.</summary>
        public void Follow(Aim next, bool here, bool free)
        {
            Fact happened = chapter.Happened;
            bool now = here && free && !Busy && Story.Evening(happened) == 2, met = happened.HasFlag(Fact.MetGus);
            gusTalks.Words = !now ? "" : next == Aim.ShowGusTheNotice ? "SHOW GUS THE NOTICE" : next == Aim.ShowGusTheBook ? "SHOW GUS THE GATE BOOK" : "";
            creweTalks.Words = now && met && !leaving && !happened.HasFlag(Fact.HeardTheWater) ? "TALK TO MR. CREWE" : "";
            looksAtTheBoard.Words = now ? "LOOK AT THE BOARD" : "";
            book.Words = now && met && !happened.HasFlag(Fact.HasTheGateBook) ? "READ THE GATE BOOK" : "";
            machine.Words = now && next == Aim.PlayNell ? "PLAY NELL'S TAPE" : "";
            pump.Rings = here && (next == Aim.RecordTheSiren || next == Aim.PlayTheSiren);
            clues.Show(happened, roll.Known);
            box.SetActive(happened.HasFlag(Fact.ShowedGus));
            if (next == Aim.PlayTheSiren && !saidSiren)
            {
                saidSiren = true;
                chapter.Call("SirenOnTape");
            }
        }

        public Transform PlaceOf(Aim aim)
        {
            switch (aim)
            {
                case Aim.ShowGusTheNotice:
                case Aim.ShowGusTheBook: return gus.transform;
                case Aim.TalkToCrewe:
                case Aim.PlayTheSiren: return crewe.transform;
                case Aim.RecordTheSiren: return pump.transform;
                case Aim.FindTheGateBook: return book.transform;
                case Aim.PlayNell: return machine.transform;
                default: return null;
            }
        }

        public Kept Keeps(SoundCue cue) => cue == siren ? Kept.Siren : cue == water ? Kept.Crewe : Kept.Nothing;

        // ---- what he said ----

        /// <summary>His whole talk is on a tape: an empty one if she has one, otherwise the one in the machine.</summary>
        void TheTapeRan()
        {
            int place = Enumerable.Range(0, TapeRecorder.TapeCount).Select(i => (recorder.Selected + i) % TapeRecorder.TapeCount).FirstOrDefault(i => recorder.TapeAt(i).IsBlank);
            if (!recorder.TapeAt(place).IsBlank) place = recorder.Selected;
            var tape = new Tape();
            int first = Random.Range(0, water.clips.Length);
            for (int i = 0; i < 2; i++)
            {
                int take = (first + i) % water.clips.Length;
                tape.Advance(0.35f);
                tape.Write(water, take, 1f);
                tape.Advance(water.clips[take].length);
            }
            recorder.Insert(place, tape);
            recorder.ChangeTape(place - recorder.Selected);
            if (saidTape) return;
            saidTape = true;
            chapter.Call("TheTapeRan");
        }

        void Played(Tape.Mark mark)
        {
            if (mark.Cue != water || !chapter.Here || chapter.Happened.HasFlag(Fact.HeardTheWater) || !chapter.Happened.HasFlag(Fact.MetCrewe)) return;
            chapter.Happen(Fact.HeardTheWater);
            chapter.Call("OnlyWater");
        }

        // ---- he has to run ----

        void Hear(WorldSound sound)
        {
            if (sound.Cue != siren || !sound.FromTape || leaving || !crewe.gameObject.activeInHierarchy || !chapter.Here || !chapter.Happened.HasFlag(Fact.HeardTheWater)) return;
            if (Vector3.Distance(sound.Position, crewe.transform.position) > NearHim || sound.LoudnessAt(crewe.transform.position) < HearsIt) return;
            StartCoroutine(HeGoes());
        }

        IEnumerator HeGoes()
        {
            leaving = true;
            yield return new WaitForSeconds(SirenFirst);
            Racket.Make(Racket.Kind.Thump, doors[0].transform.position + Vector3.up, 0f);
            yield return NoLight();
            crewe.gameObject.SetActive(false);
            cut = true;
            office.Level = 0f;
            foreach (Door door in doors) door.Set(locked: false, open: false);
            doors[0].Set(locked: false, open: true);
            chapter.Happen(Fact.CreweLeft);
            nothing.alpha = 0f;
            leaving = false;
            yield return new WaitForSeconds(1.4f);
            chapter.Call("HeIsGone");
        }

        IEnumerator NoLight()
        {
            if (Torch.Hers != null) Torch.Hers.Fail(1.6f);
            nothing.alpha = 0.6f;
            yield return null;
            yield return null;
            nothing.alpha = 0.1f;
            yield return new WaitForSeconds(0.08f);
            nothing.alpha = 1f;
            yield return new WaitForSeconds(Blinks);
        }

        // ---- the gate book ----

        void TakeTheBook()
        {
            book.gameObject.SetActive(false);
            crewe.gameObject.SetActive(false);
            chapter.Happen(Fact.HasTheGateBook);
            StartCoroutine(HeStandsThere());
        }

        /// <summary>Her flashlight fails, wet steps come to the door, and when she turns round he is there. For a second.</summary>
        IEnumerator HeStandsThere()
        {
            Busy = true;
            office.Level = 0f;
            backDoor.Set(locked: false, open: true);
            waits = inTheDoorway;
            him.transform.position = waits.position + Vector3.up;
            him.PlayOneShot(steps);
            for (float t = 0f; t < AtTheLatest; t += Time.deltaTime)
            {
                Fail();
                if (Away(inTheDoorway) < SheIsIn) waits = besideTheDesk;
                Transform eye = Camera.main.transform;
                if (t > NotBefore && Vector3.Angle(Vector3.ProjectOnPlane(eye.forward, Vector3.up), Vector3.ProjectOnPlane(waits.position - eye.position, Vector3.up)) < Turned) break;
                yield return null;
            }

            crewe.gameObject.SetActive(true);
            crewe.Watch(waits, wren.transform, 1.5f);
            behindHim.transform.position = waits.position - waits.forward * 1.5f + Vector3.up * 2.05f;
            onHim.transform.position = waits.position + waits.forward * 1.3f + waits.right * 0.8f + Vector3.up * 1.2f;
            him.transform.position = waits.position + Vector3.up;
            him.PlayOneShot(stands);
            chapter.Air.Show("Mr. Crewe", "You had only to ask.", SheSeesHim + 0.8f);
            for (float t = 0f; t < SheSeesHim; t += Time.deltaTime)
            {
                Fail();
                bool lit = t > 0.05f && (t < 0.12f || t > 0.2f && t < 0.86f || t > 0.94f);
                float trembles = 0.75f + 0.5f * Mathf.PerlinNoise(t * 23f, 1f);
                behindHim.intensity = lit ? Brightest * trembles : 0f;
                onHim.intensity = lit ? Weak * trembles : 0f;
                yield return null;
            }
            behindHim.intensity = onHim.intensity = 0f;
            crewe.Watch(null);
            crewe.gameObject.SetActive(false);
            shoes.SetActive(true);
            for (float t = 0f; t < DarkAgain; t += Time.deltaTime)
            {
                Fail();
                yield return null;
            }
            waits = null;
            chapter.Happen(Fact.CreweLeft);
            foreach (Door door in doors) if (door.Locked) door.Set(locked: false, open: false);
            Busy = false;
            chapter.Call("TheBook");
        }

        static void Fail()
        {
            if (Torch.Hers != null) Torch.Hers.Fail(0.3f);
        }

        float Away(Transform place) => Vector3.ProjectOnPlane(place.position - wren.transform.position, Vector3.up).magnitude;

        // ---- Nell ----

        public IEnumerator End(Townsperson ada, Talk words, System.Action lighten) => reel.Play(wren, ada, words, lighten);
        public void Finish() => reel.Finish();
    }
}
