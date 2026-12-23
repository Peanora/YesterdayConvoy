using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace YesterdayConvoy
{
    // Scene terrain is authored by FormationBattleTools; this component creates actors only.
    public sealed partial class FormationBattleController : MonoBehaviour
    {
        public const string SceneName="FormationBattle";
        public FormationBattleModel Model {get;private set;}
        public FormationShopSession Session {get;private set;}
        public ShopTrialModel Shop=>Session?.Shop;
        public bool Ready {get;private set;}
        public bool CombatViewActive=>Ready&&(PvpCombatViewActive||Model!=null&&(Model.Phase==FormationPhase.Fighting||Model.Phase==FormationPhase.Exiting));
        public bool FormationPreparationUiVisible=>Ready&&!FormationStartOverlayVisible&&!FormationBoardUnfoldActive&&!CombatViewActive&&!CampaignSettlementKeepsBattleView;
        public int SelectedSlot {get;private set;}=0;
        public static Rect BattleRect=>new Rect(0,0,1280,720);
        // Let the near edge of the gate share the clear space before the equipment
        // rail. This does not add a legal column or move any controls.
        public static Rect BoardInputRect => new Rect(188, 64, 832, 514);
        public Camera battleCamera;
        [NonSerialized] public FormationBattleTerrainAuthoring terrain;
        public FormationBattleMaps maps;
        public Material actorTemplate,lineTemplate;
        public CardDefinition[] formationCards=Array.Empty<CardDefinition>();
        public int seed=20261117;
        public float roundSeconds=90,reviveSeconds=8;
        readonly Dictionary<string,ArtCatalog> art=new Dictionary<string,ArtCatalog>();
        readonly Dictionary<int,SpriteRenderer> bodies=new Dictionary<int,SpriteRenderer>();
        readonly List<string> pinned=new List<string>();
        Material actorMaterial,lineMaterial;
        Transform actorRoot;
        string loading="正在准备战斗动作…";
        double lastSoundAt=-10;
        bool soundEnabled=true;
        bool skillCameraEnabled = true;
        bool pointerHeld;
        Vector2 pointerStart;
        string notice="";

        IEnumerator Start()
        {
            Application.runInBackground = true;
            FormationUnitArt.RegisterCards(formationCards);
            string[] args = Environment.GetCommandLineArgs();
            bool fullCampaign = !FormationBattleSmokeDriver.Requested && Array.IndexOf(args, "-formationLegacyDemo") < 0;
            bool v09Evidence = Array.Exists(args, arg => arg is "-formationEconomySmoke" or "-formationConsumableSmoke" or
                "-formationBalanceCompare" or "-formationBalancePreview");
            if (fullCampaign && FormationShopSession.Current == null && !FormationCampaignEvidence.Requested &&
                !FormationShowcaseRecorder.Requested && !v09Evidence && !Application.isBatchMode)
            {
                OpenFormationStart();
                while (FormationStartOverlayVisible) yield return null;
            }
            Session = Session ?? FormationShopSession.Current ?? FormationShopSession.StartNew(
                fullCampaign&&!FormationCampaignEvidence.Requested ? Guid.NewGuid().GetHashCode() : seed,fullCampaign:fullCampaign);
            seed=Session.Seed;
            BeginFormationStartupLoading();
            var combatPanels = StartCoroutine(FormationHudChrome.WarmCombatPanels());
            if(Session.Run?.OpeningRewardsPending==true)notice=Session.Run.LastSummary;
            if (maps != null)
            {
                // Keep the loading view while Unity activates the authored additive scenes.
                bool cameraWasEnabled = battleCamera != null && battleCamera.enabled;
                if (cameraWasEnabled) battleCamera.enabled = false;
                try
                {
                    yield return maps.LoadScenes((loaded, total, board) =>
                    {
                        float p = .06f + .54f * (total > 0 ? (float)loaded / total : 1f);
                        string mapName = FormationBattleMaps.DisplayName(board);
                        int shown = Math.Min(loaded + 1, total);
                        SetFormationStartupLoading(p, "地形场景",
                            loaded < total ? $"正在载入战场地形 · {mapName} ({shown}/{total})" : $"战场地形载入完成 ({total}/{total})",
                            $"已载入十图场景 {loaded}/{total}");
                    });
                }
                finally { if (cameraWasEnabled && battleCamera != null) battleCamera.enabled = true; }
                terrain = maps.Canyon.terrain;
                foreach (var water in maps.Canyon.GetComponentsInChildren<FormationCanyonWater>(true))
                    water.Bind(this);
            }
            SetFormationStartupLoading(.63f, "战场构建", "正在配置棋盘地势与战术材质…", "地形场景就绪 · 初始化渲染管线");
            Model=new FormationBattleModel(seed,SelectFormationTerrain(Session.Run));Session.ApplyTo(Model);
            if(Session.Run!=null)Model.BindCampaign(Session.Run);
            else {Model.LimitSeconds=roundSeconds;Model.ReviveSeconds=reviveSeconds;}
            if(battleCamera==null)battleCamera=Camera.main;
            actorRoot=new GameObject("Dynamic formation actors").transform;
            actorRoot.SetParent(transform,false);
            actorMaterial=actorTemplate!=null?new Material(actorTemplate):new Material(Shader.Find("Sprites/Default"));
            // The existing grounded shader keeps depth on the upright plane at
            // the feet. A raw billboard lets a rear low wall slice a tall torso.
            var groundedActor=Resources.Load<Shader>("TacticalActor");
            if(groundedActor==null)throw new InvalidOperationException("Missing grounded formation actor shader.");
            actorMaterial.shader=groundedActor;
            lineMaterial=lineTemplate!=null?new Material(lineTemplate):new Material(Shader.Find("Hidden/Internal-Colored"));
            lineMaterial.SetInt("_SrcBlend",(int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            lineMaterial.SetInt("_DstBlend",(int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            lineMaterial.SetInt("_Cull",0);lineMaterial.SetInt("_ZWrite",0);
            // Metadata covers the roster; only current actors warm their actual action pages.
            if (PvpModeActive) RebuildPvpScoutPreview();
            var requiredArt = RequiredFormationArtIds().ToArray();
            for (int i = 0; i < requiredArt.Length; i++)
            {
                string id = requiredArt[i];
                string unitName = ResolveFormationArtDisplayName(id);
                float p = .66f + .30f * (requiredArt.Length > 0 ? (float)i / requiredArt.Length : 1f);
                SetFormationStartupLoading(p, "作战整备",
                    $"正在整备作战单位 · {unitName} ({i + 1}/{requiredArt.Length})",
                    $"动作与特效预热 {i + 1}/{requiredArt.Length}");
                yield return WarmFormationArt(id);
            }
            if (!PvpModeActive) WarmFormationOpening();
            if (combatPanels != null) yield return combatPanels;
            SetFormationStartupLoading(.98f, "部署完成", "正在展开战术棋盘与备战席…", "即将进入部署视图");
            Ready=true;EnsureOriginalShop();SelectFirstLineup();SyncActors();approvedShop.SyncShopBenchModels();
            InitializeFormationCamera();
            CompleteFormationStartupLoading();
            BeginFormationBoardUnfold();
            Debug.Log(Session.Run!=null?"FORMATION_CAMPAIGN_READY: approved v0.8 full challenge, finite economy and authored board":"FORMATION_DEMO_READY: legacy formation test");
        }

        FormationBattleTerrainLayout SelectFormationTerrain(FormationCampaignRun run)
        {
            if (maps == null) return terrain?.BuildLayout();
            return maps.Select(run?.CurrentBoard ?? FormationBattleMaps.Board.Canyon);
        }
        void Update()
        {
            TickFirstBattleTutorial();
            TickFormationDiscovery();
            TickPvpSession(Time.unscaledDeltaTime);
            if (FormationStartOverlayVisible)
            {
                if (bossPhaseAudioBattle != null) StopBossPhaseAudio();
                SyncFormationCombatPostProcess();
                UpdateFormationBackgroundMusic();
                TickFormationStartInput();
                return;
            }
            if(!Ready)
            {
                TickFormationStartupLoading(Time.unscaledDeltaTime);
                UpdateFormationBackgroundMusic();
                return;
            }
            TickFormationStartupLoading(Time.unscaledDeltaTime);
            battleCamera.rect=TacticalViewport.Current.CameraRect(BattleRect);
            if (FormationBoardUnfoldActive)
            {
                UpdateFormationBackgroundMusic();
                TickFormationBoardUnfold(Time.unscaledDeltaTime);
                if (FormationBoardUnfoldActive) return;
            }
            RefreshFormationAnimationProfiles();
            bool showcaseDrives = FormationShowcaseRecorder.Drives(this) || FormationBalanceEvidence.Drives || FormationEconomyEvidence.Drives;
            bool opening = FormationBattleOpeningActive;
            // Offline capture may take longer than a rendered frame. Keep gameplay, opening and audio
            // on the requested frame interval, with the real-time clock unchanged during play.
            float battleDelta = Time.captureDeltaTime > 0 ? Time.captureDeltaTime : Time.unscaledDeltaTime;
            if(!showcaseDrives && !PvpModeActive)
            {
                if(!opening)Model.Advance(Model.BattleFrameSeconds(battleDelta, CommanderSimulationTimeScale));
                TickCampaignSettlement();TickCampaignSupplyAdvance();
            }
            TickCommanderBattleInput();
            RefreshFormationOperatingVisibility();
            TickFormationBattleOpening(battleDelta);
            TickFormationCamera(battleDelta);
            approvedShop?.Tick();
            TickFormationOpeningDelivery(Time.unscaledDeltaTime);
            TickFormationRewards(Time.unscaledDeltaTime);
            TickFormationTraitFeedback(Time.unscaledDeltaTime);
            TickFormationReunionFeedback(Time.unscaledDeltaTime);
            if(Input.GetKeyDown(KeyCode.Tab)&&Model.Phase==FormationPhase.Preparation&&!CampaignInteractionBlocked&&!formationMenuOpen)ToggleFormationMarket();
            if(Input.GetKeyDown(KeyCode.D)&&marketVisible&&!ShopPanelTransitioning&&CanTrade&&!CampaignInteractionBlocked&&!formationMenuOpen&&!shopOddsVisible&&!formationExitOpen)RefreshMarket();
            if(!formationMenuOpen&&!CampaignInteractionBlocked&&Input.GetKeyDown(KeyCode.V))ToggleFormationView();
            if(!formationMenuOpen&&!formationExitOpen&&Input.GetKeyDown(KeyCode.Space))
            {
                if (PvpCombatViewActive && pvpSession?.Mode == PvpMatchMode.LocalVsAi && pvpSession.ActiveBattle != null)
                    pvpSession.ActiveBattle.Paused = !pvpSession.ActiveBattle.Paused;
                else if (!PvpModeActive && Model.Phase != FormationPhase.Preparation)
                    Model.Paused = !Model.Paused;
            }
            if(Input.GetKeyDown(KeyCode.Escape))
                DismissFormationInteraction();
            EnsureFormationArt();UpdateDeploymentPreview();SyncActors();TickBattleRewardDrops();
            if(!showcaseDrives&&!opening)
            {
                UpdateFormationSounds();
                if (!PvpModeActive)
                {
                    UpdateBossPhaseAudio();
                    UpdateSnowBossAudio();
                }
            }
            UpdateFormationBackgroundMusic();
        }
        void OnApplicationFocus(bool focus)
        {
            if (focus) return;
            CancelFormationDifficultyPointer();
            pressedGroundBall = null;
            CancelFormationEquipmentInteraction();
            CancelFormationDrag();
        }

        void DismissFormationInteraction()
        {
            CancelFormationDrag();
            if (formationLineupGuideOpen) { PlayFormationUiSound(FormationUiSound.Cancel); BackFromFormationLineupGuide(); return; }
            if (formationMenuOpen) { PlayFormationUiSound(FormationUiSound.Cancel); CloseFormationMenu(); return; }
            if (TryDismissFormationDecision()) { PlayFormationUiSound(FormationUiSound.Cancel); return; }
            if (formationExitOpen || campaignInventoryOpen || campaignFormationOpen || campaignRouteOpen ||
                campaignScoutingOpen || campaignRewardChoiceOpen || campaignResultSummaryOpen || FormationStrategyHistoryOpen)
            { PlayFormationUiSound(FormationUiSound.Cancel); CloseCampaignPanels(); return; }
            if (rewardHistoryOpen) { PlayFormationUiSound(FormationUiSound.Cancel); rewardHistoryOpen = false; return; }
            if (shopOddsVisible) { PlayFormationUiSound(FormationUiSound.Cancel); shopOddsVisible = false; return; }
            if (TryCancelCommanderAim()) { PlayFormationUiSound(FormationUiSound.Cancel); return; }
            if (CancelFormationEquipmentDrag() || CancelFormationEquipmentInteraction() || CloseFormationRecipeItem() ||
                CloseFormationEquipmentDetails() || CloseFormationRouteDetails() || CloseCommanderPrepInspector() ||
                CloseFormationInspection() || CloseFormationTraitDetails())
            { PlayFormationUiSound(FormationUiSound.Cancel); return; }
            if (MarketVisible) SetMarketVisible(false);
            else if (CombatViewActive) { PlayFormationUiSound(FormationUiSound.Click); Model.Paused = true; }
        }
        public static Vector3 WorldPoint(Vector2 cell)=>new Vector3(cell.x-(FormationBattleModel.Width-1)*.5f,.12f,cell.y-(FormationBattleModel.Height-1)*.5f);
        public Vector3 ActorWorldPoint(Vector2 cell)=>WorldPoint(DisplayBoardCell(cell))+Vector3.up*(PvpFlatArenaActive?0f:(Model?.Terrain?.HeightAt(cell)??0));
        public Vector3 ActorWorldPoint(FormationActor actor)=>ActorWorldPoint(actor.Position);
        public static Vector2 CellScreen(Vector2 cell)=>TacticalViewport.Current.FromScreen(Camera.main.WorldToScreenPoint(WorldPoint(cell)));
        bool TryCell(Vector2 point,out Vector2Int cell)
        {
            if(!CanEditFormationView||!BoardInputRect.Contains(point)||FormationShopBlocksPoint(point)){cell=default;return false;}
            var screen=TacticalViewport.Current.ToScreen(point);
            var ray=battleCamera.ScreenPointToRay(screen);var plane=new Plane(Vector3.up,new Vector3(0,.12f,0));
            if(!plane.Raycast(ray,out float distance)){cell=default;return false;}
            // A 2x2 body's centre lies on a grid seam. Choose one side consistently rather
            // than alternating at .5 ties with banker's rounding as the body crosses columns.
            var p=ray.GetPoint(distance);cell=new Vector2Int(Mathf.FloorToInt(p.x+FormationBattleModel.Width*.5f+.0001f),Mathf.FloorToInt(p.z+FormationBattleModel.Height*.5f+.0001f));
            return cell.x>=0&&cell.x<FormationBattleModel.Width&&cell.y>=0&&cell.y<FormationBattleModel.Height;
        }
        FormationFighter FormationUnitAt(Vector2 point)
        {
            if (!CanEditFormationView || FormationShopBlocksPoint(point)) return null;
            FormationFighter picked = null;
            float nearest = float.MaxValue;
            // The visible body can extend over the tile behind its deployment footprint.
            foreach (var unit in Model.Units)
            {
                if (!unit.Enabled || !FormationActorScreenRect(unit).Contains(point)) continue;
                var foot = CellScreen(unit.SpawnCenter);
                float distance = Mathf.Abs(point.x - foot.x) + Mathf.Abs(point.y - (foot.y - 28)) * .15f;
                if (distance >= nearest) continue;
                nearest = distance;
                picked = unit;
            }
            if (picked != null || !TryCell(point, out var cell)) return picked;
            return Model.Units.FirstOrDefault(u => u.Enabled && u.DeploymentCells.Contains(cell));
        }
        public void ProcessPointer(EventType type,Vector2 point)
        {
            if(!Ready||formationMenuOpen||Model.Phase!=FormationPhase.Preparation||CampaignInteractionBlocked)return;
            if (type == EventType.MouseDown && FormationInspectionAvailable &&
                !FormationInspectionTarget.Contains(point) && !FormationInspectionBlocksPoint(point) &&
                !FormationEquipmentDetailsRect.Contains(point))
                CloseFormationInspection();
            bool heldPiece=pointerHeld&&shopDragInstance>0;
            if(type!=EventType.MouseDrag||!heldPiece)
            {
                // Panels block starting and committing a drag, but crossing them while
                // holding a piece must not drop the preview or lose the original grab.
                if(FormationSupplyBlocksPoint(point)&&
                    !(type==EventType.MouseUp&&heldPiece&&FormationSellRight.Contains(point)))
                {CancelFormationDrag();return;}
                if(FormationTraitDetailsOpen&&FormationTraitDetailsRect.Contains(point)||
                    FormationInspectionBlocksPoint(point)||OperationsBlocksPoint(point))
                {CancelFormationDrag();return;}
            }
            if (pressedFormationOffer >= 0 && type != EventType.MouseDown)
            {
                if (type == EventType.MouseUp) ReleaseFormationOffer(point);
                else if (type == EventType.MouseDrag && Vector2.Distance(point, pointerStart) > 6) CancelFormationDrag();
                return;
            }
            if (!((marketVisible || ShopPanelTransitioning) && FormationMarketRect.Contains(point)) &&
                ProcessCampaignSeaPointer(type, point)) return;
            formationShopPointer=point;
            if(type==EventType.MouseDown)
            {
                CancelFormationDrag();pointerHeld=true;pointerStart=point;
                if(FormationShopPointerDown(point))return;
                if(!CanEditFormationView){CancelFormationDrag();return;}
                if(FormationShopBlocksPoint(point)||!BoardInputRect.Contains(point)){CancelFormationDrag();return;}
                var picked = FormationUnitAt(point);
                if(picked!=null)
                {
                    SelectedSlot=picked.Slot;selectedPiece=picked.Instance;shopDragInstance=picked.Instance;
                    PrepareFieldDeploymentGrab(picked,point);
                    PlayFormationUiSound(FormationUiSound.BoardPickup);
                }
            }
            if(type==EventType.MouseDrag)UpdateDeploymentPreview();
            if(type==EventType.MouseUp)
            {
                if(heldPiece&&Vector2.Distance(point,pointerStart)>6)
                {
                    if(!FormationShopPointerUp(point)&&TryCell(point,out var cell))
                        PlaceFormationPiece(shopDragInstance,DeploymentAnchor(cell));
                }
                else if(pointerHeld&&!heldPiece&&Vector2.Distance(point,pointerStart)<=6&&BoardInputRect.Contains(point))
                { CloseFormationTraitDetails(); CloseFormationInspection(); CloseFormationEquipmentDetails(); }
                else if(heldPiece)
                    ToggleFormationPieceInspection(shopDragInstance);
                CancelFormationDrag();SyncActors();
            }
        }
        public void StartBattle() => TryStartFormationBattle(false);
        internal bool StartFormationBattleOpening() => TryStartFormationBattle(true);

        bool TryStartFormationBattle(bool playOpening)
        {
            if(!Ready||FormationStartOverlayVisible||Model.Phase!=FormationPhase.Preparation||CampaignInteractionBlocked||openingGroundBall!=null||Campaign!=null&&(!Session.CanShop||Campaign.CurrentNode.Kind=="补给"))return false;
            if (Campaign?.IsTutorial == true && TutorialStep() < 8)
            { notice = "请先完成上方教学步骤"; return false; }
            if(OverflowCount>0){notice="备战席还有溢出角色，请先上阵或出售。";PlayFormationUiSound(FormationUiSound.Reject);return false;}
            if(!RosterArtReady){notice="正在准备上阵角色动作，请稍候。";PlayFormationUiSound(FormationUiSound.Reject);return false;}
            if(Campaign!=null&&!Model.ValidateSeaPlacement(out var seaReason)){notice=seaReason;PlayFormationUiSound(FormationUiSound.Reject);return false;}
            ResetCommanderInteractionState();
            Session.SavePositions(Model);Session.ApplyTo(Model);
            if(!Model.StartBattle()){notice="请先将至少一名已购买角色加入上阵席位。";PlayFormationUiSound(FormationUiSound.Reject);return false;}
            CaptureFormationDiscoveryBeforeLeavingPreparation();
            campaignSeaPainting=false;rewardHistoryOpen=false;CloseFormationTraitDetails();CloseFormationInspection();CloseFormationRouteDetails();
            CancelFormationEquipmentInteraction();CloseFormationEquipmentDetails();SetMarketVisible(false);CancelFormationDrag();RefreshFormationOperatingVisibility();notice="";
            // Sync the first frame in the opening's camera state. Otherwise the post-process turns
            // on for one frame before the title, then off until the opening finishes.
            if (playOpening) BeginFormationBattleOpening();
            SyncActors();
            if (!playOpening) SetFormationView(true);
            UpdateFormationBackgroundMusic();
            if (!FormationBossOpeningActive && !HasDedicatedBossMusic())
                PlayFormationUiSound(FormationUiSound.BattleStart);
            return true;
        }
        public void Retry()
        {if(!Ready)return;if(Session.Run!=null){notice="完整挑战的战斗结果已结算，请继续下一节点。";return;}CancelFormationBattleOpening();Session.SavePositions(Model);Session.Retry();lastSoundAt=-10;SetMarketVisible(false);SelectFirstLineup();notice="同一防线已恢复；已购买角色与站位保留，重试不重复领取奖励。";SyncActors();SetFormationView(false);}
        public void NextRound()
        {
            if(Session?.Run!=null){ContinueCampaign();return;}
            if(!Ready||Model.Phase!=FormationPhase.Won)return;
            Session.SavePositions(Model);var reward=Session.SettleWin(Model.Round);
            if(Model.Round<5)Session.AdvanceRound();
            lastSoundAt=-10;SetMarketVisible(false);SelectFirstLineup();
            notice=reward!=null?$"通关奖励 +{reward.Total}金币、+{reward.Experience}经验；军团与站位已保留。":"本关奖励已领取，军团与站位保留。";SyncActors();
            SetFormationView(false);
        }
        public void ResetDemo()
        {
            if (Campaign?.IsTutorial == true) { BeginFirstBattleTutorial(); return; }
            if (Campaign?.IsMapTrial == true)
            {
                SelectMapPractice(Campaign.CurrentBoard);
                return;
            }
            if (Campaign?.GuardTrialArt != null || Campaign?.IsBossTrial == true || Campaign?.SynergyTrial != null)
            {
                if (openingGroundBall != null) return;
                Model = Session.PreparePracticeBattle(Campaign.NodeIndex);
                ResetFormationPreparation(Campaign.GuardTrialArt != null ? GuardTrialHint : Campaign.SynergyTrial?.Hint ?? BossTrialHint);
                return;
            }
            if(Campaign?.IsPractice==true){SelectPracticeBattle(Campaign.NodeIndex);return;}
            if (Campaign?.RankedDifficulty == true)
                LaunchFormationDifficulty(Campaign.Difficulty);
            else StartNewFormationChallenge(Campaign!=null);
        }

        void StartNewFormationChallenge(bool fullCampaign)
        {
            seed=fullCampaign&&!FormationCampaignEvidence.Requested ? Guid.NewGuid().GetHashCode() : unchecked(seed+1);
            SetNewFormationSession(FormationShopSession.StartNew(seed, fullCampaign: fullCampaign), fullCampaign);
        }

        void SetNewFormationSession(FormationShopSession session, bool fullCampaign)
        {
            CaptureFormationDiscoveryBeforeLeavingPreparation();
            Session = session;
            seed = session.Seed;
            if (!Ready) return;
            Model=new FormationBattleModel(seed,SelectFormationTerrain(Session.Run));
            Session.ApplyTo(Model);
            if(!fullCampaign){Model.LimitSeconds=roundSeconds;Model.ReviveSeconds=reviveSeconds;}
            ResetFormationPreparation(fullCampaign?Campaign.LastSummary:"新挑战：无限测试金币，有限牌库与三人军团。");
            BeginFormationBoardUnfold();
        }

        internal void SelectPracticeBattle(int node)
        {
            if (Campaign?.IsDifficultyTrial == true)
            {
                var next=Session.PreparePracticeBattleOnMap(node, SelectFormationTerrain);
                if(next==null)return;
                Model=next;
            }
            else
            {
                Session=FormationShopSession.StartPractice(seed,node);
                Model=new FormationBattleModel(seed,SelectFormationTerrain(Session.Run));
                Session.ApplyTo(Model);
            }
            ResetFormationPreparation("难度试玩 · 招募、刷新和经验免费");
        }

        internal void SelectMapPractice(FormationBattleMaps.Board board)
        {
            if (!Ready || maps == null) return;
            if (Campaign?.IsMapTrial == true)
            {
                Campaign.SetMapPracticeBoard(board);
                Model = Session.PreparePracticeBattleOnMap(Campaign.NodeIndex, SelectFormationTerrain);
            }
            else
            {
                Session = FormationShopSession.StartMapPractice(seed, board);
                Model = new FormationBattleModel(seed, SelectFormationTerrain(Session.Run));
                Session.ApplyTo(Model);
            }
            ResetFormationPreparation("地图试玩 · " + FormationBattleMaps.DisplayName(board));
        }

        internal void SelectSynergyTrial(string traitId)
        {
            var trial = FormationSynergyTrial.Find(traitId);
            if (!Ready || trial == null) return;
            Session = FormationShopSession.StartSynergyTrial(seed, trial);
            Model = new FormationBattleModel(seed, SelectFormationTerrain(Session.Run));
            Session.ApplyTo(Model);
            ResetFormationPreparation(trial.Hint);
        }

        const string BossTrialHint = "预设阵容已上阵，可直接开战或先调整站位。";
        const string GuardTrialHint = "预设阵容已上阵，可开战观察所选守军的攻击和技能。";

        internal void SelectGuardTrial(string artId)
        {
            if (!Ready || FormationCampaignRules.DefenderByArtId(artId) == null) return;
            Session = FormationShopSession.StartGuardTrial(seed, artId);
            Model = new FormationBattleModel(seed, SelectFormationTerrain(Session.Run));
            Session.ApplyTo(Model);
            ResetFormationPreparation(GuardTrialHint);
        }

        internal void SelectPramanixBossTrial()
        {
            if (Ready) OpenBossTrial(FormationShopSession.StartPramanixBossTrial(seed));
        }

        internal void SelectSupernovaBossTrial()
        {
            if (Ready) OpenBossTrial(FormationShopSession.StartSupernovaBossTrial(seed));
        }

        internal void SelectMakotoBossTrial()
        {
            if (Ready) OpenBossTrial(FormationShopSession.StartMakotoBossTrial(seed));
        }

        void OpenBossTrial(FormationShopSession session)
        {
            Session = session;
            Model = new FormationBattleModel(seed, SelectFormationTerrain(Session.Run));
            Session.ApplyTo(Model);
            ResetFormationPreparation(BossTrialHint);
        }

        void ResetFormationPreparation(string message)
        {
            CancelFormationBattleOpening();
            WarmFormationBossOpening();
            EndFormationBoardUnfold();
            CloseFormationMenu();CloseCampaignPanels();CloseFormationTraitDetails();
            ResetFormationDecisionPresentation();
            finalRewardClaimed=false;selectedPiece=0;formationInspectedTag=null;lastSoundAt=-10;
            campaignResultSettled=false;campaignSeaPainting=false;
            campaignRunSummaryWasOpen=false;activeFinishedMatchRecord=null;activeRecordedCampaignRun=null;
            SetMarketVisible(false);approvedShop?.ResetShopPresentation();approvedShop?.SyncShopBenchModels();
            SelectFirstLineup();notice=message;SyncActors();
            SetFormationView(false);
        }
        internal void SyncActors()
        {
            if(!Ready)return;
            SyncFormationCombatPostProcess();
            if(PvpModeActive){SyncPvpActors();return;}
            CollectFormationContactReactions();
            var current=new HashSet<int>();
            foreach(var unit in Model.Units){if(!unit.Enabled)continue;current.Add(unit.Id);Present(unit,false);}
            foreach(var defender in Model.Defenders){current.Add(defender.Id);Present(defender,true);}
            foreach(var summon in Model.Summons){current.Add(summon.Id);Present(summon,false);}
            PresentFormationNativeEffects();
            foreach(var id in bodies.Keys.Where(id=>!current.Contains(id)).ToArray()){Destroy(bodies[id].gameObject);bodies.Remove(id);formationLabelHeights.Remove(id);formationPulsingBodies.Remove(id);}
        }
        void Present(FormationActor actor,bool defender)
        {
            PresentFormationActor(actor,defender);
            if (!bodies.TryGetValue(actor.Id, out var body)) return;
            bool frozen = actor is FormationDefender guard ? Model.SnowBossTransitionActive(guard)
                : actor is FormationFighter fighter && Model.SnowBossFreezeRemaining(fighter) > 0;
            ApplyFormationContactReaction(actor, body, frozen);
        }
        void OnRenderObject()
        {
            if(!Ready||FormationStartOverlayVisible||FormationBoardUnfoldActive||Camera.current!=battleCamera)return;
            DrawDeploymentGrid();
            DrawCampaignSeaCells();
            DrawCommanderWorldEffects();
            DrawFormationContactFeedback();
        }
        void OnDestroy()
        {
            DisposePvpArenaPresentation();
            pvpSession?.Dispose();
            DisposeBossOpening();
            DisposePopulationOverlay();
            CaptureFormationDiscoveryBeforeLeavingPreparation();
            ReleaseCompendiumArtwork();
            EndFormationBoardUnfold();
            DisposeGroundRewards();
            DisposeFormationNativeEffects();
            approvedShop?.Dispose();if(formationCoin!=null)Destroy(formationCoin);if(formationStar!=null)Destroy(formationStar);
            if (formationOwnedFinish != null) Destroy(formationOwnedFinish);
            if (formationUpgradeGlow != null) Destroy(formationUpgradeGlow);
            if (formationUpgradeSweep != null) Destroy(formationUpgradeSweep);
            ArtMemoryCache.Pin(Array.Empty<string>());
            if(actorMaterial!=null)Destroy(actorMaterial);if(lineMaterial!=null)Destroy(lineMaterial);
        }
    }
}
