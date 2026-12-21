using System.Text.RegularExpressions;
using Astralware.Core.Data;
using Xunit;

namespace Astralware.Core.Tests;

public class BalanceDataLoaderTests
{
    [Fact]
    public void Carga_los_datos_del_repositorio()
    {
        var data = TestData.Load();

        Assert.Equal(4, data.Resources.Tiers.Count);
        Assert.Equal(10, data.Suits.Tiers.Count);
        Assert.Equal("GDD §7", data.Suits.Source);
    }

    [Fact]
    public void Un_valor_de_balance_cambiado_en_datos_se_refleja_sin_recompilar()
    {
        // Criterio de la etapa 0.
        var dir = TestData.CopyToTemp();
        var path = Path.Combine(dir, "suits.json");
        var json = File.ReadAllText(path);
        json = Regex.Replace(json, "\"tier\": 2, \"hp\": 106", "\"tier\": 2, \"hp\": 999");
        File.WriteAllText(path, json);

        var data = BalanceDataLoader.LoadFromDirectory(dir);

        Assert.Equal(DesignStatus.Balance, data.Suits.StatusOf("hp"));
        Assert.Equal(999, data.Suits.Tiers[1].Hp);
    }

    [Fact]
    public void Un_valor_pendiente_sin_definir_lanza_al_usarse()
    {
        var data = TestData.Load();

        Assert.Equal(DesignStatus.Pending, data.Universe.StatusOf("dayNightCycleMinutes"));
        var ex = Assert.Throws<PendingDesignException>(
            () => PendingDesignException.Require(data.Universe.DayNightCycleMinutes, "universe.dayNightCycleMinutes"));
        Assert.Equal("universe.dayNightCycleMinutes", ex.Key);
    }

    [Fact]
    public void Un_valor_pendiente_con_valor_obliga_a_cambiar_su_estado()
    {
        var dir = TestData.CopyToTemp();
        var path = Path.Combine(dir, "universe.json");
        File.WriteAllText(path, File.ReadAllText(path).Replace("\"dayNightCycleMinutes\": null", "\"dayNightCycleMinutes\": 60"));

        Assert.Throws<BalanceDataException>(() => BalanceDataLoader.LoadFromDirectory(dir));
    }

    [Fact]
    public void Un_campo_sin_estado_de_diseno_se_rechaza()
    {
        var dir = TestData.CopyToTemp();
        var path = Path.Combine(dir, "storage.json");
        File.WriteAllText(path, File.ReadAllText(path).Replace("\"quickbarSlots\": \"balance\",", ""));

        var ex = Assert.Throws<BalanceDataException>(() => BalanceDataLoader.LoadFromDirectory(dir));
        Assert.Contains("quickbarSlots", ex.Message);
    }

    [Fact]
    public void Un_campo_desconocido_se_rechaza()
    {
        var dir = TestData.CopyToTemp();
        var path = Path.Combine(dir, "storage.json");
        File.WriteAllText(path, File.ReadAllText(path).Replace("\"notes\": [],", "\"notes\": [], \"inventado\": 1,"));

        Assert.Throws<BalanceDataException>(() => BalanceDataLoader.LoadFromDirectory(dir));
    }

    [Fact]
    public void Faltan_tiers_se_rechaza()
    {
        var dir = TestData.CopyToTemp();
        var path = Path.Combine(dir, "resources.json");
        var json = File.ReadAllText(path);
        json = Regex.Replace(json, @"\s*\{ ""tier"": 4[^}]*\}", "");
        json = json.Replace("\"manualExtraction\": false },", "\"manualExtraction\": false }");
        File.WriteAllText(path, json);

        var ex = Assert.Throws<BalanceDataException>(() => BalanceDataLoader.LoadFromDirectory(dir));
        Assert.Contains("tiers 1 a 4", ex.Message);
    }
}
