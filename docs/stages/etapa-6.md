# Etapa 6: inventario, minería T1 y refinadora de nave

Estado: **en curso**. Diseño de la pantalla aprobado por rama en la maqueta "Inventario de Astralware" (DECISIONS #023).
Primera parte: reglas del inventario, sin Unity. Todavía no se ve nada en el juego.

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

## Verificación
- 12 tests nuevos en `GridInventoryTests`, uno con 20.000 operaciones al azar que comprueba que nada se crea, se pierde ni se superpone.
- `ConfirmedRulesTests`: la capacidad de caja llena pasa de la caja 6×5 a la de 8×12 (DECISIONS #022).

## Falta
- La pantalla en Unity, con la barra rápida y tirar al suelo. Los ítems usan dibujos provisorios (DECISIONS #023).
- La roca en bruto en la minería. Hasta entonces sigue la de la etapa 3, que suma unidades y cuenta las 18 celdas del traje T1.
- La refinadora de nave.
- La parte en red.

## Preguntas abiertas
OPEN_QUESTIONS #31 y #32.
