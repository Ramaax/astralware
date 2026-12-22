using Astralware.Core.Mathematics;
using Astralware.Core.Planets;
using Xunit;

namespace Astralware.Core.Tests;

public class IcosphereBuilderTests
{
    [Theory]
    [InlineData(0, 12, 20)]
    [InlineData(1, 42, 80)]
    [InlineData(6, 40962, 81920)]
    public void Tiene_los_vertices_y_triangulos_esperados(int level, int vertices, int triangles)
    {
        var mesh = IcosphereBuilder.Build(level);

        Assert.Equal(vertices, mesh.Vertices.Count);
        Assert.Equal(triangles * 3, mesh.Triangles.Count);
    }

    [Fact]
    public void Todos_los_vertices_estan_en_la_esfera_unitaria()
    {
        var mesh = IcosphereBuilder.Build(4);
        Assert.All(mesh.Vertices, v => Assert.Equal(1.0, v.Magnitude, 12));
    }

    [Fact]
    public void Es_determinista()
    {
        var a = IcosphereBuilder.Build(5);
        var b = IcosphereBuilder.Build(5);

        Assert.Equal(a.Vertices, b.Vertices);
        Assert.Equal(a.Triangles, b.Triangles);
    }

    [Fact]
    public void Los_triangulos_miran_hacia_afuera()
    {
        // Unity (mano izquierda) toma como normal de la cara frontal Cross(b - a, c - a):
        // debe apuntar hacia fuera de la esfera.
        var mesh = IcosphereBuilder.Build(2);
        for (var i = 0; i < mesh.Triangles.Count; i += 3)
        {
            var a = mesh.Vertices[mesh.Triangles[i]];
            var b = mesh.Vertices[mesh.Triangles[i + 1]];
            var c = mesh.Vertices[mesh.Triangles[i + 2]];
            var normal = Cross(b - a, c - a);
            var centroid = (a + b + c) / 3.0;
            Assert.True(Vector3d.Dot(normal, centroid) > 0, $"Triángulo {i / 3} mira hacia dentro");
        }
    }

    [Fact]
    public void Con_nivel_6_y_radio_500_la_superficie_se_desvia_menos_de_5_cm_de_la_esfera()
    {
        var mesh = IcosphereBuilder.Build(6);
        var maxDeviation = 0.0;
        for (var i = 0; i < mesh.Triangles.Count; i += 3)
        {
            var centroid = (mesh.Vertices[mesh.Triangles[i]] + mesh.Vertices[mesh.Triangles[i + 1]] + mesh.Vertices[mesh.Triangles[i + 2]]) / 3.0;
            maxDeviation = Math.Max(maxDeviation, 1.0 - centroid.Magnitude);
        }

        Assert.True(maxDeviation * 500 < 0.05, $"Desviación {maxDeviation * 500:F3} m");
    }

    private static Vector3d Cross(Vector3d a, Vector3d b) =>
        new(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);
}
