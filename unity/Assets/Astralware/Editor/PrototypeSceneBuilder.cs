#nullable enable

using Astralware.Game.Prototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Astralware.Game.Editor
{
    /// <summary>
    /// Crea las escenas de la prueba técnica desde código, para que sean reproducibles y revisables.
    /// Uso en línea de comandos: -executeMethod Astralware.Game.Editor.PrototypeSceneBuilder.BuildSphereTest
    /// </summary>
    public static class PrototypeSceneBuilder
    {
        /// <summary>Ruta de la escena de la prueba 1a.</summary>
        public const string SphereTestScenePath = "Assets/Astralware/Scenes/Prueba1a_Esfera.unity";

        /// <summary>Crea (o recrea) la escena de la prueba 1a y la añade a la lista de build.</summary>
        [MenuItem("Astralware/Prueba técnica/Crear escena 1a (esfera)")]
        public static void BuildSphereTest()
        {
            EnsureFolder("Assets/Astralware/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SphereTestWorld.Build(new SphereTestSettings());
            if (!EditorSceneManager.SaveScene(scene, SphereTestScenePath))
            {
                throw new System.InvalidOperationException($"No se pudo guardar la escena en {SphereTestScenePath}");
            }

            var scenes = EditorBuildSettings.scenes;
            foreach (var s in scenes)
            {
                if (s.path == SphereTestScenePath)
                {
                    Debug.Log($"Escena creada: {SphereTestScenePath}");
                    return;
                }
            }

            ArrayUtility.Add(ref scenes, new EditorBuildSettingsScene(SphereTestScenePath, true));
            EditorBuildSettings.scenes = scenes;
            Debug.Log($"Escena creada y añadida a la build: {SphereTestScenePath}");
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            var slash = path.LastIndexOf('/');
            var parent = path.Substring(0, slash);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(slash + 1));
        }
    }
}
