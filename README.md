# When Music Arise — rama `implementacioC#` (C#/.NET + Avalonia UI)

Aplicación de escritorio nativa escrita en **C#/.NET 11** con **Avalonia UI 11**, organizada con
Clean Architecture, MVVM (`CommunityToolkit.Mvvm`) e inyección de dependencias. Permite descargar
audio desde enlaces HTTP(S) mediante `yt-dlp`, convertirlo a MP3 o conservar el formato original,
y abrir opcionalmente una herramienta de etiquetado.

Esta rama (`implementacioC#`) contiene la migración nativa en C#/.NET y no versiona código Python.
La rama `main` conserva la implementación Python del proyecto. Ambas ramas comparten las
convenciones de carpeta de configuración descritas más abajo, aunque usan archivos de estado con
nombres distintos.

## Requisitos

- **SDK de .NET 11**. `global.json` solicita la versión `11.0.100` con
  `"rollForward": "latestFeature"`, y `Directory.Build.props` fija `TargetFramework` en `net11.0`.
- Windows, Linux o macOS para ejecutar la interfaz Avalonia de escritorio.
- `Directory.Build.props` activa `Nullable`, `ImplicitUsings`, `Deterministic`,
  `EnableNETAnalyzers`, `AnalysisLevel=latest`, `EnforceCodeStyleInBuild` y
  `TreatWarningsAsErrors=true`; las advertencias hacen fallar la compilación.
- Los proyectos no fijan `RuntimeIdentifier` ni `SelfContained`: `dotnet run` utiliza el SDK y el
  runtime .NET 11 instalados. Las publicaciones autocontenidas se generan con
  `dotnet publish --self-contained true`.
- `WhenMusicArise.Presentation.csproj` genera un ejecutable `WinExe` llamado `WhenMusicArise`,
  con `AvaloniaUseCompiledBindingsByDefault=true`, manifiesto de aplicación e icono propios.

### Paquetes NuGet

Las versiones se gestionan centralizadamente en `Directory.Packages.props`
(`ManagePackageVersionsCentrally=true` y `CentralPackageTransitivePinningEnabled=true`):

- **UI, MVVM y DI:** `Avalonia`, `Avalonia.Desktop`, `Avalonia.Themes.Fluent`,
  `Avalonia.Fonts.Inter` y `Avalonia.Diagnostics` en `11.3.23` (`Avalonia.Diagnostics` solo se
  referencia en `Debug`); `CommunityToolkit.Mvvm` en `8.4.2`; `Microsoft.Extensions.DependencyInjection`
  en `11.0.1`.
- **Etiquetado:** `TagLibSharp` en `2.3.0` (referenciado por `WhenMusicArise.Infrastructure`).
- **Pruebas:** `coverlet.collector` en `6.0.4`, `Microsoft.NET.Test.Sdk` en `17.14.1`,
  `xunit` en `2.9.3` y `xunit.runner.visualstudio` en `3.1.5`.

### Binarios y herramientas externas

- `yt-dlp` es el motor de descarga. La aplicación puede instalarlo o actualizarlo en su carpeta
  gestionada desde GitHub Releases con verificación SHA-256, o detectarlo en las rutas indicadas
  en la sección de binarios.
- `ffmpeg` es necesario para la conversión de audio a MP3 (`-x --audio-format mp3`). La
  aplicación no lo descarga ni actualiza; `BinaryManager` diagnostica su presencia y versión
  (`ffmpeg -version`) y, si falta, ofrece abrir su página oficial
  (`https://ffmpeg.org/download.html`).
- `deno` se diagnostica como runtime de JavaScript ejecutando `deno --version`; la aplicación no
  lo descarga ni actualiza y, si falta, ofrece abrir `https://deno.com/`.
- MusicBrainz Picard, Mp3tag o Kid3 son opcionales y solo se necesitan si se elige una estrategia
  externa de etiquetado.

## Compilar, probar y ejecutar

Desde la raíz del repositorio:

```powershell
dotnet restore WhenMusicArise.sln
dotnet build WhenMusicArise.sln --configuration Release
dotnet test WhenMusicArise.sln --configuration Release
dotnet run --project src/WhenMusicArise.Presentation/WhenMusicArise.Presentation.csproj
```

Ejemplo de publicación autocontenida (el flujo de CI publica para `win-x64`, `linux-x64` y
`osx-arm64`):

```powershell
dotnet publish src/WhenMusicArise.Presentation/WhenMusicArise.Presentation.csproj `
  --configuration Release --runtime win-x64 --self-contained true `
  --output artifacts/publish/win-x64
```

