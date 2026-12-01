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
