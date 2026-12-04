using UnityEngine;

namespace YesterdayConvoy.Editor
{
    public static partial class FormationBackdropTools
    {
        static void ElevatedInterchange(Backdrop b)
        {
            const uint concrete = 0x817e91;
            const uint paleConcrete = 0xa29aab;
            const uint shadow = 0x555364;

            b.Box("City floor below the viaduct", new Vector3(0, -7.1f, 3), new Vector3(62, .4f, 42), 0x706c89, "Ground");
            for (int side = -1; side <= 1; side += 2)
            {
                for (int block = 0; block < 3; block++)
                {
                    float z = -5.4f + block * 5.4f;
                    float roof = -2.65f + block * .28f;
                    InterchangeBuilding(b, side * 13.9f, z, roof, 3.8f, 3.7f, block == 1);
                    InterchangeBuilding(b, side * 19.2f, z + 1.6f, roof - .6f, 4.2f, 3.4f, false);
                }

                b.Box("Street between the towers", new Vector3(side * 16.65f, -6.87f, .65f),
                    new Vector3(1.45f, .04f, 20), 0x656478, "Ground");
                for (int lane = -3; lane <= 5; lane++)
                    b.Box("Street lane dash", new Vector3(side * 16.65f, -6.84f, lane * 1.9f),
                        new Vector3(.055f, .025f, .54f), 0xaaa0a0);
            }

            for (int block = -5; block <= 5; block++)
            {
                float x = block * 3.6f;
                float roof = -1.9f + .42f * Mathf.Sin(block * 1.88f);
                InterchangeBuilding(b, x, 10.95f, roof, 2.8f, 2.65f, block % 3 == 0);
                InterchangeBuilding(b, x + 1.3f, 15.1f, roof - .9f, 3.2f, 3.25f, false);
            }

            for (int pier = -2; pier <= 2; pier++)
            {
                b.Glow("Amber marker at the capital", new Vector3(pier * 5f, -.57f, -4.51f), new Vector3(.36f, .085f, .024f), 0xe4b478);
                b.Arch("Low rail viaduct span", new Vector3(pier * 4.70f, -5.86f, 7.16f), 4.27f, 4.86f, .85f, .36f, concrete);
            }

            b.Box("Rail bed behind the main deck", new Vector3(-2.6f, -.91f, 6.9f), new Vector3(26.5f, .27f, 1.72f), concrete, "Ground");
            for (int rail = -1; rail <= 1; rail += 2)
                b.Tube("Rail line at the station", new Vector3(-16, -.74f, 6.9f + rail * .35f),
                    new Vector3(10.8f, -.74f, 6.9f + rail * .35f), .036f, paleConcrete, "Metal");

            Vector3 TrackPoint(int segment)
            {
                float angle = segment * .106f;
                return new Vector3(10.6f + 9.6f * Mathf.Sin(angle), -.90f, 6.90f + 9.6f * (1 - Mathf.Cos(angle)));
            }

            for (int segment = 0; segment < 12; segment++)
            {
                Vector3 from = TrackPoint(segment);
                Vector3 to = TrackPoint(segment + 1);
                Vector3 middle = (from + to) * .5f;
                Vector3 span = to - from;
                float yaw = -Mathf.Atan2(span.z, span.x) * Mathf.Rad2Deg;
                b.Box("Curved approach rail bed", middle, new Vector3(span.magnitude + .09f, .28f, 1.72f), concrete, "Ground", yaw);
                Vector3 normal = new Vector3(-span.z, 0, span.x).normalized * .35f;
                Vector3 rise = Vector3.up * .17f;
                b.Tube("Curved rail inside", from + normal + rise, to + normal + rise, .035f, paleConcrete, "Metal");
                b.Tube("Curved rail outside", from - normal + rise, to - normal + rise, .035f, paleConcrete, "Metal");
                if (segment % 3 == 1)
                    b.Box("Pier beneath the curved line", new Vector3(middle.x, -3.15f, middle.z),
                        new Vector3(.54f, 4.32f, .78f), concrete, "Wall", yaw);
            }

            b.Box("Station canopy", new Vector3(-4.9f, .91f, 7.87f), new Vector3(10.8f, .17f, 1.28f), paleConcrete, "Roof");
            for (int post = -2; post <= 2; post++)
                b.Box("Canopy post", new Vector3(-4.9f + post * 2.38f, -.08f, 8.21f),
                    new Vector3(.12f, 1.77f, .16f), shadow, "Metal");

            for (int carriage = 0; carriage < 4; carriage++)
            {
                float x = -9.1f + carriage * 2.56f;
                b.Box("Commuter carriage body", new Vector3(x, -.28f, 6.92f), new Vector3(2.48f, .76f, .90f), 0x8c8794, "Metal");
                b.Box("Commuter carriage pitched roof cap", new Vector3(x, .11f, 6.92f),
                    new Vector3(2.38f, .1f, .81f), 0xada5af, "Roof");
                b.Box("Dark band behind the train windows", new Vector3(x, -.22f, 6.46f), new Vector3(2.23f, .33f, .035f), shadow);
                for (int window = -2; window <= 2; window++)
                    b.Glow("Lit commuter window", new Vector3(x + window * .38f, -.19f, 6.433f),
                        new Vector3(.23f, .17f, .024f), 0xe5ba81);
            }
        }

