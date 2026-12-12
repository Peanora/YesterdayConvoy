using System;
using UnityEngine;

namespace YesterdayConvoy
{
    public sealed partial class FormationBattleController
    {
        void DrawCommanderWorldEffects()
        {
            if (PvpModeActive || !CombatViewActive || FormationBattleOpeningActive || Model?.HasCommander != true || lineMaterial == null)
                return;

            lineMaterial.SetPass(0);
            GL.PushMatrix();
            GL.MultMatrix(Matrix4x4.identity);

            // 1. Aiming Reticle on 60° board plane
            if (commanderAimSlot != 0 && commanderAimBoardValid)
            {
                var def = Model.CommanderDef;
                float radius = commanderAimSlot == 1 ? def.QRadius : def.ERadius;
                if (commanderAimSlot == 1 && def.Id == FormationCommanderId.Priestess && Model.CommanderTier >= 3) radius = 3.2f;
                if (radius <= 0.1f) radius = 1.1f;

                Color c = def.AccentColor;
                DrawCommanderGroundDiamond(commanderAimBoardCell, radius, new Color(c.r, c.g, c.b, 0.22f), new Color(c.r, c.g, c.b, 0.92f));
                DrawCommanderGroundCircle(commanderAimBoardCell, radius * 0.72f, new Color(0.95f, 0.85f, 0.58f, 0.65f), 28);
            }

            // 2. Active Commander Spell Effects
            foreach (var fx in Model.CommanderEffects)
            {
                double total = Math.Max(0.1, fx.EndsAt - fx.StartedAt);
                float t = Mathf.Clamp01((float)((Model.Clock - fx.StartedAt) / total));
                float alpha = t < 0.12f ? t / 0.12f : (t > 0.75f ? (1f - t) / 0.25f : 1f);
                var c = fx.Color;

                if (fx.Kind == "sw999_beam" || fx.Kind == "theresia_e")
                {
                    GL.Begin(GL.LINES);
                    GL.Color(new Color(c.r, c.g, c.b, alpha * 0.92f));
                    Vector3 from = WorldPoint(fx.Origin) + Vector3.up * 0.65f;
                    Vector3 to = WorldPoint(fx.Target) + Vector3.up * 0.45f;
                    GL.Vertex(from); GL.Vertex(to);
                    GL.Vertex(from + Vector3.up * 0.08f); GL.Vertex(to + Vector3.up * 0.08f);
                    GL.End();
                }
                else if (fx.Kind == "vertin_e")
                {
                    // Reverse-falling golden rain streaks across the board
                    GL.Begin(GL.LINES);
                    GL.Color(new Color(0.94f, 0.80f, 0.44f, alpha * 0.78f));
                    for (int i = 0; i < 24; i++)
                    {
                        float rx = 6f + (i * 1.7f) % 15f;
                        float ry = (i * 2.3f) % 7.5f;
                        float lift = ((float)Model.Clock * 3.5f + i * 0.37f) % 2.4f;
                        var p0 = WorldPoint(new Vector2(rx, ry)) + Vector3.up * lift;
                        GL.Vertex(p0);
                        GL.Vertex(p0 + Vector3.up * 0.55f);
                    }
                    GL.End();
                }
                else
                {
                    float r = Mathf.Max(0.8f, fx.Radius) * (0.85f + 0.15f * Mathf.Sin(t * Mathf.PI));
                    DrawCommanderGroundDiamond(fx.Origin, r, new Color(c.r, c.g, c.b, alpha * 0.20f), new Color(c.r, c.g, c.b, alpha * 0.88f));
                    DrawCommanderGroundCircle(fx.Origin, r * 0.65f, new Color(1f, 0.94f, 0.80f, alpha * 0.55f), 24);
                }
            }

            GL.PopMatrix();
        }

        void DrawCommanderGroundDiamond(Vector2 center, float radius, Color fill, Color outline)
        {
            Vector3 p0 = WorldPoint(center + new Vector2(0, radius)) + Vector3.up * 0.045f;
            Vector3 p1 = WorldPoint(center + new Vector2(radius, 0)) + Vector3.up * 0.045f;
            Vector3 p2 = WorldPoint(center + new Vector2(0, -radius)) + Vector3.up * 0.045f;
            Vector3 p3 = WorldPoint(center + new Vector2(-radius, 0)) + Vector3.up * 0.045f;

            GL.Begin(GL.QUADS);
            GL.Color(fill);
            GL.Vertex(p0); GL.Vertex(p1); GL.Vertex(p2); GL.Vertex(p3);
            GL.End();

            GL.Begin(GL.LINES);
            GL.Color(outline);
            GL.Vertex(p0); GL.Vertex(p1);
            GL.Vertex(p1); GL.Vertex(p2);
            GL.Vertex(p2); GL.Vertex(p3);
            GL.Vertex(p3); GL.Vertex(p0);
            GL.End();
        }

