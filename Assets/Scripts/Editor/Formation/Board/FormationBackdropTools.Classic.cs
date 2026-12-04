using UnityEngine;

namespace YesterdayConvoy.Editor
{
    public static partial class FormationBackdropTools
    {
        static void Canyon(Backdrop b)
        {
            const uint scree = 0x887053;
            const uint sandstone = 0xB99060;
            const uint cap = 0xD4AC77;
            var mesas = new[]
            {
                (-15.7f, 6.4f, 9.10f, 1.47f), (-10.0f, 6.5f, 8.80f, 1.82f),
                (-4.55f, 6.95f, 8.25f, 2.24f), (1.0f, 6.55f, 8.25f, 1.42f),
                (6.65f, 6.3f, 8.85f, 1.72f), (12.11f, 6.8f, 8.06f, 1.39f),
                (16.3f, 8.6f, 6.10f, 1.22f)
            };
            for (int i = 0; i < mesas.Length; i++)
            {
                var (x, z, width, height) = mesas[i];
                float yaw = -4 + i % 4 * 2.5f;
                b.Rock("Connected low waterline shelf", new Vector3(x + .15f, -.45f, z - .69f),
                    new Vector3(width * 1.09f, .86f, 3.19f), scree, yaw: yaw, seed: 101 + i);
                b.Rock("Sandstone buttress", new Vector3(x, height * .41f - .25f, z),
                    new Vector3(width, height, 3.63f), sandstone, yaw: yaw, seed: 101 + i);
                b.Rock("Eroded sandstone stratum", new Vector3(x + .15f, height * .52f - .17f, z - .37f),
                    new Vector3(width * .98f, .29f, 3.67f), 0xAD8054, yaw: yaw, seed: 101 + i);
                b.Rock("Warm horizontal cliff ledge", new Vector3(x - .12f, height * .68f - .08f, z - .27f),
                    new Vector3(width * .92f, .28f, 3.49f), cap, yaw: yaw, seed: 101 + i);
                b.Rock("Retreating ledge", new Vector3(x - .31f, height * .78f - .04f, z - .15f),
                    new Vector3(width * .88f, .23f, 3.35f), 0x9B754D, yaw: yaw, seed: 101 + i);
                b.Rock("Sunlit bed of sandstone", new Vector3(x - .24f, height * .88f, z - .13f),
                    new Vector3(width * .86f, .33f, 3.36f), cap, yaw: yaw, seed: 101 + i);
                b.Rock("Weathered skirt beneath the sandstone bands", new Vector3(x + .96f, -.36f, z - 1.92f),
                    new Vector3(2.8f, .65f, 1.14f), 0xA68D66, yaw: -16 + i * 4, seed: i + 29);
            }

            var riverStones = new[]
            {
                (-13.6f, 2.4f, 1.9f), (-15.8f, -.6f, 1.45f), (-8.3f, -6.25f, 2.30f),
                (-2.1f, -6.85f, 1.45f), (2.1f, -6.25f, 1.85f), (6.2f, -6.6f, 1.42f),
                (12.6f, -6.3f, 1.57f), (13.8f, -1.3f, 1.45f), (17.0f, -1.8f, 1.57f),
                (19.8f, -.7f, 1.29f), (16.1f, 4.0f, 1.22f)
            };
            for (int i = 0; i < riverStones.Length; i++)
            {
                var (x, z, size) = riverStones[i];
                b.Rock("Water-polished shore boulder", new Vector3(x, -.54f, z),
                    new Vector3(size, size * .57f, size * .76f), i % 2 == 0 ? sandstone : scree,
                    yaw: 24 - 9 * i, seed: i + 67);
            }

            b.Rock("Separated survey promontory", new Vector3(18.2f, .64f, 3.25f),
                new Vector3(5.3f, 3.2f, 4.27f), sandstone, yaw: 12, seed: 225);
            b.Rock("Survey promontory waterline stratum", new Vector3(18.32f, .27f, 3.10f),
                new Vector3(5.22f, .38f, 4.54f), scree, yaw: 12, seed: 225);
            b.Rock("Survey promontory exposed band", new Vector3(18.16f, 1.17f, 3.14f),
                new Vector3(4.73f, .33f, 4.28f), 0xC19B6A, yaw: 12, seed: 225);
            b.Rock("Survey promontory upper rock bench", new Vector3(18.31f, 2.18f, 3.42f),
                new Vector3(4.58f, .36f, 3.58f), cap, yaw: 12, seed: 225);
            b.Box("Timber surveying platform", new Vector3(18.34f, 2.43f, 3.33f),
                new Vector3(2.83f, .12f, 1.54f), 0x766451);
            b.Box("Weathered survey shelter", new Vector3(19.13f, 2.92f, 3.62f),
                new Vector3(.97f, .86f, .69f), 0x837A66, "Wall");
            b.Box("Corrugated survey shelter roof", new Vector3(19.13f, 3.39f, 3.62f),
                new Vector3(1.13f, .10f, .80f), 0x625B50, "Metal");
            b.Box("Survey shelter window", new Vector3(19.24f, 3.02f, 3.265f),
                new Vector3(.31f, .24f, .025f), 0x424A43);
            const uint rust = 0x825E41;
            for (int side = -1; side <= 1; side += 2)
            {
                float x = 17.59f + side * .84f;
                b.Box("Rusty survey gantry upright", new Vector3(x, 3.24f, 3.03f),
                    new Vector3(.1f, 1.62f, .13f), rust, "Metal");
                b.Tube("Survey frame diagonal", new Vector3(x, 2.49f, 3.53f),
                    new Vector3(x, 3.96f, 3.03f), .026f, rust);
            }
            b.Box("Survey gantry crossbeam", new Vector3(17.59f, 4.04f, 3.03f),
                new Vector3(1.84f, .135f, .14f), rust, "Metal");
            b.Tube("Survey cable with suspended probe", new Vector3(17.59f, 4.015f, 3.03f),
                new Vector3(17.59f, 3.12f, 3.03f), .022f, 0x78644D);
            b.Box("Suspended survey instrument", new Vector3(17.59f, 3.11f, 3.03f),
                new Vector3(.15f, .16f, .15f), 0xA17C4B);
        }

