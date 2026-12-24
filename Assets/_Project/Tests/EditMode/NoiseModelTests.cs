using System;
using NUnit.Framework;

namespace Drawdown.Tests
{
    public class NoiseModelTests
    {
        const float Walk = 1.7f;
        const float Run = 5f;

        [Test]
        public void StandingStillIsSilentOnEverySurface()
        {
            foreach (Surface surface in Enum.GetValues(typeof(Surface)))
            {
                Assert.AreEqual(0f, NoiseModel.Radius(0f, Stance.Standing, surface), surface.ToString());
                Assert.AreEqual(0f, NoiseModel.Radius(0f, Stance.Crouching, surface), surface.ToString());
            }
        }

        [Test]
        public void WalkingOnRoadCarriesFourMetres()
        {
            Assert.AreEqual(4f, NoiseModel.Radius(Walk, Stance.Standing, Surface.Road), 0.01f);
        }

        [Test]
        public void RunningIsMoreThanTwiceAsLoudAsWalking()
        {
            float walk = NoiseModel.Radius(Walk, Stance.Standing, Surface.Road);
            float run = NoiseModel.Radius(Run, Stance.Standing, Surface.Road);
            Assert.Greater(run, walk * 2f);
        }

        [Test]
        public void RunningOnRoadCarriesAlmostElevenMetres()
        {
            Assert.AreEqual(10.7f, NoiseModel.Radius(Run, Stance.Standing, Surface.Road), 0.2f);
        }

        [Test]
        public void CrouchingIsQuieterAtTheSameSpeed()
        {
            Assert.Less(
                NoiseModel.Radius(1.2f, Stance.Crouching, Surface.Road),
                NoiseModel.Radius(1.2f, Stance.Standing, Surface.Road));
        }

        [Test]
        public void SurfaceChangesHowFarFootstepsCarry()
        {
            float road = NoiseModel.Radius(Walk, Stance.Standing, Surface.Road);
            Assert.Greater(NoiseModel.Radius(Walk, Stance.Standing, Surface.Gravel), road);
            Assert.Less(NoiseModel.Radius(Walk, Stance.Standing, Surface.Grass), road);
            Assert.Greater(NoiseModel.Radius(Walk, Stance.Standing, Surface.Leaves), road, "dry leaves give her away");
        }
    }
}
