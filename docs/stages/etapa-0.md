# Etapa 0: fundaciones

Estado: completada el 21/12/2026, pendiente de tu revisión.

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
| CI en verde | Cumplido: GitHub Actions en verde en cada push |
| Un valor [B] cambiado en datos se refleja sin recompilar lógica | Cumplido: test `Un_valor_de_balance_cambiado_en_datos_se_refleja_sin_recompilar` |
| Un valor [P] sin definir no se puede usar como definitivo | Cumplido: `PendingDesignException` |
| Los valores confirmados del GDD están protegidos | Cumplido: `ConfirmedRulesTests` |
| Las cifras derivadas del GDD (§4, §8) cuadran con los datos | Cumplido: régimen estable 56/28/12/2 y caja llena 30.000/3.000/1.500/300 |
| El proyecto Unity abre en el equipo de rama sin errores | Cumplido en batchmode: compila sin errores ni advertencias de Astralware.Core. Falta abrirlo en el editor con interfaz. |

## Supuestos registrados
- T4 aparece "cuando restan menos de 12 h": el instante exacto del umbral se trata como disponible.
  Con esa lectura salen los 2 sistemas con T4 del §4.

## Resultado
- Proyecto Unity en `unity/`, creado con la plantilla `urp-blank` de Unity 6000.7.0f1 y actualizado a 6000.7.1f1 (DECISIONS #009).
- `Packages/manifest.json` referencia `com.astralware.core` (`file:../../src/Astralware.Core`) y `com.unity.nuget.newtonsoft-json` 3.2.1.
- `productName` = Astralware. `companyName` sigue en DefaultCompany (pendiente de que rama lo defina).
- Unity 6.7 marcaba tres advertencias en Core (CS8632, UAL0010, UAL0013); se corrigieron con `#nullable enable` por archivo y sin campos estáticos.
- Git LFS activo para binarios (comprobado con el icono de la plantilla).
- El proyecto incluye la escena de ejemplo y el tutorial de la plantilla URP; se pueden borrar cuando empiece la etapa 1.
