# ASTRALWARE — Game Design Document
Versión 1.0 | Documento maestro de diseño | 21 de diciembre de 2026

## 01. Propósito y reglas de interpretación
Documento para el equipo de desarrollo y Claude. Astralware es el nombre de trabajo de un videojuego independiente para PC/Steam. Este GDD consolida las decisiones de diseño discutidas hasta la fecha, no una especificación de código terminada. Las reglas descritas sin marca son decisiones confirmadas o consolidadas; [B] identifica valores iniciales de balance o decisiones delegadas al asistente; [P] identifica propuestas no aprobadas o cuestiones pendientes. No convertir una propuesta en requisito definitivo sin aprobación. Ante contradicciones, prevalece la decisión más reciente del diseñador. No elegir motor, infraestructura, monetización ni modificar mecánicas sin consultarlo.

## 02. Visión y pilares
Supervivencia espacial multijugador PvP en un universo persistente. Estética low-poly estilizada, ficticia y surrealista, inspirada en Astroneer; tensión logística y raids inspirados en Rust, Rob Run y Galaxy Life. No copiar activos ni interfaces de esos juegos. No hay NPC hostiles, hambre, sed, oxígeno, resistencia física ni penalización por peso. Personaje en primera persona; nave con cámara de primera y tercera persona. El peligro surge de otros jugadores, la logística y la muerte de las estrellas.

Bucle principal: reclamar base inicial → explorar planetas → extraer y refinar → investigar → fabricar → automatizar → mejorar base, traje y nave → comerciar o combatir → trasladar propiedades antes de la muerte estelar. El progreso no es un nivel de cuenta: reside principalmente en propiedades, equipos e investigaciones físicas. Se busca que un jugador nuevo pueda empezar sin recursos y que el veterano nunca sea completamente inmune a la pérdida.

## 03. Universo y ciclo estelar
Un único universo compartido, sin wipes generales. Galaxias ilimitadas según demanda, hasta 50 sistemas por galaxia. Cada sistema contiene 15 planetas y 10 slots fijos de bases flotantes. Máximo 100 jugadores conectados por sistema. Nombres de galaxias, estrellas y planetas procedurales. Cada estrella vive exactamente 14 días reales (336 horas), desde su creación, independientemente de actividad o desconexiones. Al morir se elimina el sistema del mapa y se destruyen sus bases, naves presentes, recursos, instalaciones y mesas de investigación; las propiedades en otros sistemas no se ven afectadas. No hay rescate automático de bienes destruidos por la estrella.

Ritmo inicial: aproximadamente cuatro sistemas nacen y cuatro mueren por día en régimen estable. [B] Escalonar cada seis horas y generar sistemas adicionales si faltan slots iniciales; cada adicional mantiene sus 14 días. Crear galaxias al alcanzar el límite. Con ritmo fijo: 56 sistemas, al menos dos galaxias, 840 planetas, 560 slots de bases y 5.600 conexiones teóricas; no es una garantía de rendimiento. En el arranque se necesita una distribución inicial de edades [P] para disponer de T4 desde el primer día. Avisos de muerte a 24 h y 1 h. Explosión visual elaborada en una etapa posterior.

## 04. Planetas y distribución de recursos
Planetas esféricos completamente explorables, terreno fijo, sin cuevas inicialmente. Cuatro familias: terrestre (vegetación verde y océanos decorativos no explorables), rocoso (tipo Marte), glacial (hielo), anómalo (cristales y colores surrealistas). Tamaño aleatorio, misma gravedad para todos. Ciclo día/noche; duración pendiente. Entrada y salida atmosférica continua; atmósfera más marcada en terrestres y rocosos. Aterrizaje manual sobre superficies sólidas. No se construyen bases en planetas: solo instalaciones industriales. Colisiones fuertes pueden destruir la nave y matar instantáneamente a los ocupantes.