## Estructura de la solución

```text
WhenMusicArise.sln
├── Directory.Build.props          # net11.0, nullable, analyzers, TreatWarningsAsErrors
├── Directory.Packages.props       # Versiones NuGet centralizadas
├── global.json                    # SDK 11.0.100 (rollForward: latestFeature)
├── src/
│   ├── WhenMusicArise.Domain/         # Entidades, enums y contratos
│   ├── WhenMusicArise.Application/    # Servicios de aplicación y theming
│   ├── WhenMusicArise.Infrastructure/ # Configuración, descargas, binarios, fuentes, auth y taggers
│   └── WhenMusicArise.Presentation/   # Avalonia UI, Views, ViewModels y composition root
└── tests/
    ├── WhenMusicArise.Domain.Tests/
    ├── WhenMusicArise.Application.Tests/
    └── WhenMusicArise.Infrastructure.Tests/
```

Referencias entre proyectos según los `.csproj`:

- `Domain` no referencia ningún otro proyecto.
- `Application` referencia solo `Domain`.
- `Infrastructure` referencia `Application` y `Domain`.
- `Presentation` referencia `Application`, `Domain` e `Infrastructure`, y registra los servicios
  en `App.axaml.cs`.

## Uso y flujo principal

- **Descargas**: `DownloadsView` aloja las variantes `DownloadsStandardView`,
  `DownloadsBentoView` y `DownloadsCompactView`, todas enlazadas al mismo `DownloadsViewModel`.
  Permite introducir una URL HTTP(S), elegir calidad (`Máxima`, `Equilibrada`, `Ligera`), formato
  de salida (`MP3` u `Original`), formato de nombre (`Artista - Canción`,
  `Artista - Canción - Álbum` o `Canción`), descargar, cancelar y ver progreso, errores y
  archivos finales.
- **Configuración**: `SettingsView` / `SettingsViewModel` agrupan rutas de descarga, estado del
  motor, acceso y sesiones (anónimo, cookies del navegador o `cookies.txt`), etiquetador, saludo
  e identidad, carpeta de configuración y restablecimiento.
- Si no existe `settings.json` en la carpeta de configuración activa, la ventana principal abre
  **Configuración** al iniciar y muestra un aviso de primer inicio.

## Red, APIs públicas y credenciales

La aplicación no usa claves API, tokens ni OAuth para sus consultas HTTP. Las peticiones HTTP se
hacen con `HttpClient` en `GitHubReleaseClient`, `BinaryManager` (descarga de `SHA2-256SUMS` y
del binario) y `SpotifyMetadataClient`; `yt-dlp` y las herramientas externas de etiquetado son
procesos aparte. La autenticación por cookies (navegador o `cookies.txt`) se pasa a `yt-dlp`, no
a estas consultas. La composition root crea un `HttpClient` de 10 minutos para el actualizador y
otro de 15 segundos para Spotify.

### GitHub Releases y actualización de `yt-dlp`

- `GitHubReleaseClient` consulta
  `https://api.github.com/repos/yt-dlp/yt-dlp/releases/latest` con `User-Agent: WhenMusicArise/1.0`
  y `Accept: application/vnd.github+json`.
- Si `manifest.json` contiene un `ETag`, envía `If-None-Match`; ante `304 Not Modified` no lee
  ningún JSON y conserva el tag del último release conocido (`LatestReleaseTag`) para calcular si
  hay actualización.
- Un `403 Forbidden` se convierte en un `HttpRequestException` con el aviso de que GitHub podría
  estar limitando las consultas. Al no haber credenciales ni token configurados, la aplicación
  depende de los límites de tasa anónimos de GitHub y puede recibir HTTP 403.
- **`BinaryManager.CheckForUpdatesAsync` se ejecuta automáticamente al iniciar**: al abrirse
  `MainWindow`, `MainWindowViewModel.InitializeAsync` lanza
  `CheckForUpdatesAsync(force: false)` en segundo plano. La comprobación respeta un intervalo
  mínimo de 12 horas usando `LastCheckedAtUtc` de `manifest.json` y no bloquea ni muestra errores
  de arranque. El botón **Buscar actualizaciones ahora** de Configuración llama con `force: true`.
  Esta comprobación solo consulta versiones y muestra el resultado o un aviso; la descarga e
  instalación solo ocurren cuando el usuario pulsa la acción de actualizar/instalar (`UpdateAsync`).
