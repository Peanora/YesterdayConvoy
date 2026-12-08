using UnityEngine;

namespace YesterdayConvoy.Editor
{
    public static partial class FormationBackdropTools
    {
        static void ElevatedInterchange(Backdrop b)
        {
            // Arknights Lungmen/Rhodes signature cool lavender-grey dusk height fog veiling deep city streets
            b.SetAtmosphere(new Atmosphere
            {
                FogRgb = 0x8F8EA9, FogBottomY = -7.0f, FogTopY = -1.6f, FogStrength = 0.72f,
                AoBottomY = -6.8f, AoTopY = -1.5f, AoStrength = 0.34f,
                Wetness = 0f, PuddleScale = 0.14f, PuddleRgb = 0x7A849A
            });

            // Dusk avenue floor below viaduct
            b.Box("City street floor below the viaduct", new Vector3(0, -7.1f, 3), new Vector3(68, .4f, 46), 0x8C8EA0, "Ground",
                worldScale: .14f, castShadow: false);

            // Dusk lit avenues running under both sides of the elevated station
            for (int side = -1; side <= 1; side += 2)
            {
                float streetX = side * 16.5f;
                b.ArchBox("Dusk urban avenue asphalt", new Vector3(streetX, -6.86f, 1.0f), new Vector3(3.4f, .06f, 28f),
                    "Ground", 0xD2D4DF, 1f, 7f, castShadow: false, gloss: .26f);
                for (int lamp = -3; lamp <= 4; lamp++)
                {
                    float lz = lamp * 3.1f;
                    b.Box("Dusk avenue lamp pole", new Vector3(streetX - side * 1.45f, -5.95f, lz), new Vector3(.08f, 1.8f, .08f), 0x525665);
                    b.Glow("Warm dusk avenue streetlamp", new Vector3(streetX - side * 1.25f, -5.06f, lz), new Vector3(.28f, .10f, .18f), 0xFFCA7A);
                }

                // Multi-story UV-mapped urban mid-rise towers flanking the viaduct
                for (int block = 0; block < 4; block++)
                {
                    float z = -6.8f + block * 5.05f;
                    float roof = -2.45f + (block % 3) * .42f;
                    InterchangeBuilding(b, side * 13.75f, z, roof, 3.65f, 3.85f, block != 0, block % 2 == 1);
                    InterchangeBuilding(b, side * 19.65f, z + 1.2f, roof - .35f, 4.35f, 4.05f, block % 2 == 0, block == 2);
                }
            }

            // Northern city skyline towers receding into lavender dusk haze
            for (int block = -6; block <= 6; block++)
            {
                float x = block * 3.75f;
                float roof = -1.75f + .55f * Mathf.Sin(block * 1.65f);
                InterchangeBuilding(b, x, 11.4f, roof, 3.10f, 2.95f, block % 2 == 0, block % 3 == 0);
                InterchangeBuilding(b, x + 1.4f, 15.6f, roof - .65f, 3.45f, 3.35f, false, false);
            }

            // Viaduct piers & under-deck conduits + clearance markers
            for (int pier = -2; pier <= 2; pier++)
            {
                float px = pier * 5.0f;
                b.ArchBox("South viaduct concrete fascia", new Vector3(px, -.62f, -4.42f), new Vector3(4.96f, .78f, .32f),
                    "Pier", 0xD8D9E0, 1.2f, 1f, castShadow: true, gloss: .14f);
                b.Glow("Amber marker at viaduct pier", new Vector3(px, -.56f, -4.60f), new Vector3(.38f, .09f, .03f), 0xF2B96E);
                b.Arch("Low rail viaduct arch span", new Vector3(pier * 4.72f, -6.10f, 7.16f), 4.32f, 5.10f, .88f, .38f, 0xA8AAB8, "Pier");
            }

            // Parallel lower-tier commuter rail viaduct with crushed ballast + sleepers + tracks
            b.ArchBox("Rail viaduct concrete deck", new Vector3(-2.6f, -.94f, 6.92f), new Vector3(27.0f, .34f, 2.05f),
                "Pier", 0xCFD0DB, 6f, 1f, castShadow: true, gloss: .14f);
            b.ArchBox("Rail ballast and steel tracks", new Vector3(-2.6f, -.755f, 6.92f), new Vector3(26.8f, .05f, 1.56f),
                "Track", 0xE2E2E8, 12f, 1f, castShadow: false, gloss: .22f);

            // Overhead steel catenary gantries
            for (int portal = -3; portal <= 2; portal++)
            {
                float gx = portal * 4.6f + .5f;
                b.Box("Catenary gantry north post", new Vector3(gx, .15f, 7.82f), new Vector3(.12f, 1.85f, .12f), 0x4E5362, "Metal", castShadow: true);
                b.Box("Catenary gantry south post", new Vector3(gx, .15f, 6.02f), new Vector3(.12f, 1.85f, .12f), 0x4E5362, "Metal", castShadow: true);
                b.Box("Catenary cross truss", new Vector3(gx, 1.02f, 6.92f), new Vector3(.10f, .14f, 1.94f), 0x626776, "Metal", castShadow: true);
            }

            // Sweeping curved elevated concrete overpass ramp toward upper-right
            Vector3 TrackPoint(int segment)
            {
                float angle = segment * .108f;
                return new Vector3(10.6f + 9.6f * Mathf.Sin(angle), -.92f, 6.92f + 9.6f * (1 - Mathf.Cos(angle)));
            }
            for (int segment = 0; segment < 13; segment++)
            {
                Vector3 from = TrackPoint(segment);
                Vector3 to = TrackPoint(segment + 1);
                Vector3 middle = (from + to) * .5f;
                Vector3 span = to - from;
                float yaw = -Mathf.Atan2(span.z, span.x) * Mathf.Rad2Deg;
                b.ArchBox("Curved overpass concrete deck", middle, new Vector3(span.magnitude + .14f, .34f, 1.95f),
                    "Pier", 0xCBCAD8, 1f, 1f, yaw, castShadow: true, gloss: .14f);
                b.ArchBox("Curved overpass track bed", middle + Vector3.up * .185f, new Vector3(span.magnitude + .12f, .05f, 1.48f),
                    "Track", 0xDCDCE4, 1f, 1f, yaw, castShadow: false, gloss: .22f);
                if (segment % 3 == 1)
                    b.ArchBox("Pier beneath curved overpass", new Vector3(middle.x, -3.65f, middle.z),
                        new Vector3(.62f, 5.20f, .86f), "Pier", 0xB8B8C8, 1f, 2f, yaw, castShadow: true);
            }

            // Station platform canopy
            b.BevelBox("Station canopy concrete slab", new Vector3(-4.8f, .92f, 7.98f), new Vector3(11.4f, .18f, 1.44f),
                0xC4C2CE, "Roof", castShadow: true);
            for (int post = -2; post <= 2; post++)
                b.Box("Station canopy steel column", new Vector3(-4.8f + post * 2.45f, -.04f, 8.26f),
                    new Vector3(.13f, 1.78f, .16f), 0x4E5060, "Metal", castShadow: true);

            // Sleek UV-mapped articulated silver-and-amber commuter train with warm glowing windows
            for (int carriage = 0; carriage < 4; carriage++)
            {
                float x = -9.1f + carriage * 2.60f;
                b.ArchBox("Commuter train carriage", new Vector3(x, -.24f, 6.92f), new Vector3(2.50f, .82f, .92f),
                    "Train", 0xFFFFFF, 1f, 1f, castShadow: true, metallic: .35f, gloss: .48f, glowThreshold: .52f, glowRgb: 0xFFCE78);
                b.BevelBox("Commuter train roof fairing", new Vector3(x, .20f, 6.92f), new Vector3(2.38f, .12f, .82f),
                    0xBDBCC8, "Metal", castShadow: true, metallic: .30f, gloss: .36f);
            }
        }

