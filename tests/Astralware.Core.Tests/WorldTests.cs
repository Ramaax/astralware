using Astralware.Core.Mathematics;
using Astralware.Core.World;
using Xunit;

namespace Astralware.Core.Tests;

public class FloatingOriginTests
{
    [Fact]
    public void Convierte_entre_mundo_y_local()
    {
        var origin = new FloatingOrigin(new Vector3d(1e7, 0, 0), 1000);
        var world = new Vector3d(1e7 + 12.5, 3, -4);

        Assert.Equal(new Vector3d(12.5, 3, -4), origin.ToLocal(world));
        Assert.Equal(world, origin.ToWorld(origin.ToLocal(world)));
    }

    [Fact]
    public void Recentra_solo_al_superar_el_umbral()
    {
        var origin = new FloatingOrigin(Vector3d.Zero, 1000);

        Assert.False(origin.ShouldRebase(new Vector3d(999, 0, 0)));
        Assert.True(origin.ShouldRebase(new Vector3d(600, 600, 600)));
    }

    [Fact]
    public void Recentrar_conserva_la_posicion_de_mundo()
    {
        var origin = new FloatingOrigin(new Vector3d(1e7, 0, 0), 1000);
        var focusLocal = new Vector3d(1500, -20, 30);
        var otherLocal = new Vector3d(1490, -18, 35);
        var focusWorld = origin.ToWorld(focusLocal);
        var otherWorld = origin.ToWorld(otherLocal);

        var shift = origin.Rebase(focusLocal);

        Assert.Equal(1, origin.RebaseCount);
        Assert.Equal(Vector3d.Zero, origin.ToLocal(focusWorld));
        Assert.Equal(otherLocal - shift, origin.ToLocal(otherWorld));
    }

    [Fact]
    public void A_diez_mil_km_las_coordenadas_locales_mantienen_precision_submilimetrica()
    {
        // A 1e7 m un float tiene ~1 m de resolución; con origen flotante la posición local es pequeña.
        var origin = new FloatingOrigin(new Vector3d(1e7, 2e6, -3e6), 1000);
        var world = origin.Origin + new Vector3d(123.4567, 0.0001, 999.9);

        var local = origin.ToLocal(world);
        var asFloat = new Vector3d((float)local.X, (float)local.Y, (float)local.Z);

        Assert.True(Vector3d.Distance(asFloat, local) < 1e-4);
        Assert.True((float)world.X != (float)(world.X + 0.1), "Sin origen flotante, 10 cm se pierden en float");
    }
}

public class RadialGravityTests
{
    private readonly RadialGravity _gravity = new(new Vector3d(1e7, 0, 0), 9.81);

    [Fact]
    public void Apunta_al_centro_en_cualquier_punto()
    {
        var p = _gravity.Center + new Vector3d(0, 0, -500);
        var a = _gravity.AccelerationAt(p);

        Assert.Equal(0, a.X, 9);
        Assert.Equal(0, a.Y, 9);
        Assert.Equal(9.81, a.Z, 9);
    }

    [Fact]
    public void La_intensidad_no_depende_de_la_distancia()
    {
        var near = _gravity.AccelerationAt(_gravity.Center + new Vector3d(100, 0, 0)).Magnitude;
        var far = _gravity.AccelerationAt(_gravity.Center + new Vector3d(0, 5000, 0)).Magnitude;

        Assert.Equal(near, far, 9);
    }

    [Fact]
    public void Calcula_la_altura_sobre_la_superficie()
    {
        Assert.Equal(2.5, _gravity.AltitudeAt(_gravity.Center + new Vector3d(0, 502.5, 0), 500), 9);
    }
}
