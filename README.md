# When Music Arise

Descargador de música de escritorio con integración de etiquetadores (MusicBrainz Picard y alternativas).
Aplicación nativa **C# .NET 11 + Avalonia UI 11** con Clean Architecture, SOLID y MVVM.

## Estado del proyecto

| Fase | Entregable | Estado |
| :--- | :--- | :--- |
| **00** | Arquitectura maestra, solución Clean Architecture, MVVM, DI y CI | ✅ Implementada |
| **01** | Dominio, persistencia JSON y asistente de primer inicio | ✅ Implementada |
| **02** | Motor `yt-dlp`, staging y cancelación atómica | ✅ Implementada |
| **03** | Fuentes múltiples (YouTube, SoundCloud, Bandcamp, Spotify) y autenticación | ✅ Implementada |
| **04** | Auto-actualizador de binarios con verificación SHA-256 | ✅ Implementada |
| **05** | Temas WCAG, layouts y Strategy para etiquetadores | ✅ Implementada |
| **06** | Purga del código heredado y cierre definitivo de la migración | ✅ Implementada |

La hoja de ruta completa está en [`Fases/00_arquitectura_maestra_y_hoja_de_ruta.md`](Fases/00_arquitectura_maestra_y_hoja_de_ruta.md).
El repositorio es 100 % nativo en C#: no contiene código heredado ni dependencias de otro lenguaje.

## Estructura de la solución

```text
WhenMusicArise.sln
├── Directory.Build.props              # Propiedades comunes (net11.0, nullable, analyzers)
├── Directory.Packages.props           # Gestión centralizada de versiones NuGet
├── src/
│   ├── WhenMusicArise.Domain/         # Entidades, enums, value objects y contratos
│   ├── WhenMusicArise.Application/    # Casos de uso, orquestadores y máquinas de estado
│   ├── WhenMusicArise.Infrastructure/ # yt-dlp, ffmpeg, JSON, GitHub, auth y taggers
│   └── WhenMusicArise.Presentation/   # Avalonia UI 11 + MVVM + composition root
└── tests/
    ├── WhenMusicArise.Domain.Tests/
    ├── WhenMusicArise.Application.Tests/
    └── WhenMusicArise.Infrastructure.Tests/
```

### Regla de dependencias

```text
Presentation ──► Application ──► Domain
      │               ▲
      └──► Infrastructure ──────┘
```

- `Domain` no referencia ningún otro proyecto.
- `Application` solo referencia `Domain`.
- `Infrastructure` implementa contratos de `Application`/`Domain`; nunca conoce `Presentation`.
- `Presentation` es el *composition root* y es el único que registra infraestructura.

Las pruebas `LayerDependencyTests` de cada proyecto verifican estas reglas en tiempo de ejecución.

## Requisitos

