# Fase 2: Motor de Descarga, Metadatos, Nombrado y Cancelación Atómica

> **Estado:** ✅ Implementada. La lógica vive en `Infrastructure/Downloads/` y
> `Infrastructure/Processes/`; la UI está en `DownloadsViewModel` / `DownloadsView`. La fase añade
> 33 pruebas de infraestructura (argumentos, progreso, staging, motor y runner de procesos).

## 1. Objetivo
Implementar el núcleo de descarga y conversión a `.mp3` en C# (`WhenMusicArise.Infrastructure`), reemplazando definitivamente el comportamiento de `download_service.py` y `cancel_manager.py`. Esta fase incorpora:
1. Descarga aislada en staging (`.wma_staging`) y promoción atómica al directorio final.
2. Cancelación inmediata del árbol de procesos (`yt-dlp` + `ffmpeg`).
3. **Estrategia de Nombrado de Salida (`FileNamingFormat`)** con operadores condicionales de `yt-dlp` y saneamiento previo de metadatos para evitar nombres corruptos o basura en el título.

---

## 2. Análisis de Fuentes de YouTube y Estrategia de Metadatos

Las pistas descargadas desde YouTube presentan tres estructuras reales que el motor debe manejar sin generar errores de formato:

1. **Caso 1 — Art Track auto-generado (`Provided to YouTube by...`):**
   * *Ejemplo:* Título `Shotgun`, Canal `Decalius - Topic`, Descripción con álbum `Dehumanizing Loneliness`.
   * *Comportamiento:* YouTube expone en su JSON interno los campos estructurados `track`, `artist` y `album`. `yt-dlp` los lee directamente sin necesidad de raspar el texto de la descripción.
2. **Caso 2 — Subida oficial de artista / VEVO:**
   * *Ejemplo:* Título `Robe - Un Suspiro Acompasado`, Canal `robeextremoVEVO`.
   * *Comportamiento:* `artist` y `album` suelen venir nulos en el JSON. El motor debe extraer `artist` y `track` dividiendo el título por el separador `" - "`.
3. **Caso 3 — Resubida de terceros con etiquetas extra:**
   * *Ejemplo:* Título `Linkin Park - From The Inside // [subtitulado español]`, Canal `dimplegirl`.
   * *Comportamiento:* Si se divide el título antes de limpiarlo, `track` queda contaminado con `// [subtitulado español]`.

### Pipeline Obligatorio de Metadatos en `yt-dlp`
Para resolver los tres casos de forma determinista, los argumentos de `yt-dlp` deben ejecutarse en este orden estricto:
1. **Incrustar metadatos ID3v2 (`--embed-metadata`):** Graba `artist`, `track` y `album` (cuando existan en el Caso 1) dentro de las etiquetas internas del archivo `.mp3`, independientemente del nombre de archivo elegido.
2. **Limpiar sufijo `- Topic` en el canal (`uploader`):**
   `--replace-in-metadata "uploader" "\s*-\s*Topic$" ""`
   *(Garantiza que si se usa el fallback `uploader`, `"Decalius - Topic"` se convierta en `"Decalius"`).*
3. **Sanear el título ANTES de extraer `artist` y `track`:**
   `--replace-in-metadata "title" "\s*(?://|\|).*$" ""`
   `--replace-in-metadata "title" "\s*[\[\(][^\]\)]*(?:official|music|video|audio|lyric|letra|subtitulado|sub\s*espa[nñ]ol|hd|4k)[^\]\)]*[\]\)]" ""`
4. **Extraer `artist` y `track` desde el título ya limpio (cuando no vengan estructurados):**
   `--parse-metadata "title:%(artist)s - %(track)s"`

---

## 3. Estándares de Formato de Salida (`FileNamingFormat`)

### 3.1. Definición en `WhenMusicArise.Domain`
Crear el enum `FileNamingFormat` y añadirlo como propiedad persistente en `AppSettings`:

```csharp
namespace WhenMusicArise.Domain.Enums;

public enum FileNamingFormat
{
    /// <summary>
    /// Estándar recomendado: "Artista - Canción.mp3"
    /// </summary>
    ArtistAndTrack = 0,

    /// <summary>
    /// Extendido condicional: "Artista - Canción - Álbum.mp3" (omite "- Álbum" si no existe metadato de álbum)
    /// </summary>
    ArtistTrackAndAlbum = 1,

    /// <summary>
    /// Minimalista: "Canción.mp3"
    /// </summary>
    TrackOnly = 2
}
```

### 3.2. Plantillas de Salida (`-o`) en `YtDlpArgumentBuilder`
El constructor de argumentos traducirá `FileNamingFormat` a plantillas seguras de `yt-dlp` combinadas con `--restrict-filenames` o saneamiento Windows/POSIX (`--windows-filenames`):

| Enum | Plantilla `-o` en `yt-dlp` | Resultado Caso 1 (Con Álbum) | Resultado Caso 2 / 3 (Sin Álbum) |
| :--- | :--- | :--- | :--- |
| `ArtistAndTrack` *(Default)* | `%(artist,uploader)s - %(track,title)s.%(ext)s` | `Decalius - Shotgun.mp3` | `Robe - Un Suspiro Acompasado.mp3` |
| `ArtistTrackAndAlbum` | `%(artist,uploader)s - %(track,title)s%(album& - {}|)s.%(ext)s` | `Decalius - Shotgun - Dehumanizing Loneliness.mp3` | `Robe - Un Suspiro Acompasado.mp3` *(sin `- NA`)* |
| `TrackOnly` | `%(track,title)s.%(ext)s` | `Shotgun.mp3` | `Un Suspiro Acompasado.mp3` |

