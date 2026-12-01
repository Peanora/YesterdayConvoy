using System;
using System.Reflection;
using NUnit.Framework;

namespace YesterdayConvoy.Tests
{
    public sealed class FormationDifficultyRailTests
    {
        const BindingFlags Instance = BindingFlags.Instance | BindingFlags.NonPublic;
        const float Pitch = 62f;
        const float Tolerance = .001f;

        static readonly Type RailType = typeof(FormationDifficulty).Assembly.GetType("YesterdayConvoy.FormationDifficultyRail", true);

        [Test]
        public void SelectClampsAndViewportMappingIgnoresPaddingWithDeterministicHalfTies()
        {
            object rail = CreateRail();
            Assert.That(Read<int>(rail, "SelectedTier"), Is.EqualTo(1));
            Assert.That(Invoke(rail, "TierAt", Pitch), Is.EqualTo(0));

            Invoke(rail, "Select", 40);
            Assert.That(Read<int>(rail, "SelectedTier"), Is.EqualTo(20));
            Assert.That(Read<float>(rail, "Offset"), Is.Zero);
            Assert.That(Invoke(rail, "TierAt", -Pitch), Is.EqualTo(0));

            Invoke(rail, "Select", 4);
            Assert.That(Invoke(rail, "TierAt", -Pitch), Is.EqualTo(5));
            Assert.That(Invoke(rail, "TierAt", -Pitch / 2f), Is.EqualTo(4));
            Assert.That(Invoke(rail, "TierAt", Pitch / 2f), Is.EqualTo(3));

            Invoke(rail, "Select", -4);
            Assert.That(Read<int>(rail, "SelectedTier"), Is.EqualTo(1));
        }

        [Test]
        public void PointerPreservesClicksThenDragsContinuouslyAndSettlesWithinHalfARow()
        {
            object rail = CreateRail();
            Invoke(rail, "Select", 4);
            float start = Read<float>(rail, "Offset");
            Invoke(rail, "BeginPointer", 100f, 1d);
            Invoke(rail, "MovePointer", 104f, 1.02d);
            Assert.That(Read<float>(rail, "Offset"), Is.EqualTo(start));
            Assert.That(Invoke(rail, "EndPointer", 1.03d, true), Is.False);

            Invoke(rail, "BeginPointer", 100f, 2d);
            Invoke(rail, "MovePointer", 150f, 2.02d);
            Assert.That(Read<float>(rail, "Offset"), Is.EqualTo(start - 50f));
            Assert.That(Read<int>(rail, "SelectedTier"), Is.EqualTo(5));
            Invoke(rail, "Tick", .2f);
            Assert.That(Read<float>(rail, "Offset"), Is.EqualTo(start - 50f));

            Assert.That(Invoke(rail, "EndPointer", 2.12d, true), Is.True);
            Invoke(rail, "Tick", .016f);
            Assert.That(Read<float>(rail, "Offset"), Is.GreaterThan(start - Pitch).And.LessThan(start - 50f));
            Invoke(rail, "Tick", .2f);
            Assert.That(Read<float>(rail, "Offset"), Is.EqualTo(start - Pitch));
            Assert.That(Invoke(rail, "EndPointer", 2.13d, true), Is.False);
        }

        [Test]
        public void WheelMovesAboutOneRowPerNotchAndWaitsForIdleBeforeSettlingPartialMotion()
        {
            object rail = CreateRail();
            Invoke(rail, "Select", 4);
            float start = Read<float>(rail, "Offset");
            Invoke(rail, "ScrollWheel", -3f);
            Assert.That(Read<int>(rail, "SelectedTier"), Is.EqualTo(5));
            Assert.That(Read<float>(rail, "Offset"), Is.EqualTo(start - Pitch));

            Invoke(rail, "ScrollWheel", 1.5f);
            float midpoint = start - Pitch / 2f;
            Assert.That(Read<float>(rail, "Offset"), Is.EqualTo(midpoint).Within(Tolerance));
            Assert.That(Read<int>(rail, "SelectedTier"), Is.EqualTo(4));
            Invoke(rail, "Tick", .04f);
            Assert.That(Read<float>(rail, "Offset"), Is.EqualTo(midpoint).Within(Tolerance));

            Invoke(rail, "Tick", .2f);
            Assert.That(Read<float>(rail, "Offset"), Is.EqualTo(start));
        }

