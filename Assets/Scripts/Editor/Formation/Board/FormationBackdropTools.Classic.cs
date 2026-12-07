using UnityEngine;

namespace YesterdayConvoy.Editor
{
    public static partial class FormationBackdropTools
    {
        static void Canyon(Backdrop b)
        {
            // Subtle warm turquoise-jade gorge water mist near the river surface + crisp sedimentary cliff AO
            b.SetAtmosphere(new Atmosphere
            {
                FogRgb = 0x5C847C, FogBottomY = -1.65f, FogTopY = -.25f, FogStrength = 0.24f,
                AoBottomY = -.90f, AoTopY = 1.2f, AoStrength = 0.28f,
                Wetness = 0f, PuddleScale = 0.14f, PuddleRgb = 0x3A746A
            });

            // Dramatic terraced stratified ochre sandstone cliffs (dual Side-Strata + Sunlit Top-Cap — ZERO wallpaper tiling!)
            var mesas = new[]
            {
                (-16.0f, 6.6f, 9.2f, 1.85f), (-10.1f, 6.7f, 8.9f, 2.25f),
                (-4.5f, 7.1f, 8.4f, 2.65f),  (1.1f, 6.7f, 8.4f, 1.85f),
                (6.8f, 6.5f, 8.9f, 2.15f),   (12.2f, 7.0f, 8.2f, 1.75f),
                (16.6f, 8.8f, 6.4f, 1.55f)
            };
            for (int i = 0; i < mesas.Length; i++)
            {
                var (x, z, width, height) = mesas[i];
                float yaw = -4f + (i % 4) * 2.5f;
                b.Rock("Waterline sandstone shelf", new Vector3(x + .15f, -.42f, z - .72f),
                    new Vector3(width * 1.10f, .92f, 3.35f), 0xC6A27C, "Stone", yaw: yaw, seed: 101 + i,
                    topSkin: "Cap", topRgb: 0xDFBD92, worldScale: .22f, castShadow: true);
                b.Rock("Stratified sandstone buttress", new Vector3(x, height * .42f - .20f, z),
                    new Vector3(width, height, 3.72f), 0xDFB88C, "Stone", yaw: yaw, seed: 131 + i,
                    topSkin: "Cap", topRgb: 0xEED0A2, worldScale: .24f, castShadow: true);
                b.Rock("Upper sunlit sandstone terrace", new Vector3(x - .22f, height * .84f, z + .24f),
                    new Vector3(width * .84f, .62f, 3.30f), 0xE6C296, "Stone", yaw: yaw + 3f, seed: 161 + i,
                    topSkin: "Cap", topRgb: 0xF4D9AD, worldScale: .23f, castShadow: true);
                b.Rock("Cliffside talus scree mound", new Vector3(x + .96f, -.36f, z - 1.92f),
                    new Vector3(2.85f, .66f, 1.18f), 0xCFA87E, "Stone", yaw: -16 + i * 4, seed: i + 29,
                    topSkin: "Cap", topRgb: 0xE5C69A, worldScale: .30f, castShadow: true);
            }

            // Upper-left cliffside weathered timber geological survey walkway
            b.ArchBox("Left cliff timber survey walkway", new Vector3(-11.2f, 1.52f, 5.15f), new Vector3(6.8f, .14f, .95f),
                "Metal", 0xD8C2A8, 3f, 1f, yaw: -6f, castShadow: true);
            for (int brace = -2; brace <= 2; brace++)
                b.Tube("Timber walkway cliff strut", new Vector3(-11.2f + brace * 1.5f, .62f, 5.55f),
                    new Vector3(-11.2f + brace * 1.5f, 1.48f, 4.78f), .055f, 0x7A5E45, "Metal");

            // Water-polished river boulders along the animated jade river banks
            var riverStones = new[]
            {
                (-13.6f, 2.4f, 1.95f), (-15.8f, -.6f, 1.50f), (-8.3f, -6.25f, 2.35f),
                (-2.1f, -6.85f, 1.50f), (2.1f, -6.25f, 1.90f), (6.2f, -6.6f, 1.48f),
                (12.6f, -6.3f, 1.62f), (13.8f, -1.3f, 1.50f), (17.0f, -1.8f, 1.62f),
                (19.8f, -.7f, 1.34f), (16.1f, 4.0f, 1.28f)
            };
            for (int i = 0; i < riverStones.Length; i++)
            {
                var (x, z, size) = riverStones[i];
                b.Rock("Weathered sandstone river boulder", new Vector3(x, -.52f, z),
                    new Vector3(size, size * .58f, size * .78f), i % 2 == 0 ? 0xD4AE82u : 0xBC9870u, "Wall",
                    yaw: 24 - 9 * i, seed: i + 67, topSkin: "Cap", topRgb: 0xE6C698, worldScale: .34f, castShadow: true);
            }

            // Prominent east sandstone survey promontory with rusty gantry crane & corrugated survey shelter
            b.Rock("East survey promontory lower cliff", new Vector3(18.25f, .52f, 3.25f),
                new Vector3(5.45f, 3.05f, 4.40f), 0xDAB286, "Stone", yaw: 12f, seed: 225,
                topSkin: "Cap", topRgb: 0xEED0A2, worldScale: .25f, castShadow: true);
            b.Rock("East survey promontory upper bench", new Vector3(18.30f, 2.08f, 3.40f),
                new Vector3(4.68f, .56f, 3.68f), 0xE2BC90, "Stone", yaw: 12f, seed: 237,
                topSkin: "Cap", topRgb: 0xF2D6AA, worldScale: .25f, castShadow: true);

            b.ArchBox("Timber surveying platform deck", new Vector3(18.34f, 2.44f, 3.33f), new Vector3(2.90f, .14f, 1.62f),
                "Metal", 0xD2BEAA, 2f, 1f, castShadow: true);
            b.ArchBox("Corrugated survey shelter cabin", new Vector3(19.14f, 2.94f, 3.62f), new Vector3(1.04f, .90f, .76f),
                "Metal", 0xCFC8BA, 1.2f, 1f, castShadow: true);
            b.Gable("Survey shelter pitched iron roof", new Vector3(19.14f, 3.52f, 3.62f), new Vector3(1.22f, .28f, .90f),
                0xA89E90, "Metal", castShadow: true);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = 17.58f + side * .84f;
                b.Box("Rusty survey gantry upright", new Vector3(x, 3.26f, 3.03f), new Vector3(.11f, 1.66f, .14f), 0x8A5E3E, "Metal", castShadow: true);
                b.Tube("Survey gantry diagonal strut", new Vector3(x, 2.50f, 3.54f), new Vector3(x, 3.98f, 3.03f), .028f, 0x8A5E3E, "Metal");
            }
            b.Box("Survey gantry crossbeam", new Vector3(17.58f, 4.06f, 3.03f), new Vector3(1.88f, .14f, .15f), 0x8A5E3E, "Metal", castShadow: true);
            b.Tube("Survey cable", new Vector3(17.58f, 4.02f, 3.03f), new Vector3(17.58f, 3.12f, 3.03f), .024f, 0x6B5A48);
            b.Box("Suspended survey probe", new Vector3(17.58f, 3.10f, 3.03f), new Vector3(.18f, .20f, .18f), 0xC49A5E, "Metal", metallic: .5f, gloss: .4f);
        }

