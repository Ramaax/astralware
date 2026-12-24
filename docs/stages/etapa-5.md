# Etapa 5: base nivel 1

Estado: **en curso**. Modelo aprobado por rama (DECISIONS #019). Primera parte, sin red: terminada, probada y aprobada por rama (DECISIONS #020).

## Modelo
- Exterior según `art/base/referencia-bases-t1-t3.png` (DECISIONS #018). 33.648 triángulos con el interior.
- La escala sale de la nave básica: tiene que entrar volando por el arco y poder girar adentro.

| Medida | Valor |
|---|---|
| Disco | unos 70 m de diámetro |
| Cúpula | unos 45 m de diámetro, 17 m de alto |
| Entrada | 15 × 8,2 m |
| Hangar | 19,6 × 21,4 m, 9,4 m de alto |
| Sala | 14,8 × 13,6 m, 4,7 m de alto |

- Contenido del GDD §9 para T1: 1 puerta, 4 cajas, 1 estacionamiento, 1 torreta, 4 tanques, sección de traje, mesa de investigación y
  un lugar vacío para el procesador T1.
- Todo lo saqueable está en una sola sala, detrás de la única puerta. La torreta está en la cubierta, para poder repararla a pie (§16).
- `art/base/build_base.py` genera la malla con las herramientas de `art/nave/build_ship.py`:
  `python build_base.py --out ../../unity/Assets/Astralware/Art/Base` (con `pip install bpy`, probado con 5.3.1).

## Primera parte, sin red
Escena `Etapa5_Base`: la de la etapa 4 con dos bases T1 flotando a 700 m, la del jugador y una ajena.

- **Empezar y reaparecer:** en la sala de la base propia, con la nave estacionada.
- **Salir:** a bordo, al subir con Espacio, la base saca la nave sola y devuelve los mandos afuera.
- **Entrar:** a menos de 100 m de la base propia empieza la maniobra automática (GDD §9): se alinea, entra de proa, gira y se posa.
- **Base ajena o estacionamiento lleno:** la nave sigue volando afuera; la entrada no la deja pasar.
- **Puerta de la sala:** se abre y se cierra a mano (F) y queda como la dejaron (§16).
- **Pedir la nave:** R, dentro de la base y fuera del lugar donde se posa (§12). Con base, la nave destruida ya no vuelve sola.
- **Caminar adentro:** el mismo motor que en el planeta, con el centro de gravedad 2000 m debajo del piso. Pasar 40 m por debajo de la
  base es caer al planeta.

`data/balance/bases.json` tiene la tabla del GDD §9 para T1 a T10. Las reglas están en `BaseAuthority` y el recorrido en
`DockingManeuver`, sin Unity, para que servidor y cliente usen lo mismo.

Valores de prueba: distancias de la maniobra (100, 75 y 130 m), alcance de la puerta (2,6 m), altura y separación de las bases.

Cajas, tanques, mesa, sección de traje, torreta y lugar del procesador se ven y se chocan, pero todavía no hacen nada.

## Verificación
- Reglas: 137 tests, con la tabla del GDD §9 bloqueada en `ConfirmedRulesTests`.
- PlayMode en la PC de rama, Unity 6000.7.1f1: 6 de 6 de la base y 19 de 19 de las etapas anteriores.
- Para probarla: abrir `Assets/Astralware/Scenes/Etapa5_Base.unity` y dar Play. El prefab y la escena se rehacen desde el menú
  Astralware, Etapa 5.

## Falta
- Varios jugadores en red, con acceso para el equipo cuando existan los equipos.
- Elegir en qué base reaparecer.

## Preguntas abiertas
OPEN_QUESTIONS #23 a #30.
