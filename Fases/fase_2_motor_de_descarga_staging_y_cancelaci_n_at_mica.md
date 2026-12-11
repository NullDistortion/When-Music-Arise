# Fase 2: Motor de Descarga, Carpeta Staging y Cancelación Segura (Deuda 3)

## 1. Objetivo de la Fase
Implementar el servicio de ejecución de `yt-dlp`, el parseo estructurado de salida por pista, el aislamiento de descargas mediante una carpeta temporal (*staging*) y un flujo de cancelación determinista que permita al usuario conservar las canciones ya completadas o descartar todo sin dejar archivos bloqueados ni basura residual.

---

## 2. Solución Arquitectónica (Deuda 3)

### 2.1 Aislamiento mediante Carpeta Staging (`IStagingManager`)
- Al iniciar un `DownloadJob`, crear un directorio aislado: `<DownloadDirectory>/.wma_staging/<JobId>/`.
- `yt-dlp` descarga y convierte **exclusivamente** dentro de esa subcarpeta. La carpeta final del usuario nunca recibe archivos `.part`, `.ytdl` ni `.temp`.
- Solo cuando una pista alcanza el estado `TrackStatus.Completed` se registra su ruta verificada dentro del staging.
- Al finalizar normalmente un trabajo:
  - Mover todas las pistas `Completed` al `<DownloadDirectory>` (resolviendo colisiones de nombre de forma segura).
  - Eliminar recursivamente el directorio `.wma_staging/<JobId>/`.

### 2.2 Ejecución de Procesos y Parseo (`YtDlpEngine` + `YtDlpOutputParser`)
- Ejecutar `yt-dlp` usando `System.Diagnostics.Process` con:
  - `UseShellExecute = false`, `CreateNoWindow = true`, `RedirectStandardOutput = true`, `RedirectStandardError = true`, `StandardOutputEncoding = Encoding.UTF8`.
  - Argumentos estructurados (`ProcessStartInfo.ArgumentList`) para evitar inyección de comandos o problemas con espacios/caracteres especiales en rutas.
- **Parseo desacoplado (`YtDlpOutputParser`):**
  - Detectar inicio de ítem en playlist (`Downloading item X of Y`), título/metadatos extraídos, progreso porcentual por pista y líneas `ERROR:`.
  - Emitir eventos tipados hacia `DownloadOrchestrator` (Capa `Application`) en lugar de enviar cadenas crudas a la vista.

### 2.3 Flujo de Cancelación Atómica (`CancellationToken` + Decisión del Usuario)
- Al pulsar **Cancelar**:
  1. Disparar `CancellationTokenSource.Cancel()`.
  2. Detener el proceso activo con `process.Kill(entireProcessTree: true)` y esperar su liberación real con `await process.WaitForExitAsync()` (elimina condiciones de carrera de archivos bloqueados en Windows).
  3. Inspeccionar las pistas del trabajo actual:
     - **Caso A (0 pistas en estado `Completed`):** Eliminar inmediatamente la carpeta `.wma_staging/<JobId>/` e informar `"Descarga cancelada."`.
     - **Caso B (1 o más pistas en estado `Completed`):** Mostrar diálogo modal (`CancelDecisionDialog`) informando:
       > *"Se completaron X canciones antes de cancelar. ¿Deseas conservar los archivos terminados o borrar todo?"*
       - **Conservar completados:** Mover únicamente los archivos de pistas `Completed` a `<DownloadDirectory>` y eliminar el resto del staging.
       - **Borrar todo:** Eliminar toda la carpeta `.wma_staging/<JobId>/`.

### 2.4 Mejora de UX en la Vista de Descarga
- Mostrar una lista visual de pistas (`ItemsControl` / `DataGrid`) con:
  - Nombre de la pista, ícono/insignia de estado (`En cola`, `Descargando`, `Completada`, `Error`), barra de progreso y motivo legible en caso de fallo.
- Mantener la consola técnica (`TraditionalView`) como un panel desplegable/alternable opcional sin perder el historial al cambiar de vista.

---

## 3. Pruebas Unitarias Requeridas (`xUnit`)
- `YtDlpOutputParserTests`: Probar líneas reales de `yt-dlp` (playlists, canciones sueltas, porcentajes, errores) y validar transiciones de `TrackStatus`.
- `StagingManagerTests`: Simular cancelación a mitad de playlist con 3 pistas `Completed` y 2 `Downloading`/`Queued`; verificar que al elegir "Conservar" solo las 3 completadas llegan a destino y el staging desaparece, y al elegir "Borrar" no queda ningún archivo.

---

## 4. Criterios de Aceptación
- [ ] Cancelar una descarga en curso libera el subproceso inmediatamente sin excepciones de archivo en uso.
- [ ] El diálogo de conservación/borrado aparece solo cuando existe al menos una pista terminada.
- [ ] Si falla 1 canción de una playlist de 10, las 9 restantes se mueven a destino y pueden enviarse al etiquetador externo.