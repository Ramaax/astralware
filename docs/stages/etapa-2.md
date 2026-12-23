# Etapa 2: planeta rocoso

Estado: verificada en Unity (13 de 13 tests PlayMode). Falta la aprobación de rama.

## Alcance
- Terreno de familia rocosa (tipo Marte, GDD §4) generado a partir de una semilla: llanuras, crestas y cráteres. Sin cuevas.
- Yacimientos T1 a la vista, en posiciones aleatorias sobre suelo poco inclinado. Se ven y se chocan; **todavía no se minan** (etapa 3).
- Ciclo de día y noche según la hora del servidor, con duración configurable.
- Fuera de alcance: atmósfera al entrar y salir volando y aterrizaje (etapa 4), otros tiers y otras familias.

## Valores de prueba (pendientes en el GDD)
| Valor | Prueba | Origen |
|---|---|---|
| Radio | 500 m | igual que la etapa 1; el GDD no da medidas |
| Yacimientos T1 | 40 | propuesta [P] del §4 para un planeta pequeño |
| Materiales T1 | hierro, aluminio, azufre | propuesta [P] del §5 (DECISIONS #004) |
| Duración del día | 10 minutos | sin valor en el GDD; `dayNightCycleMinutes` sigue en `null` |

Se cambian en el inspector: `RockyPlanetBody` (planeta) y `PlanetSky` (día).

## Cómo está hecho
- **Reglas** (`Astralware.Core.Planets`): `RockyPlanet.Generate` arma el terreno (`RockyTerrain`), la superficie
  (`PlanetSurface`) y los yacimientos (`DepositPlacer`). Solo usa operaciones con resultado idéntico en Mono y .NET.
- **Mismo planeta en todos lados**: el servidor y cada cliente lo generan solos a partir de la semilla; el terreno no viaja por
  la red. La huella resume todos los vértices y yacimientos bit a bit; sale en el log (`[2] Planeta rocoso: ...`) y en el panel.
- **Colisiones**: la malla que se ve es la que se pisa, en 320 trozos de unos 60 m.
- **Día y noche**: `DayNightCycle` da la dirección del sol. En red, la hora sale del tick del servidor y empieza de cero con él.
- **Movimiento**: al bajar caminando, `PlanetaryMotor` sigue el suelo hasta 45°. Antes se despegaba a partir de unos 22° corriendo.

## Cómo probarlo
- Un jugador: escena `Assets/Astralware/Scenes/Etapa2_PlanetaRocoso.unity` y Play. El planeta aparece al dar Play, no antes.
  Mantener T acelera el día.
- En red: escena `Etapa2_PlanetaRocoso_Red.unity`, o la build `unity/Builds/Etapa2/Astralware.exe` (mismos argumentos que 1b).
- Las escenas se regeneran con el menú *Astralware → Etapa 2*.

## Verificación
| Criterio | Resultado |
|---|---|
| Misma semilla, mismo planeta | cumple: la misma huella en .NET sobre Linux, en Unity sobre Windows, en el servidor y en 2 clientes |
| Colisiones coherentes con el terreno | cumple: 2.000 rayos contra las mallas coinciden con el terreno a menos de 2 cm |
| Correr por el terreno sin hundirse ni despegarse | cumple: 120 s corriendo, entre 0,00 y 0,08 m del suelo, 0 pasos en el aire |
| Yacimientos visibles y sólidos | cumple: a la vista a 25 m y no se atraviesan |
| Día y noche configurable | cumple: la luz sigue al reloj y de noche no queda sol |
| Aspecto aprobado por rama | pendiente |

### Medición en red (23/12/2026, PC de rama, 20 bots del servidor + 2 clientes, 50 ms por sentido y 2 % de pérdida)
| Medida | Resultado | Umbral de la etapa 1 |
|---|---|---|
| Corrección propia tras aparecer: p99 / máx | 0,004 / 0,01 cm | < 10 cm |
| Bajada por cliente | 4,8 y 5,0 KB/s | ≤ 8 KB/s |
| Tick del servidor: media / p99 / máx | 0,28 / 0,41 / 14,9 ms | ≤ 10 / ≤ 25 ms |
| Generar el planeta + mallas al arrancar | ~440 + ~330 ms | sin umbral |

## Límites conocidos
- El atardecer se corrigió después de la última prueba en Unity (se oscurecía con el sol todavía sobre el horizonte): falta verlo.
- El jugador no ve su propia sombra: en primera persona se apaga su traje entero.
- El cielo de día es de un color liso; la atmósfera llega con la nave (etapa 4).
- La prueba en red fue con 22 jugadores en una sola PC, no con 100.
