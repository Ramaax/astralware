# Etapa 4: nave básica

Estado: **en curso**. Modelo, vuelo y escena de un jugador hechos; falta la parte en red.

## Alcance de esta entrega
- Modelo de la nave básica T1 según `art/nave/referencia-nave-inicial.png` (DECISIONS #015): exterior, cabina, zona de carga, patas
  que se guardan y llamas. 20.710 triángulos, la mitad en el interior. 13,6 × 11,8 × 4,2 m, como dice la referencia.
- Subirse y bajarse con la nave posada, pilotar, cámara de primera y tercera persona, despegar y aterrizar a mano.
- Choque fuerte: la nave explota y mata a los ocupantes sin pasar por herido (GDD §4 y §6).

## Falta para cerrar la etapa
- Todo en red: posición coherente entre clientes, destrucción decidida por el servidor y 4 ocupantes en sus asientos. Las reglas de
  asientos ya existen y tienen tests; en la escena sin red solo sube el piloto.
- Atmósfera al entrar y salir. Hoy el cielo se oscurece con la altura (etapa 2), sin efecto propio.

Fuera de alcance, por orden del plan: solicitar la nave desde una base (etapa 5), combustible, inventario y refinadora de nave
(etapa 6), saltos, armas, integridad, reparación y caja de carga al explotar.

## Valores de prueba (pendientes en el GDD)
| Valor | Prueba | Efecto |
|---|---|---|
| Velocidad normal | 50 m/s | la vuelta al planeta de prueba tarda cerca de un minuto |
| Choque que la destruye | 15 m/s contra la superficie | bajar con Ctrl (10 m/s) nunca la rompe |
| Pendiente máxima para posarse | 30° | en laderas más empinadas no se posa |
| Ayuda de vuelo | completa hasta 150 m, nada desde 400 m | se nivela sola y sigue la curva del planeta |
| Reaparición de la nave | 5 s, en su lugar | solo para la prueba |

Los dos primeros se cambian en el inspector (`PlayerShip`) y tienen su campo en `data/balance/ships.json`, hoy en `null`. Los de
manejo están en `ShipSettings`.

## Cómo está hecho
- **Modelo**: `art/nave/build_ship.py` genera la malla y exporta el FBX y las paletas. Para cambiar la nave se edita ese archivo:
  `python build_ship.py --out ../../unity/Assets/Astralware/Art/Ship` (con `pip install bpy`, probado con 5.3.1).
- **Reglas** (`Astralware.Core.Ships`): `ShipMotor` simula el vuelo paso a paso sin Rigidbody, igual que `PlanetaryMotor`;
  `ShipAuthority` maneja asientos y destrucción. Los propulsores sostienen la nave: sin tocar los mandos, frena y queda quieta.
- **Unity** (`Scripts/Ships`): `PlayerShip` usa las mismas reglas que usará el servidor. El casco choca con 9 cajas.
- En Unity, *Astralware → Etapa 4 → Actualizar nave y crear escena* prepara importación, materiales, prefab y escena.

## Cómo probarlo
`Assets/Astralware/Scenes/Etapa4_Nave.unity` y Play. La nave está a unos 20 m, a la izquierda.

| Tecla | Acción |
|---|---|
| F | subir (al lado de la nave) y bajar (posada) |
| Espacio / Ctrl | subir y despegar / bajar y aterrizar |
| W / S, A / D | adelante y atrás, de costado |
| Ratón, Q / E | girar, inclinarse |
| V | cabina o tercera persona |
| Clic derecho mantenido | mirar alrededor |

## Verificación
| Criterio | Resultado |
|---|---|
| Se parece a la referencia y rama la aprueba | cumple: aprobada por rama el 2026-12-23 |
| Vuela, se nivela, aterriza y explota según las reglas | cumple: 15 tests de reglas |
| Lo mismo con la física de Unity | cumple: 19 de 19 tests PlayMode en la PC de rama (4 de la nave); rama la probó con teclado y ratón |
| Posición coherente entre clientes | falta |
| Destrucción autoritativa en red | falta |

## Límites conocidos
- El interior se ve desde el asiento del piloto, pero no se puede caminar por él.
- La nave atraviesa a los personajes: el GDD no dice qué pasa al atropellar.
- El personaje sentado no se ve desde afuera.
