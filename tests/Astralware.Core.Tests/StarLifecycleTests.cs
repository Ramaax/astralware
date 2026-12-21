using Astralware.Core.Universe;
using Xunit;

namespace Astralware.Core.Tests;

public class StarLifecycleTests
{
    private static readonly DateTimeOffset Birth = new(2027, 1, 1, 0, 0, 0, TimeSpan.Zero);
    private readonly StarLifecycle _star = new(Birth, TestData.Load());

    [Fact]
    public void La_estrella_muere_a_las_336_horas()
    {
        Assert.Equal(Birth.AddHours(336), _star.DiesAt);
        Assert.False(_star.IsDead(Birth.AddHours(336).AddSeconds(-1)));
        Assert.True(_star.IsDead(Birth.AddHours(336)));
        Assert.Equal(TimeSpan.Zero, _star.Remaining(Birth.AddHours(400)));
    }

    [Fact]
    public void T1_esta_disponible_desde_el_nacimiento()
    {
        Assert.True(_star.IsTierAvailable(1, Birth));
        Assert.False(_star.IsTierAvailable(2, Birth));
    }

    [Theory]
    [InlineData(2, 168)]
    [InlineData(3, 72)]
    [InlineData(4, 12)]
    public void Cada_tier_aparece_en_su_umbral_de_vida_restante(int tier, int remainingHours)
    {
        var threshold = _star.DiesAt.AddHours(-remainingHours);
        Assert.False(_star.IsTierAvailable(tier, threshold.AddSeconds(-1)));
        Assert.True(_star.IsTierAvailable(tier, threshold));
    }

    [Fact]
    public void Los_tiers_inferiores_siguen_disponibles()
    {
        var lastHour = _star.DiesAt.AddHours(-1);
        for (var tier = 1; tier <= 4; tier++)
        {
            Assert.True(_star.IsTierAvailable(tier, lastHour));
        }
    }

    [Fact]
    public void Una_estrella_muerta_no_ofrece_recursos()
    {
        Assert.False(_star.IsTierAvailable(1, _star.DiesAt));
    }

    [Fact]
    public void Regimen_estable_coincide_con_las_cifras_del_GDD_4()
    {
        // 56 sistemas nacidos cada 6 h: aproximadamente 56/28/12/2 con T1/T2/T3/T4.
        var now = Birth.AddDays(30);
        var data = TestData.Load();
        var stars = Enumerable.Range(0, 56)
            .Select(i => new StarLifecycle(now.AddHours(-6 * i), data))
            .ToList();

        var counts = Enumerable.Range(1, 4)
            .Select(tier => stars.Count(s => s.IsTierAvailable(tier, now)))
            .ToArray();

        Assert.Equal(new[] { 56, 28, 12, 2 }, counts);
    }
}