        [Test]
        public void InputCannotScrollPastEndpointsAndExplicitSelectionCancelsPendingMotion()
        {
            object rail = CreateRail();
            Invoke(rail, "ScrollWheel", 50f);
            Assert.That(Read<int>(rail, "SelectedTier"), Is.EqualTo(1));
            Invoke(rail, "BeginPointer", 0f, 1d);
            Invoke(rail, "MovePointer", 5000f, 1.02d);
            Assert.That(Read<int>(rail, "SelectedTier"), Is.EqualTo(20));
            Assert.That(Read<float>(rail, "Offset"), Is.Zero);

            Invoke(rail, "Select", 8);
            Invoke(rail, "MovePointer", 100f, 1.03d);
            Assert.That(Invoke(rail, "EndPointer", 1.04d, true), Is.False);
            Invoke(rail, "Tick", .2f);
            Assert.That(Read<int>(rail, "SelectedTier"), Is.EqualTo(8));
            Assert.That(Read<float>(rail, "Offset"), Is.EqualTo(12 * Pitch));
        }

        [TestCase(18f, 12)]
        [TestCase(-18f, 8)]
        public void FreshFastReleaseEasesToAtMostTwoAdditionalTiers(float pointerMovement, int targetTier)
        {
            object rail = CreateRail();
            Invoke(rail, "Select", 10);
            Invoke(rail, "BeginPointer", 100f, 1d);
            Invoke(rail, "MovePointer", 100f + pointerMovement, 1.012d);
            float releaseOffset = 10 * Pitch - pointerMovement;
            Assert.That(Read<float>(rail, "Offset"), Is.EqualTo(releaseOffset));
            Assert.That(Read<int>(rail, "SelectedTier"), Is.EqualTo(10));
            Assert.That(Invoke(rail, "EndPointer", 1.02d, true), Is.True);
            Assert.That(Read<float>(rail, "Offset"), Is.EqualTo(releaseOffset));

            float targetOffset = (20 - targetTier) * Pitch;
            Invoke(rail, "Tick", .094f);
            Assert.That(Read<float>(rail, "Offset"), Is.EqualTo(releaseOffset + .875f * (targetOffset - releaseOffset)).Within(Tolerance));
            Invoke(rail, "Tick", .094f);
            Assert.That(Read<float>(rail, "Offset"), Is.EqualTo(targetOffset).Within(Tolerance));
            Assert.That(Read<int>(rail, "SelectedTier"), Is.EqualTo(targetTier));
        }

        [TestCase(.12d, true)]
        [TestCase(.012d, false)]
        public void SlowOrCancelledReleaseSettlesToTheNearestTier(double dragSeconds, bool allowMomentum)
        {
            object rail = CreateRail();
            Invoke(rail, "Select", 10);
            Invoke(rail, "BeginPointer", 100f, 1d);
            Invoke(rail, "MovePointer", 124f, 1d + dragSeconds);
            Assert.That(Invoke(rail, "EndPointer", 1.01d + dragSeconds, allowMomentum), Is.True);
            Invoke(rail, "Tick", .2f);
            Assert.That(Read<float>(rail, "Offset"), Is.EqualTo(10 * Pitch));
        }

        [Test]
        public void NewPointerWheelSelectionAndFocusCancelStopInFlightMomentum()
        {
            object rail = CreateRail();
            StartGlide(rail, 1d);
            float interrupted = Read<float>(rail, "Offset");
            Invoke(rail, "BeginPointer", 100f, 1.09d);
            Invoke(rail, "Tick", .2f);
            Assert.That(Read<float>(rail, "Offset"), Is.EqualTo(interrupted));
            Invoke(rail, "MovePointer", 108f, 1.12d);
            Assert.That(Read<float>(rail, "Offset"), Is.EqualTo(interrupted - 8f).Within(Tolerance));

            StartGlide(rail, 2d);
            interrupted = Read<float>(rail, "Offset");
            Invoke(rail, "ScrollWheel", -3f);
            Invoke(rail, "Tick", .04f);
            Assert.That(Read<float>(rail, "Offset"), Is.EqualTo(interrupted - Pitch).Within(Tolerance));

            StartGlide(rail, 3d);
            interrupted = Read<float>(rail, "Offset");
            Invoke(rail, "CancelMomentum");
            Invoke(rail, "Tick", .2f);
            Assert.That(Read<float>(rail, "Offset"), Is.EqualTo(interrupted));

            StartGlide(rail, 4d);
            Invoke(rail, "Select", 15);
            Invoke(rail, "Tick", .2f);
            Assert.That(Read<float>(rail, "Offset"), Is.EqualTo(5 * Pitch));
        }

        static void StartGlide(object rail, double time)
        {
            Invoke(rail, "Select", 10);
            Invoke(rail, "BeginPointer", 100f, time);
            Invoke(rail, "MovePointer", 118f, time + .012d);
            Invoke(rail, "EndPointer", time + .02d, true);
            Invoke(rail, "Tick", .05f);
        }

        static object CreateRail() => Activator.CreateInstance(RailType, nonPublic: true);

        static object Invoke(object rail, string name, params object[] args) =>
            RailType.GetMethod(name, Instance).Invoke(rail, args);

        static T Read<T>(object rail, string name) => (T)RailType.GetProperty(name, Instance).GetValue(rail);
    }
}
