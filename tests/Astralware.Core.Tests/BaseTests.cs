using Astralware.Core.Bases;
using Astralware.Core.Characters;
using Astralware.Core.Mathematics;
using Astralware.Core.Movement;
using Astralware.Core.Ships;
using Astralware.Core.Time;
using Xunit;

namespace Astralware.Core.Tests;

public class BaseTests
{
    private const int Owner = 1;
    private const int Stranger = 2;

    private readonly BaseAuthority _base = new(TestData.Load().Bases.Tiers[0], Owner);
    private readonly DockingLayout _layout = new(new Vector3d(0, 0, 7.3));

    // Una base inclinada respecto de los ejes, para que ningún test pase solo por estar alineada.
    private readonly BasePose _pose = new(new Vector3d(300, 1100, -200), new Vector3d(0.6, 0, 0.8), new Vector3d(0, 1, 0));

    private static ShipAuthority NewShip() => new(new ShipSettings(4, 50, 15), new FixedClock());

    [Fact]
    public void Solo_entra_quien_tiene_acceso()
    {
        Assert.Equal(DockResult.NoAccess, _base.TryDock(NewShip(), Stranger));
        Assert.Null(_base.Parking[0]);
        Assert.Equal(DockResult.Accepted, _base.TryDock(NewShip(), Owner));
    }

    [Fact]
    public void Con_el_estacionamiento_lleno_la_nave_queda_afuera_hasta_que_se_libera()
    {
        var first = NewShip();
        var second = NewShip();
        Assert.Equal(DockResult.Accepted, _base.TryDock(first, Owner));
        Assert.Equal(DockResult.Full, _base.TryDock(second, Owner));
        Assert.False(_base.RequestShip(second, Owner));

        Assert.True(_base.Undock(first));
        Assert.False(_base.Undock(first));
        Assert.Equal(DockResult.Accepted, _base.TryDock(second, Owner));
    }

    [Fact]
    public void Volver_a_pedir_entrada_no_ocupa_dos_lugares()
    {
        var big = new BaseAuthority(TestData.Load().Bases.Tiers[1], Owner);
        var ship = NewShip();
        big.TryDock(ship, Owner);
        Assert.Equal(DockResult.Accepted, big.TryDock(ship, Owner));
        Assert.Null(big.Parking[1]);
    }

    [Fact]
    public void Se_pide_la_nave_desde_la_base_propia_y_vuelve_entera()
    {
        var ship = NewShip();
        var crash = ShipState.At(new Vector3d(0, 500, 0), new Vector3d(0, 0, 1), false);
        ship.Step(new ShipState(crash.Position, crash.Forward, crash.Up, new Vector3d(0, -60, 0), Vector3d.Zero, false), default, new Ground(), 0.02);
        Assert.True(ship.Destroyed);

        Assert.False(_base.RequestShip(ship, Stranger));
        Assert.True(ship.Destroyed);
        Assert.True(_base.RequestShip(ship, Owner));
        Assert.False(ship.Destroyed);
        Assert.Same(ship, _base.Parking[0]);
        Assert.False(_base.RequestShip(ship, Owner), "Ya está aquí");
    }

    [Fact]
    public void No_se_puede_traer_una_nave_con_alguien_a_bordo()
    {
        var ship = NewShip();
        var settings = SurvivalSettings.ForSuit(TestData.Load(), 1, new SurvivalPrototypeValues
        {
            CrawlSpeed = 1, FallSafeSpeed = 12, FallDamagePerSpeed = 10, MiningReachMeters = 3, MiningIntervalSeconds = 1, MiningUnitsPerInterval = 1,
        });
        var pilot = new CharacterAuthority(settings, new CharacterMovement(new MotorSettings(), 1), new FixedClock());
        Assert.Equal(0, ship.Board(pilot, ShipState.At(new Vector3d(0, 500, 0), new Vector3d(0, 0, 1), true)));

        Assert.False(_base.RequestShip(ship, Owner));
        Assert.Null(_base.Parking[0]);
    }

    [Fact]
    public void Las_puertas_se_abren_y_cierran_a_mano_y_solo_con_acceso()
    {
        Assert.Single(_base.OpenDoors);
        Assert.False(_base.OpenDoors[0]);
        Assert.False(_base.ToggleDoor(0, Stranger));
        Assert.False(_base.OpenDoors[0]);
        Assert.True(_base.ToggleDoor(0, Owner));
        Assert.True(_base.OpenDoors[0]);
        Assert.True(_base.ToggleDoor(0, Owner));
        Assert.False(_base.OpenDoors[0]);
        Assert.Throws<ArgumentOutOfRangeException>(() => _base.ToggleDoor(1, Owner));
    }

