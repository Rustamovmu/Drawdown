using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Drawdown
{
    /// <summary>Whatever people have left about can lie where something else lay. What hangs on pegs or sticks in a log stays there.</summary>
    public static class Scattered
    {
        const float OffTheBoard = 0.002f;

        /// <summary>Where something lies: on what, which way is up there, and which way it points. A house that sleeps takes what lies in it along.</summary>
        readonly struct Spot
        {
            public readonly Transform Inside;
            public readonly Vector3 Point, Up, Along;

            public Spot(Component one)
            {
                Transform it = one.transform;
                Inside = it.parent;
                float half = Half(one);
                Up = half > 0f ? it.right : it.up;
                Along = it.forward;
                Point = it.position - (half > 0f ? Up * (half + OffTheBoard) : Vector3.zero);
            }
        }

        static float Half(Component one) => one is Found found ? found.Half : 0f;

        /// <summary>Those that need a counter or a floor, always in the same order.</summary>
        public static List<Component> Long => Sorted(Found.Everywhere.Where(f => f.Half > 0f && IsLong(f)));

        /// <summary>Those that fit on a shelf.</summary>
        public static List<Component> Small => Sorted(Found.Everywhere.Where(f => !f.Hangs && !IsLong(f)).Cast<Component>().Concat(Bandage.Everywhere));

        static bool IsLong(Found one) => !one.OnlyRounds && one.Is != Weapon.Kind.Pistol && one.Is != Weapon.Kind.Knife;

        static List<Component> Sorted(IEnumerable<Component> all) =>
            all.OrderBy(o => Mathf.RoundToInt(o.transform.position.x * 10f)).ThenBy(o => Mathf.RoundToInt(o.transform.position.z * 10f)).ThenBy(o => o.name).ToList();

        /// <summary>The first goes where the one with the first number was, and so on.</summary>
        public static void Change(List<Component> things, int[] order)
        {
            Spot[] spots = things.Select(t => new Spot(t)).ToArray();
            for (int i = 0; i < things.Count; i++)
            {
                Spot to = spots[order[i]];
                Transform it = things[i].transform;
                float half = Half(things[i]);
                Vector3 along = Vector3.ProjectOnPlane(to.Along, to.Up).normalized;
                it.SetParent(to.Inside, true);
                it.SetPositionAndRotation(to.Point + (half > 0f ? to.Up * (half + OffTheBoard) : Vector3.zero), Quaternion.LookRotation(along, half > 0f ? Vector3.Cross(along, to.Up) : to.Up));
            }
        }
    }
}
