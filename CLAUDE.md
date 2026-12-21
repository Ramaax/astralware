# Astralware: contexto para Claude

Juego multijugador de supervivencia espacial PvP para Steam. Diseñador y único desarrollador: rama.

## Fuentes de verdad
- `docs/GDD.md`: diseño. Sin marca = confirmado; [B] = balance configurable; [P] = pendiente.
- `docs/DECISIONS.md`: decisiones posteriores al GDD. Prevalece la más reciente del diseñador.
- `docs/OPEN_QUESTIONS.md`: contradicciones y dudas abiertas.
- `docs/stages/`: alcance, criterios y resultado de cada etapa.

## Reglas de trabajo (de rama)
- Respetar todas las mecánicas confirmadas. No cambiar decisiones de diseño sin consultar.
- No inventar funcionalidades que no estén en el GDD o en DECISIONS.md.
- Señalar contradicciones y pendientes en OPEN_QUESTIONS.md en lugar de resolverlas en silencio.
- Desarrollar por etapas y verificar cada sistema antes de pasar al siguiente.
- Mantener actualizados DECISIONS.md, OPEN_QUESTIONS.md, CHANGELOG.md y docs/stages/.
- No presentar prototipos como sistemas terminados ni prometer 100 jugadores sin pruebas.

## Arquitectura
- `src/Astralware.Core`: reglas en C# puro. **C# 9 y netstandard2.1** (Unity 6 usa Mono). Sin `record`,
  sin `init`, sin namespaces de archivo, sin APIs que no existan en .NET Standard 2.1.
  Cada archivo empieza con `#nullable enable` (Unity ignora el `<Nullable>` del csproj).
  Sin campos estáticos: Unity 6.7 avisa (UAL0010/UAL0013) y pide atributos del motor.
  Es a la vez proyecto .NET y paquete local de Unity (`package.json`, `Runtime/Astralware.Core.asmdef`).
- `data/balance/`: valores en JSON. Cada campo declara su estado (`confirmed`, `balance`, `pending`).
  Los pendientes valen `null` y se leen con `PendingDesignException.Require`.
- `tests/Astralware.Core.Tests`: xUnit. `ConfirmedRulesTests` bloquea los valores confirmados del GDD:
  si falla, se cambió una regla confirmada y hace falta aprobación de rama.
- `unity/`: proyecto Unity 6000.7.1f1 (6.7 LTS; cliente y servidor dedicado). Servidor autoritativo siempre.
- Todo lo que dependa del tiempo recibe `IServerClock`; nunca leer la hora del sistema en reglas.
- La compilación .NET sale a `artifacts/` para que Unity no importe bin/obj.

## Comandos
- `dotnet test Astralware.slnx`: compila y pasa los tests de reglas.

## Idioma
Documentación, mensajes y nombres de tests en español; identificadores de código en inglés.