        static void Street(Backdrop b)
        {
            // Warm late-afternoon Siracusan architectural depth + gentle alley shadow AO
            b.SetAtmosphere(new Atmosphere
            {
                FogRgb = 0x9C9284, FogBottomY = -1.25f, FogTopY = .35f, FogStrength = 0.16f,
                AoBottomY = -.45f, AoTopY = 1.25f, AoStrength = 0.26f,
                Wetness = 0f, PuddleScale = 0.14f, PuddleRgb = 0x8E8678
            });

            // Worn European cobblestone & flagstone plaza exterior apron
            b.Box("Siracusan flagstone & cobblestone apron", new Vector3(0f, -.36f, -.9f),
                new Vector3(60f, .20f, 36f), 0xDDD4C8, "Ground", worldScale: .20f, castShadow: false);

            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 13.0f;
                b.ArchBox("Cobbled side alley pavement", new Vector3(x, -.20f, .11f), new Vector3(3.55f, .18f, 17.6f),
                    "Ground", 0xD6CCC0, 1.5f, 6f, castShadow: false);
                b.BevelBox("Alley dressed limestone curb", new Vector3(side * 12.02f, -.10f, .11f), new Vector3(.28f, .14f, 16.8f),
                    0xCFC5B4, "Stone", castShadow: true);
                b.BevelBox("Townhouse limestone doorstep strip", new Vector3(side * 15.16f, -.12f, .26f), new Vector3(.56f, .20f, 15.0f),
                    0xDDD1BE, "Stone", castShadow: true);
                for (int i = 0; i < 3; i++)
                {
                    float z = -.85f + 4.55f * (i - 1);
                    Facade(side * 16.48f, z, 4.32f, 2.75f + .26f * (i % 2), 2.30f,
                        side * 90f, i == 1 ? 0xE6DDD0u : 0xEFE7DAu, i != 0);
                    b.Box("Cast-iron alley drain grate", new Vector3(side * (12.52f + .24f * i), -.095f, z + 1.28f),
                        new Vector3(.26f, .02f, .44f), 0x454340, "Metal");
                }
            }
            for (int i = 0; i < 7; i++)
            {
                float x = -15.0f + i * 5.05f;
                Facade(x, 7.52f + .24f * (i % 2), 4.52f, 3.02f + .34f * (i % 3), 2.65f,
                    0f, i % 3 == 1 ? 0xF2E9DBu : 0xE8DFD2u, i % 2 == 0);
            }

