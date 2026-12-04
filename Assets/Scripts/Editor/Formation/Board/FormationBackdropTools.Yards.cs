using UnityEngine;

namespace YesterdayConvoy.Editor
{
    public static partial class FormationBackdropTools
    {
        static void StormSubstation(Backdrop b)
        {
            const uint asphalt = 0x3e4d54;
            const uint steel = 0x3c5059;
            const uint zinc = 0x71858c;
            const uint porcelain = 0xaeb4b0;
            const uint wire = 0x262e32;
            const uint paint = 0xb69d60;
            const uint copper = 0x705b4f;

            b.Box("Rain-dark service yard", new Vector3(0, -.63f, 3), new Vector3(54, .32f, 31), asphalt, "Ground");
            b.Box("East maintenance lane", new Vector3(12.75f, -.45f, 1), new Vector3(2.43f, .05f, 17), 0x52626a, "Ground");
            b.Box("East lane stripe", new Vector3(11.68f, -.417f, 1), new Vector3(.075f, .014f, 17), paint);
            b.Box("Rainwater interceptor grate", new Vector3(12.1f, -.413f, 1), new Vector3(.23f, .027f, 11.4f), wire, "Metal");
            for (int z = -4; z <= 7; z++)
                b.Box("Grate crossbar", new Vector3(12.1f, -.391f, z), new Vector3(.24f, .022f, .046f), zinc);

            b.Box("Transformer apron", new Vector3(17.69f, -.42f, 2.55f), new Vector3(7.06f, .13f, 12.6f), 0x475960, "Ground");
            for (int i = 0; i < 6; i++)
            {
                float x = 14.16f + (i % 3) * 2.6f;
                float z = -3.22f + i * 1.66f;
                var footprint = new Vector3(.73f + .15f * (i % 3), .012f, 1.4f - .13f * (i % 3));
                b.Rock("Irregular rainwater margin", new Vector3(x, -.346f, z), footprint,
                    0x43565e, null, 27 * i, i);
                b.Rock("Thin rainwater highlight", new Vector3(x + .04f, -.338f, z - .04f), footprint * .86f,
                    i % 2 == 0 ? 0x5f747du : 0x556a73u, null, 27 * i, i);
            }

            Transformer(14.78f, -.27f, 1.08f);
            Transformer(16.1f, 5.06f, .83f);
            Transformer(20.2f, 2.25f, .74f);
            Transformer(-15.3f, 3.85f, .78f);
            b.Box("Rear switch room", new Vector3(16.76f, .96f, 9.12f), new Vector3(8.85f, 2.72f, 3.7f), 0x626d70, "Wall");
            b.Box("Switch room standing-seam roof", new Vector3(16.76f, 2.36f, 9.12f), new Vector3(9.02f, .19f, 3.93f), 0x4b5b64, "Roof");
            b.Box("Warm service doorway", new Vector3(16.55f, .47f, 7.248f), new Vector3(.77f, 1.67f, .07f), 0x505556, "Metal");
            b.Glow("Entrance luminance", new Vector3(16.55f, 1.48f, 7.205f), new Vector3(.57f, .078f, .043f), 0xffd19b);

            for (int i = 0; i < 8; i++)
            {
                float x = 13.3f + i * 1.03f;
                b.Box("East yard fence post", new Vector3(x, .11f, -3.79f), new Vector3(.056f, .86f, .064f), wire);
                if (i < 7)
                    b.Tube("Fence diagonal bracing", new Vector3(x, -.26f, -3.79f), new Vector3(x + 1.03f, .5f, -3.79f), .014f, zinc);
            }
            foreach (float y in new[] { -.29f, .08f, .54f })
                b.Box("East yard fence crossrail", new Vector3(16.9f, y, -3.79f), new Vector3(7.32f, .035f, .041f), wire);

            const float gantryZ = 5.51f;
            const float busbarTop = .82f;
            for (int i = 0; i < 5; i++)
            {
                float x = -12.4f + 6.28f * i;
                b.Box("Gantry concrete foot", new Vector3(x, -.356f, gantryZ), new Vector3(.61f, .24f, .55f), zinc, "Stone");
                foreach (float leg in new[] { -.16f, .16f })
                    b.Box("Low lattice gantry upright", new Vector3(x + leg, .25f, gantryZ), new Vector3(.061f, 1.14f, .09f), steel);
                b.Tube("Gantry diagonal bracing", new Vector3(x - .18f, -.245f, gantryZ), new Vector3(x + .18f, .71f, gantryZ), .034f, zinc);
                b.Box("Transverse busbar arm", new Vector3(x, .73f, gantryZ), new Vector3(.96f, .066f, .20f), steel);
                if (i % 2 == 0)
                    b.Glow("Gantry inspection lamp", new Vector3(x + .46f, .67f, gantryZ - .107f), new Vector3(.13f, .054f, .046f), 0xe3b279);
                if (i < 4)
                {
                    foreach (float z in new[] { gantryZ - .13f, gantryZ + .13f })
                    {
                        var sag = new Vector3(x + 3.14f, .62f, z);
                        b.Tube("Sagging busbar", new Vector3(x, busbarTop, z), sag, .029f, wire);
                        b.Tube("Sagging busbar", sag, new Vector3(x + 6.28f, busbarTop, z), .029f, wire);
                    }
                }
            }

            void Transformer(float x, float z, float scale)
            {
                b.Box("Switchgear concrete plinth", new Vector3(x, -.315f, z), new Vector3(2.82f, .26f, 2.18f) * scale, 0x777d78, "Stone");
                b.Box("Oil-filled transformer body", new Vector3(x, -.16f + .75f * scale, z), new Vector3(2.34f, 1.50f, 1.74f) * scale, steel, "Metal");
                b.Box("Pressed zinc tank lid", new Vector3(x, -.16f + 1.55f * scale, z), new Vector3(2.52f, .14f, 1.90f) * scale, zinc, "Metal");
                b.Tube("Exposed terminal feed bar", new Vector3(x - .67f * scale, -.16f + 2.08f * scale, z + .25f * scale),
                    new Vector3(x + 1.28f * scale, -.16f + 2.08f * scale, z + .25f * scale), .041f * scale, copper);
                b.Box("Cooling bank recess", new Vector3(x, -.16f + .69f * scale, z - .90f * scale),
                    new Vector3(2.19f, 1.18f, .10f) * scale, wire);
                for (int fin = -7; fin <= 7; fin++)
                    b.Box("Pressed radiator fin", new Vector3(x + fin * .146f * scale, -.16f + .69f * scale, z - 1.03f * scale),
                        new Vector3(.074f, 1.13f, .28f) * scale, zinc, "Metal");
                for (int phase = -1; phase <= 1; phase++)
                {
                    float bx = x + phase * .67f * scale;
                    float top = -.16f + 1.55f * scale;
                    b.Tube("Bushing conductor", new Vector3(bx, top, z), new Vector3(bx, top + .60f * scale, z), .066f * scale, wire);
                    for (int skirt = 0; skirt < 4; skirt++)
                    {
                        float height = top + (.12f + skirt * .108f) * scale;
                        b.Tube("Ceramic bushing skirt", new Vector3(bx, height, z),
                            new Vector3(bx, height + .049f * scale, z), (.15f - skirt * .012f) * scale, porcelain);
                    }
                }
            }
        }

