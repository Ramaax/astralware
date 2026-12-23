using System;
using Astralware.Core.Mathematics;
using Astralware.Core.Movement;
using Xunit;

namespace Astralware.Core.Tests;

public class PlanetaryMotorTests
{
    private const double Radius = 500;
    private const double Dt = 1.0 / 30.0;

    /// <summary>Suelo analítico: esfera perfecta de radio fijo.</summary>
    private class SphereGround : IMotorWorld
    {
        public bool TryGetGroundOffset(Vector3d feet, Vector3d up, out double offset)
        {
            offset = Radius - feet.Magnitude;
            return offset > -1.0;
        }

        public virtual Vector3d ResolvePenetration(Vector3d feet, Vector3d up, double height) => feet;
    }

    /// <summary>Esfera con una pared en el plano z = 3 que no se puede atravesar.</summary>
    private sealed class SphereWithWall : SphereGround
    {
        public override Vector3d ResolvePenetration(Vector3d feet, Vector3d up, double height) =>
            feet.Z > 3 ? new Vector3d(feet.X, feet.Y, 3) : feet;
    }

    private static readonly MotorSettings Settings = new MotorSettings();
    private static readonly SphereGround Ground = new SphereGround();

    private static MotorState Standing() => PlanetaryMotor.Step(
        MotorState.At(new Vector3d(0, Radius, 0), new Vector3d(0, 0, 1)), Idle(), Settings, Ground, Dt);

    private static MotorInput Idle() => new MotorInput(0, 0, Vector3d.Zero, false, false, false);

    private static MotorState Run(MotorState s, MotorInput input, int ticks)
    {
        for (var i = 0; i < ticks; i++)
        {
            s = PlanetaryMotor.Step(s, input, Settings, Ground, Dt);
        }

        return s;
    }

    [Fact]
    public void Quieto_sobre_la_superficie_queda_apoyado()
    {
        var s = Run(Standing(), Idle(), 60);

        Assert.True(s.Grounded);
        Assert.Equal(Radius, s.Position.Magnitude, 6);
    }

    [Fact]
    public void Caminar_avanza_a_la_velocidad_de_caminar_pegado_al_suelo()
    {
        var start = Standing();
        var forward = new MotorInput(0, 1, start.Forward, false, false, false);
        var s = Run(start, forward, 30);

        // Un segundo a 4,5 m/s: arco de 4,5 m sobre una esfera de 500 m.
        var arc = Radius * Math.Acos(Vector3d.Dot(start.Up, s.Up));
        Assert.Equal(Settings.WalkSpeed, arc, 2);
        Assert.Equal(Radius, s.Position.Magnitude, 6);
        Assert.True(s.Grounded);
    }

    [Fact]
    public void Dar_la_vuelta_entera_al_planeta_no_acumula_error_de_altura()
    {
        var s = Standing();
        var maxError = 0.0;
        var circumferenceTicks = (int)(2 * Math.PI * Radius / Settings.RunSpeed / Dt);
        for (var i = 0; i < circumferenceTicks; i++)
        {
            s = PlanetaryMotor.Step(s, new MotorInput(0, 1, s.Forward, true, false, false), Settings, Ground, Dt);
            maxError = Math.Max(maxError, Math.Abs(s.Position.Magnitude - Radius));
        }

        Assert.True(maxError < 1e-6, $"Error de altura {maxError}");
        // Vuelve cerca del punto de partida.
        Assert.True(Vector3d.Distance(s.Position, new Vector3d(0, Radius, 0)) < Settings.RunSpeed);
    }

    [Fact]
    public void Saltar_sube_y_vuelve_a_apoyarse()
    {
        var s = PlanetaryMotor.Step(Standing(), new MotorInput(0, 0, Vector3d.Zero, false, false, true), Settings, Ground, Dt);
        Assert.False(s.Grounded);

        var peak = 0.0;
        for (var i = 0; i < 60; i++)
        {
            s = PlanetaryMotor.Step(s, Idle(), Settings, Ground, Dt);
            peak = Math.Max(peak, s.Position.Magnitude - Radius);
        }

        // v²/2g = 25 / 19,62 ≈ 1,27 m, más ~0,1 m de la integración por ticks de 1/30 s.
        Assert.InRange(peak, 1.2, 1.4);
        Assert.True(s.Grounded);
        Assert.Equal(Radius, s.Position.Magnitude, 6);
    }

    [Fact]
    public void Mantener_el_salto_vuelve_a_saltar_al_tocar_el_suelo()
    {
        var jump = new MotorInput(0, 0, Vector3d.Zero, false, false, true);
        var s = Standing();
        var takeoffs = 0;
        var wasGrounded = true;
        for (var i = 0; i < 120; i++)
        {
            s = PlanetaryMotor.Step(s, jump, Settings, Ground, Dt);
            if (wasGrounded && !s.Grounded)
            {
                takeoffs++;
            }

            wasGrounded = s.Grounded;
        }

        // Cada salto dura ~1 s: en 4 s salta al menos 3 veces seguidas.
        Assert.True(takeoffs >= 3, $"Despegues: {takeoffs}");
    }

    [Fact]
    public void Agachado_no_salta_y_va_mas_lento()
    {
        var start = Standing();
        var s = Run(start, new MotorInput(0, 1, start.Forward, true, true, true), 30);

        Assert.True(s.Grounded);
        Assert.True(s.Crouching);
        var arc = Radius * Math.Acos(Vector3d.Dot(start.Up, s.Up));
        Assert.Equal(Settings.CrouchSpeed, arc, 2);
    }

