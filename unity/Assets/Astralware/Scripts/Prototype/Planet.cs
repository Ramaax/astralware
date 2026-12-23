#nullable enable

<<<<<<< HEAD
using Astralware.Core.Mining;
=======
>>>>>>> origin/main
using Astralware.Core.World;
using UnityEngine;

namespace Astralware.Game.Prototype
{
    /// <summary>Planeta sobre el que se mueven los personajes. Su centro es la posición del objeto y no gira.</summary>
    public abstract class Planet : MonoBehaviour
    {
        /// <summary>Radio de referencia en metros.</summary>
        public abstract float Radius { get; }

        /// <summary>Gravedad en m/s². Es la misma en todos los planetas (GDD §4); la intensidad está pendiente.</summary>
        public abstract float Gravity { get; }

<<<<<<< HEAD
        /// <summary>Yacimientos que se pueden minar, o null si el planeta no tiene.</summary>
        public virtual IMiningWorld? Deposits => null;

=======
>>>>>>> origin/main
        /// <summary>Distancia del centro al suelo en una dirección local.</summary>
        public abstract float SurfaceRadiusAt(Vector3 direction);

        /// <summary>Dirección "arriba" en un punto local de Unity.</summary>
        public Vector3 UpAt(Vector3 position)
        {
            var gravityModel = new RadialGravity(transform.position.ToDouble(), Gravity);
            return gravityModel.UpAt(position.ToDouble()).ToUnity();
        }

        /// <summary>Altura sobre el suelo de un punto local de Unity.</summary>
        public float AltitudeAt(Vector3 position)
        {
            var fromCenter = position - transform.position;
            return fromCenter.magnitude - SurfaceRadiusAt(fromCenter);
        }
    }
}
