using System;
using System.Collections.Generic;

namespace YesterdayConvoy
{
    public enum FormationDifficultyTagId
    {
        MedicalSuppression, ShieldDepressurization, ShortenedShields,
        SlowerReturn, WeakenedReturn, BurdenedReturn,
        SuppressedOpening, RechargeInterference, BattleFatigue,
        IsolatedPressure, SurroundingFire, SluggishStart,
        TemporaryCover, LastDefense, ControlTraining,
        OpeningVolley, HalfHealthCounterattack, FocusCalibration
    }

    public sealed class FormationDifficultyTag
    {
        public FormationDifficultyTagId Id { get; }
        public string Name { get; }
        public string Effect { get; }
        public int Strength { get; }
        public float Value { get; }

        internal FormationDifficultyTag(FormationDifficultyTagId id, string name, string effect, int strength, float value)
        {
            Id = id;
            Name = name;
            Effect = effect;
            Strength = strength;
            Value = value;
        }
    }

    public sealed class FormationDifficultyLevel
    {
        public int Level { get; }
        public float HealthMultiplier { get; }
        public float AttackMultiplier { get; }
        public int TagCount { get; }
        public int Strength => TagCount;

        internal FormationDifficultyLevel(int level)
        {
            Level = level;
            double progress = (level - 1d) / (FormationDifficulty.MaxLevel - 1);
            HealthMultiplier = (float)Math.Round(Math.Pow(1.75, progress), 2);
            AttackMultiplier = (float)Math.Round(Math.Pow(1.30, progress), 2);
            TagCount = (level + 1) / 4;
        }
    }

    public static class FormationDifficulty
    {
        public const int MaxLevel = 20;
        internal const float IncomingDamageCap = .18f;

        static readonly FormationDifficultyLevel[] Levels = BuildLevels();
        static readonly FormationDifficultyTag[][] Tags =
        {
            Define(FormationDifficultyTagId.MedicalSuppression, "医疗压制", "本体受到的治疗减少 {0:0%}", .05f, .09f, .13f, .17f, .22f),
            Define(FormationDifficultyTagId.ShieldDepressurization, "护盾泄压", "本体新获得的护盾量减少 {0:0%}", .06f, .10f, .14f, .18f, .22f),
            Define(FormationDifficultyTagId.ShortenedShields, "护幕缩时", "本体限时护盾持续时间减少 {0:0%}", .08f, .12f, .16f, .20f, .24f),
            Define(FormationDifficultyTagId.SlowerReturn, "复归迟滞", "标准复活等待增加 {0:0.0} 秒", .4f, .7f, 1, 1.3f, 1.7f),
            Define(FormationDifficultyTagId.WeakenedReturn, "返场虚弱", "标准复活时以 {0:0%} 最大生命返场", .96f, .93f, .90f, .87f, .84f),
            Define(FormationDifficultyTagId.BurdenedReturn, "返场负重", "标准复活后 4 秒内移速降低 {0:0%}", .10f, .15f, .20f, .25f, .30f),
            Define(FormationDifficultyTagId.SuppressedOpening, "先手受制", "本体基础初始技力减少 {0:0}", 1, 1, 2, 2, 3),
            Define(FormationDifficultyTagId.RechargeInterference, "回转干扰", "首次主技动作结束后的 8 秒内自然回技减少 {0:0%}", .10f, .15f, .20f, .25f, .30f),
            Define(FormationDifficultyTagId.BattleFatigue, "久战疲劳", "开战 45 秒后本体普攻频率降低 {0:0%}", .03f, .05f, .06f, .08f, .10f),
            Define(FormationDifficultyTagId.IsolatedPressure, "孤立受压", "2 格内无存活友方本体时，受到守军伤害增加 {0:0%}", .02f, .04f, .06f, .08f, .11f),
            Define(FormationDifficultyTagId.SurroundingFire, "合围火网", "2 格内至少有 2 名其他存活友方本体时，受到守军范围伤害增加 {0:0%}", .03f, .05f, .07f, .09f, .12f),
            Define(FormationDifficultyTagId.SluggishStart, "起步迟滞", "开战前 8 秒本体移速降低 {0:0%}", .05f, .08f, .11f, .14f, .17f),
            Define(FormationDifficultyTagId.TemporaryCover, "临时掩体", "守军开战时获得首段最大生命 {0:0%} 的一次性护盾", .02f, .03f, .04f, .05f, .06f),
            Define(FormationDifficultyTagId.LastDefense, "最后防线", "守军首次在存活时降至 30% 或更低生命，获得 {0:0%} 减伤 4 秒", .05f, .08f, .11f, .14f, .17f),
            Define(FormationDifficultyTagId.ControlTraining, "抗扰训练", "普通和精英守军受到的眩晕、冻结、束缚持续时间缩短 {0:0%}", .08f, .12f, .16f, .20f, .25f),
            Define(FormationDifficultyTagId.OpeningVolley, "开场齐射", "每名守军首次造成伤害的动作，其各段直接伤害增加 {0:0%}", .04f, .06f, .08f, .10f, .12f),
            Define(FormationDifficultyTagId.HalfHealthCounterattack, "半血反扑", "守军本阶段生命低于 50% 时伤害增加 {0:0%}", .03f, .05f, .07f, .09f, .10f),
            Define(FormationDifficultyTagId.FocusCalibration, "集火校准", "守军连续普攻同一目标时，从第二次起伤害增加 {0:0%}", .03f, .05f, .07f, .09f, .11f)
        };
        static readonly FormationDifficultyTagId[][][] LegalSets = BuildLegalSets();