        static void Street(Backdrop b)
        {
            const uint limestone = 0xA79882;
            const uint curb = 0x898171;
            const uint coping = 0xC4B298;
            const uint paving = 0x8B8274;
            b.Box("Old exterior flagstone apron", new Vector3(0f, -.37f, -.9f),
                new Vector3(59f, .18f, 34f), paving, "Ground");
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 13.0f;
                b.Box("Side lane inset stone pavement", new Vector3(x, -.21f, .11f),
                    new Vector3(3.45f, .16f, 17.0f), 0x897D6B, "Ground");
                b.Box("Two courses of alley setts", new Vector3(side * 12.05f, -.11f, .11f),
                    new Vector3(.23f, .11f, 16.2f), curb, "Stone");
                b.Box("Stone threshold along the buildings", new Vector3(side * 15.17f, -.13f, .26f),
                    new Vector3(.52f, .19f, 14.4f), coping, "Stone");
                for (int i = 0; i < 3; i++)
                {
                    float z = -.85f + 4.55f * (i - 1);
                    Facade(side * 16.45f, z, 4.28f, 2.64f + .25f * (i % 2), 2.21f,
                        side * 90f, i == 1 ? 0xA39785 : limestone, i != 0);
                    b.Box("Dark cast-iron drain frame", new Vector3(side * (12.52f + .26f * i), -.098f, z + 1.28f),
                        new Vector3(.22f, .015f, .41f), 0x494641, "Metal");
                    for (int slat = -1; slat <= 1; slat++)
                        b.Box("Drain grate bar", new Vector3(side * (12.52f + .26f * i), -.086f, z + 1.28f + slat * .095f),
                            new Vector3(.17f, .012f, .035f), 0x777166);
                }
            }
            for (int i = 0; i < 7; i++)
            {
                float x = -15.0f + i * 5.05f;
                Facade(x, 7.48f + .27f * (i % 2), 4.46f, 2.9f + .33f * (i % 3), 2.58f,
                    0, i % 3 == 1 ? 0xB2A189 : limestone, i % 2 == 0);
            }

