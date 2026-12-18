# When Music Arise — rama `main` (Python)

Aplicación de escritorio para descargar audio desde un enlace y convertirlo a MP3 usando un
ejecutable local de `yt-dlp`. La interfaz está hecha con Python, Tkinter y `customtkinter`, e
incluye la apertura opcional de MusicBrainz Picard para completar el etiquetado.

Esta rama conserva la implementación Python (`0.1.0-alpha`). La migración a C#/.NET se
desarrolla en la rama `implementacioC#`, tanto en local como en `origin/implementacioC#`.

## Requisitos

- Python 3.10 o superior (`requires-python = ">=3.10"` en `pyproject.toml`).
- Una instalación de Python con Tkinter disponible, porque la interfaz usa `tkinter` y
  `customtkinter`.
- `customtkinter>=5.2`, la única dependencia de ejecución declarada.
- El ejecutable de `yt-dlp` en `bin/yt-dlp.exe` (Windows) o `bin/yt-dlp` (Linux/macOS).
- Para obtener MP3, `yt-dlp` necesita localizar `ffmpeg` por su cuenta. El código ejecuta
  `yt-dlp` con `-x --audio-format mp3`, pero no le pasa `--ffmpeg-location`.
- MusicBrainz Picard es opcional. Si se quiere abrir desde la aplicación, hay que indicar la
  ruta de su ejecutable en la ventana **Rutas (Traveller)**.

No se necesitan claves API, tokens ni OAuth.

## Instalación

No hay `requirements.txt`; las dependencias están declaradas en `pyproject.toml`. Desde la raíz
del repositorio:

```powershell
python -m venv venv
.\venv\Scripts\Activate.ps1
python -m pip install "customtkinter>=5.2"
```

En Linux/macOS, la activación del entorno virtual es:

```bash
python3 -m venv venv
source venv/bin/activate
python -m pip install "customtkinter>=5.2"
```

Para ejecutar las pruebas, instala también las dependencias de desarrollo:

```powershell
python -m pip install pytest pytest-mock
```

El repositorio ignora `bin/`, así que una copia nueva no incluye los binarios. Coloca el
ejecutable de `yt-dlp` en `bin/` antes de descargar. En este checkout, `bin/` contiene además
`ffmpeg.exe`, `ffprobe.exe`, `ffplay.exe` y `fpcalc.exe` para Windows; esos archivos locales no
están versionados.

## Estructura del repositorio

```text
.
├── main.py                     # Punto de entrada: crea modelos, servicios, vista y controlador
├── pyproject.toml              # Metadatos, dependencia customtkinter y configuración de pytest
├── .gitignore
├── assets/
│   └── imgs/
│       ├── logo.ico
│       └── logo.png
├── bin/                        # Ignorado por git; binarios locales (yt-dlp, ffmpeg, ...)
├── src/
│   ├── controller/
│   │   ├── cancel_manager.py
│   │   ├── config_controller.py
│   │   ├── download_controller.py
│   │   ├── main_controller.py
│   │   ├── picard_controller.py
│   │   └── style_controller.py
│   ├── models/
│   │   ├── artist_model.py
│   │   ├── base_model.py
│   │   └── traveller_model.py
│   ├── services/
│   │   ├── download_service.py
│   │   └── picard_service.py
│   ├── utils/
│   │   ├── constants.py
│   │   ├── icon_helper.py
│   │   ├── logging_setup.py
│   │   ├── path_helper.py
│   │   └── theme_provider.py
│   └── view/
│       ├── cancel_dialog_view.py
│       ├── davinci_view.py
│       ├── error_report_view.py
│       ├── main_view.py
│       ├── modern_view.py
│       ├── mother_view.py
│       ├── traditional_view.py
│       └── utils_view.py
└── tests/
    ├── test_config_controller.py
    ├── test_download_controller.py
    ├── test_download_service.py
    ├── test_models.py
    └── test_path_helper.py
```

Los paquetes de `src/` se importan como `src.controller`, `src.models`, etc. No hay archivos
`__init__.py`; el proyecto se ejecuta desde la raíz del repositorio.

## Ejecución

Desde la raíz del repositorio:

```powershell
python main.py
```

Al arrancar, si `traveller.json` no tiene una carpeta de descarga configurada, la aplicación abre
automáticamente la ventana **Rutas (Traveller)**. La barra superior permite:

- **Cambiar Vista**: alterna entre la vista moderna (barra de progreso) y la tradicional (registro
  de texto).
- **Rutas**: configura la carpeta de descarga, la ruta de Picard y la carpeta de configuración.
- **Estilos**: cambia el tema visual entre `Light`, `Dracula`, `Punk`, `Tecno Caotico` y `Kwaii`.
- **Abrir Picard**: lanza Picard con la carpeta de descarga como argumento, si está configurado.

La vista de descarga permite pegar un enlace, elegir la calidad (`Máxima Calidad`,
`Calidad Media` o `Audio Rápido`), marcar **Cargar automáticamente en Picard al finalizar** y
pulsar **Descargar** o **Cancelar**.

El flujo de descarga ejecuta `bin/yt-dlp[.exe]` con `--no-update`, extrae el audio y lo convierte
a MP3. El nombre de salida usa el patrón
`%(artist,uploader)s - %(track,title)s.%(ext)s`. La cancelación pausa el proceso, pide
confirmación, termina el proceso y elimina los archivos temporales `*.part`, `*.ytdl` y `*.temp`
de la carpeta de descarga.

