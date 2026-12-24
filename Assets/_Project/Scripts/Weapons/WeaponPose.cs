using UnityEngine;

namespace Drawdown
{
    /// <summary>
    /// Where a weapon is while she carries, aims, loads or swings it, seen from her right shoulder: x to her right, y up, z ahead.
    /// Her arms follow it (see WrenBody).
    /// </summary>
    public static class WeaponPose
    {
        const float BoltFrom = 0.32f, BoltUntil = 1.15f;    // seconds after a shot in which her hand works the bolt

        /// <summary>How far her chest turns to the right, in degrees, so that her left hand can reach.</summary>
        public static float Turn(Weapon.Kind kind, float raise, float swing)
        {
            if (kind == Weapon.Kind.Knife) return swing >= 0f ? Mathf.Lerp(16f, -20f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.10f, 0.30f, swing))) * (1f - Mathf.InverseLerp(0.5f, 1f, swing)) : Mathf.Lerp(0f, 12f, raise);
            if (swing >= 0f) return Mathf.Lerp(24f, -26f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.08f, 0.42f, swing))) * (1f - Mathf.InverseLerp(0.6f, 1f, swing)) + 24f * Mathf.InverseLerp(0.6f, 1f, swing);
            switch (kind)
            {
                case Weapon.Kind.Rifle: return Mathf.Lerp(24f, 46f, raise);
                case Weapon.Kind.Shotgun: return Mathf.Lerp(18f, 34f, raise);
                case Weapon.Kind.Pistol: return Mathf.Lerp(0f, 8f, raise);
                default: return Mathf.Lerp(0f, 24f, raise);
            }
        }

        /// <summary>Her left hand holds it too.</summary>
        public static bool BothHands(Weapon.Kind kind, float raise)
        {
            if (kind == Weapon.Kind.Rifle || kind == Weapon.Kind.Shotgun) return true;
            return raise > 0.35f && kind != Weapon.Kind.Hatchet && kind != Weapon.Kind.Knife;
        }

        /// <param name="aim">Where she aims, seen from her body.</param>
        public static Pose At(Weapon.Kind kind, float raise, Vector3 aim, float swing, float loading, float sinceShot, float kick)
        {
            Pose pose;
            if (swing >= 0f) pose = Swinging(kind, swing);
            else pose = Between(Carried(kind), Aimed(kind, aim), Mathf.SmoothStep(0f, 1f, raise));
            if (loading >= 0f)
            {
                // It tips over so that she can see what she is doing.
                float down = Mathf.SmoothStep(0f, 1f, Mathf.Min(loading, 1f - loading) * 6f);
                pose = Between(pose, Opened(kind), down);
            }
            float push = kick * Mathf.Exp(-sinceShot * 8f) * Mathf.Clamp01(sinceShot * 60f + 0.4f);
            pose.position -= pose.rotation * Vector3.forward * (0.07f * push) - Vector3.up * (0.015f * push);
            pose.rotation = pose.rotation * Quaternion.Euler(-9f * push, 1.5f * push, 0f);
            return pose;
        }

        /// <summary>0 while her right hand holds the grip, 1 when it is at the bolt.</summary>
        public static float AtTheBolt(Weapon.Kind kind, float sinceShot, out float drawn)
        {
            float t = Mathf.InverseLerp(BoltFrom, BoltUntil, sinceShot);
            drawn = Mathf.Sin(Mathf.Clamp01((t - 0.25f) / 0.5f) * Mathf.PI);
            if (kind != Weapon.Kind.Rifle || t <= 0f || t >= 1f) return 0f;
            return Mathf.SmoothStep(0f, 1f, Mathf.Min(t, 1f - t) * 4f);
        }

        static Pose Carried(Weapon.Kind kind)
        {
            switch (kind)
            {
                case Weapon.Kind.Rifle: return Facing(new Vector3(-0.05f, -0.27f, 0.20f), new Vector3(-0.72f, -0.36f, 0.60f), Vector3.up);
                case Weapon.Kind.Shotgun: return Facing(new Vector3(-0.02f, -0.34f, 0.20f), new Vector3(-0.55f, -0.50f, 0.70f), Vector3.up);
                case Weapon.Kind.Pistol: return Facing(new Vector3(0.06f, -0.46f, 0.12f), new Vector3(0f, -0.88f, 0.48f), Vector3.up);
                case Weapon.Kind.Hatchet: return Facing(new Vector3(0.08f, -0.47f, 0.07f), new Vector3(0f, -0.35f, 0.94f), Vector3.up);
                case Weapon.Kind.Knife: return Facing(new Vector3(0.09f, -0.45f, 0.10f), new Vector3(-0.10f, -0.42f, 0.90f), Vector3.up);
                default: return Facing(new Vector3(0.05f, -0.17f, 0.22f), new Vector3(0.10f, 0.74f, -0.66f), new Vector3(0f, -0.66f, -0.75f));
            }
        }

        static Pose Aimed(Weapon.Kind kind, Vector3 aim)
        {
            Quaternion way = Quaternion.LookRotation(aim);
            switch (kind)
            {
                case Weapon.Kind.Rifle: return new Pose(new Vector3(-0.055f, 0.015f, 0.05f) + way * new Vector3(0f, 0.035f, 0.30f), way);
                case Weapon.Kind.Shotgun: return new Pose(new Vector3(-0.07f, -0.05f, 0f) + way * new Vector3(0f, 0f, 0.30f), way);
                case Weapon.Kind.Pistol: return new Pose(way * new Vector3(-0.13f, 0.10f, 0.42f), way);
                case Weapon.Kind.Knife: return Facing(new Vector3(0.05f, -0.24f, 0.24f), new Vector3(-0.22f, 0.10f, 0.97f), Vector3.up);
                case Weapon.Kind.Hatchet: return Facing(new Vector3(0.06f, 0.12f, 0.16f), new Vector3(0.05f, 0.80f, -0.60f), new Vector3(0f, -0.60f, -0.80f));
                default: return Facing(new Vector3(0.02f, 0.02f, 0.20f), new Vector3(0.28f, 0.84f, -0.46f), new Vector3(0f, -0.48f, -0.87f));
            }
        }

        static Pose Opened(Weapon.Kind kind)
        {
            switch (kind)
            {
                case Weapon.Kind.Rifle: return Facing(new Vector3(-0.06f, -0.20f, 0.22f), new Vector3(-0.35f, 0.18f, 0.92f), new Vector3(-0.35f, 0.94f, 0f));
                case Weapon.Kind.Shotgun: return Facing(new Vector3(-0.04f, -0.22f, 0.24f), new Vector3(-0.30f, -0.62f, 0.72f), Vector3.up);
                default: return Facing(new Vector3(-0.08f, -0.10f, 0.30f), new Vector3(-0.35f, 0.25f, 0.90f), new Vector3(0.45f, 0.9f, 0f));
            }
        }

        // A swing: held back, round to the side, through the middle, and past it.
        static Pose Swinging(Weapon.Kind kind, float t)
        {
            Pose ready = Aimed(kind, Vector3.forward);
            if (kind == Weapon.Kind.Knife)
            {
                // Back to her ribs, and straight in from below.
                Pose drawn = Facing(new Vector3(0.10f, -0.33f, 0.02f), new Vector3(-0.10f, 0.05f, 1f), Vector3.up), stab = Facing(new Vector3(-0.12f, -0.13f, 0.55f), new Vector3(-0.06f, 0.16f, 1f), new Vector3(-0.4f, 0.9f, 0f));
                if (t < 0.14f) return Between(ready, drawn, Mathf.SmoothStep(0f, 1f, t / 0.14f));
                if (t < 0.29f) return Between(drawn, stab, Mathf.Sin((t - 0.14f) / 0.15f * Mathf.PI * 0.5f));
                if (t < 0.40f) return stab;
                return Between(stab, ready, Mathf.SmoothStep(0f, 1f, (t - 0.40f) / 0.5f));
            }
            bool chop = kind == Weapon.Kind.Hatchet;
            Pose half = chop ? Facing(new Vector3(0.04f, 0.16f, 0.32f), new Vector3(0f, 0.95f, 0.30f), new Vector3(0f, 0.30f, -0.95f)) : Facing(new Vector3(0.08f, -0.04f, 0.30f), new Vector3(0.90f, 0.26f, 0.22f), new Vector3(0.1f, 0f, -1f));
            Pose blow = chop ? Facing(new Vector3(-0.08f, -0.08f, 0.47f), new Vector3(-0.05f, 0.10f, 1f), Vector3.up) : Facing(new Vector3(-0.17f, -0.12f, 0.44f), new Vector3(0.05f, 0.02f, 1f), Vector3.right);
            Pose past = chop ? Facing(new Vector3(-0.16f, -0.40f, 0.36f), new Vector3(-0.30f, -0.76f, 0.56f), new Vector3(-0.1f, 0.56f, 0.8f)) : Facing(new Vector3(-0.36f, -0.10f, 0.30f), new Vector3(-0.95f, 0.08f, -0.05f), Vector3.forward);
            if (t < 0.17f) return Between(ready, half, Mathf.SmoothStep(0f, 1f, t / 0.17f));
            if (t < 0.29f) return Between(half, blow, (t - 0.17f) / 0.12f);
            if (t < 0.42f) return Between(blow, past, Mathf.Sin((t - 0.29f) / 0.13f * Mathf.PI * 0.5f));
            return Between(past, ready, Mathf.SmoothStep(0f, 1f, (t - 0.52f) / 0.44f));
        }

        static Pose Facing(Vector3 at, Vector3 along, Vector3 up) => new Pose(at, Quaternion.LookRotation(along, up));

        static Pose Between(Pose a, Pose b, float share) => new Pose(Vector3.Lerp(a.position, b.position, share), Quaternion.Slerp(a.rotation, b.rotation, share));
    }
}
