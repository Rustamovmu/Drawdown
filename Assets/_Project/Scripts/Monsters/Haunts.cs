using UnityEngine;

namespace Drawdown
{
    /// <summary>Where they are when nobody has disturbed them, as seen on the map: x, z.</summary>
    public static class Haunts
    {
        const float WayWidth = 4.6f, BedWidth = 9.5f;

        /// <summary>From the bed of the hill behind Holt's cabin, down to the county road and along it.</summary>
        public static readonly Vector2[] Way =
        {
            new Vector2(-111f, -99f), new Vector2(-96f, -91f), new Vector2(-90f, -76f), new Vector2(-88f, -58f), new Vector2(-84f, -45f), new Vector2(-70f, -38.6f), new Vector2(-50f, -36.4f)
        };

        public const float BedYaw = 58f;

        /// <summary>Between the road and the trees, where headlights sweep over them as the road turns.</summary>
        public static readonly Vector2[] Bends = { new Vector2(-240f, -55.6f), new Vector2(158f, -68.6f), new Vector2(240f, -69f) };
        public static readonly float[] BendYaws = { 38f, -62f, -40f };

        /// <summary>On the lakebed, away from the way she comes.</summary>
        public static readonly Vector2[] Mud =
        {
            new Vector2(-17f, 129f), new Vector2(-29f, 135f), new Vector2(-20f, 147f), new Vector2(17f, 131f),
            new Vector2(27f, 140f), new Vector2(20f, 153f), new Vector2(-33f, 160f), new Vector2(31f, 168f)
        };

        /// <summary>Metres from the middle of the way it takes.</summary>
        public static float FromTheWay(float x, float z)
        {
            var at = new Vector2(x, z);
            float best = float.MaxValue;
            for (int i = 1; i < Way.Length; i++)
            {
                Vector2 a = Way[i - 1], along = Way[i] - a;
                float t = Mathf.Clamp01(Vector2.Dot(at - a, along) / along.sqrMagnitude);
                best = Mathf.Min(best, (at - a - along * t).sqrMagnitude);
            }
            return Mathf.Sqrt(best);
        }

        /// <summary>How far outside it is: no tree has stood there for a long time.</summary>
        public static float Outside(float x, float z)
        {
            if (x < -135f || x > -30f || z < -125f || z > -20f) return 100f;
            Vector2 bed = Way[0] + new Vector2(Mathf.Sin(BedYaw * Mathf.Deg2Rad), Mathf.Cos(BedYaw * Mathf.Deg2Rad)) * 2.5f;
            return Mathf.Min(FromTheWay(x, z) - WayWidth, Vector2.Distance(bed, new Vector2(x, z)) - BedWidth);
        }
    }
}
