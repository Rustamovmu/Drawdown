using UnityEngine;

namespace Drawdown
{
    /// <summary>What there is of it in the world: which cast stands there, what comes out of it, and what is left when it breaks.</summary>
    public class EchoPresence : MonoBehaviour
    {
        const float Murmurs = 0.75f, MurmursFrom = 20f, Grinds = 0.5f, Fades = 1.4f;
        const float HersLower = 0.93f;

        [SerializeField] Echo mind;
        [SerializeField] EchoBody[] casts = new EchoBody[2];
        [SerializeField] AudioSource voice, murmur, grind, breaking;
        [SerializeField] AudioClip takes, everybody;
        [SerializeField] AudioClip[] breaks = new AudioClip[0];
        [SerializeField] ParticleSystem dust;

        bool taking;

        public EchoBody Worn => casts[mind.Wears];

        void Awake()
        {
            mind.Says += Say;
            mind.Broke += Break;
            Show();
        }

        void OnDestroy()
        {
            mind.Says -= Say;
            mind.Broke -= Break;
        }

        void Say(SoundCue cue, int take)
        {
            voice.Stop();
            voice.pitch = cue.spoken ? HersLower : 1f;
            if (take < cue.clips.Length && cue.clips[take] != null) voice.PlayOneShot(cue.clips[take]);
        }

        void Update()
        {
            Show();
            bool there = mind.Now != Echo.Mood.Away;
            float away = there ? Vector3.Distance(mind.Prey.position, transform.position) : 99f;
            bool quiet = !there || mind.Now == Echo.Mood.Still || voice.isPlaying && mind.Now == Echo.Mood.Calling;
            Loop(murmur, quiet ? 0f : Murmurs * Mathf.InverseLerp(MurmursFrom, 4f, away));
            Loop(grind, there ? Grinds * Mathf.Clamp01(mind.Speed / 2.5f) : 0f);
            bool has = mind.Now == Echo.Mood.Taking;
            if (has && !taking)
            {
                voice.Stop();
                voice.pitch = 1f;
                voice.PlayOneShot(takes);
            }
            taking = has;
        }

        void Show()
        {
            for (int i = 0; i < casts.Length; i++)
            {
                bool there = mind.Now != Echo.Mood.Away && i == mind.Wears;
                if (casts[i].gameObject.activeSelf != there) casts[i].gameObject.SetActive(there);
            }
        }

        static void Loop(AudioSource source, float volume)
        {
            source.volume = Mathf.MoveTowards(source.volume, volume, Fades * Time.deltaTime);
            if (source.volume > 0f && !source.isPlaying) source.Play();
            else if (source.volume <= 0f && source.isPlaying) source.Stop();
        }

        /// <summary>It was hollow. What comes out of it is everybody it has ever called with.</summary>
        void Break(Vector3 push)
        {
            voice.Stop();
            Show();
            breaking.transform.SetParent(null, true); // the next time it is somewhere else
            breaking.transform.position = transform.position + Vector3.up * 1.2f;
            breaking.PlayOneShot(breaks[Random.Range(0, breaks.Length)]);
            breaking.PlayOneShot(everybody, 0.9f);
            Shards.Of(Worn.Skin, push, mind.Prey.GetComponent<Collider>());
            for (int i = 0; i < 26; i++)
                dust.Emit(new ParticleSystem.EmitParams
                {
                    position = transform.position + Vector3.up * Random.Range(0.1f, 1.7f) + Random.insideUnitSphere * 0.25f, velocity = push * Random.Range(0.2f, 1.6f) + Random.insideUnitSphere * 0.7f,
                    startSize = Random.Range(0.3f, 0.9f), startLifetime = Random.Range(1.6f, 4f), rotation = Random.Range(0f, 360f)
                }, 1);
        }
    }
}
