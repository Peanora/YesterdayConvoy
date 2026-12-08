using UnityEngine;

namespace YesterdayConvoy.Editor
{
    public static partial class FormationBackdropTools
    {
        static void StormSubstation(Backdrop b)
        {
            // Rainy overcast stormy mist + real glistening rainwater puddle reflections on horizontal asphalt/concrete!
            b.SetAtmosphere(new Atmosphere
            {
                FogRgb = 0x566875, FogBottomY = -1.6f, FogTopY = .65f, FogStrength = 0.28f,
                AoBottomY = -.90f, AoTopY = .95f, AoStrength = 0.30f,
                Wetness = 0.88f, PuddleScale = 0.16f, PuddleRgb = 0x7A96AA
            });

            // Rain-slicked wet charcoal substation yard with realistic mirror-like rainwater puddles
            b.Box("Rain-dark reflective service yard", new Vector3(0, -.64f, 3f), new Vector3(58f, .34f, 34f),
                0xCBD4DA, "Ground", worldScale: .18f, castShadow: false, wetness: 0.92f);
            b.ArchBox("East wet maintenance service lane", new Vector3(12.75f, -.45f, 1f), new Vector3(2.50f, .06f, 18f),
                "Stone", 0xBCC6CC, 1f, 5f, castShadow: false, gloss: .62f);
            b.Box("Rainwater interceptor grate", new Vector3(12.08f, -.41f, 1f), new Vector3(.26f, .03f, 11.8f),
                0x3A454C, "Metal", castShadow: false, metallic: .45f, gloss: .55f);
            for (int z = -4; z <= 7; z++)
                b.Box("Grate crossbar", new Vector3(12.08f, -.39f, z), new Vector3(.27f, .024f, .05f), 0x7D8E96, "Metal");

            // Elevated wet concrete transformer apron with puddle shader
            b.Box("Wet concrete transformer apron", new Vector3(17.7f, -.42f, 2.55f), new Vector3(7.4f, .14f, 13.0f),
                0xC4CED4, "Ground", worldScale: .24f, castShadow: true, wetness: 0.85f);

            // North rain-streaked concrete perimeter retaining wall behind the busbar gantries
            b.ArchBox("North concrete perimeter retaining wall", new Vector3(-2.8f, .62f, 7.65f), new Vector3(32f, 2.35f, .62f),
                "Wall", 0xB8C2C8, 8f, 1f, castShadow: true, gloss: .28f);
            b.BevelBox("Perimeter wall concrete coping", new Vector3(-2.8f, 1.84f, 7.65f), new Vector3(32.2f, .16f, .78f),
                0x89969E, "Wall", castShadow: true);

            // Heavy UV-mapped finned step-down transformers with ceramic porcelain insulators
            Transformer(14.78f, -.27f, 1.10f);
            Transformer(16.15f, 5.06f, .86f);
            Transformer(20.25f, 2.25f, .78f);
            Transformer(-15.3f, 3.85f, .82f);

            // Weathered concrete substation control bunker with warm illuminated doorway
            b.ArchBox("Control bunker concrete walls", new Vector3(16.76f, .96f, 9.12f), new Vector3(8.85f, 2.75f, 3.75f),
                "Wall", 0xB4BFC5, 3f, 1f, castShadow: true, gloss: .24f);
            b.ArchBox("Control bunker corrugated roof", new Vector3(16.76f, 2.40f, 9.12f), new Vector3(9.10f, .22f, 4.00f),
                "Roof", 0x99A8B2, 3f, 1.5f, castShadow: true, metallic: .35f, gloss: .36f);
            b.Box("Warm service doorway recess", new Vector3(16.55f, .47f, 7.23f), new Vector3(.82f, 1.70f, .09f), 0x4E463D, "Metal");
            b.Glow("Warm bunker doorway floodlight", new Vector3(16.55f, 1.48f, 7.18f), new Vector3(.64f, .10f, .06f), 0xFFD292);

            // Perimeter safety fencing with diagonal braces
            for (int i = 0; i < 8; i++)
            {
                float x = 13.3f + i * 1.03f;
                b.Box("East yard fence post", new Vector3(x, .12f, -3.79f), new Vector3(.06f, .88f, .065f), 0x2F393F, "Metal");
                if (i < 7)
                    b.Tube("Fence diagonal brace", new Vector3(x, -.26f, -3.79f), new Vector3(x + 1.03f, .52f, -3.79f), .016f, 0x7A8D96, "Metal");
            }
            foreach (float y in new[] { -.28f, .09f, .55f })
                b.Box("East yard fence rail", new Vector3(16.9f, y, -3.79f), new Vector3(7.36f, .038f, .042f), 0x2F393F, "Metal");

            // High-voltage steel lattice busbar gantries & sagging power cables
            const float gantryZ = 5.51f;
            const float busbarTop = .88f;
            for (int i = 0; i < 5; i++)
            {
                float x = -12.4f + 6.28f * i;
                b.BevelBox("Gantry concrete footing", new Vector3(x, -.35f, gantryZ), new Vector3(.66f, .28f, .60f), 0x9AA6AC, "Wall", castShadow: true);
                foreach (float leg in new[] { -.17f, .17f })
                    b.Box("Steel lattice gantry post", new Vector3(x + leg, .28f, gantryZ), new Vector3(.065f, 1.22f, .095f), 0x455863, "Roof", castShadow: true);
                b.Tube("Gantry lattice brace", new Vector3(x - .19f, -.24f, gantryZ), new Vector3(x + .19f, .76f, gantryZ), .036f, 0x7C9099, "Roof");
                b.Box("Busbar crossarm", new Vector3(x, .78f, gantryZ), new Vector3(1.04f, .072f, .22f), 0x455863, "Roof", castShadow: true);
                if (i % 2 == 0)
                    b.Glow("Warm yard inspection lamp", new Vector3(x + .48f, .72f, gantryZ - .12f), new Vector3(.15f, .06f, .05f), 0xF5BE78);
                if (i < 4)
                {
                    foreach (float z in new[] { gantryZ - .14f, gantryZ + .14f })
                    {
                        var sag = new Vector3(x + 3.14f, .64f, z);
                        b.Tube("Sagging high-voltage busbar A", new Vector3(x, busbarTop, z), sag, .030f, 0x252D32);
                        b.Tube("Sagging high-voltage busbar B", sag, new Vector3(x + 6.28f, busbarTop, z), .030f, 0x252D32);
                    }
                }
            }

            // Distant misty transmission pylons rising beyond the north wall
            foreach (float px in new[] { -9.5f, 1.2f, 11.4f })
            {
                b.Box("Distant transmission tower trunk", new Vector3(px, 2.4f, 11.4f), new Vector3(.55f, 5.2f, .55f), 0x4A5B66, "Roof");
                b.Box("Transmission tower lower crossarm", new Vector3(px, 3.2f, 11.4f), new Vector3(2.8f, .14f, .28f), 0x4A5B66, "Roof");
                b.Box("Transmission tower upper crossarm", new Vector3(px, 4.3f, 11.4f), new Vector3(2.1f, .12f, .24f), 0x4A5B66, "Roof");
            }

            void Transformer(float x, float z, float scale)
            {
                b.BevelBox("Transformer concrete plinth", new Vector3(x, -.31f, z), new Vector3(2.90f, .28f, 2.26f) * scale,
                    0x98A2A6, "Wall", castShadow: true);
                b.ArchBox("Finned step-down transformer tank", new Vector3(x, -.16f + .76f * scale, z), new Vector3(2.40f, 1.54f, 1.80f) * scale,
                    "Metal", 0xDCE5EB, 1.2f, 1f, castShadow: true, metallic: .42f, gloss: .38f);
                b.BevelBox("Transformer steel lid", new Vector3(x, -.16f + 1.58f * scale, z), new Vector3(2.58f, .15f, 1.96f) * scale,
                    0x80949E, "Roof", castShadow: true, metallic: .45f, gloss: .36f);
                b.Tube("Copper terminal feed bus", new Vector3(x - .68f * scale, -.16f + 2.12f * scale, z + .25f * scale),
                    new Vector3(x + 1.28f * scale, -.16f + 2.12f * scale, z + .25f * scale), .044f * scale, 0x9C6E4E, "Metal", metallic: .6f, gloss: .48f);
                for (int fin = -7; fin <= 7; fin++)
                    b.Box("Pressed steel cooling fin", new Vector3(x + fin * .148f * scale, -.16f + .70f * scale, z - 1.02f * scale),
                        new Vector3(.074f, 1.15f, .28f) * scale, 0x7A8E98, "Metal", castShadow: true, metallic: .44f, gloss: .36f);
                for (int phase = -1; phase <= 1; phase++)
                {
                    float bx = x + phase * .67f * scale;
                    float top = -.16f + 1.58f * scale;
                    b.Tube("High-voltage bushing core", new Vector3(bx, top, z), new Vector3(bx, top + .64f * scale, z), .068f * scale, 0x293237);
                    for (int skirt = 0; skirt < 4; skirt++)
                    {
                        float h = top + (.12f + skirt * .112f) * scale;
                        b.Tube("Ceramic porcelain insulator skirt", new Vector3(bx, h, z), new Vector3(bx, h + .052f * scale, z),
                            (.155f - skirt * .012f) * scale, 0xCED4D0, null, metallic: .05f, gloss: .68f);
                    }
                }
            }
        }

