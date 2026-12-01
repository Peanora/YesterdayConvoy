using System;
using UnityEngine;

namespace YesterdayConvoy.Editor
{
    public static partial class FormationPreviewMapTools
    {
        static void DressArchive(Transform root, Func<string, Color, Material> finish)
        {
            var cavity = finish("Archive unlit chamber", Tone("221923"));
            var wall = finish("Archive aubergine ashlar", Tone("4B3849"));
            var bevel = finish("Archive worn purple stone", Tone("786271"));
            var shadow = finish("Archive rib underside", Tone("3A2B35"));
            var red = finish("Archive recessed maroon fascia", Tone("66404A"));
            var bronze = finish("Archive oil-rubbed bronze", Tone("896145"));
            var rail = finish("Archive aged handrail", Tone("AD8150"));
            var lampCase = finish("Archive sconce case", Tone("493436"));
            var lamp = ScenicLamp(finish, "Archive amber rail lamps", "FFBF72", .65f);

            Box(root, "Subterranean chamber foundation", new Vector3(0, -.83f, 0), new Vector3(53, .28f, 37), cavity);
            Box(root, "Vault back shell", new Vector3(.85f, 1.57f, 6.15f), new Vector3(27.4f, 5.25f, 1.47f), wall);
            Box(root, "Rear corridor floor", new Vector3(.45f, .48f, 4.84f), new Vector3(24.3f, .24f, 1.52f), bevel);
            Box(root, "Gallery fascia", new Vector3(.45f, .26f, 4.14f), new Vector3(24.3f, .33f, .19f), red);
            Box(root, "Gallery bronze nosing", new Vector3(.45f, .604f, 4.11f), new Vector3(24.3f, .036f, .09f), bronze);
            Box(root, "South channel", new Vector3(.8f, -.59f, -4.34f), new Vector3(25.5f, .47f, .79f), shadow);

            for (int bay = 0; bay < 6; bay++)
            {
                float x = -9.45f + 3.75f * bay;
                BuildBay(root, x, 5.16f, bay == 4, false);
                Box(root, "Rear gallery marble inset", new Vector3(x, .608f, 4.80f), new Vector3(3.48f, .018f, 1.09f), wall);
                Box(root, "Rear balcony corbel", new Vector3(x, .22f, 4.34f), new Vector3(.38f, .46f, .44f), bevel);
                Box(root, "South service door inset", new Vector3(x, -.47f, -4.69f), new Vector3(2.9f, .25f, .065f), red);
                Sconce(root, new Vector3(x, -.38f, -4.73f), .42f);
            }

            Box(root, "Rear gallery top rail", new Vector3(0, 1.02f, 4.18f), new Vector3(22.7f, .048f, .048f), rail);
            Box(root, "Rear gallery waist rail", new Vector3(0, .80f, 4.18f), new Vector3(22.7f, .023f, .03f), bronze);
            for (int segment = -11; segment <= 11; segment++)
                Box(root, "Rear gallery handrail upright", new Vector3(segment, .81f, 4.18f), new Vector3(.046f, .42f, .049f), rail);

            // The blue gate has a narrow service gallery leading to a second run of vault alcoves.
            var eastGallery = Group(root, "East vault gallery");
            Box(eastGallery, "East gallery cut-stone foundation", new Vector3(12.24f, -.16f, .25f), new Vector3(2.63f, .66f, 10.50f), wall);
            Box(eastGallery, "East gallery bronze plinth", new Vector3(11.49f, .12f, .25f), new Vector3(.63f, .11f, 9.17f), bronze);
            Box(eastGallery, "East gallery maroon runner", new Vector3(12.06f, .176f, .35f), new Vector3(.74f, .025f, 9.34f), red);
            Box(eastGallery, "East vault uninterrupted backing", new Vector3(14.13f, 1.24f, .50f), new Vector3(1.58f, 3.36f, 10.28f), wall);
            Box(eastGallery, "East vault masonry cap", new Vector3(13.73f, 2.93f, .50f), new Vector3(1.34f, .29f, 10.35f), bevel);
            for (int bay = -1; bay <= 1; bay++)
            {
                var room = Group(eastGallery, "East return vault " + (bay + 2));
                BuildBay(room, 0, 0, bay == 0, true);
                room.SetPositionAndRotation(new Vector3(13.19f, -.37f, .50f + 3.25f * bay), Quaternion.Euler(0, 90, 0));
                Box(eastGallery, "East gallery stone threshold", new Vector3(12.32f, .19f, .50f + 3.25f * bay),
                    new Vector3(1.2f, .05f, .29f), bevel);
                Box(eastGallery, "East gallery recessed amber marker", new Vector3(11.42f, .182f, .50f + 3.25f * bay),
                    new Vector3(.15f, .022f, .25f), lamp);
            }
            // Leave a clear sightline to the entire blue band from the right preparation camera.
            eastGallery.localPosition = Vector3.right * .94f;
            Box(root, "West inner wall below the open arena", new Vector3(-12.0f, .14f, .96f),
                new Vector3(1.34f, 1.56f, 7.78f), red);
            Box(root, "West wall coping", new Vector3(-12.04f, .94f, .96f),
                new Vector3(1.60f, .25f, 8.02f), bevel);

            void BuildBay(Transform parent, float x, float z, bool vault, bool compact)
            {
                float width = compact ? 1.46f : 1.73f;
                float shoulder = compact ? 2.14f : 2.51f;
                float peak = shoulder + .69f;
                Box(parent, "Vault bay shadow cavity", new Vector3(x, 1.54f, z + .075f),
                    new Vector3(width * 2, 2.95f, .12f), cavity);
                Box(parent, "Lower wall course", new Vector3(x, .80f, z - .01f),
                    new Vector3(width * 1.84f, .36f, .14f), red);
                for (int side = -1; side <= 1; side += 2)
                {
                    float wx = x + side * width;
                    Box(parent, "Deep masonry pier", new Vector3(wx, 1.47f, z - .18f),
                        new Vector3(.34f, 2.64f, .48f), bevel);
                    Box(parent, "Vertical pier shadow rebate", new Vector3(wx - side * .15f, 1.55f, z - .38f),
                        new Vector3(.065f, 2.36f, .06f), shadow);
                    Box(parent, "Rib abacus", new Vector3(wx, shoulder, z - .19f), new Vector3(.49f, .17f, .58f), shadow);
                    var spring = new Vector3(wx, shoulder, z - .25f);
                    var knee = new Vector3(x + side * width * .66f, peak - .22f, z - .25f);
                    var top = new Vector3(x + side * width * .31f, peak, z - .25f);
                    ScenicBeam(parent, "Faceted vault arch shoulder", spring, knee, .29f, .48f, bevel);
                    ScenicBeam(parent, "Faceted vault arch crown", knee, top, .29f, .48f, bevel);
                    Box(parent, "Recessed door leaf", new Vector3(x + side * (vault ? .53f : .64f), 1.51f, z - .013f),
                        new Vector3(vault ? 1.04f : 1.23f, 1.47f, .13f), vault ? red : wall);
                    Box(parent, "Bronze panel upright", new Vector3(x + side * .84f, 1.50f, z - .097f),
                        new Vector3(.045f, 1.37f, .026f), bronze);
                    if (vault)
                    {
                        var low = new Vector3(x + side * .16f, .88f, z - .105f);
                        var elbow = new Vector3(x + side * .16f, 1.73f, z - .105f);
                        var high = new Vector3(x + side * .76f, 2.28f, z - .105f);
                        ScenicBeam(parent, "Vault leaf interlock", low, elbow, .095f, .08f, bevel);
                        ScenicBeam(parent, "Vault leaf sloping interlock extension", elbow, high, .095f, .08f, bevel);
                    }
                }
                Box(parent, "Vault ashlar keystone", new Vector3(x, peak, z - .25f),
                    new Vector3(width * .64f, .29f, .5f), bevel);
                Sconce(parent, new Vector3(x, shoulder + .11f, z - .29f), vault ? .39f : .61f);
            }

            void Sconce(Transform parent, Vector3 p, float width)
            {
                Box(parent, "Amber sconce housing", p, new Vector3(width + .14f, .18f, .13f), lampCase);
                Box(parent, "Sconce brass reflector", p + new Vector3(0, .025f, -.067f),
                    new Vector3(width + .045f, .13f, .025f), bronze);
                ScenicBox(parent, "Warm glass sconce", p + new Vector3(0, .029f, -.083f),
                    new Vector3(width, .072f, .026f), lamp);
            }
        }

