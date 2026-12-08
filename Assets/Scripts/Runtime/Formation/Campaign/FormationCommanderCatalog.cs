using System;
using System.Collections.Generic;
using UnityEngine;

namespace YesterdayConvoy
{
    public enum FormationCommanderId
    {
        None = 0,
        Priestess = 1,
        Theresia = 2,
        SilverWolf999 = 3,
        Vertin = 4,
        PhaethonFairy = 5,
        Haimao = 6
    }

    public enum FormationCommanderTargetMode
    {
        Global = 0,
        BoardArea = 1,
        AllyUnit = 2,
        AllyOrReviving = 3,
        DefenderTarget = 4,
        DualUnit = 5
    }

    public sealed class FormationCommanderDefinition
    {
        public FormationCommanderId Id { get; }
        public string Key { get; }
        public string Name { get; }
        public string Source { get; }
        public string Role { get; }
        public Color AccentColor { get; }
        public string EnergyName { get; }
        public float InitialEnergy { get; }
        public float MaxEnergy { get; }
        public float OverflowCap { get; }
        public int EnergySegments { get; }

        public string PassiveTitle { get; }
        public string PassiveDesc { get; }

        public string QTitle { get; }
        public float QCost { get; }
        public double QCooldown { get; }
        public FormationCommanderTargetMode QTargetMode { get; }
        public float QRadius { get; }
        public string QDesc { get; }
        public string QAimPrompt { get; }

        public string ETitle { get; }
        public string ECutinTitle { get; }
        public float ECost { get; }
        public double ECooldown { get; }
        public FormationCommanderTargetMode ETargetMode { get; }
        public float ERadius { get; }
        public string EDesc { get; }
        public string EAimPrompt { get; }

        public string Tier3Note { get; }
        public string Quote { get; }
        public string SealText { get; }

        public FormationCommanderDefinition(
            FormationCommanderId id, string key, string name, string source, string role, Color accentColor,
            string energyName, float initialEnergy, float maxEnergy, float overflowCap, int energySegments,
            string passiveTitle, string passiveDesc,
            string qTitle, float qCost, double qCooldown, FormationCommanderTargetMode qTargetMode, float qRadius, string qDesc, string qAimPrompt,
            string eTitle, string eCutinTitle, float eCost, double eCooldown, FormationCommanderTargetMode eTargetMode, float eRadius, string eDesc, string eAimPrompt,
            string tier3Note, string quote, string sealText)
        {
            Id = id;
            Key = key;
            Name = name;
            Source = source;
            Role = role;
            AccentColor = accentColor;
            EnergyName = energyName;
            InitialEnergy = initialEnergy;
            MaxEnergy = maxEnergy;
            OverflowCap = overflowCap;
            EnergySegments = energySegments;
            PassiveTitle = passiveTitle;
            PassiveDesc = passiveDesc;
            QTitle = qTitle;
            QCost = qCost;
            QCooldown = qCooldown;
            QTargetMode = qTargetMode;
            QRadius = qRadius;
            QDesc = qDesc;
            QAimPrompt = qAimPrompt;
            ETitle = eTitle;
            ECutinTitle = eCutinTitle;
            ECost = eCost;
            ECooldown = eCooldown;
            ETargetMode = eTargetMode;
            ERadius = eRadius;
            EDesc = eDesc;
            EAimPrompt = eAimPrompt;
            Tier3Note = tier3Note;
            Quote = quote;
            SealText = sealText;
        }
    }

    public static class FormationCommanderCatalog
    {
        const string SelectedPrefKey = "YesterdayConvoy.Formation.CommanderId";