    [Fact]
    public void En_el_aire_conserva_la_velocidad_y_no_hay_control()
    {
        var start = Standing();
        var s = PlanetaryMotor.Step(start, new MotorInput(0, 1, start.Forward, false, false, true), Settings, Ground, Dt);
        var speedAtTakeoff = s.HorizontalVelocity.Magnitude;

        // En el aire, pulsar hacia atrás no cambia la velocidad horizontal.
        s = PlanetaryMotor.Step(s, new MotorInput(0, -1, start.Forward, false, false, false), Settings, Ground, Dt);

        Assert.False(s.Grounded);
        Assert.Equal(speedAtTakeoff, s.HorizontalVelocity.Magnitude, 6);
        Assert.True(Vector3d.Dot(s.HorizontalVelocity, start.Forward) > 0);
    }

    [Theory]
    [InlineData(10, 0)]
    [InlineData(0, 1e9)]
    [InlineData(7, 7)]
    public void Una_entrada_exagerada_no_permite_ir_mas_rapido(double x, double y)
    {
        var start = Standing();
        var s = Run(start, new MotorInput(x, y, start.Forward, true, false, false), 30);

        var arc = Radius * Math.Acos(Vector3d.Dot(start.Up, s.Up));
        Assert.True(arc <= Settings.RunSpeed + 1e-6, $"Recorrió {arc} m en 1 s");
    }

    [Fact]
    public void Una_entrada_no_finita_se_ignora()
    {
        var start = Standing();
        var bad = new MotorInput(double.NaN, double.PositiveInfinity, new Vector3d(double.NaN, 0, 0), true, false, false);
        var s = Run(start, bad, 30);

        Assert.True(s.Position.IsFinite);
        Assert.Equal(start.Position, s.Position);
    }

    [Fact]
    public void Mirar_hacia_otro_lado_gira_el_cuerpo_sobre_la_tangente()
    {
        var start = Standing();
        var s = PlanetaryMotor.Step(start, new MotorInput(0, 0, new Vector3d(1, 5, 0), false, false, false), Settings, Ground, Dt);

        Assert.Equal(1, s.Forward.Magnitude, 9);
        Assert.Equal(0, Vector3d.Dot(s.Forward, s.Up), 9);
        Assert.True(s.Forward.X > 0.99);
    }

    [Fact]
    public void Una_pared_frena_al_personaje()
    {
        var world = new SphereWithWall();
        var s = PlanetaryMotor.Step(MotorState.At(new Vector3d(0, Radius, 0), new Vector3d(0, 0, 1)), Idle(), Settings, world, Dt);
        for (var i = 0; i < 60; i++)
        {
            s = PlanetaryMotor.Step(s, new MotorInput(0, 1, new Vector3d(0, 0, 1), false, false, false), Settings, world, Dt);
        }

        Assert.True(s.Position.Z <= 3 + 1e-3);
        Assert.True(s.Grounded);
    }

    [Fact]
    public void Es_determinista()
    {
        var input = new MotorInput(0.3, 1, new Vector3d(0.2, 0, 1), true, false, true);
        var a = Run(Standing(), input, 200);
        var b = Run(Standing(), input, 200);

        Assert.Equal(a.Position, b.Position);
        Assert.Equal(a.Forward, b.Forward);
        Assert.Equal(a.VerticalSpeed, b.VerticalSpeed);
    }

    /// <summary>Cono con el pico en +Y que baja con la pendiente dada (tangente).</summary>
    private sealed class Downhill : IMotorWorld
    {
        private readonly double _slope;

        public Downhill(double slope)
        {
            _slope = slope;
        }

        public bool TryGetGroundOffset(Vector3d feet, Vector3d up, out double offset)
        {
            var distance = Radius * Math.Acos(Math.Min(1, up.Y));
            offset = Radius - distance * _slope - feet.Magnitude;
            return offset > -0.5;
        }

        public Vector3d ResolvePenetration(Vector3d feet, Vector3d up, double height) => feet;
    }

    [Theory]
    [InlineData(0.4)]
    [InlineData(0.9)]
    public void Bajar_corriendo_una_pendiente_no_despega_del_suelo(double slope)
    {
        var world = new Downhill(slope);
        var s = PlanetaryMotor.Step(MotorState.At(new Vector3d(0, Radius, 0), new Vector3d(0, 0, 1)), Idle(), Settings, world, Dt);
        for (var i = 0; i < 90; i++)
        {
            s = PlanetaryMotor.Step(s, new MotorInput(0, 1, s.Forward, true, false, false), Settings, world, Dt);
            Assert.True(s.Grounded, $"Se despegó en el paso {i}");
        }
    }

    [Fact]
    public void Caer_por_un_borde_vertical_sigue_siendo_una_caida()
    {
        // Medio metro más abajo es un escalón, no una pendiente.
        var world = new Downhill(0);
        var above = MotorState.At(new Vector3d(0, Radius + 0.45, 0), new Vector3d(0, 0, 1));
        var grounded = new MotorState(above.Position, above.Forward, Vector3d.Zero, 0, true, false);

        var s = PlanetaryMotor.Step(grounded, new MotorInput(0, 1, above.Forward, true, false, false), Settings, world, Dt);

        Assert.False(s.Grounded);
    }
}