- `BinaryManager.UpdateAsync` solo actúa sobre `yt-dlp`; para `ffmpeg` y `deno`, la UI abre la
  página oficial devuelta por `GetOfficialDownloadPage`:
  1. Consulta el último release de GitHub sin `ETag` y selecciona el asset según plataforma y
     arquitectura: `yt-dlp.exe` en Windows; `yt-dlp_linux` (x64), `yt-dlp_linux_aarch64` (Arm64)
     o `yt-dlp_linux_armv7l` (Arm) en Linux; `yt-dlp_macos` en macOS.
  2. Exige que el release incluya el asset `SHA2-256SUMS`; si falta o no contiene un SHA-256
     válido para el asset seleccionado, cancela la actualización sin tocar el binario actual.
  3. Descarga el ejecutable a `yt-dlp.download.tmp` en la carpeta gestionada de binarios.
  4. `BinaryIntegrityVerifier` calcula el SHA-256 y solo si coincide reemplaza atómicamente el
     binario destino (y asigna permisos de ejecución en Linux/macOS). Si no coincide, elimina el
     temporal y conserva el motor anterior.
  5. Actualiza `manifest.json` con la versión instalada, la fecha de instalación, la última
     consulta, el último tag conocido y el `ETag`.

### Spotify

- `SpotifyMetadataClient` consulta dos fuentes públicas sin autenticación:
  1. `https://open.spotify.com/oembed?url=<url codificada>` para leer `title` y `author_name`.
  2. La página HTML pública de la URL de Spotify recibida, de la que `SpotifyMetadataParser`
     extrae título y artista desde metadatos Open Graph/Twitter, `<title>` o JSON-LD.
- Ambas consultas se ejecutan en paralelo con `User-Agent: WhenMusicArise/1.0` y
  `Accept-Language: es-ES,es;q=0.9,en;q=0.8`; si una falla, se conserva la información de la otra.
  Se prefiere el título y el artista de la página sobre oEmbed y se descarta el artista literal
  `Spotify`.
- `SpotifyMetadataBridgeStrategy` solo acepta URLs HTTP(S) de `open.spotify.com`, `spotify.com`,
  `play.spotify.com` o subdominios, con rutas de pista, álbum o playlist. No descarga audio de
  Spotify ni elude DRM: construye una búsqueda de YouTube (`ytsearch1:<consulta>`; la UI la
  describe como búsqueda en YouTube Music) para que `yt-dlp` busque contenido equivalente.
- **Ninguna vista ni ViewModel invoca `SpotifyMetadataClient` directamente.** El flujo real es:
  `DownloadsStandardView` / `DownloadsBentoView` / `DownloadsCompactView` → `DownloadsViewModel`
  → `IDownloadEngine` (`YtDlpEngine.DownloadAsync`) → `IMediaSourceResolver.ResolveAsync` →
  `SpotifyMetadataBridgeStrategy.ResolveAsync` → `SpotifyMetadataClient.GetMetadataAsync`.
  `DownloadsViewModel.DetectedPlatform` y `SourceNotice` solo consultan `TryResolve(uri)` para
  mostrar la plataforma y el aviso en la UI; no hacen peticiones HTTP.
- Al depender de HTML y oEmbed públicos sin credenciales, cambios en la página o en el endpoint de
  Spotify, bloqueos o respuestas no exitosas pueden impedir leer los metadatos y provocar el error
  correspondiente en la descarga.

## Etiquetadores (patrón Strategy)

Las estrategias implementan `IAudioTaggerStrategy` y están registradas en
`WhenMusicArise.Infrastructure.DependencyInjection.ServiceCollectionExtensions`:

| Estrategia | `Id` | Comportamiento |
| :--- | :--- | :--- |
| `BuiltInBasicTaggerStrategy` | `built-in` | Siempre disponible; usa `TagLibSharp` para completar Artista, Título y Álbum en archivos de audio locales sin ejecutable externo. |
| `MusicBrainzPicardStrategy` | `musicbrainz-picard` | Lanza el ejecutable configurado con los archivos completados que existan o, si no hay, con la carpeta de descarga. |
| `Mp3tagStrategy` | `mp3tag` | Lanza el ejecutable configurado con `/fp:<carpeta de descarga>`. |
| `Kid3Strategy` | `kid3` | Lanza el ejecutable configurado con los archivos completados existentes o, si no hay, con la carpeta de descarga. |

Selección y limitaciones vigentes en el código:

- `TaggerStrategyResolver.Resolve` usa la estrategia configurada si su `IsAvailable(path)` es
  verdadero. Si no, intenta inferir la herramienta por el nombre del ejecutable (subcadenas
  `picard`, `mp3tag` o `kid3`) y, si tampoco está disponible, devuelve la estrategia
  `built-in`. **El resolver no emite aviso, log ni excepción al caer al etiquetador integrado.**
  Como matiz de UI, `SettingsViewModel.TaggerAvailabilityHint` sí muestra en Configuración que se
  usará una alternativa segura cuando el ejecutable configurado no se encuentra.
