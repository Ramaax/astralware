# Etapa 6: inventario, minería T1 y refinadora de nave

Estado: **en curso**. Diseño de la pantalla aprobado por rama en la maqueta "Inventario de Astralware" (DECISIONS #023).
Hechas las reglas y la pantalla, en una escena sin red.

## Primera parte: reglas
`GridInventory` (`src/Astralware.Core/Runtime/Inventory`) sirve para los tres contenedores:

| Contenedor | Tamaño | Admite |
|---|---|---|
| Inventario personal, sin mochila | 8×3 | todo menos mineral en bruto |
| Carga, sin mochila | 3×3 | solo mineral en bruto (3×3, entra una roca) |
| Caja de base | 8×12 | todo menos mineral en bruto |

- **Operaciones (GDD §8):** agregar, sacar, arrastrar, combinar, dividir, pasar con Shift+clic, depositar o saquear todo y ordenar.
- **Rechazos:** una operación rechazada no cambia nada. Al combinar o depositar, lo que no entra queda en su lugar.
- **Ordenar:** junta las pilas y pone primero lo más grande. Si así no entrara todo, no cambia nada.
- Los tamaños están en `data/balance/storage.json`.

## Segunda parte: pantalla
Escena `Etapa6_Inventario`: la de la etapa 5 con inventario y cajas que se abren. El jugador y la caja 3 empiezan con ítems de prueba.

- **Teclas provisorias:** Tab abre y cierra; E abre la caja o levanta lo que tiene delante; Esc cierra.
- **Ratón:** arrastrar mueve, combina, asigna a la barra rápida o tira al suelo; Shift+clic pasa entre la caja y el jugador; clic derecho
  divide.
- Los estilos están en `Art/Inventory/Inventory.uss`. El panel, las imágenes y la escena se rehacen desde el menú Astralware, Etapa 6.
- Solo se abre a pie y sin estar herido (provisorio: el GDD no lo define). Lo tirado se ve como un cubo liso.
- Capturas de 1920×1080 en `art/inventario/`.

## Verificación
- PlayMode en la PC de rama, Unity 6000.7.1f1: 7 de 7 del inventario, 6 de 6 de la base y 4 de 4 de la nave.
- 12 tests nuevos en `GridInventoryTests`, uno con 20.000 operaciones al azar que comprueba que nada se crea, se pierde ni se superpone.
- `ConfirmedRulesTests`: la capacidad de caja llena pasa de la caja 6×5 a la de 8×12 (DECISIONS #022).

## Falta
- Los dibujos definitivos de los ítems: los de ahora son provisorios (DECISIONS #023).
- La roca en bruto en la minería. Hasta entonces sigue la de la etapa 3, que suma unidades y cuenta las 18 celdas del traje T1.
- Equipar placas y mochila, y usar los ítems con las teclas 1 a 8.
- La caja de muerte con el inventario (GDD §6): hoy al morir no se pierde nada.
- El personaje del panel es una imagen fija del modelo.
- La refinadora de nave.
- La parte en red.

## Preguntas abiertas
OPEN_QUESTIONS #31 y #32.
