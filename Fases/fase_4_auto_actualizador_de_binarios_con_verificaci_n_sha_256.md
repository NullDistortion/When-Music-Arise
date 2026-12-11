# Fase 4: Auto-Actualizador de Binarios (`yt-dlp`, `ffmpeg`, `deno`) (Deuda 1)

## 1. Objetivo de la Fase
Evitar que la aplicación quede obsoleta por cambios en YouTube implementando un gestor automático de binarios (`IBinaryManager`) que consulte los releases oficiales en GitHub al iniciar, notifique al usuario y actualice los ejecutables de forma atómica con verificación criptográfica **SHA-256**.

---

## 2. Solución Arquitectónica (Deuda 1)

### 2.1 Ubicación Segura de Binarios
- Almacenar los ejecutables gestionados en un directorio con permisos de escritura del usuario (nunca dentro de `Program Files` o `/usr/bin`):
  - Windows: `%LOCALAPPDATA%\WhenMusicArise\bin`
  - Linux / macOS: `~/.local/share/WhenMusicArise/bin`
- Mantener un archivo `manifest.json` con la versión instalada, fecha de última consulta y `ETag` de GitHub.

### 2.2 Consulta Inteligente a GitHub Releases API
- Al iniciar la aplicación, ejecutar en segundo plano (`Task.Run`) `CheckForUpdatesAsync()` sin bloquear la ventana principal:
  - Respetar un intervalo mínimo (ej. 12-24 horas) o permitir verificación manual desde **Configuración > Motor de Descarga ("Buscar actualizaciones ahora")**.
  - Enviar cabecera `If-None-Match` con el `ETag` guardado para recibir `304 Not Modified` sin consumir cuota de la API pública de GitHub.
  - Consultar el endpoint oficial: `https://api.github.com/repos/yt-dlp/yt-dlp/releases/latest`.

### 2.3 Flujo de Notificación y Actualización Atómica
1. **Notificación al Usuario:**
   - Si `tag_name` remoto es superior a la versión local (o si falta `yt-dlp`), mostrar un aviso destacado o diálogo modal:
     > *"Hay una nueva versión del motor de descarga disponible (vX.Y.Z). Si no actualizas, las descargas de YouTube pueden fallar con error 403. ¿Deseas actualizar ahora?"*
2. **Selección por Plataforma (`RuntimeInformation`):**
   - `win-x64` -> `yt-dlp.exe`
   - `linux-x64` -> `yt-dlp_linux`
   - `osx-x64` / `osx-arm64` -> `yt-dlp_macos`
3. **Verificación de Integridad (Seguridad Supply-Chain):**
   - Descargar el archivo `SHA2-256SUMS` del mismo release.
   - Descargar el binario a un archivo temporal `yt-dlp.download.tmp`.
   - Calcular `SHA256.HashDataAsync(...)` sobre el archivo descargado y compararlo con el hash publicado.
   - **Si el hash no coincide:** abortar, borrar el temporal y reportar error de integridad sin tocar el binario funcional actual.
4. **Reemplazo Atómico y Permisos:**
   - Si el hash coincide, reemplazar el ejecutable anterior (`File.Move(..., overwrite: true)`).
   - En Linux y macOS, asignar permisos de ejecución (`File.SetUnixFileMode` con `UserExecute | GroupExecute | OtherExecute`).
   - Actualizar `manifest.json`.

### 2.4 Soporte Inicial para `ffmpeg` y `deno`
- Incluir en la pantalla de **Configuración > Estado del Motor** un diagnóstico visual con semáforo (`Instalado / Faltante`) para `yt-dlp`, `ffmpeg` (necesario para conversión MP3) y `deno` (runtime JS requerido por YouTube), con opción de descarga asistida si faltan.

---

## 3. Pruebas Unitarias Requeridas (`xUnit`)
- `GitHubReleaseParserTests`: Simular respuestas JSON de GitHub (`200 OK` y `304 Not Modified`) y selección correcta de asset según SO/arquitectura.
- `BinaryIntegrityVerifierTests`: Verificar que un archivo con hash SHA-256 válido se promueve y uno alterado es rechazado y eliminado.

---

## 4. Criterios de Aceptación
- [ ] El arranque de la app no se congela mientras consulta actualizaciones en GitHub.
- [ ] La actualización de `yt-dlp` valida SHA-256 antes de reemplazar el binario y asigna `+x` en sistemas Unix.
- [ ] El usuario puede ver la versión actual del motor y forzar una comprobación manual desde Configuración.