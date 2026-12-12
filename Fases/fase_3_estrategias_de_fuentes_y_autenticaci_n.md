# Fase 3: Catálogo Multi-Fuente y Estrategias de Autenticación (Deudas 4 y 5)

> **Estado:** ✅ Implementada. Las estrategias de fuente viven en
> `Infrastructure/Sources/`, las de autenticación en `Infrastructure/Authentication/` y el
> clasificador de errores en `Infrastructure/Downloads/YtDlpErrorClassifier.cs`. La UI expone los
> selectores de calidad/formato, el aviso de Spotify y la sección **Configuración > Acceso y
> Sesiones**. La fase añade 73 pruebas de infraestructura (`SourceResolverTests`,
> `AuthStrategyTests`, `ErrorClassifierTests`, parser de Spotify y motor) y la suite completa queda
> en **127 pruebas en verde** (0 errores, 0 omitidas).

## 1. Objetivo de la Fase
Ampliar la aplicación más allá de YouTube mediante el patrón **Strategy** (`IMediaSourceStrategy`) y resolver de forma clara y guiada los errores de restricción de edad (+18) o bloqueos por sesión (`IAuthStrategy`).

---

## 2. Solución Arquitectónica — Catálogo Multi-Fuente (Deuda 5)

### 2.1 Contrato `IMediaSourceStrategy`
Cada plataforma soportada implementa:
- `string PlatformName { get; }`
- `bool CanHandle(Uri uri)`
- `Task<ResolvedMediaRequest> ResolveAsync(Uri uri, AudioQualityTier quality, AudioOutputFormat format, CancellationToken ct)`

### 2.2 Estrategias Concretas a Implementar
1. **`YouTubeSourceStrategy`:**
   - Soporta `youtube.com`, `youtu.be` y `music.youtube.com` (videos individuales y playlists).
   - Mapea `AudioQualityTier` y `AudioOutputFormat` (`Mp3` vs `NativeBest` Opus/M4A).
2. **`SoundCloudSourceStrategy`:**
   - Soporta pistas individuales y sets/playlists de `soundcloud.com`.
   - Adapta los selectores de formato de `yt-dlp` a las calidades disponibles en SoundCloud.
3. **`BandcampAndFreeAudioStrategy`:**
   - Soporta `bandcamp.com`, `archive.org` y `jamendo.com` aprovechando los extractores nativos de `yt-dlp`.
4. **`SpotifyMetadataBridgeStrategy`:**
   - Detecta enlaces `open.spotify.com/track/...` o `playlist/...`.
   - Extrae únicamente los **metadatos públicos** (artista y título mediante página/oEmbed sin evadir DRM) y construye una búsqueda equivalente en YouTube Music (`ytsearch1:<Artista> - <Título>`).
   - Muestra un aviso informativo explícito en la UI indicando que Spotify se resuelve buscando la pista equivalente en YouTube Music.
5. **`FallbackGenericStrategy`:**
   - Permite intentar cualquier otra URL compatible con `yt-dlp` cuando ninguna estrategia específica coincide.

---

## 3. Solución Arquitectónica — Autenticación y Errores +18 (Deuda 4)

### 3.1 Estrategias de Autenticación (`IAuthStrategy`)
Configurable desde **Configuración > Acceso y Sesiones**:
1. **`AnonymousAuthStrategy` (Por defecto):** No envía cookies.
2. **`BrowserCookiesAuthStrategy`:**
   - Inyecta `--cookies-from-browser <navegador>`.
   - Prioriza **Firefox** como opción recomendada en Windows (evita bloqueos de cifrado DPAPI / *App-Bound Encryption* de Chromium).
   - **Verificación preventiva de proceso activo:** Antes de iniciar la descarga con Chrome/Edge/Brave, comprobar mediante `Process.GetProcessesByName(...)` si el navegador está abierto. Si está en ejecución, detener el arranque y mostrar un mensaje accionable:
     > *"Cierra completamente [Navegador] (incluyendo procesos en segundo plano) o selecciona Firefox para descargar contenido con restricción de edad."*
3. **`CookiesFileAuthStrategy`:**
   - Inyecta `--cookies <ruta_cookies.txt>`.
   - Incluye guía integrada en la UI recomendando exportar cookies desde una ventana de incógnito de una cuenta secundaria para evitar rotación rápida de sesión.

### 3.2 Clasificador Enriquecido de Errores (`YtDlpErrorClassifier`)
Diferenciar con precisión los motivos de fallo para cualquier plataforma:
- `AgeRestricted`: Requiere activar autenticación en Configuración.
- `BotOrSignatureBlocked (HTTP 403)`: Sugiere actualizar `yt-dlp` (Fase 4) o verificar runtime JS (`deno`).
- `PrivateOrMembersOnly`: Contenido privado o de suscripción.
- `GeoBlocked`: Restricción geográfica.
- `Unavailable`: Eliminado o enlace inválido.

---

## 4. Pruebas Unitarias Requeridas (`xUnit`)
- `SourceResolverTests`: Verificar que URLs de YouTube, YouTube Music, SoundCloud, Bandcamp y Spotify seleccionan la estrategia correcta y generan argumentos de calidad válidos.
- `AuthStrategyTests`: Validar construcción de flags `--cookies-from-browser` y `--cookies`, así como la detección simulada de navegador abierto.
- `ErrorClassifierTests`: Verificar clasificación exacta de mensajes de error reales de `yt-dlp`.

---

## 5. Criterios de Aceptación
- [x] El usuario puede pegar enlaces de YouTube, SoundCloud, Bandcamp y Spotify sin configuraciones manuales adicionales.
- [x] La selección de calidad (`Máxima`, `Equilibrada`, `Ligera`) y formato (`MP3` / `Original`) funciona en todas las estrategias.
- [x] Los errores +18 y 403 muestran instrucciones claras en español y permiten configurar cookies desde la interfaz.