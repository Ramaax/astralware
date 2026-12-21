using Astralware.Core.Data;

namespace Astralware.Core.Tests;

internal static class TestData
{
    public static string BalanceDirectory { get; } = FindBalanceDirectory();

    public static BalanceData Load() => BalanceDataLoader.LoadFromDirectory(BalanceDirectory);

    /// <summary>Copia data/balance a un directorio temporal para modificarlo en un test.</summary>
    public static string CopyToTemp()
    {
        var target = Path.Combine(Path.GetTempPath(), "astralware-balance-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(target);
        foreach (var file in Directory.GetFiles(BalanceDirectory, "*.json"))
        {
            File.Copy(file, Path.Combine(target, Path.GetFileName(file)));
        }

        return target;
    }

    private static string FindBalanceDirectory()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(dir.FullName, "data", "balance");
            if (Directory.Exists(candidate))
            {
                return candidate;
            }

            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("No se encontró data/balance subiendo desde " + AppContext.BaseDirectory);
    }
}