            void Facade(float x, float z, float width, float height, float depth, float yaw, uint tint, bool doorway)
            {
                var origin = new Vector3(x, -.18f, z);
                var turn = Quaternion.Euler(0, yaw, 0);
                Vector3 Pt(float u, float y, float d) => origin + turn * new Vector3(u, y, d);
                float front = -depth * .5f;

                // UV-mapped classical Siracusan limestone townhouse facade (real painted shutters, moldings & windows!)
                b.ArchBox("Siracusan limestone townhouse", Pt(0, height * .5f, 0), new Vector3(width, height, depth),
                    "Wall", tint, 1.5f, 1f, yaw, castShadow: true);
                b.BevelBox("Dressed limestone base plinth", Pt(0, .18f, front - .06f), new Vector3(width + .16f, .32f, .18f),
                    0xD2C6B4, "Stone", yaw, castShadow: true);
                b.BevelBox("Limestone projecting cornice", Pt(0, height - .03f, 0), new Vector3(width + .28f, .16f, depth + .24f),
                    0xDFD3C0, "Stone", yaw, castShadow: true);
                b.Gable("Muted terracotta barrel-tile roof", Pt(0, height + .26f, 0), new Vector3(width + .38f, .64f, depth + .32f),
                    0xE8D4C8, "Roof", yaw, castShadow: true);
                b.BevelBox("Weathered brick chimney", Pt(-width * .32f, height + .58f, .16f), new Vector3(.40f, .68f, .46f),
                    0xC8B4A0, "Stone", yaw, castShadow: true);
                b.BevelBox("Chimney stone cap", Pt(-width * .32f, height + .94f, .16f), new Vector3(.50f, .12f, .56f),
                    0xDED2BE, "Stone", yaw, castShadow: true);

                if (!doorway) return;
                b.Arch("Limestone arched entrance surround", Pt(0, .05f, front - .10f), .94f, 1.66f, .20f, .14f, 0xE0D4C0, "Stone", yaw);
                b.BevelBox("Worn stone doorstep", Pt(0, .06f, front - .18f), new Vector3(1.12f, .14f, .34f), 0xD8CCB8, "Stone", yaw);
                b.Glow("Warm wrought-iron wall lantern", Pt(.68f, 1.32f, front - .20f), new Vector3(.12f, .20f, .11f), 0xFFC26A, yaw);
                b.Tube("Wrought-iron lantern arm", Pt(.68f, 1.54f, front - .01f), Pt(.68f, 1.44f, front - .20f), .022f, 0x3D3A35);
            }
        }

        static void Hall(Backdrop b)
        {
            // Deep solemn Leithanien cathedral undercroft height fog + rich dark-granite AO
            b.SetAtmosphere(new Atmosphere
            {
                FogRgb = 0x232830, FogBottomY = -4.2f, FogTopY = -1.1f, FogStrength = 0.58f,
                AoBottomY = -3.6f, AoTopY = .85f, AoStrength = 0.34f,
                Wetness = 0f, PuddleScale = 0.14f, PuddleRgb = 0x3A4552
            });

            // Dark vaulted cathedral undercroft bed
            b.Box("Dark vaulted gallery undercroft", new Vector3(0f, -3.72f, 1f), new Vector3(56f, .34f, 36f),
                0x8C9298, "Ground", worldScale: .18f, castShadow: false);

            // North monumental gothic-neoclassical vaulted arcade
            for (int i = 0; i < 10; i++)
            {
                float x = -20.45f + i * 4.50f;
                Vault(x, -.08f, 5.62f + .24f * (i % 2), 3.24f, i % 3);
            }
            Rail(0, 4.76f, -.03f, 41.8f);

            // Multi-tiered sunken side galleries with carved stone landings & patinated antique brass railings
            for (int side = -1; side <= 1; side += 2)
            {
                float edge = 11.62f * side;
                b.ArchBox("Sunken gallery stone retaining wall", new Vector3(edge, -1.16f, 0f), new Vector3(.70f, 2.34f, 10.24f),
                    "Wall", 0xB8BCB8, 3f, 1f, castShadow: true);
                b.BevelBox("Dressed granite parapet coping", new Vector3(edge, -.10f, 0f), new Vector3(.80f, .22f, 10.36f),
                    0xB4B0A4, "Wall", castShadow: true);
                for (int row = 0; row < 2; row++)
                {
                    float z = 2.60f - row * 4.48f;
                    float floorY = -1.42f - row * .86f;
                    float x = 18.25f * side;
                    b.ArchBox("Sunken side gallery stone landing", new Vector3(x, floorY - .16f, z - 1.18f),
                        new Vector3(12.80f, .34f, 2.58f), "Ground", 0xC8C4BA, 4f, 1f, castShadow: true);
                    b.BevelBox("Gallery edge granite coping", new Vector3(x, floorY - .09f, z - 2.49f),
                        new Vector3(12.82f, .24f, .28f), 0xB8B4A6, "Wall", castShadow: true);
                    Rail(x, z - 2.46f, floorY + .06f, 12.50f);
                    b.ArchBox("Stone fascia below side walkway", new Vector3(x, floorY - .68f, z - 2.56f),
                        new Vector3(12.84f, 1.10f, .24f), "Wall", 0xA4A8A8, 4f, 1f, castShadow: true);
                    for (int bay = -1; bay <= 1; bay++)
                        Vault(x + bay * 4.17f, floorY - .02f, z + .39f, 2.24f, (row + bay + 1) % 3, 4.12f);
                }
            }
            for (int i = 0; i < 7; i++)
                Vault(-10.2f + i * 3.25f, -2.28f, -4.89f, 1.88f, i % 3, 2.94f);

            void Vault(float x, float floor, float z, float height, int detail, float width = 4.24f)
            {
                float spring = height - width * .22f;
                b.ArchBox("Carved graphite masonry bay wall", new Vector3(x, floor + height * .53f, z + .39f),
                    new Vector3(width + .24f, height * 1.08f, .28f), "Wall", 0xB4B8B8, 1.5f, 1.2f, castShadow: true);
                // UV-mapped tall arched midnight-blue leaded window with patinated gold trim
                b.ArchBox("Tall midnight-blue leaded arched window", new Vector3(x, floor + height * .43f, z + .10f),
                    new Vector3(width * .52f, height * .74f, .10f), "Window", detail == 1 ? 0xE6EEF8u : 0xD2DCEA,
                    1f, 1f, castShadow: false, metallic: .15f, gloss: .62f);
                b.Arch("Carved granite cathedral arch", new Vector3(x, floor, z),
                    width, height, .46f, .40f, detail == 1 ? 0xB2B0A6u : 0xBEBCAE, "Wall");
                b.Arch("Burnished antique brass arch lip", new Vector3(x, floor + .065f, z - .25f),
                    width - .38f, height - .18f, .06f, .058f, 0xC8A666, "Metal");
                b.BevelBox("Carved stone window sill", new Vector3(x, floor + height * .085f, z - .03f),
                    new Vector3(width * .58f, .12f, .28f), 0xB6B2A6, "Wall");
                for (int side = -1; side <= 1; side += 2)
                {
                    float edge = x + side * width * .46f;
                    b.Box("Patinated brass pier ring", new Vector3(edge, floor + spring * .68f, z - .22f),
                        new Vector3(.44f, .09f, .30f), 0xC6A262, "Metal", metallic: .62f, gloss: .48f);
                    b.Glow("Warm amber pier sconce", new Vector3(edge, floor + spring * .68f, z - .38f),
                        new Vector3(.16f, .055f, .05f), 0xFFCA7A);
                }
            }

            void Rail(float x, float z, float y, float width)
            {
                int posts = Mathf.CeilToInt(width / 1.48f);
                b.Box("Antique brass gallery handrail", new Vector3(x, y + .42f, z), new Vector3(width, .056f, .06f), 0xC4A060, "Metal", metallic: .60f, gloss: .46f);
                b.Box("Antique brass gallery lower bar", new Vector3(x, y + .22f, z), new Vector3(width, .038f, .045f), 0xA88850, "Metal", metallic: .58f, gloss: .42f);
                for (int i = 0; i <= posts; i++)
                    b.Box("Brass gallery baluster post", new Vector3(x + (i / (float)posts - .5f) * width, y + .22f, z),
                        new Vector3(.072f, .44f, .068f), 0xB69458, "Metal", metallic: .58f, gloss: .44f);
            }
        }

        static void Ice(Backdrop b)
        {
            // Crisp Kjerag alpine pale glacial mist height fog + cool blue ambient shadows
            b.SetAtmosphere(new Atmosphere
            {
                FogRgb = 0xA8C4DA, FogBottomY = -1.95f, FogTopY = .15f, FogStrength = 0.44f,
                AoBottomY = -1.1f, AoTopY = .95f, AoStrength = 0.24f,
                Wetness = 0f, PuddleScale = 0.14f, PuddleRgb = 0x8CB6D4
            });

            // Glassy frozen cerulean glacial valley bed with dark crevasse cracks
            b.Box("Frozen cerulean glacial valley floor", new Vector3(0, -.98f, .4f),
                new Vector3(68f, .34f, 46f), 0xDAEBF8, "Ground", worldScale: .16f, castShadow: false, gloss: .52f);

            // Towering sharp crystalline 3D glacial ice cliffs & snow-capped cornices behind the north edge
            var escarpment = new[]
            {
                (-16.9f, 8.6f, 4.8f, 3.3f), (-12.2f, 7.9f, 4.6f, 4.0f),
                (-7.6f, 7.1f, 5.0f, 2.75f), (-2.7f, 8.6f, 4.8f, 4.55f),
                (2.42f, 7.65f, 5.15f, 3.85f), (7.48f, 8.29f, 4.9f, 4.25f),
                (12.26f, 9.23f, 4.9f, 3.25f), (17.1f, 9.75f, 4.7f, 2.70f)
            };
            for (int i = 0; i < escarpment.Length; i++)
            {
                var (x, z, width, height) = escarpment[i];
                IceBank(x, z, width, 3.65f, height, i + 31, -12 + (i % 4) * 6);
                for (int spur = -1; spur <= 1; spur++)
                {
                    float top = height * (.58f + .10f * (spur + 1));
                    b.CrystalSerac("Faceted cerulean glacial ice serac",
                        new Vector3(x + spur * width * .24f, top * .5f - .70f, z - 1.42f),
                        new Vector3(.88f + .24f * ((i + spur + 1) % 3), top, .96f), 0xCBE4F6, "Stone",
                        yaw: spur * 15 - 8, seed: 72 + 3 * i + spur, topSkin: "Snow", topRgb: 0xF2F8FD);
                }
            }

            // Sweeping crystalline ice ridges & wind-sculpted snowbanks flanking BOTH east and west sides
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 4; i++)
                {
                    float x = side * (16.1f + (i % 2) * 3.95f);
                    float z = 4.6f - i * 2.66f;
                    IceBank(x, z, 2.25f + (i % 2) * 1.65f, 2.15f + i * .22f,
                        i % 2 == 0 ? 1.80f : 2.18f, 108 + side * 5 + i, -18 + i * 11);
                }
                for (int i = 0; i < 3; i++)
                {
                    b.Rock("Wind-sculpted snowdrift ridge", new Vector3(side * (14.1f + i * 3.15f), -.72f, -3.5f + i * 1.75f),
                        new Vector3(3.65f, .34f, 1.25f), 0xE6F2FA, "Snow", yaw: 24f * side, seed: 217 + i, worldScale: .22f, castShadow: true);
                    b.CrystalSerac("Valley crystalline blue serac", new Vector3(side * (13.4f + i * 2.8f), -.35f, -1.8f + i * 2.1f),
                        new Vector3(1.15f, 1.25f + (i % 2) * .45f, 1.05f), 0xBCE0F8, "Stone", yaw: side * 32 + i * 19, seed: 301 + i,
                        topSkin: "Snow", topRgb: 0xF0F7FC);
                }
            }

            // Frosted fractured glacial ridges below the south rim
            for (int i = 0; i < 7; i++)
            {
                float x = -14.6f + i * 4.28f;
                b.CrystalSerac("Fractured glacial ice ledge", new Vector3(x, -.68f, -6.35f + (i % 2) * .42f),
                    new Vector3(3.45f, .62f, 2.45f), i % 2 == 0 ? 0xC6E2F6u : 0xAED0E8u, "Stone",
                    yaw: 16 - i * 4, seed: 242 + i, topSkin: "Snow", topRgb: 0xEFF7FC);
            }

            void IceBank(float x, float z, float width, float depth, float height, int seed, float yaw)
            {
                float foot = -.84f;
                b.CrystalSerac("Layered glacier cliff core", new Vector3(x, foot + height * .50f, z),
                    new Vector3(width, height, depth), 0xC4E0F4, "Stone", yaw: yaw, seed: seed,
                    topSkin: "Snow", topRgb: 0xEFF7FC);
                b.Rock("Alpine frost-rimmed cliff rock shoulder", new Vector3(x + .18f, foot + height * .36f, z - .35f),
                    new Vector3(width * .88f, height * .62f, depth * .76f), 0x9CB4C6, "Rock", yaw: yaw + 7f, seed: seed + 17,
                    topSkin: "Snow", topRgb: 0xE8F3FA, worldScale: .28f, castShadow: true);
            }
        }
    }
}