Los planetas de una misma familia tienen el mismo catálogo de materiales; posiciones de yacimientos aleatorias y visibles a simple vista. Se pueden marcar y compartir con el equipo. Mayor tamaño implica más depósitos T1–T3; cada planeta tiene exactamente tres depósitos T4 de un único material T4. Los depósitos son inagotables hasta la muerte estelar. Una instalación extractora por depósito; para ocupar uno rival se debe destruir su instalación.

| Tier de recurso | Aparición | Extracción | Stack |
| T1 | Desde nacimiento | Manual y automática | 1000 |
| T2 | Cuando restan 7 días | Manual y automática | 100 |
| T3 | Cuando restan 3 días | Solo automática | 50 |
| T4 | Cuando restan menos de 12 h | Solo automática | 10 |

Los tiers inferiores permanecen disponibles. Con nacimientos cada seis horas hay aproximadamente 56/28/12/2 sistemas con recursos T1/T2/T3/T4 respectivamente, salvo instantes exactos de transición; 90 depósitos T4 simultáneos en régimen estable. [P] Distribución por sistema: 5 terrestres, 4 rocosos, 4 glaciales y 2 anómalos. [P] Cantidades de depósitos T1/T2/T3 por tamaño pequeño 40/16/8, medio 60/25/12, grande 80/34/16, gigante 100/42/20; siempre tres T4.

## 05. Catálogo provisional de materiales
[P] Los nombres y asignaciones siguientes son una base de trabajo, no un catálogo cerrado. El titanio sí está confirmado como material extraíble manualmente y moneda del mercado e investigación.
| Tier | Materiales naturales propuestos |
| T1 | Hierro, cobre, aluminio, silicio, carbono, azufre |
| T2 | Petróleo, titanio, oro, cobalto, litio |
| T3 | Tungsteno, uranio, platino, iridio, helio-3 |
| T4 | Astralita, Nexium, Voidium, Solarium |
| Familia | T1 / T2 / T3 / T4 (propuesta) |
| Terrestre | Hierro, cobre, carbono / petróleo, oro / platino / Solarium |
| Rocoso | Hierro, aluminio, azufre / titanio, oro / tungsteno, iridio / Voidium |
| Glacial | Aluminio, silicio, carbono / litio, cobalto / helio-3 / Nexium |
| Anómalo | Silicio, azufre, cobre / titanio, cobalto / uranio, iridio / Astralita |

[P] Recetas de referencia: acero (hierro + carbono), vidrio (silicio), polímero (petróleo), fibra de carbono (carbono + polímero), aleación de titanio (titanio + aluminio), aleación reforzada (titanio + tungsteno), circuito básico (cobre + silicio), avanzado (oro + silicio + platino), cuántico (Nexium + circuito avanzado), batería (litio + cobre), explosivo (azufre + carbono), núcleo energético (Solarium + uranio), núcleo de teletransporte (Astralita + Nexium). No fijar cantidades ni tiempos todavía. El petróleo y titanio T2 no aparecen en la primera semana de un sistema; validar el onboarding sin ellos.

## 06. Inicio, personaje y muerte
El jugador nuevo recibe un slot aleatorio de base T1 en un sistema recién nacido, no elige galaxia, sistema ni slot. Puede crear equipo antes de iniciar; todos reciben bases propias en el mismo sistema. Incluye nave básica gratuita no mejorable, traje T1, herramienta multifunción y mesa de investigación; sin recursos ni investigaciones iniciales. Sin protección PvP. Tutorial pendiente. La herramienta sirve para minería manual y melee, siempre disponible y no se pierde al morir; [P] sin durabilidad.

El personaje puede caminar, correr, saltar y agacharse; no deslizarse ni tumbarse. Daño por caída. Desconectarse deja el cuerpo físicamente presente y saqueable. Al morir pierde inventario personal, no sus propiedades persistentes. Elige una base propia para reaparecer, con el mejor traje instalado entre sus bases, salud completa, sin placas y herramienta gratuita. [B] Si pierde ese traje, usar el siguiente mejor o T1 por defecto.

