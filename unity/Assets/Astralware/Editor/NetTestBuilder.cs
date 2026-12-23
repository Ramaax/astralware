#nullable enable

using System.IO;
using Astralware.Game.Net;
using Astralware.Game.Prototype;
using FishNet.Component.Observing;
using FishNet.Component.Spawning;
using FishNet.Managing.Observing;
using FishNet.Managing;
using FishNet.Managing.Transporting;
using FishNet.Object;
using FishNet.Transporting.Tugboat;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Astralware.Game.Editor
{
    /// <summary>
    /// Crea la escena, el prefab del jugador y la build de la prueba de red 1b.
    /// Línea de comandos: -executeMethod Astralware.Game.Editor.NetTestBuilder.BuildAll
    /// </summary>
    public static class NetTestBuilder
    {
        /// <summary>Escena de la prueba 1b.</summary>
        public const string ScenePath = "Assets/Astralware/Scenes/Prueba1b_Red.unity";

        /// <summary>Prefab del jugador en red.</summary>
        public const string PlayerPrefabPath = "Assets/Astralware/Prefabs/JugadorRed.prefab";

        /// <summary>Condición de área de interés.</summary>
        public const string AoiPath = "Assets/Astralware/Prefabs/AreaDeInteres.asset";

        /// <summary>Carpeta de la build (fuera de Assets, ignorada por git).</summary>
        public const string BuildFolder = "Builds/Prueba1b";

        /// <summary>Escena y prefab.</summary>
        [MenuItem("Astralware/Prueba técnica/Crear escena 1b (red con FishNet)")]
        public static void BuildScene()
        {
            EnsureFolder("Assets/Astralware/Scenes");
            EnsureFolder("Assets/Astralware/Prefabs");
            var prefab = BuildPlayerPrefab();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var settings = new SphereTestSettings();

            // El planeta va en el origen de la escena: el servidor simula cada planeta en sus coordenadas locales.
            var planet = SphereTestWorld.CreatePlanet(settings);
            SphereTestWorld.CreateMarkers(planet.transform, settings);
            AddNetworking(prefab, CreateSpawns(planet, Vector3.up));
            AddOverviewCamera(planet.Radius);

            var lightGo = new GameObject("Sol");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new System.InvalidOperationException($"No se pudo guardar la escena en {ScenePath}");
            }

            AddToBuildSettings(ScenePath);
            Debug.Log($"[1b] Escena creada: {ScenePath}");
        }

        /// <summary>Añade a la escena activa el NetworkManager con el transporte, las apariciones y el área de interés.</summary>
        internal static GameObject AddNetworking(NetworkObject prefab, Transform[] spawns)
        {
            var networkGo = new GameObject("NetworkManager");
            networkGo.AddComponent<NetworkManager>();
            var transportManager = networkGo.AddComponent<TransportManager>();
            var tugboat = networkGo.AddComponent<Tugboat>();
            transportManager.Transport = tugboat;
            var spawner = networkGo.AddComponent<PlayerSpawner>();
            spawner.SetPlayerPrefab(prefab);
            spawner.Spawns = spawns;
            networkGo.AddComponent<NetMetrics>();
            var session = networkGo.AddComponent<NetSession>();

            // Área de interés (1d): cada cliente recibe solo los jugadores a menos de esta distancia. Ajustable con -aoi.
            var aoi = AssetDatabase.LoadAssetAtPath<DistanceCondition>(AoiPath);
            if (aoi == null)
            {
                aoi = ScriptableObject.CreateInstance<DistanceCondition>();
                aoi.SetMaximumDistance(200f);
                AssetDatabase.CreateAsset(aoi, AoiPath);
            }

            var observers = networkGo.AddComponent<ObserverManager>();
            var observersSo = new SerializedObject(observers);
            var conditions = observersSo.FindProperty("_defaultConditions");
            conditions.arraySize = 1;
            conditions.GetArrayElementAtIndex(0).objectReferenceValue = aoi;
            observersSo.ApplyModifiedPropertiesWithoutUndo();
            session.Configure(prefab, aoi);
            return networkGo;
        }

        /// <summary>Cámara que ve el planeta entero hasta que aparece el jugador local.</summary>
        internal static void AddOverviewCamera(float planetRadius)
        {
            var cameraGo = new GameObject("Cámara general");
            var camera = cameraGo.AddComponent<Camera>();
            camera.farClipPlane = 20000f;
            cameraGo.transform.position = new Vector3(0f, planetRadius * 0.8f, -planetRadius * 2.2f);
            cameraGo.transform.LookAt(Vector3.zero);
        }

        /// <summary>
        /// Build de Windows de desarrollo (necesaria para simular latencia). Crea la escena solo si no existe:
        /// regenerarla en cada build cambia sus identificadores internos y ensucia el historial de git.
        /// </summary>
        [MenuItem("Astralware/Prueba técnica/Build de Windows 1b")]
        public static void BuildAll()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null)
            {
                BuildScene();
            }

            BuildWindows(ScenePath, BuildFolder);
        }

        /// <summary>Build de desarrollo de Windows con una sola escena.</summary>
        internal static void BuildWindows(string scenePath, string folder)
        {
            Directory.CreateDirectory(folder);
            var options = new BuildPlayerOptions
            {
                scenes = new[] { scenePath },
                locationPathName = Path.Combine(folder, "Astralware.exe"),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.Development,
            };
            var report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            {
                throw new System.InvalidOperationException($"La build falló: {report.summary.result}, {report.summary.totalErrors} errores");
            }

            Debug.Log($"[1b] Build lista en {options.locationPathName} ({report.summary.totalSize / (1024 * 1024)} MB)");
        }

        private static NetworkObject BuildPlayerPrefab()
        {
            var root = new GameObject("JugadorRed");
            root.AddComponent<CapsuleCollider>();
            var networkObject = root.AddComponent<NetworkObject>();
            var player = root.AddComponent<NetworkedPlayer>();

            // Gráfico: lo suaviza FishNet entre ticks. Dentro va el traje, que pone SuitBuilder.
            var visual = new GameObject("Gráfico").transform;
            visual.SetParent(root.transform, false);
            var objectSo = new SerializedObject(networkObject);
            objectSo.FindProperty("_enablePrediction").boolValue = true;
            objectSo.FindProperty("_predictionType").enumValueIndex = 0; // Other: no usa Rigidbody.
            objectSo.FindProperty("_graphicalObject").objectReferenceValue = visual;
            // 1d-bis: la entrada y el estado completo solo van al dueño; los demás reciben instantáneas compactas.
            objectSo.FindProperty("_enableStateForwarding").boolValue = false;
            objectSo.ApplyModifiedPropertiesWithoutUndo();

            var playerSo = new SerializedObject(player);
            playerSo.FindProperty("visual").objectReferenceValue = visual;
            playerSo.ApplyModifiedPropertiesWithoutUndo();

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
            Object.DestroyImmediate(root);
            SuitBuilder.ApplyToPlayerPrefab();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            return prefab.GetComponent<NetworkObject>();
        }

        /// <summary>Cuatro puntos de aparición alrededor de una dirección del planeta.</summary>
        internal static Transform[] CreateSpawns(Planet planet, Vector3 center)
        {
            var parent = new GameObject("Puntos de aparición").transform;
            var toCenter = Quaternion.FromToRotation(Vector3.up, center);
            var spawns = new Transform[4];
            for (var i = 0; i < spawns.Length; i++)
            {
                // Separados unos metros, casi a ras del suelo para no caer al aparecer.
                var angle = i * Mathf.PI * 0.5f;
                var direction = toCenter * new Vector3(Mathf.Cos(angle) * 0.008f, 1f, Mathf.Sin(angle) * 0.008f).normalized;
                var spawn = new GameObject($"Aparición {i + 1}").transform;
                spawn.SetParent(parent, false);
                spawn.position = direction * (planet.SurfaceRadiusAt(direction) + 0.05f);
                spawn.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(Vector3.forward, direction), direction);
                spawns[i] = spawn;
            }

            return spawns;
        }

        internal static void AddToBuildSettings(string path)
        {
            var scenes = EditorBuildSettings.scenes;
            foreach (var s in scenes)
            {
                if (s.path == path)
                {
                    return;
                }
            }

            ArrayUtility.Add(ref scenes, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes;
        }

        internal static void EnsureFolder(string path)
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