        static void InterchangeBuilding(Backdrop b, float x, float z, float roof, float width, float depth, bool hvac, bool waterTank)
        {
            const float street = -6.92f;
            float height = Mathf.Max(1.6f, roof - street);
            float tileX = Mathf.Max(1f, Mathf.Round(width / 2.2f));
            float tileY = Mathf.Max(1f, Mathf.Round(height / 2.4f));

            // Main UV-mapped multi-story concrete facade with auto warm lit office windows
            b.ArchBox("Urban concrete tower facade", new Vector3(x, street + height * .5f, z), new Vector3(width, height, depth),
                "Facade", 0xD6D7E2, tileX, tileY, castShadow: true, metallic: .06f, gloss: .24f, glowThreshold: .56f, glowRgb: 0xFFBE66);

            // Recessed rooftop slab + raised concrete parapet rim
            b.ArchBox("Tower rooftop gravel slab", new Vector3(x, roof + .03f, z), new Vector3(width - .22f, .10f, depth - .22f),
                "Roof", 0xCECFD9, 1.5f, 1.5f, castShadow: false, metallic: .02f, gloss: .14f);
            float pw = .16f;
            b.Box("Roof parapet north", new Vector3(x, roof + .14f, z + depth * .5f - pw * .5f), new Vector3(width + .06f, .22f, pw), 0xB8B8C4, "Pier");
            b.Box("Roof parapet south", new Vector3(x, roof + .14f, z - depth * .5f + pw * .5f), new Vector3(width + .06f, .22f, pw), 0xB8B8C4, "Pier");
            b.Box("Roof parapet west", new Vector3(x - width * .5f + pw * .5f, roof + .14f, z), new Vector3(pw, .22f, depth), 0xB8B8C4, "Pier");
            b.Box("Roof parapet east", new Vector3(x + width * .5f - pw * .5f, roof + .14f, z), new Vector3(pw, .22f, depth), 0xB8B8C4, "Pier");

            if (hvac)
            {
                // Detailed UV-mapped rooftop HVAC chiller unit + penthouse + metal safety railing
                b.ArchBox("Rooftop HVAC chiller cabinet", new Vector3(x + width * .16f, roof + .34f, z - depth * .08f),
                    new Vector3(width * .38f, .46f, depth * .42f), "Hvac", 0xDFE0E8, 1f, 1f, castShadow: true, metallic: .35f, gloss: .34f);
                b.ArchBox("Rooftop access penthouse", new Vector3(x - width * .24f, roof + .44f, z + depth * .20f),
                    new Vector3(width * .28f, .64f, depth * .28f), "Pier", 0xC9CAD6, 1f, 1f, castShadow: true, metallic: .08f, gloss: .18f);
                b.Box("Rooftop metal handrail", new Vector3(x, roof + .34f, z - depth * .5f + .14f),
                    new Vector3(width - .40f, .04f, .04f), 0xA89268, "Metal");
            }

            if (waterTank)
            {
                float tx = x - width * .24f, tz = z - depth * .18f;
                for (int leg = 0; leg < 4; leg++)
                {
                    float ox = (leg % 2 == 0 ? -.22f : .22f);
                    float oz = (leg < 2 ? -.22f : .22f);
                    b.Box("Water tank steel leg", new Vector3(tx + ox, roof + .34f, tz + oz), new Vector3(.05f, .54f, .05f), 0x525663, "Metal");
                }
                b.ArchCylinder("Rooftop cylindrical water tank", new Vector3(tx, roof + .56f, tz), new Vector3(tx, roof + 1.18f, tz),
                    .34f, "Hvac", 0xD2D4DC, 1f, 1f, metallic: .42f, gloss: .38f, castShadow: true);
            }
        }

