#nullable enable

using System;
using UnityEngine;

namespace Astralware.Game.Planets
{
    /// <summary>
    /// Colores del planeta rocoso y de sus yacimientos, en una textura de una sola fila: así todo el planeta usa un
    /// único material. Cada color tiene tres tonos, que se alternan entre triángulos para que se note el facetado.
    /// </summary>
    public static class TerrainPalette
    {
        /// <summary>Tonos por color.</summary>
        public const int Shades = 3;

        private const int HeightBands = 5;
        private const int SteepColor = HeightBands;
        private const int FirstDepositColor = HeightBands + 1;

        /// <summary>Coseno de la pendiente a partir de la cual el suelo se pinta como roca desnuda (~33°).</summary>
        private const double SteepCosine = 0.84;

        /// <summary>Crea la textura de la paleta.</summary>
        public static Texture2D CreateTexture()
        {
            var colors = new[]
            {
                // Suelo, de lo más bajo a lo más alto.
                new Color32(0x6E, 0x33, 0x24, 255),
                new Color32(0x8F, 0x45, 0x29, 255),
                new Color32(0xAD, 0x5A, 0x33, 255),
                new Color32(0xC4, 0x74, 0x4A, 255),
                new Color32(0xD8, 0x9A, 0x6C, 255),

                // Laderas empinadas.
                new Color32(0x5B, 0x2C, 0x22, 255),

                // Yacimientos, en el orden de DepositColor.
                new Color32(0x46, 0x44, 0x4E, 255),
                new Color32(0xC9, 0xCC, 0xD2, 255),
                new Color32(0xE3, 0xC5, 0x3A, 255),
                new Color32(0xFF, 0x00, 0xFF, 255),
            };

            var texture = new Texture2D(colors.Length * Shades, 1, TextureFormat.RGBA32, false)
            {
                name = "Paleta del planeta rocoso",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };
            for (var i = 0; i < colors.Length; i++)
            {
                for (var shade = 0; shade < Shades; shade++)
                {
                    var brightness = 0.94f + 0.06f * shade;
                    var color = (Color)colors[i] * brightness;
                    color.a = 1f;
                    texture.SetPixel(i * Shades + shade, 0, color);
                }
            }

            texture.Apply();
            return texture;
        }

        /// <summary>Color del suelo según altura (metros sobre el radio de referencia) y pendiente.</summary>
        public static int GroundColor(double height, double slopeCosine)
        {
            if (slopeCosine < SteepCosine)
            {
                return SteepColor;
            }

            return Math.Max(0, Math.Min(HeightBands - 1, (int)Math.Floor((height + 14) / 9)));
        }

        /// <summary>Color de un material. Los materiales sin color asignado se ven en magenta.</summary>
        public static int DepositColor(string material)
        {
            switch (material)
            {
                case "iron": return FirstDepositColor;
                case "aluminium": return FirstDepositColor + 1;
                case "sulfur": return FirstDepositColor + 2;
                default: return FirstDepositColor + 3;
            }
        }

        /// <summary>Coordenada de textura de un color y un tono.</summary>
        public static Vector2 Uv(int color, int shade) =>
            new Vector2((color * Shades + shade + 0.5f) / ((FirstDepositColor + 4) * Shades), 0.5f);
    }
}
