using System;
using System.IO;
using System.Linq;
using UnityEngine;
namespace YesterdayConvoy
{
    public sealed partial class FormationBattleController
    {
        bool marketVisible,shopOddsVisible,finalRewardClaimed,formationMenuOpen;
        int shopDragInstance,selectedPiece,shopInputBlockedFrame=-1;
        int pressedFormationOffer = -1;
        int overflowPage;
        Vector2 formationShopPointer;
        Texture2D formationCoin,formationStar;
        Texture2D formationOwnedFinish, formationUpgradeGlow, formationUpgradeSweep;
        ApprovedShopPresentation approvedShop;
        public ApprovedShopPresentation ShopPresentation=>approvedShop;
        public bool MarketVisible=>marketVisible;
        public float ShopPanelVisibility=>approvedShop?.ShopPanelVisibility??(marketVisible?1:0);
        public bool ShopPanelTransitioning=>approvedShop?.ShopPanelTransitioning??false;
        public int ShopArrivalCount=>approvedShop?.ShopArrivalCount??0;
        public RenderTexture ShopModelTarget=>approvedShop?.ModelTarget;
        public Camera ShopModelCamera=>approvedShop?.ModelCamera;
        public SpriteRenderer ShopBenchModel(int instance)=>approvedShop?.ShopBenchModel(instance);
        public SpriteRenderer ShopEntranceModel(int instance)=>approvedShop?.ShopEntranceModel(instance);
        // Internal population seats remain in the model; deployed units have no second screen row.
        public static Rect FormationLineupRect(int index)=>Rect.zero;
        public static Rect FormationBenchRect => new Rect(115, 627, 1050, 86);
        public static Rect FormationReserveRect(int index) => new Rect(120 + 104.3f * index, 643, 102, 69);
        const int OverflowColumns = 4, OverflowPageSize = 8;
        int OverflowCount => Session?.Seats.OverflowCount ?? 0;
        int OverflowPages => Mathf.Max(1, (OverflowCount + OverflowPageSize - 1) / OverflowPageSize);
        int OverflowFirst => ShopSeatLayout.ReserveCapacity + Mathf.Min(overflowPage, OverflowPages - 1) * OverflowPageSize;
        int VisibleOverflowCount => Mathf.Clamp(ShopSeatLayout.ReserveCapacity + OverflowCount - OverflowFirst, 0, OverflowPageSize);
        Rect FormationOverflowPanel => OverflowCount == 0 ? Rect.zero : OverflowPanelRect(VisibleOverflowCount);
        static Rect OverflowPanelRect(int count)
        {
            var bench = FormationBenchRect;
            float height = 22 + 63 * ((count + OverflowColumns - 1) / OverflowColumns);
            return new Rect(bench.xMax - 284, bench.yMin - height, 264, height);
        }