Al llegar a cero integridad entra en estado herido durante 60 s, puede arrastrarse lentamente. Dos impactos adicionales de arma o melee lo matan sin importar daño o zona. Un compañero puede revivirlo en 5 s y devuelve 20 HP. Puede elegir morir voluntariamente; al agotarse el tiempo muere. Explosión de nave causa muerte instantánea sin estado herido. Caja de muerte con todo el inventario, saqueable por cualquiera durante 20 minutos.

## 07. Trajes y salud
Diez tiers de traje, investigables, fabricables, comprables y mejorables pagando materiales. Propiedad personal, no compartida. Se instalan en sección dedicada de cualquier base sin restricción de tier; se pueden desmontar como ítem 3×3. El traje instalado se pierde si desaparece su base. [B] No se roba instalado durante raid. No existe HP humano separado ni resistencia pasiva: la integridad del traje es la salud. T1 100 HP, T10 150 HP. Cada tier añade un slot de placa; cada placa aporta 10 HP, consumible idéntico para todos los tiers. [B] Daño primero a placas, después al traje. No hay regeneración automática; kits restauran integridad. Colocar placa tarda 1 s; consumibles utilizables en movimiento, salto, carrera o agachado.
| Traje | HP base [B intermedios] | Placas | Inventario [B] |
| T1 | 100 | 1 | 6×3 = 18 |
| T2 | 106 | 2 | 6×4 = 24 |
| T3 | 111 | 3 | 6×5 = 30 |
| T4 | 117 | 4 | 6×6 = 36 |
| T5 | 122 | 5 | 6×7 = 42 |
| T6 | 128 | 6 | 6×8 = 48 |
| T7 | 133 | 7 | 6×9 = 54 |
| T8 | 139 | 8 | 6×10 = 60 |
| T9 | 144 | 9 | 6×11 = 66 |
| T10 | 150 | 10 | 6×12 = 72 |

## 08. Inventario y almacenamiento
Cuadrícula de orientación fija, sin rotación ni peso. Materiales ocupan 1×1 y se acumulan según tier (1000/100/50/10). Maquinaria, naves empaquetadas, trajes y objetos grandes ocupan 3×3, sin stacks. Armas ocupan varias celdas según modelo. [B] Los procesados mantienen el stack de su tier; barra rápida de ocho accesos directos sin almacenamiento adicional. Orden automático, división y combinación de stacks, arrastrar, Shift+clic, saquear/depositar todo, tirar al suelo; objetos arrojados desaparecen a los 20 minutos.
| Objeto | Tamaño [B] | Stack [B] |
| Munición convencional / explosiva | 1×1 | 250 / 10 |
| Placas / kits personales | 1×1 | 10 / 10 |
| Pistola | 2×1 | 1 |
| Subfusil | 3×2 | 1 |
| Escopeta / rifle | 4×2 | 1 |
| Francotirador | 5×2 | 1 |
| Armamento pesado | 5×3 | 1 |
| Mesa de investigación | 3×3 | 1 |

[B] Caja estándar integrada de base: 6×5 = 30 celdas. Una caja llena de un único tier contiene 30.000/3.000/1.500/300 unidades respectivamente. Los objetos grandes requieren celdas contiguas; no basta sumar espacios libres. Cajas modulares industriales tienen tres tiers, dimensiones y capacidad por definir. No confundir capacidad de materiales con celdas.

## 09. Bases espaciales
Bases prefabricadas, exteriores e interiores fijos, diez tiers reconocibles visualmente, sin etiqueta de tier para enemigos. Una base propia por sistema, sin límite global si se compran. Sin alquiler ni mantenimiento. Reclamar una base gratuita tras empezar implica reset voluntario total de las propiedades anteriores, naves, botín e instalaciones en todo el universo; [P] confirmar tratamiento exacto del inventario personal. Comprar base adicional conserva todo. Puede autodestruir una base individual y perder su botín; [P] precisar efecto en naves estacionadas. No existe base principal ni botón para mover base: comprar otra y transportar bienes físicamente.

