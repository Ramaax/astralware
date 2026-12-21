# Etapa 1: prueba técnica

Estado: en curso. Rama `etapa-1-prueba-tecnica`.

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
Estado: código listo, pendiente de verificar en el PC de rama.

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
- Los jugadores no chocan entre sí (el GDD no lo define para esta etapa); sí chocan con los marcadores.
