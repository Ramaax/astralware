# Changelog

## 2026-12-24
- Etapa 6, segunda parte: pantalla del inventario, cajas que se abren y objetos en el suelo, en una escena sin red. Ver `docs/stages/etapa-6.md`.
- Etapa 6, primera parte: reglas del inventario en cuadrícula, la Carga y las cajas, sin pantalla todavía. Diseño de la pantalla aprobado. Ver `docs/stages/etapa-6.md`.
- Etapa 5, primera parte: base T1 según la referencia de rama, con entrada y salida automáticas de la nave, puerta y reaparición en una escena sin red. Ver `docs/stages/etapa-5.md`.

## 2026-12-23
- Etapa 4, primera parte: nave básica T1 según la referencia de rama, con vuelo, aterrizaje, dos cámaras y destrucción por choque en una escena sin red. Ver `docs/stages/etapa-4.md`.
- Etapa 3: integridad del traje T1, daño por caída, estado herido y minería manual, decididos por el servidor. Ver `docs/stages/etapa-3.md`.
- Etapa 2: planeta rocoso generado por semilla (terreno, 40 yacimientos T1 y ciclo de día y noche), con escena de un jugador y en red. Ver `docs/stages/etapa-2.md`.
- El personaje baja pendientes de hasta 45° sin despegarse del suelo.
- Generar la icosfera de nivel 7 pasa de ~2 s a ~0,05 s, con la misma malla.

## 2026-12-22
- Traje T1: modelo low-poly según la referencia de rama, esqueleto y 18 animaciones; reemplaza a la cápsula en el jugador en red. Ver `docs/stages/traje-t1.md`.
- Etapa 1 cerrada. 1d-bis: los demás jugadores se envían como instantáneas compactas interpoladas (17,7 KB/s por cliente con 100 a la vista, 4,2 KB/s repartidos). Pendiente: correcciones raras de ~25 cm.
- Etapa 1c: comparación con Unity Netcode 7.3; se elige FishNet (DECISIONS #012).
- Etapa 1d: prueba de carga con 100 jugadores. El servidor cumple con margen (tick p99 < 4 ms); el ancho de banda por cliente no cumple (350 KB/s con todos a la vista, 56 KB/s repartidos). Pendiente optimizar.

## 2026-12-21
- Etapa 1b: servidor autoritativo y 2 clientes con FishNet 4.7.5 y predicción; movimiento determinista en la biblioteca de reglas. Probada por rama con red simulada mala.
- Etapa 1a: gravedad radial, origen flotante y personaje en primera persona sobre un planeta icosfera de prueba. 40 tests de reglas y 3 tests PlayMode. Probada por rama en Unity.
- Etapa 1a: mantener la tecla de salto vuelve a saltar al tocar el suelo (DECISIONS #010).
- Etapa 0: convenciones del repositorio, biblioteca de reglas con carga de datos de balance, ciclo estelar, 26 tests y CI.
- Etapa 0: proyecto Unity 6.7 (URP) conectado a la biblioteca de reglas; compila sin errores ni advertencias.
- Repositorio creado con la documentación inicial: GDD v1.0, registro de decisiones y preguntas abiertas. Sin código.