Acceso solo mediante nave, aproximación activa entrada cinemática automática. Estacionamiento principalmente interior, algunos modelos exterior. Si está lleno, la nave queda flotando afuera, vulnerable y recuperable. Las habitaciones tienen puertas independientes, no una cadena obligatoria. Cajas integradas no mejorables individualmente; se obtienen más al mejorar base. Mejoras instantáneas, pagando materiales sin investigación, preservan contenido y equipos instalados. Todos los compañeros pueden acceder, mejorar, reparar, desmontar máquinas y utilizar recursos. Cuatro slots de tanques desde T1: petróleo, combustible T2, combustible T3 y carbono refinado. Sección de traje y mesa de investigación. Slot de procesador de combustible desde T3.
| Base | Puertas | Cajas | Parking | Torretas | Procesadores habilitados |
| T1 | 1 | 4 | 1 | 1 | T1 |
| T2 | 2 | 6 | 2 | 2 | T1–2 |
| T3 | 3 | 8 | 2 | 3 | T1–2 |
| T4 | 4 | 12 | 3 | 4 | T1–3 |
| T5 | 5 | 16 | 4 | 5 | T1–3 |
| T6 | 6 | 20 | 5 | 6 | T1–3 |
| T7 | 7 | 24 | 6 | 7 | T1–4 |
| T8 | 8 | 32 | 8 | 8 | T1–4 |
| T9 | 9 | 40 | 10 | 9 | T1–4 |
| T10 | 10 | 50 | 12 | 10 | T1–4 |

## 10. Industria planetaria
Instalaciones físicas modulares. Farmeador específico por material: recursos T1 tienen cinco niveles de farmeador, T2 tres, T3 dos, T4 uno. Paneles solares, baterías y refinadores universales con hasta cinco niveles. Cada instalación tiene panel propio; nivel compatible funciona a pleno rendimiento, panel inferior reduce extracción, batería inferior puede agotarse durante la noche, refinador inferior procesa más lento. Sin batería funciona de día; con batería adecuada puede operar continuamente. Producción offline, sin límite global de instalaciones.

Cadena: depósito → farmeador → buffer interno de rocas → refinador industrial → cajas modulares → transporte físico o transportador → base. El jugador puede ver el buffer pero no retirar rocas. Si el refinador no alcanza el ritmo, el buffer se llena y la extracción se detiene; no se generan recursos utilizables sin refinador. [P] Precisar si extraer sin refinador destruye material o simplemente llena el buffer; ambas formulaciones aparecieron durante el diseño. La refinadora de todas las naves realiza la misma primera etapa para minería manual, también funciona offline. Las industriales refinan mejor. No confundir refinador con procesador de base.

Cajas modulares conectadas lateralmente, sin límite de cantidad en planeta, tres tiers. Si se llena el almacenamiento, se detiene la producción. Máquinas mejorables acercándose y pagando materiales o reemplazándolas. Cada nivel de farmeador habilita igual cantidad de slots de torreta: máximos 5/3/2/1 según tier de recurso. Torretas son ítems independientes de diez niveles, munición ilimitada, sin energía, atacan jugadores y naves enemigas. Instalaciones pueden ser destruidas y saqueadas; alertas de ataque, destrucción y almacenamiento lleno. [P] Balance de energía, capacidades, ritmos y torretas.

## 11. Procesamiento en bases y transporte automático
Cuatro tipos de procesador de materiales, uno por tier de recurso, cinco niveles de velocidad por tipo. Mejorar base habilita slots, no regala máquinas: investigar, fabricar e instalar. Procesadores offline, reciben materiales compatibles y envían productos a cajas modulares de tres tiers. Transforman o combinan recursos ya refinados en materiales finales. Fabricación de ítems instantánea; procesamiento requiere tiempo. [P] Se habló de proporción 2:1 de materia prima a refinada antes de distinguir ambas etapas; confirmar a qué etapa se aplica, recetas multicomponente, selección de receta y número de cajas de salida.

Transportador de ítems: desbloqueado con base T7, un solo nivel, velocidad moderada, funciona offline, solo dentro del mismo sistema. Selecciona una base propia y caja o procesador específico como destino. Si destino lleno, se detiene la transferencia y se acumula en cajas planetarias; al llenarse también estas, se detiene extracción. No hay envío directo a bases de compañeros ni entre sistemas. [P] Receptor y energía no definidos.