            void Facade(float x, float z, float width, float height, float depth, float yaw, uint color, bool doorway)
            {
                var origin = new Vector3(x, -.17f, z);
                var turn = Quaternion.Euler(0, yaw, 0);
                Vector3 Point(float u, float y, float d) => origin + turn * new Vector3(u, y, d);
                float front = -depth * .5f;
                b.Box("Weathered limestone townhouse", Point(0, height * .5f, 0),
                    new Vector3(width, height, depth), color, "Wall", yaw);
                b.Box("Low masonry plinth", Point(0, .16f, front - .06f),
                    new Vector3(width + .14f, .28f, .16f), curb, "Stone", yaw);
                b.Box("Dressed stone stringcourse", Point(0, height * .53f, front - .04f),
                    new Vector3(width + .17f, .09f, .145f), coping, "Stone", yaw);
                b.Box("Projecting limestone cornice", Point(0, height - .04f, 0),
                    new Vector3(width + .25f, .14f, depth + .22f), coping, "Stone", yaw);
                b.Gable("Muted terracotta roof", Point(0, height + .23f, 0),
                    new Vector3(width + .34f, .58f, depth + .28f), 0x956C53, yaw: yaw);
                b.Box("Brick chimney", Point(-width * .32f, height + .54f, .16f),
                    new Vector3(.38f, .64f, .44f), 0x887766, "Wall", yaw);
                b.Box("Chimney coping", Point(-width * .32f, height + .87f, .16f),
                    new Vector3(.48f, .11f, .53f), coping, "Stone", yaw);
                for (int side = -1; side <= 1; side += 2)
                {
                    for (int floor = 0; floor < 2; floor++)
                    {
                        float y = .96f + floor * (height - 1.83f);
                        float u = side * width * .29f;
                        b.Box("Inset dark grey shuttered window", Point(u, y, front - .045f),
                            new Vector3(.69f, .65f, .083f), 0x51524D, "Metal", yaw);
                        b.Box("Twin weathered shutters", Point(u, y, front - .092f),
                            new Vector3(.475f, .55f, .041f), 0x666A60, "Wall", yaw);
                        b.Box("Window sill", Point(u, y - .34f, front - .105f),
                            new Vector3(.82f, .095f, .17f), coping, "Stone", yaw);
                        b.Box("Window lintel", Point(u, y + .33f, front - .075f),
                            new Vector3(.79f, .075f, .12f), coping, "Stone", yaw);
                    }
                    for (int stone = 0; stone < 5; stone++)
                        b.Box("Staggered corner quoin", Point(side * (width * .5f - .10f), .42f + stone * .39f, front - .045f),
                            new Vector3(stone % 2 == 0 ? .27f : .18f, .24f, .11f), coping, "Stone", yaw);
                }
                if (!doorway) return;
                b.Box("Recessed timber entrance", Point(0, .78f, front - .075f),
                    new Vector3(.60f, 1.45f, .12f), 0x54483B, "Roof", yaw);
                b.Arch("Limestone entrance moulding", Point(0, .05f, front - .10f),
                    .91f, 1.63f, .18f, .13f, 0xB9A78E, "Stone", yaw);
                b.Box("Worn doorstep", Point(0, .06f, front - .18f),
                    new Vector3(1.08f, .13f, .31f), coping, "Stone", yaw);
                b.Glow("Small warm street lantern", Point(.64f, 1.28f, front - .18f),
                    new Vector3(.10f, .17f, .09f), 0xB8925C);
                b.Tube("Wrought-iron lantern mount", Point(.64f, 1.50f, front - .01f),
                    Point(.64f, 1.40f, front - .19f), .02f, 0x535049);
            }
        }

