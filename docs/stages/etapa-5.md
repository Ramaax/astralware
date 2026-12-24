# Etapa 5: base nivel 1

Estado: **en curso**. Modelo hecho, falta que rama lo apruebe. Nada integrado en Unity.

## Modelo
- Exterior según `art/base/referencia-bases-t1-t3.png` (DECISIONS #018). 33.588 triángulos con el interior.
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

## Falta
- Aprobación del modelo.
- Integración en Unity: prefab, colisión, entrada cinemática de la nave, estacionar, puerta y reaparición.
- Criterios del plan: acceso solo a la propia base; nave afuera si el estacionamiento está lleno. Dos bases y red.

## Preguntas abiertas
OPEN_QUESTIONS #23 a #26.
