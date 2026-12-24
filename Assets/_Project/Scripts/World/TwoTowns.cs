using System.Collections.Generic;
using UnityEngine;

namespace Drawdown
{
    /// <summary>Puts away whatever belongs to the town that is not here, and swaps it piece by piece as the front goes past.</summary>
    [DefaultExecutionOrder(50)] // after the crossing has moved its front
    public class TwoTowns : MonoBehaviour
    {
        const float LampFades = 2.2f, Flares = 1.6f;    // a lamp's share of its light each second, and how far it overshoots
        const float WallMargin = 0.55f;                 // metres she is set down in front of a wall that was not there
        const float ChestHeight = 1.1f;
        const float Loose = 3.5f;                       // the edge is torn, so it can be this far from where the numbers say

        class Lamp
        {
            public Light Light;
            public Town Town;
            public float Full, Level, Overshoot;
        }

        [SerializeField] Crossing crossing;
        [SerializeField] PlayerMotor wren;
        [SerializeField] BelongsTo[] things = new BelongsTo[0];

        readonly List<(Renderer part, Town town)> seen = new List<(Renderer, Town)>();
        readonly List<(Collider part, Town town)> solid = new List<(Collider, Town)>();
        readonly List<(Behaviour part, Town town)> minds = new List<(Behaviour, Town)>();
        readonly List<Lamp> lamps = new List<Lamp>();
        Town lastHere;
        bool settled, ready;

        public void Configure(Crossing theCrossing, params BelongsTo[] everything)
        {
            crossing = theCrossing;
            things = everything;
            ready = false;
        }

        public void LooksAfter(PlayerMotor player) => wren = player;

        void Start() => Tick(0f);

        void Update() => Tick(Time.deltaTime);

        public void Tick(float deltaTime)
        {
            if (!ready) Collect();
            if (crossing.Underway || !settled)
            {
                Swap();
                settled = !crossing.Underway;
            }
            else if (lastHere != crossing.Here) Swap();
            lastHere = crossing.Here;
            Burn(deltaTime);
        }

        void Collect()
        {
            ready = true;
            seen.Clear();
            solid.Clear();
            minds.Clear();
            lamps.Clear();
            foreach (BelongsTo thing in things)
            {
                foreach (var part in thing.GetComponentsInChildren<Renderer>(true)) seen.Add((part, thing.town));
                foreach (var part in thing.GetComponentsInChildren<Collider>(true)) solid.Add((part, thing.town));
                foreach (var part in thing.GetComponentsInChildren<Light>(true))
                    if (part.intensity > 0f) lamps.Add(new Lamp { Light = part, Town = thing.town, Full = part.intensity }); // the others are not lamps: something else makes them shine
                foreach (var part in thing.minds) minds.Add((part, thing.town));
            }
            foreach (Lamp lamp in lamps) lamp.Level = crossing.TownAt(lamp.Light.transform.position) == lamp.Town ? 1f : 0f;
            settled = false;
        }

        void Swap()
        {
            Town outside = crossing.TownAt(crossing.transform.position + Vector3.right * 10000f);
            Vector3 centre = crossing.transform.position;
            foreach (var (part, town) in seen)
            {
                if (!crossing.Underway)
                {
                    part.enabled = town == outside; // the small hole shows the ground and the rain, never a slice of a house
                    continue;
                }
                // Where the front cuts through something, both versions are drawn and the shader decides between them.
                Bounds bounds = part.bounds;
                part.enabled = town == outside ? Furthest(bounds, centre) > crossing.Front - Loose : Nearest(bounds, centre) < crossing.Front + Loose;
            }

            bool walls = false;
            foreach (var (part, town) in solid)
            {
                bool there = crossing.TownAt(Middle(part)) == town;
                walls |= there && !part.enabled;
                part.enabled = there;
            }
            foreach (var (part, town) in minds) part.enabled = crossing.TownAt(part.transform.position) == town;
            if (walls) SetHerDown();
        }