        public static FormationDifficultyLevel Get(int difficulty) => Levels[Math.Max(1, Math.Min(difficulty, MaxLevel)) - 1];

        public static IReadOnlyList<FormationDifficultyTag> Roll(int difficulty, int seed)
        {
            var level = Get(difficulty);
            if (level.TagCount == 0) return Array.Empty<FormationDifficultyTag>();
            var sets = LegalSets[level.TagCount];
            var random = new Random(unchecked(seed ^ (level.Level * 0x45d9f3b)));
            var ids = sets[random.Next(sets.Length)];
            var result = new FormationDifficultyTag[ids.Length];
            for (int i = 0; i < ids.Length; i++) result[i] = Tags[(int)ids[i]][level.Strength - 1];
            return Array.AsReadOnly(result);
        }

        static FormationDifficultyLevel[] BuildLevels()
        {
            var result = new FormationDifficultyLevel[MaxLevel];
            for (int i = 0; i < result.Length; i++) result[i] = new FormationDifficultyLevel(i + 1);
            return result;
        }

        static FormationDifficultyTag[] Define(FormationDifficultyTagId id, string name, string effect, params float[] values)
        {
            var result = new FormationDifficultyTag[values.Length];
            for (int i = 0; i < result.Length; i++)
                result[i] = new FormationDifficultyTag(id, name, string.Format(effect, values[i]), i + 1, values[i]);
            return result;
        }

        static FormationDifficultyTagId[][][] BuildLegalSets()
        {
            const int familyCount = 6, familySize = 3;
            var sets = new List<FormationDifficultyTagId[]>[6];
            for (int i = 0; i < sets.Length; i++) sets[i] = new List<FormationDifficultyTagId[]>();
            var selected = new List<FormationDifficultyTagId>(5);
            Collect(0);
            var result = new FormationDifficultyTagId[sets.Length][][];
            for (int i = 0; i < sets.Length; i++) result[i] = sets[i].ToArray();
            return result;

            void Collect(int family)
            {
                if (family == familyCount || selected.Count == 5)
                {
                    sets[selected.Count].Add(selected.ToArray());
                    return;
                }
                Collect(family + 1);
                for (int i = 0; i < familySize; i++)
                {
                    var id = (FormationDifficultyTagId)(family * familySize + i);
                    if (id == FormationDifficultyTagId.WeakenedReturn && selected.Contains(FormationDifficultyTagId.MedicalSuppression) ||
                        id == FormationDifficultyTagId.FocusCalibration && selected.Contains(FormationDifficultyTagId.IsolatedPressure) ||
                        id == FormationDifficultyTagId.OpeningVolley && selected.Contains(FormationDifficultyTagId.SurroundingFire)) continue;
                    selected.Add(id);
                    Collect(family + 1);
                    selected.RemoveAt(selected.Count - 1);
                }
            }
        }
    }
}