        static void Hall(Backdrop b)
        {
            const uint darkStone = 0x494A48;
            const uint granite = 0x66645A;
            const uint brass = 0x806744;
            b.Box("Dark vaulted gallery foundation", new Vector3(0f, -3.68f, 1f),
                new Vector3(53f, .32f, 34f), 0x363B3D, "Ground");
            for (int i = 0; i < 10; i++)
            {
                float x = -20.45f + i * 4.50f;
                Vault(x, -.08f, 5.6f + .24f * (i % 2), 3.18f, i % 3);
            }
            Rail(0, 4.76f, -.035f, 41.8f);

            for (int side = -1; side <= 1; side += 2)
            {
                float edge = 11.62f * side;
                b.Box("Outer galleries masonry retaining wall", new Vector3(edge, -1.16f, 0f),
                    new Vector3(.67f, 2.29f, 10.12f), darkStone, "Wall");
                b.Box("Outer galleries cut-stone coping", new Vector3(edge, -.11f, 0f),
                    new Vector3(.76f, .20f, 10.24f), granite, "Stone");
                for (int row = 0; row < 2; row++)
                {
                    float z = 2.60f - row * 4.48f;
                    float floorY = -1.42f - row * .86f;
                    float x = 18.25f * side;
                    b.Box("Sunken side gallery broad landing", new Vector3(x, floorY - .16f, z - 1.18f),
                        new Vector3(12.70f, .32f, 2.54f), 0x605B50, "Ground");
                    b.Box("Gallery edge dressed stone course", new Vector3(x, floorY - .09f, z - 2.49f),
                        new Vector3(12.72f, .23f, .25f), granite, "Stone");
                    Rail(x, z - 2.46f, floorY + .055f, 12.45f);
                    b.Box("Stone fascia below the side walkway", new Vector3(x, floorY - .68f, z - 2.55f),
                        new Vector3(12.73f, 1.07f, .22f), darkStone, "Wall");
                    for (int bay = -1; bay <= 1; bay++)
                        Vault(x + bay * 4.17f, floorY - .02f, z + .39f, 2.19f, (row + bay + 1) % 3, 4.08f);
                }
            }
            for (int i = 0; i < 7; i++)
                Vault(-10.2f + i * 3.25f, -2.25f, -4.89f, 1.84f, i % 3, 2.89f);

            void Vault(float x, float floor, float z, float height, int detail, float width = 4.24f)
            {
                float spring = height - width * .22f;
                b.Box("Recessed graphite bay wall", new Vector3(x, floor + height * .53f, z + .39f),
                    new Vector3(width + .24f, height * 1.06f, .26f), darkStone, "Wall");
                b.Box("Window inset shadow", new Vector3(x, floor + height * .41f, z + .185f),
                    new Vector3(width * .53f, height * .75f, .19f), 0x292D31);
                b.Box("Quiet blue glazed panes", new Vector3(x, floor + height * .41f, z + .070f),
                    new Vector3(width * .445f, height * .64f, .06f), detail == 1 ? 0x405263u : 0x374753u);
                for (int mullion = -1; mullion <= 1; mullion++)
                {
                    b.Box("Iron window mullion", new Vector3(x + mullion * width * .114f, floor + height * .41f, z + .009f),
                        new Vector3(.047f, height * .65f, .075f), 0x252B30, "Metal");
                    b.Box("Iron window transom", new Vector3(x, floor + height * (.41f + mullion * .16f), z + .002f),
                        new Vector3(width * .445f, .045f, .071f), 0x252B30, "Metal");
                }
                b.Arch("Dark masonry arch", new Vector3(x, floor, z),
                    width, height, .44f, .38f, detail == 1 ? 0x59594F : granite);
                b.Arch("Fine aged brass arch lip", new Vector3(x, floor + .065f, z - .24f),
                    width - .39f, height - .19f, .055f, .054f, brass, "Metal");
                b.Box("Window sill stone", new Vector3(x, floor + height * .088f, z - .028f),
                    new Vector3(width * .57f, .11f, .26f), granite, "Stone");
                for (int side = -1; side <= 1; side += 2)
                {
                    float edge = x + side * width * .46f;
                    b.Box("Brass band around stone pier", new Vector3(edge, floor + spring * .68f, z - .22f),
                        new Vector3(.42f, .082f, .29f), brass, "Metal");
                    b.Glow("Low amber pier marker", new Vector3(edge, floor + spring * .68f, z - .374f),
                        new Vector3(.155f, .044f, .045f), 0xCAA070);
                }
            }

            void Rail(float x, float z, float y, float width)
            {
                int posts = Mathf.CeilToInt(width / 1.48f);
                b.Box("Muted bronze gallery handrail", new Vector3(x, y + .42f, z),
                    new Vector3(width, .053f, .056f), brass, "Metal");
                b.Box("Muted bronze gallery lower rail", new Vector3(x, y + .22f, z),
                    new Vector3(width, .035f, .043f), brass, "Metal");
                for (int i = 0; i <= posts; i++)
                    b.Box("Short square gallery rail post", new Vector3(x + (i / (float)posts - .5f) * width, y + .22f, z),
                        new Vector3(.069f, .44f, .065f), brass, "Metal");
            }
        }

