# WhenMusicArise.Infrastructure

Implementaciones concretas de los contratos de `Domain` y `Application`.

## Responsabilidad

| Carpeta prevista | Contenido | Fase | Estado |
| :--- | :--- | :--- | :--- |
| `Configuration/` | `SystemConfigPathResolver`, `JsonSettingsRepository` | 1 | ✅ Implementada |
| `Downloads/` | `YtDlpEngine`, `YtDlpArgumentBuilder`, `YtDlpProgressParser`, `StagingWorkspaceManager` | 2 | ✅ Implementada |
| `Processes/` | `SystemExternalProcessRunner`, `ProcessTreeKiller`, `ShellExternalProcessLauncher` | 2 | ✅ Implementada |
| `Sources/` | Estrategias YouTube, SoundCloud, Bandcamp, Spotify, fallback | 3 | ⏳ Pendiente |
| `Authentication/` | Cookies de navegador/archivo, clasificador de errores | 3 | ⏳ Pendiente |
| `Updates/` | GitHub Releases, verificación SHA-256, manifest | 4 | ⏳ Pendiente |
| `Tagging/` | Estrategias Picard, Mp3tag, Kid3, TagLibSharp | 5 | ⏳ Pendiente |

## Reglas

- Prohibido referenciar `WhenMusicArise.Presentation`.
- Procesos de descarga asíncronos y sin ventana (`UseShellExecute = false`, `CreateNoWindow = true`);
  las herramientas de escritorio se abren con el shell del sistema.
- Rutas multiplataforma con `Environment.SpecialFolder` y `Path.Combine`.
- Pruebas en `WhenMusicArise.Infrastructure.Tests`.

> `Configuration/`, `Downloads/` y `Processes/` están completos tras la Fase 2; el resto se
> implementa en las Fases 3 a 5.
