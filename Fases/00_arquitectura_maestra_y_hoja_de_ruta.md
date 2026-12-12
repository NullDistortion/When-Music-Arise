# Arquitectura Maestra: When Music Arise (C# / Avalonia UI)

## 1. Propósito y Alcance

When Music Arise es un descargador de música de escritorio con integración de etiquetadores
(MusicBrainz Picard y alternativas). Este documento define la arquitectura, las reglas de diseño,
el stack técnico y la hoja de ruta de la aplicación definitiva en
**C# (.NET 11) + Avalonia UI 11**.

El objetivo es mantener una aplicación de escritorio multiplataforma (Windows, Linux y macOS),
completamente desacoplada de la interfaz gráfica, con inyección de dependencias nativa, validación
estricta en tiempo de compilación y cero rutas o secretos quemados.

El repositorio es 100 % nativo en C#: la Fase 06 eliminó el código Python heredado, sus
dependencias y sus pruebas.

---

## 2. Estructura Actual del Repositorio

```text
When-Music-Arise/
├── .github/workflows/ci.yml            # Build, pruebas y publicación de humo
├── Fases/                              # Especificaciones de la migración
├── src/
│   ├── WhenMusicArise.Domain/          # Capa más interna, sin dependencias externas
│   │   ├── Contracts/                  # Configuración, fuentes multimedia y autenticación
│   │   ├── Entities/                   # AppSettings, DownloadRequest/Result, ResolvedMediaRequest
│   │   └── Enums/                      # Calidad, formato, autenticación y fallos de descarga
│   ├── WhenMusicArise.Application/     # Casos de uso y orquestación
│   │   ├── DependencyInjection/        # AddApplication()
│   │   ├── Processes/                  # IExternalProcessLauncher
│   │   ├── Settings/                   # IAppSettingsService, AppSettingsService
│   │   └── Theming/                    # WCAG, presets y normalización de temas
│   ├── WhenMusicArise.Infrastructure/  # Implementaciones concretas
│   │   ├── Authentication/            # Estrategias anónima, navegador y cookies.txt
│   │   ├── Binaries/                   # Releases de GitHub, SHA-256 y manifest
│   │   ├── Configuration/              # SystemConfigPathResolver, JsonSettingsRepository, JsonThemeRepository
│   │   ├── Downloads/                  # YtDlpEngine, argumentos, parser, staging y clasificador
│   │   ├── DependencyInjection/        # AddInfrastructure()
│   │   ├── Processes/                  # Runner redirigido, ProcessTreeKiller y lanzador de escritorio
│   │   ├── Sources/                    # Estrategias por plataforma, resolver y puente de Spotify
│   │   └── Tagging/                    # Picard, Mp3tag, Kid3, TagLibSharp y resolver
│   └── WhenMusicArise.Presentation/    # Avalonia UI 11 + MVVM (composition root)
│       ├── DependencyInjection/        # AddPresentation()
│       ├── Messages/                   # SettingsSavedMessage, ThemePreviewMessage, ...
│       ├── Services/                   # ThemeApplicatorService, selectores y confirmaciones
│       ├── ViewModels/                 # MainWindow, Downloads, Settings, Appearance, ConfirmationDialog
│       └── Views/                      # Vistas .axaml y code-behind mínimo
├── tests/
│   ├── WhenMusicArise.Domain.Tests/
│   ├── WhenMusicArise.Application.Tests/
│   └── WhenMusicArise.Infrastructure.Tests/
├── Directory.Build.props               # net11.0, nullable, analizadores y advertencias como errores
├── Directory.Packages.props            # Versiones NuGet centralizadas
├── global.json                         # SDK 11.0.100 con rollForward latestFeature
├── WhenMusicArise.sln
└── README.md
```

> La Fase 06 completó la purga del código legacy de Python; este árbol refleja únicamente la
> solución C#.

---

## 3. Reglas de Dependencia (Clean Architecture)