Procesador de combustible independiente, slot desde base T3. Dos niveles: nivel 1 transforma petróleo en combustible T2; nivel 2 conserva esa función y convierte T2 en T3. Funciona offline. [P] Confirmar ingrediente adicional T3 (helio-3 fue sugerido) y tiempos. Máquinas instaladas en base no saqueables salvo si están desmontadas como ítems.

## 12. Naves y progresión
Nave básica T1 gratuita, independiente, no mejorable, recuperable siempre que se pierdan las demás. Cinco categorías independientes con diez tiers cada una: exploración, carga, combate, industrial y especial; 51 variantes incluyendo básica. Investigación según tier de base, mejoras instantáneas pagando materiales, conservan componentes y carga. Todas tienen refinadora, inventario propio, capacidad según tier/categoría, armamento y hasta cuatro ocupantes. Pueden empaquetarse como ítem 3×3, venderse y transportarse. No transformar una categoría en otra.

Exploración: menor consumo de carbono y orientación a velocidad. Carga: mayor capacidad general. Combate: armamento e integridad, única categoría con armas secundarias de copiloto. Industrial: refinadora superior e inventario exclusivo para maquinaria (farmeadores, paneles, baterías, etc.), además de carga general. Especial: función pendiente. [P] Capacidades, modelos, estadísticas, costos y desbloqueos concretos; la propuesta previa de slots industriales debe rediseñarse para objetos 3×3, no tratar cada máquina como una celda.

Tras morir, la nave permanece donde estaba hasta solicitarla desde una base propia; se recupera vacía y su carga queda en caja en ubicación anterior. Incluso una nave destruida en combate espacial puede recuperarse vacía. Excepciones: nave empaquetada robada y propiedad destruida por estrella. No se puede pilotar nave enemiga; compañeros pueden pilotar una nave fuera de parking pero no retirarla del parking ajeno. Si se queda varado en base de compañero, puede morir voluntariamente y reaparecer en base propia para solicitar nave. [P] Precisar recuperación de nave intacta ocupada por otro jugador, y de nave básica tras muerte estelar.

## 13. Navegación y combustible
Todas las naves vuelan sin combustible a velocidad normal ilimitadamente. El combustible activa propulsores rápidos; sin él hay desventaja táctica. Petróleo refinado = combustible T1, óptimo para naves T1–2; combustible T2 óptimo para T3–7; T3 óptimo para T8–10. Naves superiores pueden usar combustible inferior con menor rendimiento; inferiores no pueden usar superior. Combustible obtenido de tanques físicos de bases propias, agrupados según regla previa. [P] Precisar cómo se descuenta y si puede abastecerse en base ajena de equipo.

Saltos entre sistemas y galaxias consumen carbono refinado desde base, proporcional a distancia y ligeramente mayor en naves superiores; exploración consume menos. Sin carbono no hay salto. Instantáneo, salvo carga del entorno en PC. Cooldown de 60 s por nave. Desde cualquier punto del espacio, incluso en combate, directamente a otra galaxia sin escalas si alcanza carbono. [P] Fórmula de distancia, consumo y punto de llegada normal.

Grietas: si otro jugador está dentro de un radio extremadamente amplio al saltar, se genera grieta de salida muy visible durante 20 s; sin otro jugador cercano no aparece. Cualquier jugador puede atravesarla en un solo sentido hacia el mismo punto de llegada, pagando carbono. No se muestra en mapa. La grieta de llegada es solo visual y no permite volver. Persecución por saltos sucesivos permitida. [P] Radio exacto, tratamiento de cooldown al atravesar y protección durante carga del entorno (evitar ventajas o vulnerabilidad injusta).

## 14. Combate espacial
Todas las naves disparan, munición ilimitada, sin escudos. Integridad general y de componentes; dañar componente también reduce integridad general. Motor dañado pierde potencia; arma dañada deja de disparar. Piloto controla nave y armas principales; copiloto puede controlar armas secundarias solo en naves de combate habilitadas. Componentes mejoran con tier de nave, sin tiers individuales confirmados. [P] Otros componentes, efectos, intercambiabilidad y si son ítems separados.