        Rect FormationOverflowRect(int index)
        {
            int display = index - OverflowFirst;
            if (display < 0 || display >= OverflowPageSize) return Rect.zero;
            int predictedCount = Mathf.Max(VisibleOverflowCount, display + 1);
            var panel = OverflowPanelRect(predictedCount);
            int row = display / OverflowColumns;
            return new Rect(panel.x + 4 + 65 * (display % OverflowColumns), panel.yMax - 63 * (row + 1), 62, 60);
        }
        Rect FormationReserveOrOverflowRect(int index) => index < ShopSeatLayout.ReserveCapacity
            ? FormationReserveRect(index) : FormationOverflowRect(index);
        const float MarketHeaderHeight = 34, MarketCardTopPad = 8, MarketCardHeight = 120, MarketBottomPad = 10, MarketInset = 12;
        public static Rect FormationMarketRect => new Rect(188, 77, 1012, MarketHeaderHeight + MarketCardTopPad + MarketCardHeight + MarketBottomPad);
        public static Rect FormationOfferRect(int index)
        {
            var market = FormationMarketRect;
            return new Rect(market.x + MarketInset + 172 * index, market.y + MarketHeaderHeight + MarketCardTopPad, 164, MarketCardHeight);
        }
        static Rect FormationRefreshRect
        {
            get
            {
                var market = FormationMarketRect;
                return new Rect(market.xMax - 140, market.y + MarketHeaderHeight + MarketCardTopPad, 128, 70);
            }
        }
        public static Rect FormationExperienceRect => new Rect(8, 627, 104, 86);
        public static Rect FormationCoinRect => new Rect(1168, 646, 104, 67);
        public static Rect FormationInterestRect => new Rect(1168, 627, 104, 19);
        public static Rect FormationStartRect => new Rect(1150, 567, 122, 48);
        public int FormationDisplayedInterest=>Shop==null||Campaign?.CurrentNode.Kind=="补给"?0:
            Math.Min(Shop.FormationEconomy?Shop.InterestCap:5,Shop.Gold/(Shop.FormationEconomy?Shop.InterestDivisor:10));
        static Rect FormationOddsRect=>ApprovedShopPresentation.OddsPanelRect;
        static Rect FormationSellLeft=>ApprovedUi.SellLeft;
        static Rect FormationSellRight=>ApprovedUi.SellRight;
        bool CanTrade=>Ready&&Session!=null&&Session.CanShop&&Model.Phase==FormationPhase.Preparation;
        public Rect FormationPieceRect(int instance)
        {
            var seat=Session?.Seats.For(instance);
            if(!seat.HasValue)return Rect.zero;
            if(!seat.Value.Lineup)return FormationReserveOrOverflowRect(seat.Value.Index);
            var unit=Model?.Units.FirstOrDefault(u=>u.Instance==instance);
            return unit==null||!FormationActorVisibleInView(unit)?Rect.zero:FormationActorScreenRect(unit);
        }
        public Rect ShopPieceRect(int index)
        {
            if(CombatViewActive||Shop==null||index<0||index>=Shop.Bench.Count)return Rect.zero;
            var seat=Session.Seats.For(Shop.Bench[index].Instance);
            return seat.HasValue&&!seat.Value.Lineup&&seat.Value.Index<ShopSeatLayout.ReserveCapacity?
                FormationReserveRect(seat.Value.Index):Rect.zero;
        }
        Rect FormationFlowPieceRect(int index)
        {
            if(Shop==null||index<0||index>=Shop.Bench.Count)return Rect.zero;
            return FormationRecruitmentTargetRect(Shop.Bench[index].Instance);
        }
        public Rect FormationRecruitmentTargetRect(int instance)
        {
            if(CombatViewActive)return Rect.zero;
            var seat=Session?.Seats.For(instance);
            if(!seat.HasValue)return Rect.zero;
            if(!seat.Value.Lineup)return FormationReserveOrOverflowRect(seat.Value.Index);
            var unit=Model?.Units.FirstOrDefault(u=>u.Instance==instance);
            if(unit==null||!FormationActorVisibleInView(unit))return Rect.zero;
            var foot=CellScreen(unit.SpawnCenter);
            return BattleRect.Contains(foot) ? new Rect(foot.x-46,foot.y-55,92,68) : Rect.zero;
        }
        void EnsureOriginalShop()
        {
            if(approvedShop!=null)return;
            formationCoin=new Texture2D(2,2,TextureFormat.RGBA32,false);
            formationCoin.LoadImage(File.ReadAllBytes(ArtSourcePaths.Resolve("ShopTrial/originium.png")));
            formationStar=ApprovedShopPresentation.CreateShopStar();
            CreateFormationShopCardTextures();
            EnsureFormationShopRedesignTextures();
            approvedShop=new ApprovedShopPresentation(new ApprovedShopPresentation.Host
            {
                Parent=transform,Shop=()=>Shop,Font=()=>ApprovedUi.Font(null),Preparing=()=>CanTrade,
                Loading=()=>!Ready,Visible=()=>marketVisible,StoreVisible=v=>marketVisible=v,SetVisible=SetMarketVisible,CanCollapse=()=>true,ReserveOnly=()=>true,
                MarketRect=()=>FormationMarketRect,OfferRect=FormationOfferRect,FlowPieceRect=FormationFlowPieceRect,
                ReserveDeck=()=>FormationBenchRect,ReserveSlot=FormationReserveRect,ReserveFee=FormationFeeColor,
                ReserveOverflow=()=>GroundRewardOverflowWarning,
                ReserveSelection=instance=>selectedPiece==instance,
                OddsVisible=()=>shopOddsVisible,StoreOdds=v=>shopOddsVisible=v,
                Dragging=()=>pointerHeld&&Vector2.Distance(formationShopPointer,pointerStart)>6&&!DragPreviewVisible,
                DragInstance=()=>shopDragInstance,LineupSeatCount=()=>Mathf.Max(10,Shop.PopulationCap),Pointer=()=>formationShopPointer,PieceRect=ShopPieceRect,
                InLineup=instance=>Session.Seats.InLineup(instance),Portrait=id=>FormationUnitArt.For(id)?.Portrait,
                IdleFrame=FormationShopIdleFrame,ModelHeight=id=>FormationUnitArt.For(id)?.Height??1,
                Tags=id=>Campaign==null?CampaignBalance.Tags(id):FormationCampaignRules.Find(id)?.Factions.Concat(FormationCampaignRules.Find(id).Styles).ToArray()??Array.Empty<string>(),
                Coin=()=>formationCoin,Star=()=>formationStar,Purchase=(index,origin)=>BuyOfferAt(index,origin),
                Refresh=()=>RefreshMarket(),BuyXP=()=>BuyExperience(),ToggleLock=()=>Session.SetLocked(!Shop.Locked),
                OpenOdds=OpenFormationOdds,
                CloseOverlays=()=>{shopOddsVisible=false;CancelFormationDrag();},DrawDropTarget=DrawFormationDropTarget,
                LineupHint="自由拖放位置 · 重叠交换 · 站位跨关保留"
            });
            approvedShop.ResetShopPresentation();approvedShop.EnsureShopAura();approvedShop.SyncShopBenchModels();
        }
        public void SetMarketVisible(bool visible)
        {
            bool wasVisible = marketVisible;
            visible=visible&&Model!=null&&Model.Phase==FormationPhase.Preparation&&Campaign?.OpeningRewardsPending!=true;
            if(visible)
            {
                CloseFormationTraitDetails();
                CloseFormationInspection();
                CloseFormationRouteDetails();
                CloseFormationEquipmentDetails();
                CancelFormationEquipmentInteraction();
                rewardHistoryOpen=false;
            }
            if(approvedShop==null)marketVisible=visible;else approvedShop.AnimateShopVisibility(visible);
            if (visible != wasVisible && Ready && !FormationStartOverlayVisible && Model?.Phase == FormationPhase.Preparation)
                PlayFormationUiSound(visible ? FormationUiSound.DrawerOpen : FormationUiSound.DrawerClose);
            shopOddsVisible=false;CancelFormationDrag();
        }
        public void ToggleFormationMarket()=>SetMarketVisible(!MarketVisible);
        ShopTrialModel.Result ShopAction(Func<ShopTrialModel.Result> action,bool arrival=false,Vector2 origin=default)
        {
            if(!CanTrade)return new ShopTrialModel.Result{Message="仅战前整备时可以交易。"};
            EnsureOriginalShop();Session.SavePositions(Model);
            var snapshot=arrival?approvedShop.CaptureShopFlowSnapshot():null;
            var result=action();notice=result.Message;
            if(result.Success)
            {
                if(Campaign!=null&&Campaign.ConsumeTalulahFinalNotice(out string talulahSummary))
                {
                    notice=talulahSummary;
                    PlayFormationUiSound(FormationUiSound.StarUp3);
                }
                Session.ApplyTo(Model);
                if(result.Instance>0&&Shop.Bench.Any(piece=>piece.Instance==result.Instance))selectedPiece=result.Instance;
                SelectFirstLineup();SyncActors();approvedShop.SyncShopBenchModels();
                if(arrival){approvedShop.BeginShopArrival(result);approvedShop.BeginShopFlow(snapshot,result,origin);}
            }
            return result;
        }
        ShopTrialModel.Result BuyOfferAt(int index,Vector2 origin)
        {
            var result = ShopAction(()=>Session.Purchase(index),true,origin);
            if (result.Success)
            {
                PlayFormationUiSound(FormationUiSound.ShopBuy);
                if (result.FinalStar >= 3) PlayFormationUiSound(FormationUiSound.StarUp3);
                else if (result.FinalStar == 2) PlayFormationUiSound(FormationUiSound.StarUp2);
            }
            else PlayFormationUiSound(FormationUiSound.Reject);
            return result;
        }
        public ShopTrialModel.Result BuyOffer(int index)=>BuyOfferAt(index,FormationOfferRect(index).center);
        public ShopTrialModel.Result RefreshMarket()
        {
            var previousOffers = Shop != null ? CaptureVisibleOfferSnapshotsForRefresh() : null;
            bool usedFreeCoupon = Shop != null && !Shop.UnlimitedGold && Shop.FreeRefreshes > 0;
            int paidPrice = Shop != null && !Shop.UnlimitedGold && !usedFreeCoupon ? Shop.RefreshPrice : 0;
            var result = ShopAction(()=>Session.Refresh());
            if (result.Success)
                BeginFormationShopRefreshAnimation(previousOffers, usedFreeCoupon, paidPrice);
            PlayFormationUiSound(result.Success ? FormationUiSound.ShopRefresh : FormationUiSound.Reject);
            return result;
        }
        public ShopTrialModel.Result BuyExperience() => ShopAction(() =>
        {
            var before = new ExperienceReadout(Shop);
            float drawnProgress = FormationExperienceProgress(before, ExperienceLevelAge, ExperiencePurchaseAge);
            var result = Session.BuyExperience();
            if (result.Success) BeginFormationExperienceFeedback(before, drawnProgress);
            else PlayFormationUiSound(FormationUiSound.Reject);
            return result;
        });
        public ShopTrialModel.Result SellPiece(int instance)
        {
            var result = ShopAction(()=>Session.Sell(instance));
            if (result.Success) PlayFormationUiSound(FormationUiSound.ShopSell);
            return result;
        }
        public ShopTrialModel.Result MovePiece(int instance,bool lineup,int seat)
        {
            var result = ShopAction(()=>Session.Move(instance,lineup,seat));
            if (result.Success && !lineup) PlayFormationUiSound(FormationUiSound.BoardBench);
            return result;
        }
        bool FormationShopBlocksPoint(Vector2 point)=>CampaignInteractionBlocked||shopOddsVisible||formationMenuOpen||
            FormationTraitBlocksPoint(point)||FormationSupplyBlocksPoint(point)||FormationInspectionBlocksPoint(point)||
            OperationsBlocksPoint(point)||FormationOverflowPanel.Contains(point)||!BoardInputRect.Contains(point)||
            Campaign!=null&&point.y<FormationMarketRect.yMin||
            (marketVisible||ShopPanelTransitioning)&&FormationMarketRect.Contains(point)||
            Campaign==null&&formationInspectedTag!=null&&new Rect(200,244,380,112).Contains(point);
        void CancelFormationDrag(){pointerHeld=false;shopDragInstance=0;pressedFormationOffer=-1;ClearDeploymentPreview();}
        void SelectFirstLineup()
        {
            if(Model==null)return;
            var selected=Model.Units.FirstOrDefault(u=>u.Instance==selectedPiece);
            if(selected==null&&selectedPiece>0&&Shop.Bench.Any(p=>p.Instance==selectedPiece)){SelectedSlot=-1;return;}
            selected=selected??Model.Units.FirstOrDefault();SelectedSlot=selected?.Slot??-1;selectedPiece=selected?.Instance??0;
        }
        void SelectShopPiece(int instance){selectedPiece=instance;SelectedSlot=Model.Units.FindIndex(u=>u.Instance==instance);}
        bool FindFormationReserveSeat(Vector2 point,out int seat)
        {
            if(FormationBenchRect.Contains(point))
            {
                seat = Mathf.Clamp(Mathf.FloorToInt((point.x - FormationBenchRect.x) / 104.3f),
                    0, ShopSeatLayout.ReserveCapacity - 1);
                return true;
            }
            seat=-1;return false;
        }
        int FormationOverflowSeatAt(Vector2 point)
        {
            if (FormationOverflowPanel.Contains(point))
                for (int index = OverflowFirst; index < OverflowFirst + VisibleOverflowCount; index++)
                    if (FormationOverflowRect(index).Contains(point)) return index;
            return -1;
        }
        bool FormationShopPointerDown(Vector2 point)
        {
            if(shopOddsVisible){shopInputBlockedFrame=Time.frameCount;if(!FormationOddsRect.Contains(point))shopOddsVisible=false;CancelFormationDrag();return true;}
            if ((marketVisible || ShopPanelTransitioning) && FormationMarketRect.Contains(point))
            {
                CancelFormationDrag();
                if (marketVisible && !ShopPanelTransitioning && CanTrade)
                    for (int slot = 0; slot < Shop.Offers.Count; slot++)
                        if (Shop.Offers[slot] != null && FormationOfferRect(slot).Contains(point))
                        {
                            pressedFormationOffer = slot;
                            break;
                        }
                return true;
            }
            if(!FindFormationReserveSeat(point,out int seat))
            {
                if (!FormationOverflowPanel.Contains(point)) return false;
                seat = FormationOverflowSeatAt(point);
            }
            int instance=Session.Seats.At(false,seat);
            if(instance>0){SelectShopPiece(instance);shopDragInstance=instance;PrepareDeploymentGrab(instance);PlayFormationUiSound(FormationUiSound.BoardPickup);}else CancelFormationDrag();
            return true;
        }
        bool FormationShopPointerUp(Vector2 point)
        {
            if(shopDragInstance<=0)return FormationShopBlocksPoint(point);
            if(FormationSellLeft.Contains(point)||FormationSellRight.Contains(point)){SellPiece(shopDragInstance);return true;}
            if(FindFormationReserveSeat(point,out int seat)){MovePiece(shopDragInstance,false,seat);return true;}
            return FormationShopBlocksPoint(point);
        }
        void ReleaseFormationOffer(Vector2 point)
        {
            int slot = pressedFormationOffer;
            pressedFormationOffer = -1;
            if (!marketVisible || ShopPanelTransitioning || shopOddsVisible || !CanTrade ||
                !FormationOfferRect(slot).Contains(point) || Vector2.Distance(point, pointerStart) > 6) return;
            var preview = Shop.PreviewPurchase(slot);
            if (!preview.Success) { notice = preview.Message; PlayFormationUiSound(FormationUiSound.Reject); }
            else if (Shop.CanAfford(preview.Value)) BuyOffer(slot);
            else PlayFormationUiSound(FormationUiSound.Reject);
        }
        void PlaceFormationPiece(int instance,Vector2Int cell)
        {
            var result = ShopAction(()=>Session.TryDeploy(instance,cell));
            PlayFormationUiSound(result.Success ? FormationUiSound.BoardDeploy : FormationUiSound.Reject);
        }
        void DrawFormationPortrait(Rect rect,string id)=>ApprovedShopPresentation.DrawTestPortrait(rect,FormationUnitArt.For(id)?.Portrait);
        void OpenFormationOdds()
        {
            CancelFormationDrag();
            shopOddsVisible = true;
        }

