# Fase 6: Purga de Python y Cierre Definitivo de la Migración

## 1. Objetivo
Eliminar por completo el código fuente heredado en Python, sus configuraciones, dependencias y pruebas una vez que las **Fases 00 a 05** estén implementadas, integradas y verificadas en C# (.NET 11 / Avalonia UI). Al concluir esta fase, el repositorio quedará 100 % nativo en C#.

---

## 2. Precondiciones Obligatorias (Checklist de Bloqueo)
**No iniciar esta fase** hasta confirmar que todos los puntos siguientes se cumplen en la rama principal:

- [ ] **Fase 01 verificada:** `JsonSettingsRepository` y `SystemConfigPathResolver` persisten configuraciones sin depender de `traveller.json` ni `artist.json`.
- [ ] **Fase 02 verificada:** `YtDlpEngine` descarga, convierte a `.mp3`, incrusta metadatos ID3v2, aplica los 3 estándares de `FileNamingFormat` y cancela árboles de procesos limpiamente.
- [ ] **Fase 03 verificada:** Descarga multi-fuente (playlists/álbumes) y autenticación mediante `cookies.txt` operativas en C#.
- [ ] **Fase 04 verificada:** Descarga y verificación criptográfica SHA-256 de `yt-dlp`, `ffmpeg` y `deno` operativas en C#.
- [ ] **Fase 05 verificada:** Temas dinámicos WCAG AA, layouts adaptativos y Strategy Pattern (`MusicBrainz Picard` / `TagLibSharp`) operativos en C#.
- [ ] **Suite de pruebas en verde:** `dotnet test` ejecuta todas las pruebas de `Domain.Tests`, `Application.Tests` e `Infrastructure.Tests` sin fallos.

---

## 3. Inventario de Archivos y Directorios a Purgar

### 3.1. Código Fuente y Punto de Entrada Python
Eliminar mediante `git rm`:
* `main.py`
* `src/controller/` (completo)
* `src/models/` (`traveller_model.py`, `artist_model.py`, `base_model.py`)
* `src/services/` (`download_service.py`, `picard_service.py`)
* `src/view/` (vistas CustomTkinter y `error_report_view.py`)
* `src/utils/` (`path_helper.py`, `theme_provider.py`, `logging_setup.py`, etc.)

### 3.2. Entorno, Dependencias y Pruebas Python
Eliminar mediante `git rm`:
* `pyproject.toml`
* `requirements.txt` / `requirements-dev.txt` (si existen)
* `pytest.ini` / `.flake8` / `.pylintrc` (si existen)
* `tests/test_*.py` y `tests/__init__.py`

### 3.3. Carpetas Legacy Locales (Si aún existieran en disco)
Verificar que no queden rastreadas ni residuales:
* `When Music Arise/`
* `When Music Arise V2/`
* `basement/`
* `.venv/` / `venv/` / `__pycache__/` / `.pytest_cache/`

---

## 4. Actualización de Configuración y Documentación del Repositorio

### 4.1. Limpieza de `.gitignore`
Retirar las reglas específicas de Python (`__pycache__/`, `*.pyc`, `.pytest_cache/`, `venv/`, `.venv/`) dejando únicamente las reglas correspondientes a `.NET / Avalonia`, binarios externos, staging y secretos.

### 4.2. Actualización Final de `README.md`
* Eliminar cualquier referencia a Python, `pip`, `venv` o estado "en migración".
* Documentar únicamente los requisitos de compilación y ejecución de **.NET 11 SDK**, la arquitectura limpia en C#, los 3 estándares de formato de salida `.mp3` y la guía de uso de la interfaz Avalonia UI.

### 4.3. Actualización de Workflows de CI/CD (si aplica)
* Eliminar jobs de `pytest` / `setup-python` en `.github/workflows/`.
* Mantener exclusivamente `actions/setup-dotnet` con `dotnet restore`, `dotnet build --configuration Release` y `dotnet test`.

---

## 5. Verificación Final de Cierre
Ejecutar la siguiente batería de comprobación antes de etiquetar la release (`v3.0.0`):

```bash
# 1. Confirmar que no quedan archivos .py en el repositorio rastreado
git ls-files "*.py"

# 2. Compilar solución completa en modo Release
dotnet build WhenMusicArise.sln --configuration Release

# 3. Ejecutar suite completa de pruebas unitarias y de integración
dotnet test WhenMusicArise.sln --configuration Release --verbosity normal
```

El resultado esperado del comando `git ls-files "*.py"` debe ser vacío, y `dotnet test` debe finalizar con `0` errores.