Reparación gratuita: 20 s sin recibir daño, cualquier impacto reinicia el tiempo. Restaura nave y componentes completamente. Piloto o pasajero puede reparar en movimiento, pero la nave no puede disparar durante reparación. Explosión mata instantáneamente a todos los ocupantes, genera una caja única con carga e inventarios de ocupantes, saqueable durante 20 minutos. Nave recuperable vacía en base propia salvo excepciones de propiedad.

## 15. Combate terrestre y armas
Sin fuego amigo. Armas por modelo con tres tiers, cada variante se investiga individualmente; al desbloquear una superior sustituye receta inferior, sin transformar armas existentes. Tier de base limita investigación y fabricación; cualquier jugador puede comprar, saquear y utilizar armas superiores. Sin durabilidad. Accesorios integrados al tier, no separados. Munición compartida entre ciertos modelos, sin tiers propios; desbloqueo según base. Retroceso moderado, velocidad y caída de proyectil, headshot con mayor daño y resto del cuerpo mismo daño. Apuntar con clic derecho. Disparar y recargar en carrera o salto; precisión menor desde cadera o saltando. Recarga devuelve munición sobrante al inventario. Sin granadas inicialmente.

[P] Catálogo de referencia: pistola, subfusil, escopeta, rifle ligero, semiautomático, subfusil avanzado, rifle avanzado, rifle de precisión, ametralladora pesada, rifle experimental. Munición ligera, intermedia, pesada, escopeta, precisión y explosiva; armas de raid separadas. Pendientes daño, cadencia, costos, requisitos exactos de tier de base por variante, tamaños definitivos y balance.

## 16. Raids y defensa
Raids 24/7. Base estructural indestructible por atacantes. Primero destruir todas las torretas exteriores; después atacar puertas de habitaciones independientes. Cada puerta se destruye con un C4 sin importar tier. Torretas disparan a jugadores y naves enemigos, munición ilimitada; se destruyen con proyectiles explosivos de mayor costo que munición PvP convencional. Propietario y equipo pueden entrar/salir durante raid. Atacantes pueden permanecer indefinidamente. Puertas se cierran manualmente; si nadie cierra quedan abiertas.

Reparación de puerta o torreta acercándose e interactuando: 30 s por estructura, gratuita, incluso durante ataque. [P] Interrupción por daño, reparaciones simultáneas, bloqueo de atacantes dentro de habitaciones y persistencia de acceso al reparar. Se puede robar botín de cajas, no naves estacionadas, máquinas instaladas, mesa de investigación instalada ni traje instalado [B para traje]. Maquinaria planetaria sí puede destruirse por completo. Alertas de ataque a propietarios.

## 17. Investigación y fabricación
Único árbol tecnológico completo visible desde el inicio. Investigación instantánea con titanio, limitada por tier de base. Conocimiento pertenece a mesa física, no a jugador; múltiples mesas independientes, no copiar, fusionar ni transferir conocimientos entre ellas. Compañeros fabrican con investigaciones de mesas del equipo. Mesa instalada no robable en raid; empaquetada puede transportarse y ser saqueada con sus investigaciones. Si la estrella destruye mesa se pierde su conocimiento. Base inicial incluye mesa vacía. Mejoras de base no requieren investigación. Fabricación instantánea. [P] Costos, dependencias, interfaz, venta de mesas con conocimiento y reglas de selección de mesa al fabricar.

## 18. Economía y mercado galáctico
Mercado universal entre galaxias, titanio como moneda física y material de investigación/fabricación/compra de bases. Cualquier objeto transferible, precio libre, sin comisión ni caducidad. Máximo 20 publicaciones por jugador. Órdenes de compra y venta. Nombre de vendedor visible. Acceso únicamente desde base; entrega y pago automáticos, recepción en caja exclusiva del mercado de base, funciona offline. [P] Evitar usar mercado para trasladar propiedades entre sistemas sin riesgo; no resolver todavía con restricciones inventadas. Definir custodia de objetos y titanio, cancelación, capacidad de caja, órdenes parciales, destino si estrella muere, conteo conjunto de órdenes y ventas, tratamiento de mesas con conocimiento.