        void DrawFormationMarket()
        {
            if (!marketVisible && !ShopPanelTransitioning) return;
            EnsureFormationShopRedesignTextures();
            var panel = FormationMarketRect;
            float offset = -(1 - ShopPanelVisibility) * panel.height;
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && marketVisible && !ShopPanelTransitioning;
            GUI.BeginGroup(panel);
            try
            {
                var panelBody = new Rect(0, offset, panel.width, panel.height);
                DrawTintedTexture(panelBody, shopPanelBezelTexture, Color.white);
                DrawTintedTexture(new Rect(8, offset + 38, 860, MarketCardHeight + 8), shopDeckWellTexture, Color.white);
                DrawFormationShopHeaderBar(new Rect(0, offset, panel.width, MarketHeaderHeight));

                if (Event.current.type == EventType.Repaint)
                {
                    for (int slot = 0; slot < 5; slot++)
                    {
                        var card = FormationOfferRect(slot);
                        card.position -= panel.position;
                        card.y += offset;
                        if (GUI.enabled) SeeFormationDiscoveryCharacter(Shop.Offers[slot]);
                        DrawFormationAnimatedOfferSlot(slot, card);
                    }

                    if (Shop.Locked)
                    {
                        var lockOutline = new Rect(9, offset + MarketHeaderHeight + MarketCardTopPad - 3, 858, MarketCardHeight + 6);
                        ApprovedUi.Border(lockOutline, new Color(0.48f, 0.77f, 1f, 0.65f), 1.6f);
                    }

                    DrawFormationShopRefreshOverlays(offset);
                }

                DrawFormationShopActionConsole(panel, offset);
            }
            finally
            {
                GUI.EndGroup();
                GUI.enabled = enabled;
            }
        }

