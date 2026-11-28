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
            Invoke(rail, "BeginPointer", 100f);
            Invoke(rail, "MovePointer", 104f);
            Assert.That(Read<float>(rail, "Offset"), Is.EqualTo(start));
            Assert.That(Invoke(rail, "EndPointer"), Is.False);

            Invoke(rail, "BeginPointer", 100f);
            Invoke(rail, "MovePointer", 150f);
            Assert.That(Read<float>(rail, "Offset"), Is.EqualTo(start - 50f));
            Assert.That(Read<int>(rail, "SelectedTier"), Is.EqualTo(5));
            Invoke(rail, "Tick", .2f);
            Assert.That(Read<float>(rail, "Offset"), Is.EqualTo(start - 50f));

            Assert.That(Invoke(rail, "EndPointer"), Is.True);
            Invoke(rail, "Tick", .016f);
            Assert.That(Read<float>(rail, "Offset"), Is.GreaterThan(start - Pitch).And.LessThan(start - 50f));
            Invoke(rail, "Tick", .2f);
            Assert.That(Read<float>(rail, "Offset"), Is.EqualTo(start - Pitch));
            Assert.That(Invoke(rail, "EndPointer"), Is.False);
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
            Invoke(rail, "BeginPointer", 0f);
            Invoke(rail, "MovePointer", 5000f);
            Assert.That(Read<int>(rail, "SelectedTier"), Is.EqualTo(20));
            Assert.That(Read<float>(rail, "Offset"), Is.Zero);

            Invoke(rail, "Select", 8);
            Invoke(rail, "MovePointer", 100f);
            Assert.That(Invoke(rail, "EndPointer"), Is.False);
            Invoke(rail, "Tick", .2f);
            Assert.That(Read<int>(rail, "SelectedTier"), Is.EqualTo(8));
            Assert.That(Read<float>(rail, "Offset"), Is.EqualTo(12 * Pitch));
        }

        static object CreateRail() => Activator.CreateInstance(RailType, nonPublic: true);

        static object Invoke(object rail, string name, params object[] args) =>
            RailType.GetMethod(name, Instance).Invoke(rail, args);

        static T Read<T>(object rail, string name) => (T)RailType.GetProperty(name, Instance).GetValue(rail);
    }
}
