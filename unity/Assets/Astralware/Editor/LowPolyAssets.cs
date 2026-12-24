#nullable enable

using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Astralware.Game.Editor
{
    /// <summary>
    /// Importación y materiales comunes de los modelos low-poly que generan los scripts de art/: un FBX y tres paletas (color,
    /// metálico y emisión) con el mismo prefijo.
    /// </summary>
    internal static class LowPolyAssets
    {
        private const string LitShader = "Universal Render Pipeline/Lit";
        private const string UnlitShader = "Universal Render Pipeline/Unlit";

        public static void ImportModel(string path)
        {
            if (AssetImporter.GetAtPath(path) is not ModelImporter importer)
            {
                throw new InvalidOperationException($"No está el modelo {path}. Si el archivo existe, falta bajarlo con Git LFS.");
            }

            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.animationType = ModelImporterAnimationType.None;
            importer.importAnimation = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importBlendShapes = false;
            importer.preserveHierarchy = true;
            importer.SaveAndReimport();
        }

        public static void ImportPalettes(string folder, string prefix)
        {
            ImportPalette($"{folder}/{prefix}_Color.png", true);
            ImportPalette($"{folder}/{prefix}_Metallic.png", false);
            ImportPalette($"{folder}/{prefix}_Emission.png", true);
        }

        public static Material BodyMaterial(string folder, string prefix)
        {
            var material = Load(folder, prefix, LitShader);
            material.SetTexture("_BaseMap", Palette(folder, prefix + "_Color"));
            material.SetColor("_BaseColor", Color.white);
            material.SetTexture("_MetallicGlossMap", Palette(folder, prefix + "_Metallic"));
            material.SetFloat("_Smoothness", 1f);
            material.EnableKeyword("_METALLICSPECGLOSSMAP");
            material.SetTexture("_EmissionMap", Palette(folder, prefix + "_Emission"));
            material.SetColor("_EmissionColor", Color.white);
            material.EnableKeyword("_EMISSION");

            // Con None, URP apaga la emisión al cargar el material.
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeDirectEmission;
            EditorUtility.SetDirty(material);
            return material;
        }

        // El modelo solo tiene caras hacia afuera: desde adentro el vidrio no se ve y no oscurece la vista.
        public static Material GlassMaterial(string folder, string name)
        {
            var material = Load(folder, name, LitShader);
            material.SetColor("_BaseColor", new Color(0.04f, 0.04f, 0.09f, 0.86f));
            material.SetFloat("_Smoothness", 0.92f);
            material.SetFloat("_Metallic", 0.1f);
            MakeTransparent(material, false);
            return material;
        }

        public static Material GlowMaterial(string folder, string name, Color color, bool additive)
        {
            var material = Load(folder, name, UnlitShader);
            material.SetColor("_BaseColor", color);
            if (additive)
            {
                MakeTransparent(material, true);
                material.SetFloat("_Cull", (float)CullMode.Off);
            }

            EditorUtility.SetDirty(material);
            return material;
        }

        public static Transform Find(GameObject model, string name)
        {
            foreach (var t in model.GetComponentsInChildren<Transform>())
            {
                if (t.name == name)
                {
                    return t;
                }
            }

            throw new InvalidOperationException($"Falta la pieza {name} en el modelo {model.name}");
        }

        private static void ImportPalette(string path, bool sRgb)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.sRGBTexture = sRgb;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Point;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        private static void MakeTransparent(Material material, bool additive)
        {
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", additive ? 2f : 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            material.SetFloat("_ZWrite", 0f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(material);
        }

        private static Material Load(string folder, string name, string shader) => RockyPlanetSceneBuilder.LoadOrCreate($"{folder}/{name}.mat", shader);

        private static Texture2D Palette(string folder, string name) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{folder}/{name}.png");
    }
}
