namespace YesterdayConvoy
{
    internal static class FormationLineupGuideCatalog
    {
        static FormationGuideLoadout Role(string cardId, string note, params string[] itemKeys) =>
            new FormationGuideLoadout { CardId = cardId, ItemKeys = itemKeys, Note = note };

        internal static readonly FormationLineupGuide[] All =
        {
            new FormationLineupGuide
            {
                Id = "snow-control",
                Name = "霜星雪怪冻结队",
                FinalCards = new[] { "M14", "M11", "M12", "M13", "B01", "TAL", "M17", "M25" },
                TransitionCards = new[] { "M11", "B01", "M17", "M12", "M13", "M25" },
                OneStarCards = new[] { "M11" },
                Loadouts = new[]
                {
                    Role("M14", "主C，提前开黑雪。", "CF", "AF", "FF"),
                    Role("M13", "前排，先穿护甲装。", "DD", "EE"),
                    Role("M25", "治疗，获得有效治疗后回技力。", "CE"),
                },
                Equipment = "霜星用读秒手册先开黑雪，测距刻度打多名守军，储能镜补能力强度。凿冰人用折叠堡垒或远征行囊，梅菲斯特用医疗蓄能罐。",
                Transition = "雪怪狙击手、W、游击队传令兵先打工。4 级找雪怪术师和凿冰人，术师先拿霜星装备，梅菲斯特补治疗。",
                Operation = "先做二星前排和过渡输出。W、传令兵、梅菲斯特先开 3 整合拿希望。霜星到手后补 4 雪怪、4 爆破，塔露拉可选强化锁在初始形态。霜星迟到就继续用二星雪怪术师和塔露拉。",
                Positioning = "凿冰人离守军最近，霜星和术师在同一侧铺寒冷。面对范围伤害强的守军时，两个后排错开一格。",
                NextSteps = "两枚雪怪小队徽章可给传令兵与梅菲斯特开 6 雪怪。",
            },
            new FormationLineupGuide
            {
                Id = "black-snake-trenches",
                Name = "黑蛇战壕接力",
                FinalCards = new[] { "B24", "B15", "M14", "M32", "M30", "M29", "M25", "B09", "B11" },
                TransitionCards = new[] { "B01", "M29", "M30", "M12", "M25", "M14" },
                OneStarCards = new[] { "M30" },
                Loadouts = new[]
                {
                    Role("B24", "主C，储能镜主要用面板能力强度，战壕伤害按周期结算。", "CF", "FF", "AE"),
                    Role("M29", "前排，护住同侧布置国度的圣愚。", "DD", "EE"),
                    Role("M14", "副输出，分担另一侧的范围伤害。", "AF"),
                    Role("B11", "辅助，为黑蛇回技力并降低守军法抗。", "C"),
                },
                Equipment = "黑蛇带读秒手册、储能镜和血债凭证，储能镜主要取能力强度。方阵战士用折叠堡垒或远征行囊，霜星可用测距刻度补伤害。",
                Transition = "W、方阵战士和逐火战士先撑场，梅菲斯特到手补治疗。W 或雪怪术师先拿读秒手册，中期让霜星接装并担任接棒者。",
                Operation = "黑蛇和最后的圣愚齐了，再把黑蛇设为主C和接棒者。缺圣愚或守军分布在双翼时，可以继续让二星霜星输出。",
                Positioning = "逐火战士和方阵战士先接敌。黑蛇和圣愚放在同侧，让国度与战壕覆盖同一批守军。同频可让蔓德拉领奏、梅菲斯特伴奏。",
                NextSteps = "前八位已能用国度叠战壕，有余力再升到九人口，用巫王补回技力和减法抗。",
            },
            new FormationLineupGuide
            {
                Id = "mudrock-colossus",
                Name = "泥岩巨像养成队",
                FinalCards = new[] { "M28", "M27", "M42", "B01", "M24", "M25", "M21", "M38" },
                TransitionCards = new[] { "M21", "B01", "M27", "M25", "M42", "M24" },
                OneStarCards = new[] { "M38" },
                Loadouts = new[]
                {
                    Role("M28", "主C兼主坦，行囊可先给践行者上阵叠层。", "EE", "DD", "CF"),
                    Role("M42", "副输出，优先消耗多余钢刃和战术终端。", "AF"),
                    Role("M24", "近身治疗，能持续命中时再给他。", "CE"),
                    Role("M38", "易伤辅助，有剩余晶片就给他早点出手。", "C"),
                },
                Equipment = "泥岩优先远征行囊、折叠堡垒，再用读秒手册早点震地。掷能者组长用测距刻度，百夫长或梅菲斯特用医疗蓄能罐。",
                Transition = "宿主士兵先顶前、W 清杂。4 级找践行者和梅菲斯特，践行者可先穿坦装。掷能者组长到手就和践行者一起上阵培养巨像。",
                Operation = "优先二星践行者和掷能者组长，用泥岩补齐 3 名天然成员。先养巨像 IV，需要 50 经验、天然成员合计 7 星。巨像 V 需要 5 泥岩、队伍 9 级、80 经验和天然合计 9 星。",
                Positioning = "泥岩在主路打震地，百夫长靠近泥岩提供持续治疗。面对分翼守军，让践行者去拖住另一侧。",
                NextSteps = "第八位萨卡兹术师可开 6 萨卡兹并补单体易伤。泥岩小队徽章可给百夫长和梅菲斯特，留出泥岩的三个装备格。",
            },
            new FormationLineupGuide
            {
                Id = "wisadel-sarkaz",
                Name = "维维美六萨卡兹队",
                FinalCards = new[] { "WIS", "B01", "M42", "M24", "M28", "M20", "B23", "B25", "B10" },
                TransitionCards = new[] { "B01", "M27", "M38", "M17", "M42", "B23" },
                TransitionOneStarCards = new[] { "M38", "M17" },
                Loadouts = new[]
                {
                    Role("WIS", "主C，默认推荐 S3。切 S1 时改用惯性飞轮、压榨发条、破城锯。", "CF", "AC", "AA"),
                    Role("M20", "主坦，用嘲讽和护盾保护炮击。", "DD", "EE"),
                    Role("M28", "副坦，护盾实际承伤时可以回技力。", "CD"),
                    Role("B10", "治疗，第九位稳前排并给维维美加攻速。", "CE"),
                },
                Equipment = "维维美 S3 带读秒手册、复诵磁带、破城锯。遇单首领可换 S1，用惯性飞轮、压榨发条、破城锯。爱国者用折叠堡垒或远征行囊。",
                Transition = "W 配践行者或萨卡兹术师开 2 萨卡兹，传令兵补疗。用二星掷能者组长或安纳斯塔西奥赎罪者过中期，泥岩接手前排。",
                Operation = "前排与过渡主C先站稳，保留 4 萨卡兹。8 级用补给与自然商店等维维美和爱国者，有余钱再升 9 找坎诺特。前排易倒就用重契，站得住但打首领超时可试血契，6 萨卡兹也可选双契。",
                Positioning = "维维美站在爱国者和泥岩身后。整备查看守军，抱团可选 S3，单首领可试 S1。需要续航时，伊比利亚誓约选赎罪。",
                NextSteps = "缺坎诺特时先留梅菲斯特，只有两名近战萨卡兹站得住再把装备转给维维美。",
            },
            new FormationLineupGuide
            {
                Id = "deep-pool",
                Name = "深池纵火队",
                FinalCards = new[] { "M31", "M29", "M30", "M32", "B07", "M25", "TAL", "M14" },
                TransitionCards = new[] { "B01", "M17", "M12", "M29", "M30" },
                ThreeStarCards = new[] { "M31" },
                OneStarCards = new[] { "M30" },
                Loadouts = new[]
                {
                    Role("M31", "主C，先开喷火，再靠独立命中段回技力。", "CF", "AC", "AF"),
                    Role("M29", "主坦，血量成长能提高原生护盾。", "DD", "EE"),
                    Role("M25", "治疗，能稳定治到主路时装备。", "CE"),
                },
                Equipment = "焚毁者先做读秒手册，再补复诵磁带和测距刻度。方阵战士用折叠堡垒或远征行囊，梅菲斯特可拿医疗蓄能罐。",
                Transition = "W 和游击队传令兵先上场。4 级找方阵战士和逐火战士开 2 深池，W 或雪怪术师先穿回转装，焚毁者二星后转交。霜星没来时可留 W。",
                Operation = "先补二星前排和焚毁者，再用蔓德拉与爱布拉娜开 5 深池。拿齐两枚深池徽章后给塔露拉和霜星开 7 深池。",
                Positioning = "方阵战士顶住主路，焚毁者站在他后面一排。焚毁者设为主C，霜星负责接棒。单首领没有杂兵时，靠蔓德拉的盾和爱布拉娜的易伤撑住喷火窗口。",
            },
            new FormationLineupGuide
            {
                Id = "all-fires-renewal",
                Name = "万火复苏护盾",
                FinalCards = new[] { "B08", "M28", "M21", "M25", "M24", "B10", "M30", "M32", "M20" },
                TransitionCards = new[] { "M21", "M17", "B01", "M25", "M24", "M28" },
                OneStarCards = new[] { "M30" },
                TransitionOneStarCards = new[] { "M17" },
                Loadouts = new[]
                {
                    Role("B08", "主C，护幕通过实际承伤的护盾回技力。", "CF", "AF", "CD"),
                    Role("M28", "主坦兼副输出，最大生命也能增加震地伤害。", "DD", "EE"),
                    Role("B10", "治疗支援。没来时由梅菲斯特先拿罐。", "CE"),
                    Role("M20", "侧翼前排，让队友有时间等到治疗和复苏盾。", "DE"),
                },
                Equipment = "万火归一带读秒手册、测距刻度和能量护幕，复苏盾承伤可帮助回技力。泥岩穿折叠堡垒、远征行囊，坎诺特或梅菲斯特用医疗蓄能罐。",
                Transition = "宿主士兵、W 和传令兵开局。4 级找梅菲斯特，换下传令兵开 2 复苏。百夫长和泥岩到齐开 4 复苏，中期由泥岩带队。",
                Operation = "万火归一和坎诺特到齐后，开 6 复苏并把前者设为主C和接棒者。缺坎诺特先保原来的核心，若已有五名天然成员与复苏徽章，可让蔓德拉临时补档。九人口补爱国者，两名前排并用还能开 4 接棒。",
                Positioning = "泥岩先上前，万火归一站在他后侧并留在百夫长的治疗范围内。万火归一获得复苏盾后能加强下一次主技。",
            },
            new FormationLineupGuide
            {
                Id = "riftbeast-resonance",
                Name = "裂兽连击同频队",
                FinalCards = new[] { "B22", "B23", "B25", "M20", "WIS", "B13", "M32", "M17" },
                TransitionCards = new[] { "B22", "M03", "M17", "M29", "B23", "M25" },
                ThreeStarCards = new[] { "B22" },
                OneStarCards = new[] { "M17" },
                TransitionOneStarCards = new[] { "M25" },
                Loadouts = new[]
                {
                    Role("B22", "主C，戴徽章后在搭档里设为同频领奏。", "徽章:同频", "AC", "CF"),
                    Role("M20", "主坦，保护裂兽完成技能。", "DD", "EE"),
                    Role("B23", "副输出，主C还没成型时可先持有磁带。", "AC"),
                },
                Equipment = "裂兽优先同频异响徽章、复诵磁带和读秒手册。缺徽章时可先用惯性飞轮。爱国者穿折叠堡垒或远征行囊，安纳可接多余的复诵磁带。",
                Transition = "裂兽配游击队猎犬开 2 迅攻，传令兵补续航。方阵战士负责抗伤，安纳斯塔西奥赎罪者到手开 2 连击。有同频徽章时，梅菲斯特可先担任伴奏。",
                Operation = "起手裂兽多就争取三星。2 迅攻下每战打出两次有效切割可成长，最多 4 层。拿到同频徽章后，让裂兽领奏，先凑 4 连击与 2 同频，打出异响加速的有效切割继续成长。圣徒到手就换伴奏。",
                Positioning = "裂兽设为主C及领奏，圣徒做伴奏。前排比裂兽先接敌，爱国者没有到手时继续用二星方阵战士。",
                NextSteps = "少裂兽本体或同频徽章时，可把复诵磁带与读秒手册转给安纳。",
            },
            new FormationLineupGuide
            {
                Id = "amiya-true-damage",
                Name = "阿米娅爆破真伤队",
                FinalCards = new[] { "B12", "B01", "M12", "M42", "TAL", "STEAM", "M18", "M25", "B11" },
                TransitionCards = new[] { "B01", "M17", "M29", "M12", "M42", "TAL" },
                TransitionOneStarCards = new[] { "M17" },
                Loadouts = new[]
                {
                    Role("B12", "主C，开场先靠读秒手册。反应堆会同时提高自然回复和技能需求。", "CF", "CC", "FF"),
                    Role("M18", "主坦，嘲讽帮阿米娅争取开技能的时间。", "DD"),
                    Role("STEAM", "副坦，远征行囊可先给过渡前排叠层。", "EE"),
                    Role("B11", "辅助，给阿米娅补技力，同时让法术队友受益于减抗。", "C"),
                },
                Equipment = "阿米娅炉芯终曲先做读秒手册，再补永动反应堆和储能镜。盾卫用折叠堡垒，蒸汽骑士驾驶员可拿远征行囊补第二前排。",
                Transition = "W、传令兵先打工，方阵战士负责承伤。4 级找雪怪术师开 2 爆破，中期用二星掷能者组长或塔露拉带装过渡。",
                Operation = "中期先开 4 爆破，保住二星主C。8 级找到阿米娅后，再用她和蒸汽骑士驾驶员补 6 爆破。缺阿米娅可用霜星补 6 爆破，前排撑不住时就保住二星前排和 4 爆破。",
                Positioning = "阿米娅设为主C，放在盾卫和机甲之后。对高护甲守军可优先让她接装，副输出留在另一翼处理零散守军。",
                NextSteps = "九人口加巫王。他的技力与技能强化给阿米娅，降法抗则帮助塔露拉和掷能者组长。",
            },
            new FormationLineupGuide
            {
                Id = "degenbrecher-rapid-strike",
                Name = "锏六迅攻队",
                FinalCards = new[] { "B04", "M03", "M35", "B22", "M16", "M34", "M18", "M17" },
                TransitionCards = new[] { "M03", "M35", "B22", "M17", "M16", "M29" },
                OneStarCards = new[] { "M35" },
                Loadouts = new[]
                {
                    Role("B04", "主C，补物理穿甲、普攻回技力和近身保命。", "AA", "BC", "BE"),
                    Role("M18", "主坦，让锏后手接敌。", "DD"),
                    Role("M17", "治疗支援，辅助优先照顾锏。", "CE"),
                },
                Equipment = "锏用破城锯、压榨发条和紧急转场。护甲较低的关卡可先做攻速或回转装。盾卫用折叠堡垒，传令兵可拿医疗蓄能罐。",
                Transition = "游击队猎犬、壳海狂奔者、裂兽里先上容易二星的两张。4 级补游击队狙击手，给他先拿攻速装。前排顶不住时，用方阵战士顶到盾卫到手。",
                Operation = "途中先开 4 迅攻，用二星狙击手打稳。锏到手后跟钵海收割者补 6 迅攻，前排稳了再让锏接输出装。",
                Positioning = "盾卫贴主路，锏从盾卫后方切入近战。传令兵放能跟到锏的一侧，钵海收割者去另一侧收尾。",
            },
            new FormationLineupGuide
            {
                Id = "sui-painted-world",
                Name = "岁影画中天地",
                FinalCards = new[] { "B21", "B26", "M36", "M18", "M42", "M17", "M38", "M25", "B10" },
                TransitionCards = new[] { "B01", "M21", "M17", "M38", "M42", "M18" },
                OneStarCards = new[] { "M38" },
                TransitionOneStarCards = new[] { "M38" },
                Loadouts = new[]
                {
                    Role("B21", "主C，破城锯服务常规物伤。容易倒下时可换折叠堡垒。", "CF", "AF", "AA"),
                    Role("M18", "主坦，先有行囊就让过渡坦克叠层。", "EE", "DD"),
                    Role("B26", "辅助，用剩余晶片和终端提前落子。", "CF"),
                    Role("B10", "治疗，九人口帮盾卫留住前排。", "CE"),
                },
                Equipment = "岁用读秒手册、测距刻度，物理打重装时加破城锯，容易倒下就换折叠堡垒。盾卫用远征行囊、折叠堡垒，易有多余散件可另做读秒手册。",
                Transition = "W、宿主士兵、传令兵开局，4 级找萨卡兹术师开 2 萨卡兹和 2 提词。掷能者组长接装，盾卫换下宿主士兵，梅菲斯特补续航。",
                Operation = "易和首言者到齐开 4 提词并配成搭档，首言者的多段技能给易回技力。见到岁且前排能站稳再换主C，留掷能者组长补法术输出。",
                Positioning = "在搭档界面把画境中心设在前排常走的己方合法格。遇到范围伤害强的守军时，盾卫与后排适当错开。",
                NextSteps = "先用梅菲斯特撑住续航，九人口见坎诺特再加主C增益，并开 2 复苏。",
            },
            new FormationLineupGuide
            {
                Id = "cadejo-hitchhike",
                Name = "卡德霍六便车队",
                FinalCards = new[] { "B14", "SLUG", "M03", "M11", "M33", "M18", "M12", "M17" },
                TransitionCards = new[] { "SLUG", "M03", "M11", "M17", "M33", "M18" },
                ThreeStarCards = new[] { "B14" },
                OneStarCards = new[] { "M17" },
                Loadouts = new[]
                {
                    Role("B14", "主C兼载具，普攻带动召犬，坦装保护乘客。", "AB", "EE", "DD"),
                    Role("M11", "远程乘客，用普攻追上载具的输出节奏。", "BB"),
                    Role("M33", "第二载具，缺坦装时可直接用散件。", "D"),
                },
                Equipment = "卡德霍用惯性飞轮、远征行囊和折叠堡垒，维持普攻和前排承伤。雪怪狙击手可用连发机匣，第二辆载具缺坦度时补护甲板。",
                Transition = "源石虫、游击队猎犬、雪怪狙击手先用二星打工。4 级找囊海爬行者做第一辆载具，让雪怪狙击手或猎犬搭车。盾卫先担主坦，卡德霍到手再换装备。",
                Operation = "先让一辆车带一名二星乘客上阵。到 6 便车再开第二对，常用卡德霍搭雪怪狙击手、囊海爬行者搭源石虫。雪怪术师再补寒冷。",
                Positioning = "从搭档界面确认两对各有一名重型载具和一名小型或中型便车乘客。两车错开进场，避免一波范围伤害同时打到所有人。",
            },
            new FormationLineupGuide
            {
                Id = "endgame-amiya-prompts",
                Name = "炉芯四提词队",
                FinalCards = new[] { "B12", "M20", "B11", "B26", "M36", "B10", "M25", "M17", "M14" },
                TransitionCards = new[] { "B01", "M17", "M29", "M12", "M42", "M25", "M14" },
                OneStarCards = new[] { "M17" },
                Loadouts = new[]
                {
                    Role("B12", "主C，优先早放第一次真伤，再补长战回转。", "CF", "CC", "FF"),
                    Role("M20", "主坦，前中期可让方阵战士先持有。", "DD", "EE"),
                    Role("B11", "技力支援，主C先拿读秒手册，多一件再给巫王。", "CF"),
                    Role("B10", "主治疗，稳住阿米娅和前排的血量。", "CE"),
                },
                Equipment = "阿米娅炉芯终曲优先读秒手册，再补永动反应堆和储能镜。爱国者用折叠堡垒、远征行囊，坎诺特用医疗蓄能罐。",
                Transition = "起手 W、传令兵，补方阵战士承伤。4 级买雪怪术师开 2 爆破，中期由二星掷能者组长或霜星拿读秒手册继续清场，梅菲斯特补治疗。",
                Operation = "8 级先保二星过渡主C和可以扛住守军的前排。阵容能赢再升 9，阿米娅到手先接输出装，巫王或爱国者谁先来先换弱位。9 级核心到手就先补星，经济和战力都有余量再升 10。",
                NextSteps = "缺阿米娅就保二星霜星，缺爱国者就保二星方阵战士。易、首言者和传令兵先留着，巫王或坎诺特可以逐个换进来。",
                Positioning = "爱国者先接敌，阿米娅设主C。易和首言者搭提词，首言者的多段技能给易回技力，易再强化阿米娅。",
            },
            new FormationLineupGuide
            {
                Id = "seaborn-reaper",
                Name = "海嗣溟痕收割队",
                FinalCards = new[] { "M34", "M35", "M33", "M36", "M17", "M24", "M25", "M32" },
                TransitionCards = new[] { "M35", "M03", "M17", "M33", "M34", "M25" },
                ThreeStarCards = new[] { "M34" },
                OneStarCards = new[] { "M17" },
                Loadouts = new[]
                {
                    Role("M34", "主C，保住苏醒后的输出窗口，自损也能积累部分熔炉进度。", "AC", "EF", "BE"),
                    Role("M33", "前排，用生命和双抗分担伤害。", "EE", "DD"),
                    Role("M25", "治疗，给收割者维持血量。", "CE"),
                    Role("M32", "辅助，用护盾和减防保护收割者输出。", "C"),
                },
                Equipment = "钵海收割者用复诵磁带、苦痛熔炉和紧急转场。囊海爬行者带远征行囊或折叠堡垒，梅菲斯特用医疗蓄能罐。",
                Transition = "壳海狂奔者、游击队猎犬先开 2 迅攻，传令兵补疗。4 级买囊海爬行者开 2 海嗣，让狂奔者暂穿输出装。收割者二星后再转交。",
                Operation = "首言者到手再上 4 海嗣，让传令兵和首言者搭提词。收割者苏醒后会持续掉血，看到他经常打不完技能就先补梅菲斯特或百夫长。",
                Positioning = "让收割者从溟痕覆盖的主路切入，囊海爬行者走在前面。若有两枚海嗣徽章，可放给治疗或辅助开 6 海嗣。",
                NextSteps = "第八位用蔓德拉保收割者，和梅菲斯特开 2 同频。可设蔓德拉领奏、梅菲斯特伴奏。",
            },
            new FormationLineupGuide
            {
                Id = "endgame-wisadel-combo",
                Name = "维维美六连击队",
                FinalCards = new[] { "WIS", "M20", "B13", "B22", "B23", "B25", "M28", "M17", "B10" },
                TransitionCards = new[] { "B22", "M03", "M17", "M29", "M25", "B23", "B25" },
                OneStarCards = new[] { "B22", "M17" },
                Loadouts = new[]
                {
                    Role("WIS", "主C，预设 S3。换 S1 时用惯性飞轮、压榨发条、破城锯。", "CF", "AC", "AA"),
                    Role("M20", "主坦，给连续炮击争取完整窗口。", "DD", "EE"),
                    Role("B23", "副输出，维维美成型前可先带回转装备。", "AC"),
                    Role("B10", "治疗，优先保住前排和炮手。", "CE"),
                },
                Equipment = "维维美群战用 S3，配读秒手册、复诵磁带和破城锯。单首领可试 S1，把前两件换成惯性飞轮和压榨发条。爱国者穿折叠堡垒、远征行囊。",
                Transition = "裂兽、猎犬开 2 迅攻，传令兵补疗，缺前排上方阵战士。中期用二星安纳和瓦列里奥配出 2 伊比利亚，安纳先穿输出装。",
                Operation = "8 级优先完善安纳、瓦列里奥与二星前排。能过关再升 9，维维美来时先看她能否接主C，爱国者和圣徒分开补。缺他们就先打 2 或 4 连击。9 级战力稳且有余钱时，升 10 再找维维美二星。",
                NextSteps = "缺爱国者时，让泥岩带坦装继续站主路。缺坎诺特时留梅菲斯特做治疗，6 连击可等圣徒来后再开。",
                Positioning = "两名前排优先接敌，维维美和传令兵站同侧。首领容易耗尽队伍血量时，伊比利亚誓约先选赎罪。",
            },
            new FormationLineupGuide
            {
                Id = "crownslayer-theater",
                Name = "弑君者无间剧场队",
                FinalCards = new[] { "B03", "B05", "B09", "B15", "B13", "M18", "M25", "M17" },
                TransitionCards = new[] { "B01", "M17", "M25", "B05", "B03", "M18" },
                ThreeStarCards = new[] { "B03" },
                OneStarCards = new[] { "M17" },
                Loadouts = new[]
                {
                    Role("B03", "主C兼主角，紧急转场给切后排多留一层盾。", "AC", "CF", "BE"),
                    Role("M18", "主坦，让弑君者有时间开始连斩。", "DD", "EE"),
                    Role("B05", "副输出，靠轰击命中不同守军叠层。", "AF"),
                },
                Equipment = "弑君者用复诵磁带、读秒手册和紧急转场。盾卫穿折叠堡垒或远征行囊，汉科可拿多余的技能伤害装。",
                Transition = "W 和传令兵开局，4 级找弑君者与大总统汉科开 2 剧场。谁先二星谁先拿装备，酒神到手用下一个空位补支援。",
                Operation = "6 级前后先追稳弑君者和可用的前排。最后的圣愚或圣徒到手后补 4 剧场。五名天然剧场成员齐后，一枚无间剧场徽章可给盾卫开 6 人档。",
                Positioning = "弑君者做主C和主角。最近的剧场队友承担替身伤害，先让较能承伤的成员靠近弑君者，保护酒神的施法。",
            },
            new FormationLineupGuide
            {
                Id = "endgame-all-fires-relay",
                Name = "万火六接棒队",
                FinalCards = new[] { "B08", "M20", "B10", "B13", "M14", "M32", "M30", "B24", "M25" },
                TransitionCards = new[] { "B01", "M17", "M29", "M30", "M25", "M14", "M32", "B24" },
                OneStarCards = new[] { "M30" },
                Loadouts = new[]
                {
                    Role("B08", "主C兼接棒者，保住第一轮范围爆发。", "CF", "AF", "CD"),
                    Role("M20", "主坦，方阵战士可提前拿行囊叠层。", "DD", "EE"),
                    Role("M32", "护盾辅助，可优先补一个回技力散件。", "C"),
                    Role("B10", "后排治疗，等队友掉血后发挥续航。", "CE"),
                },
                Equipment = "万火归一带读秒手册、测距刻度、能量护幕。爱国者穿折叠堡垒、远征行囊，坎诺特用医疗蓄能罐。",
                Transition = "W 和传令兵开局，买方阵战士与逐火战士。中期让霜星拿输出装，逐火、蔓德拉、黑蛇依次进队开 4 接棒。梅菲斯特补治疗。",
                Operation = "8 级以 4 接棒的二星霜星或黑蛇打稳当前节点。过关稳定再升 9，万火归一来后换主C和接棒者，爱国者补齐第六个接棒成员。坎诺特与圣徒按来牌补，九人口缺输出或坦度时先补二星，再考虑 10 级。",
                NextSteps = "缺万火就继续由霜星接棒。缺爱国者时，用方阵战士守前排，等到手再开 6 接棒。",
                Positioning = "逐火战士和爱国者先接敌，万火归一放在后面保持输出。各接棒队友首次归来才传层，给他们正常交战与返场的空间。",
            },
            new FormationLineupGuide
            {
                Id = "iberia-penance",
                Name = "伊比利亚赎罪连击队",
                FinalCards = new[] { "B23", "B25", "B22", "M18", "M25", "B09", "M38", "M32" },
                TransitionCards = new[] { "B01", "B22", "M29", "M38", "B23", "M18" },
                ThreeStarCards = new[] { "B23" },
                OneStarCards = new[] { "B22", "M38" },
                Loadouts = new[]
                {
                    Role("B23", "主C。瓦列里奥先二星且能站稳时，可让他接同套装备。", "AC", "AA", "CF"),
                    Role("M18", "主坦，给两名连击输出留施法时间。", "DD", "EE"),
                    Role("M25", "治疗，缓解前排和瓦列里奥承伤。", "CE"),
                    Role("M32", "辅助，给安纳加盾并削弱目标护甲。", "C"),
                },
                Equipment = "安纳斯塔西奥赎罪者优先复诵磁带、破城锯、读秒手册。瓦列里奥先二星时也能接这套装备。盾卫用折叠堡垒或远征行囊。",
                Transition = "W、裂兽先带队，萨卡兹术师和 W 开 2 萨卡兹。方阵战士顶前，安纳到手配裂兽开 2 连击，再换盾卫保输出。",
                Operation = "安纳二星先用作主C，拿到瓦列里奥后开 2 伊比利亚。整备选全队誓约时，前排吃紧用赎罪，单首领拖到最后一段血可选审判，能站住再试狂信。",
                Positioning = "盾卫先吃伤害，安纳站后排稳定叠技能，瓦列里奥站在安纳前侧。两枚伊比利亚徽章可分给盾卫和梅菲斯特，开 4 人档再选一种誓约。",
                NextSteps = "第八位补蔓德拉，兼顾护盾和减甲。已激活的同频可让梅菲斯特给蔓德拉伴奏。",
            },
            new FormationLineupGuide
            {
                Id = "endgame-talulah-hope",
                Name = "塔露拉整合火雨队",
                FinalCards = new[] { "TAL", "M20", "B10", "B11", "B12", "M14", "M25", "M17", "B01" },
                TransitionCards = new[] { "B01", "M17", "M25", "B03", "M29", "TAL", "M14" },
                OneStarCards = new[] { "M17" },
                TransitionOneStarCards = new[] { "M17" },
                Loadouts = new[]
                {
                    Role("TAL", "主C，火雨只打每行最前方守军，复诵磁带回转看实际命中段。", "CF", "AC", "AF"),
                    Role("M20", "主坦，领防装保护塔露拉和阿米娅。", "DD", "EE"),
                    Role("B11", "技能支援，主C装备齐了再考虑给他读秒。", "CF"),
                    Role("B10", "治疗，首次施法还能产生金币。", "CE"),
                },
                Equipment = "塔露拉带读秒手册、复诵磁带、测距刻度，升费时仍由强势副C分担输出。爱国者用折叠堡垒和远征行囊，坎诺特用医疗蓄能罐。",
                Transition = "W、传令兵开局，补梅菲斯特或弑君者尽早开 3 整合攒希望。方阵战士顶前，塔露拉未到时由二星 W 或霜星拿输出装备。",
                Operation = "目标在 8 级先保 5 整合和现有战力，塔露拉两次二星时都有升费机会，每次都会回一星。能扛住战力回落才升费。打稳再升 9，按缺口依次补爱国者、巫王、坎诺特或阿米娅。9 级已有核心二星且资源有余量，再升 10。",
                NextSteps = "整合希望发当前形态的一星塔露拉。预算吃紧时可选强化，继续靠已有的塔露拉打中盘，或让阿米娅接管终局。",
                Positioning = "让爱国者顶在塔露拉前面。多行守军各自有前排拦截时，霜星先帮助清前排，阿米娅补高护甲目标。",
            },
            new FormationLineupGuide
            {
                Id = "steam-drivers",
                Name = "蒸汽骑士机甲队",
                FinalCards = new[] { "STEAM", "M29", "M27", "B01", "M42", "M25", "M18", "M38" },
                TransitionCards = new[] { "B01", "M17", "M29", "M27", "M42", "M18" },
                OneStarCards = new[] { "M38" },
                Loadouts = new[]
                {
                    Role("STEAM", "主驾驶，普通装备触发与回技力由机甲继承。", "EE", "AC", "DD"),
                    Role("M29", "候选驾驶员，带徽章合体后用生命面板贡献机甲。", "E"),
                    Role("M27", "候选驾驶员，合体后可用钢刃补攻击面板。", "A"),
                    Role("M25", "后排治疗，继续独立上场。", "CE"),
                },
                Equipment = "主驾驶优先远征行囊、复诵磁带和折叠堡垒。其他驾驶员拿生命或攻击面板装备，继承的普通装备触发以主驾驶为准。",
                Transition = "W 和传令兵先开局，方阵战士、践行者谁先二星谁接坦装。掷能者组长与 W 开 2 爆破，梅菲斯特接续航。",
                Operation = "招到蒸汽骑士驾驶员先上 1 蒸汽。徽章匣有蒸汽徽章时，先给已有星级的方阵战士；拿到第二枚再考虑让践行者合体。",
                Positioning = "从搭档界面确认主驾驶，并让盾卫站在机甲侧翼保护后排。1 蒸汽时方阵和践行者仍各自出战。",
                NextSteps = "2 蒸汽有高压护甲，3 蒸汽才追加肩炮。多名驾驶员只合成一台机甲。第八位补萨卡兹术师开 4 萨卡兹，再给机甲目标挂易伤。",
            },
            new FormationLineupGuide
            {
                Id = "endgame-saint-blessing",
                Name = "圣徒赐福连段队",
                FinalCards = new[] { "B25", "B13", "B23", "M20", "B11", "M32", "B09", "M25", "M38" },
                TransitionCards = new[] { "B22", "M17", "M29", "M25", "B23", "B25", "B09" },
                OneStarCards = new[] { "M38" },
                Loadouts = new[]
                {
                    Role("B25", "主C，八段技能可多次吃到圣徒附伤。拿到同频徽章后可替换破城锯。", "AC", "CF", "AA"),
                    Role("M20", "主坦，让瓦列里奥在护盾后打完整段。", "DD", "EE"),
                    Role("B13", "附伤辅助，先合主C装备，有余料再让圣徒更早开技能。", "CF"),
                    Role("M25", "治疗，稳住两名连击输出。", "CE"),
                },
                Equipment = "瓦列里奥用复诵磁带、读秒手册、破城锯，安纳可先带装。爱国者用折叠堡垒或远征行囊，圣徒有多余散件再做读秒手册。",
                Transition = "裂兽、传令兵开局，方阵战士接前排。安纳到手与裂兽开 2 连击，再补梅菲斯特和酒神。瓦列里奥二星且能站稳时接输出装。",
                Operation = "8 级先用二星安纳或瓦列里奥打稳。上 9 后优先找圣徒开附伤，爱国者和巫王按前排或回转缺口补。缺圣徒时继续打伊比利亚连击，核心二星且有余钱才考虑升 10。",
                Positioning = "瓦列里奥设为主C，靠爱国者或蔓德拉的盾保护。有同频徽章时让瓦列里奥领奏、圣徒伴奏；徽章未到可先让酒神和圣徒配对。",
                NextSteps = "满阵开 4 连击、5 同频、2 伊比利亚。酒神和蔓德拉已经能支援，缺爱国者先留二星盾卫或方阵战士。",
            },
        };
    }
}
