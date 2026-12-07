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

        struct ShopTierPalette
        {
            public Color32 BgTop, BgMid, BgBot, Glow, Accent, Border, BorderBright, Pip;
        }

        static readonly ShopTierPalette[] ShopTierPalettes =
        {
            new ShopTierPalette
            {
                BgTop = new Color32(50, 58, 70, 255),
                BgMid = new Color32(36, 43, 53, 255),
                BgBot = new Color32(24, 29, 37, 255),
                Glow = new Color32(155, 173, 194, 88),
                Accent = new Color32(152, 169, 188, 255),
                Border = new Color32(102, 117, 135, 255),
                BorderBright = new Color32(184, 200, 218, 255),
                Pip = new Color32(154, 169, 186, 255)
            },
            new ShopTierPalette
            {
                BgTop = new Color32(31, 73, 61, 255),
                BgMid = new Color32(24, 55, 47, 255),
                BgBot = new Color32(18, 36, 32, 255),
                Glow = new Color32(72, 196, 152, 98),
                Accent = new Color32(76, 201, 155, 255),
                Border = new Color32(52, 138, 106, 255),
                BorderBright = new Color32(130, 230, 193, 255),
                Pip = new Color32(76, 201, 155, 255)
            },
            new ShopTierPalette
            {
                BgTop = new Color32(31, 63, 107, 255),
                BgMid = new Color32(24, 48, 83, 255),
                BgBot = new Color32(17, 31, 56, 255),
                Glow = new Color32(84, 156, 245, 114),
                Accent = new Color32(92, 166, 255, 255),
                Border = new Color32(60, 117, 191, 255),
                BorderBright = new Color32(153, 199, 255, 255),
                Pip = new Color32(92, 166, 255, 255)
            },
            new ShopTierPalette
            {
                BgTop = new Color32(69, 40, 107, 255),
                BgMid = new Color32(49, 29, 78, 255),
                BgBot = new Color32(29, 18, 48, 255),
                Glow = new Color32(179, 118, 252, 130),
                Accent = new Color32(192, 139, 255, 255),
                Border = new Color32(126, 78, 194, 255),
                BorderBright = new Color32(223, 194, 255, 255),
                Pip = new Color32(192, 139, 255, 255)
            },
            new ShopTierPalette
            {
                BgTop = new Color32(102, 75, 28, 255),
                BgMid = new Color32(70, 50, 19, 255),
                BgBot = new Color32(36, 24, 10, 255),
                Glow = new Color32(248, 200, 94, 160),
                Accent = new Color32(245, 201, 105, 255),
                Border = new Color32(201, 150, 59, 255),
                BorderBright = new Color32(255, 232, 166, 255),
                Pip = new Color32(245, 201, 105, 255)
            }
        };

        static readonly Color ShopIvoryTop = new Color32(243, 233, 212, 255);
        static readonly Color ShopIvoryBottom = new Color32(228, 213, 184, 255);
        static readonly Color ShopGoldBezel = new Color32(182, 154, 107, 255);
        static readonly Color ShopObsidianDeck = new Color32(25, 30, 40, 255);
        static readonly Color ShopCrimsonTop = new Color32(178, 65, 48, 255);
        static readonly Color ShopCrimsonHoverTop = new Color32(198, 78, 59, 255);
        static readonly Color ShopCrimsonBottom = new Color32(138, 43, 29, 255);
        static readonly Color ShopCrimsonHoverBottom = new Color32(154, 50, 35, 255);
        static readonly Color ShopCrimsonLip = new Color32(99, 29, 19, 255);
        static readonly Color ShopFreeBlueTop = new Color32(91, 180, 255, 255);
        static readonly Color ShopFreeBlueBottom = new Color32(43, 114, 184, 255);
        static readonly Color ShopFreeBlueLip = new Color32(27, 73, 120, 255);
        static readonly Color ShopLockedBlue = new Color32(42, 85, 130, 255);
        static readonly Color ShopLockedEdge = new Color32(122, 196, 255, 255);
        static readonly Color ShopWarmGold = new Color32(245, 201, 105, 255);
        static readonly Color ShopWarmGoldLight = new Color32(255, 238, 188, 255);
        static readonly Color ShopRecCoreBg = new Color32(232, 185, 84, 240);
        static readonly Color ShopRecEarlyBg = new Color32(84, 198, 224, 235);
        static readonly Color ShopRecInk = new Color32(18, 21, 28, 255);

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
        Texture2D shopPanelBezelTexture, shopWalletBezelTexture, shopDeckWellTexture, shopPillTexture, shopButtonMaskTexture, shopRefreshButtonGradient;
        Texture2D shopRefreshIconTexture, shopLockOpenTexture, shopLockClosedTexture;
        Texture2D shopSweepBeamTexture, shopSparkTexture, shopCirclePipTexture;

        internal bool ShopRefreshAnimating => shopRefreshSession == Session && Session != null &&
            ShopRefreshElapsedSeconds < shopRefreshTotalSeconds;

        float ShopRefreshElapsedSeconds => shopRefreshSession == Session && Session != null
            ? (float)Math.Max(0, Time.unscaledTimeAsDouble - shopRefreshStartedAt)
            : float.PositiveInfinity;

        static ShopTierPalette ShopTierFor(int cost) =>
            ShopTierPalettes[Mathf.Clamp(cost - 1, 0, ShopTierPalettes.Length - 1)];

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
                : def.Factions.Concat(def.Styles).OrderByDescending(FormationEconomyV09.IsTrait).Take(3).ToArray();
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
                    Color = usedFreeCoupon ? ShopLockedEdge : FormationPrint.Red,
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

            const int cw = 328, ch = 240; // 2x supersampled 164x120
            shopTierCardBackgrounds = new Texture2D[5];
            for (int t = 0; t < 5; t++)
                shopTierCardBackgrounds[t] = CreateShopTierCardTexture(t + 1, cw, ch);

            shopCardScrimTexture = CreateShopCardScrimTexture(cw, ch);
            shopCardEmptyTexture = CreateShopCardEmptyTexture(cw, ch);
            shopCardHoverTexture = CreateShopCardHoverTexture(cw, ch);
            shopCardBorderMask = CreateChamferBorderTexture("Shop card chamfer border", cw, ch, 6, 22, 6, 22, 3.2f);
            shopCardSolidMask = CreateChamferFillTexture("Shop card chamfer solid", cw, ch, 6, 22, 6, 22);
            shopPanelBezelTexture = CreateShopPanelIvoryBezelTexture(1012, 172, withHeaderWash: true);
            shopWalletBezelTexture = CreateShopPanelIvoryBezelTexture(208, 172, withHeaderWash: false);
            shopDeckWellTexture = CreateShopDeckWellTexture(860, 128);
            shopPillTexture = CreateChamferFillTexture("Shop chamfer pill", 96, 36, 4, 8, 4, 8);
            shopButtonMaskTexture = CreateChamferFillTexture("Shop CTA mask", 256, 140, 6, 20, 6, 20);
            shopRefreshButtonGradient = CreateShopCtaFaceTexture(256, 140);
            shopRefreshIconTexture = CreateShopRefreshArrowTexture(64);
            shopLockOpenTexture = CreateShopPadlockTexture(48, locked: false);
            shopLockClosedTexture = CreateShopPadlockTexture(48, locked: true);
            shopSweepBeamTexture = CreateShopSweepBeamTexture(128);
            shopSparkTexture = CreateShopSparkTexture(64);
            shopCirclePipTexture = CreateShopCirclePipTexture(24);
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
            var tier = ShopTierFor(cost);
            Color top = tier.BgTop, mid = tier.BgMid, bot = tier.BgBot;
            Color glow = tier.Glow, accent = tier.Accent, borderBright = tier.BorderBright;
            Color border = cost >= 5 ? new Color32(232, 185, 84, 255) : (Color)tier.Border;
            bool isFive = cost >= 5;
            bool isFour = cost == 4;

            return BuildRgbaTexture($"Shop card tier {cost}", w, h, TextureWrapMode.Clamp, (x, y) =>
            {
                float px = x + 0.5f, py = y + 0.5f;
                float d = ChamferSignedDistance(px, py, w, h, 6f, 22f, 6f, 22f);
                float alpha = Mathf.Clamp01(0.5f - d);
                if (alpha <= 0.001f) return Color.clear;

                float v = py / h;
                Color c = v < 0.58f
                    ? Color.Lerp(top, mid, v / 0.58f)
                    : Color.Lerp(mid, bot, (v - 0.58f) / 0.42f);

                // Radial spotlight behind portrait
                float dx = (px - w * 0.64f) / (w * 0.62f);
                float dy = (py - h * 0.41f) / (w * 0.62f);
                float spot = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                c = Color.Lerp(c, new Color(glow.r, glow.g, glow.b, 1f), spot * spot * glow.a);

                // Diagonal geometric foil hatch
                float diagStep = isFive ? 32f : 44f;
                float diagDist = Mathf.Abs(Mathf.Repeat(px + py * 0.7f, diagStep) - diagStep * 0.5f);
                if (diagDist < 1.2f)
                {
                    float lineA = isFive ? 0.13f : isFour ? 0.10f : 0.045f;
                    Color hatch = isFive ? new Color(1f, 0.88f, 0.55f) : isFour ? new Color(0.80f, 0.63f, 1f) : Color.white;
                    c = Color.Lerp(c, hatch, lineA * (1f - diagDist / 1.2f));
                }

                // 5-cost diamond crest watermark on left side
                if (isFive)
                {
                    float cx = px - w * 0.25f;
                    float cy = py - h * 0.36f;
                    float manhattan = Mathf.Abs(cx) + Mathf.Abs(cy);
                    if (Mathf.Abs(manhattan - 44f) < 1.6f || Mathf.Abs(manhattan - 28f) < 1.5f)
                        c = Color.Lerp(c, new Color(1f, 0.89f, 0.56f), 0.18f);
                }

                // Top rarity crown bar
                float crownH = isFive ? 7f : 5f;
                if (py < crownH)
                {
                    float u = px / w;
                    Color bar = u < 0.55f
                        ? Color.Lerp(borderBright, accent, u / 0.55f)
                        : Color.Lerp(accent, c, (u - 0.55f) / 0.45f);
                    c = Color.Lerp(c, bar, Mathf.Clamp01(1f - (py - (crownH - 1.5f)) / 1.5f));
                }

                // Crisp chamfered border
                float borderW = isFive ? 3.2f : 2.2f;
                if (d > -borderW)
                {
                    float bMix = Mathf.Clamp01((d + borderW) / 1.2f);
                    c = Color.Lerp(c, border, bMix);
                }

                // 5-cost gilded corner rivets
                if (isFive && ((px < 15f && py < 4f) || (px < 4f && py < 15f) ||
                    (px > w - 15f && py > h - 4f) || (px > w - 4f && py > h - 15f)))
                    c = new Color32(255, 232, 166, 255);

                c.a = alpha;
                return c;
            });
        }

        static Texture2D CreateShopCardScrimTexture(int w, int h) =>
            BuildRgbaTexture("Shop card frosted scrim", w, h, TextureWrapMode.Clamp, (x, y) =>
            {
                float px = x + 0.5f, py = y + 0.5f;
                float d = ChamferSignedDistance(px, py, w, h, 6f, 22f, 6f, 22f);
                float mask = Mathf.Clamp01(0.5f - d);
                if (mask <= 0.001f) return Color.clear;

                float v = py / h;
                if (v < 0.42f) return Color.clear;
                float t = (v - 0.42f) / 0.58f;
                float a = t < 0.42f
                    ? Mathf.Lerp(0f, 0.72f, t / 0.42f)
                    : Mathf.Lerp(0.72f, 0.96f, (t - 0.42f) / 0.58f);
                return new Color(0.043f, 0.059f, 0.090f, a * mask);
            });

        static Texture2D CreateShopCardEmptyTexture(int w, int h) =>
            BuildRgbaTexture("Shop card empty slot", w, h, TextureWrapMode.Clamp, (x, y) =>
            {
                float px = x + 0.5f, py = y + 0.5f;
                float d = ChamferSignedDistance(px, py, w, h, 6f, 22f, 6f, 22f);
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
                float d = ChamferSignedDistance(px, py, w, h, 6f, 22f, 6f, 22f);
                float mask = Mathf.Clamp01(0.5f - d);
                if (mask <= 0.001f) return Color.clear;
                float diag = px / w * 0.7f + py / h * 0.5f;
                float sheen = Mathf.Clamp01(1f - Mathf.Abs(diag - 0.35f) * 2.4f) * 0.16f;
                float edge = d > -3.0f ? 0.32f : 0f;
                return new Color(1f, 0.97f, 0.88f, Mathf.Max(sheen, edge) * mask);
            });

        static Texture2D CreateShopPanelIvoryBezelTexture(int w, int h, bool withHeaderWash) =>
            BuildRgbaTexture(withHeaderWash ? "Shop ivory gold bezel" : "Shop wallet ivory bezel", w, h, TextureWrapMode.Clamp, (x, y) =>
            {
                float px = x + 0.5f, py = y + 0.5f;
                float chamfer = withHeaderWash ? 15f : 18f;
                float d = ChamferSignedDistance(px, py, w, h, 3f, chamfer, 3f, chamfer);
                float mask = Mathf.Clamp01(0.5f - d);
                if (mask <= 0.001f) return Color.clear;

                Color c = Color.Lerp(ShopIvoryTop, ShopIvoryBottom, py / h);
                // Subtle warm paper grain
                int hash = (x * 73856093 ^ y * 19349663) & 31;
                if (hash == 0) c = Color.Lerp(c, new Color(0.51f, 0.44f, 0.33f), 0.07f);
                else if (hash == 1) c = Color.Lerp(c, Color.white, 0.08f);

                // Top header wash (market panel only)
                if (withHeaderWash && py < 34f) c = Color.Lerp(c, FormationPrint.Blue, 0.09f);
                // Top crimson-to-gold filament
                float filH = withHeaderWash ? 2.2f : 4f;
                if (py < filH)
                {
                    float u = px / w;
                    Color fil = u < 0.35f
                        ? Color.Lerp(FormationPrint.Red, new Color32(200, 158, 76, 255), u / 0.35f)
                        : Color.Lerp(new Color32(200, 158, 76, 255), ShopGoldBezel, (u - 0.35f) / 0.65f);
                    c = fil;
                }
                // Outer gold bezel stroke
                float stroke = withHeaderWash ? 1.5f : 2.2f;
                if (d > -stroke) c = Color.Lerp(c, ShopGoldBezel, 0.9f);
                // Corner crimson L-brackets
                float arm = withHeaderWash ? 12f : 14f;
                float thick = withHeaderWash ? 2.2f : 3.2f;
                if ((px < arm && py < thick) || (px < thick && py < arm) ||
                    (px > w - arm && py > h - thick) || (px > w - thick && py > h - arm))
                    c = FormationPrint.Red;

                c.a = mask;
                return c;
            });

        static Texture2D CreateShopDeckWellTexture(int w, int h) =>
            BuildRgbaTexture("Shop obsidian deck well", w, h, TextureWrapMode.Clamp, (x, y) =>
            {
                float px = x + 0.5f, py = y + 0.5f;
                float d = ChamferSignedDistance(px, py, w, h, 3f, 9f, 3f, 9f);
                float mask = Mathf.Clamp01(0.5f - d);
                if (mask <= 0.001f) return Color.clear;
                Color c = Color.Lerp(new Color32(22, 27, 36, 255), ShopObsidianDeck, py / h);
                if (d > -1.3f) c = Color.Lerp(c, ShopGoldBezel, 0.60f);
                c.a = mask;
                return c;
            });

        static Texture2D CreateShopRefreshArrowTexture(int size) =>
            BuildRgbaTexture("Shop refresh arrow icon", size, size, TextureWrapMode.Clamp, (x, y) =>
            {
                int hits = 0;
                const int ss = 4;
                for (int sy = 0; sy < ss; sy++)
                for (int sx = 0; sx < ss; sx++)
                {
                    float px = (x + (sx + 0.5f) / ss) / size * 2f - 1f;
                    float py = (y + (sy + 0.5f) / ss) / size * 2f - 1f;
                    float r = Mathf.Sqrt(px * px + py * py);
                    float ang = Mathf.Atan2(py, px);
                    if (ang < 0) ang += Mathf.PI * 2f;
                    bool onArc = Mathf.Abs(r - 0.56f) <= 0.115f && ang >= 0.42f && ang <= 5.55f;
                    // Arrowhead near top-right of arc
                    bool onHead = false;
                    float ax = px - 0.44f, ay = py + 0.36f;
                    if (ax >= -0.20f && ax <= 0.30f && ay >= -0.26f && ay <= 0.24f)
                    {
                        // Triangle pointing along tangent (~down-right)
                        float u = ax * 0.72f + ay * 0.69f;
                        float v = -ax * 0.69f + ay * 0.72f;
                        onHead = u >= -0.14f && u <= 0.26f && Mathf.Abs(v) <= (0.26f - u) * 0.85f;
                    }
                    if (onArc || onHead) hits++;
                }
                return new Color(1f, 1f, 1f, hits / (float)(ss * ss));
            });

        static Texture2D CreateShopPadlockTexture(int size, bool locked) =>
            BuildRgbaTexture(locked ? "Shop lock closed" : "Shop lock open", size, size, TextureWrapMode.Clamp, (x, y) =>
            {
                int hits = 0;
                const int ss = 3;
                for (int sy = 0; sy < ss; sy++)
                for (int sx = 0; sx < ss; sx++)
                {
                    float u = (x + (sx + 0.5f) / ss) / size;
                    float v = (y + (sy + 0.5f) / ss) / size;
                    // Lock body
                    bool body = u >= 0.24f && u <= 0.76f && v >= 0.48f && v <= 0.86f;
                    // Keyhole cutout
                    float kx = u - 0.5f, ky = v - 0.64f;
                    bool hole = (kx * kx + ky * ky < 0.0028f) || (Mathf.Abs(kx) < 0.025f && v >= 0.64f && v <= 0.75f);
                    // Shackle arc
                    float sx0 = u - 0.5f;
                    float sy0 = v - (locked ? 0.45f : 0.39f);
                    float sr = Mathf.Sqrt(sx0 * sx0 + sy0 * sy0);
                    bool arc = sy0 <= 0f && Mathf.Abs(sr - 0.175f) <= 0.042f && (locked || sx0 < 0.10f);
                    bool leftLeg = Mathf.Abs(u - 0.325f) <= 0.042f && v >= (locked ? 0.44f : 0.38f) && v <= 0.50f;
                    bool rightLeg = locked && Mathf.Abs(u - 0.675f) <= 0.042f && v >= 0.44f && v <= 0.50f;
                    if ((body && !hole) || arc || leftLeg || rightLeg) hits++;
                }
                return new Color(1f, 1f, 1f, hits / (float)(ss * ss));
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

        static Texture2D CreateShopCtaFaceTexture(int w, int h) =>
            BuildRgbaTexture("Shop CTA face", w, h, TextureWrapMode.Clamp, (x, y) =>
            {
                float px = x + 0.5f, py = y + 0.5f;
                float d = ChamferSignedDistance(px, py, w, h, 6f, 20f, 6f, 20f);
                float mask = Mathf.Clamp01(0.5f - d);
                if (mask <= 0.001f) return Color.clear;
                float v = py / h;
                float shade = Mathf.Lerp(1.06f, 0.78f, v);
                // Subtle diagonal specular gloss on left-top
                float diag = px + py * 0.42f;
                if (diag > 20f && diag < 105f) shade += 0.08f;
                // Crisp subtle inner highlight border
                if (d > -2.4f) shade = Mathf.Min(1.22f, shade + 0.16f);
                shade = Mathf.Clamp01(shade);
                return new Color(shade, shade, shade, mask);
            });

        static Texture2D CreateShopCirclePipTexture(int size) =>
            BuildRgbaTexture("Shop odds pip", size, size, TextureWrapMode.Clamp, (x, y) =>
            {
                float px = (x + 0.5f) / size * 2f - 1f;
                float py = (y + 0.5f) / size * 2f - 1f;
                float r = Mathf.Sqrt(px * px + py * py);
                return new Color(1f, 1f, 1f, Mathf.Clamp01((0.76f - r) * 5f));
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
            if (Event.current.type != EventType.Repaint) return;
            Matrix4x4 prevMatrix = GUI.matrix;
            GUIUtility.RotateAroundPivot(45f, center);
            Fill(new Rect(center.x - radius, center.y - radius, radius * 2f, radius * 2f), color);
            GUI.matrix = prevMatrix;
        }

        // Scheme 2 Ivory-Gold Archive Top Header (Title + Integrated Color-Pip Odds + Free Coupon + Close)
        void DrawFormationShopHeaderBar(Rect header)
        {
            float cy = header.y + header.height * 0.5f;
            DrawShopDiamond(new Vector2(header.x + 19f, cy), 4.5f, FormationPrint.Red);
            FormationPrint.Text(new Rect(header.x + 31f, header.y, 70f, header.height), "招募商店", 15, FormationPrint.Ink, true);
            Fill(new Rect(header.x + 101f, header.y + 9f, 1f, 16f), new Color(0.40f, 0.35f, 0.28f, 0.38f));

            // Integrated clickable Recruitment Odds Bar
            var oddsHit = new Rect(header.x + 108f, header.y + 2f, 506f, header.height - 4f);
            TrackFormationUiHover("odds-bar", oddsHit, GUI.enabled);
            bool oddsHovered = GUI.enabled && oddsHit.Contains(Event.current.mousePosition);
            if (oddsHovered)
                DrawTintedTexture(oddsHit, shopPillTexture, new Color(0.20f, 0.28f, 0.37f, 0.10f));

            EconomyLabel(new Rect(header.x + 114f, header.y, 56f, header.height), $"{Shop.Level}级概率", 11, FormationPrint.Blue, true);
            var probabilities = ShopProbabilityUi.FirstDraw(Shop, Shop.Level);
            float px = header.x + 170f;
            for (int i = 0; i < probabilities.Length; i++)
            {
                var tier = ShopTierFor(i + 1);
                var pill = new Rect(px, header.y + 7f, 72f, 20f);
                DrawTintedTexture(pill, shopPillTexture, new Color(0.14f, 0.18f, 0.23f, probabilities[i] > 0 ? 0.10f : 0.05f));
                DrawTintedTexture(new Rect(pill.x + 5f, pill.center.y - 3.5f, 7f, 7f), shopCirclePipTexture,
                    probabilities[i] > 0 ? (Color)tier.Pip : new Color(0.55f, 0.55f, 0.52f, 0.55f));
                EconomyLabel(new Rect(pill.x + 13f, pill.y, 24f, pill.height), $"{i + 1}费", 10,
                    probabilities[i] > 0 ? FormationPrint.Ink : FormationPrint.Muted, true);
                EconomyLabel(new Rect(pill.x + 33f, pill.y, 35f, pill.height), $"{probabilities[i]:0.#}%", 10,
                    probabilities[i] > 0 ? FormationPrint.Muted : new Color(0.50f, 0.46f, 0.40f, 0.6f), true, TextAnchor.MiddleRight);
                px += 76f;
            }
            EconomyLabel(new Rect(px + 2f, header.y, 46f, header.height), "详情 ›", 11,
                oddsHovered ? FormationPrint.Red : FormationPrint.Blue, true);
            if (TraitHit(oddsHit, "查看各等级招募概率及当前库存影响"))
            {
                PlayFormationUiSound(FormationUiSound.Click);
                OpenFormationOdds();
            }

            // Free refresh coupon badge (when coupons available or unlimited)
            if (Shop.UnlimitedGold || Shop.FreeRefreshes > 0)
            {
                var coupon = new Rect(header.xMax - 206f, header.y + 7f, 106f, 20f);
                DrawTintedTexture(coupon, shopPillTexture, new Color(0.20f, 0.28f, 0.37f, 0.15f));
                ApprovedUi.Border(coupon, new Color(0.20f, 0.28f, 0.37f, 0.35f));
                string couponText = Shop.UnlimitedGold ? "试玩 · 免费刷新" : $"免费刷新券 ×{Shop.FreeRefreshes}";
                EconomyLabel(coupon, couponText, 10, FormationPrint.Blue, true, TextAnchor.MiddleCenter);
            }

            // Close Esc button
            var closeRect = new Rect(header.xMax - 90f, header.y + 7f, 78f, 20f);
            bool closeHover = GUI.enabled && closeRect.Contains(Event.current.mousePosition);
            DrawTintedTexture(closeRect, shopPillTexture, closeHover
                ? new Color(0.57f, 0.50f, 0.40f, 0.34f)
                : new Color(0.57f, 0.50f, 0.40f, 0.22f));
            EconomyLabel(closeRect, "收起  Esc", 11, closeHover ? FormationPrint.Red : FormationPrint.Ink, true, TextAnchor.MiddleCenter);
            if (GUI.Button(closeRect, new GUIContent(string.Empty, "关闭招募商店"), GUIStyle.none))
                SetMarketVisible(false);

            Fill(new Rect(header.x + 12f, header.yMax - 1f, header.width - 24f, 1f), new Color(0.57f, 0.50f, 0.40f, 0.45f));
        }

        // Scheme 2 Right Action Console (Hero Crimson Chamfered Refresh CTA + Lock + Micro Hint)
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
                // Metallic pressed lip (fixed beneath moving button face for tactile press depth!)
                var lipRect = new Rect(refreshRect.x, refreshRect.y + 3f, refreshRect.width, refreshRect.height);
                Color lipColor = !canRefresh ? new Color32(42, 46, 54, 255)
                    : (isFree || isFreeFlash) ? ShopFreeBlueLip : ShopCrimsonLip;
                DrawTintedTexture(lipRect, shopButtonMaskTexture, lipColor);

                var faceRect = new Rect(refreshRect.x, refreshRect.y + 2f * press, refreshRect.width, refreshRect.height);

                // Main CTA face (single-pass chamfered gradient + gloss + highlight edge)
                Color faceColor = !canRefresh ? new Color32(84, 90, 102, 255)
                    : (isFree || isFreeFlash)
                        ? (refreshHover ? new Color32(108, 192, 255, 255) : ShopFreeBlueTop)
                        : (refreshHover ? ShopCrimsonHoverTop : ShopCrimsonTop);
                DrawTintedTexture(faceRect, shopRefreshButtonGradient, faceColor);

                // Click highlight sweep across button
                if (btnP > 0f && btnP < 0.85f)
                {
                    GUI.BeginGroup(faceRect);
                    float bx = -36f + (btnP / 0.85f) * (faceRect.width + 72f);
                    DrawTintedTexture(new Rect(bx - 28f, -6f, 56f, faceRect.height + 12f),
                        shopSweepBeamTexture, new Color(1f, 0.97f, 0.89f, 0.50f));
                    GUI.EndGroup();
                }

                // Keycap hint [D]
                var keyRect = new Rect(faceRect.xMax - 22f, faceRect.y + 5f, 15f, 14f);
                Fill(keyRect, new Color(1f, 1f, 1f, 0.20f));
                EconomyLabel(keyRect, "D", 9, FormationPreparationPalette.PaperLight, true, TextAnchor.MiddleCenter);

                // Rotating refresh arrow icon (single clean pivot, never clipped!)
                var iconCenter = new Vector2(faceRect.x + 34f, faceRect.y + 23f);
                Matrix4x4 iconPrev = GUI.matrix;
                float rotDeg = elapsed < 0.8f ? ShopEaseOutCubic(btnP) * 360f : 0f;
                GUIUtility.RotateAroundPivot(rotDeg, iconCenter);
                DrawTintedTexture(new Rect(iconCenter.x - 10.5f, iconCenter.y - 10.5f, 21f, 21f), shopRefreshIconTexture,
                    canRefresh ? FormationPreparationPalette.PaperLight : new Color(0.82f, 0.84f, 0.88f, 0.65f));
                GUI.matrix = iconPrev;

                // Bold CTA label
                EconomyLabel(new Rect(faceRect.x + 50f, faceRect.y + 11f, 62f, 24f), "刷新", 16,
                    canRefresh ? FormationPreparationPalette.PaperLight : new Color(0.84f, 0.86f, 0.90f, 0.72f), true);

                // Recessed price strip inside button
                var pricePill = new Rect(faceRect.x + 11f, faceRect.yMax - 25f, faceRect.width - 22f, 19f);
                DrawTintedTexture(pricePill, shopPillTexture, new Color(0.09f, 0.04f, 0.03f, 0.40f));
                if (isFree)
                {
                    string freeLabel = Shop.UnlimitedGold ? "免费刷新" : $"免费券 ×{Shop.FreeRefreshes}";
                    EconomyLabel(pricePill, freeLabel, 11, new Color32(228, 244, 255, 255), true, TextAnchor.MiddleCenter);
                }
                else
                {
                    DrawFormationCoin(new Rect(pricePill.x + 21f, pricePill.y + 3f, 13f, 13f));
                    EconomyLabel(new Rect(pricePill.x + 38f, pricePill.y, pricePill.width - 42f, pricePill.height),
                        $"{Shop.RefreshPrice} 金币", 12, ShopWarmGoldLight, true);
                }
            }

            if (GUI.Button(refreshRect, new GUIContent(string.Empty, "返还未购买商品，再按当前牌库刷新 [D]"), GUIStyle.none))
                RefreshMarket();

            // Secondary Lock Button
            var lockRect = new Rect(refreshRect.x, refreshRect.yMax + 7f, refreshRect.width, 30f);
            GUI.enabled = trayEnabled && CanTrade;
            TrackFormationUiHover("shop-lock", lockRect, GUI.enabled);
            bool lockHover = GUI.enabled && lockRect.Contains(Event.current.mousePosition);
            if (Event.current.type == EventType.Repaint)
            {
                Color lockBg = Shop.Locked ? ShopLockedBlue
                    : lockHover ? new Color32(223, 206, 174, 255) : new Color32(213, 194, 160, 255);
                DrawTintedTexture(lockRect, shopPillTexture, lockBg);
                ApprovedUi.Border(lockRect, Shop.Locked ? ShopLockedEdge : new Color(0.62f, 0.54f, 0.41f, 0.85f));
                Color lockInk = Shop.Locked ? new Color32(226, 242, 255, 255) : FormationPrint.Blue;
                DrawTintedTexture(new Rect(lockRect.x + 15f, lockRect.y + 6f, 18f, 18f),
                    Shop.Locked ? shopLockClosedTexture : shopLockOpenTexture, lockInk);
                EconomyLabel(new Rect(lockRect.x + 36f, lockRect.y, lockRect.width - 40f, lockRect.height),
                    Shop.Locked ? "已锁定 · 解锁" : "锁定商店", 11, lockInk, true);
            }
            if (GUI.Button(lockRect, new GUIContent(string.Empty, "锁定后过节点不自动刷新商店"), GUIStyle.none))
            {
                bool nextLocked = !Shop.Locked;
                Session.SetLocked(nextLocked);
                PlayFormationUiSound(nextLocked ? FormationUiSound.ShopLock : FormationUiSound.ShopUnlock);
            }

            // Compact bottom hint eliminating dead space
            EconomyLabel(new Rect(refreshRect.x - 2f, lockRect.yMax + 3f, refreshRect.width + 4f, 15f),
                Shop.Locked ? "下节点保留当前阵容" : "按 D 快捷连刷 · 点击买卡", 9, FormationPrint.Muted, false, TextAnchor.MiddleCenter);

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

        // Scheme 2 Redesigned Contract Card Face
        void DrawRedesignedOfferCard(Rect card, ShopOfferSnapshot? snapshot, bool hovered, bool pressed, float upgradeReveal)
        {
            if (!snapshot.HasValue)
            {
                DrawTintedTexture(card, shopCardEmptyTexture, Color.white);
                EconomyLabel(card, "已招募", 11, new Color(0.67f, 0.70f, 0.76f, 0.55f), false, TextAnchor.MiddleCenter);
                return;
            }

            var offer = snapshot.Value;
            var tier = ShopTierFor(offer.Cost);
            bool isFive = offer.Cost >= 5;

            // Subtle hover lift
            Rect drawRect = hovered && !offer.Unaffordable
                ? new Rect(card.x, card.y - (pressed ? 0.5f : 2.5f), card.width, card.height)
                : card;

            // 1. Chamfered tiered prestige backdrop
            int tierIndex = Mathf.Clamp(offer.Cost - 1, 0, shopTierCardBackgrounds.Length - 1);
            DrawTintedTexture(drawRect, shopTierCardBackgrounds[tierIndex], Color.white);

            // 2. Subtle owned brushed finish
            if (offer.Owned && formationOwnedFinish != null)
            {
                Color prev = GUI.color;
                GUI.color = new Color(1f, 0.96f, 0.85f, 0.55f);
                var finish = new Rect(drawRect.x + 2f, drawRect.y + 3f, drawRect.width - 12f, drawRect.height * 0.56f);
                GUI.DrawTextureWithTexCoords(finish, formationOwnedFinish,
                    new Rect(0f, 0f, finish.width / 14f, finish.height * 1.2f / 14f));
                GUI.color = prev;
            }

            // 3. Full-bleed character portrait clipped cleanly to card
            GUI.BeginGroup(drawRect);
            try
            {
                DrawFormationPortrait(new Rect(drawRect.width * 0.28f, 4f, drawRect.width * 0.70f, drawRect.height - 10f), offer.Id);
            }
            finally
            {
                GUI.EndGroup();
            }

            // 4. Smooth bottom frosted obsidian scrim (portrait breathes naturally!)
            DrawTintedTexture(drawRect, shopCardScrimTexture, Color.white);
            // Bottom tier accent hairline
            Fill(new Rect(drawRect.x + 10f, drawRect.yMax - 2.5f, drawRect.width * 0.62f, 2f), tier.Accent);

            // 5. 5-cost subtle slow moving top crown shimmer
            if (isFive)
            {
                float sh = Mathf.Repeat(Time.unscaledTime * 0.45f, 1.6f) - 0.3f;
                GUI.BeginGroup(new Rect(drawRect.x, drawRect.y, drawRect.width - 11f, 4f));
                DrawTintedTexture(new Rect(sh * drawRect.width - 28f, 0f, 56f, 4f),
                    shopSweepBeamTexture, new Color(1f, 0.98f, 0.86f, 0.85f));
                GUI.EndGroup();
            }

            // 6. Top-left Recommendation Ribbon & Owned Badge (stacked cleanly, zero face overlap)
            float leftBadgeY = drawRect.y + 7f;
            if (offer.Recommendation > 0)
            {
                var recRect = new Rect(drawRect.x + 6f, leftBadgeY, 50f, 15f);
                DrawTintedTexture(recRect, shopPillTexture, offer.Recommendation == 2 ? ShopRecCoreBg : ShopRecEarlyBg);
                EconomyLabel(recRect, offer.Recommendation == 2 ? "成型推荐" : "过渡推荐", 9, ShopRecInk, true, TextAnchor.MiddleCenter);
                leftBadgeY += 18f;
            }
            if (offer.Owned)
            {
                var ownedRect = new Rect(drawRect.x + 6f, leftBadgeY, 44f, 14f);
                DrawTintedTexture(ownedRect, shopPillTexture, new Color(0.06f, 0.08f, 0.12f, 0.82f));
                ApprovedUi.Border(ownedRect, new Color(0.96f, 0.79f, 0.41f, 0.62f));
                EconomyLabel(ownedRect, "◆ 持有", 9, ShopWarmGoldLight, true, TextAnchor.MiddleCenter);
            }

            // 7. Top-right recessed Price Plate
            var pricePlate = new Rect(drawRect.xMax - 48f, drawRect.y + 6f, 42f, 21f);
            DrawTintedTexture(pricePlate, shopPillTexture, offer.Unaffordable
                ? new Color(0.28f, 0.08f, 0.10f, 0.90f)
                : new Color(0.05f, 0.07f, 0.10f, 0.86f));
            DrawFormationCoin(new Rect(pricePlate.x + 5f, pricePlate.y + 4f, 13f, 13f));
            Color priceColor = offer.Unaffordable ? new Color32(255, 135, 135, 255)
                : isFive ? new Color32(255, 230, 163, 255) : new Color32(246, 242, 233, 255);
            EconomyLabel(new Rect(pricePlate.x + 18f, pricePlate.y - 1f, 20f, pricePlate.height + 1f),
                offer.Price.ToString(), 14, priceColor, true, TextAnchor.MiddleRight);

            // 8. Character Name
            int nameSize = offer.Name.Length > 7 ? 12 : 14;
            var nameRect = new Rect(drawRect.x + 9f, drawRect.yMax - 40f, drawRect.width - 18f, 19f);
            EconomyLabel(new Rect(nameRect.x + 0.8f, nameRect.y + 0.8f, nameRect.width, nameRect.height),
                offer.Name, nameSize, new Color(0f, 0f, 0f, 0.68f), true);
            EconomyLabel(nameRect, offer.Name, nameSize,
                isFive ? new Color32(255, 240, 194, 255) : new Color32(245, 246, 250, 255), true);

            // 9. Individual Trait Micro-Pills (with active synergy gold dot!)
            DrawOfferTraitPills(new Rect(drawRect.x + 8f, drawRect.yMax - 20f, drawRect.width - 14f, 15f), offer.Traits);

            // 10. Unaffordable / Full Bench clean veil
            if (offer.Unaffordable)
            {
                DrawTintedTexture(drawRect, shopCardSolidMask, new Color(0.05f, 0.06f, 0.08f, 0.56f));
                var statusPill = new Rect(drawRect.center.x - 33f, drawRect.center.y - 11f, 66f, 21f);
                DrawTintedTexture(statusPill, shopPillTexture, new Color(0.17f, 0.06f, 0.08f, 0.92f));
                ApprovedUi.Border(statusPill, new Color(0.94f, 0.40f, 0.40f, 0.65f));
                EconomyLabel(statusPill, offer.UnavailableLabel, 10, new Color32(255, 168, 168, 255), true, TextAnchor.MiddleCenter);
            }

            // 11. Hover specular sheen & bright chamfered edge
            if (hovered && !offer.Unaffordable)
            {
                DrawTintedTexture(drawRect, shopCardHoverTexture, Color.white);
                DrawTintedTexture(drawRect, shopCardBorderMask, tier.BorderBright);
            }

            // 12. Upgrade golden border sweep & floating stars (with smooth reveal)
            if (offer.UpgradeStars > 0 && upgradeReveal > 0.01f)
                DrawRedesignedOfferUpgrade(drawRect, offer.UpgradeStars, pressed, upgradeReveal);
        }

        void DrawOfferTraitPills(Rect area, string[] traits)
        {
            if (traits == null || traits.Length == 0) return;
            float x = area.x;
            for (int i = 0; i < traits.Length; i++)
            {
                string trait = traits[i];
                if (string.IsNullOrEmpty(trait)) continue;
                bool active = Model != null && Model.ActiveSynergies != null &&
                    Model.ActiveSynergies.TryGetValue(trait, out int tier) && tier > 0;
                float width = Mathf.Clamp(trait.Length * 10.5f + 14f, 34f, 68f);
                if (x + width > area.xMax) break;
                var pill = new Rect(x, area.y, width, area.height);
                DrawTintedTexture(pill, shopPillTexture, active
                    ? new Color(0.91f, 0.73f, 0.33f, 0.20f)
                    : new Color(1f, 1f, 1f, 0.09f));
                DrawTintedTexture(new Rect(pill.x + 4f, pill.center.y - 2.2f, 4.4f, 4.4f), shopCirclePipTexture,
                    active ? ShopWarmGold : new Color32(126, 138, 158, 255));
                EconomyLabel(new Rect(pill.x + 10f, pill.y, pill.width - 11f, pill.height), trait, 9,
                    active ? ShopWarmGoldLight : new Color32(203, 211, 223, 255), active);
                x += width + 3f;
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
            float centerY = card.y + 12.5f - 3.5f * Mathf.Cos(floatPhase);
            float glow = 0.5f + 0.5f * Mathf.Cos(floatPhase - 0.35f);
            float startX = card.center.x - (stars - 1) * spacing * 0.5f;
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
