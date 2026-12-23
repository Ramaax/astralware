using System;
using System.Linq;
using Astralware.Core.Characters;
using Astralware.Core.Data;
using Astralware.Core.Mathematics;
using Astralware.Core.Mining;
using Astralware.Core.Movement;
using Astralware.Core.Planets;
using Astralware.Core.Time;
using Xunit;

namespace Astralware.Core.Tests;

public class CharacterAuthorityTests
{
    private const double Radius = 500;
    private const double Dt = 1.0 / 30;

    private sealed class TestClock : IServerClock
    {
        public DateTimeOffset UtcNow { get; set; } = DateTimeOffset.UnixEpoch;
    }

    private sealed class SphereGround : IMotorWorld
    {
        public bool TryGetGroundOffset(Vector3d feet, Vector3d up, out double offset)
        {
            offset = Radius - feet.Magnitude;
            return offset > -0.5;
        }

        public Vector3d ResolvePenetration(Vector3d feet, Vector3d up, double height) => feet;
    }

    /// <summary>Siempre se apunta al mismo yacimiento.</summary>
    private sealed class SingleDeposit : IMiningWorld
    {
        public ResourceDeposit Deposit { get; set; } = NewDeposit(0, 1, "iron");

        public ResourceDeposit? FindDeposit(Vector3d origin, Vector3d direction, double reach) => Deposit;
    }

    private static readonly SurvivalPrototypeValues Prototype = new()
    {
        CrawlSpeed = 0.8,
        FallSafeSpeed = 12,
        FallDamagePerSpeed = 10,
        MiningReachMeters = 3,
        MiningIntervalSeconds = 0.5,
        MiningUnitsPerInterval = 5,
    };

    private readonly SurvivalSettings _settings = SurvivalSettings.ForSuit(TestData.Load(), 1, Prototype);
    private readonly TestClock _clock = new();
    private readonly SphereGround _ground = new();
    private readonly SingleDeposit _deposits = new();
    private readonly CharacterAuthority _character;
    private MotorState _state = MotorState.At(new Vector3d(0, Radius, 0), new Vector3d(0, 0, 1));

    public CharacterAuthorityTests()
    {
        _character = new CharacterAuthority(_settings, new CharacterMovement(new MotorSettings(), _settings.CrawlSpeed), _clock);
        Step(1);
    }

    private static ResourceDeposit NewDeposit(int id, int tier, string material) =>
        new(id, tier, material, new Vector3d(0, Radius, 0), Array.Empty<SphereMeshData>());

    private void Step(int ticks, bool mine = false, double forward = 0, bool jump = false, bool received = true)
    {
        for (var i = 0; i < ticks; i++)
        {
            var input = new CharacterInput(new MotorInput(0, forward, _state.Forward, true, false, jump), 0, mine);
            _state = _character.Step(_state, input, _ground, _deposits, Dt, received);
            _clock.UtcNow += TimeSpan.FromSeconds(Dt);
        }
    }

    private void DropFrom(double height)
    {
        _state = MotorState.At(new Vector3d(0, Radius + height, 0), new Vector3d(0, 0, 1));
        for (var i = 0; i < 300 && !_state.Grounded; i++)
        {
            Step(1);
        }

        Assert.True(_state.Grounded);
    }

    [Fact]
    public void Empieza_con_la_integridad_del_traje_T1()
    {
        Assert.Equal(100, _character.Integrity);
        Assert.Equal(CharacterCondition.Active, _character.Condition);
        Assert.Equal(18, _character.Load.Cells);
    }

    [Fact]
    public void Sin_valor_de_prueba_un_pendiente_no_se_inventa()
    {
        var ex = Assert.Throws<PendingDesignException>(() => SurvivalSettings.ForSuit(TestData.Load(), 1, null));
        Assert.StartsWith("character.", ex.Key);
    }

    [Fact]
    public void Saltar_y_correr_no_hacen_dano()
    {
        Step(300, forward: 1, jump: true);
        Assert.Equal(100, _character.Integrity);
    }

    [Theory]
    [InlineData(3, 100, 100)]
    [InlineData(7, 100, 100)]
    [InlineData(15, 40, 60)]
    [InlineData(20, 1, 30)]
    [InlineData(30, 0, 0)]
    public void Cuanto_mas_alta_la_caida_mas_dano(double height, int min, int max)
    {
        DropFrom(height);
        Assert.InRange(_character.Integrity, min, max);
        Assert.Equal(_character.Integrity == 0 ? CharacterCondition.Downed : CharacterCondition.Active, _character.Condition);
    }

    [Fact]
    public void El_dano_se_cobra_una_sola_vez_por_caida()
    {
        DropFrom(15);
        var after = _character.Integrity;
        Step(60);
        Assert.Equal(after, _character.Integrity);
    }

    [Fact]
    public void Herido_solo_se_arrastra_y_no_salta_ni_mina()
    {
        DropFrom(40);
        var start = _state.Position;
        Step(30, mine: true, forward: 1, jump: true);

        Assert.True(_state.Grounded);
        Assert.InRange(Vector3d.Distance(start, _state.Position), 0.7, 0.81);
        Assert.Empty(_character.Load.Items);
    }

