using System;
using UnityEditor;
using UnityEngine;

namespace YesterdayConvoy.Editor
{
    public static partial class FormationPreviewMapTools
    {
        static void DressHeatExchange(Transform root, Func<string, Color, Material> finish)
        {
            var bed = finish("Volcanic bed", Tone("262325"));
            var stone = finish("Fractured basalt", Tone("423C3F"));
            var ash = finish("Basalt weathered faces", Tone("544A49"));
            var dark = finish("Basalt deep facets", Tone("302D31"));
            var steel = finish("Heat exchange casing", Tone("3D383B"));
            var ribs = finish("Heat exchange roof ribs", Tone("5E5557"));
            var copper = finish("Oxidized exchange copper", Tone("99634D"));
            var clamp = finish("Copper pipe clamp", Tone("3E3736"));
            var glow = ScenicLamp(finish, "Exchange warm slit", "FFB460", .76f);
            SetDressingFinish(copper, .36f, .47f);
            SetDressingFinish(ribs, .25f, .31f);
            SetDressingFinish(bed, 0, .06f, DressingGrain("Basalt grit", .28f, 6205), new Vector2(17, 12));

            Box(root, "Dark fractured rock bed", new Vector3(1, -1.08f, 0), new Vector3(57, .32f, 35), bed);
            var rock = Group(root, "Irregular basalt shelves and broken scree");
            var random = new System.Random(8042);
            float Range(float low, float high) => Mathf.Lerp(low, high, (float)random.NextDouble());
            Material Rock(int index) => index % 5 == 0 ? ash : index % 3 == 0 ? dark : stone;

            for (int i = 0; i < 17; i++)
            {
                float x = -14 + i * 1.84f + Range(-.36f, .36f);
                ScenicCrag(rock, new Vector3(x, -.04f, Range(6.35f, 7.31f)),
                    new Vector3(Range(2.35f, 3.80f), Range(1.50f, 2.75f), Range(2.65f, 3.65f)), Rock(i), Range(0, 130));
                ScenicCrag(rock, new Vector3(x + Range(-.7f, .7f), .5f, Range(8.2f, 10.2f)),
                    new Vector3(Range(2.7f, 4.20f), Range(2.7f, 3.8f), Range(2.25f, 3.90f)), Rock(i + 2), Range(10, 180));
            }
            for (int i = 0; i < 25; i++)
            {
                float x = -13 + i * 1.20f + Range(-.38f, .38f);
                float z = Range(-6.65f, -4.99f);
                ScenicCrag(rock, new Vector3(x, -.77f, z),
                    new Vector3(Range(1.08f, 2.15f), Range(.70f, 1.42f), Range(.91f, 1.61f)), Rock(i), Range(0, 350));
            }
            for (int i = 0; i < 13; i++)
            {
                float z = -6.2f + i * 1.01f + Range(-.25f, .25f);
                ScenicCrag(rock, new Vector3(Range(12.3f, 13.2f), -.66f, z),
                    new Vector3(Range(1.35f, 2.25f), Range(.65f, 1.60f), Range(1.3f, 2.05f)), Rock(i + 3), Range(0, 260));
                ScenicCrag(rock, new Vector3(Range(15.6f, 17.6f), -.46f, z + .55f),
                    new Vector3(Range(2.03f, 4.00f), Range(1.10f, 2.30f), Range(2.18f, 3.52f)), Rock(i + 1), Range(15, 250));
            }

            var exchange = Group(root, "Ribbed exchangers and copper return manifold");
            HeatExchanger(exchange, new Vector3(-7.1f, 0, 5.35f), 3.50f, steel, ribs, dark, glow);
            HeatExchanger(exchange, new Vector3(1.76f, 0, 5.44f), 3.65f, steel, ribs, dark, glow);
            HeatExchanger(exchange, new Vector3(10.32f, 0, 5.78f), 3.88f, steel, ribs, dark, glow);
            HeatExchanger(exchange, new Vector3(14.68f, -.18f, 2.62f), 2.60f, steel, ribs, dark, glow);
            foreach (float y in new[] { .61f, 1.25f })
            {
                const float rear = 4.9f;
                const float pipeRadius = .26f;
                Tube(exchange, "Copper header to first exchanger", new Vector3(-10.9f, y, rear),
                    new Vector3(-8.77f, y, rear), pipeRadius, copper);
                Tube(exchange, "Copper manifold between exchangers", new Vector3(-5.39f, y, rear),
                    new Vector3(.07f, y, rear), pipeRadius, copper);
                Tube(exchange, "Copper manifold between exchangers", new Vector3(3.47f, y, rear),
                    new Vector3(8.43f, y, rear), pipeRadius, copper);
                Tube(exchange, "Copper return header", new Vector3(12.18f, y, rear),
                    new Vector3(13.58f, y, rear), pipeRadius, copper);
                MeshPart(exchange, "Curved copper return", new Vector3(13.58f, y, rear), DressingCopperBend(), copper);
                Tube(exchange, "Return pipes alongside the battlefield", new Vector3(14.58f, y, rear - 1),
                    new Vector3(14.58f, y, -3.22f), pipeRadius, copper);
                MeshPart(exchange, "Return end elbow into below-grade culvert", new Vector3(14.58f, y, -3.22f),
                    DressingCopperBend(), copper).localRotation = Quaternion.LookRotation(Vector3.up, Vector3.left);
                foreach (float x in new[] { -9.25f, -4.90f, -2.83f, -.51f, 4.00f, 6.34f, 8.15f, 12.74f })
                    Tube(exchange, "Dark collar around copper header", new Vector3(x - .11f, y, rear),
                        new Vector3(x + .11f, y, rear), .31f, clamp);
                foreach (float z in new[] { 3.68f, 1.72f, -.18f, -2.20f })
                    Tube(exchange, "Dark collar around return pipe", new Vector3(14.58f, y, z - .1f),
                        new Vector3(14.58f, y, z + .1f), .31f, clamp);
            }
            foreach (float z in new[] { 3.68f, 1.72f, -.18f, -2.20f })
            {
                Box(exchange, "Return pipe saddle", new Vector3(14.58f, -.03f, z), new Vector3(.80f, .80f, .34f), steel);
                Box(exchange, "Basalt anchor bolt strap", new Vector3(14.58f, -.36f, z), new Vector3(1.34f, .17f, .71f), ribs);
            }

            var skirt = Group(root, "Low cooling channel below the deck edge");
            Box(skirt, "Recessed front cooling face", new Vector3(0, -.46f, -4.30f),
                new Vector3(22.04f, .46f, .19f), dark);
            for (int i = -5; i <= 5; i++)
            {
                float x = i * 2.02f;
                Box(skirt, "Cooling channel coping", new Vector3(x, -.29f, -4.46f),
                    new Vector3(.16f, .47f, .16f), steel);
                Box(skirt, "Black cooling vent recess", new Vector3(x + .53f, -.42f, -4.415f),
                    new Vector3(.58f, .22f, .08f), bed);
                if (i % 2 == 0)
                    Box(skirt, "Amber seam lamp", new Vector3(x + .53f, -.37f, -4.46f),
                        new Vector3(.40f, .047f, .019f), glow);
            }
        }

