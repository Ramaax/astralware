using System;
using System.Collections.Generic;
using System.Linq;
using Astralware.Core.Mathematics;
using Astralware.Core.Movement;
using Astralware.Core.Planets;
using Xunit;

namespace Astralware.Core.Tests;

/// <summary>Planeta generado una sola vez para todos los tests que solo lo leen.</summary>
public sealed class RockyPlanetFixture
{
    public RockyPlanet Planet { get; } = RockyPlanetTests.Generate(seed: 1, subdivisions: 7);
}

public class RockyPlanetTests : IClassFixture<RockyPlanetFixture>
{
    private const double Radius = 500;
    private static readonly string[] Materials = { "iron", "aluminium", "sulfur" };

    private readonly RockyPlanet _planet;

    public RockyPlanetTests(RockyPlanetFixture fixture)
    {
        _planet = fixture.Planet;
    }

    internal static RockyPlanet Generate(ulong seed, int subdivisions, int deposits = 40) => RockyPlanet.Generate(
        seed, Radius, subdivisions, new RockyTerrainSettings(), new[] { new DepositRequest(1, deposits, Materials) });

    [Fact]
    public void La_misma_semilla_da_exactamente_el_mismo_planeta()
    {
        var a = Generate(7, 5);
        var b = Generate(7, 5);

        Assert.Equal(a.Surface.Vertices, b.Surface.Vertices);
        Assert.Equal(a.Deposits.Select(d => d.Position), b.Deposits.Select(d => d.Position));
        Assert.Equal(a.Fingerprint, b.Fingerprint);
    }

    [Fact]
    public void Otra_semilla_da_otro_planeta()
    {
        Assert.NotEqual(Generate(7, 5).Fingerprint, Generate(8, 5).Fingerprint);
    }

    [Fact]
    public void La_huella_es_la_misma_en_cualquier_equipo()
    {
        // Valor fijo: el mismo que comprueba el test de Unity (Mono en Windows). Si cambia a propósito la forma del planeta,
        // hay que actualizar los dos.
        Assert.Equal(GoldenFingerprint, _planet.Fingerprint.ToString("X16"));
    }

    private const string GoldenFingerprint = "F632B6348274D55A";

    [Fact]
    public void Se_puede_caminar_por_todo_el_planeta_sin_paredes()
    {
        var steepest = Enumerable.Range(0, _planet.Surface.TriangleCount).Min(_planet.Surface.SlopeCosine);
        var degrees = Math.Acos(steepest) * 180 / Math.PI;
        Assert.True(degrees < 55, $"Pendiente máxima {degrees:F1}°");
    }

    [Fact]
    public void El_punto_de_la_superficie_cae_dentro_de_su_triangulo()
    {
        var random = new DeterministicRandom(3);
        var surface = _planet.Surface;
        for (var i = 0; i < 5000; i++)
        {
            var direction = random.NextDirection();
            var point = surface.PointAt(direction);
            var t = surface.TriangleAt(direction) * 3;
            var a = surface.Vertices[surface.Triangles[t]];
            var b = surface.Vertices[surface.Triangles[t + 1]];
            var c = surface.Vertices[surface.Triangles[t + 2]];
            var n = Vector3d.Cross(b - a, c - a);
            var area = n.Magnitude;
            var u = Vector3d.Dot(Vector3d.Cross(b - a, point - a), n) / area / area;
            var v = Vector3d.Dot(Vector3d.Cross(c - b, point - b), n) / area / area;
            var w = Vector3d.Dot(Vector3d.Cross(a - c, point - c), n) / area / area;

            Assert.True(Math.Min(u, Math.Min(v, w)) > -1e-6, $"Punto {i} fuera del triángulo");
            Assert.InRange(point.Magnitude, surface.MinRadius - 0.1, surface.MaxRadius + 0.1);
        }
    }