        void DrawFormationRecruitmentOdds(Rect bounds)
        {
            TrackFormationUiHover("odds-bar", bounds, GUI.enabled);
            bool hovered = GUI.enabled && bounds.Contains(Event.current.mousePosition);
            Fill(bounds, hovered ? FormationPreparationPalette.ScoutFace : FormationPrint.Blue);
            FormationPrint.RuleLine(bounds.x, bounds.y, bounds.width);
            EconomyLabel(new Rect(bounds.x + 10, bounds.y, 130, bounds.height), $"{Shop.Level}级招募概率", 12,
                FormationPreparationPalette.PaperLight, true);
            float step = (bounds.width - 240) / 5;
            var probabilities = ShopProbabilityUi.FirstDraw(Shop, Shop.Level);
            for (int i = 0; i < probabilities.Length; i++)
            {
                Color shade = probabilities[i] > 0 ? FormationPreparationPalette.PaperLight : new Color32(206,209,205,255);
                var column = new Rect(bounds.x + 130 + step * i, bounds.y, step, bounds.height);
                EconomyLabel(column, $"{i + 1}费   {probabilities[i]:0.#}%", 12, shade, true, TextAnchor.MiddleCenter);
            }
            EconomyLabel(new Rect(bounds.xMax - 94, bounds.y, 83, bounds.height), "详情 ›", 12,
                FormationPreparationPalette.PaperLight, true, TextAnchor.MiddleRight);
            if (TraitHit(bounds, "查看各等级招募概率及当前库存影响"))
            {
                PlayFormationUiSound(FormationUiSound.Click);
                OpenFormationOdds();
            }
        }