        public static readonly FormationCommanderDefinition[] All =
        {
            new FormationCommanderDefinition(
                FormationCommanderId.Priestess, "priestess", "普瑞赛斯", "明日方舟", "前文明权限 · 规则覆写者",
                new Color32(82, 200, 232, 255),
                "权限值", 35f, 100f, 0f, 10,
                "源石底层协议",
                "开战及每 25 秒标记 1 名高威胁守军为「解析对象」（护甲 -15%、法抗 -15）；我方对其施放原生主技回复 4 点权限值。",
                "菱形覆写", 40f, 8.0, FormationCommanderTargetMode.BoardArea, 2.5f,
                "半径 2.5 格展开菱形源石矩阵 6 秒：守军攻速 -25%、受伤 +18%（解析对象 +25%）；区域内主C 立即获 6 点自然 SP 并清除寒冷/灼燃。",
                "半径 2.5 格 · 菱形覆写",
                "绝对权限 · 信息抹除", "绝对权限 · 信息抹除", 100f, 30.0, FormationCommanderTargetMode.DefenderTarget, 3.0f,
                "打断并沉默范围内守军 4 秒（首领改为攻速 -35%）；主C 获 6 秒 35% 无视双抗与主技加速，对主目标引爆 350% 基准真伤并斩杀 12% 以下非首领。",
                "指定守军及周边 3 格 · 信息抹除",
                "位面 III 强化：「解析对象」增至 2 名；菱形覆写半径扩至 3.2 格并同时为 2 名友方注能。",
                "“连接已覆写。接下来的演算，由我接管。”",
                "权限覆写"),

            new FormationCommanderDefinition(
                FormationCommanderId.Theresia, "theresia", "特蕾西娅", "明日方舟", "文明存续 · 记忆织梦者",
                new Color32(229, 176, 162, 255),
                "记忆值", 40f, 100f, 0f, 10,
                "花朵与黑冠的余温",
                "我方本体首次进入复活等待或原生转阶段时，立即获得 12 点记忆值，并为全队回复 8% 最大生命与 10% 护盾。",
                "记忆织网", 35f, 7.0, FormationCommanderTargetMode.AllyOrReviving, 0f,
                "指存活友军：净化控制与异常、回血 35% 并赋 5 秒免死护佑；指复活中友军：立即缩短 50% 复活读条且返场自带 50% SP。",
                "指定友军 / 复活单位 · 记忆织网",
                "昨日重现 · 文明回响", "昨日重现 · 文明回响", 95f, 32.0, FormationCommanderTargetMode.AllyUnit, 0f,
                "全队回血加盾 25% 并立刻拉起所有复活等待中本体；选定核心下一次主技结束 0.5 秒后生成金色虚影免费重演 65% 威力同款主技。",
                "指定核心友军 · 全队拉起与文明回响",
                "位面 III 强化：「记忆织网」额外连锁 1 名低血友军；金色虚影重演威力提升至 85%。",
                "“愿你们的记忆，化作跨越寒夜的织网。”",
                "文明回响"),

            new FormationCommanderDefinition(
                FormationCommanderId.SilverWolf999, "sw999", "银狼 LV.999", "崩坏：星穹铁道", "头号玩家 · 隐藏分与顶级盲盒",
                new Color32(159, 126, 255, 255),
                "隐藏分", 35f, 100f, 60f, 10,
                "我带飞，我们赢",
                "我方每累计命中 18 次额外 +5 隐藏分（可溢出至 160）；每 20 点当前隐藏分令全队暴击/终伤 +2.5%（最高 +20%），溢出值增幅终结技。",
                "顶级盲盒", 40f, 8.0, FormationCommanderTargetMode.BoardArea, 2.5f,
                "空投像素盲盒（3连不重）：【像素大剑】法伤+高血真伤斩；【高爆炸弹】减双抗20+易伤+掉1金(限3金)；【搞怪豆子】惊恐停火2s+全队+4 SP与攻速+20%。",
                "半径 2.5 格 · 顶级盲盒空投（剑/弹/豆）",
                "神仙模式 ON！", "神仙模式 ON！", 100f, 28.0, FormationCommanderTargetMode.Global, 0f,
                "消耗全部隐藏分发动 30 段像素弹射（420% 基准法伤，每 10 点溢出 +10%），期间免费连开 2 枚顶级盲盒，随后全队获 6 秒终伤/攻速 +15%。",
                "全右侧守军 · 神仙模式 ON！",
                "位面 III 强化：[Q] 顶级盲盒有 35% 概率触发「暴击双开」；[E] 神仙模式连开盲盒增至 3 枚（三款外挂齐发）。",
                "“隐藏分刷满了——神仙模式 ON！这一把，我带飞。”",
                "GOD MODE"),

            new FormationCommanderDefinition(
                FormationCommanderId.Vertin, "vertin", "维尔汀", "重返未来：1999", "暴雨行者 · 阶位调律者",
                new Color32(200, 178, 114, 255),
                "激情值", 35f, 100f, 0f, 5,
                "箱中的律动",
                "能量按 5 格激情刻度计；我方每累计施放 2 次原生主技，维尔汀额外获得 1 格激情（20 点，每 3 秒至多一次）。",
                "律的调校 · 升阶", 40f, 8.0, FormationCommanderTargetMode.AllyUnit, 0f,
                "令指定我方本体下一次主技升阶（二阶 ×1.35 且范围+20%/减双抗20；叠至三阶 ×1.85、立即补 50% SP 并追加 30% 真伤）。",
                "指定友军 · 神秘术升阶（II / III）",
                "暴雨将至 · 时代回溯", "暴雨将至 · 时代回溯", 100f, 32.0, FormationCommanderTargetMode.Global, 0f,
                "逆流金雨冲刷右侧守军护盾、增益与积雪等不利地形并减速 30%；我方全员免疫减益 5 秒且低 SP 单位回溯至 55% SP。",
                "全图逆流金雨 · 暴雨将至",
                "位面 III 强化：施放「律的调校」有 35% 概率触发灵感迸发，单次直接升 2 阶直达三阶。",
                "“暴雨将至。请退回到手提箱之内。”",
                "时代回溯"),

            new FormationCommanderDefinition(
                FormationCommanderId.PhaethonFairy, "phaethon", "法厄同 & Fairy", "绝区零", "空洞导航 · 失衡连携组",
                new Color32(229, 140, 66, 255),
                "喧响值", 40f, 100f, 0f, 10,
                "Fairy 战术算力",
                "为右侧守军建立橙色失衡槽；打满触发 3 秒失衡易伤（非首领眩晕/首领减速，受伤 +25%）并返还 15 点喧响值。",
                "伊埃斯 · 电磁骇入", 35f, 6.0, FormationCommanderTargetMode.BoardArea, 2.2f,
                "全场最快微操：伊埃斯闪现引爆自适应伤害并直接灌注 90 点失衡值（已失衡则延长 1.5 秒并引爆 220% 破韧真伤），附近友军移速 +25%。",
                "半径 2.2 格 · 伊埃斯电磁骇入",
                "极限支援 · 连携齐射", "极限支援 · 连携齐射", 100f, 25.0, FormationCommanderTargetMode.DefenderTarget, 2.0f,
                "强制令目标及周边守军深度失衡 4.5 秒（受伤 +35%），并立刻触发我方 1、2 号主C 无消耗发动连携主技集火齐射！",
                "指定靶心守军 · 极限连携齐射",
                "位面 III 强化：极限支援连携人数增至 3 名（场上不足 3 人时主C 吃满 50% 深度失衡易伤）。",
                "“算力接入完成，主人。已标定最优连携路径。”",
                "极限连携"),

            new FormationCommanderDefinition(
                FormationCommanderId.Haimao, "haimao", "海猫络合物", "制作人 Meta 彩蛋", "制作人后台 · 规则整活流",
                new Color32(217, 102, 69, 255),
                "产能值", 35f, 100f, 0f, 10,
                "需求排期（下次一定优化）",
                "默认首发可用！战斗每满 15 秒自动打一条轻量正面热更日志（全队攻速 +8% / 守军双抗 -6 / 移速 +12%），最多叠 3 层，每次 +10 产能值。",
                "热更新补丁（Hotfix）", 40f, 9.0, FormationCommanderTargetMode.DualUnit, 0f,
                "指友军：[数值笔误] 攻击与能力强度 +45% 持续 6 秒，结束返还 4 SP；指守军：[紧急削弱] 攻速 -35%、伤害 -30%、受伤 +20%。",
                "敌我双指向 · 热更新补丁（HOTFIX）",
                "停服维护 · 发放补偿", "停服维护 · 发放补偿", 100f, 35.0, FormationCommanderTargetMode.Global, 0f,
                "弹出维护横幅：暂停关卡倒计时 4 秒并令普通/精英守军断线停火（首领减速 70%），结束发放回血 20% + 5 SP + 3 金币补偿（非奖励关每场一次）。",
                "全图停服维护 4.0s · 发放补偿",
                "位面 III 强化：停服延长至 5 秒；首次进入位面三整备收到「策划致歉信」（+1 免费刷新 + 4 金币，整局唯一）。",
                "“[系统公告] 正在进行停服热更，预计 4.0 秒，开服发放维护补偿。”",
                "HOTFIX 4.0s")
        };