- [.NET SDK 11.0.100+](https://dotnet.microsoft.com/download) (el proyecto apunta a `net11.0`).
- Windows, Linux o macOS para ejecutar la interfaz Avalonia.
- **Binarios externos para descarga y conversión:**
  - `yt-dlp`: se descarga y actualiza automáticamente desde la aplicación con verificación SHA-256.
  - `ffmpeg`: necesario para convertir audio a MP3 y ajustar la calidad de codificación.
  - [`deno`](https://deno.com/) *(runtime de JavaScript)*: dependencia requerida por `yt-dlp` para
    ejecutar el código JavaScript del reproductor web de YouTube, resolver firmas/challenges
    (`n-sig`) y extraer los formatos disponibles sin bloqueos HTTP 403 ni errores
    `Unable to extract`.

`ffmpeg` y `deno` no se descargan de forma automática; la aplicación los detecta en la carpeta
gestionada, junto al ejecutable o en el `PATH` del sistema y, si faltan, ofrece un acceso directo
a su página oficial de descarga desde **Configuración > Estado del Motor**.

## Compilar, probar y ejecutar

```powershell
# Restaurar y compilar
dotnet restore WhenMusicArise.sln
dotnet build WhenMusicArise.sln --configuration Release

# Ejecutar todas las pruebas
dotnet test WhenMusicArise.sln --configuration Release

# Abrir la aplicación de escritorio
dotnet run --project src/WhenMusicArise.Presentation/WhenMusicArise.Presentation.csproj
```

### Publicación autocontenida

```powershell
dotnet publish src/WhenMusicArise.Presentation/WhenMusicArise.Presentation.csproj `
  --configuration Release --runtime win-x64 --self-contained true -o artifacts/win-x64

dotnet publish src/WhenMusicArise.Presentation/WhenMusicArise.Presentation.csproj `
  --configuration Release --runtime linux-x64 --self-contained true -o artifacts/linux-x64

dotnet publish src/WhenMusicArise.Presentation/WhenMusicArise.Presentation.csproj `
  --configuration Release --runtime osx-arm64 --self-contained true -o artifacts/osx-arm64
```

Los tres destinos se verifican en CI en cada cambio.

Las compilaciones tratan las advertencias como errores (`TreatWarningsAsErrors`), por lo que
`dotnet build` debe finalizar con **0 advertencias y 0 errores**. La suite suma **180 pruebas**
(Domain 1, Application 27, Infrastructure 152) y debe quedar en verde en cada cambio.

## Configuración persistente

Los ajustes se guardan en `settings.json` dentro de la carpeta de configuración activa, resuelta
con esta prioridad:

1. Variable de entorno `WMA_CONFIG_DIR`.
2. Archivo puntero `config_dir.txt` dentro de la carpeta estándar.
3. Carpeta estándar del sistema:
  - Windows: `%APPDATA%\WhenMusicArise`.
  - Linux y macOS: `~/.config/when-music-arise`.

Si el archivo no existe o contiene JSON malformado, la aplicación arranca con valores por defecto
(carpeta de Música del sistema) sin mostrar errores crudos. En el primer inicio se abre
automáticamente **Configuración** para revisar las rutas; al guardar con una carpeta distinta, los
ajustes se escriben en la nueva ubicación y el puntero queda actualizado. El restablecimiento de
fábrica solicita confirmación, elimina el JSON y el puntero, y vuelve a los valores originales.
El archivo también conserva el formato de nombrado, la calidad y el formato de audio preferidos, y
la configuración de acceso (modo, navegador y ruta de `cookies.txt`). La apariencia se guarda por
separado en `theme.json` dentro de la misma carpeta activa.

## Apariencia, temas WCAG y layouts

La vista **Apariencia** permite elegir los presets **Claro**, **Oscuro (Dracula)**, **Punk**,
**Tecno** y **Kawaii**, o editar los seis tokens de color, la familia tipográfica, el radio de las
esquinas, el efecto cristal y el saludo de bienvenida con vista previa inmediata.

- Los tokens se aplican en caliente con `DynamicResource` desde `ThemeApplicatorService`; no es
  necesario reiniciar la aplicación.
- `WcagContrastService` calcula la luminancia relativa y el ratio de contraste WCAG 2.1. Si el texto
  principal y el fondo quedan por debajo de `4.5:1` (AA), la vista avisa y ofrece **Corregir
  contraste automáticamente**, que elige el blanco o negro más legible.
- El color del texto de los botones se calcula automáticamente sobre el color principal.
- Con el efecto cristal activo se solicita `AcrylicBlur`/`Mica` mediante `TransparencyLevelHint`; si
  la plataforma no lo soporta, se usa un fondo sólido como respaldo.
- El layout de Descargas puede ser **Estándar**, **Bento Grid** o **Reproductor compacto**. Las tres
  vistas comparten el mismo `DownloadsViewModel`: solo cambia la estructura visual, nunca la lógica
  de descarga.

## Etiquetadores externos y Strategy

**Configuración > Etiquetador** permite elegir entre MusicBrainz Picard, Mp3tag, Kid3 y el
etiquetador básico integrado, indicar la ruta del ejecutable y activar la apertura automática al
completar cada descarga. Todas las herramientas implementan `IAudioTaggerStrategy`; el resolver
selecciona la configurada, infiere la herramienta por el nombre del ejecutable y, si la ruta no
existe, usa el etiquetador integrado como respaldo seguro.

El etiquetador integrado usa **TagLibSharp** para completar Artista, Título y Álbum a partir de los
metadatos existentes y del nombre del archivo, sin depender de programas externos. La barra superior
también abre la estrategia resuelta sobre la carpeta de descargas.

## Auto-actualización del motor y binarios

La aplicación mantiene sus propios ejecutables en una carpeta de usuario, nunca en `Program Files`
ni en `/usr/bin`:

- Windows: `%LOCALAPPDATA%\WhenMusicArise\bin`
- Linux y macOS: `~/.local/share/WhenMusicArise/bin`

El arranque consulta GitHub Releases en segundo plano, sin bloquear la ventana principal, y respeta
un intervalo mínimo de 12 horas. La consulta envía `If-None-Match` con el `ETag` guardado para
aprovechar las respuestas `304 Not Modified`. El archivo `manifest.json` de esa carpeta conserva la
versión instalada, la fecha de la última consulta, el último release conocido y el `ETag`.

Al actualizar `yt-dlp`:

1. Se descarga el asset correspondiente a la plataforma (`yt-dlp.exe`, `yt-dlp_linux` o
   `yt-dlp_macos`) junto con `SHA2-256SUMS`.
2. El binario se guarda como `yt-dlp.download.tmp`.
3. Se calcula su SHA-256 y se compara con el hash publicado. Si no coincide, el temporal se elimina
   y el motor actual queda intacto.
4. Solo si el hash es válido se reemplaza el ejecutable de forma atómica y, en Linux/macOS, se le
   asignan permisos de ejecución.

Si hay una versión nueva o falta el motor, la ventana principal muestra un aviso con la advertencia
de que YouTube puede devolver error 403 y un botón para actualizar o instalar en ese momento.

### Dependencias externas (`ffmpeg` y `deno`)

**Configuración > Estado del Motor** diagnostica la versión actual y el estado
(`Instalado` / `No detectado`) de `yt-dlp`, `ffmpeg` y `deno`, permite forzar una comprobación
manual y muestra el botón **Abrir descarga** hacia las páginas oficiales cuando faltan `ffmpeg` o
`deno` (`https://deno.com/`).

- **Rutas de búsqueda (`BinaryManager`):** la aplicación busca `ffmpeg` y `deno` en este orden:
  1. La carpeta gestionada de binarios (`%LOCALAPPDATA%\WhenMusicArise\bin` en Windows o
     `~/.local/share/WhenMusicArise/bin` en Linux/macOS).
  2. El directorio junto al ejecutable de la aplicación.
  3. La variable de entorno `PATH` del sistema.
- **Por qué es necesario `deno`:** `WhenMusicArise` no ejecuta `deno` directamente ni pasa su ruta
  por argumentos a `yt-dlp`. Es `yt-dlp` quien lo busca por su cuenta como runtime de JavaScript
  para evaluar los scripts del reproductor web de YouTube y resolver desafíos de firma (`n-sig`) y
  extracción de formatos. Sin un runtime JS disponible, las descargas desde YouTube pueden fallar
  con errores HTTP 403 o `Unable to extract`.

## Recomendaciones para el Nombrado Automático

La vista de **Descargas** permite elegir cómo se nombrarán los archivos terminados:

| Formato | Resultado | Cuándo usarlo |
| :--- | :--- | :--- |
| **Artista - Canción** | `Artista - Canción.mp3` | Recomendado para la mayoría de descargas. |
| **Artista - Canción - Álbum** | `Artista - Canción - Álbum.mp3` o `Artista - Canción.mp3` | Añade el álbum solo cuando `yt-dlp` lo detecta. |
| **Canción** | `Canción.mp3` | Colecciones simples; si el nombre se repite se añade `(1)`, `(2)`, etc. |

Los *Art Tracks* oficiales de YouTube Music (los que muestran `Provided to YouTube by...`) suelen
incluir `artist`, `track` y `album` en sus metadatos, por lo que producen el resultado más completo.
Para subidas de artistas y resubidas de terceros, el motor limpia el título, elimina sufijos como
`// [subtitulado español]` o `(Official Video)` y extrae `Artista - Canción` cuando esos campos no
vienen estructurados.

## Fuentes compatibles y acceso a contenido restringido

La vista de **Descargas** detecta la plataforma a partir del enlace pegado y aplica la estrategia
correspondiente sin configuración adicional:

| Fuente | Comportamiento |
| :--- | :--- |
| **YouTube / YouTube Music** | Vídeos individuales y playlists mediante el extractor nativo de `yt-dlp`. |
| **SoundCloud** | Pistas y sets, con selectores de calidad ajustados a los bitrates de la plataforma. |
| **Bandcamp / Archive.org / Jamendo** | Audio libre mediante los extractores nativos de `yt-dlp`. |
| **Spotify** | Solo se leen metadatos públicos (página/oEmbed); la pista se busca como `ytsearch1:<Artista> - <Título>` en YouTube Music. En álbumes y playlists la búsqueda es por nombre y el resultado es una aproximación. La app nunca descarga audio de Spotify ni elude su DRM, y muestra un aviso explícito en la UI. |
| **Otras URLs HTTP(S)** | Estrategia genérica de último recurso para cualquier sitio compatible con `yt-dlp`. |

En todas las fuentes se puede elegir **Máxima / Equilibrada / Ligera** y **MP3 / Original**. La
opción **Original** conserva el contenedor nativo (Opus, M4A, etc.) sin recodificar; **MP3**
convierte con `ffmpeg` y ajusta la calidad de codificación.

### Autenticación (contenido +18, privado o bloqueos 403)

**Configuración > Acceso y Sesiones** ofrece tres modos:

1. **Anónimo** (predeterminado): no envía cookies.
2. **Cookies del navegador**: usa `--cookies-from-browser`. **Firefox** es la opción recomendada en
   Windows porque evita los bloqueos de *App-Bound Encryption* de Chromium. Antes de descargar con
   Chrome, Edge o Brave, la app comprueba con `Process.GetProcessesByName` que el navegador esté
   completamente cerrado (incluidos sus procesos en segundo plano) y, si no lo está, detiene el
   arranque con instrucciones para cerrarlo o cambiar a Firefox.
3. **Archivo `cookies.txt`**: usa `--cookies <ruta>`. Se recomienda exportar las cookies desde una
   ventana de incógnito con una cuenta secundaria para reducir la rotación de sesión.

Los fallos de `yt-dlp` se clasifican como **restricción de edad (+18)**, **bloqueo de bot/firma
(HTTP 403)**, **contenido privado o de miembros**, **restricción geográfica** o **contenido no
disponible**. Los errores que requieren sesión muestran una explicación en español y un botón para
abrir directamente la configuración de acceso.

## Convenciones obligatorias

1. **MVVM exclusivo** con `CommunityToolkit.Mvvm` (`ObservableObject`, `[ObservableProperty]`, `[RelayCommand]`).
2. **Compiled Bindings** en todas las vistas: `x:DataType` es obligatorio y está forzado por
   `AvaloniaUseCompiledBindingsByDefault`.
3. **Asincronía** en todo I/O, propagando `CancellationToken`; los estados observables se actualizan
   en `Dispatcher.UIThread` cuando provienen de hilos secundarios.
4. **Rutas multiplataforma** con `Environment.SpecialFolder` y `Path.Combine`; nunca separadores `\`
   hardcodeados.
5. **Pruebas xUnit** para cada fase antes de avanzar; las capas se validan con pruebas de arquitectura.

## Integración continua

`.github/workflows/ci.yml` compila y ejecuta las pruebas en Windows, Linux y macOS para cada push
a `main` y cada *pull request*.

## Documentación

| Documento | Contenido |
| :--- | :--- |
| [`Fases/00_arquitectura_maestra_y_hoja_de_ruta.md`](Fases/00_arquitectura_maestra_y_hoja_de_ruta.md) | Arquitectura, reglas y hoja de ruta |
| [`Fases/fase_1_core_persistencia_y_primer_inicio.md`](Fases/fase_1_core_persistencia_y_primer_inicio.md) | Dominio, configuración y primer inicio |
| [`Fases/fase_2_motor_de_descarga_staging_y_cancelaci_n_at_mica.md`](Fases/fase_2_motor_de_descarga_staging_y_cancelaci_n_at_mica.md) | Descarga, staging y cancelación |
| [`Fases/fase_3_estrategias_de_fuentes_y_autenticaci_n.md`](Fases/fase_3_estrategias_de_fuentes_y_autenticaci_n.md) | Fuentes múltiples y autenticación |
| [`Fases/fase_4_auto_actualizador_de_binarios_con_verificaci_n_sha_256.md`](Fases/fase_4_auto_actualizador_de_binarios_con_verificaci_n_sha_256.md) | Auto-actualizador seguro |
| [`Fases/fase_5_temas_wcag_layouts_y_strategy_para_etiquetadores.md`](Fases/fase_5_temas_wcag_layouts_y_strategy_para_etiquetadores.md) | Temas, layouts y etiquetadores |
| [`Fases/fase_6_purga_de_python_y_cierre_de_migraci_n.md`](Fases/fase_6_purga_de_python_y_cierre_de_migraci_n.md) | Purga del código heredado y cierre de la migración |