# WhenMusicArise.Infrastructure

Implementaciones concretas de los contratos de `Domain` y `Application`.

## Responsabilidad

| Carpeta prevista | Contenido | Fase | Estado |
| :--- | :--- | :--- | :--- |
| `Configuration/` | `SystemConfigPathResolver`, `JsonSettingsRepository` | 1 | ✅ Implementada |
| `Downloads/` | `YtDlpEngine`, `YtDlpOutputParser`, `StagingManager` | 2 | ⏳ Pendiente |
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

> `Configuration/` está completa en la Fase 1; el resto se implementa en las Fases 2 a 5.