        static void Ice(Backdrop b)
        {
            const uint deepIce = 0x456579;
            const uint glacialIce = 0x648698;
            const uint snow = 0xA9BDCB;
            b.Box("Low glacial valley bed", new Vector3(0, -.96f, .4f),
                new Vector3(66f, .32f, 44f), 0x638499, "Ground");
            var escarpment = new[]
            {
                (-16.9f, 8.6f, 4.7f, 3.2f), (-12.2f, 7.9f, 4.5f, 3.9f),
                (-7.6f, 7.1f, 4.9f, 2.61f), (-2.7f, 8.6f, 4.7f, 4.46f),
                (2.42f, 7.65f, 5.05f, 3.74f), (7.48f, 8.29f, 4.82f, 4.17f),
                (12.26f, 9.23f, 4.8f, 3.12f), (17.1f, 9.75f, 4.6f, 2.58f)
            };
            for (int i = 0; i < escarpment.Length; i++)
            {
                var (x, z, width, height) = escarpment[i];
                IceBank(x, z, width, 3.55f, height, i + 31, -12 + i % 4 * 6);
                for (int spur = -1; spur <= 1; spur++)
                {
                    float top = height * (.58f + .09f * (spur + 1));
                    b.Rock("Broken blue serac toe and vertical fissure",
                        new Vector3(x + spur * width * .237f, top * .5f - .67f, z - 1.39f),
                        new Vector3(.73f + .22f * ((i + spur + 1) % 3), top, .87f), glacialIce,
                        yaw: spur * 11 - 8, seed: 72 + 3 * i + spur);
                }
            }
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 4; i++)
                {
                    float x = side * (16.2f + i % 2 * 3.96f);
                    float z = 4.6f - i * 2.66f;
                    IceBank(x, z, 2.15f + i % 2 * 1.65f, 2.08f + i * .21f,
                        i % 2 == 0 ? 1.72f : 2.08f, 108 + side * 5 + i, -18 + i * 11);
                }
                for (int i = 0; i < 3; i++)
                    b.Rock("Wind-swept snow tongue", new Vector3(side * (14.0f + i * 3.2f), -.70f, -3.5f + i * 1.7f),
                        new Vector3(3.55f, .25f, 1.08f), snow, yaw: 24f * side, seed: 217 + i);
            }
            for (int i = 0; i < 7; i++)
            {
                float x = -14.6f + i * 4.28f;
                b.Rock("Fractured ice below the front rim", new Vector3(x, -.72f, -6.35f + (i % 2) * .42f),
                    new Vector3(3.55f, .42f, 2.55f), i % 3 == 0 ? deepIce : glacialIce,
                    yaw: 16 - i * 4, seed: 242 + i);
            }

            void IceBank(float x, float z, float width, float depth, float height, int seed, float yaw)
            {
                float foot = -.83f;
                b.Rock("Stratified dark-blue glacier face", new Vector3(x, foot + height * .50f, z),
                    new Vector3(width, height, depth), deepIce, yaw: yaw, seed: seed);
                b.Rock("Sharper frosted edge on glacier face", new Vector3(x + .13f, foot + height * .73f, z - .20f),
                    new Vector3(width * .93f, height * .45f, depth * .95f), glacialIce, yaw: yaw, seed: seed);
                b.Rock("Wind-packed snow cap over the ice", new Vector3(x + .09f, foot + height - .035f, z + .09f),
                    new Vector3(width * .96f, .28f, depth * .90f), snow, yaw: yaw, seed: seed);
            }
        }
    }
}
