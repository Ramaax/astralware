# Etapa 1: prueba técnica

Estado: **cerrada el 2026-12-22** por rama, con un pendiente técnico anotado (ver "Cierre"). Rama `etapa-1-prueba-tecnica`.

Objetivo: comprobar antes de construir contenido que el motor y la red aguantan lo que pide el GDD (§23, §24):
caminar sobre planetas esféricos, precisión a distancias de sistema estelar y servidor autoritativo con muchos jugadores.
Nada de esta etapa es contenido final: escenas, tamaños y valores son de prueba.

## Subetapas

| Paso | Contenido | Verificación |
|---|---|---|
| 1a | Gravedad radial y personaje en primera persona sobre una esfera de prueba; origen flotante. Un jugador, sin red. | Se camina alrededor de la esfera completa sin saltos ni temblores; a 10.000 km del origen la cámara no tiembla. |
| 1b | Servidor dedicado (build headless de Windows) y 2 clientes con FishNet. Movimiento autoritativo con predicción de cliente sobre la esfera. | Los dos clientes se ven moverse con fluidez; el servidor rechaza posiciones imposibles; con 100 ms de RTT y 2 % de pérdida simulados no hay correcciones visibles al caminar normal. |
| 1c | Misma escena con Netcode for GameObjects 3.2 + GhostObjects (predicción, lanzada el 5/11/2026 como primera iteración). | Misma verificación que 1b; se anota lo que falta o falla. |
| 1d | Prueba de carga: tantos clientes headless reales como permita el PC de rama (objetivo ≥ 20) más jugadores simulados en el servidor hasta 100 entidades. | Umbrales de la tabla siguiente. |
| 1e | Elección de librería de red registrada en DECISIONS.md con las mediciones. | — |

## Umbrales propuestos (a confirmar con rama)

| Medida | Umbral |
|---|---|
| Tick del servidor | 30 Hz |
| Tiempo de tick del servidor con 100 entidades | media ≤ 10 ms, p99 ≤ 25 ms (presupuesto: 33 ms) |
| Ancho de banda de bajada por cliente | media ≤ 8 KB/s con jugadores repartidos; ≤ 25 KB/s con todos a la vista |
| Precisión | sin temblor visible a 10.000 km del origen (error de posición en cámara < 0,1 mm) |
| Sensación de juego | con 100 ms de RTT y 2 % de pérdida, correcciones del propio movimiento < 10 cm al caminar |

## Límites de esta prueba
- 100 clientes reales no caben en un solo PC: la cifra se completa con jugadores simulados en el servidor.
  La prueba con 100 clientes reales en máquinas en la nube queda para la fase 6 del GDD (pruebas de carga).
- Servidor de Windows para la prueba local; la build de Linux se valida cuando se instale el módulo
  "Linux Dedicated Server Build Support" en Unity Hub.
- Los radios de planeta son de prueba: el tamaño real está pendiente en el GDD (§4, [P]).
- FishNet Pro (lag compensation, Network LOD) es de pago; no hace falta en esta etapa. Se decidirá antes del combate (fase 5).

## 1a: cómo probarlo
- Escena: `Assets/Astralware/Scenes/Prueba1a_Esfera.unity`, generada con el menú
  *Astralware → Prueba técnica → Crear escena 1a (esfera)* (o `-executeMethod Astralware.Game.Editor.PrototypeSceneBuilder.BuildSphereTest`).
- Planeta de prueba: icosfera de nivel 6 (81.920 triángulos), radio 500 m, centro a 10.000 km del origen del sistema.
- Controles: WASD, ratón, Shift correr, Ctrl o C agacharse, Espacio saltar, Esc libera el cursor.
- Tests automáticos (PlayMode): aterrizar y quedarse en el suelo; caminar ~1,5 km a 10.000 km del origen con recentrado,
  sin despegarse ni hundirse más de 10 cm; saltar y volver al suelo.
- Código compartido en la biblioteca de reglas: `Vector3d`, `FloatingOrigin`, `RadialGravity`, `IcosphereBuilder` (con tests xUnit).

## 1b: servidor y 2 clientes con FishNet 4.7.5
Estado: **verificada**. rama la probó con dos ventanas y red simulada mala (21/12/2026): "funcionan bien".

