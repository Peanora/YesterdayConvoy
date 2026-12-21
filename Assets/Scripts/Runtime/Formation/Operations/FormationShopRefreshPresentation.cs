using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace YesterdayConvoy
{
    public sealed partial class FormationBattleController
    {
        const float ShopRefreshCardDuration = 0.215f;
        const float ShopRefreshStagger = 0.028f;
        const float ShopRefreshTailSeconds = 0.075f;
        const float ShopRefreshButtonSeconds = 0.24f;
        const float ShopRefreshFloaterSeconds = 0.65f;

        readonly struct ShopOfferSnapshot
        {
            public readonly string Id;
            public readonly int Cost;
            public readonly int Price;
            public readonly string Name;
            public readonly string[] Traits;
            public readonly bool Owned;
            public readonly bool Unaffordable;
            public readonly string UnavailableLabel;
            public readonly int UpgradeStars;
            public readonly int Recommendation;

            public ShopOfferSnapshot(string id, int cost, int price, string name, string[] traits,
                bool owned, bool unaffordable, string unavailableLabel, int upgradeStars, int recommendation)
            {
                Id = id;
                Cost = cost;
                Price = price;
                Name = name;
                Traits = traits;
                Owned = owned;
                Unaffordable = unaffordable;
                UnavailableLabel = unavailableLabel;
                UpgradeStars = upgradeStars;
                Recommendation = recommendation;
            }
        }

        struct ShopRefreshSparkle
        {
            public float CenterX, CenterY, VelX, VelY, Size, BornAt, Life;
            public Color Color;
        }

        struct ShopRefreshFloater
        {
            public string Text;
            public Color Color;
            public float StartX, StartY;
            public double BornAt;
        }

        internal static Color ShopStripColor(int cost) => cost switch
        {
            2 => new Color32(127, 221, 190, 255),
            3 => new Color32(142, 189, 251, 255),
            4 => new Color32(201, 160, 255, 255),
            5 => new Color32(255, 204, 121, 255),
            _ => new Color32(201, 203, 211, 255)
        };

        readonly ShopOfferSnapshot?[] shopRefreshPrev = new ShopOfferSnapshot?[5];
        readonly List<ShopRefreshSparkle> shopRefreshSparkles = new List<ShopRefreshSparkle>();
        readonly List<ShopRefreshFloater> shopRefreshFloaters = new List<ShopRefreshFloater>();
        FormationShopSession shopRefreshSession;
        double shopRefreshStartedAt = double.NegativeInfinity;
        float shopRefreshTotalSeconds;
        float shopRefreshCardDuration = ShopRefreshCardDuration;
        bool shopRefreshFreeCue;
        bool shopRefreshInterrupted;

        Texture2D[] shopTierCardBackgrounds;
        Texture2D shopCardScrimTexture, shopCardEmptyTexture, shopCardHoverTexture, shopCardBorderMask, shopCardSolidMask;
        Texture2D shopPillTexture, shopSweepBeamTexture, shopSparkTexture;

        internal bool ShopRefreshAnimating => shopRefreshSession == Session && Session != null &&
            ShopRefreshElapsedSeconds < shopRefreshTotalSeconds;

        float ShopRefreshElapsedSeconds => shopRefreshSession == Session && Session != null
            ? (float)Math.Max(0, Time.unscaledTimeAsDouble - shopRefreshStartedAt)
            : float.PositiveInfinity;

        static float ShopEaseInCubic(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * t;
        }

        static float ShopEaseOutCubic(float t)
        {
            t = 1f - Mathf.Clamp01(t);
            return 1f - t * t * t;
        }

        static float ShopEaseOutBack(float t, float overshoot = 1.10f)
        {
            t = Mathf.Clamp01(t) - 1f;
            return 1f + (overshoot + 1f) * t * t * t + overshoot * t * t;
        }

        ShopOfferSnapshot? CaptureOfferSnapshot(int slot)
        {
            if (Shop == null || slot < 0 || slot >= Shop.Offers.Count) return null;
            string id = Shop.Offers[slot];
            if (id == null) return null;
            var role = Shop.Definition(id);
            var preview = Shop.PreviewPurchase(slot);
            int price = Shop.Price(id);
            bool affordable = Shop.CanAfford(price);
            bool canBuy = CanTrade && affordable && preview.Success;
            int upgrade = canBuy ? Shop.PreviewOfferUpgrade(id) : 0;
            bool owned = Shop.Bench.Any(piece => piece.Id == id);
            var def = FormationCampaignRules.Find(id);
            string[] traits = def == null
                ? Array.Empty<string>()
                : def.Factions.Concat(def.Styles).Distinct().OrderByDescending(FormationEconomyV09.IsTrait).Take(4).ToArray();
            int recommendation = Campaign != null ? LineupGuides.ShopRecommendation(id, Shop.Bench) : 0;
            bool unavailable = !affordable || !preview.Success;
            string unavailableLabel = !preview.Success ? "备战已满" : "金币不足";
            return new ShopOfferSnapshot(id, role.Cost, price, role.Name, traits, owned, unavailable,
                unavailableLabel, upgrade, recommendation);
        }

        ShopOfferSnapshot?[] CaptureVisibleOfferSnapshotsForRefresh()
        {
            var captured = new ShopOfferSnapshot?[5];
            bool midAnim = ShopRefreshAnimating && ShopRefreshElapsedSeconds < shopRefreshTotalSeconds * 0.78f;
            float elapsed = ShopRefreshElapsedSeconds;
            for (int slot = 0; slot < 5; slot++)
            {
                if (midAnim)
                {
                    float slotT = (elapsed - slot * ShopRefreshStagger) / Mathf.Max(0.05f, shopRefreshCardDuration);
                    captured[slot] = slotT < 0.25f ? shopRefreshPrev[slot] : CaptureOfferSnapshot(slot);
                }
                else
                {
                    captured[slot] = CaptureOfferSnapshot(slot);
                }
            }
            return captured;
        }

        void BeginFormationShopRefreshAnimation(ShopOfferSnapshot?[] previousOffers, bool usedFreeCoupon, int paidAmount)
        {
            bool interrupted = ShopRefreshAnimating && ShopRefreshElapsedSeconds < shopRefreshTotalSeconds * 0.78f;
            shopRefreshSession = Session;
            shopRefreshInterrupted = interrupted;
            shopRefreshFreeCue = usedFreeCoupon;
            shopRefreshCardDuration = ShopRefreshCardDuration * (interrupted ? 0.85f : 1f);
            shopRefreshTotalSeconds = ShopRefreshStagger * 4f + shopRefreshCardDuration + ShopRefreshTailSeconds;
            shopRefreshStartedAt = Time.unscaledTimeAsDouble;

            for (int slot = 0; slot < 5; slot++)
                shopRefreshPrev[slot] = previousOffers != null && slot < previousOffers.Length ? previousOffers[slot] : null;

            RebuildShopRefreshSparkles();

            if (!Shop.UnlimitedGold && (usedFreeCoupon || paidAmount > 0))
            {
                var wallet = Rect.MinMaxRect(FormationCoinRect.xMin, FormationInterestRect.yMin,
                    FormationCoinRect.xMax, FormationCoinRect.yMax);
                shopRefreshFloaters.Add(new ShopRefreshFloater
                {
                    Text = usedFreeCoupon ? "免费券 -1" : $"-{paidAmount} 金",
                    Color = usedFreeCoupon ? ShopStripColor(3) : FormationPrint.Red,
                    StartX = wallet.center.x,
                    StartY = wallet.yMin + 10f,
                    BornAt = shopRefreshStartedAt
                });
            }
        }

        void ClearFormationShopRefreshAnimation()
        {
            shopRefreshSession = null;
            shopRefreshStartedAt = double.NegativeInfinity;
            shopRefreshSparkles.Clear();
            shopRefreshFloaters.Clear();
            Array.Clear(shopRefreshPrev, 0, shopRefreshPrev.Length);
        }

        void RebuildShopRefreshSparkles()
        {
            shopRefreshSparkles.Clear();
            if (Shop == null) return;
            var market = FormationMarketRect;
            for (int slot = 0; slot < Math.Min(5, Shop.Offers.Count); slot++)
            {
                string id = Shop.Offers[slot];
                if (id == null) continue;
                int cost = Shop.Definition(id).Cost;
                if (cost < 4) continue;
                var card = FormationOfferRect(slot);
                card.position -= market.position;
                int count = cost >= 5 ? 12 : 5;
                for (int i = 0; i < count; i++)
                {
                    float angle = Mathf.PI * 2f * i / count + slot * 0.41f;
                    float speed = (cost >= 5 ? 36f : 22f) + (i % 3) * 14f;
                    shopRefreshSparkles.Add(new ShopRefreshSparkle
                    {
                        CenterX = card.x + card.width * (0.20f + ((i * 29) % 60) / 100f),
                        CenterY = card.y + card.height * (0.18f + ((i * 41) % 64) / 100f),
                        VelX = Mathf.Cos(angle) * speed,
                        VelY = Mathf.Sin(angle) * speed - 12f,
                        Size = cost >= 5 ? (3.5f + (i % 3) * 1.8f) : 2.8f,
                        Color = cost >= 5 ? new Color32(255, 240, 184, 255) : new Color32(217, 194, 255, 255),
                        BornAt = slot * ShopRefreshStagger + shopRefreshCardDuration * 0.34f,
                        Life = cost >= 5 ? 0.26f : 0.18f
                    });
                }
            }
        }

        void EnsureFormationShopRedesignTextures()
        {
            if (shopTierCardBackgrounds != null) return;

            const int cw = 328, ch = (int)(2 * MarketCardHeight);
            shopTierCardBackgrounds = new Texture2D[5];
            for (int t = 0; t < 5; t++)
                shopTierCardBackgrounds[t] = CreateShopTierCardTexture(t + 1, cw, ch);

            shopCardScrimTexture = CreateShopCardScrimTexture(cw, ch);
            shopCardEmptyTexture = CreateShopCardEmptyTexture(cw, ch);
            shopCardHoverTexture = CreateShopCardHoverTexture(cw, ch);
            shopCardBorderMask = CreateChamferBorderTexture("Shop card chamfer border", cw, ch, 2, 2, 2, 2, 3.2f);
            shopCardSolidMask = CreateChamferFillTexture("Shop card chamfer solid", cw, ch, 2, 2, 2, 2);
            shopPillTexture = CreateChamferFillTexture("Shop trait badge", 96, 36, 3, 3, 3, 3);
            shopSweepBeamTexture = CreateShopSweepBeamTexture(128);
            shopSparkTexture = CreateShopSparkTexture(64);
        }

        static float ChamferSignedDistance(float px, float py, float w, float h, float tl, float tr, float br, float bl)
        {
            float dRect = Mathf.Max(Mathf.Max(-px, px - w), Mathf.Max(-py, py - h));
            float dTL = (tl - (px + py)) * 0.70710678f;
            float dTR = (tr - ((w - px) + py)) * 0.70710678f;
            float dBR = (br - ((w - px) + (h - py))) * 0.70710678f;
            float dBL = (bl - (px + (h - py))) * 0.70710678f;
            return Mathf.Max(dRect, Mathf.Max(Mathf.Max(dTL, dTR), Mathf.Max(dBR, dBL)));
        }

        static Texture2D BuildRgbaTexture(string name, int w, int h, TextureWrapMode wrap, Func<int, int, Color> pixel)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = name,
                wrapMode = wrap,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave
            };
            var colors = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                int row = (h - 1 - y) * w; // flip Y so pixel(x, y) uses top-left GUI coordinates
                for (int x = 0; x < w; x++)
                    colors[row + x] = pixel(x, y);
            }
            tex.SetPixels32(colors);
            tex.Apply(false, true);
            return tex;
        }

        static Texture2D CreateChamferFillTexture(string name, int w, int h, float tl, float tr, float br, float bl) =>
            BuildRgbaTexture(name, w, h, TextureWrapMode.Clamp, (x, y) =>
            {
                float d = ChamferSignedDistance(x + 0.5f, y + 0.5f, w, h, tl, tr, br, bl);
                float a = Mathf.Clamp01(0.5f - d);
                return new Color(1f, 1f, 1f, a);
            });

        static Texture2D CreateChamferBorderTexture(string name, int w, int h, float tl, float tr, float br, float bl, float thickness) =>
            BuildRgbaTexture(name, w, h, TextureWrapMode.Clamp, (x, y) =>
            {
                float d = ChamferSignedDistance(x + 0.5f, y + 0.5f, w, h, tl, tr, br, bl);
                float outer = Mathf.Clamp01(0.5f - d);
                float inner = Mathf.Clamp01(0.5f - (d + thickness));
                return new Color(1f, 1f, 1f, Mathf.Clamp01(outer - inner));
            });

        static Texture2D CreateShopTierCardTexture(int cost, int w, int h)
        {
            Color strip = ShopStripColor(cost);
            return BuildRgbaTexture($"Shop card tier {cost}", w, h, TextureWrapMode.Clamp, (x, y) =>
            {
                float u = (x + .5f) / w, v = (y + .5f) / h;
                var color = Color.Lerp(strip, new Color32(24, 26, 53, 255), u * .48f + v * .68f);
                float light = Mathf.Clamp01(1f - ((u - .6f) * (u - .6f) + (v - .35f) * (v - .35f)) * 3.5f);
                float stripe = Mathf.Clamp01(1.3f - Mathf.Abs(Mathf.Repeat(x + y * .70f, 44f) - 22f));
                return Color.Lerp(color, Color.white, light * .23f + stripe * .13f);
            });
        }

        static Texture2D CreateShopCardScrimTexture(int w, int h) =>
            BuildRgbaTexture("Shop card lower shade", w, h, TextureWrapMode.Clamp, (x, y) =>
            {
                float t = Mathf.SmoothStep(0, 1, (y / (float)h - .38f) / .5f);
                return new Color(.045f, .049f, .102f, .95f * t);
            });

        static Texture2D CreateShopCardEmptyTexture(int w, int h) =>
            BuildRgbaTexture("Shop card empty slot", w, h, TextureWrapMode.Clamp, (x, y) =>
            {
                float px = x + 0.5f, py = y + 0.5f;
                float d = ChamferSignedDistance(px, py, w, h, 2f, 2f, 2f, 2f);
                float mask = Mathf.Clamp01(0.5f - d);
                if (mask <= 0.001f) return Color.clear;
                Color c = new Color(0.06f, 0.08f, 0.11f, 0.52f);
                if (d > -2.4f)
                {
                    bool dash = ((int)(px + py) / 10) % 2 == 0;
                    if (dash) c = new Color(0.76f, 0.65f, 0.46f, 0.45f);
                }
                c.a *= mask;
                return c;
            });

        static Texture2D CreateShopCardHoverTexture(int w, int h) =>
            BuildRgbaTexture("Shop card hover sheen", w, h, TextureWrapMode.Clamp, (x, y) =>
            {
                float px = x + 0.5f, py = y + 0.5f;
                float d = ChamferSignedDistance(px, py, w, h, 2f, 2f, 2f, 2f);
                float mask = Mathf.Clamp01(0.5f - d);
                if (mask <= 0.001f) return Color.clear;
                float diag = px / w * 0.7f + py / h * 0.5f;
                float sheen = Mathf.Clamp01(1f - Mathf.Abs(diag - 0.35f) * 2.4f) * 0.16f;
                float edge = d > -3.0f ? 0.32f : 0f;
                return new Color(1f, 0.97f, 0.88f, Mathf.Max(sheen, edge) * mask);
            });

        static Texture2D CreateShopSweepBeamTexture(int size) =>
            BuildRgbaTexture("Shop refresh sweep beam", size, size, TextureWrapMode.Clamp, (x, y) =>
            {
                float u = (x + 0.5f) / size;
                float v = (y + 0.5f) / size;
                float dist = Mathf.Abs((u - 0.5f) + (v - 0.5f) * 0.42f);
                float beam = Mathf.Clamp01(1f - dist * 4.2f);
                return new Color(1f, 1f, 1f, beam * beam);
            });

        static Texture2D CreateShopSparkTexture(int size) =>
            BuildRgbaTexture("Shop 4-point spark", size, size, TextureWrapMode.Clamp, (x, y) =>
            {
                float px = (x + 0.5f) / size * 2f - 1f;
                float py = (y + 0.5f) / size * 2f - 1f;
                float ax = Mathf.Abs(px), ay = Mathf.Abs(py);
                float star = Mathf.Clamp01(1f - (Mathf.Sqrt(ax) + Mathf.Sqrt(ay)));
                float core = Mathf.Clamp01(1f - Mathf.Sqrt(ax * ax + ay * ay) * 3.2f);
                return new Color(1f, 1f, 1f, Mathf.Clamp01(star * 1.45f + core * 0.6f));
            });

        void DrawTintedTexture(Rect rect, Texture2D texture, Color color)
        {
            if (texture == null || Event.current.type != EventType.Repaint) return;
            Color previous = GUI.color;
            GUI.color = color * previous;
            GUI.DrawTexture(rect, texture, ScaleMode.StretchToFill, true);
            GUI.color = previous;
        }

        void DrawShopDiamond(Vector2 center, float radius, Color color)
        {
            float half = radius * 1.7f;
            ConvoyHud.Icon(new Rect(center.x - half, center.y - half, half * 2, half * 2), "diamond", color);
        }

        void DrawFormationShopHeaderBar(Rect header)
        {
            float cy = header.y + header.height * 0.5f;
            ConvoyHud.Icon(new Rect(header.x + 13, cy - 10, 20, 20), "shop", ConvoyHud.Gold);
            EconomyLabel(new Rect(header.x + 41, header.y, 90, header.height), "招募商店", 17, ConvoyHud.Text, true);
            var oddsHit = new Rect(header.x + 187, header.y + 2, 586, header.height - 4);
            TrackFormationUiHover("odds-bar", oddsHit, GUI.enabled);
            bool oddsHovered = GUI.enabled && oddsHit.Contains(Event.current.mousePosition);
            if (oddsHovered) DrawTintedTexture(oddsHit, shopPillTexture, new Color(.70f, .68f, 1f, .13f));

            EconomyLabel(new Rect(oddsHit.x + 8, header.y, 101, header.height), $"{Shop.Level} 级招募概率", 13, ConvoyHud.Soft);
            var probabilities = ShopProbabilityUi.FirstDraw(Shop, Shop.Level);
            float px = oddsHit.x + 112;
            for (int i = 0; i < probabilities.Length; i++)
            {
                Color feeColor = ShopStripColor(i + 1);
                DrawShopDiamond(new Vector2(px, cy), 4, feeColor);
                EconomyLabel(new Rect(px + 9, header.y, 71, header.height),
                    $"{i + 1}费 {probabilities[i]:0.#}%", 13, feeColor, true);
                px += 84;
            }
            EconomyLabel(new Rect(px, header.y, 52, header.height), "详情  ›", 13,
                oddsHovered ? ConvoyHud.Gold : ConvoyHud.Soft, true);
            if (TraitHit(oddsHit, "招募概率详情"))
            {
                PlayFormationUiSound(FormationUiSound.Click);
                OpenFormationOdds();
            }

            if (Shop.UnlimitedGold || Shop.FreeRefreshes > 0)
            {
                var coupon = new Rect(header.xMax - 204f, header.y + 7f, 104f, 20f);
                DrawTintedTexture(coupon, shopPillTexture, new Color(0.16f, 0.36f, 0.58f, 0.45f));
                ApprovedUi.Border(coupon, new Color(0.41f, 0.79f, 1f, 0.48f));
                string couponText = Shop.UnlimitedGold ? "试玩 · 免费刷新" : $"免费券 ×{Shop.FreeRefreshes}";
                EconomyLabel(coupon, couponText, 10, FormationHudChrome.TechCyan, true, TextAnchor.MiddleCenter);
            }

            var closeRect = new Rect(header.xMax - 90f, header.y + 7f, 78f, 20f);
            bool closeHover = GUI.enabled && closeRect.Contains(Event.current.mousePosition);
            Color closeInk = closeHover ? ConvoyHud.Gold : ConvoyHud.Soft;
            EconomyLabel(closeRect, "收起", 13, closeInk, true);
            var esc = new Rect(closeRect.xMax - 35, closeRect.y, 35, closeRect.height);
            ConvoyHud.Disc(esc, ConvoyHud.Ink, closeInk);
            EconomyLabel(esc, "Esc", 11, closeInk, true, TextAnchor.MiddleCenter);
            if (GUI.Button(closeRect, new GUIContent(string.Empty, "收起商店"), GUIStyle.none))
                SetMarketVisible(false);

            Fill(new Rect(header.x + 12f, header.yMax - 1f, header.width - 24f, 1f), new Color(0.45f, 0.56f, 0.74f, 0.26f));
        }

        void DrawFormationShopActionConsole(Rect panelLocal, float offset)
        {
            var refreshRect = FormationRefreshRect;
            refreshRect.position += new Vector2(-panelLocal.x, offset - panelLocal.y);
            bool trayEnabled = GUI.enabled;

            bool canRefresh = trayEnabled && CanTrade && !Shop.Locked &&
                (Shop.UnlimitedGold || Shop.FreeRefreshes > 0 || Shop.CanAfford(Shop.RefreshPrice));
            bool isFree = Shop.UnlimitedGold || Shop.FreeRefreshes > 0;
            float elapsed = ShopRefreshElapsedSeconds;
            float btnP = Mathf.Clamp01(elapsed / ShopRefreshButtonSeconds);
            float press = elapsed < 0.135f ? Mathf.Sin(Mathf.Clamp01(elapsed / 0.135f) * Mathf.PI) : 0f;
            bool isFreeFlash = shopRefreshFreeCue && elapsed < 0.32f;

            GUI.enabled = canRefresh;
            TrackFormationUiHover("shop-refresh", refreshRect, canRefresh);
            bool refreshHover = canRefresh && refreshRect.Contains(Event.current.mousePosition);

            if (Event.current.type == EventType.Repaint)
            {
                var face = refreshRect;
                face.y += 2 * press;
                Color ink = ConvoyHud.Ink;
                Color fill = !canRefresh ? new Color32(155, 157, 177, 255)
                    : refreshHover ? Color.white : isFree || isFreeFlash
                        ? new Color32(177, 231, 246, 255) : new Color32(239, 235, 246, 255);
                ConvoyHud.Disc(face, fill, ConvoyHud.Text);
                ConvoyHud.Disc(new Rect(face.x + 1, face.y + 1, face.width - 2, face.height - 2), Color.clear, ink, 2);
                var key = new Rect(face.xMax - 11, face.y, 19, 18);
                Fill(key, ink);
                ApprovedUi.Border(key, ConvoyHud.Soft, 1);
                EconomyLabel(key, "D", 11, Color.white, true, TextAnchor.MiddleCenter);

                var icon = new Rect(face.center.x - 13, face.y + 15, 26, 26);
                Matrix4x4 original = GUI.matrix;
                GUIUtility.RotateAroundPivot(ShopEaseOutCubic(btnP) * 360, icon.center);
                ConvoyHud.Icon(icon, "refresh", ink);
                GUI.matrix = original;
                EconomyLabel(new Rect(face.x, face.y + 41, face.width, 21), "刷新", 15, ink, true, TextAnchor.MiddleCenter);
                if (isFree)
                    EconomyLabel(new Rect(face.x, face.y + 63, face.width, 18), "免费", 12, ink, true, TextAnchor.MiddleCenter);
                else
                {
                    DrawFormationCoin(new Rect(face.center.x - 15, face.y + 64, 16, 16));
                    EconomyLabel(new Rect(face.center.x + 4, face.y + 62, 23, 20), Shop.RefreshPrice.ToString(), 14, ink, true);
                }
            }

            if (GUI.Button(refreshRect, new GUIContent(string.Empty, "返还未购买商品，再按当前牌库刷新 [D]"), GUIStyle.none))
                RefreshMarket();

            // Secondary Lock Button
            var lockRect = new Rect(refreshRect.center.x - 49, refreshRect.y + MarketCardHeight - 58, 98, 32);
            GUI.enabled = trayEnabled && CanTrade;
            TrackFormationUiHover("shop-lock", lockRect, GUI.enabled);
            bool lockHover = GUI.enabled && lockRect.Contains(Event.current.mousePosition);
            if (Event.current.type == EventType.Repaint)
            {
                Color ink = Shop.Locked ? ConvoyHud.Gold : ConvoyHud.Text;
                ConvoyHud.Disc(lockRect, lockHover ? new Color32(61, 61, 92, 255) : ConvoyHud.Ink,
                    Shop.Locked ? ink : new Color32(164, 164, 193, 205));
                ConvoyHud.Icon(new Rect(lockRect.x + 18, lockRect.y + 7, 18, 18), Shop.Locked ? "lock" : "unlock", ink);
                EconomyLabel(new Rect(lockRect.x + 43, lockRect.y, 51, lockRect.height),
                    Shop.Locked ? "已锁定" : "锁定", 14, ink, true);
            }
            if (GUI.Button(lockRect, new GUIContent(string.Empty, Shop.Locked ? "解锁商店" : "锁定商店"), GUIStyle.none))
            {
                bool nextLocked = !Shop.Locked;
                Session.SetLocked(nextLocked);
                PlayFormationUiSound(nextLocked ? FormationUiSound.ShopLock : FormationUiSound.ShopUnlock);
            }

            GUI.enabled = trayEnabled;
        }

        // Draw Preset C (Fast Deal-Slot Slide & Masked Cut) Animated Offer Slot
        void DrawFormationAnimatedOfferSlot(int slot, Rect slotRect)
        {
            var current = CaptureOfferSnapshot(slot);
            bool hovered = GUI.enabled && current.HasValue && !current.Value.Unaffordable &&
                slotRect.Contains(Event.current.mousePosition);
            bool pressed = hovered && pressedFormationOffer == slot;

            if (!ShopRefreshAnimating)
            {
                DrawRedesignedOfferCard(slotRect, current, hovered, pressed, 1f);
                return;
            }

            float slotElapsed = ShopRefreshElapsedSeconds - slot * ShopRefreshStagger;
            float dur = Mathf.Max(0.08f, shopRefreshCardDuration);
            float rawT = slotElapsed / dur;

            if (rawT <= 0f)
            {
                DrawRedesignedOfferCard(slotRect, shopRefreshPrev[slot], false, false, 1f);
                return;
            }

            if (rawT >= 1.35f)
            {
                DrawRedesignedOfferCard(slotRect, current, hovered, pressed, 1f);
                return;
            }

            float t = Mathf.Clamp01(rawT);
            var prev = shopRefreshPrev[slot];

            // Recessed slot well underneath during fast slide
            DrawTintedTexture(slotRect, shopCardSolidMask, new Color(0.03f, 0.04f, 0.06f, 0.65f));

            // Hardware-clipped slot window (Preset C: Old slides UP out, New slides UP in with overshoot!)
            var clipRect = new Rect(slotRect.x, slotRect.y - 4f, slotRect.width, slotRect.height + 8f);
            GUI.BeginGroup(clipRect);
            try
            {
                Color prevColor = GUI.color;
                // Exiting old card (skip if empty)
                if (prev.HasValue && t < 0.45f)
                {
                    float pOut = ShopEaseInCubic(t / 0.45f);
                    GUI.color = new Color(prevColor.r, prevColor.g, prevColor.b, prevColor.a * (1f - pOut));
                    var outRect = new Rect(0f, 4f - pOut * slotRect.height * 0.78f, slotRect.width, slotRect.height);
                    DrawRedesignedOfferCard(outRect, prev, false, false, 1f - pOut);
                    GUI.color = prevColor;
                }

                // Entering new card
                if (t >= 0.14f)
                {
                    float pIn = Mathf.Clamp01((t - 0.14f) / 0.86f);
                    float dy = (1f - ShopEaseOutBack(pIn, 1.10f)) * slotRect.height * 0.88f;
                    GUI.color = new Color(prevColor.r, prevColor.g, prevColor.b, prevColor.a * Mathf.Clamp01(pIn * 2.2f));
                    var inRect = new Rect(0f, 4f + dy, slotRect.width, slotRect.height);
                    float upgradeReveal = Mathf.Clamp01((pIn - 0.55f) / 0.45f);
                    DrawRedesignedOfferCard(inRect, current, hovered && rawT >= 1f, pressed, upgradeReveal);

                    // Subtle vertical arrival sheen
                    if (pIn < 0.95f)
                    {
                        Color sheenTint = shopRefreshFreeCue
                            ? new Color(0.65f, 0.86f, 1f, 0.28f * (1f - pIn))
                            : new Color(1f, 0.97f, 0.88f, 0.26f * (1f - pIn));
                        DrawTintedTexture(inRect, shopCardSolidMask, sheenTint);
                    }
                    GUI.color = prevColor;
                }
            }
            finally
            {
                GUI.EndGroup();
            }

            // 4-cost / 5-cost Reveal Flare (warm gold burst & purple pulse)
            if (current.HasValue && current.Value.Cost >= 4 && rawT > 0.34f)
            {
                float flareP = Mathf.Clamp01((rawT - 0.34f) / 0.95f);
                if (flareP < 1f)
                {
                    bool isFive = current.Value.Cost >= 5;
                    float alpha = Mathf.Sin(flareP * Mathf.PI);
                    float expand = ShopEaseOutCubic(flareP) * (isFive ? 8f : 4.5f);
                    var flareRect = new Rect(slotRect.x - expand, slotRect.y - expand,
                        slotRect.width + expand * 2f, slotRect.height + expand * 2f);
                    Color ringColor = isFive
                        ? new Color(1f, 0.88f, 0.51f, alpha * 0.95f)
                        : new Color(0.75f, 0.55f, 1f, alpha * 0.78f);
                    DrawTintedTexture(flareRect, shopCardBorderMask, ringColor);

                    if (isFive)
                    {
                        float flashA = Mathf.Max(0f, 1f - flareP * 2.1f) * 0.40f;
                        if (flashA > 0.01f)
                            DrawTintedTexture(slotRect, shopCardSolidMask, new Color(1f, 0.95f, 0.74f, flashA));
                    }
                }
            }
        }

        // Cross-slot diagonal sweep wave & 4/5-cost 4-point sparkles
        void DrawFormationShopRefreshOverlays(float offset)
        {
            if (!ShopRefreshAnimating || Event.current.type != EventType.Repaint) return;
            float elapsed = ShopRefreshElapsedSeconds;
            var first = FormationOfferRect(0);
            var last = FormationOfferRect(4);
            var market = FormationMarketRect;
            var rowRect = new Rect(first.x - market.x, first.y - market.y + offset, last.xMax - first.x, first.height);

            if (elapsed > 0.04f && elapsed < shopRefreshTotalSeconds - 0.02f)
            {
                float waveP = Mathf.Clamp01((elapsed - 0.04f) / Mathf.Max(0.08f, shopRefreshTotalSeconds - 0.09f));
                float alpha = Mathf.Sin(waveP * Mathf.PI) * 0.30f;
                GUI.BeginGroup(rowRect);
                float beamX = -110f + waveP * (rowRect.width + 220f);
                Color beamColor = shopRefreshFreeCue
                    ? new Color(0.62f, 0.86f, 1f, alpha)
                    : new Color(1f, 0.94f, 0.76f, alpha);
                DrawTintedTexture(new Rect(beamX - 75f, -12f, 150f, rowRect.height + 24f), shopSweepBeamTexture, beamColor);
                GUI.EndGroup();
            }

            for (int i = 0; i < shopRefreshSparkles.Count; i++)
            {
                var sp = shopRefreshSparkles[i];
                float age = elapsed - sp.BornAt;
                if (age <= 0f || age >= sp.Life) continue;
                float p = age / sp.Life;
                float ease = ShopEaseOutCubic(p);
                float sx = sp.CenterX + sp.VelX * ease;
                float sy = sp.CenterY + offset + sp.VelY * ease + 12f * p * p;
                float sz = sp.Size * (1f - 0.35f * p) * 2.8f;
                Color col = sp.Color;
                col.a = Mathf.Sin(p * Mathf.PI);
                DrawTintedTexture(new Rect(sx - sz * 0.5f, sy - sz * 0.5f, sz, sz), shopSparkTexture, col);
            }
        }

        static readonly Dictionary<string, string> ShopTraitNames = FormationCampaignRules.AllFactions
            .Concat(FormationCampaignRules.AllStyles).ToDictionary(rule => rule.Id, rule => rule.Name);

        void DrawRedesignedOfferCard(Rect card, ShopOfferSnapshot? snapshot, bool hovered, bool pressed, float upgradeReveal)
        {
            if (!snapshot.HasValue)
            {
                DrawTintedTexture(card, shopCardEmptyTexture, Color.white);
                EconomyLabel(card, "已招募", 11, new Color(0.67f, 0.70f, 0.76f, 0.55f), false, TextAnchor.MiddleCenter);
                return;
            }

            var offer = snapshot.Value;
            var strip = ShopStripColor(offer.Cost);
            bool isFive = offer.Cost >= 5;

            // Subtle hover lift
            Rect drawRect = hovered && !offer.Unaffordable
                ? new Rect(card.x, card.y - (pressed ? 0.5f : 2.5f), card.width, card.height)
                : card;

            int tierIndex = Mathf.Clamp(offer.Cost - 1, 0, shopTierCardBackgrounds.Length - 1);
            DrawTintedTexture(drawRect, shopTierCardBackgrounds[tierIndex], Color.white);
            if (offer.Owned && formationOwnedFinish != null)
            {
                Color prev = GUI.color;
                GUI.color = prev * new Color(1f, .96f, .85f, .48f);
                GUI.DrawTextureWithTexCoords(drawRect, formationOwnedFinish,
                    new Rect(0, 0, drawRect.width / 14, drawRect.height / 14));
                GUI.color = prev;
            }

            var art = FormationUnitArt.For(offer.Id);
            GUI.BeginGroup(drawRect);
            try
            {
                ApprovedShopPresentation.DrawTestPortrait(ConvoyHud.PortraitBounds(drawRect, art?.NativeTask), art?.Portrait);
            }
            finally
            {
                GUI.EndGroup();
            }
            DrawTintedTexture(drawRect, shopCardScrimTexture, Color.white);
            if (isFive)
            {
                float sh = Mathf.Repeat(Time.unscaledTime * .45f, 1.6f) - .3f;
                GUI.BeginGroup(new Rect(drawRect.x, drawRect.y, drawRect.width, 4));
                DrawTintedTexture(new Rect(sh * drawRect.width - 28, 0, 56, 4),
                    shopSweepBeamTexture, new Color(1, .98f, .86f, .85f));
                GUI.EndGroup();
            }

            float y = drawRect.y + 6;
            if (offer.Recommendation > 0)
            {
                bool core = offer.Recommendation == 2;
                DrawShopOfferBadge(new Rect(drawRect.x, y, 73, 20), core ? "成型推荐" : "过渡推荐", "five",
                    core ? ConvoyHud.Gold : new Color32(149, 231, 243, 255), ConvoyHud.Ink);
                y += 22;
            }
            if (offer.UpgradeStars > 0)
                DrawShopOfferBadge(new Rect(drawRect.x, y, 61, 20), "可升星", "five", ConvoyHud.Gold, ConvoyHud.Ink);
            else if (offer.Owned)
                DrawShopOfferBadge(new Rect(drawRect.x, y, 49, 20), "持有", "star", ConvoyHud.Ink, Color.white);

            var footer = new Rect(drawRect.x, drawRect.yMax - 28, drawRect.width, 28);
            DrawOfferTraitPills(new Rect(footer.x + 5, footer.y - 22, footer.width - 10, 18), offer.Traits);
            ConvoyHud.Fade(footer, Color.Lerp(strip, Color.white, .22f), strip, true);
            int nameSize = Mathf.Clamp(110 / Mathf.Max(1, offer.Name.Length), 10, 15);
            EconomyLabel(new Rect(footer.x + 8, footer.y, footer.width - 50, footer.height),
                offer.Name, nameSize, ConvoyHud.Ink, true);
            DrawFormationCoin(new Rect(footer.xMax - 40, footer.y + 5, 18, 18));
            EconomyLabel(new Rect(footer.xMax - 22, footer.y, 17, footer.height),
                offer.Price.ToString(), 17, ConvoyHud.Ink, true, TextAnchor.MiddleCenter);
            ApprovedUi.Border(drawRect, strip, 1);

            if (offer.Unaffordable)
            {
                DrawTintedTexture(drawRect, shopCardSolidMask, new Color(0.05f, 0.06f, 0.08f, 0.37f));
                var statusPill = new Rect(drawRect.center.x - 33f, drawRect.y + drawRect.height * .35f - 10, 66f, 21f);
                DrawTintedTexture(statusPill, shopPillTexture, new Color(0.17f, 0.06f, 0.08f, 0.92f));
                ApprovedUi.Border(statusPill, new Color(0.94f, 0.40f, 0.40f, 0.65f));
                EconomyLabel(statusPill, offer.UnavailableLabel, 10, new Color32(255, 168, 168, 255), true, TextAnchor.MiddleCenter);
            }

            if (hovered && !offer.Unaffordable)
            {
                DrawTintedTexture(drawRect, shopCardHoverTexture, Color.white);
                DrawTintedTexture(drawRect, shopCardBorderMask, strip);
            }

            if (offer.UpgradeStars > 0 && upgradeReveal > 0.01f)
                DrawRedesignedOfferUpgrade(drawRect, offer.UpgradeStars, pressed, upgradeReveal);
        }

        void DrawShopOfferBadge(Rect rect, string label, string icon, Color face, Color ink)
        {
            DrawTintedTexture(rect, shopPillTexture, face);
            ConvoyHud.Icon(new Rect(rect.x + 5, rect.y + 4, 12, 12), icon, ink);
            EconomyLabel(new Rect(rect.x + 19, rect.y, rect.width - 20, rect.height), label, 12, ink, true);
        }

        void DrawOfferTraitPills(Rect area, string[] traits)
        {
            if (traits == null || traits.Length == 0) return;
            float x = area.x;
            float y = traits.Length > 2 ? area.y - 20 : area.y;
            for (int i = 0; i < traits.Length; i++)
            {
                if (i == 2) { x = area.x; y = area.y; }
                string trait = traits[i];
                if (string.IsNullOrEmpty(trait)) continue;
                bool active = Model != null && Model.ActiveSynergies != null &&
                    Model.ActiveSynergies.TryGetValue(trait, out int tier) && tier > 0;
                Color ink = active ? ConvoyHud.Gold : ConvoyHud.Text;
                var pill = new Rect(x, y, 24 + 12 * trait.Length, area.height);
                DrawTintedTexture(pill, shopPillTexture, new Color(.035f, .04f, .09f, .79f));
                var emblem = SynergyBadgePresentation.IconFor(ShopTraitNames.TryGetValue(trait, out string name) ? name : trait);
                if (emblem != null)
                    DrawTintedTexture(new Rect(x + 3, y + 2, 14, 14), emblem, ink);
                else DrawShopDiamond(new Vector2(x + 10, y + 9), 3, ink);
                EconomyLabel(new Rect(x + 19, y, pill.width - 20, area.height), trait, 11, ink, true);
                x += pill.width + 2;
            }
        }

        void DrawRedesignedOfferUpgrade(Rect card, int stars, bool pressed, float reveal)
        {
            float time = Time.unscaledTime;
            float sweep = Mathf.Repeat(time / 1.45f, 1f);
            float pulse = 0.5f + 0.5f * Mathf.Cos(sweep * 2f * Mathf.PI);

            Color prev = GUI.color;
            float alpha = Mathf.Clamp01(reveal);
            DrawTintedTexture(card, shopCardBorderMask, new Color(1f, 0.85f, 0.48f, (0.65f + 0.35f * pulse) * alpha));

            float starScale = ShopEaseOutBack(alpha, 1.85f);
            const float spacing = 20f;
            float floatPhase = time * 2f * Mathf.PI / 2.12f;
            float centerY = card.y + 16f - 3.5f * Mathf.Cos(floatPhase);
            float glow = 0.5f + 0.5f * Mathf.Cos(floatPhase - 0.35f);
            float startX = card.xMax - 16 - (stars - 1) * spacing;
            for (int i = 0; i < stars; i++)
            {
                float sx = startX + i * spacing;
                float gs = 34f * starScale;
                GUI.color = new Color(1f, 0.66f, 0.20f, (0.48f + 0.34f * glow) * alpha);
                GUI.DrawTexture(new Rect(sx - gs * 0.5f, centerY - gs * 0.5f, gs, gs), formationUpgradeGlow);
            }
            for (int i = 0; i < stars; i++)
            {
                float sx = startX + i * spacing;
                float s1 = 21f * starScale, s2 = 19f * starScale, s3 = 14.5f * starScale;
                GUI.color = new Color(0.50f, 0.33f, 0.11f, alpha);
                GUI.DrawTexture(new Rect(sx - s1 * 0.5f, centerY - s1 * 0.5f, s1, s1), formationStar);
                GUI.color = new Color(1f, 0.84f, 0.47f, alpha);
                GUI.DrawTexture(new Rect(sx - s2 * 0.5f, centerY - s2 * 0.5f, s2, s2), formationStar);
                Color core = Color.Lerp(new Color32(255, 231, 166, 255), new Color32(255, 250, 222, 255), glow);
                core.a = alpha;
                GUI.color = core;
                GUI.DrawTexture(new Rect(sx - s3 * 0.5f, centerY - s3 * 0.5f, s3, s3), formationStar);
            }
            GUI.color = prev;
        }

        // Floating cost cue above bottom-right wallet
        void DrawFormationShopWalletFloaters()
        {
            if (shopRefreshFloaters.Count == 0 || Event.current.type != EventType.Repaint) return;
            double now = Time.unscaledTimeAsDouble;
            for (int i = shopRefreshFloaters.Count - 1; i >= 0; i--)
            {
                var f = shopRefreshFloaters[i];
                float age = (float)(now - f.BornAt);
                if (age >= ShopRefreshFloaterSeconds)
                {
                    shopRefreshFloaters.RemoveAt(i);
                    continue;
                }
                float p = Mathf.Clamp01(age / ShopRefreshFloaterSeconds);
                Color col = f.Color;
                col.a = 1f - ShopEaseInCubic(p);
                float y = f.StartY - ShopEaseOutCubic(p) * 26f;
                EconomyLabel(new Rect(f.StartX - 48f, y - 10f, 96f, 20f), f.Text, 13, col, true, TextAnchor.MiddleCenter);
            }
        }
    }
}