        static void Saltworks(Backdrop b)
        {
            // Warm dusty pale salt-mist height fog softly veiling the deep cracked open-pit basin
            b.SetAtmosphere(new Atmosphere
            {
                FogRgb = 0xDFCAC2, FogBottomY = -3.6f, FogTopY = -1.25f, FogStrength = 0.56f,
                AoBottomY = -2.4f, AoTopY = .45f, AoStrength = 0.30f,
                Wetness = 0f, PuddleScale = 0.14f, PuddleRgb = 0xD8C4BC
            });

            // Deep cracked evaporite salt-pan basin floor
            b.Box("Cracked evaporite salt-pan floor", new Vector3(2f, -2.35f, .5f), new Vector3(64f, .34f, 44f),
                0xEFE0D9, "Ground", worldScale: .18f, castShadow: false);

            // Smoothly sculpted organic 3D open-pit quarry amphitheater terraces on the EAST
            var eastPitCenter = new Vector3(14.2f, 0f, -.4f);
            b.QuarryArc("East quarry lower bench ring V2", new Vector3(eastPitCenter.x, -1.78f, eastPitCenter.z),
                2.2f, 4.8f, .92f, -86f, 86f, 22, 0xDFC4BC, "Stone", 0xF0DFD8, "Bench", .22f, true);
            b.QuarryArc("East quarry middle bench ring V2", new Vector3(eastPitCenter.x, -.98f, eastPitCenter.z),
                4.2f, 7.4f, .96f, -86f, 86f, 24, 0xD8B8AF, "Stone", 0xECDBD4, "Bench", .21f, true);
            b.QuarryArc("East quarry upper bench ring V2", new Vector3(eastPitCenter.x, -.12f, eastPitCenter.z),
                6.8f, 11.4f, 1.05f, -86f, 86f, 26, 0xE2C8BF, "Stone", 0xF2E2DB, "Bench", .20f, true);

            // Scattered weathered stratified scree boulders & pale salt rubble along the quarry bench lips
            foreach (var (sx, sy, sz, sw, sh, sd, yaw, sdSeed) in new[]
            {
                (16.6f, -1.28f,  1.85f, 1.35f, .52f, 1.15f,  22f, 61),
                (17.1f, -1.30f, -2.55f, 1.50f, .58f, 1.25f, -31f, 67),
                (19.2f, -.46f,   3.20f, 1.75f, .64f, 1.40f,  15f, 73),
                (19.6f, -.48f,  -3.60f, 1.65f, .60f, 1.35f, -18f, 79),
                (15.2f, -2.14f,  -.85f, 1.10f, .38f, .95f,   40f, 83),
                (15.8f, -2.16f,  1.15f,  .85f, .32f, .82f,  -25f, 89),
            })
                b.Rock("Quarry ledge scree boulder", new Vector3(sx, sy, sz), new Vector3(sw, sh, sd),
                    0xDFC4BA, "Stone", yaw: yaw, seed: sdSeed, topSkin: "Salt", topRgb: 0xF5ECE6, worldScale: .35f, castShadow: true);

            // Continuous overlapping northern stratified pink-grey quarry cliff ledges behind the conveyor
            for (int tier = 0; tier < 3; tier++)
            {
                float topY = -.85f + tier * .96f;
                float zBase = 7.75f + tier * 2.10f;
                for (int span = -5; span <= 5; span++)
                {
                    float x = span * 3.70f + (tier % 2) * 1.45f;
                    float wave = .28f * Mathf.Sin(span * 1.35f + tier * .9f);
                    b.Rock("North stratified evaporite ledge", new Vector3(x, topY, zBase + wave),
                        new Vector3(5.65f, 1.45f, 3.25f), 0xDFC3BA, "Stone", yaw: (span * 5 + tier * 4) % 9 - 4,
                        seed: 31 + span * 3 + tier, topSkin: "Bench", topRgb: 0xEEDCD4, worldScale: .22f, castShadow: true);
                }
            }

            // Western stepped quarry access benches + bolted timber retaining cribbing + white raw salt heaps
            for (int tier = 0; tier < 2; tier++)
            {
                for (int span = -3; span <= 3; span++)
                {
                    float x = -15.6f - tier * 2.45f + .45f * Mathf.Cos(span * .85f);
                    float z = span * 3.05f;
                    b.Rock("West stratified quarry bench", new Vector3(x, -.95f + tier * .92f, z),
                        new Vector3(3.4f, 1.35f, 3.7f), 0xDCBFB6, "Stone", yaw: 90f + span * 4f,
                        seed: 109 + span + tier * 7, topSkin: "Bench", topRgb: 0xECDAD2, worldScale: .22f, castShadow: true);
                }
            }
            for (int seg = -2; seg <= 2; seg++)
            {
                float z = seg * 2.35f;
                b.ArchBox("West quarry timber retaining cribbing", new Vector3(-13.6f, -1.25f, z),
                    new Vector3(.22f, 1.15f, 2.28f), "Timber", 0xD8CCC2, 1.5f, 1f, yaw: 6f, castShadow: true);
                if (seg % 2 == 0)
                    b.Rock("Stockpiled raw salt heap", new Vector3(-14.9f, -1.15f, z + .55f),
                        new Vector3(1.65f, .95f, 1.55f), 0xF5EDE8, "Salt", yaw: seg * 29f, seed: 44 + seg, castShadow: true);
            }

            // Low grounded stratified salt-rock outcrops outside the blue gate & south wash
            foreach (var (rx, ry, rz, sx, sy, sz, yaw, seed) in new[]
            {
                (12.35f, -1.78f, -2.18f, 1.85f, .78f, 1.65f, -14f, 12),
                (12.45f, -1.80f,  1.52f, 1.92f, .82f, 1.58f,  19f, 27),
                (13.20f, -1.96f, -4.65f, 1.95f, .56f, 1.35f, -28f, 39),
                (14.15f, -1.98f,  4.45f, 1.70f, .50f, 1.40f,  22f, 51),
            })
                b.Rock("Grounded stratified salt outcrop", new Vector3(rx, ry, rz), new Vector3(sx, sy, sz),
                    0xD9B5A8, "Stone", yaw: yaw, seed: seed, topSkin: "Bench", topRgb: 0xF0DFD8, worldScale: .32f, castShadow: true);

            // Beveled weathered concrete piers below the south deck rim
            for (int p = -2; p <= 2; p++)
                b.BevelBox("Weathered concrete deck pier", new Vector3(p * 4.35f, -1.35f, -4.65f),
                    new Vector3(1.22f, 1.95f, 1.25f), 0xDCD0C5, "Wall", worldScale: .32f, castShadow: true);

            // Detailed 3D steel-truss salt-ore conveyor trestle running behind the board
            const float conveyorZ = 5.95f;
            for (int span = -3; span <= 2; span++)
            {
                float x = span * 3.24f;
                b.ArchBox("Salt conveyor loaded belt", new Vector3(x, .72f, conveyorZ), new Vector3(3.22f, .18f, .78f),
                    "Metal", 0xD8CEC8, 2f, 1f, castShadow: true, metallic: .35f, gloss: .30f);
                foreach (int side in new[] { -1, 1 })
                {
                    float z = conveyorZ + side * .41f;
                    b.Box("Rusted conveyor edge beam", new Vector3(x, .82f, z), new Vector3(3.24f, .16f, .10f), 0x8F5943, "Metal", castShadow: true);
                    b.Tube("Conveyor truss brace A", new Vector3(x - 1.42f, -.92f, z), new Vector3(x + 1.42f, .70f, z), .044f, 0x5B4D47, "Metal");
                    b.Tube("Conveyor truss brace B", new Vector3(x + 1.42f, -.92f, z), new Vector3(x - 1.42f, .70f, z), .044f, 0x8A5641, "Metal");
                }
                b.Box("Conveyor support column", new Vector3(x - 1.54f, -.25f, conveyorZ), new Vector3(.16f, 1.88f, .80f), 0x564A45, "Metal", castShadow: true);
                for (int lump = -2; lump <= 2; lump++)
                    b.Rock("Crystalline raw salt ore on belt", new Vector3(x + lump * .59f, .92f, conveyorZ),
                        new Vector3(.45f + .05f * (lump & 1), .30f, .52f), 0xF5EFEA, "Salt",
                        yaw: lump * 31f, seed: span * 8 + lump + 32, worldScale: .55f, castShadow: true);
            }

            // Corrugated-iron crusher & transfer house
            b.ArchBox("Crusher house concrete walls", new Vector3(8.85f, .38f, 6.12f), new Vector3(1.74f, 2.42f, 1.66f),
                "Wall", 0xDECFC4, 1.2f, 1.5f, castShadow: true);
            b.Gable("Corrugated rusted iron crusher roof", new Vector3(8.85f, 1.84f, 6.12f), new Vector3(2.08f, .58f, 2.04f),
                0xD6C2B8, "Roof", castShadow: true);
            b.ArchBox("Crusher house shutter door", new Vector3(8.85f, .28f, 5.28f), new Vector3(.58f, .92f, .06f),
                "Metal", 0x908680, 1f, 1f, castShadow: false);
            b.Tube("Outbound ore chute beam A", new Vector3(9.55f, 1.24f, 6.20f), new Vector3(12.45f, .14f, 7.00f), .13f, 0x8B5843, "Metal", castShadow: true);
            b.Tube("Outbound ore chute beam B", new Vector3(9.55f, 1.29f, 6.72f), new Vector3(12.45f, .19f, 7.52f), .13f, 0x8B5843, "Metal", castShadow: true);

            // Twin dusty metal storage silos on the upper-left
            foreach (float x in new[] { -13.55f, -11.75f })
            {
                b.ArchCylinder("Dusty cylindrical salt silo", new Vector3(x, -1.95f, 6.32f), new Vector3(x, 1.58f, 6.32f),
                    .66f, "Wall", 0xDED1C6, 2f, 1.5f, metallic: .18f, gloss: .22f, castShadow: true);
                foreach (float collar in new[] { -.92f, .44f, 1.50f })
                    b.Tube("Silo rust steel ring", new Vector3(x, collar - .05f, 6.32f), new Vector3(x, collar + .05f, 6.32f),
                        .70f, 0x8A5640, "Metal", metallic: .45f, gloss: .35f);
            }
        }