## 19. Equipos, comunicación y permisos
Hasta cuatro integrantes, sin líder jerárquico, solo creador. [B] Creador puede expulsar y disolver equipo; resto de permisos de juego iguales. Expulsión de desconectados permitida. Al salir cada jugador conserva propiedades personales. Sin fuego amigo ni alianzas oficiales. Ubicación de compañeros visible en tiempo real incluso entre galaxias. Acceso completo a bases y recursos del equipo, con restricciones de parking ya descritas. Equipo puede crearse antes de empezar, asignando bases propias en mismo sistema.

Chat de texto de equipo confirmado, sin voz inicialmente. [B] Canales global, galáctico, local, privado y sistema; silenciamiento individual, bloqueo, denuncias y antispam. [P] Transferencia del rol creador y propiedad de instalaciones construidas por compañeros.

## 20. Conexiones y capacidad
[B] Decisiones delegadas: 100 conectados por sistema, 90 plazas generales y 10 reservadas para propietarios de bases; propietarios también usan plazas generales. Desconectados no cuentan, aunque cuerpo persiste. Saltos a sistema lleno bloqueados sin consumir carbono ni activar cooldown. Cola automática con prioridad a propietarios y reconexiones, sin expulsar conectados. Reservar conjuntamente slots de base de equipos nuevos. [P] Resolver colas de grietas de 20 s, reconexión tras muerte de estrella, concurrencia y asignación inicial en sistemas con edad mayor a cero.

[B] Mapa muestra ocupación por rangos, no número exacto: baja 0–25, media 26–50, alta 51–75, muy alta 76–89, saturado 90–100. Mostrar claramente si un propietario todavía puede entrar. Límite de 100 es objetivo de diseño y requiere pruebas técnicas.

## 21. Mapa, HUD y experiencia de usuario
Mapa público de galaxias, sistemas, vida restante, planetas, slots libres y ubicación/propietario de bases enemigas, sin tier visible. Instalaciones enemigas se descubren explorando; enemigos no aparecen en mapa. Propiedades propias y compañeros visibles. Marcas de depósitos compartibles. Grietas no aparecen. Alertas: ataque a base, ataque/destrucción/llenado industrial, muerte estelar 24 h y 1 h, venta y combustible bajo. Aplicación móvil complementaria en etapa futura, no requisito inicial.

[B] Pantallas: menú principal (jugar, perfil, configuración), HUD personaje (integridad, placas, barra rápida), HUD nave (integridad, componentes, velocidad, combustible), inventario, mapa universal, gestión de base, investigación, fabricación, mercado, gestión industrial, equipo, notificaciones y selección de base de reaparición. Interfaz futurista minimalista. Tutorial y diseño visual final pendientes. No introducir indicadores de hambre, sed, oxígeno ni escudos.

## 22. Dirección artística
Estética estilizada low-poly, colores legibles, formas ficticias, no fotorealismo. Bases siempre flotantes en espacio; cualquier concepto que muestre base sobre planeta no es canon. T1–3 con formas sencillas, blancos/naranjas y detalles cian; T4–7 más agresivas; T8–10 siluetas grandes, angulares e intimidantes con tonos oscuros, rojos o violetas. Tier reconocible visualmente sin etiqueta. Referencias de naves previas son conceptuales, no estadísticas aprobadas. Materiales T1: piedras irregulares mate; T2: minerales más brillantes sobre soporte metálico, petróleo en cápsula; T3: contenido en caja transparente de vidrio; T4: piedras pequeñas muy pulidas. Cuatro familias planetarias visualmente diferenciadas. Concept art, modelos finales, animaciones, audio y UI requieren producción posterior.