    [Fact]
    public void Tiene_los_yacimientos_pedidos_repartidos_por_igual_entre_materiales()
    {
        Assert.Equal(40, _planet.Deposits.Count);
        Assert.Equal(Enumerable.Range(0, 40), _planet.Deposits.Select(d => d.Id));
        Assert.All(_planet.Deposits, d => Assert.Equal(1, d.Tier));
        Assert.Equal(new[] { 14, 13, 13 }, Materials.Select(m => _planet.Deposits.Count(d => d.Material == m)));
    }

    [Fact]
    public void Los_yacimientos_estan_en_el_suelo_separados_y_a_la_vista()
    {
        foreach (var deposit in _planet.Deposits)
        {
            Assert.Equal(_planet.Surface.PointAt(deposit.Position).Magnitude, deposit.Position.Magnitude, 6);
            var top = deposit.Rocks.SelectMany(r => r.Vertices).Max(v => v.Magnitude - _planet.Surface.PointAt(v).Magnitude);
            Assert.True(top > 2, $"El yacimiento {deposit.Id} asoma {top:F1} m");
            foreach (var rock in deposit.Rocks)
            {
                Assert.True(rock.Vertices.Min(v => v.Magnitude - _planet.Surface.PointAt(v).Magnitude) < 0, "Hay una roca en el aire");
            }

            Assert.All(_planet.Deposits.Where(o => o.Id != deposit.Id),
                o => Assert.True(Vector3d.Distance(o.Position, deposit.Position) >= DepositPlacer.MinSeparation));
        }
    }

    [Fact]
    public void Agregar_un_tier_no_mueve_los_yacimientos_del_anterior()
    {
        var t1 = new DepositRequest(1, 10, Materials);
        var alone = RockyPlanet.Generate(5, Radius, 5, new RockyTerrainSettings(), new[] { t1 });
        var both = RockyPlanet.Generate(5, Radius, 5, new RockyTerrainSettings(), new[] { t1, new DepositRequest(2, 5, new[] { "titanium" }) });

        Assert.Equal(alone.Deposits.Select(d => d.Position), both.Deposits.Take(10).Select(d => d.Position));
        Assert.Equal(15, both.Deposits.Count);
    }

    [Fact]
    public void Si_no_hay_lugar_para_los_yacimientos_avisa()
    {
        Assert.Throws<InvalidOperationException>(() => RockyPlanet.Generate(
            1, 30, 3, new RockyTerrainSettings { PlainsHeight = 0, RidgeHeight = 0 }, new[] { new DepositRequest(1, 200, Materials) }));
    }

    /// <summary>Suelo del planeta rocoso, sin cápsula de choque.</summary>
    private sealed class SurfaceGround : IMotorWorld
    {
        private readonly PlanetSurface _surface;

        public SurfaceGround(PlanetSurface surface)
        {
            _surface = surface;
        }

        public bool TryGetGroundOffset(Vector3d feet, Vector3d up, out double offset)
        {
            offset = _surface.PointAt(feet).Magnitude - feet.Magnitude;
            return offset > -0.5;
        }

        public Vector3d ResolvePenetration(Vector3d feet, Vector3d up, double height) => feet;
    }

    [Fact]
    public void Correr_por_el_terreno_no_despega_del_suelo()
    {
        var settings = new MotorSettings();
        var ground = new SurfaceGround(_planet.Surface);
        var random = new DeterministicRandom(11);
        var airborne = 0;
        const int runs = 40;
        const int ticks = 900;
        for (var run = 0; run < runs; run++)
        {
            var state = MotorState.At(_planet.Surface.PointAt(random.NextDirection()), random.NextDirection());
            state = PlanetaryMotor.Step(state, new MotorInput(0, 0, state.Forward, false, false, false), settings, ground, 1.0 / 30);
            for (var i = 0; i < ticks; i++)
            {
                state = PlanetaryMotor.Step(state, new MotorInput(0, 1, state.Forward, true, false, false), settings, ground, 1.0 / 30);
                airborne += state.Grounded ? 0 : 1;
            }
        }

        // Alguna cresta filosa puede despegar un instante; lo normal es ir siempre apoyado.
        Assert.True(airborne < runs * ticks * 0.002, $"{airborne} de {runs * ticks} pasos en el aire");
    }
}