        static void InterchangeBuilding(Backdrop b, float x, float z, float roof, float width, float depth, bool plant)
        {
            const float street = -6.88f;
            float height = roof - street;
            b.Box("Setback city building", new Vector3(x, street + height * .5f, z), new Vector3(width, height, depth), 0x827c92, "Wall");
            b.Box("Aggregate roof parapet", new Vector3(x, roof, z), new Vector3(width + .08f, .18f, depth + .08f), 0xb0a5af, "Roof");
            b.Box("Recessed roof surface", new Vector3(x, roof + .11f, z), new Vector3(width - .20f, .07f, depth - .20f), 0x8e879a, "Ground");
            for (int level = 1; level <= 2; level++)
            {
                float y = roof - level * .71f;
                float face = z - depth * .5f;
                b.Box("Recessed city window strip", new Vector3(x, y, face - .012f), new Vector3(width * .79f, .22f, .035f), 0x5e576d);
                for (int light = -1; light <= 1; light++)
                    b.Glow("Muted golden office light", new Vector3(x + (light + .23f * level) * width * .24f, y, face - .036f),
                        new Vector3(width * .105f, .11f, .022f), 0xbb965f);
            }

            if (!plant) return;
            b.Box("Rooftop ventilation cabinet", new Vector3(x + .36f, roof + .33f, z), new Vector3(1.12f, .42f, 1.40f), 0x9e96a2, "Metal");
            for (int fan = -1; fan <= 1; fan += 2)
            {
                float fanZ = z + fan * .34f;
                b.Tube("Rooftop axial fan", new Vector3(x + .36f, roof + .54f, fanZ), new Vector3(x + .36f, roof + .58f, fanZ),
                    .24f, 0x595465, "Metal");
                b.Box("Axial fan guard", new Vector3(x + .36f, roof + .59f, fanZ), new Vector3(.41f, .015f, .05f), 0xb1a9b2, "Metal");
            }
            b.Box("Ochre roof maintenance rail", new Vector3(x, roof + .28f, z - depth * .5f + .12f),
                new Vector3(width - .45f, .035f, .045f), 0xaa844e, "Metal");
        }