        static void HeatExchanger(Transform root, Vector3 origin, float width,
            Material steel, Material ribs, Material recess, Material glow)
        {
            var plant = Group(root, "Chamfered copper exchange housing");
            plant.position = Vector3.zero;
            Box(plant, "Foundation", new Vector3(0, -.49f, 0), new Vector3(width + .25f, .34f, 1.76f), recess);
            NativeIndustrialProp(plant, "S_export_cube216", new Vector3(0, 1.25f, 0), new Vector3(width, 1.58f, 1.52f));
            Box(plant, "Setback roof deck", new Vector3(0, 1.65f, .33f), new Vector3(width - .1f, .24f, .86f), ribs);
            var chamfer = Box(plant, "Inclined radiator face", new Vector3(0, 1.44f, -.39f),
                new Vector3(width - .04f, .16f, 1.02f), steel);
            chamfer.localRotation = Quaternion.Euler(-37, 0, 0);

            NativeIndustrialProp(plant, "OP_127", new Vector3(0, .97f, -.83f),
                new Vector3(width * .58f, .76f, .13f));
            Box(plant, "Hot service lamp below grille", new Vector3(0, .19f, -.905f),
                new Vector3(width * .33f, .062f, .045f), glow);
            for (int rib = -5; rib <= 5; rib++)
            {
                float x = rib * width / 19;

                var brace = Box(plant, "Inclined roof rib", new Vector3(x, 1.52f, -.42f),
                    new Vector3(.064f, .079f, .96f), ribs);
                brace.localRotation = chamfer.localRotation;
            }
            foreach (float x in new[] { -width * .36f, width * .36f })
                Box(plant, "Amber exchanger position light", new Vector3(x, 1.10f, -.787f),
                    new Vector3(.43f, .061f, .037f), glow);
            plant.position = origin;
        }

