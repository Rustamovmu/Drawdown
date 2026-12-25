using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace Drawdown.Tests
{
    public class MapTests
    {
        [Test]
        public void EveryNameCanBeWritten()
        {
            foreach (var one in PlaceNames.All)
                foreach (char letter in one.Name.Where(l => l != ' ')) Assert.IsTrue(HandAlphabet.CanWrite(letter), one.Name + " has a " + letter);
        }

        [Test]
        public void EveryPlaceIsOnTheMapAndHasItsOwnName()
        {
            foreach (var one in PlaceNames.All)
            {
                Assert.That(one.At.x, Is.InRange(Land.West + 20f, Land.East - 20f), one.Name);
                Assert.That(one.At.y, Is.InRange(Land.South + 20f, Land.North - 20f), one.Name);
            }
            CollectionAssert.AllItemsAreUnique(PlaceNames.All.Select(p => p.Name));
        }

        [Test]
        public void EveryRoadAndEveryYardHasAName()
        {
            string[] without = { "Back lane", "Camp lane", "Mill lane", "Cemetery lane", "Farm lane", "Fair lane", "Club lane" }; // the way to a place that has one
            foreach (var road in Land.Roads.Where(r => !without.Contains(r.Name))) Assert.IsTrue(PlaceNames.All.Any(p => p.Name == road.Name.ToUpperInvariant()), road.Name);
            string[] nameless = { "House A", "House B", "House C", "House D", "Cabin 1", "Cabin 2", "Cabin 3", "Cabin 4", "Car park" };
            foreach (var plot in Land.Plots.Where(p => !nameless.Contains(p.Name)))
                Assert.Less(PlaceNames.All.Where(p => p.Beside != PlaceNames.Side.On).Min(p => Vector2.Distance(p.At, plot.Centre)), 32f, plot.Name + " is not on the map");
        }

        [TestCase(0f, -120f, "MAIN STREET")]
        [TestCase(0f, 40f, "LAKE STREET")]
        [TestCase(-300f, -28f, "COUNTY ROAD")]
        [TestCase(31f, -50f, "DINER")]
        [TestCase(12f, 58f, "RADIO STATION")]
        [TestCase(-469f, -152f, "THE CORN")]
        [TestCase(-60f, 200f, "THE LAKE")]
        [TestCase(400f, 300f, "THE WOODS")]
        public void ItSaysWhereSheIs(float x, float z, string name) => Assert.AreEqual(name, PlaceNames.Where(new Vector3(x, 0f, z)));
    }
}
