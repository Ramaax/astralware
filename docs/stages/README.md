# Etapas del prototipo (fases 0 y 1 del GDD)

| Etapa | Contenido | Verificación |
|---|---|---|
| 0 | Fundaciones: repo, CI, documentación, proyecto Unity vacío, datos de balance, esqueleto de reglas | CI en verde; [B] cambiable sin recompilar lógica; Unity abre sin errores |
| 1 | Prueba técnica: servidor dedicado + 2 clientes, gravedad radial, origen flotante, 100 bots con FishNet y NGO | Sin temblores; CPU y ancho de banda bajo umbrales acordados; librería de red elegida |
| 2 | Planeta rocoso procedural con depósitos T1 visibles; día/noche configurable | Misma semilla, mismo planeta; colisiones coherentes |
| 3 | Personaje en primera persona, daño por caída, traje T1 como salud, minería manual | El servidor valida movimiento y daño |
| 4 | Nave básica: pilotaje, cámaras, atmósfera, aterrizaje, 4 ocupantes, destrucción por colisión | Posición coherente entre clientes; destrucción autoritativa |
| 5 | Dos bases T1 flotantes, entrada cinemática, parking, reaparición | Acceso solo a la propia; nave fuera si parking lleno |
| 6 | Minería T1, refinadora de nave, lógica de inventario en cuadrícula, cajas de base | 3×3 no entra en huecos fragmentados; stacks de 1000 |
| 7 | Persistencia en PostgreSQL, desconexión con cuerpo presente | Dos clientes ven lo mismo sin duplicaciones |

Cada etapa tendrá su archivo con criterios y resultados medidos.