        static void DressSubstation(Transform root, Func<string, Color, Material> finish)
        {
            var asphalt = finish("Damp yard asphalt", Tone("484F55"));
            var yardEdge = finish("Weathered runoff concrete", Tone("62686A"));
            var wetMargin = finish("Dark puddle margin", Tone("414B53"));
            var puddle = finish("Washed shallow puddle", Tone("707E87"));
            var steel = finish("Weathered substation steel", Tone("38434B"));
            var zinc = finish("Substation zinc hardware", Tone("69737A"));
            var cabinet = finish("Utility housing blue grey", Tone("59636A"));
            var wire = finish("Overhead insulated wire", Tone("252D32"));
            var porcelain = finish("Outdoor insulator porcelain", Tone("BBBDB7"));
            var warning = finish("Dry yellow yard paint", Tone("A18B51"));
            var beacon = ScenicLamp(finish, "Gantry warning lamp", "FFD196", .66f);
            SetDressingFinish(asphalt, .03f, .33f, DressingGrain("Wet yard grain", .35f, 4203), new Vector2(19, 12));
            SetDressingFinish(puddle, .25f, .89f, DressingGrain("Puddle ripples", .12f, 4209), new Vector2(1.1f, 2.8f));
            SetDressingFinish(zinc, .32f, .40f);

            Box(root, "Rain-washed service yard", new Vector3(0, -.59f, 0), new Vector3(49, .26f, 32), asphalt);
            var yard = Group(root, "Runoff patches and drains beside the gate");
            var puddleShape = DressingPuddleShape();
            foreach (var (x, z, width, depth, yaw) in new[]
            {
                (-10.3f, 5.38f, 3.35f, 1.30f, 15f), (-5.17f, 6.68f, 3.20f, 2.00f, 3f),
                (-.63f, 4.94f, 3.18f, 1.25f, 185f), (3.46f, 6.14f, 2.73f, 1.25f, 160f),
                (7.63f, 5.06f, 2.66f, 1.14f, 15f), (11.85f, 5.20f, 2.67f, 1.59f, 80f),
                (12.32f, 2.43f, 1.46f, 2.36f, 6f), (14.65f, -.62f, 3.32f, 2.71f, 39f),
                (12.75f, -3.28f, 2.73f, 1.81f, 130f), (16.90f, -4.67f, 3.65f, 2.72f, 157f),
                (7.88f, -5.23f, 3.20f, 1.62f, 15f), (1.36f, -4.93f, 2.62f, .91f, 45f),
                (-4.11f, -5.22f, 3.41f, 1.30f, 175f), (-9.14f, -4.92f, 3.72f, 1.10f, 189f)
            })
            {
                var patch = MeshPart(yard, "Irregular wet patch perimeter", new Vector3(x, -.458f, z), puddleShape, wetMargin);
                patch.localScale = new Vector3(width * 1.11f, 1, depth * 1.10f);
                patch.localRotation = Quaternion.Euler(0, yaw, 0);
                patch = MeshPart(yard, "Rainwater pooled on asphalt", new Vector3(x + .04f, -.453f, z + .02f), puddleShape, puddle);
                patch.localScale = new Vector3(width, 1, depth);
                patch.localRotation = Quaternion.Euler(0, yaw, 0);
            }

            Box(yard, "Side service lane painted line", new Vector3(11.65f, -.448f, .17f),
                new Vector3(.052f, .014f, 8.44f), warning);
            Box(yard, "Underside curb beside drain", new Vector3(12.16f, -.37f, .17f),
                new Vector3(.15f, .18f, 8.44f), yardEdge);
            foreach (float z in new[] { -3.26f, -.16f, 2.83f })
            {
                Box(yard, "Cast iron yard drain", new Vector3(11.91f, -.445f, z),
                    new Vector3(.31f, .04f, .71f), wire);
                for (int rib = -3; rib <= 3; rib++)
                    Box(yard, "Drain grille bar", new Vector3(11.91f, -.418f, z + .084f * rib),
                        new Vector3(.27f, .019f, .020f), zinc);
            }

            var stations = Group(root, "Peripheral switchgear and utility housing");
            SubstationCabinet(stations, new Vector3(14.62f, 0, 2.70f), new Vector3(3.08f, 2.82f, 4.90f),
                cabinet, steel, zinc, beacon);
            SubstationCabinet(stations, new Vector3(17.50f, 0, 4.18f), new Vector3(2.24f, 3.25f, 2.73f),
                cabinet, steel, zinc, beacon);
            SubstationCabinet(stations, new Vector3(-12.33f, 0, 5.66f), new Vector3(2.28f, 2.78f, 2.90f),
                cabinet, steel, zinc, beacon);
            SubstationCabinet(stations, new Vector3(12.93f, 0, 6.27f), new Vector3(1.34f, 1.30f, 1.16f),
                cabinet, steel, zinc, beacon);
            SubstationCabinet(stations, new Vector3(12.98f, 0, -.90f), new Vector3(.74f, 1.15f, .62f),
                cabinet, steel, zinc, beacon);
            NativeIndustrialProp(stations, "S_export_cube3", new Vector3(13.05f, 1.48f, -2.22f),
                new Vector3(.82f, 1.83f, .59f));
            NativeIndustrialProp(stations, "S_Outworld_prop_0636", new Vector3(14.08f, .26f, -3.06f),
                new Vector3(2.45f, .59f, .49f));
            NativeIndustrialProp(stations, "S_Outworld_prop_0636", new Vector3(12.74f, .31f, 6.76f),
                new Vector3(1.68f, .65f, .49f));
            foreach (float x in new[] { 13.6f, 14.57f, 15.56f })
            {
                float z = 5.18f;
                Box(stations, "Concrete electrical pedestal", new Vector3(x, -.26f, z), new Vector3(.72f, .35f, .72f), yardEdge);
                Cylinder(stations, "Switchgear copper stand", new Vector3(x, .22f, z), new Vector3(.18f, .86f, .18f), steel);
                for (int i = 0; i < 5; i++)
                    Cylinder(stations, "Exposed multi-fin ceramic bushing", new Vector3(x, .53f + i * .118f, z),
                        new Vector3(.44f - i * .045f, .056f, .44f - i * .045f), porcelain);
                Tube(stations, "Switchgear conduit from housing", new Vector3(x, 1.1f, z),
                    new Vector3(x, 1.1f, z - .81f), .061f, zinc);
            }

            var gantry = Group(root, "Closer double-chord high-voltage gantry");
            const float gantryZ = 5.09f;
            const float gantryTop = 2.35f;
            const float left = -9.62f;
            const float right = 11.78f;
            foreach (float x in new[] { left, right })
            {
                Box(gantry, "Gantry concrete footing", new Vector3(x, -.22f, gantryZ),
                    new Vector3(.92f, .45f, .88f), yardEdge);
                foreach (float side in new[] { -.29f, .29f })
                    Box(gantry, "Welded vertical channel steel", new Vector3(x + side, 1.14f, gantryZ),
                        new Vector3(.13f, 2.43f, .19f), steel);
                for (int level = 0; level < 3; level++)
                {
                    float low = level * .67f + .12f;
                    float high = low + .69f;
                    ScenicBeam(gantry, "Gantry lattice brace", new Vector3(x - .26f, low, gantryZ),
                        new Vector3(x + .26f, high, gantryZ), .075f, .12f, steel);
                    ScenicBeam(gantry, "Gantry lattice brace", new Vector3(x + .26f, low, gantryZ),
                        new Vector3(x - .26f, high, gantryZ), .075f, .12f, steel);
                }
            }
            foreach (float y in new[] { gantryTop, gantryTop - .27f })
                Box(gantry, "Gantry truss chord", new Vector3((left + right) * .5f, y, gantryZ),
                    new Vector3(right - left + .54f, .086f, .22f), steel);
            for (int i = 0; i < 22; i++)
            {
                float a = Mathf.Lerp(left, right, i / 22f);
                float b = Mathf.Lerp(left, right, (i + 1) / 22f);
                float aY = i % 2 == 0 ? gantryTop : gantryTop - .27f;
                float bY = i % 2 == 0 ? gantryTop - .27f : gantryTop;
                ScenicBeam(gantry, "Slanted truss web", new Vector3(a, aY, gantryZ),
                    new Vector3(b, bY, gantryZ), .062f, .13f, steel);
            }
            const int spans = 5;
            const float anchor = gantryTop - .52f;
            for (int span = 0; span < spans; span++)
            {
                float start = Mathf.Lerp(left, right, span / (float)spans);
                float end = Mathf.Lerp(left, right, (span + 1) / (float)spans);
                Insulator(gantry, new Vector3(start, anchor, gantryZ), zinc, wire);
                for (int phase = 0; phase < 2; phase++)
                {
                    float z = gantryZ + phase * .26f;
                    float dip = .50f + phase * .054f;
                    Vector3 from = new Vector3(start, anchor, z);
                    for (int part = 1; part <= 8; part++)
                    {
                        float along = part / 8f;
                        Vector3 to = new Vector3(Mathf.Lerp(start, end, along), anchor - 4f * dip * along * (1 - along), z);
                        Tube(gantry, "Sagging insulated feeder cable", from, to, .027f, wire);
                        from = to;
                    }
                }
            }
            Insulator(gantry, new Vector3(right, anchor, gantryZ), zinc, wire);
            Cylinder(gantry, "Amber gantry beacon", new Vector3(right - .10f, gantryTop + .16f, gantryZ),
                new Vector3(.24f, .22f, .24f), beacon);
        }

