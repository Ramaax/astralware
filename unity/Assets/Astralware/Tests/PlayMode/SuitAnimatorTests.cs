#nullable enable
#if UNITY_EDITOR

using System.Collections;
using Astralware.Game.Characters;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Astralware.Game.Tests
{
    /// <summary>El traje cambia de animación según el movimiento y respeta las alturas del motor.</summary>
    public sealed class SuitAnimatorTests
    {
        private const string PrefabPath = "Assets/Astralware/Art/Suit/SuitT1.prefab";

        private GameObject? _instance;
        private SuitAnimator? _suit;

        [SetUp]
        public void SetUp()
        {
            _instance = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath));
            _suit = _instance.GetComponent<SuitAnimator>();
            _suit.Animator!.enabled = true;
            _suit.Animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        }

        [TearDown]
        public void TearDown() => Object.Destroy(_instance);

        private IEnumerator Hold(Vector3 velocity, bool grounded, bool crouching, float seconds)
        {
            for (var t = 0f; t < seconds; t += Time.deltaTime)
            {
                _suit!.SetMotion(velocity, grounded, crouching, Time.deltaTime);
                yield return null;
            }
        }

        private void AssertState(string expected) =>
            Assert.That(_suit!.Animator!.GetCurrentAnimatorStateInfo(0).IsName(expected), Is.True, $"Debería estar en {expected}");

        private Vector3 Bone(string name)
        {
            foreach (var t in _instance!.GetComponentsInChildren<Transform>())
            {
                if (t.name == name)
                {
                    return t.position;
                }
            }

            throw new AssertionException($"Falta el hueso {name}");
        }

        [Test]
        public void El_jugador_en_red_lleva_el_traje_con_sus_animaciones()
        {
            var player = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Astralware/Prefabs/JugadorRed.prefab");
            var controller = player.GetComponentInChildren<SuitAnimator>(true).Animator!.runtimeAnimatorController;
            Assert.That(controller, Is.Not.Null, "El prefab del jugador perdió el Animator Controller del traje");
            Assert.That(controller.animationClips, Is.Not.Empty);
        }

        [UnityTest]
        public IEnumerator Mira_hacia_adelante_y_tiene_la_izquierda_a_la_izquierda()
        {
            yield return Hold(Vector3.zero, true, false, 0.3f);
            AssertState("Move");
            Assert.That(Bone("Toes_L").z, Is.GreaterThan(Bone("Foot_L").z));
            Assert.That(Bone("Foot_L").x, Is.LessThan(Bone("Foot_R").x));
            Assert.That(Bone("Head").y, Is.InRange(1.4f, 1.6f));
        }

        [UnityTest]
        public IEnumerator Al_correr_se_mueven_las_piernas_y_no_el_personaje()
        {
            yield return Hold(new Vector3(0f, 0f, 7.5f), true, false, 0.5f);
            var min = float.MaxValue;
            var max = float.MinValue;
            for (var t = 0f; t < 0.6f; t += Time.deltaTime)
            {
                _suit!.SetMotion(new Vector3(0f, 0f, 7.5f), true, false, Time.deltaTime);
                yield return null;
                min = Mathf.Min(min, Bone("Foot_L").z);
                max = Mathf.Max(max, Bone("Foot_L").z);
            }

            Assert.That(max - min, Is.GreaterThan(0.5f));
            Assert.That(Mathf.Abs(Bone("Hips").z), Is.LessThan(0.2f));
        }

        [UnityTest]
        public IEnumerator Agacharse_baja_la_cabeza()
        {
            yield return Hold(Vector3.zero, true, true, 0.6f);
            AssertState("Crouch");
            Assert.That(Bone("Head").y, Is.LessThan(1f));
        }

        [UnityTest]
        public IEnumerator Saltar_pasa_por_aire_y_aterrizaje_y_vuelve()
        {
            yield return Hold(new Vector3(0f, 4f, 0f), false, false, 0.4f);
            AssertState("Air");
            yield return Hold(Vector3.zero, true, false, 0.15f);
            AssertState("Land");
            yield return Hold(Vector3.zero, true, false, 0.8f);
            AssertState("Move");
        }
    }
}
#endif
