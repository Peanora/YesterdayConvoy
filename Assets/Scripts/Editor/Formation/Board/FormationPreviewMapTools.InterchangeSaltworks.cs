using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace YesterdayConvoy.Editor
{
    public static partial class FormationPreviewMapTools
    {
        static void DressInterchange(Transform root, Func<string, Color, Material> finish)
        {
            var column = finish("Station precast face", Tone("89808A"));
            var shade = finish("Station concrete undercut", Tone("666475"));
            var coping = finish("Station lilac aggregate", Tone("B9ACAD"));
            var ochre = finish("Ocher handrail", Tone("C59752"));
            var cityRoad = ScenicLamp(finish, "Atmospheric city streets", "797E9D", .36f);
            var cityWalls = new[]
            {
                ScenicLamp(finish, "Cobblestone violet towers", "777D9F", .23f),
                ScenicLamp(finish, "Slate indigo towers", "697694", .22f),
                ScenicLamp(finish, "Mauve midrise towers", "9493AF", .23f),
                ScenicLamp(finish, "Distant apartment towers", "A6A2B9", .28f)
            };
            var window = ScenicLamp(finish, "Sunlit office windows", "FFE0AB", .56f);
            var reflects = ScenicLamp(finish, "Cool window reflections", "9FBFD5", .34f);
            var farViaduct = ScenicLamp(finish, "Distant lilac viaduct", "86819F", .20f);
            var distantLedge = ScenicLamp(finish, "Distant pink horizon", "CAB1BD", .29f);

            var city = Group(root, "Periwinkle city below the station");
            ScenicBox(city, "City street bed", new Vector3(0, -5.79f, 1.5f),
                new Vector3(62, .22f, 47), cityRoad);
            ScenicBox(city, "Distant lavender embankment", new Vector3(0, -4.95f, 20),
                new Vector3(61, .32f, 11), distantLedge);
            AddInterchangeCity(city, cityWalls, window, reflects);

            var bridge = Group(root, "Station deck structure");
            Box(bridge, "Full precast girder at deck front", new Vector3(0, -.38f, -4.23f),
                new Vector3(22.6f, .65f, .49f), column);
            Box(bridge, "Continuous ochre sill", new Vector3(0, -.26f, -4.49f),
                new Vector3(22.53f, .07f, .038f), ochre);
            Box(bridge, "Girder shadow undercut", new Vector3(0, -.76f, -4.18f),
                new Vector3(22.49f, .17f, .37f), shade);
            for (int i = -2; i <= 2; i++)
                AddInterchangePier(bridge, i * 5.00f, -4.22f, -.62f, -4.92f, 1.0f, column, coping, ochre);

            Box(bridge, "Dark lower rear rail", new Vector3(0, .30f, 4.31f),
                new Vector3(22.49f, .039f, .057f), shade);
            Box(bridge, "Rear upper ochre rail", new Vector3(0, .53f, 4.31f),
                new Vector3(22.49f, .047f, .076f), ochre);
            for (int i = -8; i <= 8; i++)
            {
                float x = i * 1.34f;
                NativeIndustrialProp(bridge, i % 2 == 0 ? "S_export_cube177" : "S_export_cube199",
                    new Vector3(x, .10f, 4.24f), new Vector3(1.328f, .23f, .39f));
                Box(bridge, "Parapet rail post", new Vector3(x, .29f, 4.30f),
                    new Vector3(.097f, .50f, .145f), column);
                NativeIndustrialProp(bridge, "S_export_cube232", new Vector3(x, .16f, 4.27f),
                    new Vector3(.20f, .15f, .24f));
            }

            foreach (float x in new[] { -8.25f, 8.52f })
            {
                var pedestal = Group(bridge, "Tall raked overpass support behind the board");
                NativeIndustrialProp(pedestal, "S_export_cube232", new Vector3(x, .70f, 4.96f),
                    new Vector3(1.54f, .70f, 1.05f));
                float lean = x < 0 ? -.79f : .82f;
                Vector3 lower = new(x, .68f, 5.04f);
                Vector3 upper = new(x + lean, 4.43f, 6.28f);
                var shaft = Box(pedestal, "Raked pillar web", (lower + upper) * .5f,
                    new Vector3(1.14f, Vector3.Distance(lower, upper), .78f), column);
                shaft.localRotation = Quaternion.FromToRotation(Vector3.up, upper - lower);
                shaft.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                Vector3 nose = new(0, 0, -.42f);
                var inset = Box(pedestal, "Ochre inset in the pillar face", (lower + upper) * .5f + nose,
                    new Vector3(.21f, Vector3.Distance(lower, upper) * .89f, .05f), ochre);
                inset.localRotation = shaft.localRotation;
                inset.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            }

            var overpass = Group(root, "Low arched flyover across the valley");
            ScenicBox(overpass, "Distant track slab", new Vector3(0, -1.37f, 8.85f),
                new Vector3(42, .32f, 1.1f), farViaduct);
            ScenicBox(overpass, "Track-side light edge", new Vector3(0, -1.201f, 8.32f),
                new Vector3(42, .045f, .041f), coping);
            var arches = SavedInterchangeArch();
            for (int i = -4; i <= 4; i++)
            {
                var part = MeshPart(overpass, "Elliptic concrete bridge arch", new Vector3(i * 4.6f, -4.88f, 8.83f),
                    arches, farViaduct);
                part.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        static void AddInterchangePier(Transform root, float x, float z, float top, float bottom, float scale,
            Material column, Material coping, Material ochre)
        {
            float height = (top - bottom) * scale;
            Box(root, "Main pier stem", new Vector3(x, top - height * .5f, z),
                new Vector3(.66f * scale, height, .76f * scale), column);
            Box(root, "Wide precast capital", new Vector3(x, top - .19f * scale, z),
                new Vector3(.98f * scale, .54f * scale, .93f * scale), coping);
            foreach (int side in new[] { -1, 1 })
                ScenicBeam(root, "Diagonally tapered head", new Vector3(x, top - 1.29f * scale, z),
                    new Vector3(x + side * 1.39f * scale, top - .16f * scale, z), .30f * scale, .69f * scale, column);
            Box(root, "Pier locator mark", new Vector3(x, top - .16f * scale, z - .475f * scale),
                new Vector3(.19f * scale, .12f * scale, .018f * scale), ochre);
        }

        static void AddInterchangeCity(Transform root, Material[] walls, Material warmWindow, Material coolWindow)
        {
            var windowStack = SavedInterchangeWindowStack();
            for (int blockRow = -4; blockRow <= 5; blockRow++)
                for (int block = -12; block <= 12; block++)
                {
                    int key = (block + 20) * 593 + (blockRow + 12) * 79;
                    float x = block * 1.79f + .30f * ((blockRow + 4) % 3) + (MapPattern(key) - .5f) * .43f;
                    float z = blockRow * 2.72f + (MapPattern(key + 6) - .5f) * .67f;
                    if (Mathf.Abs(x) < 11.87f && Mathf.Abs(z) < 6.28f) continue;
                    if (Mathf.Abs(x) > 20.5f || z < -9.8f) continue;

                    float tall = Mathf.Abs(x) > 11.9f && z < 6.7f ? 3.0f : 3.8f;
                    float height = 1.33f + MapPattern(key + 3) * tall;
                    float width = .95f + MapPattern(key + 7) * .50f;
                    float depth = 1.01f + MapPattern(key + 12) * .50f;
                    float y = -5.61f + height * .5f;
                    var finish = walls[(int)(MapPattern(key + 9) * walls.Length) % walls.Length];
                    ScenicBox(root, "Setback apartment tower", new Vector3(x, y, z),
                        new Vector3(width, height, depth), finish);
                    if (height > 3.45f)
                    {
                        ScenicBox(root, "Rooftop plant room", new Vector3(x + width * .07f, y + height * .5f + .14f, z),
                            new Vector3(width * .74f, .28f, depth * .68f), walls[2]);
                        if (block % 3 == 0)
                            ScenicBox(root, "Apartment roof aerial", new Vector3(x + .11f, y + height * .5f + .46f, z),
                                new Vector3(.04f, .59f, .04f), finish);
                    }

                    if (blockRow > 3 && block % 2 != 0) continue;
                    foreach (int side in new[] { -1, 1 })
                    {
                        var glass = side < 0 ? warmWindow : coolWindow;
                        float sill = y + .18f + side * .11f;
                        float windowX = x + side * width * .23f;
                        float windowZ = z - depth * .5f - .021f;
                        var glazing = MeshPart(root, "Three floors of city windows", new Vector3(windowX, sill, windowZ),
                            windowStack, glass);
                        glazing.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                    }
                }
        }

        static Mesh SavedInterchangeWindowStack()
        {
            const string path = PreviewArt + "/Interchange window stack.asset";
            var saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (saved != null) return saved;

            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            for (int floor = -1; floor <= 1; floor++)
            {
                float sill = floor * .41f;
                AddMapQuad(vertices, triangles, new Vector3(-.048f, sill - .11f, 0), new Vector3(-.048f, sill + .11f, 0),
                    new Vector3(.048f, sill + .11f, 0), new Vector3(.048f, sill - .11f, 0));
            }
            var mesh = new Mesh { name = "Three floors of tower windows" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        static Mesh SavedInterchangeArch()
        {
            const string path = PreviewArt + "/Interchange flyover arch.asset";
            var saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (saved != null) return saved;

            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            const int cuts = 12;
            for (int i = 0; i < cuts; i++)
            {
                float x0 = -2.30f + i * 4.60f / cuts;
                float x1 = -2.30f + (i + 1) * 4.60f / cuts;
                float floor0 = ArchCut(x0);
                float floor1 = ArchCut(x1);
                AddMapQuad(vertices, triangles, new Vector3(x0, floor0, -.36f), new Vector3(x0, 3.42f, -.36f),
                    new Vector3(x1, 3.42f, -.36f), new Vector3(x1, floor1, -.36f));
                AddMapQuad(vertices, triangles, new Vector3(x1, floor1, .36f), new Vector3(x1, 3.42f, .36f),
                    new Vector3(x0, 3.42f, .36f), new Vector3(x0, floor0, .36f));
                AddMapQuad(vertices, triangles, new Vector3(x1, floor1, -.36f), new Vector3(x1, floor1, .36f),
                    new Vector3(x0, floor0, .36f), new Vector3(x0, floor0, -.36f));
            }
            var mesh = new Mesh { name = "Elliptic arch span" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        static float ArchCut(float x)
        {
            if (Mathf.Abs(x) >= 2.03f) return 0;
            float shape = x / 2.03f;
            return 1.24f + 1.69f * Mathf.Sqrt(1f - shape * shape);
        }

        static void DressSaltworks(Transform root, Func<string, Color, Material> finish)
        {
            var flats = finish("Crystalline salt basin", Tone("E6D9D6"));
            flats.mainTexture = SavedSaltCrust();
            flats.mainTextureScale = new Vector2(5.4f, 3.8f);
            EditorUtility.SetDirty(flats);
            var rock = SaltBands(finish);
            var concrete = finish("Quarry bridge pale limestone", Tone("C8AB96"));
            var silo = finish("Powder silo chalk coat", Tone("D9BAA3"));
            var redOxide = finish("Oxidized conveyor framing", Tone("A46B56"));
            var steel = finish("Quarry steel", Tone("6D5D58"));
            var salt = ScenicLamp(finish, "Raw salt piles", "E9DCDE", .13f);

            var basin = Group(root, "Salt crust and terraced open-pit geology");
            ScenicBox(basin, "Polygonal mineral crust", new Vector3(0, -2.48f, 0),
                new Vector3(54, .21f, 39), flats);
            for (int i = -3; i <= 3; i++)
            {
                float x = i * 5.3f;
                float loosen = Mathf.Sin(i * 1.4f);
                AddQuarryBank(basin, "Continuous rear quarry scarp", new Vector3(x, .35f + loosen * .24f, 8.94f + loosen * .36f),
                    new Vector3(5.42f, 4.36f + Mathf.Abs(loosen) * .37f, 5.38f), 0, rock);
                AddQuarryBank(basin, "Lower quarry working bench", new Vector3(x + .45f, -1.04f + loosen * .09f, 6.67f + loosen * .19f),
                    new Vector3(5.46f, 1.88f, 3.22f), 0, rock);
            }

            for (int side = -1; side <= 1; side += 2)
                for (int i = -2; i <= 2; i++)
                {
                    float wiggle = Mathf.Sin(i * 1.90f + side);
                    AddQuarryBank(basin, "Salt cut beside the bridge", new Vector3(side * (13.93f + wiggle * .18f),
                        -.80f + wiggle * .19f, i * 3.34f + .30f),
                        new Vector3(3.49f, 2.59f, 5.12f), side * 90, rock);
                    AddQuarryBank(basin, "Upper geological bench", new Vector3(side * (16.19f + wiggle * .23f),
                        .29f + wiggle * .25f, i * 3.41f + .48f),
                        new Vector3(3.55f, 4.53f, 3.8f), side * 90, rock);
                }

            var deck = Group(root, "Piers over the salt wash");
            for (int i = -2; i <= 2; i++)
            {
                float x = i * 4.41f;
                AddQuarryBank(deck, "Foreground sediment undercut", new Vector3(x, -1.20f, -4.29f),
                    new Vector3(4.59f, 2.16f, 2.94f), 0, rock);
                var pier = Box(deck, "Wide battered abutment", new Vector3(x, -.98f, -4.51f),
                    new Vector3(.85f, 2.04f, .76f), concrete);
                pier.localRotation = Quaternion.Euler(-7, 0, 0);
            }
            ClearSaltworkFrontPit(deck);

            var conveyors = Group(root, "Red oxide salt works");
            AddSaltConveyor(conveyors, -2.65f, 6.42f, 5.38f, 1.34f, redOxide, steel, silo, salt);
            AddSaltConveyor(conveyors, 4.69f, 7.05f, 5.49f, 1.54f, redOxide, steel, silo, salt);
            AddSaltTransferTower(conveyors, new Vector3(8.69f, 0, 5.74f), concrete, redOxide, steel);
            foreach (float x in new[] { -10.12f, -7.90f })
                AddSaltSilo(conveyors, x, 5.71f, silo, redOxide, steel);

            for (int i = 0; i < 7; i++)
                ScenicCrag(basin, new Vector3(11.85f + i * .27f, -1.85f, 6.43f + i * .35f),
                    new Vector3(.94f + i * .10f, .59f, 1.05f), salt, i * 17);
            ScenicCrag(basin, new Vector3(-2.68f, -.48f, 7.33f), new Vector3(3.74f, 1.71f, 3.37f), salt, 15);

            AddNativeQuarryRock(basin, "S_Outworld_rock_680", new Vector3(12.42f, -.31f, 1.24f),
                new Vector3(1.35f, .65f, 2.20f), 11);
            AddNativeQuarryRock(basin, "S_Outworld_rock_683", new Vector3(12.30f, -.61f, -2.24f),
                new Vector3(1.32f, .72f, 2.14f), -6);
            AddNativeQuarryRock(basin, "S_Outworld_rock_686", new Vector3(6.50f, -.11f, 6.96f),
                new Vector3(1.75f, .83f, 1.30f), -12);
            AddNativeQuarryRock(deck, "S_Outworld_rock_680", new Vector3(3.70f, -.48f, -5.65f),
                new Vector3(2.19f, .87f, 1.17f), 8);
        }

        static void ClearSaltworkFrontPit(Transform deck)
        {
            // The collapsed pit occupies world X [6, 8] beside the front edge at Z -4.
            // Keep the exterior sediment behind the pit wall so it cannot hide the rubble.
            foreach (Transform part in deck)
            {
                if (part.name != "Foreground sediment undercut")
                    continue;
                var center = part.localPosition;
                var scale = part.localScale;
                if (center.x + scale.x * .5f <= 6f || center.x - scale.x * .5f >= 8f)
                    continue;
                center.z = -4.845f;
                scale.z = 1.67f;
                part.localPosition = center;
                part.localScale = scale;
            }
        }

        static void AddNativeQuarryRock(Transform root, string partName, Vector3 top, Vector3 size, float yaw)
        {
            const string directory = "Assets/Art/Environment/Formation/Canyon";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>($"{directory}/{partName}.asset");
            var sandstone = AssetDatabase.LoadAssetAtPath<Material>($"{directory}/MT_AutochessSand.mat");
            if (mesh == null || sandstone == null)
                throw new InvalidOperationException($"Missing Canyon rock art: {partName}");

            var part = MeshPart(root, "Source sandstone beside quarry cut", top, mesh, sandstone);
            var bounds = mesh.bounds.size;
            part.localScale = new Vector3(size.x / bounds.x, size.y / bounds.y, size.z / bounds.z);
            part.localRotation = Quaternion.Euler(0, yaw, 0);
            part.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        static void AddSaltConveyor(Transform root, float x, float length, float z, float top,
            Material oxide, Material steel, Material edging, Material salt)
        {
            float left = x - length * .5f;
            float right = x + length * .5f;
            Box(root, "Salt-carrying rubber belt", new Vector3(x, top, z), new Vector3(length, .14f, .58f), steel);
            foreach (int side in new[] { -1, 1 })
            {
                float face = z + side * .36f;
                Box(root, "Oxidized truss upper guide", new Vector3(x, top + .045f, face),
                    new Vector3(length, .13f, .09f), edging);
                Box(root, "Oxidized truss lower guide", new Vector3(x, top - .32f, face),
                    new Vector3(length, .09f, .085f), oxide);
                for (int panel = 0; panel < 9; panel++)
                {
                    float x0 = Mathf.Lerp(left, right, panel / 9f);
                    float x1 = Mathf.Lerp(left, right, (panel + 1) / 9f);
                    ScenicBeam(root, "Diagonal laced truss member", new Vector3(x0, top - .30f, face),
                        new Vector3(x1, top + .01f, face), .043f, .067f, oxide);
                    if (side < 0)
                        ScenicCrag(root, new Vector3((x0 + x1) * .5f, top + .13f, z),
                            new Vector3(.58f, .19f + .06f * (panel % 3), .44f), salt, panel * 19);
                }
            }
            foreach (float support in new[] { left + .48f, x - .64f, right - .30f })
            {
                Box(root, "Belt support mast", new Vector3(support, (top - 1.41f) * .5f, z),
                    new Vector3(.17f, top + .82f, .29f), oxide);
                ScenicBeam(root, "Belt support knee brace", new Vector3(support, top - 1.10f, z),
                    new Vector3(support + .59f, top - .34f, z), .085f, .125f, oxide);
            }
            foreach (float drum in new[] { left, right })
            {
                Tube(root, "Conveyor take-up drum", new Vector3(drum, top - .12f, z - .43f),
                    new Vector3(drum, top - .12f, z + .43f), .23f, oxide);
                Tube(root, "Conveyor bearing boss", new Vector3(drum, top - .12f, z - .49f),
                    new Vector3(drum, top - .12f, z - .42f), .10f, edging);
            }
        }

        static void AddSaltSilo(Transform root, float x, float z, Material coat, Material oxide, Material steel)
        {
            Cylinder(root, "Tall limestone powder silo", new Vector3(x, .96f, z), new Vector3(1.89f, 2.92f, 1.89f), coat);
            Cylinder(root, "Silo raised lid", new Vector3(x, 2.45f, z), new Vector3(1.79f, .20f, 1.79f), coat);
            Cylinder(root, "Silo intake cap", new Vector3(x, 2.62f, z), new Vector3(.76f, .16f, .70f), steel);
            foreach (float y in new[] { -.15f, .61f, 1.75f, 2.31f })
                Cylinder(root, "Silo structural collar", new Vector3(x, y, z), new Vector3(1.96f, .075f, 1.96f), oxide);
            for (int i = 0; i < 8; i++)
            {
                float angle = i * Mathf.PI / 4;
                float rx = Mathf.Cos(angle);
                float rz = Mathf.Sin(angle);
                Cylinder(root, "Spaced silo ladder collar post", new Vector3(x + .89f * rx, 2.54f, z + .89f * rz),
                    new Vector3(.052f, .31f, .052f), oxide);
            }
            Vector3 nozzle = new(x - .65f, 1.07f, z - .82f);
            Tube(root, "Oxide powder discharge line", nozzle, nozzle + Vector3.up * 1.20f, .13f, oxide);
            Tube(root, "Horizontal discharge leg", nozzle, nozzle + Vector3.right * 1.60f, .13f, oxide);
            Tube(root, "Downpipe at the cellar", nozzle + Vector3.right * 1.60f,
                nozzle + Vector3.right * 1.60f - Vector3.up * 1.64f, .13f, oxide);
        }

        static void AddSaltTransferTower(Transform root, Vector3 point, Material concrete, Material oxide, Material steel)
        {
            Box(root, "Transfer tower concrete chute housing", point + Vector3.up * .94f,
                new Vector3(1.51f, 3.0f, 1.46f), concrete);
            Box(root, "Oxidized chute tower cap", point + Vector3.up * 2.49f,
                new Vector3(1.80f, .24f, 1.83f), oxide);
            Box(root, "Recessed access hatch", point + new Vector3(0, .47f, -.741f), new Vector3(.54f, .96f, .043f), steel);
            Box(root, "Chute tower inspection glazing", point + new Vector3(0, 1.76f, -.739f),
                new Vector3(.76f, .46f, .041f), steel);
            ScenicBeam(root, "Inclined tail conveyor", point + new Vector3(.52f, 1.19f, .11f),
                point + new Vector3(2.62f, -.18f, .99f), .20f, .69f, oxide);
        }

        static void BuildSaltworkPitTile(Transform tile, Vector2Int cell, Vector3 p, Func<string, Color, Material> finish)
        {
            // The cuts sit below the sunlit deck. Use their own shaded mineral colors
            // so the terraces still read as a recess under the shared directional light.
            Material[] rock =
            {
                finish("Pit shadow base", Tone("6D6378")),
                finish("Pit violet mineral seam", Tone("847585")),
                finish("Pit rose limestone", Tone("9D848D")),
                finish("Pit shaded gypsum", Tone("AD9499"))
            };
            float yaw = cell.y <= 1 ? 180 : 0;
            AddQuarryBank(tile, "Terraced wall inside the salt cut", p + new Vector3(.02f, .075f, 0),
                new Vector3(.92f, .36f, .91f), yaw, rock);
        }

        static void BuildInterchangePlatformTile(Transform tile, Vector2Int cell, Vector3 p, Func<string, Color, Material> finish)
        {
            if ((cell.x * 3 + cell.y) % 5 != 0) return;
            var well = finish("Viaduct inset grating well", Tone("585762"));
            var slat = finish("Viaduct inset grate crossbars", Tone("A6A4AD"));
            Box(tile, "Recessed vent grating", p + new Vector3(.09f, .007f, -.10f), new Vector3(.36f, .014f, .34f), well);
            for (int i = -2; i <= 2; i++)
                Box(tile, "Maintenance vent slat", p + new Vector3(.09f, .015f, -.10f + i * .062f),
                    new Vector3(.333f, .013f, .018f), slat);
        }

        static Material[] SaltBands(Func<string, Color, Material> finish) => new[]
        {
            ScenicLamp(finish, "Quarry rose base stratum", "A0828E", .032f),
            ScenicLamp(finish, "Quarry mauve salt seam", "B29AAA", .036f),
            ScenicLamp(finish, "Quarry peach limestone", "C5A18F", .028f),
            ScenicLamp(finish, "Quarry pale gypsum capping", "CDB3A9", .020f)
        };

        static void AddQuarryBank(Transform root, string name, Vector3 point, Vector3 size, float yaw, Material[] bands)
        {
            var part = MeshPart(root, name, point, SavedQuarryTerrace(), bands);
            part.localScale = size;
            part.localRotation = Quaternion.Euler(0, yaw, 0);
            part.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        static Mesh SavedQuarryTerrace()
        {
            const string path = PreviewArt + "/Salt quarry strata.asset";
            var saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (saved != null) return saved;

            float[] heights = { -.50f, -.21f, -.17f, .06f, .105f, .31f, .355f, .50f };
            float[] edges = { -.52f, -.51f, -.38f, -.365f, -.235f, -.218f, -.11f, -.084f };
            int[] finishes = { 0, 1, 1, 2, 2, 3, 2 };
            const int widthCuts = 6;
            var vertices = new List<Vector3>();
            var bands = new List<int>[] { new(), new(), new(), new() };
            Vector3 Rim(int level, int part)
            {
                float jog = part == 0 || part == widthCuts ? 0 : (MapPattern(part * 53 + 23) - .5f) * .12f;
                float lift = part == 0 || part == widthCuts ? 0 : (MapPattern(part * 11 + 17) - .5f) * .069f;
                return new Vector3((float)part / widthCuts - .5f, heights[level] + lift, edges[level] + jog);
            }

            for (int level = 0; level < heights.Length - 1; level++)
            {
                var strip = bands[finishes[level]];
                for (int part = 0; part < widthCuts; part++)
                    AddMapQuad(vertices, strip, Rim(level, part), Rim(level + 1, part),
                        Rim(level + 1, part + 1), Rim(level, part + 1));

                Vector3 lowerLeft = Rim(level, 0), upperLeft = Rim(level + 1, 0);
                Vector3 lowerRight = Rim(level, widthCuts), upperRight = Rim(level + 1, widthCuts);
                AddMapQuad(vertices, strip, ForceRear(lowerLeft), ForceRear(upperLeft), upperLeft, lowerLeft);
                AddMapQuad(vertices, strip, lowerRight, upperRight, ForceRear(upperRight), ForceRear(lowerRight));
            }
            for (int part = 0; part < widthCuts; part++)
            {
                Vector3 a = Rim(heights.Length - 1, part), b = Rim(heights.Length - 1, part + 1);
                AddMapQuad(vertices, bands[3], a, ForceRear(a), ForceRear(b), b);
            }

            var mesh = new Mesh { name = "Stratified salt and limestone bank", subMeshCount = bands.Length };
            mesh.SetVertices(vertices);
            for (int i = 0; i < bands.Length; i++) mesh.SetTriangles(bands[i], i);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        static Vector3 ForceRear(Vector3 point) => new(point.x, point.y, .5f);

        static void AddMapQuad(List<Vector3> verts, List<int> indices, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            int start = verts.Count;
            verts.Add(a);
            verts.Add(b);
            verts.Add(c);
            verts.Add(d);
            indices.Add(start);
            indices.Add(start + 1);
            indices.Add(start + 2);
            indices.Add(start);
            indices.Add(start + 2);
            indices.Add(start + 3);
        }

        static Texture2D SavedSaltCrust()
        {
            const string path = PreviewArt + "/Salt polygon crust.asset";
            var saved = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (saved != null) return saved;

            const int size = 256, cell = 32, regions = size / cell;
            var centers = new Vector2[regions, regions];
            for (int y = 0; y < regions; y++)
                for (int x = 0; x < regions; x++)
                {
                    int seed = x * 373 + y * 751;
                    centers[x, y] = new Vector2(MapPattern(seed + 7), MapPattern(seed + 21)) * .65f + Vector2.one * .17f;
                }

            var colors = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float first = 100, next = 100;
                    var point = new Vector2((float)x / cell, (float)y / cell);
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            int row = y / cell + dy, col = x / cell + dx;
                            var center = centers[(col + regions) % regions, (row + regions) % regions] + new Vector2(col, row);
                            float dist = (point - center).sqrMagnitude;
                            if (dist < first) { next = first; first = dist; }
                            else if (dist < next) next = dist;
                        }
                    float grain = Mathf.PerlinNoise(x * .71f + 4, y * .71f + 9);
                    float seam = Mathf.InverseLerp(.012f, .091f, Mathf.Sqrt(next) - Mathf.Sqrt(first));
                    float crest = 1f - Mathf.SmoothStep(0, 1, seam);
                    byte tone = (byte)Mathf.RoundToInt(166 + grain * 23 + crest * 57);
                    colors[y * size + x] = new Color32(tone, tone, tone, 255);
                }

            var texture = new Texture2D(size, size, TextureFormat.RGB24, true)
            {
                name = "Pale polygonal salt crust",
                filterMode = FilterMode.Trilinear,
                wrapMode = TextureWrapMode.Repeat,
                anisoLevel = 8
            };
            texture.SetPixels32(colors);
            texture.Apply(true);
            AssetDatabase.CreateAsset(texture, path);
            return texture;
        }

        static float MapPattern(int seed)
        {
            uint value = unchecked((uint)seed) * 747796405u + 2891336453u;
            value = ((value >> (int)((value >> 28) + 4)) ^ value) * 277803737u;
            return ((value >> 22) ^ value) / (float)uint.MaxValue;
        }
    }
}
