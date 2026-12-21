# Astralware

Videojuego multijugador de supervivencia espacial PvP para PC (Steam). Nombre de trabajo.

- Fuente de verdad del diseño: [docs/GDD.md](docs/GDD.md) (v1.0, 21/12/2026).
- Decisiones: [docs/DECISIONS.md](docs/DECISIONS.md).
- Contradicciones y pendientes: [docs/OPEN_QUESTIONS.md](docs/OPEN_QUESTIONS.md).
- Historial: [docs/CHANGELOG.md](docs/CHANGELOG.md).
- Etapas del prototipo: [docs/stages/](docs/stages/).

## Estado

Etapa 0 (fundaciones) completada, pendiente de revisión. Ver [docs/stages/etapa-0.md](docs/stages/etapa-0.md).

```
dotnet test Astralware.slnx
```

## Stack

- Motor: Unity 6000.7.1f1 (6.7 LTS), C#.
- Biblioteca de reglas: C# 9 / .NET Standard 2.1, independiente del motor.
- Backend: ASP.NET Core (.NET 10). Persistencia: PostgreSQL.
- Red: FishNet o Netcode for GameObjects, se elige en la etapa 1.

## Estructura prevista

```
docs/        GDD, decisiones, pendientes, etapas
data/        balance [B] y stubs [P] en JSON/YAML
src/         Astralware.Core, Protocol, Backend, Persistence
unity/       proyecto Unity (cliente y servidor dedicado)
tests/       tests de reglas e integración
tools/       bots de carga y scripts
```