        static void Saltworks(Backdrop b)
        {
            const uint salt = 0xe0cbc4;
            const uint silt = 0x9f746a;
            const uint rust = 0x9b6047;
            const uint iron = 0x574b46;

            b.Box("Salt crust at the working level", new Vector3(0, -2.10f, 1), new Vector3(46, .28f, 29), 0xc3a7a1, "Ground");
            for (int tier = 0; tier < 3; tier++)
            {
                float top = -.82f + tier * .92f;
                for (int span = -5; span <= 5; span++)
                {
                    float x = span * 3.68f;
                    float z = 8.01f + tier * 1.89f + .31f * Mathf.Sin(span * 1.88f);
                    SaltLedge(b, new Vector3(x, top, z), new Vector3(4.25f, 1.4f, 2.9f), 0, 3 * span + tier);
                }

                for (int side = -1; side <= 1; side += 2)
                    for (int span = -3; span <= 3; span++)
                    {
                        float x = side * (15.9f + tier * 1.79f + .56f * Mathf.Cos(span * .62f - .3f));
                        float z = span * 2.9f - .24f;
                        SaltLedge(b, new Vector3(x, top, z), new Vector3(3.38f, 1.3f, 2.70f), side * 90, span + 3 * tier);
                    }
            }

            for (int span = -7; span <= 7; span++)
            {
                float x = span * 1.82f;
                b.Rock("Ragged salt spill below the apron", new Vector3(x, -1.82f, -4.92f - .49f * Mathf.Cos(span * 1.43f)),
                    new Vector3(2.30f, .34f, 1.25f), span % 3 == 0 ? silt : salt, "Stone", span * 17f, span + 17);
            }

            foreach (float z in new[] { -2.20f, 1.48f })
                b.Rock("Ochre slabs beside the salt cut", new Vector3(12.19f, -.99f, z), new Vector3(1.15f, 1.80f, 1.49f),
                    0x8a715b, "Stone", -17, (int)(z * 10) + 30);

            for (int span = -3; span <= 2; span++)
            {
                float x = span * 3.23f;
                const float conveyorZ = 5.92f;
                b.Box("Salt conveyor loaded belt", new Vector3(x, .70f, conveyorZ), new Vector3(3.20f, .16f, .74f), iron, "Metal");
                foreach (int side in new[] { -1, 1 })
                {
                    float z = conveyorZ + side * .385f;
                    b.Box("Rusted conveyor edge beam", new Vector3(x, .80f, z), new Vector3(3.22f, .15f, .09f), rust, "Metal");
                    b.Tube("Conveyor diagonal trestle brace", new Vector3(x - 1.40f, -.89f, z), new Vector3(x + 1.40f, .68f, z), .041f, iron, "Metal");
                    b.Tube("Conveyor trestle brace return", new Vector3(x + 1.40f, -.89f, z), new Vector3(x - 1.40f, .68f, z), .041f, rust, "Metal");
                }

                b.Box("Conveyor support leg", new Vector3(x - 1.54f, -.25f, conveyorZ), new Vector3(.15f, 1.84f, .76f), iron, "Metal");
                for (int lump = -2; lump <= 2; lump++)
                    b.Rock("Raw salt carried on the belt", new Vector3(x + lump * .59f, .90f, conveyorZ),
                        new Vector3(.43f + .05f * (lump & 1), .28f, .54f), salt, "Stone", lump * 27f, span * 8 + lump + 32);
            }

            b.Box("Transfer house stone walls", new Vector3(8.8f, .36f, 6.1f), new Vector3(1.62f, 2.37f, 1.57f), 0xb09a86, "Wall");
            b.Gable("Oxide roof of the transfer house", new Vector3(8.8f, 1.79f, 6.1f), new Vector3(1.96f, .55f, 1.95f), 0xa46a53);
            b.Box("Dark vent on the transfer house", new Vector3(8.8f, .39f, 5.30f), new Vector3(.52f, .76f, .05f), iron, "Metal");
            b.Tube("Outbound conveyor rust truss", new Vector3(9.48f, 1.24f, 6.19f), new Vector3(12.34f, .14f, 6.98f), .13f, rust, "Metal");
            b.Tube("Outbound conveyor outer support", new Vector3(9.48f, 1.29f, 6.69f), new Vector3(12.34f, .19f, 7.48f), .13f, rust, "Metal");

            foreach (float x in new[] { -13.5f, -11.8f })
            {
                b.Tube("Chalk-coated salt silo", new Vector3(x, -1.93f, 6.24f), new Vector3(x, 1.49f, 6.24f), .60f, 0xb6a18e, "Wall");
                foreach (float collar in new[] { -.9f, .42f, 1.44f })
                    b.Tube("Silo rust collar", new Vector3(x, collar - .045f, 6.24f), new Vector3(x, collar + .045f, 6.24f), .64f, rust, "Metal");
            }
        }

