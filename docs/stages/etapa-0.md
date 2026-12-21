# Etapa 0: fundaciones

Estado: en curso.

## Alcance
- Repositorio, convenciones (.gitignore, .gitattributes con Git LFS, .editorconfig), CLAUDE.md.
- Biblioteca de reglas `Astralware.Core` (C# 9, netstandard2.1) con carga y validación de datos de balance.
- Datos de balance iniciales en `data/balance/` (universo, recursos, trajes, almacenamiento).
- Primera regla real: ciclo estelar y aparición de tiers (`StarLifecycle`).
- Tests xUnit y CI en GitHub Actions.
- Proyecto Unity 6.7 LTS que consume la biblioteca como paquete local.

## Criterios de verificación
| Criterio | Resultado |
|---|---|
| CI en verde | Pendiente del primer push |
| Un valor [B] cambiado en datos se refleja sin recompilar lógica | Cumplido: test `Un_valor_de_balance_cambiado_en_datos_se_refleja_sin_recompilar` |
| Un valor [P] sin definir no se puede usar como definitivo | Cumplido: `PendingDesignException` |
| Los valores confirmados del GDD están protegidos | Cumplido: `ConfirmedRulesTests` |
| Las cifras derivadas del GDD (§4, §8) cuadran con los datos | Cumplido: régimen estable 56/28/12/2 y caja llena 30.000/3.000/1.500/300 |
| El proyecto Unity abre en el equipo de rama sin errores | Pendiente |

## Supuestos registrados
- T4 aparece "cuando restan menos de 12 h": el instante exacto del umbral se trata como disponible.
  Con esa lectura salen los 2 sistemas con T4 del §4.