    [Fact]
    public void Herido_muere_a_los_60_segundos_y_pierde_la_carga()
    {
        Step(15, mine: true);
        Assert.Equal(5, _character.Load.UnitsOf("iron"));
        DropFrom(40);

        Step(59 * 30);
        Assert.Equal(CharacterCondition.Downed, _character.Condition);
        Assert.Equal(5, _character.Load.UnitsOf("iron"));

        Step(2 * 30);
        Assert.Equal(CharacterCondition.Dead, _character.Condition);
        Assert.Empty(_character.Load.Items);
    }

    [Fact]
    public void Rendirse_solo_funciona_herido()
    {
        _character.GiveUp();
        Assert.Equal(CharacterCondition.Active, _character.Condition);

        DropFrom(40);
        _character.GiveUp();
        Assert.Equal(CharacterCondition.Dead, _character.Condition);
    }

    [Fact]
    public void Reaparece_con_la_integridad_completa()
    {
        Assert.Throws<InvalidOperationException>(() => _character.Respawn());
        DropFrom(40);
        _character.GiveUp();
        _character.Respawn();

        Assert.Equal(100, _character.Integrity);
        Assert.Equal(CharacterCondition.Active, _character.Condition);
    }

    [Fact]
    public void Minar_entrega_unidades_a_ritmo_fijo()
    {
        Step(14, mine: true);
        Assert.Empty(_character.Load.Items);
        Step(1, mine: true);
        Assert.Equal(5, _character.Load.UnitsOf("iron"));
        Step(300 - 15, mine: true);
        Assert.Equal(100, _character.Load.UnitsOf("iron"));
    }

    [Fact]
    public void Soltar_o_cambiar_de_yacimiento_reinicia_la_entrega()
    {
        Step(14, mine: true);
        Step(1);
        Step(14, mine: true);
        _deposits.Deposit = NewDeposit(1, 1, "sulfur");
        Step(14, mine: true);
        Assert.Empty(_character.Load.Items);
    }

    [Fact]
    public void Una_entrada_perdida_en_la_red_no_reinicia_ni_adelanta_la_entrega()
    {
        Step(14, mine: true);
        Step(5, received: false);
        Assert.Empty(_character.Load.Items);
        Step(1, mine: true);
        Assert.Equal(5, _character.Load.UnitsOf("iron"));
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(2, true)]
    [InlineData(3, false)]
    [InlineData(4, false)]
    public void A_mano_solo_se_extraen_T1_y_T2(int tier, bool allowed)
    {
        _deposits.Deposit = NewDeposit(0, tier, "x");
        Step(30, mine: true);
        Assert.Equal(allowed ? 10 : 0, _character.Load.UnitsOf("x"));
    }

    [Fact]
    public void La_carga_se_llena_por_celdas_y_por_tier()
    {
        var load = new MinedLoad(3);
        Assert.Equal(1500, load.Add("iron", 1000, 1500));
        Assert.Equal(100, load.Add("titanium", 100, 250));
        Assert.Equal(3, load.UsedCells);
        Assert.Equal(500, load.Add("iron", 1000, 5000));
        Assert.Equal(0, load.Add("sulfur", 1000, 1));
        Assert.Equal(new[] { 2000, 100 }, load.Items.Select(i => i.Units));
    }
}

public class DepositRaycastTests : IClassFixture<RockyPlanetFixture>
{
    private readonly RockyPlanet _planet;

    public DepositRaycastTests(RockyPlanetFixture fixture)
    {
        _planet = fixture.Planet;
    }

    /// <summary>Ojos a 1,65 m del suelo y a una distancia del centro del yacimiento, y la dirección a su roca grande.</summary>
    private (Vector3d Eyes, Vector3d Aim) Facing(ResourceDeposit deposit, double distance)
    {
        var up = deposit.Position.Normalized;
        var ground = _planet.Surface.PointAt(deposit.Position + PlanetaryMotor.AnyTangent(up) * distance);
        var eyes = ground + ground.Normalized * 1.65;
        return (eyes, deposit.Position + up * 1.5 - eyes);
    }

    [Fact]
    public void Se_puede_minar_cualquier_yacimiento_del_planeta_desde_cerca()
    {
        Assert.All(_planet.Deposits, d =>
        {
            var (eyes, aim) = Facing(d, 4.5);
            Assert.Same(d, _planet.FindDeposit(eyes, aim, 4.5));
        });
    }

    [Fact]
    public void No_se_mina_de_lejos_ni_mirando_a_otro_lado()
    {
        Assert.All(_planet.Deposits, d =>
        {
            var (far, aim) = Facing(d, 14);
            Assert.Null(_planet.FindDeposit(far, aim, 3));

            var (eyes, _) = Facing(d, 8);
            Assert.Null(_planet.FindDeposit(eyes, eyes.Normalized, 3));
        });
    }

    [Fact]
    public void No_se_mina_a_traves_del_suelo()
    {
        var deposit = _planet.Deposits[0];
        var up = deposit.Position.Normalized;
        Assert.Null(_planet.FindDeposit(deposit.Position - up * 4, up, 3.5));
    }

    [Fact]
    public void Una_mirada_invalida_no_apunta_a_nada()
    {
        var (eyes, _) = Facing(_planet.Deposits[0], 4);
        Assert.Null(_planet.FindDeposit(eyes, new Vector3d(double.NaN, 0, 0), 3));
        Assert.Null(_planet.FindDeposit(eyes, Vector3d.Zero, 3));
    }
}
