using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace YesterdayConvoy.Editor
{
    public static partial class FormationPreviewMapTools
    {
        const string FormationArt = "Assets/Art/Environment/Formation";
        static Dictionary<string, FormationNativeAssetTools.NativePart> industrialParts;

        readonly struct NativeSurface
        {
            readonly Mesh mesh;
            readonly Material[] materials;

            public NativeSurface(Mesh mesh, params Material[] materials)
            {
                if (mesh == null || mesh.subMeshCount != materials.Length || materials.Any(material => material == null))
                    throw new ArgumentException("Original mesh is missing its matching surface materials: " + mesh);
                this.mesh = mesh;
                this.materials = materials;
            }

            public Transform Place(Transform parent, string name, Vector3 top, Vector3 size, float yaw = 0)
            {
                var part = MeshPart(parent, name, top, mesh, materials);
                Bounds bounds = mesh.bounds;
                var scale = new Vector3(size.x / bounds.size.x,
                    bounds.size.y > .001f ? size.y / bounds.size.y : 1f, size.z / bounds.size.z);
                var anchor = new Vector3(bounds.center.x, bounds.max.y, bounds.center.z);
                var rotation = Quaternion.Euler(0, yaw, 0);
                part.localScale = scale;
                part.SetPositionAndRotation(top - rotation * Vector3.Scale(anchor, scale), rotation);
                return part;
            }
        }

        static (NativeSurface[] Floor, NativeSurface[] Raised) SourcePaving(string map)
        {
            switch (map)
            {
                case "ElevatedInterchange":
                    return (IndustrialTiles("S_export_cube177", "S_export_cube199", "S_export_cube200", "S_export_cube201"),
                        IndustrialTiles("S_export_cube232"));
                case "Saltworks":
                    return (VariantSurfaces("SyracuseStreet", "MT_Syracuse_metro_city-paving",
                            "S_playground_Low_387", "S_playground_Low_Hide02_383"),
                        VariantSurfaces("SyracuseStreet", "MT_Syracuse_metro_city-paving", "S_playground_high_Hide01_250"));
                case "BasaltHeatExchange":
                    return (IndustrialTiles("S_Ground_tiles_Qcity_0242", "S_Ground_tiles_Qcity_0275",
                        "S_Ground_tiles_Qcity_0114", "S_Ground_tiles_Qcity_0233"), IndustrialTiles("S_Outworld_prop_0721"));
                case "StormSubstation":
                    return (VariantSurfaces("SyracuseStreet", "MT_Syracuse_metro_city-asphalt", "S_playground_Low_387_asphalt"),
                        IndustrialTiles("S_export_cube232"));
                case "SubterraneanArchive":
                    return (LoadSurfaces(FormationArt + "/Canyon", FormationArt + "/Canyon/MT_AutochessSand.mat",
                            "S_Ground_hide01_1479", "S_Ground_hide01_850", "S_Ground_hide01_853"),
                        VariantSurfaces("GildedHall", "MT_church_tower_gallery", "S_playground_highgorund_216", "S_playground_highgorund_128"));
                case "NightFreight":
                    return (VariantSurfaces("SyracuseStreet", "MT_Syracuse_metro_city-paving",
                            "S_playground_Low_387", "S_playground_Low_Hide02_383"),
                        LoadingDeck(map));
                default: throw new ArgumentOutOfRangeException(nameof(map), map, null);
            }
        }

        static NativeSurface[] LoadingDeck(string map)
        {
            const string street = FormationArt + "/Variants/SyracuseStreet";
            var source = RequiredAsset<Material>(street + "/Materials/MT_Syracuse_metro.mat");
            string path = PreviewArt + "/" + map + "/Oxblood loading paint.mat";
            var painted = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (painted == null)
            {
                painted = new Material(source) { name = "Oxblood loading paint" };
                AssetDatabase.CreateAsset(painted, path);
            }
            painted.CopyPropertiesFromMaterial(source);
            painted.SetColor("_Tint", Tone(0x743636));
            painted.SetFloat("_TintMix", .58f);
            EditorUtility.SetDirty(painted);
            return new[] { new NativeSurface(RequiredAsset<Mesh>(street + "/Meshes/S_playground_Low_387.asset"), painted) };
        }

        static NativeSurface[] VariantSurfaces(string family, string material, params string[] meshes)
        {
            string folder = FormationArt + "/Variants/" + family;
            return LoadSurfaces(folder + "/Meshes", folder + "/Materials/" + material + ".mat", meshes);
        }

        static NativeSurface[] LoadSurfaces(string meshFolder, string materialPath, params string[] names)
        {
            var material = RequiredAsset<Material>(materialPath);
            return names.Select(name =>
                new NativeSurface(RequiredAsset<Mesh>(meshFolder + "/" + name + ".asset"), material)).ToArray();
        }

        static NativeSurface[] IndustrialTiles(params string[] names) => names.Select(IndustrialSurface).ToArray();

        static NativeSurface IndustrialSurface(string name)
        {
            industrialParts ??= JsonUtility.FromJson<FormationNativeAssetTools.NativeCatalog>(
                RequiredAsset<TextAsset>(FormationNativeAssetTools.ManifestPath).text).parts.ToDictionary(part => part.name);
            var source = industrialParts[name];
            var mesh = RequiredAsset<Mesh>(FormationNativeAssetTools.ArtPath + "/Meshes/" + source.AssetName + ".asset");
            var materials = source.submeshes.Select(slot =>
                RequiredAsset<Material>(FormationBoardMaterialTools.ArtPath + "/Materials/" + slot.material + ".mat")).ToArray();
            return new NativeSurface(mesh, materials);
        }

        static Transform NativeIndustrialProp(Transform parent, string partName, Vector3 top, Vector3 size, float yaw = 0)
            => IndustrialSurface(partName).Place(parent, partName + " / native LS-5", top, size, yaw);

        static T RequiredAsset<T>(string path) where T : UnityEngine.Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            return asset != null ? asset : throw new InvalidOperationException("Missing approved original art: " + path);
        }

        static void ValidateOriginalGates(Transform gates)
        {
            if (gates.childCount != FormationBattleModel.Height * 2)
                throw new InvalidOperationException("Expected both complete original gate bands.");
            foreach (Transform gate in gates)
            {
                var layers = gate.GetComponentsInChildren<MeshRenderer>(true);
                if (layers.Length != 4 || layers.Any(renderer => !renderer.enabled || !renderer.gameObject.activeSelf))
                    throw new InvalidOperationException("Original gate body or glow is missing on " + gate.name);
            }
        }
    }
}