## 23. Arquitectura técnica propuesta para Claude
[P] No se ha elegido motor. Evaluar Unity, Godot u otra opción con pruebas de red, planetas esféricos, streaming y herramientas de producción antes de comprometerse. Universo único lógico no significa un único proceso: considerar simulación autoritativa por sistema, servicio de identidad y propiedad persistente, directorio de galaxias, inventarios y mercado transaccionales. Servidor decide daño, minería, crafting, propiedad, cooldowns, muerte estelar y transferencias; cliente no es autoridad. Separar datos configurables de lógica para balancear sin reescribir sistemas.

Entidades mínimas sugeridas: jugador, equipo, galaxia, sistema, planeta, depósito, base, habitación, puerta, torreta, nave, componente, traje, inventario, stack, máquina, conexión industrial, mesa de investigación, desbloqueo, orden de mercado, caja de botín, grieta, notificación. IDs persistentes y relaciones de propietario y ubicación. Registrar timestamps de servidor para producción offline, expiración, cooldown y ciclo estelar. Transacciones atómicas para mover objetos, recuperar nave, reclamar base, comerciar y cambiar de sistema. Evitar duplicación por desconexión, carreras de concurrencia o reintentos. Destrucción estelar idempotente, limitada al sistema afectado. Respaldos y recuperación operativa no equivalen a wipes de diseño.

## 24. Roadmap de prototipo y pruebas
[P] Orden de implementación recomendado, no compromiso de fechas. Fase 0: seleccionar motor, repositorio, convenciones, pruebas de red y persistencia. Fase 1: un sistema de prueba, un planeta esférico, dos bases, dos jugadores, nave básica, aterrizaje y minería. Fase 2: inventario cuadriculado, cajas, muerte, reaparición y recuperación de nave. Fase 3: farmeador, energía, refinador, almacenamiento y producción offline; mesa y crafting. Fase 4: segundo sistema, salto, carbono, grietas, ciclo estelar acelerado solo en entorno de prueba. Fase 5: combate terrestre y espacial, raids, equipos. Fase 6: mercado, transportador, generación de sistemas y pruebas de carga. Fase 7: contenido, arte, tutorial, balance y preparación Steam. No construir las 51 naves ni 840 planetas manualmente antes de validar el bucle.

Criterios de aceptación iniciales: dos clientes ven el mismo inventario/propiedad sin duplicaciones; un objeto 3×3 no entra en huecos fragmentados; una instalación llena se detiene y reanuda al liberar espacio; desconexión no pausa producción ni reloj estelar; salto fallido no consume carbono; grieta expira y no permite retorno; muerte de nave genera una única caja y recuperación vacía; muerte estelar elimina solo bienes del sistema; raid no destruye base ni roba máquinas instaladas; mercado debita y entrega exactamente una vez. Probar además caída de servidor durante transferencias, límites de equipo, reserva de plazas y expiración de cajas.

## 25. Registro de pendientes y reglas de trabajo
Pendientes de diseño: catálogos y costos de armas/naves/recetas; función de nave especial; dimensiones de cajas modulares e industriales; tasas de extracción, energía y procesamiento; duración día/noche; fórmula de combustible/carbono; restricciones exactas de investigación; mercado y abuso logístico; casos límite de reparación y recuperación; onboarding con sistemas recién nacidos; generación inicial de edades; tutorial; UI, audio y arte final. Pendientes técnicos: motor, red, persistencia, seguridad, escalado, hosting, presupuesto y publicación Steam. Monetización y requisitos mínimos de PC no definidos.

Instrucción para Claude: leer el GDD completo antes de implementar. Primero devolver una propuesta de arquitectura, dependencias, riesgos y plan incremental con archivos/módulos sugeridos. Señalar ambigüedades sin resolverlas silenciosamente. Mantener un registro de decisiones y cambios; solicitar aprobación para modificar reglas confirmadas. Usar valores [B] configurables y marcar [P] como pendientes o stubs explícitos. No presentar prototipos como sistemas terminados ni prometer capacidad de 100 jugadores sin pruebas. Priorizar una versión jugable pequeña y verificable antes de ampliar contenido.