        static readonly Dictionary<FormationCommanderId, FormationCommanderDefinition> ById;

        static FormationCommanderCatalog()
        {
            ById = new Dictionary<FormationCommanderId, FormationCommanderDefinition>(All.Length);
            foreach (var def in All) ById[def.Id] = def;
        }

        public static FormationCommanderDefinition Find(FormationCommanderId id) =>
            id != FormationCommanderId.None && ById.TryGetValue(id, out var def) ? def : null;

        public static FormationCommanderId LoadSelectedPreference()
        {
            int saved = PlayerPrefs.GetInt(SelectedPrefKey, (int)FormationCommanderId.Priestess);
            return Enum.IsDefined(typeof(FormationCommanderId), saved) && saved != (int)FormationCommanderId.None
                ? (FormationCommanderId)saved
                : FormationCommanderId.Priestess;
        }

        public static void SaveSelectedPreference(FormationCommanderId id)
        {
            if (id == FormationCommanderId.None) return;
            PlayerPrefs.SetInt(SelectedPrefKey, (int)id);
            PlayerPrefs.Save();
        }
    }

    public static class FormationCommanderArt
    {
        const string Root = "UI/FormationCommanders/";
        static readonly Dictionary<string, Texture2D> Cache = new Dictionary<string, Texture2D>(StringComparer.Ordinal);
        static readonly Dictionary<FormationCommanderId, Sprite> HudSprites = new Dictionary<FormationCommanderId, Sprite>();

