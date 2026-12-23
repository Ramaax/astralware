#nullable enable

using Astralware.Game.Survival;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Astralware.Game.Editor
{
    /// <summary>
    /// Crea las escenas de la etapa 3 (personaje y minería manual).
    /// Línea de comandos: -executeMethod Astralware.Game.Editor.SurvivalSceneBuilder.BuildAll
    /// </summary>
    public static class SurvivalSceneBuilder
    {
        /// <summary>Escena de un jugador, sin red.</summary>
        public const string SoloScenePath = "Assets/Astralware/Scenes/Etapa3_Mineria.unity";

        /// <summary>Escena en red.</summary>
        public const string NetScenePath = "Assets/Astralware/Scenes/Etapa3_Mineria_Red.unity";

        /// <summary>Carpeta de la build en red (fuera de Assets, ignorada por git).</summary>
        public const string BuildFolder = "Builds/Etapa3";

        private const string RampMaterialPath = "Assets/Astralware/Art/Planets/RampaPrueba.mat";

        /// <summary>Las dos escenas y la build de Windows en red.</summary>
        [MenuItem("Astralware/Etapa 3/Crear escenas y build en red")]
        public static void BuildAll()
        {
            BuildScenes();
            BuildWindows();
        }

        /// <summary>Las dos escenas.</summary>
        [MenuItem("Astralware/Etapa 3/Crear escenas")]
        public static void BuildScenes()
        {
            BuildSoloScene();
            BuildNetScene();
        }

        /// <summary>Build de Windows en red con la escena que ya existe.</summary>
        [MenuItem("Astralware/Etapa 3/Build en red")]
        public static void BuildWindows() => NetTestBuilder.BuildWindows(NetScenePath, BuildFolder);

        private static void BuildSoloScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SurvivalTestWorld.Build(RockyPlanetSceneBuilder.CreateSettings(), RampMaterial());
            RockyPlanetSceneBuilder.Save(scene, SoloScenePath, "3");
        }

        private static void BuildNetScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SurvivalTestWorld.CreateRules();
            SurvivalTestWorld.CreateRamp(RockyPlanetSceneBuilder.PopulateNetScene(), RampMaterial());
            RockyPlanetSceneBuilder.Save(scene, NetScenePath, "3");
        }

        internal static Material RampMaterial()
        {
            var material = RockyPlanetSceneBuilder.LoadOrCreate(RampMaterialPath, "Universal Render Pipeline/Lit");
            material.color = new Color(0.55f, 0.56f, 0.6f);
            material.SetFloat("_Smoothness", 0f);
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssets();
            return material;
        }
    }
}
