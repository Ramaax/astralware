# Registro de decisiones

Cada decisión: fecha, quién decide, contexto, alternativas descartadas. Nada que contradiga el GDD entra sin aprobación explícita de rama.

| # | Fecha | Decisión | Decide | Contexto y alternativas |
|---|---|---|---|---|
| 001 | 2026-12-21 | Motor: Unity 6 (6.7 LTS) con C# | rama | GDD §23 reserva la elección al diseñador. Evaluados Godot 4.8 (.NET 10) y Unreal 5. Unity 7 (CoreCLR) se evaluará cuando esté estable; no se migra durante el prototipo. |
| 002 | 2026-12-21 | Lógica de reglas en biblioteca C# pura (C# 9, netstandard2.1), sin dependencias de Unity | Propuesta de Claude, plan aprobado | Permite tests sin motor y compartir reglas entre servidor de sistema y backend. |
| 003 | 2026-12-21 | Repositorio privado nuevo en el GitHub de rama | rama | — |
| 004 | 2026-12-21 | Planeta de prueba de familia rocosa; nombres de materiales del §5 [P] como marcadores | rama | Los nombres siguen siendo provisionales. |
| 005 | 2026-12-21 | La lógica del inventario en cuadrícula se adelanta a la etapa 6 (fase 1); interfaz completa en fase 2 | rama | La minería de la fase 1 necesita almacenamiento. |
| 006 | 2026-12-21 | Desarrollo en solitario; máquina de desarrollo Windows 11 con RTX 3060 Ti | rama | Referencia para pruebas con clientes reales. No define requisitos mínimos de PC. |
| 007 | 2026-12-21 | Titanio y onboarding: el jugador nuevo no tiene titanio en su sistema recién nacido y debe viajar a sistemas más antiguos para conseguirlo. Es intencional. | rama | Cierra OPEN_QUESTIONS #1. El salto requiere carbono refinado (T1), disponible desde el inicio. |
| 008 | 2026-12-21 | Traje: cada jugador tiene un único traje, instalado en una sola base. El ropero de las demás bases indica en qué base está, sin poder interactuar ni quitarlo. Solo se gestiona en la base donde está instalado. Se pierde si la estrella de esa base muere; no se puede robar en un raid. | rama | Corregida el mismo día (la primera versión decía que el slot era global). Confirma el [B] del §7 (no robable en raid). Confirmado además: (a) se reaparece con el traje en cualquier base propia; (b) para cambiarlo de base se desmonta como ítem 3×3 y se transporta, y desmontado puede perderse al morir o ser robado; (c) si la estrella destruye su base, se reaparece con traje T1 por defecto. |
| 009 | 2026-12-21 | Versión de Unity fijada en 6000.7.1f1 (Unity 6.7 LTS), instalada desde Unity Hub. Se desinstala la 6000.7.0f1. | Claude, por delegación de rama | El proyecto se creó con 6000.7.0f1; 6000.7.1f1 es un parche de la misma LTS. Trabajar solo con el Hub simplifica el flujo. |
| 010 | 2026-12-21 | Salto: mantener apretada la tecla de salto vuelve a saltar en cuanto el personaje toca el suelo, sin soltarla. | rama | Pedido al probar la escena 1a. El GDD §6 no definía el comportamiento con la tecla mantenida. |
| 011 | 2026-12-21 | Movimiento del personaje: motor cinemático propio en la biblioteca de reglas (`PlanetaryMotor`), sin Rigidbody. El cliente solo envía entradas; el servidor calcula la posición. Cada planeta se simula en sus coordenadas locales (centro en el origen). | Claude (arquitectura técnica, etapa 1b) | Necesario para predicción y reconciliación: el mismo código corre en servidor y cliente y se puede repetir tick a tick. Descartado: Rigidbody con predicción de física de FishNet (re-simula toda la escena física en cada reconciliación, caro con 100 jugadores). Sin cambios en mecánicas del GDD. |
| 012 | 2026-12-22 | Librería de red: **FishNet 4.7.5** (gratuita, embebida en el repositorio). Unity Netcode 7.3 (GhostObjects) queda documentada como alternativa. FishNet Pro (lag compensation, Network LOD) se decide antes del combate (fase 5). | Claude, por delegación de rama (\"elegí vos\") | Pruebas 1b y 1c en el PC de rama con red simulada: ambas corrigen < 1 cm; FishNet gastó menos (servidor 4,2 % frente a 5,8 % de un núcleo, cliente 5 % frente a 11 %, memoria ~215 MB frente a ~300 MB). Unity Netcode aún no tiene área de interés propia para GameObjects. La prueba de carga 1d se hace solo con FishNet y puede reabrir esta decisión si no cumple los umbrales. |
| 013 | 2026-12-22 | Aspecto del traje T1: el de la referencia de rama (`art/traje/referencia-t1.png`): low-poly facetado, blanco, gris violáceo, naranja y negro, con luces naranjas. | rama ("así tiene que verse el tier 1") | Para el traje reemplaza los "detalles cian" del GDD §22 (la referencia no los tiene). El texto "Oxígeno integrado" de la imagen se toma como decorativo: el GDD §2 y §21 no tienen oxígeno. |

## Pendientes técnicos

- Correcciones raras de ~25 cm del propio jugador cuando una entrada llega tarde o se pierde (etapa 1d-bis). Revisar con red real antes del combate (fase 5).
- Hosting, orquestación, presupuesto, anti-cheat (GDD §25).