        static void BasaltHeatExchange(Backdrop b)
        {
            // Deep volcanic charcoal-violet chasm height fog + crisp columnar basalt contrast
            b.SetAtmosphere(new Atmosphere
            {
                FogRgb = 0x302D38, FogBottomY = -3.0f, FogTopY = -.65f, FogStrength = 0.36f,
                AoBottomY = -2.2f, AoTopY = .55f, AoStrength = 0.28f,
                Wetness = 0f, PuddleScale = 0.14f, PuddleRgb = 0x454450
            });

            // Volcanic ash & dark basalt chasm floor
            b.Box("Volcanic ash chasm floor", new Vector3(0, -1.92f, 1f), new Vector3(56f, .34f, 38f),
                0xD6D4E0, "Ground", worldScale: .20f, castShadow: false);

            // True 3D Hexagonal Columnar Basalt cliffs lining north, south, west, and east chasms
            for (int i = -11; i <= 11; i++)
            {
                float x = i * 1.48f;
                float hBack = 2.85f + .78f * Mathf.Sin(i * 1.37f) + .35f * Mathf.Cos(i * 2.91f);
                b.HexColumn("Rear hexagonal basalt column", new Vector3(x, -.55f + hBack * .5f, 9.2f + .48f * Mathf.Sin(i * 1.7f)),
                    new Vector3(1.58f, hBack, 1.58f), 0xDCDCE8, "Stone", yaw: (i % 3) * 15f, seed: i + 101, topSkin: "Ground", topRgb: 0xB8B6C8);
                b.HexColumn("Mid basalt step column", new Vector3(x + .45f, -1.05f + (hBack * .45f), 7.55f + .32f * Mathf.Cos(i * 2.1f)),
                    new Vector3(1.42f, hBack * .55f, 1.42f), 0xCECCDA, "Stone", yaw: (i % 4) * 12f, seed: i + 203, topSkin: "Ground", topRgb: 0xABA8BC);
                if (i % 2 == 0)
                    b.HexColumn("South chasm basalt column", new Vector3(x, -1.35f, -6.15f + .45f * Mathf.Sin(i * 1.9f)),
                        new Vector3(1.68f, 1.25f + .35f * Mathf.Abs(Mathf.Sin(i)), 1.68f), 0xC8C6D6, "Stone", yaw: i * 18f, seed: i + 307, topSkin: "Ground", topRgb: 0xA6A4B8);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                for (int row = -5; row <= 5; row++)
                {
                    float z = row * 1.42f;
                    float hInner = 1.65f + .55f * Mathf.Sin(row * 1.9f + side);
                    float hOuter = 2.65f + .75f * Mathf.Cos(row * 1.4f - side);
                    b.HexColumn("Side basalt shoulder column", new Vector3(side * (12.85f + .35f * Mathf.Sin(row * 1.5f)), -1.85f + hInner * .5f, z),
                        new Vector3(1.48f, hInner, 1.48f), 0xD2D0DE, "Stone", yaw: row * 14f, seed: row + 409 + side * 13, topSkin: "Ground", topRgb: 0xB0AEC2);
                    b.HexColumn("Outer basalt cliff column", new Vector3(side * (17.95f + .42f * Mathf.Cos(row * 1.2f)), -1.85f + hOuter * .5f, z + .35f),
                        new Vector3(1.75f, hOuter, 1.75f), 0xC2C0D0, "Stone", yaw: row * 21f, seed: row + 521 + side * 19, topSkin: "Ground", topRgb: 0xA2A0B4);
                }
            }

            // Burnished riveted oxidized copper geothermal heat-exchange twin pipelines
            const float headerZ = 5.22f;
            const float bendX = 13.1f;
            const float bendRadius = 1.18f;
            const float returnX = bendX + bendRadius;
            foreach (float y in new[] { .46f, 1.08f })
            {
                b.ArchCylinder("Riveted copper header pipeline", new Vector3(-14.6f, y, headerZ), new Vector3(bendX, y, headerZ),
                    .25f, "Copper", 0xF0DFD2, 1f, 7f, metallic: .58f, gloss: .52f, castShadow: true);
                for (int part = 0; part < 8; part++)
                {
                    float start = part * Mathf.PI / 16f;
                    float end = (part + 1) * Mathf.PI / 16f;
                    Vector3 Pt(float a) => new(bendX + bendRadius * Mathf.Sin(a), y, headerZ - bendRadius * (1 - Mathf.Cos(a)));
                    b.ArchCylinder("Curved copper elbow segment", Pt(start - .018f), Pt(end + .018f),
                        .25f, "Copper", 0xF0DFD2, 1f, .6f, metallic: .58f, gloss: .52f, castShadow: true);
                }
                b.ArchCylinder("Riveted copper return pipeline", new Vector3(returnX, y, headerZ - bendRadius), new Vector3(returnX, y, -3.40f),
                    .25f, "Copper", 0xF0DFD2, 1f, 3.5f, metallic: .58f, gloss: .52f, castShadow: true);
                b.ArchCylinder("Copper drop into cooling pit", new Vector3(returnX, y, -3.28f), new Vector3(returnX, y - .72f, -3.96f),
                    .25f, "Copper", 0xE6D3C5, 1f, 1f, metallic: .58f, gloss: .52f, castShadow: true);

                foreach (float x in new[] { -11.7f, -7.2f, -3.4f, .46f, 4.46f, 9.7f, 11.4f })
                    b.Tube("Bolted steel pipe flange", new Vector3(x - .12f, y, headerZ), new Vector3(x + .12f, y, headerZ),
                        .31f, 0x45424A, "Grate", metallic: .52f, gloss: .38f, castShadow: true);
                foreach (float z in new[] { -2.6f, -.75f, 1.02f, 3.14f })
                    b.Tube("Bolted steel return flange", new Vector3(returnX, y, z - .11f), new Vector3(returnX, y, z + .11f),
                        .31f, 0x45424A, "Grate", metallic: .52f, gloss: .38f, castShadow: true);
            }

            // Underground return concrete housing
            b.ArchBox("Return pipe concrete foundation", new Vector3(returnX, -1.42f, -3.96f), new Vector3(1.22f, .54f, 1.24f),
                "Wall", 0xCFCBD2, 1f, 1f, castShadow: true);
            b.ArchCylinder("Copper vertical drain", new Vector3(returnX, -1.20f, -3.96f), new Vector3(returnX, .42f, -3.96f),
                .25f, "Copper", 0xE8D6C8, 1f, 1f, metallic: .58f, gloss: .52f, castShadow: true);

            // Heavy gunmetal louvered heat-exchanger collectors with glowing warm amber cooling slits
            foreach (float x in new[] { -9.55f, -1.72f, 6.04f, 10.1f })
                BasaltExchanger(b, new Vector3(x, .06f, 5.75f), 2.75f);
            BasaltExchanger(b, new Vector3(14.32f, -.18f, 2.90f), 2.34f);

            // Grated steel maintenance landings with amber pole worklamps
            for (int landing = 0; landing < 3; landing++)
            {
                float y = -1.04f + landing * .40f;
                float z = -1.62f + landing * 2.22f;
                const float x = 16.58f;
                b.ArchBox("Grated steel service catwalk", new Vector3(x, y, z), new Vector3(1.74f, .16f, 1.70f),
                    "Grate", 0xD2D4DC, 1.5f, 1.5f, castShadow: true, metallic: .48f, gloss: .34f);
                b.Box("Copper safety handrail", new Vector3(x + .82f, y + .48f, z), new Vector3(.05f, .05f, 1.66f), 0xB87652, "Copper", metallic: .55f, gloss: .46f);
                b.Box("Service lamp post", new Vector3(x + .48f, y + .50f, z - .46f), new Vector3(.06f, .98f, .06f), 0x625F68, "Grate");
                b.Glow("Warm amber maintenance lamp", new Vector3(x + .48f, y + 1.00f, z - .46f), new Vector3(.24f, .075f, .17f), 0xFFB85C);
            }

            // South concrete retaining fascia with recessed warm amber strip lights
            for (int seg = -2; seg <= 2; seg++)
                b.ArchBox("South industrial deck fascia", new Vector3(seg * 4.4f, -.68f, -4.48f), new Vector3(4.36f, .86f, .30f),
                    "Wall", 0xD8D4DC, 1f, 1f, castShadow: true, glowThreshold: .54f, glowRgb: 0xFFAE46);

            // Surge steam tank beside east service landings
            b.ArchCylinder("Geothermal surge stack", new Vector3(16.62f, -.25f, 4.08f), new Vector3(16.62f, 1.24f, 4.08f),
                .42f, "Wall", 0xC6C4CE, 1.5f, 1f, metallic: .40f, gloss: .32f, castShadow: true);
            b.ArchCylinder("Copper top return pipe", new Vector3(16.62f, .96f, 4.08f), new Vector3(16.62f, 1.48f, 4.08f),
                .16f, "Copper", 0xE8D4C4, 1f, 1f, metallic: .58f, gloss: .50f, castShadow: true);
        }

        static void BasaltExchanger(Backdrop b, Vector3 origin, float width)
        {
            b.ArchBox("Heat exchanger louvered housing", origin + new Vector3(0, .74f, 0), new Vector3(width, 1.56f, 1.68f),
                "Radiator", 0xE8E6EE, 1.2f, 1f, castShadow: true, metallic: .45f, gloss: .36f, glowThreshold: .56f, glowRgb: 0xFFB658);
            b.BevelBox("Heat exchanger top cap", origin + new Vector3(0, 1.56f, 0), new Vector3(width + .14f, .14f, 1.78f),
                0x6E6B74, "Grate", castShadow: true, metallic: .42f, gloss: .32f);
            b.Glow("Amber thermal status slit", origin + new Vector3(0, .20f, -.88f), new Vector3(width * .52f, .07f, .04f), 0xFFB85A);
        }
    }
}
