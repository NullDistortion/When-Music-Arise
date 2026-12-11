# Fase 1: Estructura Base, Dominio, Persistencia y Primer Inicio

## 1. Objetivo de la Fase
Construir el esqueleto de la solución en C# + Avalonia UI aplicando Clean Architecture y SOLID, migrar el sistema de configuración persistente (`path_helper`, `traveller_model`, `artist_model`) y establecer una ventana principal funcional con asistente de configuración inicial.

---

## 2. Alcance Técnico

### 2.1 Capa `Domain`
- **Entidades y Records:**
  - `AppSettings`: `DownloadDirectory` (string), `TaggerExecutablePath` (string), `SelectedTaggerId` (string), `UserDisplayName` (string?), `ShowWelcomeGreeting` (bool), `PreferredAuthMode` (enum), `BrowserForCookies` (string?), `CookiesFilePath` (string?).
  - `TrackItem`: `Id` (string), `Title` (string), `Artist` (string), `SourceUrl` (string), `Status` (enum `TrackStatus`), `Progress` (double), `ErrorReason` (string?), `OutputFilePath` (string?).
  - `DownloadJob`: `JobId` (Guid), `InputUrl` (string), `QualityTier` (enum `AudioQualityTier`), `OutputFormat` (enum `AudioOutputFormat`), `AutoLaunchTagger` (bool), `Tracks` (lista observable/colección).
- **Enumeraciones:**
  - `TrackStatus`: `Queued`, `Downloading`, `Converting`, `Completed`, `Failed`, `Canceled`.
  - `AudioQualityTier`: `Maximum`, `Balanced`, `Lightweight`.
  - `AudioOutputFormat`: `Mp3`, `NativeBest`.
- **Contratos (Interfaces):**
  - `IConfigPathResolver`: Resuelve ruta activa de configuración (variable de entorno `WMA_CONFIG_DIR`, archivo puntero o carpeta estándar del SO).
  - `ISettingsRepository`: `LoadAsync()`, `SaveAsync(AppSettings)`, `ResetAllAsync()`.

### 2.2 Capa `Infrastructure`
- Implementar `SystemConfigPathResolver`:
  - Windows: `%APPDATA%\WhenMusicArise`
  - Linux / macOS: `~/.config/when-music-arise`
  - Soporte para redirección mediante archivo puntero `config_dir.txt` y variable de entorno `WMA_CONFIG_DIR` (paridad completa con `src/utils/path_helper.py`).
- Implementar `JsonSettingsRepository`:
  - Serialización con `System.Text.Json` (indentado, manejo seguro de archivos corruptos o inexistentes devolviendo valores por defecto).
  - Por defecto, si `DownloadDirectory` está vacío, sugerir la carpeta nativa de música del usuario (`Environment.SpecialFolder.MyMusic`) sin bloquear el arranque con errores crudos.

### 2.3 Capa `Presentation` (Avalonia UI + MVVM)
- Configurar contenedor de Inyección de Dependencias (`Microsoft.Extensions.DependencyInjection`) en `App.axaml.cs`.
- Crear `MainWindow.axaml` y `MainWindowViewModel`:
  - Barra superior con navegación clara: **Descargas**, **Configuración**, **Apariencia**, **Abrir Etiquetador** (eliminando nombres internos como *Traveller* o *Artist*).
  - Saludo configurable opcional en cabecera (`"Bienvenido, [Nombre]"`).
- Crear `SettingsView.axaml` y `SettingsViewModel`:
  - Selección de carpetas y archivos mediante `TopLevel.StorageProvider` (API oficial de Avalonia 11).
  - Botón de restablecimiento de fábrica con diálogo de confirmación antes de borrar archivos JSON.

---

## 3. Pruebas Unitarias Requeridas (`xUnit`)
- `ConfigPathResolverTests`: Verificar prioridad (Variable de entorno > Puntero > Carpeta por defecto del SO) y limpieza al restablecer.
- `JsonSettingsRepositoryTests`: Verificar lectura por defecto cuando no existe archivo, guardado/lectura íntegra y recuperación ante JSON malformado.

---

## 4. Criterios de Aceptación
- [ ] La solución compila sin errores y arranca una ventana Avalonia vacía/base multiplataforma.
- [ ] Cambiar la carpeta de configuración desde `SettingsView` migra y persiste los ajustes correctamente.
- [ ] Todas las pruebas unitarias de configuración pasan en verde.