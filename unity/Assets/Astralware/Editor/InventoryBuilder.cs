#nullable enable

using System;
using System.IO;
using System.Linq;
using Astralware.Game.Inventory;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace Astralware.Game.Editor
{
    /// <summary>
    /// Prepara las imágenes, el panel y los estilos del inventario y crea la escena de la etapa 6.
    /// Línea de comandos: -executeMethod Astralware.Game.Editor.InventoryBuilder.BuildAll
    /// </summary>
    public static class InventoryBuilder
    {
        /// <summary>Imágenes y estilos listos para usar.</summary>
        public const string ArtPath = Folder + "/InventoryArt.asset";

        /// <summary>Escena de un jugador, sin red.</summary>
        public const string SoloScenePath = "Assets/Astralware/Scenes/Etapa6_Inventario.unity";

        private const string Folder = "Assets/Astralware/Art/Inventory";
        private const string PanelPath = Folder + "/InventoryPanel.asset";

        /// <summary>Imágenes, panel y escena.</summary>
        [MenuItem("Astralware/Etapa 6/Actualizar inventario y crear escena")]
        public static void BuildAll()
        {
            BuildArt();
            BuildSoloScene();
        }

        /// <summary>Importa las imágenes y rehace el panel, sin tocar la escena.</summary>
        [MenuItem("Astralware/Etapa 6/Actualizar inventario")]
        public static void BuildArt()
        {
            AssetDatabase.Refresh();
            var images = Directory.GetFiles(Folder + "/Items", "*.png").Select(p => p.Replace('\\', '/')).OrderBy(p => p, StringComparer.Ordinal);
            var items = images.Select(ImportImage).ToArray();
            var art = LoadOrCreate<InventoryArt>(ArtPath);
            art.Configure(BuildPanel(), Load<StyleSheet>(Folder + "/Inventory.uss"), ImportImage(Folder + "/Suit.png"),
                ImportImage(Folder + "/MineralShadow.png"), ImportImage(Folder + "/BackpackShadow.png"), items);
            EditorUtility.SetDirty(art);
            AssetDatabase.SaveAssets();
            Debug.Log($"[6] Inventario listo: {ArtPath}");
        }

        /// <summary>Escena de un jugador.</summary>
        [MenuItem("Astralware/Etapa 6/Crear escena")]
        public static void BuildSoloScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            InventoryTestWorld.Build(RockyPlanetSceneBuilder.CreateSettings(), SurvivalSceneBuilder.RampMaterial(),
                Load<GameObject>(ShipBuilder.PrefabPath), Load<GameObject>(BaseBuilder.PrefabPath), Load<InventoryArt>(ArtPath));
            RockyPlanetSceneBuilder.Save(scene, SoloScenePath, "6");
        }

        private static PanelSettings BuildPanel()
        {
            var panel = LoadOrCreate<PanelSettings>(PanelPath);
            panel.themeStyleSheet = Load<ThemeStyleSheet>(Folder + "/InventoryTheme.tss");

            // La maqueta mide 1920×1080: en cualquier otra pantalla se ve entera, con aire en el lado que sobra.
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panel.referenceResolution = new Vector2Int(1920, 1080);
            panel.screenMatchMode = PanelScreenMatchMode.Expand;
            EditorUtility.SetDirty(panel);
            return panel;
        }

        private static Texture2D ImportImage(string path)
        {
            if (AssetImporter.GetAtPath(path) is not TextureImporter importer)
            {
                throw new InvalidOperationException($"No está la imagen {path}. Si el archivo existe, falta bajarlo con Git LFS.");
            }

            importer.textureType = TextureImporterType.GUI;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
            return Load<Texture2D>(path);
        }

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, path);
            }

            return asset;
        }

        private static T Load<T>(string path) where T : UnityEngine.Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            return asset != null ? asset : throw new InvalidOperationException($"Falta {path}.");
        }
    }
}