        void DrawFormationOffer(int slot, Rect card)
        {
            string id = Shop.Offers[slot];
            if (id == null)
            {
                Fill(card, FormationPreparationPalette.PaperInset);
                ApprovedUi.Border(card, FormationPrint.Rule);
                EconomyLabel(card, "空缺", 12, FormationPrint.Muted, false, TextAnchor.MiddleCenter);
                return;
            }

            var role = Shop.Definition(id);
            var preview = Shop.PreviewPurchase(slot);
            bool affordable = Shop.CanAfford(Shop.Price(id));
            bool canBuy = CanTrade && affordable && preview.Success;
            TrackFormationUiHover("shop-offer-" + slot, card, GUI.enabled && canBuy);
            bool hovered = GUI.enabled && canBuy && card.Contains(Event.current.mousePosition);
            int upgrade = canBuy ? Shop.PreviewOfferUpgrade(id) : 0;
            approvedShop.DrawLoopCostBackground(card, role.Cost);
            if (Shop.Bench.Any(piece => piece.Id == id))
            {
                var finish = new Rect(card.x + 1, card.y + 1, card.width - 2, 72);
                GUI.DrawTextureWithTexCoords(finish, formationOwnedFinish,
                    new Rect(0, 0, finish.width / 14, finish.height * 1.2f / 14));
            }
            DrawFormationPortrait(new Rect(card.x + card.width * .34f, card.y + 5, card.width * .64f, 108), id);
            Fill(new Rect(card.x, card.y + 73, card.width, card.height - 73), FormationPrint.Blue);
            FormationPrint.RuleLine(card.x, card.y + 73, card.width);
            bool unavailable = !affordable || !preview.Success;
            if (unavailable)
                Fill(card, new Color(.16f, .16f, .16f, .60f));
            bool pressed = hovered && pressedFormationOffer == slot;
            if (hovered && upgrade == 0) ApprovedUi.Border(card, EconomyIce, pressed ? 2 : 1);
            DrawFormationCoin(new Rect(card.x + 11, card.y + 12, 13, 13));
            var price = Shop.Price(id).ToString();
            var priceRect = new Rect(card.x + 29, card.y + 5, 36, 26);
            EconomyLabel(new Rect(priceRect.x + 1, priceRect.y + 1, priceRect.width, priceRect.height),
                price, 23, unavailable ? FormationPrint.Ink : FormationPreparationPalette.PaperLight, true);
            EconomyLabel(priceRect, price, 23, unavailable ? FormationPreparationPalette.PaperLight : FormationPreparationPalette.CardPriceInk, true);

            var status = new Rect(card.xMax - 65, card.y + 6, 59, 17);
            if (unavailable)
            {
                Fill(status, EconomyPanel);
                EconomyLabel(status, !preview.Success ? "备战已满" : "金币不足", 10, EconomyMuted, true, TextAnchor.MiddleCenter);
            }

            FormationPrint.Text(new Rect(card.x + 10, card.y + 74, card.width - 20, 22), role.Name,
                role.Name.Length > 9 ? 12 : 15, FormationPreparationPalette.PaperLight, true);

            var definition = FormationCampaignRules.Find(id);
            string tags = definition == null ? "" : string.Join(" / ", definition.Factions.Concat(definition.Styles).OrderByDescending(FormationEconomyV09.IsTrait).Take(3));
            EconomyLabel(new Rect(card.x + 10, card.yMax - 24, card.width - 20, 19), tags,
                tags.Length > 9 ? 9 : 10, FormationPreparationPalette.PaperInset);
            DrawFormationGuideShopMark(card, id);
            if (upgrade > 0) DrawFormationOfferUpgrade(card, upgrade, pressed);
        }

        const int ShopCardTextureSize = 64;

