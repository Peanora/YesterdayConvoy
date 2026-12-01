using System;
using UnityEngine;

namespace YesterdayConvoy.Editor
{
    public static partial class FormationPreviewMapTools
    {
        static void BuildDeck(string stem, Transform perimeter, Material edge, Material platform, Material stripe,
            Func<string, Color, Material> finish)
        {
            switch (stem)
            {
                case "ElevatedInterchange":
                    DeckBand(perimeter, .53f, edge);
                    foreach (int bank in new[] { -1, 1 })
                    {
                        ScenicBox(perimeter, "Continuous ochre girder edge", new Vector3(0, -.17f, bank * 4.245f),
                            new Vector3(22.33f, .048f, .026f), stripe);
                        for (int x = -10; x <= 10; x += 4)
                            ScenicBox(perimeter, "Concrete console bearing", new Vector3(x, -.24f, bank * 4.25f),
                                new Vector3(.48f, .57f, .26f), platform);
                    }
                    break;

                case "Saltworks":
                    DeckBand(perimeter, .95f, edge);
                    for (int x = -9; x <= 9; x += 3)
                    {
                        var pier = Box(perimeter, "Cut limestone apron buttress", new Vector3(x, -.64f, -4.42f),
                            new Vector3(.65f, 1.42f, .89f), platform);
                        pier.rotation = Quaternion.Euler(-17, 0, 0);
                    }
                    break;

                case "BasaltHeatExchange":
                    DeckBand(perimeter, .56f, edge);
                    var amber = ScenicLamp(finish, "Heated deck seam", "d99254", .65f);
                    for (int x = -10; x <= 10; x += 2)
                    {
                        ScenicBox(perimeter, "Graphite skirt module", new Vector3(x, -.21f, -4.24f),
                            new Vector3(1.69f, .42f, .15f), platform);
                        if (x % 4 == 0)
                            ScenicBox(perimeter, "Amber maintenance slot", new Vector3(x, -.198f, -4.324f),
                                new Vector3(.52f, .030f, .025f), amber);
                    }
                    break;

                case "StormSubstation":
                    DeckBand(perimeter, .23f, edge);
                    for (int x = -10; x <= 10; x++)
                    {
                        ScenicBox(perimeter, "Curb conduit slot", new Vector3(x, -.035f, -4.212f),
                            new Vector3(.76f, .066f, .15f), platform);
                        if (x % 3 == 0)
                            ScenicBox(perimeter, "Rim safety bar", new Vector3(x, .011f, -4.25f),
                                new Vector3(.28f, .018f, .046f), stripe);
                    }
                    break;

                case "SubterraneanArchive":
                    DeckBand(perimeter, .78f, edge);
                    var oxblood = finish("Oxblood masonry course", Tone(0x4b3538));
                    var wallLight = ScenicLamp(finish, "Gallery footlight", "f6b473", .84f);
                    ScenicBox(perimeter, "Inset foundation course", new Vector3(0, -.31f, -4.25f),
                        new Vector3(22.28f, .25f, .05f), oxblood);
                    for (int x = -9; x <= 9; x += 3)
                        ScenicBox(perimeter, "Amber gallery footlight", new Vector3(x, -.22f, -4.291f),
                            new Vector3(.52f, .065f, .03f), wallLight);
                    break;

                case "NightFreight":
                    DeckBand(perimeter, .43f, edge);
                    var steel = finish("Roof cap steel", Tone(0x373d4d));
                    var marker = ScenicLamp(finish, "Roof loading marker", "d69c62", .76f);
                    for (int x = -10; x <= 10; x += 2)
                    {
                        ScenicBox(perimeter, "Roof fascia cap", new Vector3(x, .004f, -4.18f),
                            new Vector3(1.6f, .13f, .26f), steel);
                        ScenicBox(perimeter, "Small service-deck marker", new Vector3(x, -.123f, -4.336f),
                            new Vector3(.24f, .046f, .022f), marker);
                    }
                    break;

                default: throw new ArgumentOutOfRangeException(nameof(stem), stem, null);
            }

            BuildRewardShelf(perimeter, edge, platform, stripe);
        }

        static void DeckBand(Transform perimeter, float thickness, Material material)
        {
            foreach (int side in new[] { -1, 1 })
            {
                float height = .035f - thickness * .5f;
                ScenicBox(perimeter, "Deck short edge", new Vector3(side * 11.09f, height, 0),
                    new Vector3(.21f, thickness, 8.26f), material);
                ScenicBox(perimeter, "Deck long edge", new Vector3(0, height, side * 4.11f),
                    new Vector3(22.3f, thickness, .27f), material);
            }
        }

        static void BuildRewardShelf(Transform perimeter, Material edge, Material platform, Material stripe)
        {
            // The world-space reward effects use a surface top of 1.32 units.
            var shelf = Group(perimeter, "Front reward shelf");
            Box(shelf, "Payout tabletop", new Vector3(-6.65f, 1.25f, -4.61f),
                new Vector3(6.13f, .14f, 1.19f), platform);
            Box(shelf, "Near table edge", new Vector3(-6.65f, 1.265f, -5.21f),
                new Vector3(6.11f, .045f, .026f), stripe);
            foreach (float x in new[] { -9.36f, -6.65f, -3.94f })
                Box(shelf, "Table bracket", new Vector3(x, .60f, -4.49f),
                    new Vector3(.18f, 1.18f, .53f), edge);
        }
    }
}
