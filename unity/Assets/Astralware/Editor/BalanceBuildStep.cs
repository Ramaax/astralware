#nullable enable

using System.IO;
using Astralware.Game.Survival;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace Astralware.Game.Editor
{
    /// <summary>Copia data/balance/ dentro de cada build de Windows, para no duplicar los datos en Assets.</summary>
    public sealed class BalanceBuildStep : IPostprocessBuildWithReport
    {
        /// <inheritdoc />
        public int callbackOrder => 0;

        /// <inheritdoc />
        public void OnPostprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.StandaloneWindows64)
            {
                throw new BuildFailedException($"BalanceBuildStep no sabe copiar los datos de balance en {report.summary.platform}.");
            }

            var executable = report.summary.outputPath;
            var target = Path.Combine(Path.GetDirectoryName(executable)!, Path.GetFileNameWithoutExtension(executable) + "_Data",
                "StreamingAssets", BalanceSource.BuildFolder);
            Directory.CreateDirectory(target);
            foreach (var file in Directory.GetFiles(BalanceSource.RepositoryFolder, "*.json"))
            {
                File.Copy(file, Path.Combine(target, Path.GetFileName(file)), true);
            }
        }
    }
}
