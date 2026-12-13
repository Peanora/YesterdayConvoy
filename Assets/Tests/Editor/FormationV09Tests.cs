using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace YesterdayConvoy.Tests
{
    // Versioned v0.8 regressions keep their original contract. New tests opt into each candidate explicitly.
    [SetUpFixture] public sealed class FormationBaselineTestScope
    {
        [OneTimeSetUp] public void Begin() => FormationBalanceV09.Select(FormationBalanceV09.Variant.Baseline);
        [OneTimeTearDown] public void End() => FormationBalanceV09.Select(FormationBalanceV09.Variant.B);
    }
    public sealed class FormationV09Tests
    {
        [SetUp] public void Begin(){FormationBalanceV09.Select(FormationBalanceV09.Variant.B);FormationBalanceV09.SelectDefense(FormationBalanceV09.DefenseProfile.Pressure);}
        [TearDown] public void End()=>FormationBalanceV09.Select(FormationBalanceV09.Variant.Baseline);
        static ShopTrialModel Shop(int seed=81)
        {
            var shop=new ShopTrialModel(FormationCampaignRules.AllUnits.Select(spec=>new ShopTrialModel.Role{Id=spec.CardId,Name=spec.Name,Cost=spec.Cost}),seed);
            shop.EnableFormationEconomy();return shop;
        }
        static object Call(object model,string name,params object[] args)=>model.GetType().GetMethods(BindingFlags.Instance|BindingFlags.NonPublic)
            .Single(method=>method.Name==name&&method.GetParameters().Length==args.Length).Invoke(model,args);
        static FormationBattleModel Fixture(string id,out FormationCampaignRun run,int star=3)
        {
            var shop=Shop();run=new FormationCampaignRun(shop,81);while(run.HasBlockingChoice)run.Choose(0);
            string card=FormationCampaignRules.Find(id).CardId;
            shop.Preset(new[]{new ShopTrialModel.Piece{Id=card,Star=star}},Array.Empty<string>(),10,0,100);
            Assert.That((bool)Call(run,"ApplyHero",FormationBalanceV09.Heroes.Single(hero=>hero.Extra==id).Id),Is.True);
            var model=new FormationBattleModel(81);model.BindCampaign(run);
            model.ApplyRoster(new[]{new FormationRosterEntry{Instance=shop.Bench[0].Instance,ArtId=card,Star=star,Spawn=Vector2.zero}},10);
            return model;
        }
        [TestCase("M11",2)][TestCase("M13",2)][TestCase("B22",12)][TestCase("M31",18)]
        public void SelectedHeroChangesActualSkillCost(string id,float expected)
        {
            var model=Fixture(id,out _);Assert.That(model.StartBattle(),Is.True);Assert.That(model.Units[0].SkillRequired,Is.EqualTo(expected).Within(.001));
        }
        [TestCase("M11")][TestCase("M21")][TestCase("B22")][TestCase("M13")][TestCase("M16")][TestCase("M27")][TestCase("M31")][TestCase("M42")][TestCase("B23")]
        public void EveryHeroCastsThroughProductionTimingWithoutNonfiniteStats(string id)
        {
            var model=Fixture(id,out _);var guard=model.Defenders[0];model.Defenders.RemoveRange(1,model.Defenders.Count-1);
            guard.MaxHealth=10000000;guard.Attack=0;guard.Armor=40;guard.Healer=false;guard.Position=new Vector2(12,3);
            model.StartBattle();var actor=model.Units[0];actor.Position=new Vector2(11,3);actor.SkillCharge=actor.SkillRequired;
            for(int step=0;step<1000;step++)model.Advance(.025f);
            Assert.That(model.SkillCasts.Count,Is.GreaterThan(0));Assert.That(actor.DamageDone,Is.GreaterThan(0));
            Assert.That(float.IsNaN(actor.Health)||float.IsInfinity(actor.Attack),Is.False);
            Assert.That(model.Retry(),Is.True);Assert.That(actor.DamageDone,Is.EqualTo(0));
        }
        [Test] public void OnlyOneHeroAndOneRealStockGift()
        {
            var shop=Shop();var run=new FormationCampaignRun(shop,81);while(run.HasBlockingChoice)run.Choose(0);
            shop.Preset(new[]{new ShopTrialModel.Piece{Id="CARD_M11",Star=1}},Array.Empty<string>(),6,0,100);
            int before=shop.Available("CARD_M11");Assert.That((bool)Call(run,"ApplyHero","H11"),Is.True);
            Assert.That(shop.Available("CARD_M11"),Is.EqualTo(before-1));Assert.That((bool)Call(run,"ApplyHero","H13"),Is.False);
            Assert.That((bool)Call(run,"ApplyHero","H11"),Is.False);shop.Validate();
        }
        [TestCase("M11",1)][TestCase("M13",2)][TestCase("M31",2)]
        public void RefreshInsuranceIsPaidFiniteAndStopsAtThreeStar(string id,int cap)
        {
            var shop=Shop();string card=FormationCampaignRules.Find(id).CardId;
            shop.Preset(new[]{new ShopTrialModel.Piece{Id=card,Star=1}},Array.Empty<string>(),7,0,200);
            typeof(ShopTrialModel).GetField("HeroRecruitId",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(shop,card);
            int Counter(string key)=>(int)typeof(ShopTrialModel).GetField(key,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(shop);
            shop.Refresh(true);Assert.That(Counter("HeroRefreshes"),Is.Zero);
            shop.FreeRefreshes=1;shop.Refresh();Assert.That(Counter("HeroRefreshes"),Is.Zero);
            shop.Locked=true;Assert.That(shop.Refresh().Success,Is.False);Assert.That(Counter("HeroRefreshes"),Is.Zero);shop.Locked=false;
            for(int i=1;i<=20;i++){Assert.That(shop.Refresh().Success,Is.True);if(i%5==0&&i/5<=cap)Assert.That(shop.Offers[0],Is.EqualTo(card));}
            Assert.That(Counter("HeroGuarantees"),Is.EqualTo(cap));shop.Validate();
            shop.Preset(new[]{new ShopTrialModel.Piece{Id=card,Star=3}},Array.Empty<string>(),7,0,200);
            for(int i=0;i<10;i++)shop.Refresh();Assert.That(Counter("HeroGuarantees"),Is.EqualTo(cap));
        }
        [Test] public void HeroOfferingRespectsOwnedTierPlaneAndPriorSelection()
        {
            var shop=Shop();var run=new FormationCampaignRun(shop,81);while(run.HasBlockingChoice)run.Choose(0);
            shop.Preset(new[]{"CARD_M11","CARD_M13","CARD_M31"}.Select(id=>new ShopTrialModel.Piece{Id=id,Star=1}),Array.Empty<string>(),7,0,100);
            string[] Eligible(string tier,int plane)=>((FormationCampaignRules.DataRecord[])Call(run,"EligibleHeroes",tier,plane)).Select(hero=>hero.Id).ToArray();
            Assert.That(Eligible("银",1),Is.EquivalentTo(new[]{"H11"}));Assert.That(Eligible("金",1),Is.EquivalentTo(new[]{"H13"}));
            Assert.That(Eligible("金",2),Is.EquivalentTo(new[]{"H13","H31"}));Assert.That(Eligible("彩",2),Is.Empty);Assert.That(Eligible("金",3),Is.Empty);
            Call(run,"ApplyHero","H11");Assert.That(Eligible("金",2),Is.Empty);
        }
        [Test]public void HostLeechUsesActualEnemyHealthDamageAndPerSecondCap()
        {
            var model=Fixture("M21",out _);model.StartBattle();var unit=model.Units[0];var guard=model.Defenders[0];
            unit.Health=unit.MaxHealth*.2f;guard.Health=guard.MaxHealth=10000000;
            Call(model,"GiveBuff",unit,"hero_leech",1f,6d);
            float before=unit.Health;
            Call(model,"CombatDamage",unit,guard,100000f,2,false,true,false);
            Assert.That(unit.Health-before,Is.EqualTo(unit.MaxHealth*.08f).Within(.01));
            before=unit.Health;Call(model,"CombatDamage",unit,guard,100000f,2,false,true,false);Assert.That(unit.Health,Is.EqualTo(before));
            Call(model,"CombatDamage",unit,guard,100000f,2,false,false,false);Assert.That(unit.Health,Is.EqualTo(before));
        }
        [Test]public void ShieldHeroStoresOnlyOwnNativeShieldAndClearsOnDeath()
        {
            var model=Fixture("M27",out _);model.StartBattle();var unit=model.Units[0];var guard=model.Defenders[0];
            Call(model,"Shield",unit,unit,unit.MaxHealth*.4f,8d,"native",false);
            Call(model,"CombatDamage",guard,unit,unit.MaxHealth*.8f,2,false,false,false);
            Assert.That((float)Call(model,"Stack",unit,"hero_shield"),Is.EqualTo(unit.MaxHealth*.1f).Within(.01));
            Call(model,"KillCampaignFighter",unit);Assert.That((float)Call(model,"Stack",unit,"hero_shield"),Is.Zero);
        }
        [Test]public void OnlyOneSameNameBodyReceivesHeroAndSummonsNeverReceiveIt()
        {
            var model=Fixture("M11",out _);var first=model.Units[0];
            var duplicate=new FormationFighter{Id=19,Instance=first.Instance+99,Enabled=true,ArtId=first.ArtId,Star=1};model.Units.Add(duplicate);
            Assert.That((bool)Call(model,"Hero",first,"H11"),Is.True);Assert.That((bool)Call(model,"Hero",duplicate,"H11"),Is.False);
            model.Summons.Add(first);Assert.That((bool)Call(model,"Hero",first,"H11"),Is.False);
        }
        [Test]public void GrowthLeavesFourFiveCostAndFiveCostJackpotIntact()
        {
            var methods=typeof(FormationCampaignRules).GetMethods(BindingFlags.NonPublic|BindingFlags.Static);
            var attack=methods.Single(method=>method.Name=="AttackStarMultiplier"&&method.GetParameters().Length==3);
            float Mult(string id,int star)=>(float)attack.Invoke(null,new object[]{FormationCampaignRules.Find(id),star,3});
            Assert.That(Mult("M11",3),Is.EqualTo(3.6f));Assert.That(Mult("M11",4),Is.EqualTo(6.5f));
            Assert.That(Mult("B04",3),Is.EqualTo(3.24f));Assert.That(Mult("WIS",3),Is.EqualTo(10));
        }
        [Test]public void HeroBecomesAutomaticCarryButManualCarryStillWins()
        {
            var model=Fixture("M11",out var run);model.StartBattle();var hero=model.Units[0];
            var stronger=new FormationFighter{Id=77,Instance=99,Enabled=true,Alive=true,ArtId="WISADEL_APRIL",Attack=9999};model.Units.Add(stronger);
            object Carry()=>typeof(FormationBattleModel).GetProperty("Carry",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(model);
            Assert.That(Carry(),Is.SameAs(hero));run.MainCarryInstance=99;Assert.That(Carry(),Is.SameAs(stronger));
        }
        [Test]public void TerminalBossUsesTunedTwoPhaseBudgetEvenWithoutAnOrdinaryFormationWing()
        {
            var model=Fixture("M11",out var run);
            typeof(FormationCampaignRun).GetProperty("NodeIndex").SetValue(run,Array.FindIndex(FormationCampaignRules.Nodes,node=>node.Id=="3-7"));
            model.BindCampaign(run);var boss=model.Defenders.Single();Assert.That(boss.IsSnowBoss,Is.True);
            Assert.That(boss.MaxHealth,Is.EqualTo(146615f).Within(.5));model.StartBattle();
            Call(model,"CombatDamage",model.Units[0],boss,10000000f,2,true,true,false);
            Assert.That(boss.Alive,Is.True);for(int i=0;i<85;i++)model.Advance(.025f);
            Assert.That(boss.SnowBossPhase,Is.EqualTo(2));Assert.That(boss.MaxHealth,Is.EqualTo(146615f).Within(.5));Assert.That(boss.Health,Is.GreaterThan(0));
        }
        [TestCase("1-1")][TestCase("1-2")][TestCase("1-8")][TestCase("2-6")][TestCase("3-6")]
        public void PressurePreservesOpeningAndRewardFights(string node)
        {
            var model=Fixture("M11",out var run);
            typeof(FormationCampaignRun).GetProperty("NodeIndex").SetValue(run,Array.FindIndex(FormationCampaignRules.Nodes,n=>n.Id==node));
            FormationBalanceV09.SelectDefense(FormationBalanceV09.DefenseProfile.Previous);model.BindCampaign(run);
            var before=model.Defenders.Select(d=>(d.MaxHealth,d.Attack)).ToArray();
            FormationBalanceV09.SelectDefense(FormationBalanceV09.DefenseProfile.Pressure);model.BindCampaign(run);
            Assert.That(model.Defenders.Select(d=>(d.MaxHealth,d.Attack)),Is.EqualTo(before));
        }
        [TestCase("1-3",1.15f,1.10f)][TestCase("1-4",1.24f,1.15f)][TestCase("2-4",1.18f,1.05f)]
        [TestCase("3-4",1.05f,1.00f)][TestCase("3-5",1.05f,1.00f)]
        public void PressureRebindsOnceAndKeepsPositionsAndClock(string node,float hp,float attack)
        {
            var model=Fixture("M11",out var run);
            typeof(FormationCampaignRun).GetProperty("NodeIndex").SetValue(run,Array.FindIndex(FormationCampaignRules.Nodes,n=>n.Id==node));
            FormationBalanceV09.SelectDefense(FormationBalanceV09.DefenseProfile.Previous);model.BindCampaign(run);
            var makotoScale = typeof(FormationDefender).GetProperty("MakotoHealthScale", BindingFlags.Instance | BindingFlags.NonPublic);
            var before=model.Defenders.Select(d=>(d.ArtId,d.Position,d.MaxHealth,d.Attack,
                Makoto:(float)makotoScale.GetValue(d))).ToArray();
            FormationBalanceV09.SelectDefense(FormationBalanceV09.DefenseProfile.Pressure);
            for(int repeat=0;repeat<3;repeat++)
            {
                model.BindCampaign(run);
                for(int i=0;i<before.Length;i++)
                {
                    Assert.That(model.Defenders[i].ArtId,Is.EqualTo(before[i].ArtId));
                    Assert.That(model.Defenders[i].Position,Is.EqualTo(before[i].Position));
                    if (model.Defenders[i].IsMakotoBoss)
                    {
                        // The first of three bars receives the remainder after the other two are rounded.
                        // Scaling an already rounded first bar would turn 13,030 HP into 13,030.5.
                        float scale = before[i].Makoto * hp;
                        Assert.That((float)makotoScale.GetValue(model.Defenders[i]), Is.EqualTo(scale).Within(.000001));
                        float second = Mathf.Round(160000 * scale), third = Mathf.Round(150000 * scale);
                        float total = Mathf.Round((FormationCampaignRules.MakotoBoss.Health + 310000) * scale);
                        Assert.That(model.Defenders[i].MaxHealth, Is.EqualTo(total - second - third));
                        Assert.That(Call(model, "GuardFutureHealth", model.Defenders[i]), Is.EqualTo(second + third));
                    }
                    else Assert.That(model.Defenders[i].MaxHealth,Is.EqualTo(before[i].MaxHealth*hp).Within(.1));
                    Assert.That(model.Defenders[i].Attack,Is.EqualTo(before[i].Attack*attack).Within(.01));
                }
                Assert.That(model.LimitSeconds,Is.EqualTo(run.CurrentNode.TimeLimit));
            }
        }
        [TestCase("H11_4","M11")][TestCase("H21_4","M21")][TestCase("HB22_4","B22")]
        public void FourStarOneCostComparisonReservesTwentySevenRealCopies(string hero,string unit)
        {
            var method=typeof(FormationShopSession).GetMethod("BalanceFixture",BindingFlags.Static|BindingFlags.NonPublic);
            var session=(FormationShopSession)method.Invoke(null,new object[]{20261127,"3-7",hero,true});
            var core=session.Shop.Bench[0];
            Assert.That(core.Id,Is.EqualTo(FormationCampaignRules.Find(unit).CardId));
            Assert.That(core.Star,Is.EqualTo(4));Assert.That(ShopTrialModel.Copies(core.Star),Is.EqualTo(27));
            Assert.That(session.Shop.Available(core.Id),Is.EqualTo(3));session.Shop.Validate();
        }
        [TestCase("M11",2f)][TestCase("M21",2f)][TestCase("B22",2f)]
        [TestCase("M13",1.5f)][TestCase("M16",1.5f)][TestCase("M27",1.5f)]
        [TestCase("M31",1.1f)][TestCase("M42",1.1f)][TestCase("B23",1.1f)]
        public void ThreeStarCapstoneStrengthensOnlyTheChosenBodyNotTheTwoStarOpening(string id,float expected)
        {
            var opening=Fixture(id,out _,2);opening.StartBattle();Assert.That((float)Call(opening,"HeroPromotion",opening.Units[0]),Is.EqualTo(1));
            var mature=Fixture(id,out _,3);mature.StartBattle();Assert.That((float)Call(mature,"HeroPromotion",mature.Units[0]),Is.EqualTo(expected).Within(.0001));
            var spec=FormationCampaignRules.Find(id);
            Assert.That(mature.Units[0].Attack,spec.Attack>0?Is.GreaterThan(spec.Attack*3.24f):Is.GreaterThan(0));
        }
        [Test]public void BeastCastGainsTemporaryShieldAndAttackSpeedButRetryResetsBoth()
        {
            var model=Fixture("B22",out _);var guard=model.Defenders[0];model.Defenders.RemoveRange(1,model.Defenders.Count-1);
            guard.MaxHealth=10000000;guard.Attack=0;guard.Healer=false;guard.Position=new Vector2(15,3);
            model.StartBattle();var unit=model.Units[0];unit.Position=new Vector2(14.5f,3);unit.SkillCharge=unit.SkillRequired;
            for(int step=0;step<20;step++)model.Advance(.025f);
            Assert.That(unit.Shield,Is.GreaterThan(0));Assert.That(unit.Interval,Is.LessThan(FormationCampaignRules.Find("B22").Interval));
            model.Retry();Assert.That(unit.Shield,Is.Zero);Assert.That(unit.Interval,Is.EqualTo(FormationCampaignRules.Find("B22").Interval).Within(.001));
        }
        [Test]public void FocusDoesNotExpireWhileTheOriginalSkillAnimationOwnsTheActorButIdleStillResetsIt()
        {
            var model=Fixture("M16",out _);var guard=model.Defenders[0];model.Defenders.RemoveRange(1,model.Defenders.Count-1);
            guard.MaxHealth=10000000;guard.Attack=0;guard.Healer=false;guard.Position=new Vector2(15,3);model.StartBattle();
            var unit=model.Units[0];unit.Position=new Vector2(14,3);
            model.SetAnimationProfile(unit.ArtId,new FormationAnimationProfile{AttackDuration=.6f,AttackContact=.3f,SkillDuration=5,SkillContact=1,BaseRate=1,HasOrdinaryAttack=true});
            for(int i=0;i<5;i++)Call(model,"HeroOrdinary",unit,guard);
            typeof(FormationActor).GetField("NextAttackAt",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(unit,100000d);
            unit.SkillCharge=unit.SkillRequired;Call(model,"CastCampaignSkill",unit,guard,false);
            while(model.Clock<4){unit.SkillCharge=0;model.Advance(.025f);}
            Assert.That((bool)Call(model,"HeroFocusExpired",unit),Is.False);Assert.That((float)Call(model,"Stack",unit,"hero_focus"),Is.EqualTo(5));
            while(model.Clock<7.2){unit.SkillCharge=0;model.Advance(.025f);}
            Assert.That((bool)Call(model,"HeroFocusExpired",unit),Is.True);Call(model,"HeroOrdinary",unit,guard);
            Assert.That((float)Call(model,"Stack",unit,"hero_focus"),Is.EqualTo(1));
        }
        [Test]public void GolemDoesNotCopyItsOwnersHeroCapstone()
        {
            var model=Fixture("M27",out var run);var shop=run.Shop;
            shop.Preset(new[]{new ShopTrialModel.Piece{Id="CARD_M27",Star=3},new ShopTrialModel.Piece{Id="CARD_M28",Star=2}},Array.Empty<string>(),8,0,100);
            model.ApplyRoster(shop.Bench.Select((piece,index)=>new FormationRosterEntry{Instance=piece.Instance,ArtId=piece.Id,Star=piece.Star,Spawn=new Vector2(index*5,0)}),8);
            model.StartBattle();var golem=model.Summons.Single(unit=>unit.ArtId=="GOLEM");
            float original=FormationCampaignRules.Find("M27").Attack*3.5f;
            float other=FormationCampaignRules.Find("M28").Attack*1.8f;
            Assert.That(golem.Attack,Is.EqualTo((original+other)/2).Within(.01));
            Assert.That(model.Units[0].Attack,Is.GreaterThan(original));
        }

        [Test]public void SuiFourSpPerSecondAppliesOnlyAtThreeStarNotOneStar()
        {
            var shop=Shop(91);var run=new FormationCampaignRun(shop,91);while(run.HasBlockingChoice)run.Choose(0);
            string card=FormationCampaignRules.Find("B21").CardId;
            shop.Preset(new[]{new ShopTrialModel.Piece{Id=card,Star=1}},Array.Empty<string>(),10,0,100);
            var model=new FormationBattleModel(91);model.BindCampaign(run);
            model.ApplyRoster(new[]{new FormationRosterEntry{Instance=shop.Bench[0].Instance,ArtId=card,Star=1,Spawn=new Vector2(6,3)}},10);
            model.StartBattle();var sui=model.Units.Single();float start=sui.SkillCharge;
            for(int i=0;i<40;i++)model.Advance(.025f);
            Assert.That(sui.SkillCharge-start,Is.EqualTo(1f).Within(.06f),"One-star Sui must charge at 1 SP/s, not 4 SP/s.");
        }

        [Test]public void ReactorDoesNotInflateRequiredSpAndManualFloorsAtSeventyPercentEvenWhenStacked()
        {
            var shop=Shop(92);var run=new FormationCampaignRun(shop,92);while(run.HasBlockingChoice)run.Choose(0);
            string card=FormationCampaignRules.Find("M14").CardId;
            shop.Preset(new[]{new ShopTrialModel.Piece{Id=card,Star=2}},Array.Empty<string>(),10,0,100);
            var piece=shop.Bench.Single();
            Assert.That(run.Equip(run.AddItem("CC").Instance,piece.Instance).Success,Is.True);
            Assert.That(run.Equip(run.AddItem("CF").Instance,piece.Instance).Success,Is.True);
            Assert.That(run.Equip(run.AddItem("CF").Instance,piece.Instance).Success,Is.True);
            var model=new FormationBattleModel(92);model.BindCampaign(run);
            model.ApplyRoster(new[]{new FormationRosterEntry{Instance=piece.Instance,ArtId=card,Star=2,Spawn=new Vector2(6,3)}},10);
            var guard=model.Defenders[0];model.Defenders.RemoveRange(1,model.Defenders.Count-1);
            guard.MaxHealth=guard.Health=1000000;guard.Attack=0;guard.Range=0;guard.Position=new Vector2(15,3);
            model.StartBattle();var unit=model.Units.Single();unit.Position=new Vector2(13,3);
            for(int cast=0;cast<6;cast++){unit.SkillCharge=unit.SkillRequired;Call(model,"CastCampaignSkill",unit,guard,false);model.Advance(.025f);}
            float baseSp=FormationCampaignRules.Find("M14").RequiredSP;
            Assert.That(unit.SkillRequired,Is.EqualTo(baseSp*.7f).Within(.05f));
            Assert.That((float)Call(model,"Power",unit),Is.GreaterThan(1f+.32f+.1f));
        }

        [Test]public void RangefinderStacksAtLeastTwicePerCastEvenAgainstSoloBoss()
        {
            var shop=Shop(93);var run=new FormationCampaignRun(shop,93);while(run.HasBlockingChoice)run.Choose(0);
            string card=FormationCampaignRules.Find("M14").CardId;
            shop.Preset(new[]{new ShopTrialModel.Piece{Id=card,Star=2}},Array.Empty<string>(),10,0,100);
            var piece=shop.Bench.Single();
            Assert.That(run.Equip(run.AddItem("AF").Instance,piece.Instance).Success,Is.True);
            var model=new FormationBattleModel(93);model.BindCampaign(run);
            model.ApplyRoster(new[]{new FormationRosterEntry{Instance=piece.Instance,ArtId=card,Star=2,Spawn=new Vector2(6,3)}},10);
            var guard=model.Defenders[0];model.Defenders.RemoveRange(1,model.Defenders.Count-1);
            guard.MaxHealth=guard.Health=1000000;guard.Attack=0;guard.Range=0;guard.Position=new Vector2(15,3);
            model.StartBattle();var unit=model.Units.Single();unit.Position=new Vector2(13,3);
            unit.SkillCharge=unit.SkillRequired;Call(model,"CastCampaignSkill",unit,guard,false);
            for(int i=0;i<70;i++)model.Advance(.025f);
            Assert.That((float)Call(model,"Stack",unit,"measure"),Is.GreaterThanOrEqualTo(2f));
        }

        [Test]public void BlackSnakeCenterTrenchHitsTwiceOnIntegerGridRowAndRescueHasIndependentCooldown()
        {
            var shop=Shop(94);var run=new FormationCampaignRun(shop,94);while(run.HasBlockingChoice)run.Choose(0);
            shop.Preset(new[]{new ShopTrialModel.Piece{Id=FormationCampaignRules.Find("B24").CardId,Star=2},
                new ShopTrialModel.Piece{Id=FormationCampaignRules.Find("M25").CardId,Star=2}},Array.Empty<string>(),10,0,100);
            Assert.That(run.Equip(run.AddItem("CE").Instance,shop.Bench[1].Instance).Success,Is.True);
            Assert.That(run.Equip(run.AddItem("DE").Instance,shop.Bench[1].Instance).Success,Is.True);
            var model=new FormationBattleModel(94);model.BindCampaign(run);
            model.ApplyRoster(shop.Bench.Select((p,i)=>new FormationRosterEntry{Instance=p.Instance,ArtId=p.Id,Star=p.Star,Spawn=new Vector2(6+i,3)}),10);
            var guard=model.Defenders[0];model.Defenders.RemoveRange(1,model.Defenders.Count-1);
            guard.MaxHealth=guard.Health=1000000;guard.Attack=0;guard.Range=0;guard.MagicResistance=0;guard.Position=new Vector2(15,3);
            model.StartBattle();var snake=model.Units[0];var medic=model.Units[1];
            snake.Position=new Vector2(13,3);medic.Position=new Vector2(12,3);
            snake.SkillCharge=snake.SkillRequired;Call(model,"CastCampaignSkill",snake,guard,false);
            for(int i=0;i<50;i++)model.Advance(.025f);
            Assert.That(guard.MaxHealth-guard.Health,Is.GreaterThanOrEqualTo(snake.Attack*2.15f),"Center row integer target should take double trench.");

            float beforeCharge=medic.SkillCharge;
            snake.Health=snake.MaxHealth*.5f;
            Call(model,"CombatHeal",medic,snake,medic.MaxHealth*.2f,false,true,false);
            Assert.That(medic.SkillCharge,Is.GreaterThan(beforeCharge),"CE triggered and set LastHealSP.");
            snake.Health=snake.MaxHealth*.4f;
            Call(model,"CombatDamage",guard,snake,snake.MaxHealth*.2f,2,false,false,false);
            Assert.That((float)Call(model,"Stack",medic,"rescue"),Is.EqualTo(1f),"DE must fire immediately without sharing CE cooldown.");
        }

        [Test]public void FireChenSkillHitMultiplierIsRebalancedBelowOriginalSixTimesSpike()
        {
            var shop=Shop(95);var run=new FormationCampaignRun(shop,95);while(run.HasBlockingChoice)run.Choose(0);
            shop.Preset(new[]{new ShopTrialModel.Piece{Id=FormationCampaignRules.Find("M20").CardId,Star=2}},Array.Empty<string>(),10,0,100);
            var model=new FormationBattleModel(95);model.BindCampaign(run);
            model.ApplyRoster(new[]{new FormationRosterEntry{Instance=shop.Bench[0].Instance,ArtId=shop.Bench[0].Id,Star=2,Spawn=new Vector2(13,3)}},10);
            model.StartBattle();
            typeof(FormationBattleModel).GetMethod("BeginShowcaseGuard",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(model,new object[]{"D32"});
            var chen=model.Defenders.Single(d=>d.ArtId=="D32");chen.Attack=200;chen.SkillCharge=chen.SkillRequired;
            var tank=model.Units.First(u=>u.Enabled&&u.Alive);tank.Position=chen.Position+Vector2.left;tank.Armor=0;tank.MagicResistance=0;tank.MaxHealth=tank.Health=8000;
            for(int i=0;i<80;i++)model.Advance(.025f);
            var skillHits=model.Hits.Where(h=>h.FromId==chen.Id&&h.Skill&&h.Amount>0).Select(h=>h.Amount).ToArray();
            Assert.That(skillHits,Is.Not.Empty);
            Assert.That(skillHits.Max(),Is.LessThanOrEqualTo(chen.Attack*2.3f),"Fire Chen single hit/wave should no longer spike to 5.5x-6.2x ATK.");
        }
    }
}
