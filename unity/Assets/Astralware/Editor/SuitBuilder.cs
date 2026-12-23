#nullable enable

using System;
using System.Linq;
using Astralware.Core.Movement;
using Astralware.Game.Characters;
using Astralware.Game.Net;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Astralware.Game.Editor
{
    /// <summary>
    /// Prepara el traje T1 a partir del FBX que genera art/traje/build_suit.py: importación, material, Animator y prefab,
    /// y lo pone en el prefab del jugador en red en lugar de la cápsula.
    /// Línea de comandos: -executeMethod Astralware.Game.Editor.SuitBuilder.BuildAll
    /// </summary>
    public static class SuitBuilder
    {
        /// <summary>Carpeta del traje.</summary>
        public const string Folder = "Assets/Astralware/Art/Suit";

        /// <summary>Prefab del traje.</summary>
        public const string SuitPrefabPath = Folder + "/SuitT1.prefab";

        private const string ModelPath = Folder + "/SuitT1.fbx";
        private const string MaterialPath = Folder + "/SuitT1.mat";
        private const string ControllerPath = Folder + "/SuitT1.controller";

        /// <summary>Hace todo el proceso. Se puede repetir después de cambiar el modelo.</summary>
        [MenuItem("Astralware/Traje/Actualizar traje T1 y ponerlo en el jugador")]
        public static void BuildAll()
        {
            AssetDatabase.Refresh();
            ImportModel();
            var material = BuildMaterial();
            var controller = BuildController();
            BuildSuitPrefab(material, controller);
            ApplyToPlayerPrefab();
            AssetDatabase.SaveAssets();
            Debug.Log("[Traje] Traje T1 listo y puesto en el jugador");
        }

        /// <summary>Cambia el cuerpo del prefab del jugador por el traje, sin rehacer el prefab (conserva sus identificadores).</summary>
        public static void ApplyToPlayerPrefab()
        {
            var suitPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SuitPrefabPath);
            if (suitPrefab == null)
            {
                throw new InvalidOperationException($"Falta {SuitPrefabPath}: ejecutar antes SuitBuilder.BuildAll");
            }

            var root = PrefabUtility.LoadPrefabContents(NetTestBuilder.PlayerPrefabPath);
            try
            {
                var visual = root.transform.Find("Gráfico");
                for (var i = visual.childCount - 1; i >= 0; i--)
                {
                    UnityEngine.Object.DestroyImmediate(visual.GetChild(i).gameObject);
                }

                var suit = (GameObject)PrefabUtility.InstantiatePrefab(suitPrefab, visual);
                var playerSo = new SerializedObject(root.GetComponent<NetworkedPlayer>());
                playerSo.FindProperty("suit").objectReferenceValue = suit.GetComponent<SuitAnimator>();
                playerSo.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, NetTestBuilder.PlayerPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void ImportModel()
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(ModelPath);
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importBlendShapes = false;
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.animationCompression = ModelImporterAnimationCompression.Optimal;
            importer.SaveAndReimport();

            var clips = importer.defaultClipAnimations;
            foreach (var clip in clips)
            {
                // Blender antepone el nombre del esqueleto: "SuitRig|WalkForward".
                clip.name = clip.takeName.Substring(clip.takeName.LastIndexOf('|') + 1);
                clip.loopTime = clip.name != "Land";
            }

            importer.clipAnimations = clips;
            importer.SaveAndReimport();

            ImportPalette("SuitT1_Color", true);
            ImportPalette("SuitT1_Metallic", false);
            ImportPalette("SuitT1_Emission", true);
        }

        private static void ImportPalette(string name, bool sRgb)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath($"{Folder}/{name}.png");
            importer.sRGBTexture = sRgb;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Point;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        private static Material BuildMaterial()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, MaterialPath);
            }

            material.SetTexture("_BaseMap", LoadPalette("SuitT1_Color"));
            material.SetColor("_BaseColor", Color.white);
            material.SetTexture("_MetallicGlossMap", LoadPalette("SuitT1_Metallic"));
            material.SetFloat("_Smoothness", 1f);
            material.EnableKeyword("_METALLICSPECGLOSSMAP");
            material.SetTexture("_EmissionMap", LoadPalette("SuitT1_Emission"));
            material.SetColor("_EmissionColor", Color.white * 2f);
            material.EnableKeyword("_EMISSION");
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Texture2D LoadPalette(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{Folder}/{name}.png");

        private static AnimatorController BuildController()
        {
            var clips = AssetDatabase.LoadAllAssetsAtPath(ModelPath).OfType<AnimationClip>()
                .Where(c => !c.name.StartsWith("__preview__", StringComparison.Ordinal))
                .ToDictionary(c => c.name);
            AnimationClip Clip(string name) => clips.TryGetValue(name, out var clip)
                ? clip
                : throw new InvalidOperationException($"Falta la animación {name} en {ModelPath}. Hay: {string.Join(", ", clips.Keys)}");

            var controller = LoadEmptyController();
            foreach (var name in new[] { SuitAnimator.VelocityXName, SuitAnimator.VelocityZName, SuitAnimator.SpeedName, SuitAnimator.VerticalSpeedName })
            {
                controller.AddParameter(name, AnimatorControllerParameterType.Float);
            }

            controller.AddParameter(new AnimatorControllerParameter
            {
                name = SuitAnimator.GroundedName, type = AnimatorControllerParameterType.Bool, defaultBool = true,
            });
            controller.AddParameter(SuitAnimator.CrouchingName, AnimatorControllerParameterType.Bool);

            // Las velocidades de cada animación son las del motor, así los pies no patinan.
            var settings = new MotorSettings();
            var move = controller.CreateBlendTreeInController("Move", out var moveTree);
            ConfigureDirectional(moveTree);
            moveTree.AddChild(Clip("Idle"), Vector2.zero);
            AddDirections(moveTree, "Walk", (float)settings.WalkSpeed, Clip);
            AddDirections(moveTree, "Run", (float)settings.RunSpeed, Clip);

            var crouch = controller.CreateBlendTreeInController("Crouch", out var crouchTree);
            ConfigureDirectional(crouchTree);
            crouchTree.AddChild(Clip("CrouchIdle"), Vector2.zero);
            AddDirections(crouchTree, "CrouchWalk", (float)settings.CrouchSpeed, Clip);

            var air = controller.CreateBlendTreeInController("Air", out var airTree);
            airTree.blendType = BlendTreeType.Simple1D;
            airTree.blendParameter = SuitAnimator.VerticalSpeedName;
            airTree.useAutomaticThresholds = false;
            airTree.AddChild(Clip("AirDown"), -(float)settings.JumpSpeed);
            airTree.AddChild(Clip("AirMid"), 0f);
            airTree.AddChild(Clip("AirUp"), (float)settings.JumpSpeed * 0.8f);

            var machine = controller.layers[0].stateMachine;
            machine.defaultState = move;
            var land = machine.AddState("Land");
            land.motion = Clip("Land");

            const float moving = 0.5f;
            Connect(move, air, 0.10f, (SuitAnimator.GroundedName, false));
            Connect(crouch, air, 0.10f, (SuitAnimator.GroundedName, false));
            Connect(land, air, 0.08f, (SuitAnimator.GroundedName, false));
            Connect(move, crouch, 0.15f, (SuitAnimator.CrouchingName, true));
            Connect(crouch, move, 0.15f, (SuitAnimator.CrouchingName, false));
            Connect(land, crouch, 0.12f, (SuitAnimator.CrouchingName, true));
            Connect(air, crouch, 0.12f, (SuitAnimator.GroundedName, true), (SuitAnimator.CrouchingName, true));
            // Quieto: amortigua la caída. En movimiento: sigue corriendo sin frenarse.
            Connect(air, land, 0.06f, (SuitAnimator.GroundedName, true)).AddCondition(AnimatorConditionMode.Less, moving, SuitAnimator.SpeedName);
            Connect(air, move, 0.12f, (SuitAnimator.GroundedName, true));
            Connect(land, move, 0.10f).AddCondition(AnimatorConditionMode.Greater, moving, SuitAnimator.SpeedName);
            var landed = Connect(land, move, 0.10f);
            landed.hasExitTime = true;
            landed.exitTime = 0.8f;
            return controller;
        }

        /// <summary>
        /// Vacía el controlador existente en lugar de borrarlo: si se borra, Unity anula la referencia en el prefab del
        /// jugador y la guarda como cambio propio (m_Controller vacío), y el traje deja de animarse.
        /// </summary>
        private static AnimatorController LoadEmptyController()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (controller == null)
            {
                return AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            }

            controller.layers = Array.Empty<AnimatorControllerLayer>();
            controller.parameters = Array.Empty<AnimatorControllerParameter>();
            foreach (var part in AssetDatabase.LoadAllAssetsAtPath(ControllerPath))
            {
                if (part != null && part != controller)
                {
                    UnityEngine.Object.DestroyImmediate(part, true);
                }
            }

            controller.AddLayer("Base Layer");
            return controller;
        }

        private static void ConfigureDirectional(BlendTree tree)
        {
            tree.blendType = BlendTreeType.FreeformDirectional2D;
            tree.blendParameter = SuitAnimator.VelocityXName;
            tree.blendParameterY = SuitAnimator.VelocityZName;
        }

        private static void AddDirections(BlendTree tree, string prefix, float speed, Func<string, AnimationClip> clip)
        {
            tree.AddChild(clip(prefix + "Forward"), new Vector2(0f, speed));
            tree.AddChild(clip(prefix + "Back"), new Vector2(0f, -speed));
            tree.AddChild(clip(prefix + "Left"), new Vector2(-speed, 0f));
            tree.AddChild(clip(prefix + "Right"), new Vector2(speed, 0f));
        }

        private static AnimatorStateTransition Connect(AnimatorState from, AnimatorState to, float seconds, params (string Name, bool Value)[] conditions)
        {
            var transition = from.AddTransition(to);
            transition.hasExitTime = false;
            transition.hasFixedDuration = true;
            transition.duration = seconds;
            foreach (var (name, value) in conditions)
            {
                transition.AddCondition(value ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0f, name);
            }

            return transition;
        }

        private static void BuildSuitPrefab(Material material, AnimatorController controller)
        {
            var root = new GameObject("SuitT1");
            try
            {
                // El pivote corrige la orientación sin tocar la raíz del modelo, que pueden mover las animaciones.
                var pivot = new GameObject("Pivot").transform;
                pivot.SetParent(root.transform, false);
                var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath), pivot);

                var foot = FindBone(model.transform, "Foot_L").position;
                var toes = FindBone(model.transform, "Toes_L").position;
                if (toes.z < foot.z)
                {
                    pivot.localRotation = Quaternion.Euler(0f, 180f, 0f);
                }

                foreach (var renderer in model.GetComponentsInChildren<Renderer>())
                {
                    renderer.sharedMaterial = material;
                    var bounds = renderer.bounds;
                    if (bounds.max.y < 1.7f || bounds.max.y > 1.9f || bounds.min.y < -0.1f)
                    {
                        throw new InvalidOperationException($"El traje debería medir 1,8 m y tener los pies en 0; mide de {bounds.min.y:F2} a {bounds.max.y:F2}");
                    }
                }

                var animator = model.GetComponent<Animator>();
                if (animator == null)
                {
                    animator = model.AddComponent<Animator>();
                }

                animator.runtimeAnimatorController = controller;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.CullCompletely;
                root.AddComponent<SuitAnimator>().Configure(animator);
                PrefabUtility.SaveAsPrefabAsset(root, SuitPrefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static Transform FindBone(Transform root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>())
            {
                if (t.name == name)
                {
                    return t;
                }
            }

            throw new InvalidOperationException($"Falta el hueso {name}");
        }
    }
}
