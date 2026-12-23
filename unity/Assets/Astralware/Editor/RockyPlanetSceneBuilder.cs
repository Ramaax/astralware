#nullable enable

using Astralware.Game.Net;
using Astralware.Game.Planets;
using Astralware.Game.Prototype;
using FishNet.Object;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Astralware.Game.Editor
{
    /// <summary>
    /// Crea los materiales y las escenas del planeta rocoso (etapa 2).
    /// Línea de comandos: -executeMethod Astralware.Game.Editor.RockyPlanetSceneBuilder.BuildAll
    /// </summary>
    public static class RockyPlanetSceneBuilder
    {
        /// <summary>Escena de un jugador, sin red.</summary>
        public const string SoloScenePath = "Assets/Astralware/Scenes/Etapa2_PlanetaRocoso.unity";

        /// <summary>Escena en red.</summary>
        public const string NetScenePath = "Assets/Astralware/Scenes/Etapa2_PlanetaRocoso_Red.unity";

        /// <summary>Carpeta de la build en red (fuera de Assets, ignorada por git).</summary>
        public const string BuildFolder = "Builds/Etapa2";

        private const string ArtFolder = "Assets/Astralware/Art/Planets";
        private const string GroundMaterialPath = ArtFolder + "/PlanetaRocoso.mat";
        private const string SkyMaterialPath = ArtFolder + "/Cielo.mat";

        /// <summary>Materiales, las dos escenas y la build de Windows en red.</summary>
        [MenuItem("Astralware/Etapa 2/Crear escenas y build en red")]
        public static void BuildAll()
        {
            BuildSoloScene();
            BuildNetScene();
            NetTestBuilder.BuildWindows(NetScenePath, BuildFolder);
        }

        /// <summary>Escena de un jugador.</summary>
        [MenuItem("Astralware/Etapa 2/Crear escena del planeta rocoso")]
        public static void BuildSoloScene()
        {
            // La escena primero: al crearla, Unity puede descargar los recursos que nadie usa todavía.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var settings = CreateSettings();
            RockyPlanetWorld.Build(settings);
<<<<<<< HEAD
            Save(scene, SoloScenePath, "2");
=======
            Save(scene, SoloScenePath);
>>>>>>> origin/main
        }

        /// <summary>Escena en red: el servidor simula el planeta en sus coordenadas locales, con el centro en el origen.</summary>
        [MenuItem("Astralware/Etapa 2/Crear escena del planeta rocoso en red")]
        public static void BuildNetScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
<<<<<<< HEAD
            PopulateNetScene();
            Save(scene, NetScenePath, "2");
        }

        /// <summary>Pone en la escena activa el planeta en red, con jugadores, reloj y cielo.</summary>
        internal static RockyPlanetBody PopulateNetScene()
        {
=======
>>>>>>> origin/main
            var settings = CreateSettings();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(NetTestBuilder.PlayerPrefabPath).GetComponent<NetworkObject>();

            var planet = RockyPlanetWorld.CreatePlanet(settings.Seed, settings.PlanetMaterial);
            var center = RockyPlanetWorld.FindSpawn(planet.Data, out _).Normalized.ToUnity();
            var network = NetTestBuilder.AddNetworking(prefab, NetTestBuilder.CreateSpawns(planet, center));
            network.AddComponent<NetworkPlanetClock>();
            RockyPlanetWorld.CreateSky(planet, settings.SkyMaterial);
            NetTestBuilder.AddOverviewCamera(planet.Radius);
            planet.gameObject.SetActive(true);
<<<<<<< HEAD
            return planet;
        }

        internal static RockyPlanetWorldSettings CreateSettings()
=======
            Save(scene, NetScenePath);
        }

        private static RockyPlanetWorldSettings CreateSettings()
>>>>>>> origin/main
        {
            NetTestBuilder.EnsureFolder("Assets/Astralware/Scenes");
            NetTestBuilder.EnsureFolder(ArtFolder);
            return new RockyPlanetWorldSettings { PlanetMaterial = GroundMaterial(), SkyMaterial = SkyMaterial() };
        }

        private static Material GroundMaterial()
        {
            var material = LoadOrCreate(GroundMaterialPath, "Universal Render Pipeline/Lit");

            // La paleta va dentro del archivo del material; se rehace para tomar los colores actuales.
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(GroundMaterialPath))
            {
                if (asset is Texture2D)
                {
                    Object.DestroyImmediate(asset, true);
                }
            }

            var palette = TerrainPalette.CreateTexture();
            AssetDatabase.AddObjectToAsset(palette, material);
            material.mainTexture = palette;
            material.color = Color.white;

            // Mate (GDD §22).
            material.SetFloat("_Smoothness", 0f);
            material.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssets();
            return material;
        }

        private static Material SkyMaterial() => LoadOrCreate(SkyMaterialPath, "Universal Render Pipeline/Unlit");

<<<<<<< HEAD
        internal static Material LoadOrCreate(string path, string shaderName)
=======
        private static Material LoadOrCreate(string path, string shaderName)
>>>>>>> origin/main
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
            {
                return material;
            }

            var shader = Shader.Find(shaderName);
            if (shader == null)
            {
                throw new System.InvalidOperationException($"No se encontró el shader '{shaderName}'.");
            }

            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

<<<<<<< HEAD
        internal static void Save(UnityEngine.SceneManagement.Scene scene, string path, string stage)
=======
        private static void Save(UnityEngine.SceneManagement.Scene scene, string path)
>>>>>>> origin/main
        {
            if (!EditorSceneManager.SaveScene(scene, path))
            {
                throw new System.InvalidOperationException($"No se pudo guardar la escena en {path}");
            }

            NetTestBuilder.AddToBuildSettings(path);
<<<<<<< HEAD
            Debug.Log($"[{stage}] Escena creada: {path}");
=======
            Debug.Log($"[2] Escena creada: {path}");
>>>>>>> origin/main
        }
    }
}