        static void DressFreight(Transform root, Func<string, Color, Material> finish)
        {
            var night = finish("Freight indigo haze", Tone("131F33"));
            var tall = finish("Freight near slate masonry", Tone("344356"));
            var shade = finish("Freight far blue masonry", Tone("26334A"));
            var cornice = finish("Freight city coping", Tone("42516A"));
            var floor = finish("Freight roof service apron", Tone("33343C"));
            var frame = finish("Freight galvanized fittings", Tone("656469"));
            var dark = finish("Freight charcoal housing", Tone("33343B"));
            var brick = finish("Freight canopy oxide folded steel", Tone("864A49"));
            var seam = finish("Freight canopy raised seam", Tone("AB615C"));
            var crate = finish("Freight ribbed cargo cases", Tone("6E5B4D"));
            var paint = finish("Freight dead yellow warning strip", Tone("A48B58"));
            var lamp = ScenicLamp(finish, "Freight amber work and marker lights", "FFB560", .73f);
            var window = ScenicLamp(finish, "Freight night windows", "E4AA59", .44f);
            var beacon = ScenicLamp(finish, "Freight red roof beacon", "AD4636", .47f);

            Box(root, "Pavement far under the rooftop", new Vector3(0, -9.3f, 10), new Vector3(72, .21f, 59), night);
            var city = Group(root, "City blocks down from the freight deck");
            // Low masses on the near right expose ledges and facades in the tight guard-side view.
            CityBuilding(12.6f, -4.1f, -5.05f, 1.85f, 2.1f, 0);
            CityBuilding(15.1f, -2.2f, -3.64f, 2.3f, 2.4f, 1);
            CityBuilding(12.85f, -.35f, -4.05f, 2.1f, 1.9f, 2);
            CityBuilding(15.9f, 1.1f, -5.28f, 2.25f, 2f, 3);
            CityBuilding(13.25f, 2.75f, -3.3f, 1.95f, 2.2f, 4);
            CityBuilding(17.15f, 4.55f, -3.82f, 2.3f, 2.7f, 7);
            for (int n = -6; n <= 7; n++)
            {
                float x = n * 2.43f + .23f * (n & 1);
                CityBuilding(x, 8.7f + .53f * (n & 1), -1.51f - .49f * ((n + 12) % 5), 1.82f, 1.99f, n + 12);
                CityBuilding(x + .62f, 12.3f, -.58f - .61f * ((n + 15) % 4), 1.94f, 2.24f, n + 27);
            }

            Box(root, "Black roof wall facing the city", new Vector3(11.09f, -1.70f, .16f),
                new Vector3(.25f, 3.08f, 8.99f), dark);
            Box(root, "Rear equipment apron", new Vector3(0, -.10f, 5.24f),
                new Vector3(22.8f, .31f, 2.36f), floor);
            Box(root, "Rear raised deck curb", new Vector3(0, .04f, 4.10f),
                new Vector3(22.6f, .21f, .18f), frame);
            Box(root, "East deck electrical service apron", new Vector3(11.75f, -.15f, .64f),
                new Vector3(1.40f, .25f, 7.24f), floor);
            Box(root, "East steel rim", new Vector3(12.41f, -.03f, .63f),
                new Vector3(.11f, .22f, 7.28f), dark);
            Box(root, "East railing handrail", new Vector3(12.41f, .50f, .63f),
                new Vector3(.054f, .046f, 7.28f), frame);
            Box(root, "East railing middle brace", new Vector3(12.41f, .26f, .63f),
                new Vector3(.044f, .034f, 7.28f), dark);
            for (int n = -3; n <= 3; n++)
                Box(root, "East roof railing post", new Vector3(12.41f, .21f, .62f + n * 1.17f),
                    new Vector3(.057f, .60f, .06f), frame);

            foreach (float z in new[] { -2.68f, -.35f, 2.82f })
            {
                Box(root, "East warning marking backplate", new Vector3(11.55f, -.015f, z),
                    new Vector3(.58f, .035f, .71f), dark);
                for (int n = -1; n <= 1; n++)
                {
                    var stripe = Box(root, "East diagonal warning stripe", new Vector3(11.53f, .009f, z + n * .21f),
                        new Vector3(.35f, .012f, .08f), paint);
                    stripe.localRotation = Quaternion.Euler(0, 29, 0);
                }
                Box(root, "East light housing", new Vector3(12.02f, .075f, z),
                    new Vector3(.23f, .23f, .24f), frame);
                ScenicBox(root, "East amber tower marker", new Vector3(12.02f, .205f, z),
                    new Vector3(.16f, .056f, .16f), lamp);
            }

            foreach (float x in new[] { -9.14f, -3.17f, 2.51f, 8.67f })
            {
                var bay = Group(root, "Oxblood freight loading bay");
                Box(bay, "Canopy black equipment backing", new Vector3(x, .54f, 6.04f),
                    new Vector3(2.48f, 1.17f, .16f), dark);
                var awning = Group(bay, "Seamed oxblood canopy");
                Box(awning, "Canopy folded top", new Vector3(0, 0, 0), new Vector3(2.63f, .11f, 1.40f), brick);
                Box(awning, "Canopy rolled lower edge", new Vector3(0, -.04f, -.69f), new Vector3(2.71f, .15f, .085f), seam);
                for (int n = -2; n <= 2; n++)
                    Box(awning, "Canopy folded raised seam", new Vector3(n * .47f, .075f, 0),
                        new Vector3(.036f, .052f, 1.37f), seam);
                awning.SetPositionAndRotation(new Vector3(x, 1.20f, 5.54f), Quaternion.Euler(-15f, 0, 0));
                foreach (float side in new[] { -1.10f, 1.10f })
                {
                    Box(bay, "Canopy square steel post", new Vector3(x + side, .58f, 4.90f),
                        new Vector3(.079f, 1.19f, .077f), frame);
                    Box(bay, "Canopy post anchor plate", new Vector3(x + side, .074f, 4.90f),
                        new Vector3(.24f, .051f, .28f), dark);
                }
                CargoCase(bay, x - .40f, 5.38f, .58f);
                CargoCase(bay, x + .42f, 5.53f, .69f);
                Box(bay, "Freight booth lamp case", new Vector3(x - .96f, .83f, 4.88f),
                    new Vector3(.19f, .29f, .14f), dark);
                ScenicBox(bay, "Freight booth warm work lamp", new Vector3(x - .96f, .83f, 4.796f),
                    new Vector3(.118f, .176f, .045f), lamp);
            }
            CargoCase(root, 11.77f, 3.81f, .49f);
            foreach (float x in new[] { -6.25f, -.24f, 5.64f })
            {
                var plant = Group(root, "Freight roof louvred HVAC bank");
                Box(plant, "Stepped air handling housing", new Vector3(x, .55f, 5.48f),
                    new Vector3(1.51f, .99f, 1.24f), frame);
                Box(plant, "HVAC dark inset air chamber", new Vector3(x, .55f, 4.845f),
                    new Vector3(1.29f, .79f, .048f), dark);
                for (int n = 0; n < 6; n++)
                    Box(plant, "HVAC angled louvre", new Vector3(x, .24f + n * .12f, 4.807f),
                        new Vector3(1.21f, .048f, .12f), frame).localRotation = Quaternion.Euler(-18f, 0, 0);
                foreach (float dx in new[] { -.38f, .38f })
                {
                    Cylinder(plant, "Double rooftop fan cowling", new Vector3(x + dx, 1.071f, 5.53f),
                        new Vector3(.53f, .065f, .53f), dark);
                    Cylinder(plant, "Fan hub", new Vector3(x + dx, 1.111f, 5.53f),
                        new Vector3(.13f, .023f, .13f), frame);
                }
                ScenicBox(plant, "Ground work-light at the apron", new Vector3(x + 1.15f, .09f, 4.23f),
                    new Vector3(.30f, .11f, .16f), lamp);
            }
            Tube(root, "East copper-rich exhaust duct", new Vector3(4.94f, 1.28f, 6.08f),
                new Vector3(7.37f, 1.28f, 6.08f), .13f, frame);
            Tube(root, "East vertical extraction return", new Vector3(7.37f, .19f, 6.08f),
                new Vector3(7.37f, 1.28f, 6.08f), .13f, frame);
            foreach (float x in new[] { 5.21f, 5.38f, 7.15f })
                Tube(root, "Exhaust duct compression flange", new Vector3(x, 1.28f, 6.08f),
                    new Vector3(x + .07f, 1.28f, 6.08f), .18f, dark);

            void CargoCase(Transform parent, float x, float z, float width)
            {
                Box(parent, "Wood-composite transit case", new Vector3(x, .221f, z),
                    new Vector3(width, .33f, .43f), crate);
                foreach (float dx in new[] { -.35f, .35f })
                    Box(parent, "Recessed transit case steel band", new Vector3(x + dx * width, .225f, z),
                        new Vector3(.043f, .351f, .459f), dark);
                Box(parent, "Transit case external grab recess", new Vector3(x, .258f, z - .222f),
                    new Vector3(.19f, .048f, .024f), frame);
            }

            void CityBuilding(float x, float z, float top, float width, float depth, int n)
            {
                float height = top + 9.1f;
                var masonry = n % 3 == 0 ? shade : tall;
                Box(city, "Separated indigo city mass", new Vector3(x, top - height * .5f, z),
                    new Vector3(width, height, depth), masonry);
                Box(city, "Lower city setback and parapet", new Vector3(x, top + .055f, z),
                    new Vector3(width * .97f, .13f, depth * .965f), cornice);
                if (n % 3 == 1)
                {
                    Box(city, "City mechanical roof hut", new Vector3(x + .21f, top + .23f, z + .16f),
                        new Vector3(.71f, .39f, .68f), shade);
                    Box(city, "City upper antenna", new Vector3(x + .36f, top + .54f, z + .22f),
                        new Vector3(.039f, .73f, .041f), cornice);
                    ScenicBox(city, "Rust-red city aviation beacon", new Vector3(x + .36f, top + .91f, z + .22f),
                        new Vector3(.106f, .11f, .102f), beacon);
                }
                for (int row = 0; row < (n < 12 ? 4 : 2); row++)
                    for (int col = 0; col < 3; col++)
                    {
                        if ((n * 3 + row * 3 + col * 2) % 5 < 2) continue;
                        ScenicBox(city, "Small occupied floor window", new Vector3(x + (col - 1) * width * .23f,
                            top - .28f - row * .37f, z - depth * .5f - .017f), new Vector3(.15f, .11f, .036f), window);
                    }
            }
        }
    }
}
