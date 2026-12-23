# Traje T1: modelo y movimientos

Estado: **modelo y animaciones aprobados por rama el 2026-12-23** ("me convence todo"). Adelanta la parte visual de la etapa 3 a pedido de rama (22/12/2026). No incluye salud, placas ni daño.

## Alcance
- Modelo del traje T1 según `art/traje/referencia-t1.png` (DECISIONS #013): 6.524 triángulos, 22 huesos, un solo material.
- 18 animaciones en el sitio: quieto, caminar, correr y caminar agachado en cuatro direcciones, agachado quieto, tres de aire y
  aterrizar. Son los movimientos del GDD §6 que ya tiene `PlanetaryMotor`.
- El traje reemplaza a la cápsula del jugador en red. El dueño no lo ve (primera persona).

## Cómo está hecho
- `art/traje/build_suit.py` genera la malla, el esqueleto y las animaciones, y exporta el FBX y las paletas. Para cambiar el
  modelo se edita ese archivo, no el FBX:
  `python build_suit.py --out ../../unity/Assets/Astralware/Art/Suit` (con `pip install bpy`, probado con 5.3.1).
- En Unity, *Astralware → Traje → Actualizar traje T1 y ponerlo en el jugador* prepara importación, material, Animator y prefabs.
- Las velocidades de las animaciones son las de `MotorSettings` (4,5 / 7,5 / 2 m/s). Si cambian, hay que cambiarlas también en
  `build_suit.py` y regenerar, o los pies patinan.
- Caminar y correr se rehicieron el 22/12/2026 porque rama vio rara la postura: el cuerpo se inclina en bloque, los brazos van más
  bajos y la zancada empuja hacia atrás. A 4,5 m/s la animación de caminar es un trote, porque a esa velocidad no se camina.
- `SuitAnimator` solo presenta: la posición la sigue decidiendo el motor. Para los demás jugadores, la velocidad se calcula entre
  instantáneas; "en el aire" usa un bit libre de la instantánea, así que no aumenta el ancho de banda.

## Verificación
| Criterio | Resultado |
|---|---|
| El modelo se parece a la referencia y rama lo aprueba | aprobado, también la postura nueva |
| Mide 1,8 m de pie y los pies apoyan en el suelo | cumple en el visor (1,78 m quieto) |
| Compila en Unity y pasan los tests PlayMode | cumple: 8 de 8 |
| Los demás jugadores se ven con el traje y animados en la prueba de red | cumple con 20 bots: corren, trotan y saltan; los pies se deslizan 0,1 a 0,2 m/s al apoyar |
| No aumenta el uso de red | 4,4 KB/s por cliente (4,5 con la cápsula) |

## Límites conocidos
- CPU del cliente: 208 % de un núcleo contra 167 % con la cápsula, con 20 bots, una corrida de cada uno y sin límite de FPS. Es
  orientativo: repetir antes de llenar la escena de jugadores.
- Agacharse, ir de costado y hacia atrás no se vieron en la partida, porque los bots no lo hacen. Agacharse tiene test automático.
- Agachado, el casco llega a 1,17 m y el cuerpo de colisión mide 1,1 m.
- Faltan los movimientos de sistemas que aún no existen: herido, minería, melee, armas y curarse.
- La inclinación de la mirada de los demás jugadores no viaja por la red: el casco mira siempre al frente.