        static void SubterraneanArchive(Backdrop b)
        {
            const uint pit = 0x302724;
            const uint masonry = 0x72574c;
            const uint brick = 0x653f36;
            const uint stone = 0x867366;
            const uint metal = 0x494447;
            const uint light = 0xffba69;

            b.Box("Sublevel foundation", new Vector3(0, -.88f, 1), new Vector3(50, .31f, 30), pit, "Ground");
            b.Box("Rear brick vault backing", new Vector3(0, 1.37f, 7.44f), new Vector3(30, 4.25f, .94f), brick, "Wall");
            b.Box("Rear vault coping course", new Vector3(0, 3.52f, 7.42f), new Vector3(30.28f, .23f, 1.16f), stone, "Stone");
            b.Box("Rear raised service corridor", new Vector3(0, -.28f, 5.56f), new Vector3(29.8f, .34f, 2.04f), masonry, "Ground");
            for (int i = -3; i <= 3; i++)
            {
                float x = i * 4.15f;
                b.Box("Rear archive bay shadow", new Vector3(x, 1.18f, 6.93f), new Vector3(2.52f, 2.78f, .085f), pit);
                b.Arch("Rear archive masonry arch", new Vector3(x, -.12f, 6.68f), 2.86f, 3.0f, .42f, .28f, stone, "Stone");
                b.Box("Vault door leaf", new Vector3(x, .91f, 6.849f), new Vector3(1.35f, 1.93f, .08f), masonry, "Metal");
                b.Glow("Rear bay amber sconce", new Vector3(x + 1.66f, 1.62f, 6.43f), new Vector3(.16f, .32f, .11f), light);
            }

            b.Box("East archive brick return", new Vector3(16.64f, 1.17f, .97f), new Vector3(.94f, 4.55f, 12.9f), brick, "Wall");
            b.Box("East archive parapet cap", new Vector3(16.58f, 3.5f, .97f), new Vector3(1.17f, .24f, 13), stone, "Stone");
            b.Box("East service catwalk slabs", new Vector3(13.30f, -.32f, .72f), new Vector3(3.30f, .30f, 10.58f), masonry, "Ground");
            b.Box("East narrow grated trench", new Vector3(14.18f, -.158f, .72f), new Vector3(.36f, .027f, 10.34f), metal, "Metal");
            b.Box("East gallery raised stone course", new Vector3(11.97f, .036f, .72f), new Vector3(.43f, .32f, 10.6f), stone, "Stone");
            for (int i = -1; i <= 2; i++)
            {
                float z = -.8f + i * 2.71f;
                b.Box("East archive alcove shadow", new Vector3(15.99f, 1.01f, z), new Vector3(.11f, 2.39f, 1.88f), pit);
                b.Arch("East ashlar arch", new Vector3(15.64f, -.16f, z), 2.16f, 2.71f, .45f, .25f, stone, "Stone", 90);
                b.Box("East pier at springing line", new Vector3(15.35f, .76f, z - 1.34f), new Vector3(.59f, 1.86f, .35f), masonry, "Stone");
                b.Box("Oil-rubbed amber lamp body", new Vector3(15.03f, 1.38f, z - 1.33f), new Vector3(.17f, .45f, .24f), metal, "Metal");
                b.Glow("Amber wall lamp glass", new Vector3(14.93f, 1.37f, z - 1.33f), new Vector3(.047f, .27f, .14f), light);
                b.Glow("Inset aisle guidance light", new Vector3(12.35f, -.162f, z + .5f), new Vector3(.15f, .026f, .28f), light);
            }

            foreach (float collar in new[] { 0f, .11f, .22f })
            {
                float x = 15.95f - collar;
                b.Tube("Parallel archive conduit", new Vector3(x, 2.77f, 7.25f), new Vector3(x, 2.77f, -4.24f), .046f, metal, "Metal");
                b.Tube("Conduit drop at east return", new Vector3(x, 2.77f, -4.24f), new Vector3(x, -.16f, -4.24f), .046f, metal, "Metal");
            }

            b.Box("West low masonry spine", new Vector3(-13.78f, .05f, 1.4f), new Vector3(1.95f, 1.25f, 10.18f), brick, "Wall");
            b.Box("West shelf coping", new Vector3(-13.78f, .73f, 1.4f), new Vector3(2.07f, .18f, 10.32f), stone, "Stone");
            for (int i = 0; i < 3; i++)
            {
                float z = -2.8f + i * 3.8f;
                b.Box("West catalogue cabinet", new Vector3(-15.85f, .27f, z), new Vector3(1.39f, 1.58f, 1.17f), masonry, "Metal");
                b.Glow("West wall path marker", new Vector3(-12.73f, .37f, z), new Vector3(.047f, .17f, .31f), light);
            }
        }

