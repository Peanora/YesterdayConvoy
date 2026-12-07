using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;

namespace YesterdayConvoy.Tests
{
    public sealed class FormationReunionFeedbackTests
    {
        const BindingFlags Members = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        [Test]
        public void AddHopeRecordsMilestoneGrantsAndStagePromotionsInOrder()
        {
            var shop = new ShopTrialModel(FormationCampaignRules.AllUnits.Select(x =>
                new ShopTrialModel.Role { Id = x.CardId, Name = x.Name, Cost = x.Cost }), 20261207);
            shop.EnableFormationEconomy();
            shop.Preset(System.Array.Empty<ShopTrialModel.Piece>(), System.Array.Empty<string>(), 3, 0, 8);
            var run = new FormationCampaignRun(shop, 20261207);
            while (run.HasBlockingChoice) run.Choose(0);

            run.AddHope(0);
            Assert.That(Prop<bool>(run, "HasPendingReunionFeedback"), Is.False);

            // 0 -> 32 crosses milestones 10 (6 gold + 2 refreshes) and 25 (1★ Talulah), plus stage 集结 -> 切城.
            run.AddHope(32);
            Assert.That(Prop<bool>(run, "HasPendingReunionFeedback"), Is.True);
            var first = Call(run, "DequeueReunionFeedback");
            Assert.That(first, Is.Not.Null);
            Assert.That(Prop<int>(first, "HopeBefore"), Is.EqualTo(0));
            Assert.That(Prop<int>(first, "HopeAfter"), Is.EqualTo(32));
            Assert.That(Prop<int>(first, "StageBefore"), Is.EqualTo(0));
            Assert.That(Prop<int>(first, "StageAfter"), Is.EqualTo(1));
            Assert.That(Prop<bool>(first, "StagePromoted"), Is.True);
            Assert.That(Prop<bool>(first, "HasUpgrade"), Is.True);

            var firstMilestones = ((IEnumerable)Prop<object>(first, "Milestones")).Cast<object>().ToArray();
            Assert.That(firstMilestones, Has.Length.EqualTo(2));
            Assert.That(Prop<int>(firstMilestones[0], "Threshold"), Is.EqualTo(10));
            Assert.That(Prop<int>(firstMilestones[0], "Level"), Is.EqualTo(1));
            Assert.That(Prop<int>(firstMilestones[0], "Gold"), Is.EqualTo(6));
            Assert.That(Prop<int>(firstMilestones[0], "Refreshes"), Is.EqualTo(2));
            Assert.That(Prop<int>(firstMilestones[1], "Threshold"), Is.EqualTo(25));
            Assert.That(Prop<int>(firstMilestones[1], "Level"), Is.EqualTo(2));
            Assert.That(Prop<int>(firstMilestones[1], "Gold"), Is.EqualTo(4));
            Assert.That(Prop<bool>(firstMilestones[1], "Talulah"), Is.True);

            // 32 -> 110 crosses 45 (blue orb + 10 gold), 75 (12 XP + choice + Talulah), 110 (12 gold + gold orb + Reunion badge) + stage 新生.
            run.AddHope(78);
            var second = Call(run, "DequeueReunionFeedback");
            Assert.That(Prop<int>(second, "StageBefore"), Is.EqualTo(1));
            Assert.That(Prop<int>(second, "StageAfter"), Is.EqualTo(2));
            var secondMilestones = ((IEnumerable)Prop<object>(second, "Milestones")).Cast<object>().ToArray();
            Assert.That(secondMilestones.Select(m => Prop<int>(m, "Threshold")).ToArray(), Is.EqualTo(new[] { 45, 75, 110 }));
            Assert.That(((IEnumerable)Prop<object>(secondMilestones[0], "BallColors")).Cast<string>().ToArray(), Is.EqualTo(new[] { "蓝" }));
            Assert.That(((IEnumerable)Prop<object>(secondMilestones[0], "DropIds")).Cast<int>().Count(), Is.EqualTo(1));
            Assert.That(Prop<int>(secondMilestones[1], "Experience"), Is.EqualTo(12));
            Assert.That(Prop<bool>(secondMilestones[1], "ComponentChoice"), Is.True);
            Assert.That(Prop<bool>(secondMilestones[1], "Talulah"), Is.True);
            Assert.That(Prop<int>(secondMilestones[2], "Gold"), Is.EqualTo(10));
            Assert.That(((IEnumerable)Prop<object>(secondMilestones[2], "BallColors")).Cast<string>().ToArray(), Is.EqualTo(new[] { "金" }));
            Assert.That(((IEnumerable)Prop<object>(secondMilestones[2], "ItemKeys")).Cast<string>().ToArray(), Is.EqualTo(new[] { "徽章:整合" }));

            // 110 -> 260 crosses 150, 200, 260.
            run.AddHope(150);
            var third = Call(run, "DequeueReunionFeedback");
            var thirdMilestones = ((IEnumerable)Prop<object>(third, "Milestones")).Cast<object>().ToArray();
            Assert.That(thirdMilestones.Select(m => Prop<int>(m, "Threshold")).ToArray(), Is.EqualTo(new[] { 150, 200, 260 }));
            Assert.That(Prop<int>(thirdMilestones[0], "Experience"), Is.EqualTo(12));
            Assert.That(Prop<int>(thirdMilestones[2], "Gold"), Is.EqualTo(32));
            Assert.That(((IEnumerable)Prop<object>(thirdMilestones[2], "BallColors")).Cast<string>().ToArray(), Is.EqualTo(new[] { "彩" }));
            Assert.That(((IEnumerable)Prop<object>(thirdMilestones[2], "ItemKeys")).Cast<string>().ToArray(), Is.EqualTo(new[] { "复制器", "复制器" }));
            Assert.That(Prop<bool>(run, "HasPendingReunionFeedback"), Is.False);
        }

        [Test]
        public void HopeStageNameMatchesV07Boundaries()
        {
            var stageName = typeof(FormationCampaignRun).GetMethod("HopeStageName", Members);
            Assert.That((string)stageName.Invoke(null, new object[] { 0 }), Is.EqualTo("集结"));
            Assert.That((string)stageName.Invoke(null, new object[] { 29 }), Is.EqualTo("集结"));
            Assert.That((string)stageName.Invoke(null, new object[] { 30 }), Is.EqualTo("切城"));
            Assert.That((string)stageName.Invoke(null, new object[] { 99 }), Is.EqualTo("切城"));
            Assert.That((string)stageName.Invoke(null, new object[] { 100 }), Is.EqualTo("新生"));
            Assert.That((string)stageName.Invoke(null, new object[] { 300 }), Is.EqualTo("新生"));
        }

        static object Call(object target, string name, params object[] args) =>
            target.GetType().GetMethod(name, Members).Invoke(target, args);

        static T Prop<T>(object target, string name) =>
            (T)target.GetType().GetProperty(name, Members).GetValue(target);
    }
}
