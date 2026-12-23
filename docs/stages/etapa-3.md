# Etapa 3: personaje, daño por caída y minería manual

Estado: **aprobada por rama el 2026-12-23** ("perfecto, funciona todo bien"). 15 de 15 tests PlayMode.
Los valores de prueba de abajo siguen pendientes como diseño definitivo.

## Alcance
- La integridad del traje T1 (100 HP) es la salud (GDD §7). No se regenera sola.
- Daño por caída, calculado por el servidor con la velocidad de impacto.
- Sin integridad: estado herido 60 s, solo puede arrastrarse. Al agotarse el tiempo, o si elige morir, muere y pierde el
  material que lleva (GDD §6).
- Minería manual con la herramienta, apuntando a un yacimiento al alcance. Solo T1 y T2 (GDD §4); en este planeta hay T1.
- Panel provisional: integridad, material extraído, mira y cuenta atrás de herido.

Fuera de alcance, por orden del plan:
- Elegir la base donde reaparecer (etapa 5). Por ahora se reaparece en el punto de entrada, 3 s después de morir.
- Inventario en cuadrícula y refinadora de nave (etapa 6). Por ahora se cuentan las celdas del traje (18), con su límite por tier.
- Caja de muerte (fase 2), placas y kits (no existen todavía como objetos), revivir y melee (fase 5).

## Valores de prueba (pendientes en el GDD)
| Valor | Prueba | Efecto |
|---|---|---|
| Velocidad de impacto sin daño | 12 m/s | caer desde unos 7 m no lastima |
| Daño por cada m/s de más | 10 HP | caer desde unos 25 m vacía el traje T1 |
| Velocidad arrastrándose | 0,8 m/s | agachado son 2 m/s |
| Alcance de la herramienta | 3 m desde los ojos | hay que estar al lado de la roca |
| Ritmo de minería | 5 unidades cada 0,5 s | una pila de 1000 en 100 s |

Se cambian en el inspector, en el objeto *Reglas de supervivencia*. En `data/balance/character.json` siguen en `null`; cuando
rama decida uno, se escribe ahí y manda sobre el inspector.

## Cómo está hecho
- **Reglas** (`Astralware.Core.Characters` y `Astralware.Core.Mining`): `CharacterAuthority` junta movimiento, integridad y minería.
  La usan el servidor y la escena sin red, así que se comportan igual.
- **Qué manda el cliente**: teclas, dirección de la mirada y si usa la herramienta. El servidor calcula posición, daño, a qué
  yacimiento apunta (contra las mismas rocas que se ven) y cuánto extrae. El cliente nunca informa daño ni material.
- **Red**: estado e integridad viajan con la corrección de movimiento que ya recibía el dueño; el material, solo cuando cambia.
- **Datos de balance en Unity**: el editor lee `data/balance/`; cada build de Windows lleva una copia (`BalanceBuildStep`).
- Las escenas de las etapas 1 y 2 no cambian: las reglas se activan solo si la escena tiene `SurvivalWorld`.

## Cómo probarlo
- Un jugador: `Assets/Astralware/Scenes/Etapa3_Mineria.unity` y Play. Clic izquierdo mantenido mina; K muere estando herido.
- A la derecha del punto de entrada hay una rampa de 30 m, solo para probar caídas: el terreno no tiene acantilados.
- En red: `Etapa3_Mineria_Red.unity` o `unity/Builds/Etapa3/Astralware.exe` (mismos argumentos que 1b).
- Las escenas se crean con el menú *Astralware → Etapa 3*.

## Verificación
| Criterio | Resultado |
|---|---|
| El servidor valida movimiento y daño | cumple: en red, 2 clientes con bot minaron 100 unidades, cayeron, murieron y reaparecieron, 2 veces cada uno; integridad y material coinciden con el servidor |
| Saltar y correr no hacen daño; más altura, más daño | cumple en tests de reglas |
| No se mina de lejos, a través del suelo ni con mirada inválida | cumple en tests de reglas, en los 40 yacimientos |
| Minar y caerse con la física de Unity | cumple: 2 tests PlayMode; caída de 31 m, queda herido |
| Aprobado por rama | aprobado |

Prueba en red del 23/12/2026 en la PC de rama: 20 bots del servidor + 2 clientes con `-survivalbot`, 50 ms por sentido y 2 % de
pérdida. Tick del servidor 0,38 ms de media y 0,75 ms de p99; bajada 4,6 KB/s por cliente; corrección p99 0,01 cm. Las
correcciones de ~50 m son el traslado al reaparecer. También hubo tirones de ~1,5 m al quedar herido, porque el cliente seguía
corriendo hasta recibir el aviso; ahora anticipa el daño de su caída y, al repetir la prueba, la corrección en ese tramo
fue de 0,01 cm como máximo.

## Límites conocidos
- El daño usa la velocidad vertical: caer sobre una ladera empinada lastima igual que en llano.
- El traje no tiene todavía animación de minar ni de herido; los demás ven a un herido agachado.
- Otros jugadores no ven la integridad ajena.
