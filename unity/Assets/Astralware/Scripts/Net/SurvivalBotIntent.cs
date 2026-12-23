#nullable enable

using System.Linq;
using Astralware.Core.Characters;
using Astralware.Game.Prototype;
using Astralware.Game.Survival;
using UnityEngine;

namespace Astralware.Game.Net
{
    /// <summary>
    /// Bot para verificar la etapa 3 en red: mina el yacimiento más cercano, se tira de la rampa, se rinde y reaparece.
    /// Escribe en el log lo que ve el cliente, para compararlo con lo que decidió el servidor.
    /// </summary>
    public sealed class SurvivalBotIntent : IPlayerIntent
    {
        private const float MiningSeconds = 10f;
        private const float DownedSeconds = 3f;

        private readonly NetworkedPlayer _player;
        private Vector3 _deposit;
        private Vector3[]? _route;
        private int _next;
        private float _mined;
        private float _downed;
        private CharacterCondition _condition;

        /// <summary>Crea el bot para el jugador local.</summary>
        public SurvivalBotIntent(NetworkedPlayer player)
        {
            _player = player;
        }

        /// <inheritdoc />
        public IntentFrame Read(float deltaTime)
        {
            if (_route == null)
            {
                FindRoute();
            }

            if (_player.Condition != _condition)
            {
                _condition = _player.Condition;
                Debug.Log($"[3] Cliente: paso a {_condition}, integridad {_player.Integrity}, material {_player.LoadItems.Sum(i => i.Units)}");
                if (_condition == CharacterCondition.Active)
                {
                    _next = 0;
                    _mined = 0f;
                    _downed = 0f;
                }
            }

            if (_condition != CharacterCondition.Active)
            {
                var before = _downed;
                _downed += deltaTime;
                return new IntentFrame { GiveUp = before < DownedSeconds && _downed >= DownedSeconds };
            }

            if (_mined < MiningSeconds)
            {
                var inReach = _player.FindTarget() != null;
                _mined += inReach ? deltaTime : 0f;
                return new IntentFrame { Move = inReach ? Vector2.zero : Vector2.up, LookDelta = Turn(_deposit, deltaTime), Mine = true };
            }

            if (_next < _route!.Length && SurvivalTestWorld.HasReached(_player.transform, _route[_next]))
            {
                _next++;
            }

            // Pasada la punta, sigue derecho y cae.
            return new IntentFrame { Move = Vector2.up, LookDelta = _next < _route.Length ? Turn(_route[_next], deltaTime) : Vector2.zero };
        }

        private void FindRoute()
        {
            _route = SurvivalTestWorld.RampRoute(GameObject.Find(SurvivalTestWorld.RampName).transform);
            var planet = Object.FindAnyObjectByType<Planets.RockyPlanetBody>();
            _deposit = planet.Data.Deposits
                .Select(d => planet.transform.position + d.Position.ToUnity())
                .OrderBy(p => Vector3.Distance(p, _player.transform.position))
                .First();
        }

        // Gira de a poco: el cuerpo se actualiza por tick y corregir todo el ángulo en cada fotograma lo haría oscilar.
        private Vector2 Turn(Vector3 target, float deltaTime) =>
            new Vector2(SurvivalTestWorld.TurnTowards(_player.transform, target) * Mathf.Min(1f, deltaTime * 5f) * 10f, 0f);
    }
}
