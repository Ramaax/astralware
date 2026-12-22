# Prueba 1c: Unity Netcode 7.3 con GhostObjects

Proyecto Unity aparte, solo para comparar con FishNet (etapa 1, paso 1c). No es parte del juego.
Va separado para no meter Entities, Burst y el arranque automático de Unity Netcode en el proyecto principal.
Si se elige FishNet en 1e, esta carpeta se puede borrar.

- Unity 6000.7.1f1. Paquetes: `com.unity.netcode` 7.3.0 (trae Entities y Burst) y la biblioteca de reglas
  (`com.astralware.core`), con el mismo motor de movimiento que 1a y 1b.
- Los scripts de planeta y de consultas de física son copias de los de `unity/Assets/Astralware/Scripts/Prototype`.
- Escena y build: `-executeMethod Astralware.Netcode1c.Editor.Builder1c.BuildAll`, sale en `Builds/Prueba1c/Astralware1c.exe`.
- Argumentos: `-server`, `-client`, `-address IP`, `-port N` (7979), `-bot`, `-seed N`, `-duration S`.
  La red simulada de Unity Netcode solo existe en el cliente y en builds de desarrollo:
  `--loadNetworkSimulatorJsonFile ruta.json` (o `--createNetworkSimulatorJsonFile` para generar uno por defecto).
