using Xunit;
using Astralware.Core.Characters;
using Astralware.Core.Data;
using Astralware.Core.Mathematics;
using Astralware.Core.Movement;
using Astralware.Core.Ships;
using Astralware.Core.Time;

namespace Astralware.Core.Tests;

public class ShipTests
{
    private const double Radius = 500;
    private const double Dt = 0.02;

    private readonly ShipSettings _settings = new(4, 60, 15);
    private readonly SphereWorld _world = new();
    private readonly ManualClock _clock = new();

    private static ShipState Hovering(double altitude) => ShipState.At(new Vector3d(0, Radius + altitude, 0), new Vector3d(0, 0, 1), false);

    private static ShipState Parked() => ShipState.At(new Vector3d(0, Radius, 0), new Vector3d(0, 0, 1), true);

    private ShipState Fly(ShipState state, ShipInput input, double seconds)
    {
        for (var i = 0; i < Math.Round(seconds / Dt); i++)
        {
            state = ShipMotor.Step(state, input, _settings, _world, Dt);
        }

        return state;
    }

    [Fact]
    public void Posada_y_sin_mandos_no_se_mueve()
    {
        var state = Fly(Parked(), default, 60);

        Assert.True(state.Landed);
        Assert.True(Vector3d.Distance(Parked().Position, state.Position) < 1e-6);
    }

    [Fact]
    public void Posada_solo_despega_al_subir()
    {
        Assert.True(Fly(Parked(), new ShipInput(1, 1, 0, 1, 1, 1), 1).Landed);

        var state = Fly(Parked(), new ShipInput(0, 0, 1, 0, 0, 0), 2);
        Assert.False(state.Landed);
        Assert.InRange(_world.AltitudeAt(state.Position), 12, 20);
    }

    [Fact]
    public void Sin_mandos_frena_y_queda_quieta_en_el_aire()
    {
        var moving = Fly(Hovering(50), new ShipInput(1, 0, 0, 0, 0, 0), 5);
        var stopped = Fly(moving, default, 5);
        var later = Fly(stopped, default, 30);

        Assert.Equal(0, stopped.Velocity.Magnitude, 9);
        Assert.True(Vector3d.Distance(stopped.Position, later.Position) < 1e-6);
    }

    [Fact]
    public void No_pasa_de_la_velocidad_normal()
    {
        var state = Hovering(1000);
        for (var i = 0; i < 1000; i++)
        {
            state = ShipMotor.Step(state, new ShipInput(5, 0, 0, 0, 0, 0), _settings, _world, Dt);
            Assert.True(state.Velocity.Magnitude <= _settings.CruiseSpeed + 1e-9);
        }

        Assert.Equal(_settings.CruiseSpeed, state.Velocity.Magnitude, 6);
    }

    [Fact]
    public void Cerca_del_suelo_da_la_vuelta_al_planeta_sin_tocar_el_cabeceo()
    {
        var state = Hovering(60);
        for (var i = 0; i < 60 / Dt; i++)
        {
            state = ShipMotor.Step(state, new ShipInput(1, 0, 0, 0, 0, 0), _settings, _world, Dt);
            Assert.InRange(_world.AltitudeAt(state.Position), 55, 75);
        }
    }

    [Fact]
    public void Se_nivela_sola_cerca_del_suelo_y_no_en_el_espacio()
    {
        var roll = new ShipInput(0, 0, 0, 0, 0, 1);
        double Tilt(ShipState s) => Math.Acos(Math.Min(1, Vector3d.Dot(s.Up, s.Position.Normalized)));

        var low = Fly(Hovering(50), roll, 1);
        Assert.True(Tilt(low) > 0.5);
        Assert.True(Tilt(Fly(low, default, 5)) < 0.01);

        var high = Fly(Hovering(1000), roll, 1);
        Assert.True(Tilt(Fly(high, default, 5)) > 0.5);
    }

    [Fact]
    public void Los_mandos_giran_hacia_donde_dicen()
    {
        var start = Hovering(1000);

        Assert.True(Vector3d.Dot(Fly(start, new ShipInput(0, 0, 0, 1, 0, 0), 0.5).Forward, start.Up) > 0.1);
        Assert.True(Vector3d.Dot(Fly(start, new ShipInput(0, 0, 0, 0, 1, 0), 0.5).Forward, start.Right) > 0.1);
        Assert.True(Vector3d.Dot(Fly(start, new ShipInput(0, 0, 0, 0, 0, 1), 0.5).Up, start.Right) > 0.1);
        Assert.True(Vector3d.Dot(Fly(start, new ShipInput(0, 1, 0, 0, 0, 0), 0.5).Velocity, start.Right) > 1);
    }

    [Fact]
    public void Bajando_despacio_aterriza_sin_romperse()
    {
        var ship = new ShipAuthority(_settings, _clock);
        var pilot = Character();
        Assert.Equal(0, ship.Board(pilot, Parked()));

        var state = Hovering(30);
        for (var i = 0; i < 10 / Dt; i++)
        {
            state = ship.Step(state, new ShipInput(0, 0, -1, 0, 0, 0), _world, Dt);
        }

        Assert.True(state.Landed);
        Assert.False(ship.Destroyed);
        Assert.Equal(CharacterCondition.Active, pilot.Condition);
        Assert.Equal(0, _world.AltitudeAt(state.Position), 3);
    }

