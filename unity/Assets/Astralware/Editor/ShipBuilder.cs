#nullable enable

using System;
using System.Linq;
using Astralware.Game.Ships;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Astralware.Game.Editor
{
    /// <summary>
    /// Prepara la nave básica a partir del FBX que genera art/nave/build_ship.py (importación, materiales, colisión y prefab) y
    /// crea la escena de la etapa 4.
    /// Línea de comandos: -executeMethod Astralware.Game.Editor.ShipBuilder.BuildAll
    /// </summary>
    public static class ShipBuilder
    {
        /// <summary>Prefab de la nave.</summary>
        public const string PrefabPath = Folder + "/NaveBasica.prefab";

        /// <summary>Escena de un jugador, sin red.</summary>
        public const string SoloScenePath = "Assets/Astralware/Scenes/Etapa4_Nave.unity";

        private const string Folder = "Assets/Astralware/Art/Ship";
        private const string ModelPath = Folder + "/ShipT1.fbx";

        // Cajas de colisión: centro (derecha, arriba, adelante), tamaño e inclinación hacia el costado. Las de x > 0 se copian al
        // otro lado. Medidas de build_ship.py.
        private static (Vector3 Center, Vector3 Size, float Roll)[] HullBoxes() => new[]
        {
            (new Vector3(0f, 1.62f, 0.1f), new Vector3(3.1f, 2.25f, 5.6f), 0f),
            (new Vector3(0f, 1.25f, 4.7f), new Vector3(2.6f, 1.45f, 3.9f), 0f),
            (new Vector3(0f, 1.65f, -4.6f), new Vector3(2.4f, 1.9f, 3.9f), 0f),
            (new Vector3(2.16f, 2.08f, -3.22f), new Vector3(1.4f, 1.4f, 7.1f), 0f),
            (new Vector3(3.7f, 1.2f, -2.9f), new Vector3(4.4f, 0.3f, 3.2f), -5.7f),
            (new Vector3(1.85f, 3.45f, -5f), new Vector3(0.3f, 1.5f, 2.2f), -15f),
        };

        /// <summary>Todo: prefab y escena. Se puede repetir después de cambiar el modelo.</summary>
        [MenuItem("Astralware/Etapa 4/Actualizar nave y crear escena")]
        public static void BuildAll()
        {
            BuildPrefab();
            BuildSoloScene();
        }

        /// <summary>Importa el modelo y rehace el prefab, sin tocar la escena.</summary>
        [MenuItem("Astralware/Etapa 4/Actualizar nave")]
        public static void BuildPrefab()
        {
            AssetDatabase.Refresh();
            LowPolyAssets.ImportModel(ModelPath);
            LowPolyAssets.ImportPalettes(Folder, "ShipT1");
            var root = new GameObject("NaveBasica");
            try
            {
                Assemble(root);
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[4] Nave básica lista: {PrefabPath}");
        }

        /// <summary>Escena de un jugador.</summary>
        [MenuItem("Astralware/Etapa 4/Crear escena")]
        public static void BuildSoloScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null)
            {
                throw new InvalidOperationException($"Falta {PrefabPath}: ejecutar antes ShipBuilder.BuildPrefab");
            }

            ShipTestWorld.Build(RockyPlanetSceneBuilder.CreateSettings(), SurvivalSceneBuilder.RampMaterial(), prefab, out _);
            RockyPlanetSceneBuilder.Save(scene, SoloScenePath, "4");
        }

        private static void Assemble(GameObject root)
        {
            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);
            var pivot = new GameObject("Pivot").transform;
            pivot.SetParent(visual, false);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath), pivot);
            if (LowPolyAssets.Find(model, "Nose").position.z < 0f)
            {
                pivot.localRotation = Quaternion.Euler(0f, 180f, 0f);
            }

            var body = LowPolyAssets.BodyMaterial(Folder, "ShipT1");
            var glass = LowPolyAssets.GlassMaterial(Folder, "ShipT1_Glass");
            var engine = LowPolyAssets.GlowMaterial(Folder, "ShipT1_Engine", new Color(1f, 0.62f, 0.2f), false);
            var flame = LowPolyAssets.GlowMaterial(Folder, "ShipT1_Flame", new Color(1f, 0.42f, 0.08f, 0.45f), true);
            var bounds = new Bounds(Vector3.up, Vector3.zero);
            foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>())
            {
                var name = renderer.name;
                var isFlame = name.StartsWith("Flame", StringComparison.Ordinal);
                renderer.sharedMaterial = isFlame ? flame : name == "Glass" ? glass : name == "Nozzles" ? engine : body;
                if (isFlame || name == "Glass" || name == "Nozzles")
                {
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                }

                if (!isFlame)
                {
                    bounds.Encapsulate(renderer.bounds);
                }
            }

            CheckSize(bounds);
            var legs = Names().Select(n => LowPolyAssets.Find(model, "GearLeg_" + n)).ToArray();
            var feet = Names().Select(n => LowPolyAssets.Find(model, "GearFoot_" + n)).ToArray();

            // Izquierda y derecha se miden, por si la importación espejó el modelo.
            if (feet[0].position.x > feet[1].position.x)
            {
                (feet[0], feet[1], feet[2], feet[3]) = (feet[1], feet[0], feet[3], feet[2]);
            }

            root.AddComponent<ShipBody>().Configure(
                visual.gameObject,
                AddColliders(visual),
                LowPolyAssets.Find(model, "Eye_Pilot"),
                LowPolyAssets.Find(model, "Door_Outside"),
                AddCabinLights(visual),
                legs,
                feet,
                new[] { LowPolyAssets.Find(model, "Flame_L"), LowPolyAssets.Find(model, "Flame_R") },
                feet.Select(f => new Vector3(f.position.x, 0f, f.position.z)).ToArray());
        }

        private static string[] Names() => new[] { "FL", "FR", "BL", "BR" };

        private static void CheckSize(Bounds bounds)
        {
            // Medidas de la referencia: 11,8 de ancho, 4,2 de alto y 13,6 de largo.
            var expected = new Vector3(11.8f, 4.2f, 13.6f);
            var size = bounds.size;
            if ((size - expected).magnitude > 0.15f || Mathf.Abs(bounds.min.y) > 0.02f)
            {
                throw new InvalidOperationException($"La nave debería medir {expected} y apoyarse en 0; mide {size} y empieza en {bounds.min.y:F2}");
            }
        }

        private static BoxCollider[] AddColliders(Transform parent)
        {
            var group = new GameObject("Colisión").transform;
            group.SetParent(parent, false);
            return HullBoxes()
                .SelectMany(b => b.Center.x > 0f
                    ? new[] { b, (new Vector3(-b.Center.x, b.Center.y, b.Center.z), b.Size, -b.Roll) }
                    : new[] { b })
                .Select((b, i) =>
                {
                    var box = new GameObject($"Caja {i}").AddComponent<BoxCollider>();
                    box.transform.SetParent(group, false);
                    box.transform.localPosition = b.Item1;
                    box.transform.localRotation = Quaternion.Euler(0f, 0f, b.Item3);
                    box.size = b.Item2;
                    return box;
                })
                .ToArray();
        }

        private static GameObject AddCabinLights(Transform parent)
        {
            var group = new GameObject("Luces de cabina");
            group.transform.SetParent(parent, false);
            foreach (var (position, color, intensity) in new[]
                     {
                         (new Vector3(0f, 2.3f, 3.2f), new Color(1f, 0.8f, 0.6f), 1.2f),
                         (new Vector3(0f, 2.35f, 0.6f), new Color(1f, 0.96f, 0.92f), 1.8f),
                         (new Vector3(0f, 2.3f, -2.8f), new Color(1f, 0.85f, 0.68f), 1.8f),
                     })
            {
                var light = new GameObject("Luz").AddComponent<Light>();
                light.transform.SetParent(group.transform, false);
                light.transform.localPosition = position;
                light.type = LightType.Point;
                light.color = color;
                light.intensity = intensity;
                light.range = 4.5f;
                light.shadows = LightShadows.None;
            }

            return group;
        }
    }
}