        static void SaltLedge(Backdrop b, Vector3 top, Vector3 size, float yaw, int seed)
        {
            b.Rock("Rose-colored salt seam", top - Vector3.up * (size.y * .44f), size, 0xaa7e73, "Stone", yaw, seed + 40);
            b.Rock("Broken chalk cap at the quarry bench", top - Vector3.up * .06f,
                new Vector3(size.x * 1.04f, .31f, size.z * 1.02f), 0xd5bfb6, "Stone", yaw, seed + 40);
        }

        static void BasaltHeatExchange(Backdrop b)
        {
            const uint copper = 0xac6e4e;
            const uint casing = 0x5a5759;
            const uint rib = 0x7d7571;
            const uint clamp = 0x403d42;

            b.Box("Ash bed below the exchange deck", new Vector3(0, -1.83f, 1), new Vector3(49, .3f, 34), 0x343235, "Ground");
            for (int outcrop = -6; outcrop <= 6; outcrop++)
            {
                float x = outcrop * 2.58f;
                float profile = .39f * Mathf.Sin(outcrop * 1.77f);
                uint rock = outcrop % 3 == 0 ? 0x504c51u : 0x39363bu;
                b.Rock("Cleft in the tall basalt back wall", new Vector3(x, .87f + profile, 9.4f + profile),
                    new Vector3(3.13f, 3.7f + profile, 3.37f), rock, "Stone", outcrop * 19, outcrop + 15);
                b.Rock("Low crag below the pipe bridge", new Vector3(x, -1.05f, 7.4f + profile),
                    new Vector3(3.20f, 1.38f, 2.04f), rock, "Stone", outcrop * 14, outcrop + 24);
                b.Rock("Basalt ribs along the near apron", new Vector3(x, -1.40f, -6.25f + profile),
                    new Vector3(2.72f, 1.09f, 1.55f), rock, "Stone", outcrop * 21, outcrop + 44);
            }

            for (int side = -1; side <= 1; side += 2)
                for (int outcrop = -3; outcrop <= 3; outcrop++)
                {
                    float z = outcrop * 2.02f;
                    b.Rock("Rock shoulder beside the exchange deck", new Vector3(side * (12.75f + .32f * Mathf.Sin(outcrop)), -.65f, z),
                        new Vector3(1.84f, 1.93f, 2.49f), outcrop % 2 == 0 ? 0x49464bu : 0x3d393fu, "Stone", side * 25, outcrop + 19);
                    b.Rock("Outer basalt ridge", new Vector3(side * 17.90f, -.29f + .22f * Mathf.Sin(outcrop), z),
                        new Vector3(2.75f, 2.60f, 2.71f), 0x454147, "Stone", side * 42, outcrop + 52);
                }

            const float headerZ = 5.19f;
            const float bendX = 13.1f;
            const float bendRadius = 1.18f;
            const float returnX = bendX + bendRadius;
            foreach (float y in new[] { .45f, 1.05f })
            {
                b.Tube("Long copper header along the rear deck", new Vector3(-14.5f, y, headerZ), new Vector3(bendX, y, headerZ), .23f, copper, "Metal");
                for (int part = 0; part < 7; part++)
                {
                    float start = part * Mathf.PI / 14;
                    float end = (part + 1) * Mathf.PI / 14;
                    Vector3 Point(float angle) => new(bendX + bendRadius * Mathf.Sin(angle), y, headerZ - bendRadius * (1 - Mathf.Cos(angle)));
                    b.Tube("Curved copper section at the far corner", Point(start - .016f), Point(end + .016f), .23f, copper, "Metal");
                }

                b.Tube("Return pipe beside the blue gate", new Vector3(returnX, y, headerZ - bendRadius), new Vector3(returnX, y, -3.38f), .23f, copper, "Metal");
                b.Tube("Return pipe down to the bed", new Vector3(returnX, y, -3.27f), new Vector3(returnX, y - .67f, -3.92f), .23f, copper, "Metal");
                foreach (float x in new[] { -11.70f, -7.20f, -3.42f, .46f, 4.46f, 9.71f, 11.38f })
                    b.Tube("Steel collar across the copper header", new Vector3(x - .11f, y, headerZ), new Vector3(x + .11f, y, headerZ), .28f, clamp, "Metal");
                foreach (float z in new[] { -2.60f, -.75f, 1.02f, 3.14f })
                    b.Tube("Steel collar across the return pipe", new Vector3(returnX, y, z - .10f), new Vector3(returnX, y, z + .10f), .28f, clamp, "Metal");
            }

            b.Box("Foundation at the underground return", new Vector3(returnX, -1.43f, -3.92f),
                new Vector3(1.09f, .47f, 1.14f), casing, "Stone");
            b.Tube("Copper drain into the foundation", new Vector3(returnX, -1.18f, -3.92f),
                new Vector3(returnX, .39f, -3.92f), .24f, copper, "Metal");
            b.Tube("Steel seal over the return foundation", new Vector3(returnX, -1.21f, -3.92f),
                new Vector3(returnX, -1.03f, -3.92f), .37f, clamp, "Metal");

            foreach (float x in new[] { -9.55f, -1.72f, 6.04f, 10.1f })
                BasaltExchanger(b, new Vector3(x, .06f, 5.71f), 2.65f);
            BasaltExchanger(b, new Vector3(14.31f, -.18f, 2.90f), 2.26f);

            for (int landing = 0; landing < 3; landing++)
            {
                float y = -1.04f + landing * .39f;
                float z = -1.58f + landing * 2.19f;
                const float x = 16.58f;
                b.Box("Service landing in the rock cut", new Vector3(x, y, z), new Vector3(1.63f, .16f, 1.62f), casing, "Ground");
                b.Box("Ochre safety rail on the service landing", new Vector3(x + .78f, y + .48f, z), new Vector3(.04f, .05f, 1.59f), copper, "Metal");
                b.Box("Service lamp stem", new Vector3(x + .46f, y + .48f, z - .45f), new Vector3(.055f, .96f, .055f), rib, "Metal");
                b.Glow("Amber lamp in the basalt cut", new Vector3(x + .46f, y + .97f, z - .45f), new Vector3(.23f, .065f, .16f), 0xe4a250);
            }

            b.Tube("Surge tank beside the service landings", new Vector3(16.61f, -.24f, 4.01f),
                new Vector3(16.61f, 1.12f, 4.01f), .39f, casing, "Metal");
            b.Tube("Narrow return at the top of the surge tank", new Vector3(16.61f, .92f, 4.01f),
                new Vector3(16.61f, 1.39f, 4.01f), .15f, copper, "Metal");
        }

        static void BasaltExchanger(Backdrop b, Vector3 origin, float width)
        {
            b.Box("Exchange housing with a ribbed facade", origin + new Vector3(0, .72f, 0), new Vector3(width, 1.51f, 1.63f), 0x666267, "Metal");
            b.Box("Recessed face inside the exchanger", origin + new Vector3(0, .93f, -.827f), new Vector3(width * .76f, .87f, .04f), 0x3c393f, "Metal");
            for (int fin = -6; fin <= 6; fin++)
                b.Box("Vertical exchange cabinet cooling fin", origin + new Vector3(fin * width * .058f, .93f, -.873f),
                    new Vector3(.048f, .75f, .091f), 0x88817b, "Metal");
            b.Box("Recess between housing and foundation", origin + new Vector3(0, .15f, -.80f),
                new Vector3(width * .87f, .27f, .18f), 0x343034, "Metal");
            b.Glow("Hot access slit below the radiator", origin + new Vector3(0, .20f, -.90f),
                new Vector3(width * .46f, .061f, .025f), 0xffb668);
        }
    }
}