Para ejecutar las pruebas:

```powershell
python -m pytest
```

`pyproject.toml` configura `testpaths = ["tests"]`.

## Red y APIs

El código Python no consume APIs HTTP directamente ni incluye claves API, tokens u OAuth. No usa
bibliotecas como `requests`, `urllib` o `httpx` para descargar contenido.

El tráfico externo proviene de:

- `bin/yt-dlp`, ejecutado con `--no-update`, que contacta con los sitios de origen de los enlaces
  introducidos por el usuario para descargar el audio. `--no-update` desactiva la actualización
  automática de `yt-dlp`; no impide la descarga.
- MusicBrainz Picard, si el usuario lo abre y realiza búsquedas o consultas desde su propia
  interfaz. Es una aplicación externa; When Music Arise solo la lanza y no controla esas
  consultas.

## Etiquetador local (MusicBrainz Picard)

Picard no está incluido en el repositorio. La aplicación puede abrirlo de dos formas:

- Manualmente con el botón **Abrir Picard**.
- Automáticamente al finalizar una descarga, si se marcó la casilla correspondiente y la
  descarga terminó correctamente.

La comprobación previa a la apertura automática usa `ServicioPicard.existen_audios()`, que solo
detecta archivos `*.mp3` directamente en la carpeta de descarga. No busca otros formatos de audio
ni entra en subcarpetas. Si no encuentra ningún `.mp3`, la vista muestra
`⚠ Picard omitido: No se encontraron archivos .mp3 en la carpeta destino.`

Comportamiento de la apertura:

- Si `ruta_picard` está vacía, `ControladorPicard.abrir_picard()` invoca el callback de
  advertencia y la interfaz muestra un `messagebox.showwarning` indicando que no se ha
  configurado la ruta de Picard.
- Si `ruta_picard` tiene un valor pero el archivo ya no existe en disco,
  `ServicioPicard.abrir_programa()` registra `logger.warning("La ruta de Picard no existe: ...")`
  y retorna sin mostrar ningún aviso en la interfaz.
- Si la ruta existe, Picard se lanza como proceso independiente. La carpeta de descarga se pasa
  como argumento solo si también existe.

## Configuración, estado y binarios

### Carpeta de configuración

La carpeta activa se resuelve en este orden:

1. La variable de entorno `WMA_CONFIG_DIR`, si contiene una ruta no vacía.
2. El contenido del archivo puntero `config_dir.txt`, ubicado en la carpeta predeterminada.
3. La carpeta predeterminada del sistema.

Ubicaciones predeterminadas en el código:

- **Windows**: `Path.home() / "AppData" / "Roaming" / "WhenMusicArise"`, que normalmente
  corresponde a `%APPDATA%\WhenMusicArise`.
- **Linux/macOS**: `~/.config/when-music-arise`.

La carpeta se crea automáticamente si no existe. `WMA_CONFIG_DIR` tiene prioridad sobre
`config_dir.txt`.

### Archivos de estado

Dentro de la carpeta de configuración activa:

- `traveller.json`: rutas de descarga y de Picard. Valores predeterminados:
  `{"ruta_descarga": "", "ruta_picard": ""}`.
- `artist.json`: tema visual. Valor predeterminado: `{"tema": "Light"}`. El valor antiguo
  `Windows Classic` se normaliza a `Light` al leerlo.
- `wma_debug.log`: registro de la aplicación (nivel `INFO`, archivo y consola).

El puntero `config_dir.txt` se guarda en la carpeta predeterminada, no en la carpeta activa. Al
guardar una carpeta de configuración personalizada se escribe ese puntero; al dejar el campo
vacío se elimina y se vuelve a la ubicación predeterminada. La acción **Borrar Configuración**
elimina `traveller.json` y `artist.json` de la carpeta activa, restablece el puntero e intenta
eliminar la carpeta; no elimina otros archivos que pueda haber en ella.

### Binarios

`download_service.py` resuelve `bin/yt-dlp.exe` en Windows y `bin/yt-dlp` en otras plataformas.
En ejecución desde fuente se busca bajo el directorio de trabajo, por lo que conviene ejecutar
`python main.py` desde la raíz del repositorio. Si el proceso está empaquetado (`sys.frozen`),
también se busca junto al ejecutable y en `sys._MEIPASS`.

`bin/` está excluido por `.gitignore`; los binarios locales no forman parte del repositorio. El
código no descarga ni actualiza `yt-dlp` automáticamente en esta rama.

## Convivencia con la rama C#/.NET

La rama `implementacioC#` comparte con esta rama:

- La misma carpeta de configuración predeterminada (`%APPDATA%\WhenMusicArise` en Windows y
  `~/.config/when-music-arise` en Unix).
- La misma variable de entorno `WMA_CONFIG_DIR`.
- El mismo archivo puntero `config_dir.txt` en la carpeta predeterminada.

Por tanto, cambiar la carpeta de configuración o el puntero desde una rama afecta a la resolución
de la otra. Evita usar ambas ramas con configuraciones independientes al mismo tiempo.

## Exclusiones relevantes de `.gitignore`

- `bin/`: los ejecutables locales de `yt-dlp`, `ffmpeg`, etc. no se versionan.
- `venv/`: entorno virtual local.
- `__pycache__/`, `.pytest_cache/`, `*.pyc`: cachés y bytecode de Python.
- `*.log`: registros locales.