        static void SubterraneanArchive(Backdrop b)
        {
            // Warm deep subterranean umber shadow + subtle lower trench mist
            b.SetAtmosphere(new Atmosphere
            {
                FogRgb = 0x281D18, FogBottomY = -1.75f, FogTopY = .35f, FogStrength = 0.42f,
                AoBottomY = -1.1f, AoTopY = 1.1f, AoStrength = 0.34f,
                Wetness = 0f, PuddleScale = 0.14f, PuddleRgb = 0x524036
            });

            // Sunken worn flagstone archive sublevel floor
            b.Box("Archive sublevel flagstone bed", new Vector3(0, -.90f, 1f), new Vector3(54f, .32f, 34f),
                0xC8B8AD, "Ground", worldScale: .22f, castShadow: false);

            // North monumental Victorian red-brick & carved sandstone vaulted colonnade
            b.ArchBox("Rear weathered red-brick vault wall", new Vector3(0, 1.40f, 7.45f), new Vector3(31f, 4.35f, .96f),
                "Wall", 0xD6C4BA, 9f, 1.5f, castShadow: true);
            b.BevelBox("Rear carved stone vault coping", new Vector3(0, 3.60f, 7.42f), new Vector3(31.4f, .26f, 1.22f),
                0xC4B4A4, "Stone", castShadow: true);
            b.ArchBox("Rear stone-flagged service gallery", new Vector3(0, -.28f, 5.56f), new Vector3(30.4f, .36f, 2.08f),
                "Ground", 0xD8C8BC, 9f, 1f, castShadow: true);

            // Antique brass handrail along the rear archive edge
            b.Box("North brass gallery rail", new Vector3(0, .38f, 4.62f), new Vector3(24.5f, .05f, .05f), 0xB89358, "Metal", metallic: .58f, gloss: .45f);
            for (int post = -6; post <= 6; post++)
                b.Box("North brass rail stanchion", new Vector3(post * 2.0f, .16f, 4.62f), new Vector3(.05f, .44f, .05f), 0x8F7042, "Metal", metallic: .55f);

            for (int i = -3; i <= 3; i++)
            {
                float x = i * 4.15f;
                b.Box("Rear archive alcove depth", new Vector3(x, 1.18f, 6.94f), new Vector3(2.54f, 2.82f, .10f), 0x221916);
                b.Arch("Carved sandstone vault arch", new Vector3(x, -.12f, 6.68f), 2.92f, 3.08f, .44f, .30f, 0xCEBEB0, "Stone");
                b.ArchBox("Corrugated iron archive roller door", new Vector3(x, .96f, 6.84f), new Vector3(1.52f, 2.02f, .10f),
                    "Metal", 0xCCC6C2, 1f, 1.2f, castShadow: false, metallic: .42f, gloss: .30f);
                // Warm amber pier sconce with iron lantern housing
                b.Box("Sconce wrought-iron bracket", new Vector3(x + 1.68f, 1.62f, 6.48f), new Vector3(.20f, .42f, .14f), 0x3D3532, "Metal");
                b.Glow("Warm amber brick pier lantern", new Vector3(x + 1.68f, 1.62f, 6.40f), new Vector3(.15f, .28f, .09f), 0xFFBC62);
                if (i % 2 != 0)
                {
                    b.ArchBox("Stacked wooden archive crate A", new Vector3(x - 1.38f, .18f, 5.55f), new Vector3(.62f, .54f, .56f), "Crate", 0xDECBB8, 1f, 1f, yaw: 11f, castShadow: true);
                    b.ArchBox("Stacked wooden archive crate B", new Vector3(x - 1.32f, .64f, 5.58f), new Vector3(.48f, .42f, .46f), "Crate", 0xD4C0AE, 1f, 1f, yaw: -16f, castShadow: true);
                }
            }

            // East sunken stone-flagged archive corridor + red-brick arched vaults
            b.ArchBox("East red-brick archive wall", new Vector3(16.66f, 1.18f, .97f), new Vector3(.96f, 4.60f, 13.4f),
                "Wall", 0xD4C2B8, 4.5f, 1.5f, castShadow: true);
            b.BevelBox("East stone wall coping", new Vector3(16.60f, 3.54f, .97f), new Vector3(1.22f, .26f, 13.6f), 0xC4B4A4, "Stone", castShadow: true);
            b.ArchBox("East flagstone service aisle", new Vector3(13.32f, -.32f, .72f), new Vector3(3.38f, .32f, 11.2f),
                "Ground", 0xD6C6BA, 1.2f, 4f, castShadow: true);
            b.Box("East cast-iron floor grate", new Vector3(14.18f, -.15f, .72f), new Vector3(.38f, .03f, 10.6f), 0x454042, "Metal", metallic: .45f);
            b.BevelBox("East dressed stone curb", new Vector3(11.96f, .04f, .72f), new Vector3(.46f, .34f, 10.9f), 0xC6B6A6, "Stone", castShadow: true);

            for (int i = -1; i <= 2; i++)
            {
                float z = -.8f + i * 2.72f;
                b.Box("East vault alcove shadow", new Vector3(16.00f, 1.02f, z), new Vector3(.12f, 2.42f, 1.92f), 0x221916);
                b.Arch("East sandstone vault arch", new Vector3(15.64f, -.16f, z), 2.22f, 2.76f, .46f, .26f, 0xD0C0B2, "Stone", 90f);
                b.ArchBox("East iron roller vault door", new Vector3(15.90f, .86f, z), new Vector3(.08f, 1.88f, 1.42f),
                    "Metal", 0xC8C2BE, 1f, 1.2f, castShadow: false, metallic: .42f);
                b.BevelBox("East stone arch pier", new Vector3(15.36f, .76f, z - 1.35f), new Vector3(.62f, 1.90f, .38f), 0xC0B0A2, "Stone", castShadow: true);
                b.Box("East wrought-iron sconce", new Vector3(15.02f, 1.38f, z - 1.34f), new Vector3(.18f, .46f, .25f), 0x3D3532, "Metal");
                b.Glow("East warm amber sconce glass", new Vector3(14.92f, 1.37f, z - 1.34f), new Vector3(.055f, .28f, .15f), 0xFFBC62);
                b.Glow("Inset aisle step lamp", new Vector3(12.34f, -.15f, z + .5f), new Vector3(.16f, .03f, .30f), 0xFFBC62);
            }

            // Bundled overhead iron conduit pipes along east brick wall
            foreach (float offset in new[] { 0f, .12f, .24f })
            {
                float x = 15.96f - offset;
                b.Tube("Bundled iron conduit run", new Vector3(x, 2.80f, 7.25f), new Vector3(x, 2.80f, -4.35f), .048f, 0x524A48, "Metal", metallic: .50f, gloss: .38f);
                b.Tube("Bundled iron conduit drop", new Vector3(x, 2.80f, -4.35f), new Vector3(x, -.18f, -4.35f), .048f, 0x524A48, "Metal", metallic: .50f, gloss: .38f);
            }

            // West archive brick spine, wooden record crates & glowing aisle markers
            b.ArchBox("West brick archive wall", new Vector3(-13.80f, .06f, 1.4f), new Vector3(2.00f, 1.30f, 10.6f),
                "Wall", 0xD2C0B4, 3.5f, 1f, castShadow: true);
            b.BevelBox("West stone coping cap", new Vector3(-13.80f, .76f, 1.4f), new Vector3(2.14f, .20f, 10.75f), 0xC4B4A4, "Stone", castShadow: true);
            for (int i = 0; i < 3; i++)
            {
                float z = -2.8f + i * 3.8f;
                b.ArchBox("West archive wooden crate stack", new Vector3(-15.85f, .32f, z), new Vector3(1.42f, 1.62f, 1.22f),
                    "Crate", 0xD8C6B4, 1.2f, 1.5f, castShadow: true);
                b.Glow("West amber path lamp", new Vector3(-12.74f, .38f, z), new Vector3(.05f, .18f, .32f), 0xFFBC62);
            }
        }