> **Nota técnica:** El operador `%(album& - {})s` de `yt-dlp` solo aplica el reemplazo cuando `album` tiene valor; si el campo falta, el comportamiento por defecto imprime el marcador `NA`. Por eso la plantilla añade el valor por defecto vacío `|`: `%(album& - {}|)s`. Así el álbum se antepone únicamente cuando existe y la expresión queda vacía en los Casos 2 y 3 (verificado con `yt-dlp 2026.02.04`).

---

## 4. Diseño de Componentes

### 4.1. Capa Domain (`WhenMusicArise.Domain`)
* **`DownloadRequest` (Record):**
  * `string Url`
  * `string OutputDirectory`
  * `FileNamingFormat NamingFormat`
  * `string? CookiesFilePath`
* **`DownloadProgress` (Record):**
  * `DownloadStage Stage` (`Initializing`, `Downloading`, `Converting`, `Finalizing`, `Completed`, `Cancelled`, `Failed`)
  * `double Percentage` (`0.0` a `100.0`)
  * `string StatusMessage`
  * `string? OutputFilePath`
* **`IDownloadEngine` (Interface):**
  ```csharp
  public interface IDownloadEngine
  {
      Task<DownloadResult> DownloadAsync(
          DownloadRequest request,
          IProgress<DownloadProgress>? progress,
          CancellationToken cancellationToken);
  }
  ```

### 4.2. Capa Infrastructure (`WhenMusicArise.Infrastructure`)
* **`YtDlpArgumentBuilder`:**
  * Construye la lista de argumentos (`ArgumentList`) de forma segura sin concatenación de strings vulnerable a inyección de comandos.
  * Configura `-x --audio-format mp3 --audio-quality 0 --embed-metadata --no-playlist --newline --windows-filenames`.
  * Aplica el pipeline de saneamiento y la plantilla `-o` correspondiente al `FileNamingFormat`.
* **`YtDlpProgressParser`:**
  * Parsea líneas de salida estándar (`stdout`) de `yt-dlp` mediante expresiones regulares compiladas (`[GeneratedRegex]`) para emitir `DownloadProgress` en tiempo real.
* **`ProcessTreeKiller`:**
  * En `.NET 11`, invoca `process.Kill(entireProcessTree: true)` cuando se dispara el `CancellationToken`, garantizando que ni `yt-dlp` ni subprocesos hijos de `ffmpeg` queden huérfanos bloqueando archivos `.part` o `.mp3`.
* **`StagingWorkspaceManager`:**
  * Crea un subdirectorio temporal único `{OutputDirectory}/.wma_staging/{Guid:N}/`.
  * Al finalizar con código de salida `0`, mueve el `.mp3` resultante a `{OutputDirectory}` manejando colisiones de nombre (especialmente relevantes cuando `NamingFormat == TrackOnly`, añadiendo sufijo numérico `(1)`, `(2)` si el archivo ya existe).
  * En bloque `finally` (éxito, error o cancelación), elimina el subdirectorio temporal del staging.

### 4.3. Capa Presentation (`WhenMusicArise.Presentation`)
* **`DownloadsViewModel`:**
  * Expone propiedad observable `SelectedNamingFormat` enlazada a un `ComboBox` en `DownloadsView.axaml` con descripciones claras y una nota informativa cuando se selecciona `TrackOnly` (advirtiendo sobre posibles duplicados de título entre distintos artistas).
  * Persiste automáticamente el cambio en `ISettingsRepository` para recordar la preferencia del usuario.
  * Expone `DownloadCommand` y `CancelCommand` con manejo de `CancellationTokenSource`.

---

## 5. Actualización de Documentación (`README.md`)
Al cerrar esta fase, se debe añadir una sección **"Recomendaciones para el Nombrado Automático"** en el `README.md` explicando al usuario:
* Por qué los *Art Tracks* oficiales (`Provided to YouTube by...`) producen los metadatos más completos (`Artista`, `Canción`, `Álbum`).
* Cómo funcionan los tres formatos disponibles (`Artista - Canción`, `Artista - Canción - Álbum` con omisión automática si no hay álbum, y `Canción`).

---

## 6. Plan de Pruebas (`xUnit`)
1. `YtDlpArgumentBuilderTests`:
   * Verifica que cada valor de `FileNamingFormat` genere exactamente la plantilla `-o` esperada.
   * Verifica el orden exacto de `--replace-in-metadata` antes de `--parse-metadata`.
2. `YtDlpProgressParserTests`:
   * Valida el parseo de porcentajes de descarga (`[download]  45.2% of ...`) y transición a fase de post-procesamiento (`[ExtractAudio] Destination: ...`).
3. `StagingWorkspaceManagerTests`:
   * Verifica la promoción atómica del `.mp3` al directorio final, la resolución de colisiones (`Canción (1).mp3`) en modo `TrackOnly` y la limpieza completa de `.wma_staging` tras una cancelación.