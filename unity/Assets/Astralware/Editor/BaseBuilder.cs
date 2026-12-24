#nullable enable

using System;
using System.Linq;
using Astralware.Game.Bases;
using Astralware.Game.Prototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Astralware.Game.Editor
{
    /// <summary>
    /// Prepara la base T1 a partir del FBX que genera art/base/build_base.py (importación, materiales, colisión, luces y prefab) y
    /// crea la escena de la etapa 5.
    /// Línea de comandos: -executeMethod Astralware.Game.Editor.BaseBuilder.BuildAll
    /// </summary>
    public static class BaseBuilder
    {
        /// <summary>Prefab de la base.</summary>
        public const string PrefabPath = Folder + "/BaseT1.prefab";

        /// <summary>Escena de un jugador, sin red.</summary>
        public const string SoloScenePath = "Assets/Astralware/Scenes/Etapa5_Base.unity";

        private const string Folder = "Assets/Astralware/Art/Base";
        private const string ModelPath = Folder + "/BaseT1.fbx";

        // Cajas de colisión del interior: centro y tamaño (derecha, arriba, adelante). El casco usa su propia malla, que solo tiene
        // caras hacia afuera. Medidas de build_base.py, con la sección de traje del lado x > 0.
        private static (string Name, Vector3 Center, Vector3 Size)[] InteriorBoxes() => new[]
        {
            ("Piso", new Vector3(0f, -0.5f, 2.2f), new Vector3(22f, 1f, 43.6f)),
            ("Hangar derecha", new Vector3(10.3f, 5f, 7.3f), new Vector3(1f, 10f, 21.4f)),
            ("Hangar izquierda", new Vector3(-10.3f, 5f, 7.3f), new Vector3(1f, 10f, 21.4f)),
            ("Hangar techo", new Vector3(0f, 9.9f, 7.3f), new Vector3(20f, 1f, 21.4f)),
            ("Entrada derecha", new Vector3(8.7f, 5f, 21.1f), new Vector3(2.4f, 10f, 6.2f)),
            ("Entrada izquierda", new Vector3(-8.7f, 5f, 21.1f), new Vector3(2.4f, 10f, 6.2f)),
            ("Entrada arriba", new Vector3(0f, 9.4f, 21.1f), new Vector3(15f, 2.4f, 6.2f)),
            ("Pared derecha", new Vector3(6.1f, 5f, -4.2f), new Vector3(9.4f, 10f, 1.6f)),
            ("Pared izquierda", new Vector3(-6.1f, 5f, -4.2f), new Vector3(9.4f, 10f, 1.6f)),
            ("Pared arriba", new Vector3(0f, 6.5f, -4.2f), new Vector3(2.8f, 7f, 1.6f)),
            ("Sala derecha", new Vector3(7.9f, 2.5f, -11.8f), new Vector3(1f, 5f, 15.6f)),
            ("Sala izquierda", new Vector3(-7.9f, 2.5f, -11.8f), new Vector3(1f, 5f, 15.6f)),
            ("Sala fondo", new Vector3(0f, 2.5f, -19.1f), new Vector3(16.8f, 5f, 1f)),
            ("Sala techo", new Vector3(0f, 5.2f, -11.8f), new Vector3(16.8f, 1f, 15.6f)),
            ("Tanques", new Vector3(-6.4f, 1.6f, -10.6f), new Vector3(2f, 3.2f, 9.4f)),
            ("Mesa", new Vector3(0f, 0.55f, -16.4f), new Vector3(2.5f, 1.1f, 1.5f)),
            ("Traje", new Vector3(5.2f, 1.4f, -17.6f), new Vector3(2f, 2.8f, 1.7f)),
            ("Procesador base", new Vector3(-5.2f, 0.1f, -17.3f), new Vector3(2.5f, 0.2f, 1.9f)),
            ("Procesador panel", new Vector3(-5.2f, 1f, -18.42f), new Vector3(1.7f, 2f, 0.3f)),
        };

        /// <summary>Todo: prefab y escena. Se puede repetir después de cambiar el modelo.</summary>
        [MenuItem("Astralware/Etapa 5/Actualizar base y crear escena")]
        public static void BuildAll()
        {
            BuildPrefab();
            BuildSoloScene();
        }

        /// <summary>Importa el modelo y rehace el prefab, sin tocar la escena.</summary>
        [MenuItem("Astralware/Etapa 5/Actualizar base")]
        public static void BuildPrefab()
        {
            AssetDatabase.Refresh();
            LowPolyAssets.ImportModel(ModelPath);
            LowPolyAssets.ImportPalettes(Folder, "BaseT1");
            var root = new GameObject("BaseT1");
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
            Debug.Log($"[5] Base T1 lista: {PrefabPath}");
        }

        /// <summary>Escena de un jugador.</summary>
        [MenuItem("Astralware/Etapa 5/Crear escena")]
        public static void BuildSoloScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            BaseTestWorld.Build(RockyPlanetSceneBuilder.CreateSettings(), SurvivalSceneBuilder.RampMaterial(),
                LoadPrefab(ShipBuilder.PrefabPath), LoadPrefab(PrefabPath));
            RockyPlanetSceneBuilder.Save(scene, SoloScenePath, "5");
        }

        private static void Assemble(GameObject root)
        {
            var pivot = new GameObject("Pivot").transform;
            pivot.SetParent(root.transform, false);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath), pivot);
            if (LowPolyAssets.Find(model, "Ship_Approach").position.z < 0f)
            {
                pivot.localRotation = Quaternion.Euler(0f, 180f, 0f);
            }

            // Si la importación espejara el modelo, las cajas hechas a mano no coincidirían con lo que se ve.
            if (LowPolyAssets.Find(model, "Suit_Stand").position.x < 0f)
            {
                throw new InvalidOperationException("El modelo de la base quedó espejado: la sección de traje debería estar del lado x > 0.");
            }

            var body = LowPolyAssets.BodyMaterial(Folder, "BaseT1");
            var glass = LowPolyAssets.GlassMaterial(Folder, "BaseT1_Glass");
            var bounds = new Bounds(Vector3.up, Vector3.zero);
            foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>())
            {
                renderer.sharedMaterial = renderer.name == "Glass" ? glass : body;

                // El casco tapa el sol por los dos lados; las caras de adentro ya quedan a su sombra.
                renderer.shadowCastingMode = renderer.name switch
                {
                    "Hull" => ShadowCastingMode.TwoSided,
                    "Glass" or "Hangar" => ShadowCastingMode.Off,
                    _ => ShadowCastingMode.On,
                };
                bounds.Encapsulate(renderer.bounds);
            }

            CheckSize(bounds);
            var hull = LowPolyAssets.Find(model, "Hull");
            hull.gameObject.AddComponent<MeshCollider>().sharedMesh = hull.GetComponent<MeshFilter>().sharedMesh;

            var colliders = new GameObject("Colisión").transform;
            colliders.SetParent(root.transform, false);
            foreach (var (name, center, size) in InteriorBoxes())
            {
                AddBox(colliders, name, center, size);
            }

            foreach (var name in Enumerable.Range(1, 4).Select(i => "Storage_" + i).Concat(new[] { "Turret_Base", "Turret_Head", "Turret_Guns" }))
            {
                var piece = LowPolyAssets.Find(model, name).GetComponent<MeshRenderer>().bounds;
                AddBox(colliders, name, piece.center, piece.size);
            }

            var leaves = new[] { LowPolyAssets.Find(model, "Door_L"), LowPolyAssets.Find(model, "Door_R") };
            var opening = leaves[0].GetComponent<MeshRenderer>().bounds;
            opening.Encapsulate(leaves[1].GetComponent<MeshRenderer>().bounds);
            var blocker = AddBox(colliders, "Puerta", opening.center, opening.size);
            var barrier = AddBox(colliders, "Entrada", new Vector3(0f, 4.1f, 19f), new Vector3(15f, 8.2f, 1f));
            barrier.gameObject.layer = UnityMotorWorld.ShipBarrierLayer;

            AddLights(root.transform);
            AddSuit(root.transform, LowPolyAssets.Find(model, "Suit_Stand").position);
            root.AddComponent<SpaceBaseBody>().Configure(
                LowPolyAssets.Find(model, "Ship_Park"),
                LowPolyAssets.Find(model, "Respawn"),
                LowPolyAssets.Find(model, "Room_Door"),
                leaves,
                blocker,
                barrier,
                Enumerable.Range(1, 3).Select(i => LowPolyAssets.Find(model, "FloatRing_" + i)).ToArray(),
                LowPolyAssets.Find(model, "Dish"));
        }

        private static void CheckSize(Bounds bounds)
        {
            // Medidas aprobadas por rama en la vista 3D: 70,5 de ancho, 46,6 de alto y 71,2 de largo.
            var expected = new Vector3(70.5f, 46.6f, 71.2f);
            if ((bounds.size - expected).magnitude > 0.5f)
            {
                throw new InvalidOperationException($"La base debería medir {expected}; mide {bounds.size}");
            }
        }

        private static BoxCollider AddBox(Transform parent, string name, Vector3 center, Vector3 size)
        {
            var box = new GameObject(name).AddComponent<BoxCollider>();
            box.transform.SetParent(parent, false);
            box.transform.localPosition = center;
            box.size = size;
            return box;
        }

        private static void AddLights(Transform root)
        {
            var group = new GameObject("Luces").transform;
            group.SetParent(root, false);
            var white = new Color(1f, 0.95f, 0.88f);

            // Desde el techo hacia abajo: un punto de luz tan cerca lo quemaría.
            foreach (var (position, intensity, range) in new[]
                     {
                         (new Vector3(0f, 9f, 14.5f), 40f, 24f),
                         (new Vector3(0f, 9f, 7f), 40f, 24f),
                         (new Vector3(0f, 9f, 1.5f), 26f, 20f),
                         (new Vector3(0f, 4.4f, -8.5f), 10f, 14f),
                         (new Vector3(0f, 4.4f, -14.5f), 10f, 14f),
                     })
            {
                var lamp = AddLight(group, LightType.Spot, position, white, intensity, range);
                lamp.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                lamp.spotAngle = 165f;
                lamp.innerSpotAngle = 90f;
            }

            // Relleno suave para los techos, la entrada y la panza de la base.
            AddLight(group, LightType.Point, new Vector3(0f, 6.8f, 11f), white, 4f, 16f);
            AddLight(group, LightType.Point, new Vector3(0f, 6.8f, 3.5f), white, 4f, 16f);
            AddLight(group, LightType.Point, new Vector3(0f, 2.3f, -11.8f), white, 2.5f, 12f);
            AddLight(group, LightType.Point, new Vector3(0f, 6f, 28f), new Color(1f, 0.75f, 0.5f), 30f, 22f);
            AddLight(group, LightType.Point, new Vector3(0f, -14f, 0f), new Color(0.3f, 0.85f, 1f), 60f, 34f);
        }

        private static Light AddLight(Transform parent, LightType type, Vector3 position, Color color, float intensity, float range)
        {
            var light = new GameObject("Luz").AddComponent<Light>();
            light.transform.SetParent(parent, false);
            light.transform.localPosition = position;
            light.type = type;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.None;
            return light;
        }

        // El traje guardado, mirando hacia la sala.
        private static void AddSuit(Transform root, Vector3 position)
        {
            var suit = (GameObject)PrefabUtility.InstantiatePrefab(LoadPrefab(SuitBuilder.SuitPrefabPath), root);
            suit.name = "Traje guardado";
            suit.transform.localPosition = position;
        }

        private static GameObject LoadPrefab(string path)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            return prefab != null ? prefab : throw new InvalidOperationException($"Falta {path}: crearlo antes con su menú de Astralware.");
        }
    }
}
