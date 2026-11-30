using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace YesterdayConvoy.Editor
{
    public static partial class FormationPreviewMapTools
    {
        static void Dress(string stem, Transform surroundings, Func<string, Color, Material> material)
        {
            switch (stem)
            {
                case "ElevatedInterchange": DressInterchange(surroundings, material); break;
                case "Saltworks": DressSaltworks(surroundings, material); break;
                case "BasaltHeatExchange": DressHeatExchange(surroundings, material); break;
                case "StormSubstation": DressSubstation(surroundings, material); break;
                case "SubterraneanArchive": DressArchive(surroundings, material); break;
                case "NightFreight": DressFreight(surroundings, material); break;
                default: throw new ArgumentOutOfRangeException(nameof(stem), stem, null);
            }
        }

        static void DressInterchange(Transform root, Func<string, Color, Material> finish)
        {
            var concrete = finish("Viaduct concrete", Tone("827E82"));
            var face = finish("Precast coping", Tone("A8A4A6"));
            var stripe = finish("Ochre rail", Tone("BC9050"));
            var cityDark = finish("City shadow", Tone("667287"));
            var cityLight = finish("City haze", Tone("8D94AA"));
            var window = ScenicLamp(finish, "Skyline windows", "CBD0D8", .24f);

            Box(root, "Distant violet city ground", new Vector3(0, -5.85f, 0),
                new Vector3(64, .26f, 39), cityLight);
            CityBelow(Group(root, "City below the elevated station"), cityDark, cityLight, window, 0);

            var bridge = Group(root, "Concrete station viaduct");
            Box(bridge, "Near concrete girder", new Vector3(0, -.65f, -4.16f),
                new Vector3(22.6f, .56f, .47f), face);
            Box(bridge, "Near girder seam", new Vector3(0, -.63f, -4.405f),
                new Vector3(22.6f, .055f, .025f), stripe);
            Box(bridge, "Rear parapet", new Vector3(0, -.03f, 4.33f),
                new Vector3(22.6f, .28f, .32f), concrete);
            Box(bridge, "Rear handrail", new Vector3(0, .49f, 4.35f),
                new Vector3(22.6f, .055f, .075f), stripe);
            for (int i = -5; i <= 5; i++)
                Box(bridge, "Rear handrail post", new Vector3(i * 2.16f, .28f, 4.35f),
                    new Vector3(.10f, .46f, .16f), face);
            for (int i = -2; i <= 2; i++)
            {
                float x = i * 5.1f;
                Box(bridge, "Paired pier shaft", new Vector3(x, -3.25f, -3.8f),
                    new Vector3(.92f, 4.5f, 1.16f), concrete);
                Box(bridge, "Near pier capital", new Vector3(x, -.71f, -4.43f),
                    new Vector3(1.22f, .70f, .42f), face);
                foreach (int side in new[] { -1, 1 })
                    ScenicBeam(bridge, "Sloped pier haunch", new Vector3(x, -2.12f, -3.89f),
                        new Vector3(x + side * 1.9f, -.77f, -3.89f), .42f, .62f, concrete);
            }

            var overpass = Group(root, "Rear rail flyover");
            Box(overpass, "Rail flyover deck", new Vector3(0, .14f, 8.55f),
                new Vector3(39, .48f, 1.18f), concrete);
            Box(overpass, "Rail flyover guard line", new Vector3(0, .44f, 8.10f),
                new Vector3(39, .14f, .11f), face);
            for (int i = -4; i <= 4; i++)
            {
                float x = i * 4.4f;
                Box(overpass, "Rail flyover post", new Vector3(x, -2.25f, 8.55f),
                    new Vector3(.60f, 4.7f, .66f), concrete);
                Box(overpass, "Rail pier cap", new Vector3(x, -.16f, 8.55f),
                    new Vector3(1.48f, .31f, .80f), face);
                foreach (int side in new[] { -1, 1 })
                    ScenicBeam(overpass, "Sloped rail pier head", new Vector3(x, -1.3f, 8.55f),
                        new Vector3(x + side * 1.45f, -.10f, 8.55f), .26f, .46f, concrete);
            }
        }

        static void CityBelow(Transform root, Material dark, Material pale, Material light, float height)
        {
            // Leave the foreground center clear so supports reveal the roofs below through the viaduct.
            for (int row = 0; row < 3; row++)
                for (int i = -7; i <= 7; i++)
                {
                    float x = i * 2.2f + row * .9f;
                    float z = row == 0 ? -7.8f : 9.2f + 3.4f * row;
                    float h = 1.38f + .47f * ((i + 8 + row * 3) % 7);
                    float y = height - 5.62f + h * .5f;
                    float w = 1.26f + .16f * ((i + 7) % 4);
                    var building = Group(root, "Distant city block");
                    ScenicBox(building, "Roof silhouette", new Vector3(x, y, z), new Vector3(w, h, 1.25f),
                        (i + row) % 3 == 0 ? pale : dark);
                    if ((i + row) % 2 != 0) continue;
                    ScenicBox(building, "Lit window strip", new Vector3(x - w * .23f, y + .19f, z - .63f),
                        new Vector3(.10f, h * .48f, .025f), light);
                }
        }

        static void DressSaltworks(Transform root, Func<string, Color, Material> finish)
        {
            var salt = finish("Salt flats", Tone("D7CEC6"));
            var stratum = finish("Quarry lilac mineral", Tone("ACA1A5"));
            var clay = finish("Quarry warm mineral", Tone("BEA89D"));
            var hardware = finish("Silo powder coat", Tone("C8AD98"));
            var trim = finish("Silo oxidized frame", Tone("93755F"));
            var belt = finish("Conveyor belt", Tone("625A56"));
            var concentrate = finish("Unrefined salt", Tone("E4D9CC"));

            Box(root, "Quarry salt floor", new Vector3(0, -1.72f, 0),
                new Vector3(54, .30f, 31), salt);
            var cut = Group(root, "Stepped quarry mineral walls");
            for (int i = -6; i <= 6; i++)
            {
                float x = i * 2.62f;
                float z = 7.48f + .34f * (i % 3);
                float crest = .17f + .21f * ((i + 7) % 4);
                ScenicCrag(cut, new Vector3(x, -.88f + crest * .30f, z - .7f),
                    new Vector3(3.2f, 1.65f + crest, 2.04f), i % 2 == 0 ? clay : stratum, i * 12);
                ScenicCrag(cut, new Vector3(x + .5f, -.11f + crest, z + .90f),
                    new Vector3(3.2f, 2.8f, 2.4f), i % 2 == 0 ? stratum : clay, i * 17);
                ScenicCrag(cut, new Vector3(x - .52f, 1.13f + crest, z + 2.82f),
                    new Vector3(3.55f, 3.26f, 3.00f), i % 2 == 0 ? clay : stratum, i * 29);
            }

            var conveyors = Group(root, "Salt transfer conveyors and silos");
            foreach (float x in new[] { -2.6f, 4.45f })
            {
                const float z = 5.42f;
                Box(conveyors, "Conveyor truss", new Vector3(x, .82f, z),
                    new Vector3(6.88f, .35f, .76f), trim);
                Box(conveyors, "Conveyor belt run", new Vector3(x, 1.04f, z),
                    new Vector3(6.85f, .11f, .55f), belt);
                foreach (float side in new[] { -.42f, .42f })
                    Box(conveyors, "Conveyor guide rail", new Vector3(x, 1.02f, z + side),
                        new Vector3(6.98f, .12f, .075f), hardware);
                for (int i = -2; i <= 2; i++)
                {
                    float supportX = x + i * 1.32f;
                    Box(conveyors, "Conveyor support", new Vector3(supportX, -.17f, z),
                        new Vector3(.20f, 1.71f, .58f), trim);
                    ScenicCrag(conveyors, new Vector3(supportX + .25f, 1.14f, z),
                        new Vector3(1.03f, .31f + .07f * (i + 2), .50f), concentrate, i * 13);
                }
            }

            foreach (float x in new[] { -10.1f, -7.88f })
            {
                const float z = 5.55f;
                Cylinder(conveyors, "Powder silo shell", new Vector3(x, 1.02f, z), new Vector3(1.7f, 2.6f, 1.7f), hardware);
                foreach (float y in new[] { .15f, 1.2f, 2.23f })
                    Cylinder(conveyors, "Powder silo collar", new Vector3(x, y, z), new Vector3(1.78f, .10f, 1.78f), trim);
                Tube(conveyors, "Silo discharge", new Vector3(x - .45f, -.65f, z - .79f),
                    new Vector3(x - .45f, 1.38f, z - .79f), .12f, trim);
            }
        }

        static void DressHeatExchange(Transform root, Func<string, Color, Material> finish)
        {
            var bed = finish("Volcanic bed", Tone("363234"));
            var stone = finish("Fractured basalt", Tone("51494B"));
            var dark = finish("Basalt deep facets", Tone("3E393D"));
            var steel = finish("Heat exchange casing", Tone("45474B"));
            var louvre = finish("Heat exchange roof ribs", Tone("606169"));
            var copper = finish("Oxidized exchange copper", Tone("8E6556"));
            var clamp = finish("Copper pipe clamp", Tone("555255"));
            var glow = ScenicLamp(finish, "Exchange warm slit", "F6BA70", .72f);

            Box(root, "Basalt ground", new Vector3(0, -.80f, 0), new Vector3(54, .24f, 32), bed);
            var berm = Group(root, "Fractured basalt shelf");
            for (int i = -8; i <= 8; i++)
            {
                float x = i * 1.96f;
                ScenicCrag(berm, new Vector3(x, -.30f, 7.1f + .28f * (i % 3)),
                    new Vector3(2.6f, 1.35f + .15f * ((i + 9) % 6), 2.35f), i % 2 == 0 ? stone : dark, i * 19);
                if (i % 2 == 0)
                    ScenicCrag(berm, new Vector3(x - .6f, -.70f, -5.25f),
                        new Vector3(2.25f, .72f + .11f * ((i + 9) % 4), 1.40f), stone, i * 28);
            }

            var exchange = Group(root, "Copper pipe manifold and exchange sheds");
            foreach (float x in new[] { -7.8f, 2.45f, 10.55f })
            {
                Box(exchange, "Exchange housing", new Vector3(x, .80f, 5.36f),
                    new Vector3(3.56f, 2.75f, 1.42f), steel);
                Box(exchange, "Exchange intake", new Vector3(x, .71f, 4.62f),
                    new Vector3(2.34f, 1.23f, .11f), bed);
                for (int rib = -5; rib <= 5; rib++)
                    Box(exchange, "Casing roof rib", new Vector3(x + rib * .27f, 2.22f, 5.34f),
                        new Vector3(.07f, .12f, 1.43f), louvre);
                Box(exchange, "Exchange status slot", new Vector3(x, 1.55f, 4.605f),
                    new Vector3(.86f, .075f, .033f), glow);
            }
            foreach (float y in new[] { .94f, 1.53f })
            {
                const float z = 4.78f;
                Tube(exchange, "Copper manifold run", new Vector3(-5.92f, y, z),
                    new Vector3(.66f, y, z), .16f, copper);
                Tube(exchange, "Copper manifold run", new Vector3(4.31f, y, z),
                    new Vector3(8.78f, y, z), .16f, copper);
                foreach (float x in new[] { -5.58f, -3.15f, -.7f, 4.67f, 7.02f })
                    Tube(exchange, "Pipe collar", new Vector3(x - .08f, y, z),
                        new Vector3(x + .08f, y, z), .20f, clamp);
            }
            foreach (float x in new[] { -6, -1, 4, 9 })
                Box(exchange, "Low front service marker", new Vector3(x, -.18f, -4.13f),
                    new Vector3(.49f, .06f, .05f), glow);
        }

        static void DressSubstation(Transform root, Func<string, Color, Material> finish)
        {
            var wet = finish("Damp yard asphalt", Tone("46515A"));
            var puddle = finish("Thin puddle reflection", Tone("647581"));
            puddle.SetFloat("_Glossiness", .82f);
            EditorUtility.SetDirty(puddle);
            var steel = finish("Weathered substation steel", Tone("455059"));
            var edge = finish("Substation zinc hardware", Tone("707F87"));
            var wire = finish("Overhead insulated wire", Tone("242C32"));
            var porcelain = finish("Outdoor insulator porcelain", Tone("B7B8A8"));
            var beacon = ScenicLamp(finish, "Gantry warning lamp", "F4B76A", .76f);

            Box(root, "Damp service yard", new Vector3(0, -.51f, 0), new Vector3(51, .22f, 33), wet);
            foreach (var p in new[] { new Vector3(-10.5f, -.394f, 7.6f), new Vector3(-4.9f, -.394f, 7.9f),
                new Vector3(4.5f, -.394f, 8.2f), new Vector3(10.3f, -.394f, 7.35f), new Vector3(1.6f, -.394f, -6.2f) })
                Cylinder(root, "Shallow yard puddle", p, new Vector3(3.1f, .01f, 1.25f), puddle);

            var gantry = Group(root, "High voltage gantry and sagging feeder cables");
            const float z = 5.65f;
            const float top = 2.68f;
            foreach (float x in new[] { -8.4f, 8.4f })
            {
                Box(gantry, "Gantry concrete foot", new Vector3(x, -.23f, z), new Vector3(.85f, .34f, .82f), edge);
                foreach (float offset in new[] { -.25f, .25f })
                    Box(gantry, "Welded gantry leg", new Vector3(x + offset, 1.31f, z),
                        new Vector3(.10f, 2.77f, .15f), steel);
                ScenicBeam(gantry, "Gantry cross brace", new Vector3(x - .23f, .22f, z),
                    new Vector3(x + .23f, 2.52f, z), .075f, .09f, steel);
                ScenicBeam(gantry, "Gantry cross brace", new Vector3(x + .23f, .22f, z),
                    new Vector3(x - .23f, 2.52f, z), .075f, .09f, steel);
            }
            foreach (float y in new[] { top, top - .26f })
                Box(gantry, "Gantry truss chord", new Vector3(0, y, z),
                    new Vector3(17.32f, .08f, .23f), steel);
            for (int t = -8; t < 8; t++)
                ScenicBeam(gantry, "Gantry truss web", new Vector3(t, top - .26f, z),
                    new Vector3(t + 1, top, z), .060f, .11f, steel);

            for (int span = 0; span < 4; span++)
            {
                float start = -8.4f + 4.2f * span;
                float end = start + 4.2f;
                const float anchor = top - .46f;
                Insulator(gantry, new Vector3(start, anchor, z), edge, porcelain);
                for (int phase = 0; phase < 2; phase++)
                {
                    float cableZ = z + phase * .23f;
                    float dip = .39f + phase * .085f;
                    Vector3 from = new Vector3(start, anchor, cableZ);
                    for (int part = 1; part <= 7; part++)
                    {
                        float along = part / 7f;
                        Vector3 to = new Vector3(Mathf.Lerp(start, end, along),
                            anchor - 4f * dip * along * (1f - along), cableZ);
                        Tube(gantry, "Insulated overhead line", from, to, .017f, wire);
                        from = to;
                    }
                }
            }
            Insulator(gantry, new Vector3(8.4f, top - .46f, z), edge, porcelain);
            Cylinder(gantry, "Gantry amber beacon", new Vector3(8.4f, top + .15f, z),
                new Vector3(.20f, .20f, .20f), beacon);
        }

        static void Insulator(Transform root, Vector3 position, Material steel, Material porcelain)
        {
            Cylinder(root, "Insulator link", position + Vector3.up * .14f, new Vector3(.060f, .31f, .060f), steel);
            for (int i = 0; i < 3; i++)
                Cylinder(root, "Insulator rib", position + Vector3.up * (.02f + i * .068f),
                    new Vector3(.17f - i * .020f, .034f, .17f - i * .020f), porcelain);
        }

        static void DressArchive(Transform root, Func<string, Color, Material> finish)
        {
            var shade = finish("Archive deep concrete", Tone("4F4247"));
            var frame = finish("Archive rib concrete", Tone("736366"));
            var wall = finish("Archive charcoal panels", Tone("554A4F"));
            var maroon = finish("Archive burgundy service panel", Tone("63484B"));
            var brass = finish("Archive handrail brass", Tone("A88050"));
            var lamp = ScenicLamp(finish, "Archive amber wall light", "FFD291", .80f);

            Box(root, "Continuing underground slab", new Vector3(0, -.65f, 0), new Vector3(44, .25f, 26), shade);
            Box(root, "Archive foundation front face", new Vector3(0, -.36f, -4.2f),
                new Vector3(22.7f, .39f, .41f), maroon);
            Box(root, "Archive annex wall", new Vector3(0, 1.2f, 6.44f),
                new Vector3(28, 3.85f, .62f), wall);
            Box(root, "Archive rear gallery slab", new Vector3(0, .45f, 5.22f),
                new Vector3(22.6f, .37f, 1.66f), frame);
            Box(root, "Archive rear gallery dark skirt", new Vector3(0, .17f, 4.48f),
                new Vector3(22.6f, .36f, .26f), maroon);
            Box(root, "Archive handrail", new Vector3(0, 1.06f, 4.52f),
                new Vector3(22.25f, .045f, .043f), brass);
            Box(root, "Archive intermediate rail", new Vector3(0, .88f, 4.52f),
                new Vector3(22.25f, .034f, .034f), brass);

            for (int i = -3; i <= 3; i++)
            {
                float x = i * 3.61f;
                Box(root, "Archivolt pier", new Vector3(x, 1.58f, 6.02f),
                    new Vector3(.37f, 3.42f, .62f), frame);
                Box(root, "Rib capital", new Vector3(x, 2.37f, 5.92f),
                    new Vector3(.65f, .24f, .75f), frame);
                Box(root, "Gallery railing post", new Vector3(x, .84f, 4.52f),
                    new Vector3(.07f, .48f, .07f), brass);
                if (i == 3) continue;
                float bay = x + 1.805f;
                foreach (int side in new[] { -1, 1 })
                    ScenicBeam(root, "Sloping archivolt shoulder", new Vector3(bay + side * 1.51f, 2.32f, 5.99f),
                        new Vector3(bay + side * .88f, 3.22f, 5.99f), .31f, .58f, frame);
                Box(root, "Archivolt cap", new Vector3(bay, 3.24f, 5.99f), new Vector3(1.88f, .29f, .59f), frame);
                Box(root, "Inset archive panel", new Vector3(bay, 1.35f, 6.073f),
                    new Vector3(1.82f, 1.45f, .12f), maroon);
                Box(root, "Archive overhead wall light", new Vector3(bay, 2.65f, 5.905f),
                    new Vector3(.86f, .10f, .10f), lamp);
                Box(root, "Near archive foot lamp", new Vector3(bay, -.27f, -4.42f),
                    new Vector3(.43f, .060f, .035f), lamp);
            }
        }

        static void DressFreight(Transform root, Func<string, Color, Material> finish)
        {
            var skyline = finish("Night industrial background", Tone("202837"));
            var tower = finish("Night blue tower", Tone("354251"));
            var tall = finish("Night slate tower", Tone("475361"));
            var frame = finish("Galvanized roof structure", Tone("585B61"));
            var dark = finish("Night freight recess", Tone("353638"));
            var awning = finish("Muted red freight awning", Tone("855454"));
            var crates = finish("Freight wood and composite", Tone("716359"));
            var lamp = ScenicLamp(finish, "Freight amber work lamp", "F7BA72", .68f);

            Box(root, "Night scene ground", new Vector3(0, -4.74f, 5),
                new Vector3(62, .22f, 43), skyline);
            CityBelow(Group(root, "Night city behind the rooftop"), tower, tall, lamp, 1.02f);
            Box(root, "Rear parapet wall", new Vector3(0, .03f, 4.62f), new Vector3(23.3f, .75f, .27f), frame);
            Box(root, "Rear roof service apron", new Vector3(0, -.37f, 5.26f),
                new Vector3(25, .34f, 3.08f), dark);

            var annex = Group(root, "Freight awnings and roof exhausts");
            foreach (float x in new[] { -8.65f, -2.9f, 2.8f, 8.56f })
            {
                Box(annex, "Freight booth back", new Vector3(x, .46f, 5.81f),
                    new Vector3(2.63f, 1.48f, .22f), dark);
                Transform roof = Box(annex, "Sloping oxblood awning", new Vector3(x, 1.34f, 5.42f),
                    new Vector3(2.82f, .12f, 1.56f), awning);
                roof.localRotation = Quaternion.Euler(-8, 0, 0);
                foreach (float side in new[] { -.99f, .99f })
                {
                    Box(annex, "Freight awning post", new Vector3(x + side, .46f, 4.90f),
                        new Vector3(.085f, 1.35f, .085f), frame);
                    Box(annex, "Stacked freight crate", new Vector3(x + side * .52f, .06f, 5.31f),
                        new Vector3(.66f, .52f, .58f), crates);
                }
                Box(annex, "Freight booth work light", new Vector3(x - .86f, .89f, 4.88f),
                    new Vector3(.15f, .24f, .08f), lamp);
                Box(annex, "Front deck footing light", new Vector3(x, -.19f, -4.14f),
                    new Vector3(.39f, .07f, .05f), lamp);
            }

            foreach (float x in new[] { -5.77f, -.09f, 5.68f })
            {
                Box(annex, "Rooftop exhaust housing", new Vector3(x, .55f, 5.62f),
                    new Vector3(1.32f, 1.51f, 1.24f), frame);
                Box(annex, "Rooftop exhaust inset", new Vector3(x, .53f, 4.983f),
                    new Vector3(1.15f, 1.01f, .04f), dark);
                for (int rib = 0; rib < 5; rib++)
                    Box(annex, "Rooftop exhaust louvre", new Vector3(x, .16f + rib * .18f, 4.945f),
                        new Vector3(1.12f, .060f, .087f), frame);
            }
        }

        static Color Tone(string hex)
        {
            if (!ColorUtility.TryParseHtmlString("#" + hex, out Color color))
                throw new ArgumentException("Invalid scenery finish " + hex, nameof(hex));
            return color;
        }

        static Material ScenicLamp(Func<string, Color, Material> finish, string name, string hex, float brightness)
        {
            Color color = Tone(hex);
            var material = finish(name, color);
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color * brightness);
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            EditorUtility.SetDirty(material);
            return material;
        }

        static void ScenicBox(Transform root, string name, Vector3 position, Vector3 size, Material material)
        {
            var piece = Box(root, name, position, size, material);
            piece.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        static void ScenicBeam(Transform root, string name, Vector3 from, Vector3 to, float width, float depth, Material material)
        {
            var beam = Box(root, name, (from + to) * .5f, new Vector3(width, Vector3.Distance(from, to), depth), material);
            beam.localRotation = Quaternion.FromToRotation(Vector3.up, to - from);
        }

        static void Tube(Transform root, string name, Vector3 from, Vector3 to, float radius, Material material)
        {
            var piece = Cylinder(root, name, (from + to) * .5f,
                new Vector3(radius * 2, Vector3.Distance(from, to), radius * 2), material);
            piece.localRotation = Quaternion.FromToRotation(Vector3.up, to - from);
        }

        static Mesh scenicCragMesh;

        static void ScenicCrag(Transform root, Vector3 position, Vector3 size, Material material, float yaw)
        {
            var piece = new GameObject("Faceted mineral outcrop", typeof(MeshFilter), typeof(MeshRenderer));
            piece.transform.SetParent(root, false);
            piece.transform.localPosition = position;
            piece.transform.localScale = size;
            piece.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            piece.GetComponent<MeshFilter>().sharedMesh = scenicCragMesh ??= SavedCragMesh();
            var renderer = piece.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        static Mesh SavedCragMesh()
        {
            const string path = PreviewArt + "/Crag.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null) return existing;

            const int sides = 7;
            var bottom = new Vector3[sides];
            var middle = new Vector3[sides];
            var top = new Vector3[sides];
            for (int i = 0; i < sides; i++)
            {
                float angle = i * (2 * Mathf.PI / sides);
                var radial = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                bottom[i] = radial * (.38f + .02f * (i % 3)) + Vector3.down * .50f;
                middle[i] = radial * (.43f + .05f * (i % 4)) + Vector3.up * (-.22f + .08f * (i % 3));
                top[i] = radial * (.28f + .035f * (i % 3)) + new Vector3(-.09f, .34f + .06f * (i % 4), .07f);
            }

            // Separate the vertices of each triangle so the quarry strata and the basalt use flat facets.
            var vertices = new List<Vector3>(sides * 18);
            void Add(Vector3 a, Vector3 b, Vector3 c)
            {
                vertices.Add(a);
                vertices.Add(b);
                vertices.Add(c);
            }
            for (int i = 0; i < sides; i++)
            {
                int j = (i + 1) % sides;
                Add(new Vector3(0, -.5f, 0), bottom[i], bottom[j]);
                Add(bottom[i], middle[i], bottom[j]);
                Add(bottom[j], middle[i], middle[j]);
                Add(middle[i], top[i], middle[j]);
                Add(middle[j], top[i], top[j]);
                Add(new Vector3(-.08f, .44f, .06f), top[j], top[i]);
            }
            var triangles = new int[vertices.Count];
            for (int i = 0; i < triangles.Length; i++) triangles[i] = i;
            var mesh = new Mesh { name = "Faceted mineral outcrop" };
            mesh.SetVertices(vertices);
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }
    }
}