- `TaggerLaunchSupport.ExecutableExists` comprueba
  `File.Exists(Path.GetFullPath(configuredPath.Trim()))` y captura rutas inválidas. No busca
  ejecutables en `PATH`: un nombre suelto se resuelve como ruta relativa al directorio de trabajo
  actual, por lo que en la práctica se debe indicar una ruta completa al archivo existente; un
  nombre como `picard.exe` no se encuentra solo por estar en `PATH`.
- Antes de lanzar una estrategia externa se exige que la carpeta de destino exista
  (`TaggerLaunchSupport.GetTargetDirectory`). Los archivos completados que no existan se omiten;
  si no queda ninguno, se pasa la carpeta de descarga (salvo en Mp3tag, que siempre usa `/fp:`).
- `BuiltInBasicTaggerStrategy` usa los archivos completados con extensión de audio reconocida; si
  no obtiene ninguno válido de la lista, enumera solo el nivel superior de la carpeta de destino.
  Completa campos vacíos (y sustituye el título si coincide con el nombre base del archivo) sin
  sobrescribir otros metadatos existentes, y obtiene los valores del nombre base:
  - `parts = baseName.Split(" - ", RemoveEmptyEntries | TrimEntries)`.
  - Con al menos dos partes: `Artist = parts[0]` y `Title = parts[1]`.
  - Con tres o más partes: `Album = string.Join(" - ", parts.Skip(2))`.
  - Por tanto, un título que contenga `" - "` se corta en la segunda parte y el resto se asigna
    a **Álbum**.
- Si el etiquetado automático está activado y falla, `DownloadsViewModel` añade el error al
  mensaje de estado sin convertir una descarga correcta en fallida. La barra superior también
  ofrece abrir la estrategia resuelta sobre la carpeta de descargas; si no hay carpeta
  configurada, lleva a Configuración con un aviso.

## Resolución de binarios y estado del motor

`BinaryPathResolver` resuelve los ejecutables (`yt-dlp`, `ffmpeg` y `deno`) en este orden (se
muestra el caso de `yt-dlp`):

1. **Carpeta gestionada de la aplicación:**
   - Windows: `%LOCALAPPDATA%\WhenMusicArise\bin` (vía
     `Environment.SpecialFolder.LocalApplicationData`, con alternativa
     `%USERPROFILE%\AppData\Local\WhenMusicArise\bin`).
   - Linux y macOS: `~/.local/share/WhenMusicArise/bin`.
   El nombre es `yt-dlp.exe` en Windows y `yt-dlp` en el resto.
2. **Junto al ejecutable de la aplicación:** `AppContext.BaseDirectory/<nombre>`.
3. **Subcarpeta `bin/` junto al ejecutable:** `AppContext.BaseDirectory/bin/<nombre>`.
4. **`PATH` del sistema**, recorriendo sus directorios.

Si no encuentra ninguno, `ResolveExecutionPath` devuelve el nombre simple del ejecutable
(`yt-dlp.exe` o `yt-dlp`). `YtDlpEngine` resuelve `yt-dlp` en cada descarga mediante
`IBinaryManager.GetExecutablePath`, de modo que una actualización surte efecto en la siguiente
descarga sin reiniciar.

`manifest.json` se guarda en la carpeta gestionada de binarios (no en la carpeta de
configuración) y conserva la versión instalada de `yt-dlp`, las fechas de instalación y última
consulta, el último release conocido y el `ETag`. El estado del motor muestra versión y ruta
detectadas para `yt-dlp`, `ffmpeg` y `deno`; solo `yt-dlp` tiene actualización/instalación
asistida desde la app.

## Configuración y estado

La carpeta de configuración activa se resuelve en este orden
(`SystemConfigPathResolver`):

1. Variable de entorno `WMA_CONFIG_DIR`, si no está vacía.
2. Contenido del archivo puntero `config_dir.txt`, ubicado en la carpeta predeterminada.
3. Carpeta predeterminada del sistema:
   - Windows: `%APPDATA%\WhenMusicArise` (se obtiene con
     `Environment.SpecialFolder.ApplicationData` y `WhenMusicArise`; si no está disponible,
     `<perfil>\AppData\Roaming\WhenMusicArise`).
   - Linux y macOS: `~/.config/when-music-arise`.