- **Arquitectura**: el movimiento está en la biblioteca de reglas (`Astralware.Core.Movement.PlanetaryMotor`, 14 tests xUnit),
  determinista y sin Rigidbody (DECISIONS #011). La prueba 1a usa el mismo motor.
- **Red**: `NetworkedPlayer` (FishNet, predicción v2). El cliente envía solo su entrada (movimiento, mirada, correr, agacharse,
  salto); el servidor ejecuta el motor y devuelve el estado. El cliente predice con el mismo motor y reconcilia.
  Las entradas se sanean en el servidor (`MotorInput.Sanitized`): no se puede ir más rápido mandando valores grandes
  ni romper la simulación con valores no finitos. El servidor nunca acepta una posición del cliente.
- **Escena**: `Assets/Astralware/Scenes/Prueba1b_Red.unity`, menú *Astralware → Prueba técnica → Crear escena 1b*.
  Planeta en el origen de la escena (el servidor simula cada planeta en coordenadas locales).
- **Build**: menú *Crear escena 1b y build de Windows* (o `-executeMethod Astralware.Game.Editor.NetTestBuilder.BuildAll`),
  sale en `unity/Builds/Prueba1b/Astralware.exe`. Es una build de desarrollo: la simulación de latencia de FishNet solo
  funciona en ellas. Servidor sin ventana: `Astralware.exe -batchmode -nographics -server` (no hace falta el módulo
  Dedicated Server para la prueba local).
- **Argumentos**: `-server`, `-client`, `-address IP`, `-port N` (7770), `-bot`, `-seed N`, `-lat MS` (por sentido),
  `-loss F` (0.02 = 2 %), `-duration S` (cierra y escribe el resumen). Sin argumentos, botones en pantalla.
- **Mediciones** (líneas `[1b]` en el log): correcciones de la predicción del jugador local (media, p99, máx), RTT,
  bajada por cliente, subida total y tiempo de tick del servidor.
- **FishNet incluido en el repositorio** como paquete embebido (`unity/Packages/com.firstgeargames.fishnet`, copia del
  tag 4.7.5 sin la carpeta Demos; licencia Apache-2.0 en su `LICENSE.txt`). Unity no necesita Git para bajarlo y la versión queda fija.
- Los jugadores no chocan entre sí (el GDD no lo define para esta etapa); sí chocan con los marcadores.

### Primera medición (21/12/2026, PC de rama, todo en la misma máquina)
Servidor sin ventana + 2 clientes bot sin ventana, ~60 s con red simulada y ~30 s sin ella. Sin errores ni excepciones.

| | Red simulada (50 ms por sentido, 2 % de pérdida) | Red local |
|---|---|---|
| RTT medio | 142 ms | 2 y 5 ms |
| Corrección media del propio movimiento | 0,05 y 0,06 cm | 0,05 y 0,04 cm |
| Corrección máxima | 50 y 25 cm (solo al aparecer) | 25 y 25 cm (solo al aparecer) |
| Bajada por cliente | 5,3 y 4,9 KB/s | 5,5 y 5,4 KB/s |
| Tick del servidor (2 jugadores) | media 0,10 ms, p99 0,12 ms, máx 44 ms | media 0,13 ms, p99 0,13 ms, máx 45 ms |

Pendiente de esta medición: comprobar que los bots se movían (se añadió la distancia recorrida al resumen), separar
las correcciones de la aparición (resumen "tras la aparición") y ver de dónde sale el tick máximo de ~44 ms (probablemente
el primer tick o la aparición). El firewall de Windows tiene reglas que bloquean `astralware.exe` en redes públicas:
no afecta a la prueba en una sola PC; para conectar otra computadora rama tendrá que permitirlo.

### Medición final de 1b (tras los ajustes de aparición y medición)
Servidor sin ventana + 2 clientes bot, ~62 s, 50 ms por sentido y 2 % de pérdida simulados. Sin errores.

| Medida | Cliente 1 | Cliente 2 | Umbral |
|---|---|---|---|
| RTT medio | 134 ms | 135 ms | (prueba con ≥ 100 ms) |
| Corrección del propio movimiento tras aparecer: media / p99 / máx | 0,001 / 0,003 / 0,00 cm | 0,001 / 0,003 / 0,00 cm | < 10 cm |
| Corrección al aparecer | 0,00 cm | 0,00 cm | — |
| Distancia recorrida por el bot | 405 m | 384 m | (comprueba que se movía) |
| Bajada por cliente | 5,2 KB/s | 5,3 KB/s | ≤ 8 KB/s |

Servidor: tick medio 0,10 ms, p99 0,15 ms; máximo ~48 ms solo en los primeros segundos (conexión de los clientes).
La carga real se mide en 1d.

## 1c: misma prueba con Unity Netcode 7.3 (GhostObjects)
Estado: **verificada** en el PC de rama (importación 112 s, build 220 s). Comparación final abajo.

- **Versión**: Unity Netcode (`com.unity.netcode`, antes Netcode for Entities) **7.3.0**, publicada el 6/12/2026, en lugar
  de la 7.2.0/NGO 3.2 del plan: es la última y corrige errores de GhostObjects. NGO 3.2 solo hace falta para mezclar con
  NetworkObjects, que esta prueba no usa.
- **Proyecto aparte**: `prototypes/netcode-1c/` (ver su README). Unity Netcode trae Entities y Burst y arranca sus mundos
  automáticamente; separado no toca el proyecto principal y se puede borrar si se elige FishNet.
- **Mismo motor** (`PlanetaryMotor`), mismo planeta, mismos marcadores, mismos bots, 30 ticks por segundo, predicción solo
  en el dueño (los demás interpolados), como en 1b.
- **Medición equivalente**: corrección = cuánto cambia la predicción de un tick al repetirla tras recibir el estado del
  servidor. El ancho de banda no se mide por API (Unity Netcode lo muestra en su Profiler). En el servidor se mide el trabajo
  por fotograma, que incluye la simulación de Unity Netcode.
- **Red simulada**: solo en el cliente y en builds de desarrollo, con `--loadNetworkSimulatorJsonFile`.
- Limitaciones anunciadas por Unity para GhostObjects (primera iteración): sin API de relevancia propia (área de interés)
  más allá de la de ECS, sin suavizado de errores de predicción, sin objetos colocados en escena, sin pooling.

### Medición preliminar 1c frente a 1b (21/12/2026, misma PC, servidor + 2 bots, 65 s)

| | 1c red local | 1c red simulada | 1b (FishNet) local | 1b (FishNet) simulada |
|---|---|---|---|---|
| RTT medio | 22 ms | 126 ms | 2-5 ms | 137-144 ms |
| Corrección media / máx. tras aparecer | 0,05 / 0,14 cm | 0,05 / 0,14 cm | 0,001 / 0,00 cm | 0,001 / 0,01 cm |
| Distancia recorrida por bot | ~400 m | ~400 m | ~400 m | ~400 m |
| CPU del servidor (% de un núcleo) | 6,9 % | 8,4 % | 18,2 % | 18,6 % |
| Memoria del servidor (en uso) | 300 MB | 301 MB | 215 MB | 215 MB |

Notas: las correcciones de las dos son imperceptibles (umbral 10 cm). La CPU de los clientes 1c (~175 %) se debía a que
corrían sin límite de fotogramas en modo sin ventana; se corrigió (60 FPS) y se repite. Los proyectos no son idénticos
(1b usa URP) y es una sola corrida por caso. El ancho de banda de 1c no se midió. La red simulada de Unity Netcode solo
existe con `NETCODE_DEBUG` en la build (corregido en el constructor). Aviso sin efecto visible: "Cannot register prefab!
Prefab JugadorGhost is already registered."

### Comparación final 1c frente a 1b (22/12/2026, todo a 60 FPS, red simulada ~100 ms extra y 2 % de pérdida, 2 corridas)

| | 1c Unity Netcode 7.3 | 1b FishNet 4.7.5 |
|---|---|---|
| CPU del servidor (% de un núcleo) | 5,7-5,9 % | 4,1-4,3 % |
| CPU por cliente | 10-12 % | 4-5 % (con el límite de 60 FPS de su ClientManager) |
| Memoria del servidor en uso / privada | ~300 / ~490 MB | ~217 / ~337 MB |
| Memoria por cliente en uso | ~297 MB | ~215 MB |
| Corrección media / máx. tras aparecer | 0,054 / 0,14 cm | 0,001 / 0,00 cm (una corrida: un pico aislado de 25 cm) |
| Ancho de banda de bajada por cliente | no medido | ~5,2 KB/s |

Ambas cumplen el umbral de sensación de juego (< 10 cm). Con 2 jugadores no se sabe cómo escalan: eso lo mide 1d.
El pico de 25 cm de FishNet ocurrió una vez entre los 50 y 55 s en un cliente y no se repitió en ninguna otra corrida;
se vigila en 1d.

## 1d: prueba de carga (FishNet)
Estado: medida el 2026-12-22 y optimizada en 1d-bis. Cumple tick y ancho de banda; quedan correcciones raras de ~25 cm (ver abajo).

- **Jugadores simulados en el servidor**: `-serverbots N` crea N jugadores sin dueño que mueve un bot en el propio servidor
  (mismo motor y misma replicación que un jugador real). `-spread` los reparte por todo el planeta; sin él quedan
  cerca de las apariciones, a la vista de todos.
- **Área de interés**: condición de distancia de FishNet (`Assets/Astralware/Prefabs/AreaDeInteres.asset`, 200 m por
  defecto, `-aoi M` para cambiarla, `-aoi 0` sin límite). Cada cliente solo recibe los jugadores cercanos.
- **Escenarios**: (A) todos a la vista, sin área de interés; (B) repartidos por el planeta, con área de interés de 200 m.
  En ambos: tantos clientes reales sin ventana como aguante el PC (objetivo ≥ 20) + jugadores del servidor hasta 100.

### Resultados (PC de rama: Ryzen 5 5600, 6 núcleos, 32 GB; todo en la misma PC, con otros programas abiertos; red simulada 50 ms por sentido y 2 % de pérdida)

| | A: todos a la vista | B: repartidos, área de interés 200 m | C: servidor solo | Umbral |
|---|---|---|---|---|
| Jugadores | 80 del servidor + 16 clientes reales* | 80 + 20 | 100 + 0 | 100 |
| Tick medio / p99 / máx | 1,85 / 3,95 / 69,7 ms | 1,35 / 2,57 / 23,7 ms | 0,91 / 1,21 / 11,5 ms | ≤ 10 / ≤ 25 ms ✅ |
| CPU del servidor (un núcleo) | 25 % | 14 % | 10 % | |
| Memoria del servidor | 228 MB | 222 MB | 219 MB | |
| Bajada por cliente | **350 KB/s** | **56 KB/s** (34–68) | | ≤ 25 / ≤ 8 KB/s ❌ |
| Corrección propia: media del p99 / máx | 0,003 cm / **29,7 cm** | 0,003 cm / **15 cm** | | < 10 cm ⚠️ |
| RTT medio | 164 ms | 152 ms | | |

\* En A entraron 16 clientes en vez de 20: la sesión cortó al quedar menos de 2 GB de memoria comprometible en Windows.
En una primera corrida de A la CPU de la PC llegó al 100 % y hubo correcciones de hasta 2,7 m; la tabla usa la repetición.
El tick no crece con el tiempo (tramos de 5 s estables).

Conclusiones:
- **CPU del servidor**: muy por debajo del presupuesto (33 ms por tick). No es el cuello de botella.
- **Ancho de banda**: ~3,7 KB/s por cada jugador visible (estado completo de predicción a 30 Hz para todos). Con 100
  clientes reales a la vista serían ~35 MB/s de subida del servidor (extrapolado, no medido). Hay que reducirlo ~15 veces.
- **Correcciones de 15–30 cm**: aisladas (6 de 16 clientes en A, 1 de 20 en B, en ~2 min), también sin CPU saturada.
  Causa sin identificar.
- **Límites de la prueba**: no son 100 conexiones reales; el tick medido no incluye el armado y envío de paquetes que
  FishNet hace después de `OnPostTick` (la CPU del proceso lo refleja mejor); la línea "subida total" del servidor
  mide en realidad lo recibido.

### 1d-bis: reducción del ancho de banda
Causa: con el reenvío de estados de FishNet, cada cliente recibía de cada jugador visible las entradas (con 3 de
redundancia) y el estado completo de predicción, 30 veces por segundo (~123 bytes por tick).

Cambio (solo técnico, sin cambiar mecánicas):
- Reenvío de estados desactivado en el prefab: la entrada y el estado completo solo viajan entre el dueño y el servidor.
  El propio jugador sigue con predicción y reconciliación como en 1b.
- Los demás jugadores ya no se predicen en el cliente. El servidor manda a los observadores (respetando el área de
  interés) una instantánea compacta cada 3 ticks (10 por segundo): posición local al planeta (3 float), dirección
  como ángulo de 16 bits en el plano tangente y un byte de estado (agachado). El cliente las interpola con 8 ticks
  (~267 ms) de retraso, sin extrapolar. Las instantáneas de cada jugador se reparten entre ticks según su id.
- La línea del servidor "subida total" pasa a llamarse "recibido de todos" (es lo que mide).

Estimación antes de medir: ~25 bytes por instantánea con cabeceras → ~0,25 KB/s por jugador visible + ~1,5 KB/s del
estado propio. Pendiente de medir repitiendo A y B. Las correcciones de 15–30 cm siguen sin causa identificada.

#### Resultados 1d-bis (primera versión, 20 clientes reales + 80 del servidor en ambos escenarios)

| | A: todos a la vista | B: repartidos, 200 m | Umbral |
|---|---|---|---|
| Tick medio / p99 / máx | 1,06 / 1,62 / 18,8 ms | 1,12 / 1,81 / 21,5 ms | ≤ 10 / ≤ 25 ms ✅ |
| CPU / memoria del servidor | 11 % / 226 MB | 13 % / 223 MB | |
| Bajada por cliente | **17,7 KB/s** (antes 350) | **4,2 KB/s** (antes 56) | ≤ 25 / ≤ 8 KB/s ✅ |
| Corrección propia: media del p99 / máx | 0,003 / 15 cm | 0,003 / 29 cm | < 10 cm ⚠️ |
| CPU por cliente | 8 % (antes 37 %) | 6 % | |

Problemas encontrados:
- **Los demás jugadores se movían a saltos** (una vez por tick): FishNet no suaviza objetos ajenos cuando el reenvío
  de estados está apagado (`TransformTickSmoother.CanSmooth`). Arreglo: la interpolación se hace en cada fotograma.
- **Correcciones de 10–30 cm** (4 en 20 clientes en ~2 min). Los valores coinciden con lo que se avanza en un tick
  (15 cm caminando, 25 cm corriendo). Hipótesis: cuando al servidor no le llega la entrada de un tick, FishNet llama al
  movimiento con datos vacíos y el jugador queda quieto ese tick en el servidor. Se agregó un contador
  ("entradas faltantes") y la opción de prueba `-repeatinput` (repetir la última entrada, sin salto, hasta 3 ticks)
  para comparar.
- Si la PC se satura (CPU al 100 %), las correcciones se disparan (hasta 3,5 m). Es una limitación de correr 21
  procesos en una sola PC, no del servidor.

#### Resultados 1d-bis (segunda versión)
- **Movimiento de los demás: suave.** Medido cuadro a cuadro, avanza 1–2 píxeles por fotograma (antes, saltos de
  15–25 píxeles una vez por tick).
- **Entradas faltantes** (escenario B, 20 clientes): ~140 por corrida, casi todas en los primeros 10 s mientras se
  conectan; después 0 o 1 cada 5 s.
- **`-repeatinput` empeora**: 15 correcciones ≥ 10 cm repitiendo frente a 2 sin repetir. Casi siempre la entrada llega
  tarde y el servidor la aplica igual en el tick siguiente; repetirla hace avanzar al jugador dos veces. Se quitó.
- **Quedan correcciones raras de ~25 cm**: 1–2 por corrida de 2 min con 20 clientes, ~220–260 ms después de una
  entrada que llegó tarde o se perdió (con 2 % de pérdida simulada). La media del p99 es 0,003 cm. Arreglo posible,
  sin probar: no simular en el servidor el tick sin entrada (con un tope) y, si una entrada se pierde del todo,
  simular el tick salteado con la anterior. Queda en pendientes técnicos.
- Bajada por cliente 4,2 KB/s, tick del servidor 1,1 ms de media y 1,8 ms de p99, CPU del servidor 12,5 %.
- Corregido: el contador de entradas faltantes daba 0 en el servidor dedicado (faltaba la referencia a las métricas).

## Cierre (1e)
Cerrada por rama el 2026-12-22.

| Medida | Umbral | Resultado | |
|---|---|---|---|
| Tick del servidor | 30 Hz | 30 Hz | ✅ |
| Tick con 100 jugadores | media ≤ 10 ms, p99 ≤ 25 ms | media 1,1 ms, p99 1,8 ms | ✅ |
| Bajada por cliente | ≤ 8 KB/s repartidos, ≤ 25 KB/s todos a la vista | 4,2 y 17,7 KB/s | ✅ |
| Precisión lejos del origen | sin temblor a 10.000 km | origen flotante (1a) | ✅ |
| Correcciones del propio movimiento | < 10 cm | p99 0,003 cm; 1–2 de ~25 cm por partida de 2 min con 20 clientes y 2 % de pérdida | ⚠️ aceptado como pendiente |

- Librería de red: FishNet 4.7.5 (DECISIONS #012).
- Arquitectura de red resultante: el propio jugador con predicción y reconciliación; los demás con instantáneas
  compactas a 10 Hz interpoladas; área de interés por distancia (200 m de prueba).
- Pendiente técnico (DECISIONS, "Pendientes técnicos"): las correcciones raras de ~25 cm, a revisar con red real
  antes del combate (fase 5).
- Límites de lo medido: no hubo 100 conexiones reales (20 reales + 80 simuladas en el servidor), todo corrió en una
  sola PC y la red fue simulada. No se puede afirmar todavía que el juego soporte 100 jugadores reales.
