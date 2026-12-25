using UnityEngine;

namespace Drawdown
{
    /// <summary>Whether one can see it, what one hears of it, and what is left when it has been torn.</summary>
    public class TenantPresence : MonoBehaviour
    {
        const float Rustles = 0.8f, StandsBy = 0.12f, Comes = 3f, Stops = 14f; // in the light it is quiet at once
        const int Scraps = 70;
        const float Light = 5.5f, Torn = 1.4f;

        [SerializeField] Tenant mind;
        [SerializeField] TenantBody body;
        [SerializeField] AudioSource boards, rustle, voice, tearing;
        [SerializeField] SoundCue creaks;
        [SerializeField] AudioClip takes;
        [SerializeField] AudioClip[] tears = new AudioClip[0], holes = new AudioClip[0];
        [SerializeField] ParticleSystem dust;

        Tenant.Mood last;

        public TenantBody Body => body;

        void Awake()
        {
            mind.Creaks += Creak;
            mind.Hit += Hole;
            mind.Torn += Tear;
            Show();
        }

        void OnDestroy()
        {
            mind.Creaks -= Creak;
            mind.Hit -= Hole;
            mind.Torn -= Tear;
        }

        bool There => mind.Now != Tenant.Mood.Away && mind.Now != Tenant.Mood.Near;

        void Update()
        {
            Show();
            if (mind.Now != last && mind.Now == Tenant.Mood.Taking) voice.PlayOneShot(takes);
            last = mind.Now;
            float wanted = !There || mind.Lit ? 0f : Mathf.Lerp(StandsBy, Rustles, Mathf.Clamp01(mind.Speed / 1.9f));
            rustle.volume = Mathf.MoveTowards(rustle.volume, wanted, (wanted > rustle.volume ? Comes : Stops) * Time.deltaTime);
            if (rustle.volume > 0f && !rustle.isPlaying) rustle.Play();
            else if (rustle.volume <= 0f && rustle.isPlaying) rustle.Pause();
        }

        void Show()
        {
            if (body.gameObject.activeSelf != There) body.gameObject.SetActive(There);
        }

        void Creak(Vector3 at, int take)
        {
            boards.transform.position = at;
            boards.pitch = Random.Range(0.9f, 1.06f);
            if (take < creaks.clips.Length) boards.PlayOneShot(creaks.clips[take]);
        }

        void Hole(Vector3 at, bool paper)
        {
            if (!paper) return; // nothing is where it was
            voice.PlayOneShot(holes[Random.Range(0, holes.Length)]);
            Dust(at, 5);
        }

        void Tear(Vector3 push)
        {
            tearing.transform.SetParent(null, true); // the next time it is in another house
            tearing.transform.position = body.transform.position + Vector3.up * 1.2f;
            tearing.PlayOneShot(tears[Random.Range(0, tears.Length)]);
            Dust(body.transform.position + Vector3.up * 1.2f, 18);
            Shards.Of(body.Skin, push * Torn, mind.Prey.GetComponent<Collider>(), Scraps, Light);
        }

        void Dust(Vector3 at, int puffs)
        {
            for (int i = 0; i < puffs; i++)
                dust.Emit(new ParticleSystem.EmitParams
                {
                    position = at + Random.insideUnitSphere * 0.2f, velocity = Random.insideUnitSphere * 0.6f,
                    startSize = Random.Range(0.2f, 0.6f), startLifetime = Random.Range(1.2f, 3f), rotation = Random.Range(0f, 360f)
                }, 1);
        }
    }
}