        void CreateFormationShopCardTextures()
        {
            formationOwnedFinish = CreateFormationShopCardTexture("Recruitment card pressed metal", TextureWrapMode.Repeat, (x, y) =>
            {
                int groove = (x - y + ShopCardTextureSize) % ShopCardTextureSize;
                // Neutral highlights and shadows keep the underlying fee hue.
                if (groove < 6) return new Color32(0, 0, 0, 27);
                if (groove < 15) return new Color32(255, 255, 255, 29);
                if (groove < 35) return new Color32(255, 255, 255, 10);
                return new Color32(0, 0, 0, 6);
            });
            formationUpgradeGlow = CreateFormationShopCardTexture("Recruitment star glow", TextureWrapMode.Clamp, (x, y) =>
            {
                float dx = (x + .5f) / ShopCardTextureSize * 2 - 1;
                float dy = (y + .5f) / ShopCardTextureSize * 2 - 1;
                float fade = Mathf.Clamp01(1 - dx * dx - dy * dy);
                return new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255 * fade * fade * fade));
            });
            formationUpgradeSweep = CreateFormationShopCardTexture("Recruitment border sweep", TextureWrapMode.Repeat, (x, y) =>
            {
                float distance = Mathf.Abs(Mathf.Repeat((x + y + 1f) / ShopCardTextureSize + .5f, 1) - .5f);
                float light = Mathf.Clamp01(1 - distance * 8);
                return new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255 * light * light));
            });
        }

        static Texture2D CreateFormationShopCardTexture(string name, TextureWrapMode wrap, Func<int, int, Color32> color)
        {
            var texture = new Texture2D(ShopCardTextureSize, ShopCardTextureSize, TextureFormat.RGBA32, false)
            {
                name = name, wrapMode = wrap, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave
            };
            var pixels = new Color32[ShopCardTextureSize * ShopCardTextureSize];
            for (int y = 0; y < ShopCardTextureSize; y++)
                for (int x = 0; x < ShopCardTextureSize; x++)
                    pixels[y * ShopCardTextureSize + x] = color(x, y);
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        void DrawFormationOfferUpgrade(Rect card, int stars, bool pressed)
        {
            float time = Time.unscaledTime;
            float perimeter = 2 * (card.width + card.height);
            float horizontal = card.width / perimeter;
            float vertical = card.height / perimeter;
            float sweep = Mathf.Repeat(time / 1.5f, 1);
            float pulse = .5f + .5f * Mathf.Cos(sweep * 2 * Mathf.PI);
            float stroke = pressed ? 3 : 2;
            ApprovedUi.Border(card, Color.Lerp(new Color32(154, 109, 47, 255),
                new Color32(241, 200, 115, 255), .38f + .32f * pulse), stroke);

            Color previous = GUI.color;
            GUI.color = new Color(1, .93f, .69f, .92f);
            GUI.DrawTextureWithTexCoords(new Rect(card.x, card.y, card.width, stroke),
                formationUpgradeSweep, new Rect(-sweep, 0, horizontal, 0));
            GUI.DrawTextureWithTexCoords(new Rect(card.xMax - stroke, card.y, stroke, card.height),
                formationUpgradeSweep, new Rect(0, sweep - horizontal - vertical, 0, vertical));
            GUI.DrawTextureWithTexCoords(new Rect(card.x, card.yMax - stroke, card.width, stroke),
                formationUpgradeSweep, new Rect(sweep - 2 * horizontal - vertical, 0, horizontal, 0));
            GUI.DrawTextureWithTexCoords(new Rect(card.x, card.y, stroke, card.height),
                formationUpgradeSweep, new Rect(0, 2 * horizontal + vertical - sweep, 0, vertical));

            const float spacing = 22;
            float floatPhase = time * 2 * Mathf.PI / 2.16f;
            float centerY = card.y + 14.5f - 5.5f * Mathf.Cos(floatPhase);
            float glow = .5f + .5f * Mathf.Cos(floatPhase - .35f);
            float startX = card.center.x - (stars - 1) * spacing / 2;
            for (int i = 0; i < stars; i++)
            {
                float x = startX + i * spacing;
                GUI.color = new Color(1, .62f, .19f, .48f + .36f * glow);
                GUI.DrawTexture(new Rect(x - 22, centerY - 22, 44, 44), formationUpgradeGlow);
            }
            for (int i = 0; i < stars; i++)
            {
                float x = startX + i * spacing;
                GUI.color = new Color32(133, 96, 49, 255);
                GUI.DrawTexture(new Rect(x - 12, centerY - 11, 24, 24), formationStar);
                GUI.color = new Color32(255, 211, 119, 255);
                GUI.DrawTexture(new Rect(x - 11, centerY - 11, 22, 22), formationStar);
                GUI.color = Color.Lerp(new Color32(255, 231, 166, 255), new Color32(255, 248, 210, 255), glow);
                GUI.DrawTexture(new Rect(x - 8.5f, centerY - 9, 17, 17), formationStar);
            }
            GUI.color = previous;
        }

        void DrawFormationResources(bool preparing)=>DrawFormationEconomyHud(preparing);
        void DrawFormationOdds()=>approvedShop.DrawShopOdds(formationShopPointer);
        void DrawFormationOverflow()
        {
            overflowPage = Mathf.Min(overflowPage, OverflowPages - 1);
            if (OverflowCount == 0) return;
            var panel = FormationOverflowPanel;
            if (Event.current.type == EventType.Repaint)
            {
                var bezel = FormationHudChrome.NavyConsoleBezel("overflow-bezel", 264, 148, 4f, 12f, 4f, 12f);
                FormationHudChrome.DrawTinted(panel, bezel, Color.white);
                if (GroundRewardOverflowWarning)
                    FormationHudChrome.DrawTinted(panel,
                        FormationHudChrome.ChamferBorder("overflow-warn-border", 264, 148, 4f, 12f, 4f, 12f, 2.4f),
                        FormationHudChrome.CrimsonAccent);
            }
            EconomyLabel(new Rect(panel.x + 8, panel.y + 2, 164, 19),
                $"备战溢出  {OverflowCount}", 11,
                GroundRewardOverflowWarning ? FormationHudChrome.CrimsonAccent : FormationHudChrome.WarmGold, true);
            if (OverflowPages > 1)
            {
                if (EconomyButton(new Rect(panel.xMax - 78, panel.y + 3, 19, 17), "‹", "上一页",
                    new Color32(28, 38, 58, 255), FormationHudChrome.IvoryText))
                    overflowPage = Mathf.Max(0, overflowPage - 1);
                EconomyLabel(new Rect(panel.xMax - 55, panel.y + 2, 30, 19), $"{overflowPage + 1}/{OverflowPages}",
                    10, FormationHudChrome.MutedText, false, TextAnchor.MiddleCenter);
                if (EconomyButton(new Rect(panel.xMax - 23, panel.y + 3, 19, 17), "›", "下一页",
                    new Color32(28, 38, 58, 255), FormationHudChrome.IvoryText))
                    overflowPage = Mathf.Min(OverflowPages - 1, overflowPage + 1);
            }
            var first = OverflowFirst;
            for (int index = first; index < first + VisibleOverflowCount; index++)
            {
                int instance = Session.Seats.At(false, index);
                var piece = Shop.Bench.FirstOrDefault(card => card.Instance == instance);
                if (piece == null) continue;
                var rect = FormationOverflowRect(index);
                var definition = Shop.Definition(piece.Id);
                if (Event.current.type == EventType.Repaint)
                {
                    FormationHudChrome.DrawTinted(rect, FormationHudChrome.BenchOccupiedBackdrop(definition.Cost, 124, 120), Color.white);
                    if (rewardOverflowRecruits.Contains(instance))
                        FormationHudChrome.DrawTinted(rect,
                            FormationHudChrome.ChamferBorder("overflow-slot-border", 124, 120, 4f, 12f, 4f, 12f, 2.4f),
                            FormationHudChrome.TechCyan);
                }
                if (!(pointerHeld && instance == shopDragInstance && DragPreviewVisible))
                    DrawFormationPortrait(new Rect(rect.x + 1, rect.y + 1, rect.width - 2, 46), piece.Id);
                if (selectedPiece == instance && Event.current.type == EventType.Repaint)
                    FormationHudChrome.DrawTinted(rect,
                        FormationHudChrome.ChamferBorder("overflow-slot-border", 124, 120, 4f, 12f, 4f, 12f, 2.4f),
                        FormationHudChrome.WarmGold);
                EconomyLabel(new Rect(rect.x + 3, rect.y + 1, 12, 13), definition.Cost.ToString(), 10, FormationHudChrome.IvoryText, true);
                approvedShop.DrawShopStars(new Rect(rect.xMax - 4 - piece.Star * 8, rect.y + 2, piece.Star * 8, 8),
                    piece.Star, FormationHudChrome.WarmGoldLight);
                Fill(new Rect(rect.x + 1, rect.yMax - 14, rect.width - 2, 13), new Color(0.04f, 0.06f, 0.10f, 0.92f));
                Fill(new Rect(rect.x + 1, rect.yMax - 14, rect.width - 2, 1.2f), FormationFeeColor(definition.Cost));
                EconomyLabel(new Rect(rect.x + 2, rect.yMax - 14, rect.width - 4, 13), definition.Name,
                    definition.Name.Length > 6 ? 8 : 10, FormationHudChrome.IvoryText, false, TextAnchor.MiddleCenter);
            }
        }
        void DrawFormationPreparation()
        {
            var bench = FormationBenchRect;
            if (Event.current.type == EventType.Repaint)
            {
                var bezel = FormationHudChrome.NavyConsoleBezel("bench-dock-bezel", 1050, 86, 4f, 10f, 4f, 10f, goldCorners: false);
                FormationHudChrome.DrawTinted(bench, bezel, Color.white);
            }
            approvedShop.DrawShopBench(approvedShop.LoopText(12,TextAnchor.MiddleCenter));
            if (Model.Phase == FormationPhase.Preparation) DrawFormationOverflow();
            if (Campaign != null && Model.Phase == FormationPhase.Preparation)
            {
                foreach (var piece in Shop.Bench)
                {
                    var slot = Session.Seats.For(piece.Instance);
                    if (!slot.HasValue || slot.Value.Lineup) continue;
                    var reserve = FormationReserveOrOverflowRect(slot.Value.Index);
                    if (reserve.width > 0)
                        DrawEquippedItemStrip(piece.Instance, ReserveEquipmentStrip(reserve, slot.Value.Index));
                }
            }
            if(Model.Phase!=FormationPhase.Preparation||marketVisible||ShopPanelTransitioning||Campaign?.CurrentNode.Kind=="补给")return;
            bool enabled=GUI.enabled;
            var start = FormationStartRect;
            bool overflowBlocked = OverflowCount > 0;
            bool pvpCanCancelReady = PvpModeActive && pvpSession != null && pvpSession.LocalReady &&
                pvpSession.Phase == PvpMatchPhase.WaitingForOpponent && !formationMenuOpen && !shopOddsVisible && !formationExitOpen;
            GUI.enabled = pvpCanCancelReady || (enabled && RosterArtReady && !CampaignInteractionBlocked && openingGroundBall == null && !overflowBlocked);
            TrackFormationUiHover("start-battle", start, GUI.enabled);
            bool hovered = GUI.enabled && start.Contains(Event.current.mousePosition);
            if (Event.current.type == EventType.Repaint)
            {
                var ctaMask = FormationHudChrome.ChamferFill("start-cta-mask", 244, 96, 6f, 20f, 6f, 20f);
                var ctaFace = FormationHudChrome.CtaFace("start-cta-face", 244, 96, 6f, 20f, 6f, 20f);
                var ctaBorder = FormationHudChrome.ChamferBorder("start-cta-border", 244, 96, 6f, 20f, 6f, 20f, 2.5f);
                var lipRect = new Rect(start.x, start.y + 3f, start.width, start.height);
                FormationHudChrome.DrawTinted(lipRect, ctaMask,
                    GUI.enabled ? FormationHudChrome.CrimsonLip : new Color32(28, 32, 42, 255));
                FormationHudChrome.DrawTinted(start, ctaFace, GUI.enabled
                    ? (hovered ? FormationHudChrome.CrimsonHoverTop : FormationHudChrome.CrimsonTop)
                    : new Color32(58, 64, 78, 255));
                FormationHudChrome.DrawTinted(start, ctaBorder, GUI.enabled
                    ? (hovered ? FormationHudChrome.WarmGoldLight : FormationHudChrome.WarmGold)
                    : FormationHudChrome.SlateEdge);
                var iconWell = new Rect(start.x + 8, start.y + 11, 25, 25);
                FormationHudChrome.DrawTinted(iconWell, FormationHudChrome.Pill("start-icon-well", 50, 50, 6f),
                    GUI.enabled ? (Color)FormationPreparationPalette.PaperLight : new Color(0.72f, 0.75f, 0.80f, 0.65f));
                FormationPrint.Image(new Rect(iconWell.x + 2, iconWell.y + 2, 21, 21), "ink-start");
            }
            string ctaLabel = PvpModeActive
                ? (pvpSession.LocalReady ? "取消就绪" : pvpSession.HasBlockingPvpChoice ? "先选强化" : "准备就绪 ›")
                : (overflowBlocked ? "清空溢出" : RosterArtReady ? "开始进攻 ›" : "加载中…");
            EconomyLabel(new Rect(start.x + 37, start.y - 1, start.width - 42, start.height),
                ctaLabel, 14,
                GUI.enabled ? FormationHudChrome.IvoryText : FormationHudChrome.MutedText, true, TextAnchor.MiddleCenter);
            if (GUI.Button(start, new GUIContent(string.Empty, overflowBlocked ? "需先处理溢出角色" : ctaLabel), GUIStyle.none))
            {
                if (PvpModeActive) TogglePvpReady();
                else StartFormationBattleOpening();
            }
            GUI.enabled=enabled;
        }
        void DrawFormationDropTarget()
        {
            if(!pointerHeld||shopDragInstance<=0||Vector2.Distance(formationShopPointer,pointerStart)<=6||
                !FindFormationReserveSeat(formationShopPointer,out int seat))return;
            var border = FormationHudChrome.ChamferBorder("bench-slot-border", 204, 138, 4f, 12f, 4f, 12f, 3.2f);
            FormationHudChrome.DrawTinted(FormationReserveRect(seat), border, FormationHudChrome.TechCyan);
        }
        void DrawFormationSaleTargets()
        {
            var piece=Shop.Bench.FirstOrDefault(p=>p.Instance==shopDragInstance);if(piece==null||!CanTrade)return;
            var quote=Shop.Quote(shopDragInstance);if(!quote.Success)return;
            var railTex = FormationHudChrome.BuildTexture("sell-rail-bg", 100, 322, (x, y) =>
            {
                float px = x + 0.5f, py = y + 0.5f;
                float d = FormationHudChrome.ChamferDistance(px, py, 100, 322, 6f, 12f, 6f, 12f);
                float mask = Mathf.Clamp01(0.5f - d);
                if (mask <= 0.001f) return Color.clear;
                Color c = Color.Lerp(new Color32(42, 16, 22, 228), new Color32(22, 12, 18, 236), py / 322f);
                if (d > -2.0f) c = Color.Lerp(c, new Color32(222, 84, 72, 255), 0.72f);
                c.a *= mask;
                return c;
            });
            var railBorder = FormationHudChrome.ChamferBorder("sell-rail-border", 100, 322, 6f, 12f, 6f, 12f, 3.2f);
            foreach(var rect in new[]{FormationSellLeft,FormationSellRight})
            {
                bool hit=rect.Contains(formationShopPointer);
                if (Event.current.type == EventType.Repaint)
                {
                    FormationHudChrome.DrawTinted(rect, railTex, hit ? new Color(1.22f, 1.08f, 1.05f, 1f) : Color.white);
                    if (hit) FormationHudChrome.DrawTinted(rect, railBorder, FormationHudChrome.WarmGold);
                }
                float y=rect.center.y-76;
                var badge = new Rect(rect.x + 12, y, rect.width - 24, 24);
                if (Event.current.type == EventType.Repaint)
                    FormationHudChrome.DrawTinted(badge, FormationHudChrome.Pill("sell-pill", 152, 48, 6f),
                        hit ? new Color(0.86f, 0.28f, 0.24f, 0.85f) : new Color(0.50f, 0.18f, 0.18f, 0.55f));
                EconomyLabel(badge, hit ? "松手出售" : "出售", 13, FormationHudChrome.IvoryText, true, TextAnchor.MiddleCenter);
                EconomyLabel(new Rect(rect.x + 6, y + 32, rect.width - 12, 22), quote.Message,
                    quote.Message.Length > 6 ? 10 : 12, FormationHudChrome.IvoryText, true, TextAnchor.MiddleCenter);
                EconomyLabel(new Rect(rect.x + 6, y + 54, rect.width - 12, 16), quote.FinalStar + "星",
                    10, FormationHudChrome.MutedText, false, TextAnchor.MiddleCenter);
                DrawFormationCoin(new Rect(rect.center.x - 10, y + 76, 20, 20));
                EconomyLabel(new Rect(rect.x + 6, y + 98, rect.width - 12, 34), "+" + quote.Value,
                    26, hit ? FormationHudChrome.WarmGoldLight : FormationHudChrome.WarmGold, true, TextAnchor.MiddleCenter);
            }
        }
    }
}