        static void SubstationCabinet(Transform root, Vector3 point, Vector3 size,
            Material finish, Material frame, Material edge, Material beacon)
        {
            var housing = Group(root, "Weatherproof electrical room");
            housing.position = Vector3.zero;
            float floor = -.36f;
            float top = floor + size.y;
            float front = -size.z * .5f;
            NativeIndustrialProp(housing, "S_export_cube0", new Vector3(0, top, 0), size);
            Box(housing, "Fabricated sheet metal coping", new Vector3(0, top, 0),
                new Vector3(size.x + .12f, .11f, size.z + .14f), edge);
            Box(housing, "Rain edge on front eave", new Vector3(0, top - .12f, front - .09f),
                new Vector3(size.x + .14f, .14f, .16f), frame);
            Box(housing, "Recess behind access panel", new Vector3(0, floor + size.y * .43f, front - .018f),
                new Vector3(size.x * .74f, size.y * .67f, .05f), frame);
            Box(housing, "Raised maintenance panel", new Vector3(0, floor + size.y * .43f, front - .052f),
                new Vector3(size.x * .64f, size.y * .60f, .055f), finish);
            NativeIndustrialProp(housing, "S_Outworld_prop_0733",
                new Vector3(size.x * .08f, floor + size.y * .72f, front - .094f),
                new Vector3(size.x * .31f, size.y * .55f, .085f));
            Box(housing, "Amber awning lamp", new Vector3(0, floor + size.y * .86f, front - .076f),
                new Vector3(size.x * .31f, .053f, .068f), beacon);

            float left = -size.x * .5f - .025f;
            NativeIndustrialProp(housing, "OP_127", new Vector3(left - .025f, floor + size.y * .82f, -.11f),
                new Vector3(size.z * .62f, size.y * .27f, .098f), 90);
            if (size.x >= 2)
                NativeIndustrialProp(housing, "S_export_cube224", new Vector3(size.x * .16f, top + .43f, -.19f),
                    new Vector3(size.x * .42f, .38f, size.z * .27f));
            foreach (float z in new[] { -size.z * .32f, size.z * .32f })
                Tube(housing, "Rainwater downpipe", new Vector3(left - .085f, floor + .04f, z),
                    new Vector3(left - .085f, top - .12f, z), .052f, frame);
            housing.position = point;
        }