        /// <summary>If a house has come up around her, she is put down in front of it.</summary>
        void SetHerDown()
        {
            if (wren == null) wren = FindFirstObjectByType<PlayerMotor>();
            if (wren == null) return;
            Physics.SyncTransforms();
            Vector3 her = wren.transform.position;
            Vector3 from = crossing.transform.position + Vector3.up * ChestHeight, way = her + Vector3.up * ChestHeight - from;
            if (way.magnitude < WallMargin) return;
            foreach (RaycastHit hit in Physics.RaycastAll(from, way.normalized, way.magnitude + 0.3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (hit.normal.y > 0.7f || !IsNew(hit.collider)) continue;
                Bounds around = hit.collider.bounds;
                around.Expand(0.5f);
                if (!around.Contains(wren.transform.position + Vector3.up * ChestHeight)) continue; // it is only on the way to her
                Vector3 back = from + way.normalized * Mathf.Max(0f, hit.distance - WallMargin);
                if ((back - from).sqrMagnitude < (her + Vector3.up * ChestHeight - from).sqrMagnitude) her = new Vector3(back.x, Mathf.Max(back.y - ChestHeight, Ground(back)), back.z);
            }
            if (her == wren.transform.position) return;
            var body = wren.GetComponent<CharacterController>();
            body.enabled = false;
            wren.transform.position = her;
            wren.Rest();
            body.enabled = true;
        }

        bool IsNew(Collider part)
        {
            foreach (var (other, town) in solid)
                if (other == part) return town == crossing.TownAt(crossing.transform.position);
            return false;
        }

        static float Ground(Vector3 chest) =>
            Physics.Raycast(chest, Vector3.down, out RaycastHit floor, 4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? floor.point.y + 0.02f : float.MinValue;

        /// <summary>The old lamps gutter out as it reaches them, and the others catch, too bright at first.</summary>
        void Burn(float deltaTime)
        {
            foreach (Lamp lamp in lamps)
            {
                bool lit = crossing.TownAt(lamp.Light.transform.position) == lamp.Town;
                if (!crossing.Underway) lamp.Level = lit ? 1f : 0f;
                else if (lit && lamp.Level <= 0f) lamp.Overshoot = Flares;
                lamp.Level = Mathf.MoveTowards(lamp.Level, lit ? 1f : 0f, LampFades * deltaTime * (lit ? 2f : 1f));
                lamp.Overshoot = crossing.Underway ? Mathf.MoveTowards(lamp.Overshoot, 0f, deltaTime * 1.1f) : 0f;
                bool steady = lamp.Level >= 1f && lamp.Overshoot <= 0f;
                float unsteady = steady ? 1f : 0.55f + 0.9f * Mathf.PerlinNoise(Time.time * 19f, lamp.Full + lamp.Light.transform.position.z);
                lamp.Light.intensity = lamp.Full * lamp.Level * (1f + lamp.Overshoot) * unsteady;
                lamp.Light.enabled = lamp.Level > 0f;
            }
        }

        static Vector3 Middle(Collider part)
        {
            // Colliders that are switched off have no bounds, so ask their shape.
            switch (part)
            {
                case MeshCollider mesh when mesh.sharedMesh != null: return part.transform.TransformPoint(mesh.sharedMesh.bounds.center);
                case BoxCollider box: return part.transform.TransformPoint(box.center);
                case CapsuleCollider capsule: return part.transform.TransformPoint(capsule.center);
                case SphereCollider sphere: return part.transform.TransformPoint(sphere.center);
                default: return part.transform.position;
            }
        }

        static float Nearest(Bounds b, Vector3 centre)
        {
            float x = Mathf.Max(0f, Mathf.Abs(centre.x - b.center.x) - b.extents.x), z = Mathf.Max(0f, Mathf.Abs(centre.z - b.center.z) - b.extents.z);
            return Mathf.Sqrt(x * x + z * z);
        }

        static float Furthest(Bounds b, Vector3 centre)
        {
            float x = Mathf.Abs(centre.x - b.center.x) + b.extents.x, z = Mathf.Abs(centre.z - b.center.z) + b.extents.z;
            return Mathf.Sqrt(x * x + z * z);
        }
    }
}