        static Texture2D Load(string relativePath)
        {
            if (string.IsNullOrEmpty(relativePath)) return null;
            if (Cache.TryGetValue(relativePath, out var cached)) return cached;
            var tex = Resources.Load<Texture2D>(Root + relativePath);
            Cache[relativePath] = tex;
            return tex;
        }

        public static Sprite HudSprite(FormationCommanderId id)
        {
            if (id == FormationCommanderId.None) return null;
            if (HudSprites.TryGetValue(id, out var cached) && cached != null) return cached;
            var tex = Hud(id);
            if (tex == null) return null;
            var sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
            HudSprites[id] = sprite;
            return sprite;
        }

        public static Texture2D Card(FormationCommanderId id) =>
            FormationCommanderCatalog.Find(id) is { } def ? Load("cards/" + def.Key) : null;

        public static Texture2D Dossier(FormationCommanderId id) =>
            FormationCommanderCatalog.Find(id) is { } def ? Load("dossiers/" + def.Key) : null;

        public static Texture2D Hud(FormationCommanderId id) =>
            FormationCommanderCatalog.Find(id) is { } def ? Load("hud/" + def.Key) : null;

        public static Texture2D Cutin(FormationCommanderId id) =>
            FormationCommanderCatalog.Find(id) is { } def ? Load("cutins/" + def.Key) : null;

        public static Texture2D QIcon(FormationCommanderId id) =>
            FormationCommanderCatalog.Find(id) is { } def ? Load("icons/" + def.Key + "_q") : null;

        public static Texture2D EIcon(FormationCommanderId id) =>
            FormationCommanderCatalog.Find(id) is { } def ? Load("icons/" + def.Key + "_e") : null;
    }
}