        static void Insulator(Transform root, Vector3 position, Material steel, Material porcelain)
        {
            Cylinder(root, "Gantry suspension link", position + Vector3.up * .12f, new Vector3(.064f, .31f, .064f), steel);
            for (int i = 0; i < 3; i++)
                Cylinder(root, "Gantry suspension insulator fin", position + Vector3.up * (.02f + i * .067f),
                    new Vector3(.17f - i * .018f, .040f, .17f - i * .018f), porcelain);
        }

        static void SetDressingFinish(Material material, float metallic, float gloss, Texture2D texture = null,
            Vector2 scale = default)
        {
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Glossiness", gloss);
            if (texture != null)
            {
                material.mainTexture = texture;
                material.mainTextureScale = scale;
            }
            EditorUtility.SetDirty(material);
        }

        static Texture2D DressingGrain(string name, float contrast, int seed)
        {
            string path = $"{PreviewArt}/{name}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing != null) return existing;

            const int resolution = 128;
            var texture = new Texture2D(resolution, resolution, TextureFormat.RGB24, true)
            {
                name = name,
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 4
            };
            var pixels = new Color32[resolution * resolution];
            var random = new System.Random(seed);
            for (int y = 0; y < resolution; y++)
                for (int x = 0; x < resolution; x++)
                {
                    float u = x / (resolution - 1f), v = y / (resolution - 1f);
                    float low = RepeatableDressingNoise(u, v, 4, seed * .01f);
                    float coarse = RepeatableDressingNoise(u, v, 11, seed * .023f);
                    float micro = (float)random.NextDouble();
                    float shade = .61f * low + .24f * coarse + .15f * micro;
                    byte value = (byte)Mathf.RoundToInt(Mathf.Clamp01(.98f - 2 * contrast * (1 - shade)) * 255);
                    pixels[y * resolution + x] = new Color32(value, value, value, byte.MaxValue);
                }
            texture.SetPixels32(pixels);
            texture.Apply();
            AssetDatabase.CreateAsset(texture, path);
            return texture;
        }

