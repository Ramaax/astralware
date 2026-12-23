#nullable enable

using System;
using System.Collections.Generic;
using Astralware.Core.Mathematics;
using Astralware.Core.Planets;

namespace Astralware.Core.Mining
{
    /// <summary>
    /// Busca a qué yacimiento se apunta, contra las mismas rocas que se ven. No depende de la física del motor: el servidor
    /// lo resuelve con sus propios datos.
    /// </summary>
    public static class DepositRaycast
    {
        /// <summary>Yacimiento más cercano sobre el rayo, o null. El suelo tapa lo que está enterrado.</summary>
        public static ResourceDeposit? Find(PlanetSurface surface, IReadOnlyList<ResourceDeposit> deposits, Vector3d origin, Vector3d direction, double reach)
        {
            var ray = direction.Normalized;
            if (!origin.IsFinite || !ray.IsFinite || ray == Vector3d.Zero)
            {
                return null;
            }

            ResourceDeposit? best = null;
            var distance = reach;
            foreach (var deposit in deposits)
            {
                if (Vector3d.Distance(origin, deposit.Position) > reach + deposit.BoundingRadius)
                {
                    continue;
                }

                foreach (var rock in deposit.Rocks)
                {
                    for (var i = 0; i < rock.Triangles.Count; i += 3)
                    {
                        if (Hit(origin, ray, rock.Vertices[rock.Triangles[i]], rock.Vertices[rock.Triangles[i + 1]],
                                rock.Vertices[rock.Triangles[i + 2]], out var t) && t <= distance)
                        {
                            distance = t;
                            best = deposit;
                        }
                    }
                }
            }

            if (best == null)
            {
                return null;
            }

            var point = origin + ray * distance;
            return point.Magnitude >= surface.PointAt(point).Magnitude ? best : null;
        }

        // Möller-Trumbore, por las dos caras.
        private static bool Hit(Vector3d origin, Vector3d ray, Vector3d a, Vector3d b, Vector3d c, out double t)
        {
            t = 0;
            var ab = b - a;
            var ac = c - a;
            var p = Vector3d.Cross(ray, ac);
            var determinant = Vector3d.Dot(ab, p);
            if (Math.Abs(determinant) < 1e-12)
            {
                return false;
            }

            var toOrigin = origin - a;
            var u = Vector3d.Dot(toOrigin, p) / determinant;
            if (u < 0 || u > 1)
            {
                return false;
            }

            var q = Vector3d.Cross(toOrigin, ab);
            var v = Vector3d.Dot(ray, q) / determinant;
            if (v < 0 || u + v > 1)
            {
                return false;
            }

            t = Vector3d.Dot(ac, q) / determinant;
            return t >= 0;
        }
    }
}