    [Fact]
    public void No_se_posa_en_una_ladera_empinada()
    {
        var steep = new SphereWorld { Slope = 40 * Math.PI / 180 };
        var state = Hovering(5);
        for (var i = 0; i < 200; i++)
        {
            state = ShipMotor.Step(state, new ShipInput(0, 0, -1, 0, 0, 0), _settings, steep, Dt);
            Assert.False(state.Landed);
        }
    }

    [Fact]
    public void Estrellarse_destruye_la_nave_y_mata_a_todos_sin_dejarlos_heridos()
    {
        var ship = new ShipAuthority(_settings, _clock);
        var crew = new[] { Character(), Character() };
        Assert.Equal(new[] { 0, 1 }, crew.Select(c => ship.Board(c, Parked())));

        // Proa abajo, a toda velocidad.
        var state = new ShipState(new Vector3d(0, Radius + 300, 0), new Vector3d(0, -1, 0), new Vector3d(0, 0, 1), Vector3d.Zero, Vector3d.Zero, false);
        for (var i = 0; i < 10 / Dt && !ship.Destroyed; i++)
        {
            state = ship.Step(state, new ShipInput(1, 0, 0, 0, 0, 0), _world, Dt);
        }

        Assert.True(ship.Destroyed);
        Assert.True(state.ImpactSpeed > _settings.DestroyImpactSpeed);
        Assert.All(crew, c => Assert.Equal(CharacterCondition.Dead, c.Condition));
        Assert.All(ship.Seats, Assert.Null);

        _clock.UtcNow += TimeSpan.FromSeconds(5);
        Assert.Equal(5, ship.DestroyedFor.TotalSeconds);
        ship.Recover();
        Assert.False(ship.Destroyed);
    }

    [Fact]
    public void Suben_cuatro_y_solo_se_sube_o_baja_con_la_nave_posada()
    {
        var ship = new ShipAuthority(_settings, _clock);
        var crew = Enumerable.Range(0, 5).Select(_ => Character()).ToArray();

        Assert.Equal(-1, ship.Board(crew[0], Hovering(20)));
        Assert.Equal(new[] { 0, 1, 2, 3, -1 }, crew.Select(c => ship.Board(c, Parked())));
        Assert.Equal(-1, ship.Board(crew[0], Parked()));

        Assert.False(ship.Leave(crew[0], Hovering(20)));
        Assert.True(ship.Leave(crew[0], Parked()));
        Assert.Null(ship.Pilot);
        Assert.Equal(0, ship.Board(crew[4], Parked()));
    }

    [Fact]
    public void Sin_piloto_los_mandos_no_hacen_nada()
    {
        var ship = new ShipAuthority(_settings, _clock);

        Assert.True(ship.Step(Parked(), new ShipInput(1, 0, 1, 0, 0, 0), _world, Dt).Landed);
    }

    [Fact]
    public void Una_entrada_invalida_no_rompe_la_nave()
    {
        var input = new ShipInput(double.NaN, double.PositiveInfinity, -50, double.NaN, double.NegativeInfinity, double.NaN);
        var state = Fly(Hovering(1000), input, 2);

        Assert.True(state.Position.IsFinite && state.Forward.IsFinite && state.Up.IsFinite);
        Assert.Equal(1, state.Forward.Magnitude, 9);
        Assert.Equal(0, Vector3d.Dot(state.Forward, state.Up), 9);
    }

    [Fact]
    public void Los_valores_pendientes_exigen_uno_de_prueba()
    {
        var data = TestData.Load();
        Assert.Throws<PendingDesignException>(() => ShipSettings.Basic(data, null));
        Assert.Equal(40, ShipSettings.Basic(data, new ShipPrototypeValues { CruiseSpeed = 40, DestroyImpactSpeed = 15 }).CruiseSpeed);
    }

    private CharacterAuthority Character()
    {
        var settings = SurvivalSettings.ForSuit(TestData.Load(), 1, new SurvivalPrototypeValues
        {
            CrawlSpeed = 1, FallSafeSpeed = 12, FallDamagePerSpeed = 10, MiningReachMeters = 3, MiningIntervalSeconds = 1, MiningUnitsPerInterval = 1,
        });
        return new CharacterAuthority(settings, new CharacterMovement(new MotorSettings(), settings.CrawlSpeed), _clock);
    }

    private sealed class ManualClock : IServerClock
    {
        public DateTimeOffset UtcNow { get; set; } = DateTimeOffset.UnixEpoch;
    }

    /// <summary>Esfera lisa. El casco es una bola de 1 m de radio con el centro a 1,5 m de las patas.</summary>
    private sealed class SphereWorld : IShipWorld
    {
        public double Slope { get; set; }

        public double AltitudeAt(Vector3d position) => position.Magnitude - Radius;

        public bool TryGetGround(ShipState pose, out ShipGround ground)
        {
            var up = pose.Position.Normalized;
            var cosine = Vector3d.Dot(pose.Up, up);
            var distance = AltitudeAt(pose.Position) / Math.Max(cosine, 0.1);
            var normal = up * Math.Cos(Slope) + PlanetaryMotor.AnyTangent(up) * Math.Sin(Slope);
            ground = new ShipGround(distance, distance, normal);
            return cosine > 0.5 && distance < 2;
        }

        public Vector3d FindContact(ShipState pose)
        {
            var center = pose.Position + pose.Up * 1.5;
            var depth = 1 - AltitudeAt(center);
            return depth > 0 ? center.Normalized * depth : Vector3d.Zero;
        }
    }
}