La carpeta activa se crea si no existe y las rutas admiten `~` como perfil del usuario. Si una
redirección personalizada no se puede crear por permisos o E/S, se usa la carpeta predeterminada
como respaldo. Al guardar el campo con una ruta no vacía se escribe `config_dir.txt` (UTF-8 sin
BOM) en la carpeta predeterminada; con el campo vacío se elimina el puntero. El botón de la UI
para usar la carpeta predeterminada rellena el campo con esa ruta, de modo que guardar escribe el
puntero hacia ella. `WMA_CONFIG_DIR` mantiene prioridad incluso después de restablecer el puntero.

Archivos de estado:

- **`settings.json`**: archivo exacto de `JsonSettingsRepository` en la carpeta de configuración
  activa. Se escribe de forma atómica mediante `settings.json.tmp` -> `settings.json`. Si falta o
  está corrupto, se cargan valores por defecto (carpeta de Música del sistema, formato
  `ArtistAndTrack`, calidad `Maximum`, salida `Mp3`, etiquetado automático desactivado, saludo
  visible, acceso anónimo). Guarda rutas de descarga y etiquetador, estrategia seleccionada,
  calidad/formato/nombrado preferidos, identidad/saludo y configuración de acceso.
- **`theme.json`**: archivo de `JsonThemeRepository` en la misma carpeta activa, escrito de forma
  atómica mediante `theme.json.tmp`.
- **`config_dir.txt`**: puntero de carpeta de configuración en la carpeta predeterminada, no en
  la activa.
- **`manifest.json`**: estado del actualizador de binarios en la carpeta gestionada de binarios.

El restablecimiento de fábrica de Configuración elimina `settings.json` y `settings.json.tmp`
(primero en la carpeta activa y después tras quitar el puntero), borra `config_dir.txt` y no
elimina `theme.json`. Si `WMA_CONFIG_DIR` está definida, la carpeta activa sigue siendo la de la
variable de entorno.

### Convivencia con la rama `main` (Python)

- La rama `main` usa las mismas rutas predeterminadas, la misma variable `WMA_CONFIG_DIR` y el
  mismo puntero `config_dir.txt` en la carpeta predeterminada. Cambiar la carpeta activa o el
  puntero desde una rama afecta a la resolución de la otra.
- `main` guarda sus datos en `traveller.json` y `artist.json`; esta rama usa `settings.json` y
  `theme.json` (además de `manifest.json` en la carpeta de binarios). Son nombres de archivo
  distintos: **`settings.json` no colisiona con `traveller.json` ni con `artist.json`**, y
  `theme.json` tampoco sobrescribe `artist.json`, por lo que ambos conjuntos pueden coexistir en
  la misma carpeta de configuración. La única coordinación compartida es la selección de la
  carpeta mediante `WMA_CONFIG_DIR` / `config_dir.txt`.

## `.gitignore` de esta rama

El `.gitignore` actual de `implementacioC#` ignora, entre otros:

- **Configuración y estado local:** `settings.json`, `settings.json.tmp`, `config_dir.txt`,
  `theme.json`, `manifest.json`.
- **Credenciales y secretos:** `*cookies*.txt`, `*.cookies`, `.env`, `.env.*` (salvo
  `.env.example`, exceptuado con `!.env.example`), `secrets.json`, `appsettings.Development.json`,
  `appsettings.*.local.json`, `*.pem`, `*.key`, `*.pfx`, `*.p12`.
- **Staging, descargas y binarios locales:** `.wma_staging/`, `*.part`, `*.ytdl`, `*.temp`,
  `*.tmp`, `yt-dlp*`, `ffmpeg*`, `ffprobe*`, `deno*`, `SHA2-256SUMS`.
- **Logs y salidas de herramientas:** `*.log`, `graphify-out/`, `repomix-output.*`.
- **Salidas .NET/Avalonia:** `**/bin/`, `**/obj/`, `**/TestResults/`, `coverage*.xml`,
  `coverage*.json`, `*.nupkg`, `artifacts/`.
- **IDEs y sistema operativo:** `.vs/`, `.vscode/`, `.idea/`, `*.user`, `*.suo`,
  `*.userosscache`, `*.sln.docstates`, `.DS_Store`, `Thumbs.db`, `Desktop.ini`.

Por tanto, las carpetas de compilación `bin/` y `obj/`, las publicaciones en `artifacts/` y los
binarios externos locales no se suben al repositorio.

## Documentación adicional

Las notas de arquitectura y fases del proyecto están en la carpeta [`Fases/`](Fases/), y las
convenciones y guías de apoyo en [`skills/`](skills/).