        static void NightFreight(Backdrop b)
        {
            // Deep midnight slate-indigo urban yard fog + damp asphalt sheen below the loading deck
            b.SetAtmosphere(new Atmosphere
            {
                FogRgb = 0x1D293D, FogBottomY = -4.6f, FogTopY = -1.1f, FogStrength = 0.62f,
                AoBottomY = -4.1f, AoTopY = .5f, AoStrength = 0.36f,
                Wetness = 0.45f, PuddleScale = 0.16f, PuddleRgb = 0x3E526E
            });

            // Damp nocturnal concrete/asphalt switchyard floor (replaces featureless blue void!)
            b.Box("Damp nocturnal freight yard floor", new Vector3(0, -4.06f, 4f), new Vector3(68f, .32f, 50f),
                0x9AA8BC, "Ground", worldScale: .16f, castShadow: false, wetness: 0.52f);

            // Concrete loading deck south fascia with columns & recessed warm under-dock lamps
            b.ArchBox("South loading deck retaining fascia", new Vector3(0, -1.98f, -4.42f), new Vector3(23.2f, 3.85f, .45f),
                "Roof", 0x7A889E, 7f, 1.2f, castShadow: true);
            for (int bay = -2; bay <= 2; bay++)
            {
                float bx = bay * 4.5f;
                b.BevelBox("Loading deck concrete pillar", new Vector3(bx, -2.02f, -4.72f), new Vector3(.56f, 3.92f, .52f), 0x627086, "Roof", castShadow: true);
                b.Glow("Warm under-dock amber light", new Vector3(bx + 2.25f, -.52f, -4.68f), new Vector3(.92f, .10f, .06f), 0xFFBE64);
                b.ArchBox("Lower yard tarped cargo pallet", new Vector3(bx + 1.6f, -3.52f, -5.65f), new Vector3(1.15f, .82f, .92f),
                    "Shutter", 0xA2ACB8, 1f, 1f, yaw: bay * 12f, castShadow: true);
            }

            // Multi-track nighttime railway freight switchyard with UV-mapped crushed ballast & steel rails
            b.ArchBox("Rail cutting rear retaining wall", new Vector3(13.3f, -2.55f, 13.95f), new Vector3(24f, 3.10f, .70f),
                "Roof", 0x7E8CA0, 6f, 1f, castShadow: true);
            foreach (float tx in new[] { 15.10f, 18.00f })
                b.ArchBox("Nighttime railway track ballast & rails", new Vector3(tx, -3.86f, 1.8f), new Vector3(2.45f, .14f, 24f),
                    "Track", 0xDCE6F4, 1f, 9f, castShadow: false, metallic: .26f, gloss: .40f);
            foreach (float lz in new[] { -2.2f, 4.4f })
            {
                b.Box("Rail yard floodlight mast", new Vector3(16.55f, -2.55f, lz), new Vector3(.10f, 2.75f, .10f), 0x4E5B6E, "Metal");
                b.Glow("Warm amber rail yard floodlight", new Vector3(16.55f, -1.14f, lz), new Vector3(.38f, .12f, .24f), 0xFFC872);
            }

            // Nocturnal dark industrial warehouses + UV-mapped glowing office towers
            Warehouse(21.9f, 1.1f, 7.15f);
            Warehouse(21.9f, 9.5f, 7.55f);
            Warehouse(-17.8f, 8.95f, 7.60f);

            // North row of oxidized burgundy-red corrugated cargo canopies with warm halogen bulbs & freight crates
            RoofService(-8.35f, 5.55f, 3.22f);
            RoofService(-3.08f, 5.50f, 3.74f);
            RoofService(3.07f, 5.56f, 4.18f);
            RoofService(8.45f, 5.48f, 3.18f);

            // Stepped UV-mapped nocturnal urban warehouse blocks with warm scattered office windows
            RoofBlock(12.50f, -3.45f, -.95f, 2.04f, 2.22f);
            RoofBlock(12.90f, -.60f, -.28f, 2.22f, 2.38f);
            RoofBlock(13.26f, 2.58f, .18f, 2.10f, 2.38f);
            RoofBlock(12.55f, 5.98f, .78f, 2.18f, 2.72f);
            RoofBlock(-13.12f, .25f, -.60f, 2.48f, 2.68f);
            RoofBlock(-13.40f, -3.35f, -1.10f, 2.32f, 2.45f);
            for (int i = 0; i < 7; i++)
                RoofBlock(-11.6f + i * 4.78f, 15.1f + (i % 2) * 1.8f, .58f + (i % 3) * .66f, 3.85f, 3.32f);

            // Corrugated steel freight containers & parked boxcar
            Container(18.02f, -3.80f, 0xD6B4B4);
            Container(18.02f, 2.25f, 0xA6C0D6);
            Container(15.10f, 6.85f, 0xC8BC9E);
            Container(-15.4f, 3.50f, 0xC6A8AE);

            void RoofService(float x, float z, float width)
            {
                b.ArchBox("Freight loading catwalk slab", new Vector3(x, -.24f, z), new Vector3(width + .44f, .44f, 1.80f),
                    "Roof", 0x98A6BA, 2f, 1f, castShadow: true);
                b.ArchBox("Cargo crates & steel loading bay", new Vector3(x, .08f, z + .32f), new Vector3(width - .22f, .64f, .88f),
                    "Shutter", 0xC2B6AE, 1.5f, 1f, castShadow: true);
                b.Gable("Oxidized burgundy corrugated cargo canopy", new Vector3(x, .44f, z - .12f), new Vector3(width + .06f, .36f, 1.62f),
                    0xE6D2D0, "Awning", castShadow: true);
                b.Box("Canopy rain gutter", new Vector3(x, .32f, z - .94f), new Vector3(width + .10f, .08f, .06f), 0x584444, "Metal");
                b.ArchBox("Rooftop industrial air handler", new Vector3(x + width * .34f, .54f, z + .62f),
                    new Vector3(.64f, .30f, .56f), "Roof", 0x9EACC0, 1f, 1f, castShadow: true, metallic: .36f);
                b.Glow("Warm halogen under-canopy bulb", new Vector3(x - width * .28f, .25f, z - .92f), new Vector3(.36f, .06f, .08f), 0xFFC066);
                b.Glow("Warm halogen under-canopy bulb B", new Vector3(x + width * .22f, .25f, z - .92f), new Vector3(.32f, .06f, .08f), 0xFFC066);
            }

            void RoofBlock(float x, float z, float top, float width, float depth)
            {
                float height = top + 3.80f;
                float tx = Mathf.Max(1f, Mathf.Round(width / 2.0f));
                float ty = Mathf.Max(1f, Mathf.Round(height / 2.2f));
                b.ArchBox("Nocturnal warehouse facade", new Vector3(x, top - height * .5f, z), new Vector3(width, height, depth),
                    "Wall", 0xCBD6E6, tx, ty, castShadow: true, metallic: .06f, gloss: .24f, glowThreshold: .54f, glowRgb: 0xFFBC60);
                b.ArchBox("Warehouse roof slab", new Vector3(x, top + .06f, z), new Vector3(width + .12f, .16f, depth + .12f),
                    "Roof", 0xA8B6CA, 1.5f, 1.5f, castShadow: true);
                b.ArchBox("Rooftop HVAC unit", new Vector3(x + .22f, top + .28f, z + .16f), new Vector3(.76f, .40f, .62f),
                    "Roof", 0x9AACC2, 1f, 1f, castShadow: true, metallic: .35f);
            }

            void Warehouse(float x, float z, float depth)
            {
                b.ArchBox("Rail depot warehouse facade", new Vector3(x, -2.40f, z), new Vector3(5.55f, 2.70f, depth),
                    "Wall", 0xC2CFE0, 2f, 1.2f, castShadow: true, glowThreshold: .54f, glowRgb: 0xFFBC60);
                b.Gable("Rail depot corrugated pitched roof", new Vector3(x, -.90f, z), new Vector3(5.90f, .88f, depth + .26f),
                    0xB4C2D6, "Roof", castShadow: true);
                b.ArchBox("Depot concrete loading apron", new Vector3(x - 3.05f, -3.38f, z), new Vector3(1.68f, .28f, depth),
                    "Ground", 0xAEB8C6, 1f, 3f, castShadow: true);
                b.ArchBox("Loading bay canopy roof", new Vector3(x - 3.18f, -1.94f, z), new Vector3(1.38f, .16f, depth + .12f),
                    "Awning", 0xC2AAA8, 1f, 3f, castShadow: true);
                for (int bay = -1; bay <= 1; bay++)
                {
                    float doorZ = z + bay * depth * .30f;
                    b.ArchBox("Freight roller shutter bay", new Vector3(x - 2.76f, -2.68f, doorZ), new Vector3(.10f, 1.25f, 1.18f),
                        "Shutter", 0xB8C0CA, 1f, 1f, castShadow: false, metallic: .38f);
                    b.Box("Canopy steel column", new Vector3(x - 3.76f, -2.64f, doorZ + .64f), new Vector3(.10f, 1.44f, .10f), 0x354050, "Metal");
                    b.Glow("Warm depot loading bay lamp", new Vector3(x - 2.88f, -2.08f, doorZ), new Vector3(.09f, .11f, .38f), 0xFFBC60);
                }
            }

            void Container(float x, float z, uint tint)
            {
                b.ArchBox("Corrugated steel freight container", new Vector3(x, -3.28f, z), new Vector3(1.12f, .92f, 2.15f),
                    "Metal", tint, 2f, 1f, castShadow: true, metallic: .42f, gloss: .32f);
            }
        }
    }
}
