# Contradicciones y preguntas abiertas

Ninguna se resuelve sin decisión de rama. Al cerrarse, se mueve a DECISIONS.md.

## Etapa 2: planeta rocoso

La escena usa valores de prueba. No bloquean la minería manual, pero hay que fijarlos antes de dar el planeta por terminado.

13. **Duración del día (§4, [P]).** La prueba usa 10 minutos por ciclo, mitad día y mitad noche.
14. **Tamaños de planeta (§4).** El GDD nombra pequeño, mediano, grande y gigante sin medidas. La prueba usa 500 m de radio
    (unos 7 minutos corriendo para dar la vuelta) con los 40 yacimientos T1 propuestos para el pequeño.
15. **Pendientes (§6).** El GDD no dice si hay laderas que no se puedan subir. Hoy se puede subir cualquiera; el terreno llega
    a unos 54° en unos pocos triángulos.

## Etapa 3: personaje y minería manual

La escena usa valores de prueba (ver `stages/etapa-3.md`); los datos siguen en `null`.

16. **Daño por caída (§6).** El GDD lo confirma sin números: desde qué altura duele y desde cuál deja herido.
17. **Minería manual (§4, §6).** Alcance, ritmo y si se puede minar caminando o saltando (hoy sí).
18. **Herido (§6).** Velocidad al arrastrarse y si una caída estando herido lo mata (hoy no: el GDD solo nombra impactos de arma o melee).

## Etapa 4: nave básica

19. ~~Salto de la nave básica~~: cerrada, ver DECISIONS.md #016.
20. **Números de la nave básica (§4, §12, §13).** Velocidad normal y choque que la destruye. La referencia dice velocidad "baja - media"
    y 16 slots de almacenamiento; falta confirmar que esos 16 slots son la capacidad definitiva.
21. **Interior de la nave (§2).** Si se puede caminar por dentro, en tierra o en vuelo, o si solo se ocupan asientos.
22. **Atropellar (§4, §12).** Qué pasa si la nave golpea a un jugador a pie. Hoy lo atraviesa.

## Etapa 5: base nivel 1

23. **Estacionamiento de las bases T2 y T3 (§9).** La referencia de rama dice "hasta 3 naves" y "hasta 5 naves"; el GDD dice 2 y 2.
    No afecta a la base T1, que tiene 1 en los dos.
24. **Energía de la base (§9).** La referencia nombra "energía base"; el GDD solo define energía para las instalaciones de los planetas.
25. **Caerse de la base (§9).** El GDD no dice qué pasa si un jugador a pie salta fuera de la cubierta. Hoy cae al planeta, muere por
    la caída y reaparece en la base.
26. **Caja del mercado (§18).** Es una caja exclusiva de la base, aparte de las 4. Todavía no tiene lugar en el modelo.
27. ~~Salida de la base~~: cerrada, ver DECISIONS.md #020.
28. **Volver con el estacionamiento lleno (§9).** La nave queda flotando afuera, pero "acceso solo mediante nave" no dice cómo entra a pie
    el piloto. No pasa en la prueba, que tiene una sola nave.
29. **Entrar a una base ajena (§16).** Falta definir cómo entran los atacantes. Hoy la entrada ajena frena a naves y personajes.
30. **Pedir la nave (§12).** Desde qué lugar de la base se pide, si tarda y qué pasa si hay alguien a bordo. Hoy se pide desde la sala
    o el fondo del hangar, llega al instante y con alguien a bordo no se puede.

## Inventario (etapa 6)

31. **Traje e inventario (§7).** El GDD agranda el inventario con cada tier de traje. Con las mochilas (DECISIONS #022) falta decidir
    si el traje lo sigue agrandando.
32. **Rendimiento de la roca en bruto (§4, §8, §12).** Cuánto material refinado da cada roca y cuánto tarda en salir del yacimiento
    (DECISIONS #021).

## Bloquean fases 2 a 3

1. ~~Titanio y onboarding~~: cerrada, ver DECISIONS.md #007.
2. ~~Modelo del traje~~: cerrada, ver DECISIONS.md #008.
3. **Mesa de investigación y tier de base (§15, §17).** Mesa con conocimientos de base alta instalada en base baja; dónde se fabrica; qué mesa se usa si hay varias.
4. **Buffer sin refinador (§10).** ¿Destruye material o solo se llena?
5. **Proporción 2:1 (§11).** ¿Refinado o procesado?
6. **Tier de productos multicomponente (§5, §8).** Regla de stack para recetas con varios tiers.
7. **Petróleo y combustible T1 (§9, §11, §13).** ¿El tanque guarda petróleo refinado (= combustible T1)? ¿Qué consume el procesador nivel 1?

## Bloquean fases 4 a 6

8. **Combustible y carbono desde base (§13).** De qué base se descuenta; la "regla previa" citada no está en el GDD; abastecimiento en base de compañero.
9. **Muerte voluntaria fuera del estado herido (§6, §12).**
10. **Torretas de base e industriales (§9, §10, §16).** ¿Mismo ítem?
11. **Compra de bases (§9).** Precio, pago, sin slots libres.
12. **Dimensiones y capacidad de cajas modulares (§8, §10).**

## Ya marcados [P] en el GDD

Ver GDD §25.