        static float RepeatableDressingNoise(float u, float v, float frequency, float offset)
        {
            float ax = frequency * u;
            float ay = frequency * v;
            return Mathf.Lerp(
                Mathf.Lerp(Mathf.PerlinNoise(ax + offset, ay), Mathf.PerlinNoise(ax + offset - frequency, ay), u),
                Mathf.Lerp(Mathf.PerlinNoise(ax + offset, ay - frequency), Mathf.PerlinNoise(ax + offset - frequency, ay - frequency), u), v);
        }

        static Mesh DressingPuddleShape()
        {
            const string path = PreviewArt + "/Runoff puddle.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null) return existing;

            var outline = new[]
            {
                new Vector2(-.49f, .02f), new Vector2(-.40f, .19f), new Vector2(-.44f, .28f),
                new Vector2(-.26f, .35f), new Vector2(-.15f, .46f), new Vector2(.03f, .37f),
                new Vector2(.20f, .43f), new Vector2(.26f, .29f), new Vector2(.45f, .17f),
                new Vector2(.49f, -.01f), new Vector2(.37f, -.11f), new Vector2(.41f, -.22f),
                new Vector2(.28f, -.34f), new Vector2(.10f, -.27f), new Vector2(-.03f, -.45f),
                new Vector2(-.17f, -.39f), new Vector2(-.31f, -.27f), new Vector2(-.42f, -.24f)
            };
            var vertices = new Vector3[outline.Length + 1];
            var uv = new Vector2[vertices.Length];
            uv[0] = Vector2.one * .5f;
            var triangles = new int[outline.Length * 3];
            for (int i = 0; i < outline.Length; i++)
            {
                vertices[i + 1] = new Vector3(outline[i].x, 0, outline[i].y);
                uv[i + 1] = outline[i] + Vector2.one * .5f;
                triangles[i * 3] = 0;
                triangles[i * 3 + 1] = i + 1;
                triangles[i * 3 + 2] = (i + 1) % outline.Length + 1;
            }
            var mesh = new Mesh { name = "Irregular rainwater outline", vertices = vertices, uv = uv, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        static Mesh DressingCopperBend()
        {
            const string path = PreviewArt + "/Copper return elbow.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null) return existing;

            const int rings = 13, sides = 16;
            var vertices = new Vector3[rings * sides];
            var normals = new Vector3[vertices.Length];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[(rings - 1) * sides * 6];
            for (int ring = 0; ring < rings; ring++)
            {
                float a = Mathf.PI * .5f * ring / (rings - 1);
                var center = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a) - 1);
                var perpendicular = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                for (int side = 0; side < sides; side++)
                {
                    int vertex = ring * sides + side;
                    float b = 2 * Mathf.PI * side / sides;
                    normals[vertex] = Mathf.Cos(b) * Vector3.up + Mathf.Sin(b) * perpendicular;
                    vertices[vertex] = center + .26f * normals[vertex];
                    uv[vertex] = new Vector2(ring / (rings - 1f), side / (float)sides);
                    if (ring == rings - 1) continue;

                    int to = ring * sides + (side + 1) % sides;
                    int index = vertex * 6;
                    triangles[index] = vertex;
                    triangles[index + 1] = to;
                    triangles[index + 2] = vertex + sides;
                    triangles[index + 3] = to;
                    triangles[index + 4] = to + sides;
                    triangles[index + 5] = vertex + sides;
                }
            }
            var mesh = new Mesh
            {
                name = "Ninety-degree copper elbow",
                vertices = vertices,
                normals = normals,
                uv = uv,
                triangles = triangles
            };
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }
    }
}