    [Fact]
    public void La_pose_ida_y_vuelta_da_el_mismo_punto()
    {
        var local = new Vector3d(3, -2, 7);
        Assert.True(Vector3d.Distance(local, _pose.ToLocal(_pose.PointOf(local))) < 1e-9);
        Assert.True(Vector3d.Distance(new Vector3d(300.6 + 0, 1100, -199.2), _pose.PointOf(new Vector3d(0, 0, 1))) < 1e-9);
    }

    [Theory]
    [InlineData(0, 0, 1)]
    [InlineData(0, 0, -1)]
    [InlineData(1, 0, 0)]
    [InlineData(0, 1, 0)]
    [InlineData(0, -1, 0)]
    [InlineData(-0.3, 0.4, -0.8)]
    public void La_entrada_empieza_donde_esta_la_nave_no_toca_la_base_y_termina_posada(double x, double y, double z)
    {
        var direction = new Vector3d(x, y, z).Normalized;
        var position = _pose.PointOf(direction * 100);
        var forward = (_pose.Position - position).Normalized;
        var up = Vector3d.ProjectOnPlane(new Vector3d(0.2, 0.9, 0.35), forward).Normalized;
        var start = new ShipState(position, forward, up, forward * 50, Vector3d.Zero, false);
        var maneuver = DockingManeuver.Arrival(start, _pose, _layout);

        var first = maneuver.At(0);
        Assert.True(Vector3d.Distance(start.Position, first.Position) < 1e-6);
        Assert.True(Vector3d.Distance(start.Forward, first.Forward) < 1e-6);
        Assert.True(Vector3d.Distance(start.Up, first.Up) < 1e-6);

        var previous = first;
        for (var t = 0.02; t < maneuver.Duration; t += 0.02)
        {
            var state = maneuver.At(t);
            var local = _pose.ToLocal(state.Position);
            Assert.False(state.Landed);
            Assert.True(Vector3d.Distance(previous.Position, state.Position) < 2.2, $"Salto a los {t:F2} s");
            Assert.True(Vector3d.Distance(previous.Forward, state.Forward) < 0.08, $"Giro brusco a los {t:F2} s");
            Assert.Equal(0, Vector3d.Dot(state.Forward, state.Up), 6);

            // La base entra en una esfera de 45 m; solo se la cruza por la entrada, centrada y a poca altura.
            Assert.True(local.Magnitude > 55 || (Math.Abs(local.X) < 0.5 && local.Y is >= 0 and < 2 && local.Z > 7), $"Toca la base a los {t:F2} s: {local}");
            previous = state;
        }

        var end = maneuver.At(maneuver.Duration + 1);
        Assert.True(end.Landed);
        Assert.True(Vector3d.Distance(_pose.PointOf(_layout.ParkPoint), end.Position) < 1e-9);
        Assert.True(Vector3d.Distance(previous.Position, end.Position) < 0.05);
        Assert.True(Vector3d.Distance(previous.Forward, end.Forward) < 0.05, "Termina mirando a la salida");
    }

    [Fact]
    public void La_salida_termina_afuera_de_frente_y_fuera_del_radio_de_entrada()
    {
        var maneuver = DockingManeuver.Departure(_pose, _layout);
        Assert.True(Vector3d.Distance(_pose.PointOf(_layout.ParkPoint), maneuver.At(0).Position) < 1e-9);

        var end = maneuver.At(maneuver.Duration);
        Assert.True(Vector3d.Distance(end.Position, _pose.Position) > _layout.ApproachRadius);
        Assert.True(Vector3d.Distance(end.Forward, _pose.Forward) < 1e-9);
        Assert.InRange(end.Velocity.Magnitude, 40, 51);
        Assert.False(end.Landed);
        Assert.True(maneuver.GearDownAt(0));
        Assert.False(maneuver.GearDownAt(maneuver.Duration));
    }

    private sealed class FixedClock : IServerClock
    {
        public DateTimeOffset UtcNow => DateTimeOffset.UnixEpoch;
    }

    private sealed class Ground : IShipWorld
    {
        public double AltitudeAt(Vector3d position) => position.Magnitude - 500;

        public bool TryGetGround(ShipState pose, out ShipGround ground)
        {
            var distance = AltitudeAt(pose.Position);
            ground = new ShipGround(distance, distance, pose.Position.Normalized);
            return true;
        }

        public Vector3d FindContact(ShipState pose) => Vector3d.Zero;
    }
}
