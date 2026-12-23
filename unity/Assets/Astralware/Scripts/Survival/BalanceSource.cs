#nullable enable

using System.IO;
using Astralware.Core.Data;
using UnityEngine;

namespace Astralware.Game.Survival
{
    /// <summary>
    /// Datos de balance en Unity. En el editor se leen de data/balance/ del repositorio; en una build, de la copia que deja
    /// BalanceBuildStep dentro de StreamingAssets.
    /// </summary>
    public static class BalanceSource
    {
        /// <summary>Carpeta dentro de StreamingAssets.</summary>
        public const string BuildFolder = "balance";

        /// <summary>Carga los datos.</summary>
        public static BalanceData Load() => BalanceDataLoader.LoadFromDirectory(Application.isEditor
            ? RepositoryFolder
            : Path.Combine(Application.streamingAssetsPath, BuildFolder));

        /// <summary>data/balance/ del repositorio, visto desde el proyecto de Unity.</summary>
        public static string RepositoryFolder => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "data", "balance"));
    }
}