```text
WhenMusicArise.Presentation
        │
        ├──► WhenMusicArise.Application ──► WhenMusicArise.Domain
        │
        └──► WhenMusicArise.Infrastructure ──► WhenMusicArise.Application
                                                   │
                                                   └──► WhenMusicArise.Domain
```

1. **Domain:** no referencia ningún proyecto interno ni paquete de UI. Contiene las entidades
   (`AppSettings`, `DownloadJob`, `TrackItem`), los enums de dominio y los contratos
   (`IConfigPathResolver`, `ISettingsRepository`).
2. **Application:** referencia únicamente a `Domain`. Contiene los casos de uso de configuración
   (`AppSettingsService`), la abstracción de procesos externos (`IExternalProcessLauncher`) y el
   registro `AddApplication()`. Nunca conoce Infrastructure ni Presentation.
3. **Infrastructure:** referencia a `Domain` y `Application`. Implementa los contratos
   (`SystemConfigPathResolver`, `JsonSettingsRepository`, `ShellExternalProcessLauncher`) y expone
   `AddInfrastructure()`.
4. **Presentation:** referencia a `Application`, `Domain` e `Infrastructure`, pero solo el
   *composition root* (`App.axaml.cs`) registra las implementaciones de `Infrastructure`. Contiene
   vistas, ViewModels, servicios de UI, mensajería y el registro `AddPresentation()`; no aloja
   lógica de negocio.

### Guardas de arquitectura

Cada proyecto de pruebas valida las reglas en tiempo de ejecución mediante `LayerDependencyTests`:

- `Domain.Tests` prohíbe referencias a Application, Infrastructure y Presentation.
- `Application.Tests` prohíbe referencias a Infrastructure y Presentation.
- `Infrastructure.Tests` prohíbe referencias a Presentation.

---

## 4. Stack y Estándares Técnicos Obligatorios

- **Framework:** `.NET 11` (`net11.0`), SDK `11.0.100` con `rollForward: latestFeature`,
  `LangVersion: latest`, `Nullable` e `ImplicitUsings` habilitados y compilación determinista.
- **Calidad:** `EnableNETAnalyzers`, `AnalysisLevel: latest`, `EnforceCodeStyleInBuild` y
  `TreatWarningsAsErrors`. La compilación debe finalizar con **0 advertencias y 0 errores**.
- **Paquetes NuGet centralizados** en `Directory.Packages.props`:
  - Avalonia `11.3.23` (Desktop, Fluent, Fonts.Inter y Diagnostics solo en Debug).
  - `CommunityToolkit.Mvvm` `8.4.2`.
  - `Microsoft.Extensions.DependencyInjection` `11.0.1`.
  - Pruebas: xUnit `2.9.3`, xUnit runner `3.1.5`, Test SDK `17.14.1` y coverlet `6.0.4`.
- **UI y MVVM:** `Avalonia UI 11.x` + `CommunityToolkit.Mvvm` (`ObservableObject`,
  `[ObservableProperty]`, `[RelayCommand]`). Prohibida la lógica de negocio en code-behind.
- **Compiled Bindings:** `AvaloniaUseCompiledBindingsByDefault` está activo; cada vista declara
  `x:DataType` y los bindings clásicos no están permitidos.
- **Asincronía y cancelación:** todo I/O (red, disco y subprocesos) es `async/await` y propaga
  `CancellationToken`. Los estados observables se actualizan en `Dispatcher.UIThread` cuando
  provienen de hilos secundarios.
- **Mensajería:** `WeakReferenceMessenger` para desacoplar ViewModels (por ejemplo,
  `SettingsSavedMessage` actualiza el saludo de la ventana principal).
- **Escritura atómica:** los ajustes se escriben en `settings.json.tmp` y se promueven con
  `File.Move(..., overwrite: true)`. Las descargas usarán `.wma_staging` antes de moverse a su
  destino final.
