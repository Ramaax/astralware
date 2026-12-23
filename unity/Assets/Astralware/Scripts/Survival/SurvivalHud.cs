#nullable enable

using System.Collections.Generic;
using Astralware.Core.Characters;
using Astralware.Core.Mining;
using Astralware.Core.Planets;
using UnityEngine;

namespace Astralware.Game.Survival
{
    /// <summary>Lo que muestra el panel del personaje. En red son los datos que mandó el servidor.</summary>
    public interface ISurvivalView
    {
        /// <summary>Integridad del traje.</summary>
        int Integrity { get; }

        /// <summary>Integridad completa.</summary>
        int MaxIntegrity { get; }

        /// <summary>Estado.</summary>
        CharacterCondition Condition { get; }

        /// <summary>Segundos que le quedan herido.</summary>
        float DownedSeconds { get; }

        /// <summary>Material que lleva.</summary>
        IReadOnlyList<MaterialAmount> LoadItems { get; }

        /// <summary>Yacimiento al que apunta, si está al alcance.</summary>
        ResourceDeposit? FindTarget();
    }

    /// <summary>
    /// Panel provisional: integridad, material extraído, mira y estado herido. El diseño visual final está pendiente (GDD §21).
    /// </summary>
    public sealed class SurvivalHud : MonoBehaviour
    {
        private ResourceDeposit? _target;

        /// <summary>De dónde salen los datos.</summary>
        public ISurvivalView? View { get; set; }

        private void Update() => _target = View?.Condition == CharacterCondition.Active ? View.FindTarget() : null;

        private void OnGUI()
        {
            if (View == null)
            {
                return;
            }

            DrawIntegrity(View);
            DrawLoad(View.LoadItems);
            DrawCenter(View);
        }

        private static void DrawIntegrity(ISurvivalView view)
        {
            const float width = 260f;
            var area = new Rect(20f, Screen.height - 50f, width, 26f);
            GUI.Box(area, GUIContent.none);
            var fraction = Mathf.Clamp01((float)view.Integrity / view.MaxIntegrity);
            var previous = GUI.color;
            GUI.color = Color.Lerp(new Color(0.9f, 0.2f, 0.15f), new Color(1f, 0.55f, 0.15f), fraction);
            GUI.DrawTexture(new Rect(area.x + 2f, area.y + 2f, (width - 4f) * fraction, area.height - 4f), Texture2D.whiteTexture);
            GUI.color = previous;
            GUI.Label(area, $"Integridad {view.Integrity} / {view.MaxIntegrity}", Centered());
        }

        private static void DrawLoad(IReadOnlyList<MaterialAmount> items)
        {
            var height = 24f * (items.Count + 1) + 10f;
            GUILayout.BeginArea(new Rect(Screen.width - 220f, Screen.height - height - 20f, 200f, height), GUI.skin.box);
            GUILayout.Label(items.Count == 0 ? "Sin material" : "Material extraído");
            foreach (var item in items)
            {
                GUILayout.Label($"{MaterialName(item.Material)}: {item.Units}");
            }

            GUILayout.EndArea();
        }

        private void DrawCenter(ISurvivalView view)
        {
            var x = Screen.width * 0.5f;
            var y = Screen.height * 0.5f;
            var text = new Rect(x - 250f, y + 24f, 500f, 60f);
            switch (view.Condition)
            {
                case CharacterCondition.Downed:
                    GUI.Label(text, $"Herido: {Mathf.CeilToInt(view.DownedSeconds)} s\nK para morir", Centered());
                    break;
                case CharacterCondition.Dead:
                    GUI.Label(text, "Muerto", Centered());
                    break;
                default:
                    GUI.DrawTexture(new Rect(x - 2f, y - 2f, 4f, 4f), Texture2D.whiteTexture);
                    if (_target != null)
                    {
                        GUI.Label(text, $"Clic izquierdo: minar {MaterialName(_target.Material)} (T{_target.Tier})", Centered());
                    }

                    break;
            }
        }

        private static GUIStyle Centered() => new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };

        // Nombres provisionales (GDD §5, [P]).
        private static string MaterialName(string id) => id switch
        {
            "iron" => "hierro",
            "aluminium" => "aluminio",
            "sulfur" => "azufre",
            _ => id,
        };
    }
}