        static void NightFreight(Backdrop b)
        {
            const uint night = 0x23344c;
            const uint slate = 0x384960;
            const uint roof = 0x4c5c73;
            const uint iron = 0x303a4a;
            const uint amber = 0xe8aa54;

            b.Box("Low blue rail approach", new Vector3(0, -4.04f, 5), new Vector3(66, .27f, 48), night);
            b.Box("Rail cutting rear retaining wall", new Vector3(13.3f, -2.57f, 13.92f), new Vector3(23, 3.0f, .65f), slate, "Wall");
            b.Box("Track ballast apron", new Vector3(16.72f, -3.85f, 1.8f), new Vector3(6.0f, .17f, 21.75f), 0x434758, "Ground");
            foreach (float x in new[] { 15.05f, 17.92f })
            {
                for (int i = 0; i < 23; i++)
                    b.Box("Yard track sleeper", new Vector3(x, -3.754f, -8.6f + i * .94f), new Vector3(1.36f, .06f, .19f), 0x54505a, "Ground");
                foreach (float offset in new[] { -.43f, .43f })
                    b.Box("Freight siding running rail", new Vector3(x + offset, -3.688f, 1.75f),
                        new Vector3(.06f, .075f, 21.7f), 0x737683, "Metal");
            }

            Warehouse(21.8f, 1.1f, 7.05f);
            Warehouse(21.8f, 9.4f, 7.45f);
            Warehouse(-17.75f, 8.95f, 7.5f);
            RoofService(-8.35f, 5.52f, 3.16f);
            RoofService(-3.08f, 5.47f, 3.68f);
            RoofService(3.07f, 5.54f, 4.12f);
            RoofService(8.45f, 5.45f, 3.11f);
            RoofBlock(12.48f, -3.4f, -.98f, 1.98f, 2.16f);
            RoofBlock(12.88f, -.6f, -.3f, 2.17f, 2.32f);
            RoofBlock(13.25f, 2.57f, .17f, 2.05f, 2.32f);
            RoofBlock(12.53f, 5.95f, .75f, 2.12f, 2.66f);
            RoofBlock(-13.09f, .25f, -.63f, 2.42f, 2.62f);
            for (int i = 0; i < 7; i++)
                RoofBlock(-11.6f + i * 4.78f, 15.0f + i % 2 * 1.8f, .54f + i % 3 * .64f, 3.79f, 3.26f);

            Container(18.25f, -3.85f, 0x775458);
            Container(17.91f, 2.28f, 0x4a6072);
            Container(15.02f, 6.82f, 0x756951);
            Container(-15.4f, 3.5f, 0x695257);

            void RoofService(float x, float z, float width)
            {
                const uint redRoof = 0x935e58;
                b.Box("High freight service catwalk", new Vector3(x, -.25f, z), new Vector3(width + .42f, .43f, 1.76f), slate, "Ground");
                b.Box("Steel loading service cabinet", new Vector3(x, .04f, z + .33f), new Vector3(width - .21f, .59f, .86f), iron);
                b.Gable("Oxide-red loading awning", new Vector3(x, .39f, z - .13f), new Vector3(width, .33f, 1.54f),
                    redRoof, null);
                b.Box("Awning gutter", new Vector3(x, .30f, z - .908f), new Vector3(width + .08f, .075f, .055f), 0x594847);
                b.Box("Nearby galvanized air handler", new Vector3(x + width * .36f, .51f, z + .59f),
                    new Vector3(.58f, .27f, .51f), 0x667381, "Metal");
                b.Box("Air handler exhaust", new Vector3(x + width * .36f, .661f, z + .59f), new Vector3(.29f, .034f, .29f), iron);
                b.Glow("Rear loading sill lamp", new Vector3(x - width * .33f, .247f, z - .934f),
                    new Vector3(.34f, .051f, .071f), amber);
            }

            void RoofBlock(float x, float z, float top, float width, float depth)
            {
                float height = top + 3.75f;
                b.Box("Night block slate facade", new Vector3(x, top - height * .5f, z), new Vector3(width, height, depth),
                    slate, "Wall");
                b.Box("Night block roof coping", new Vector3(x, top, z), new Vector3(width + .13f, .17f, depth + .14f),
                    roof, "Roof");
                b.Box("Air plant cover", new Vector3(x + .24f, top + .20f, z + .18f), new Vector3(.71f, .38f, .57f), iron, "Metal");
                b.Box("Air plant zinc cap", new Vector3(x + .24f, top + .42f, z + .18f), new Vector3(.78f, .09f, .62f), roof, "Metal");
                for (int row = 0; row < 2; row++)
                {
                    for (int window = -1; window <= 1; window++)
                    {
                        if (row == 1 && window == 0) continue;
                        b.Glow("Night block amber window", new Vector3(x + window * width * .27f, top - .45f - row * .64f, z - depth * .5f - .015f),
                            new Vector3(.19f, .084f, .025f), amber);
                    }
                }
            }

            void Warehouse(float x, float z, float depth)
            {
                b.Box("Rail loading shed dark-blue shell", new Vector3(x, -2.41f, z), new Vector3(5.45f, 2.64f, depth), slate, "Wall");
                b.Gable("Standing seam loading shed roof", new Vector3(x, -.94f, z), new Vector3(5.8f, .86f, depth + .24f), roof, "Roof");
                b.Box("Recessed loading platform", new Vector3(x - 3.05f, -3.38f, z), new Vector3(1.63f, .27f, depth), 0x615952, "Ground");
                b.Box("Deep canopy over loading bays", new Vector3(x - 3.18f, -1.96f, z), new Vector3(1.34f, .14f, depth + .11f), iron, "Roof");
                for (int bay = -1; bay <= 1; bay++)
                {
                    float doorZ = z + bay * depth * .3f;
                    b.Box("Freight roller shutter", new Vector3(x - 2.747f, -2.69f, doorZ), new Vector3(.081f, 1.21f, 1.12f),
                        0x4d4c50, "Metal");
                    b.Box("Canopy stanchion", new Vector3(x - 3.75f, -2.65f, doorZ + .63f),
                        new Vector3(.09f, 1.42f, .09f), iron, "Metal");
                    b.Glow("Loading-bay lamp", new Vector3(x - 2.88f, -2.10f, doorZ),
                        new Vector3(.082f, .104f, .35f), amber);
                }
            }

            void Container(float x, float z, uint color)
            {
                b.Box("Freight container shell", new Vector3(x, -3.33f, z), new Vector3(1.04f, .81f, 1.95f), color, "Metal");
                for (int rib = -4; rib <= 4; rib++)
                    b.Box("Container side rib", new Vector3(x - .535f, -3.31f, z + rib * .191f),
                        new Vector3(.036f, .71f, .032f), color, "Metal");
            }
        }
    }
}