- **Rutas multiplataforma:** `Environment.SpecialFolder`, `Path.Combine` y resolución dinámica de
  la carpeta de configuración; nunca separadores `\` hardcodeados.
- **Composition root:** `App.axaml.cs` construye el contenedor con `AddApplication()`,
  `AddInfrastructure()` y `AddPresentation()`, resuelve `MainWindow` y libera el proveedor al salir.

---

## 5. Configuración Persistente (Implementada en Fase 01)

La carpeta de configuración activa se resuelve con esta prioridad:

1. Variable de entorno `WMA_CONFIG_DIR`.
2. Archivo puntero `config_dir.txt` dentro de la carpeta estándar.
3. Carpeta estándar del sistema:
   - Windows: `%APPDATA%\WhenMusicArise`.
   - Linux y macOS: `~/.config/when-music-arise`.

Comportamiento vigente:

- `settings.json` se guarda en la carpeta activa con nombres camelCase, enums como texto, JSON
  indentado y tolerancia a comentarios y comas finales. Incluye el formato de nombrado, la calidad
  y el formato de audio preferidos, y el modo de acceso (anónimo, navegador o `cookies.txt`).
- `theme.json` se guarda en la misma carpeta activa con los tokens del tema, el layout y el efecto
  cristal; un archivo ausente o corrupto usa el preset **Oscuro (Dracula)**.
- Si el archivo no existe o está corrupto, la aplicación arranca con valores predeterminados y sin
  errores crudos. Si `DownloadDirectory` está vacío se sugiere la carpeta de Música del sistema.
- En el primer inicio (sin `settings.json`) se abre automáticamente **Configuración** para revisar
  las rutas.
- Al guardar con una carpeta de configuración distinta, los ajustes se migran y el puntero queda
  actualizado. Un valor vacío vuelve a la carpeta predeterminada.
- El restablecimiento de fábrica solicita confirmación, elimina el JSON y el puntero, y devuelve
  los valores originales.
- La UI permite elegir carpetas y el ejecutable del etiquetador mediante `TopLevel.StorageProvider`;
  la barra superior abre la estrategia de etiquetado resuelta y muestra el saludo del usuario.

---

## 6. Hoja de Ruta y Estado

| Fase | Documento | Alcance principal | Estado |
| :--- | :--- | :--- | :--- |
| **00** | [`00_arquitectura_maestra_y_hoja_de_ruta.md`](00_arquitectura_maestra_y_hoja_de_ruta.md) | Solución Clean Architecture, MVVM, DI, CI y guardas de capas. | ✅ Completada |
| **01** | [`fase_1_core_persistencia_y_primer_inicio.md`](fase_1_core_persistencia_y_primer_inicio.md) | Dominio, persistencia JSON atómica, navegación y primer inicio. | ✅ Completada |
| **02** | [`fase_2_motor_de_descarga_staging_y_cancelaci_n_at_mica.md`](fase_2_motor_de_descarga_staging_y_cancelaci_n_at_mica.md) | `YtDlpEngine`, staging `.wma_staging`, cancelación del árbol de procesos, metadatos y `FileNamingFormat`. | ✅ Completada |
| **03** | [`fase_3_estrategias_de_fuentes_y_autenticaci_n.md`](fase_3_estrategias_de_fuentes_y_autenticaci_n.md) | Estrategias YouTube, SoundCloud, Bandcamp, Spotify y autenticación con cookies. | ✅ Completada |
| **04** | [`fase_4_auto_actualizador_de_binarios_con_verificaci_n_sha_256.md`](fase_4_auto_actualizador_de_binarios_con_verificaci_n_sha_256.md) | Actualizador de `yt-dlp`, `ffmpeg` y `deno` con verificación SHA-256. | ✅ Completada |
| **05** | [`fase_5_temas_wcag_layouts_y_strategy_para_etiquetadores.md`](fase_5_temas_wcag_layouts_y_strategy_para_etiquetadores.md) | Temas WCAG AA, layouts adaptativos y Strategy para etiquetadores. | ✅ Completada |
| **06** | [`fase_6_purga_de_python_y_cierre_de_migraci_n.md`](fase_6_purga_de_python_y_cierre_de_migraci_n.md) | Purga total de Python y cierre definitivo de la migración. | ✅ Completada |

### Entregado en las fases 00, 01, 02, 03, 04, 05 y 06

- Solución con cuatro proyectos de producción y tres de pruebas, gobernada por `global.json`,
  `Directory.Build.props` y `Directory.Packages.props`.
- Inyección de dependencias por capa con un único composition root en Presentation.
- Persistencia de configuración con resolución multiplataforma de rutas, escritura atómica,
  migración de carpeta y restablecimiento de fábrica.
- Ventana principal Avalonia con navegación **Descargas / Configuración / Apariencia / Abrir
  Etiquetador**, asistente de primer inicio, saludo configurable y notificaciones.
- Motor `YtDlpEngine` con descarga a staging, conversión a MP3, metadatos ID3v2, limpieza del
  título, tres formatos de nombrado y promoción con resolución de colisiones.
- Cancelación atómica del árbol de procesos de `yt-dlp` y `ffmpeg`; el staging se elimina tanto en
  éxito como en error o cancelación.
- Vista de Descargas con URL, selector de formato persistente, progreso en tiempo real y comandos
  de descargar/cancelar.
- Flujo de CI multiplataforma y publicación de humo para `win-x64`, `linux-x64` y `osx-arm64`.
- Catálogo multi-fuente con `IMediaSourceStrategy` para YouTube/YouTube Music, SoundCloud,
  Bandcamp/Archive.org/Jamendo, Spotify y un fallback genérico. El resolver antepone siempre las
  estrategias específicas al fallback.
- Puente de Spotify basado solo en metadatos públicos (página/oEmbed): construye
  `ytsearch1:<Artista> - <Título>` y muestra un aviso explícito en la UI; no descarga audio de
  Spotify ni elude su DRM.
- Estrategias de autenticación `AnonymousAuthStrategy`, `BrowserCookiesAuthStrategy`
  (`--cookies-from-browser`, Firefox recomendado) y `CookiesFileAuthStrategy` (`--cookies`), con
  detección preventiva de procesos de Chrome/Edge/Brave y mensaje accionable en español.
- Clasificador `YtDlpErrorClassifier` para restricción de edad, bot/firma (HTTP 403), contenido
  privado o de miembros, restricción geográfica y contenido no disponible; los errores que
  requieren sesión ofrecen un acceso directo a **Configuración > Acceso y Sesiones**.
- Selectores de calidad **Máxima / Equilibrada / Ligera** y formato **MP3 / Original** en todas las
  estrategias, persistidos en `AppSettings`, con soporte de colecciones y promoción de múltiples
  archivos de audio.
- Auto-actualizador `IBinaryManager` con carpeta de usuario multiplataforma, `manifest.json` atómico
  (versión, fecha y `ETag`) y consulta a GitHub Releases en segundo plano con intervalo de 12 horas,
  `If-None-Match` y respuestas `304 Not Modified`.
- Descarga de `yt-dlp` por plataforma/arquitectura, verificación obligatoria contra `SHA2-256SUMS`,
  reemplazo atómico, permisos `+x` en Unix y conservación del binario anterior ante cualquier fallo
  de integridad.
- Diagnóstico `Instalado / Faltante` de `yt-dlp`, `ffmpeg` y `deno` en **Configuración > Estado del
  Motor**, comprobación manual, progreso de actualización y descarga asistida de las dependencias
  externas. La ventana principal avisa de nuevas versiones con la advertencia de error 403 y una
  acción directa de instalación/actualización.
- Tema persistente en `theme.json` con presets **Claro**, **Oscuro (Dracula)**, **Punk**, **Tecno** y
  **Kawaii**, edición de tokens, fuente, radio, saludo y efecto cristal con vista previa inmediata y
  aplicación en caliente mediante `DynamicResource`.
- `WcagContrastService` calcula luminancia y ratio WCAG 2.1, advierte por debajo de `4.5:1`, corrige
  el contraste automáticamente y elige blanco/negro para el texto de los botones.
- Layouts **Estándar**, **Bento Grid** y **Reproductor compacto** enlazados al mismo
  `DownloadsViewModel`, sin duplicar la lógica de descarga.
- Contratos `IAudioTaggerStrategy`/`ITaggerStrategyResolver` e implementaciones para MusicBrainz
  Picard, Mp3tag, Kid3 y un etiquetador integrado con TagLibSharp. La barra superior y la finalización
  de descargas usan la estrategia resuelta, con respaldo seguro si falta el ejecutable.
- `ThemeApplicatorService` usa `AcrylicBlur`/`Mica` con respaldo sólido y ajusta la variante Fluent
  clara/oscura según la luminancia del fondo.
- Purga completa del código Python (`main.py`, `src/controller`, `src/models`, `src/services`,
  `src/utils`, `src/view`, pruebas de `pytest`, `pyproject.toml`, `venv`, cachés y compilaciones
  legacy). `.gitignore` conserva únicamente reglas de .NET/Avalonia, binarios externos, staging y
  secretos.

### Cierre de la migración

Las fases 00 a 06 están completas. El repositorio es 100 % C# y la compilación limpia junto con las
180 pruebas en verde habilitan el etiquetado de la release `v3.0.0`.

---

## 7. Pruebas y Calidad

La suite se ejecuta con:

```powershell
dotnet test WhenMusicArise.sln --configuration Release
```

Estado verificado actual: **180 pruebas en verde** (0 errores, 0 omitidas).

| Proyecto | Pruebas | Cobertura funcional |
| :--- | :---: | :--- |
| `WhenMusicArise.Domain.Tests` | 1 | Guarda de dependencias del dominio. |
| `WhenMusicArise.Application.Tests` | 27 | Guarda de dependencias, 6 casos de uso de configuración y 20 pruebas de contraste WCAG. |
| `WhenMusicArise.Infrastructure.Tests` | 152 | Arquitectura, persistencia, argumentos y progreso de `yt-dlp`, staging, motor de descarga, cancelación real de procesos, estrategias de fuente, autenticación, parser de Spotify, clasificación de errores, releases de GitHub, gestión de binarios, integridad SHA-256, temas y resolución de etiquetadores. |

Reglas:

- Ninguna fase se cierra sin pruebas unitarias o de integración en verde.
- Las guardas de arquitectura deben mantenerse pasando en cada cambio.
- Las pruebas de infraestructura usan carpetas temporales aisladas y no tocan la configuración real.

---

## 8. Integración Continua

`.github/workflows/ci.yml` se ejecuta en cada push a `main` y en cada *pull request*:

1. **Build & test** en `windows-latest`, `ubuntu-latest` y `macos-latest` con .NET `11.0.x`:
   `dotnet restore`, `dotnet build --configuration Release` y `dotnet test --no-build`.
2. **Publish smoke** para `win-x64`, `linux-x64` y `osx-arm64` con publicación autocontenida del
   proyecto Presentation en `artifacts/publish/{rid}`.

Como `TreatWarningsAsErrors` está activo, cualquier advertencia rompe la compilación.

---

## 9. Criterios de Calidad y Documentación

- Actualizar el `README.md` al cerrar cada fase para reflejar las capacidades reales de la versión C#.
- Mantener este documento sincronizado cuando cambien la arquitectura, el stack o la hoja de ruta.
- Documentar cada fase en `Fases/` antes de implementarla y actualizar su estado al terminarla.
- No introducir secretos, `settings.json`, cookies, binarios descargados ni staging en el control de
  versiones; `.gitignore` ya cubre esos artefactos.
- Mantener el repositorio sin código Python ni dependencias heredadas; la suite C# es la única
  fuente de verdad.
