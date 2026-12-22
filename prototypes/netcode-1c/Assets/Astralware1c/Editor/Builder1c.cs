#nullable enable

using System.IO;
using Unity.Netcode;
using Unity.Netcode.Hybrid;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Astralware.Netcode1c.Editor
{
    /// <summary>
    /// Crea la configuración de Unity Netcode, el prefab del jugador, la escena y la build de la prueba 1c.
    /// Línea de comandos: -executeMethod Astralware.Netcode1c.Editor.Builder1c.BuildAll
    /// </summary>
    public static class Builder1c
    {
        private const string Root = "Assets/Astralware1c";
        private const string ScenePath = Root + "/Prueba1c_Red.unity";
        private const string PrefabPath = Root + "/JugadorGhost.prefab";
        private const string ConfigPath = Root + "/NetcodeConfig.asset";
        private const float PlanetRadius = 500f;

        /// <summary>Configuración, prefab y escena (solo si no existen) y build de desarrollo de Windows.</summary>
        [MenuItem("Astralware/Prueba 1c/Crear todo y build de Windows")]
        public static void BuildAll()
        {
            ConfigureProject();
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null)
            {
                BuildScene();
            }

            Directory.CreateDirectory("Builds/Prueba1c");
            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = "Builds/Prueba1c/Astralware1c.exe",
                target = BuildTarget.StandaloneWindows64,
                // Desarrollo: la red simulada de Unity Netcode solo existe en builds de desarrollo.
                options = BuildOptions.Development,
                // La red simulada de Unity Netcode solo se compila con NETCODE_DEBUG.
                extraScriptingDefines = new[] { "NETCODE_DEBUG" },
            };
            var report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            {
                throw new System.InvalidOperationException($"La build falló: {report.summary.result}, {report.summary.totalErrors} errores");
            }

            Debug.Log($"[1c] Build lista en {options.locationPathName}");
        }

        /// <summary>Ajustes del proyecto y configuración de Unity Netcode.</summary>
        [MenuItem("Astralware/Prueba 1c/Configurar proyecto")]
        public static void ConfigureProject()
        {
            PlayerSettings.productName = "Astralware 1c";
            // Sin esto Unity Netcode pierde la conexión cuando la ventana no tiene el foco.
            PlayerSettings.runInBackground = true;
            var projectSettings = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (projectSettings.Length > 0)
            {
                var so = new SerializedObject(projectSettings[0]);
                var input = so.FindProperty("activeInputHandler");
                if (input != null)
                {
                    input.intValue = 1; // Input System
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            // Una sola configuración global: la que crea el paquete al importarse (Assets/NetcodeConfig.asset), o una propia
            // si no existe. Dos configuraciones en la build no están soportadas.
            var settings = NetcodeClientAndServerSettings.instance;
            var config = settings.GlobalNetcodeConfig;
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<NetcodeConfig>();
                config.Reset();
                AssetDatabase.CreateAsset(config, ConfigPath);
                settings.GlobalNetcodeConfig = config;
                SaveSettings(settings);
            }

            var configPath = AssetDatabase.GetAssetPath(config);
            if (configPath != ConfigPath && AssetDatabase.LoadAssetAtPath<NetcodeConfig>(ConfigPath) != null)
            {
                AssetDatabase.DeleteAsset(ConfigPath);
            }

            // Arranque manual (Netcode.Listen / Connect) y 30 ticks por segundo, como FishNet en 1b.
            config.EnableClientServerBootstrap = NetcodeConfig.AutomaticBootstrapSetting.DisableAutomaticBootstrap;
            var tickRate = config.ClientServerTickRate;
            tickRate.SimulationTickRate = 30;
            tickRate.NetworkTickRate = 30;
            config.ClientServerTickRate = tickRate;
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();

            // Versiones anteriores de este constructor añadían su configuración a los recursos precargados: se limpia.
            var preloaded = new System.Collections.Generic.List<Object>(PlayerSettings.GetPreloadedAssets());
            if (preloaded.RemoveAll(o => o == null || (o is NetcodeConfig && o != config)) > 0)
            {
                PlayerSettings.SetPreloadedAssets(preloaded.ToArray());
            }

            Debug.Log($"[1c] Configuración global de Unity Netcode: {AssetDatabase.GetAssetPath(config)}, 30 ticks, arranque manual");
        }

        private static void SaveSettings(NetcodeClientAndServerSettings settings)
        {
            // Save es interno en el paquete; sin guardar, la asignación se pierde al cerrar el editor.
            var save = typeof(NetcodeClientAndServerSettings).GetMethod("Save",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic, null, System.Type.EmptyTypes, null);
            save?.Invoke(settings, null);
        }

        /// <summary>Prefab del jugador y escena.</summary>
        [MenuItem("Astralware/Prueba 1c/Crear escena")]
        public static void BuildScene()
        {
            var prefab = BuildPlayerPrefab();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var planetGo = new GameObject("Planeta de prueba");
            planetGo.AddComponent<MeshFilter>();
            planetGo.AddComponent<MeshRenderer>().sharedMaterial = DefaultMaterial();
            planetGo.AddComponent<MeshCollider>();
            planetGo.AddComponent<PlanetBody>().Configure(PlanetRadius, 9.81f, 6);
            CreateMarkers(planetGo.transform);

            var sessionGo = new GameObject("Sesión");
            sessionGo.AddComponent<Metrics1c>();
            var session = sessionGo.AddComponent<Session1c>();
            session.Configure(prefab, CreateSpawns());

            var cameraGo = new GameObject("Cámara general");
            var camera = cameraGo.AddComponent<Camera>();
            camera.farClipPlane = 20000f;
            cameraGo.transform.position = new Vector3(0f, PlanetRadius * 0.8f, -PlanetRadius * 2.2f);
            cameraGo.transform.LookAt(Vector3.zero);

            var lightGo = new GameObject("Sol");
            lightGo.AddComponent<Light>().type = LightType.Directional;
            lightGo.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new System.InvalidOperationException($"No se pudo guardar la escena en {ScenePath}");
            }

            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Debug.Log($"[1c] Escena creada: {ScenePath}");
        }

        private static GameObject BuildPlayerPrefab()
        {
            var root = new GameObject("JugadorGhost");
            root.AddComponent<CapsuleCollider>();
            var ghost = root.AddComponent<GhostObject>();
            ghost.HasOwner = true;
            // Predicho solo en el cliente dueño; los demás lo ven interpolado (igual que en 1b).
            ghost.DefaultGhostMode = GhostMode.OwnerPredicted;
            ghost.SupportedGhostModes = GhostModeMask.All;
            root.AddComponent<GhostPlayer>();

            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Cuerpo";
            Object.DestroyImmediate(body.GetComponent<Collider>());
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            body.transform.localScale = new Vector3(0.7f, 0.9f, 0.7f);
            var nose = GameObject.CreatePrimitive(PrimitiveType.Cube);
            nose.name = "Frente";
            Object.DestroyImmediate(nose.GetComponent<Collider>());
            nose.transform.SetParent(body.transform, false);
            nose.transform.localPosition = new Vector3(0f, 0.6f, 0.45f);
            nose.transform.localScale = new Vector3(0.4f, 0.15f, 0.3f);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            return prefab;
        }

        private static Transform[] CreateSpawns()
        {
            var parent = new GameObject("Puntos de aparición").transform;
            var spawns = new Transform[4];
            for (var i = 0; i < spawns.Length; i++)
            {
                var angle = i * Mathf.PI * 0.5f;
                var direction = new Vector3(Mathf.Cos(angle) * 0.008f, 1f, Mathf.Sin(angle) * 0.008f).normalized;
                var spawn = new GameObject($"Aparición {i + 1}").transform;
                spawn.SetParent(parent, false);
                spawn.position = direction * (PlanetRadius + 0.05f);
                spawn.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(Vector3.forward, direction), direction);
                spawns[i] = spawn;
            }

            return spawns;
        }

        private static Material DefaultMaterial()
        {
            var temp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var material = temp.GetComponent<MeshRenderer>().sharedMaterial;
            Object.DestroyImmediate(temp);
            return material;
        }

        private static void CreateMarkers(Transform planet)
        {
            // Mismos marcadores que 1a y 1b (misma semilla).
            var random = new System.Random(1);
            var parent = new GameObject("Marcadores").transform;
            parent.SetParent(planet, false);
            for (var i = 0; i < 150; i++)
            {
                var dir = new Vector3(
                    (float)(random.NextDouble() * 2 - 1),
                    (float)(random.NextDouble() * 2 - 1),
                    (float)(random.NextDouble() * 2 - 1)).normalized;
                if (dir == Vector3.zero)
                {
                    continue;
                }

                var marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
                marker.name = $"Marcador {i}";
                var height = 1f + (float)random.NextDouble() * 6f;
                marker.transform.localScale = new Vector3(1f, height, 1f);
                marker.transform.position = planet.position + dir * (PlanetRadius + height * 0.5f);
                marker.transform.rotation = Quaternion.FromToRotation(Vector3.up, dir);
                marker.transform.SetParent(parent, true);
            }
        }
    }
}