        void DrawCommanderGroundCircle(Vector2 center, float radius, Color outline, int segs)
        {
            GL.Begin(GL.LINES);
            GL.Color(outline);
            for (int i = 0; i < segs; i++)
            {
                float a0 = 2f * Mathf.PI * i / segs;
                float a1 = 2f * Mathf.PI * (i + 1) / segs;
                Vector3 v0 = WorldPoint(center + new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * radius) + Vector3.up * 0.05f;
                Vector3 v1 = WorldPoint(center + new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * radius) + Vector3.up * 0.05f;
                GL.Vertex(v0); GL.Vertex(v1);
            }
            GL.End();
        }

        void DrawCommanderWorldLabels()
        {
            if (PvpModeActive || !CombatViewActive || FormationBattleOpeningActive || Model?.HasCommander != true || Event.current.type != EventType.Repaint)
                return;

            // Ally tags: Vertin Rank II/III & Haimao HOTFIX
            foreach (var u in Model.Units)
            {
                if (!u.Enabled || !u.Alive) continue;
                int rank = Model.CommanderVertinRank(u);
                bool hotfix = Model.CommanderHasHotfixBuff(u);
                if (rank <= 0 && !hotfix) continue;

                var screen = CellScreen(u.Position);
                if (rank > 0)
                {
                    var badge = new Rect(screen.x - 20, screen.y - 84, 40, 16);
                    Fill(badge, new Color(0.14f, 0.18f, 0.24f, 0.92f));
                    ApprovedUi.Border(badge, FormationHudChrome.WarmGold);
                    GUI.Label(badge, rank >= 2 ? "III阶" : "II阶",
                        approvedShop.LoopText(10, TextAnchor.MiddleCenter, FormationHudChrome.WarmGold, 700));
                }
                if (hotfix)
                {
                    var badge = new Rect(screen.x - 28, screen.y - 102, 56, 16);
                    Fill(badge, new Color(0.78f, 0.22f, 0.16f, 0.94f));
                    ApprovedUi.Border(badge, FormationHudChrome.WarmGold);
                    GUI.Label(badge, "HOTFIX",
                        approvedShop.LoopText(10, TextAnchor.MiddleCenter, Color.white, 700));
                }
            }

            // Defender tags: Fairy orange stagger bar, Priestess Analyzed, Haimao NERFED
            foreach (var d in Model.Defenders)
            {
                if (!d.Alive) continue;
                var screen = CellScreen(d.Position);

                if (Model.CommanderId == FormationCommanderId.PhaethonFairy)
                {
                    bool staggered = Model.CommanderDefenderIsStaggered(d);
                    float ratio = staggered ? 1f : Model.CommanderDefenderStaggerRatio(d);
                    if (ratio > 0.01f || staggered)
                    {
                        var bar = new Rect(screen.x - 22, screen.y - 68, 44, 5);
                        Fill(bar, new Color(0.08f, 0.10f, 0.14f, 0.88f));
                        Fill(new Rect(bar.x + 1, bar.y + 1, (bar.width - 2) * ratio, bar.height - 2),
                            staggered ? new Color32(255, 88, 52, 255) : new Color32(246, 164, 56, 255));
                        if (staggered)
                            GUI.Label(new Rect(screen.x - 24, screen.y - 84, 48, 15), "失衡!",
                                approvedShop.LoopText(10, TextAnchor.MiddleCenter, new Color32(255, 132, 72, 255), 700));
                    }
                }

                if (Model.CommanderHasAnalyzedMark(d))
                {
                    var tag = new Rect(screen.x - 20, screen.y - 84, 40, 15);
                    Fill(tag, new Color(0.08f, 0.16f, 0.24f, 0.92f));
                    ApprovedUi.Border(tag, FormationHudChrome.TechCyan);
                    GUI.Label(tag, "解析", approvedShop.LoopText(10, TextAnchor.MiddleCenter, FormationHudChrome.TechCyan, 700));
                }

                if (Model.CommanderHasNerfedDebuff(d))
                {
                    var tag = new Rect(screen.x - 28, screen.y - 84, 56, 15);
                    Fill(tag, new Color(0.24f, 0.28f, 0.34f, 0.94f));
                    ApprovedUi.Border(tag, new Color(0.75f, 0.80f, 0.86f, 0.85f));
                    GUI.Label(tag, "NERFED", approvedShop.LoopText(10, TextAnchor.MiddleCenter, Color.white, 700));
                }
            }
        }
    }
}
