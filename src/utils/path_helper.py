import logging
import os
import sys
from pathlib import Path

logger = logging.getLogger(__name__)

NOMBRE_PUNTERO_CONFIG = "config_dir.txt"
VARIABLE_ENTORNO_CONFIG = "WMA_CONFIG_DIR"


def obtener_ruta_absoluta(ruta_relativa: str) -> str:
    candidatos = [os.path.abspath(".")]

    if getattr(sys, "frozen", False):
        if hasattr(sys, "_MEIPASS"):
            candidatos.insert(0, sys._MEIPASS)
        candidatos.insert(0, os.path.dirname(sys.executable))

    for directorio_base in candidatos:
        ruta = os.path.join(directorio_base, ruta_relativa)
        if os.path.exists(ruta):
            return ruta

    return os.path.join(candidatos[0], ruta_relativa)


def obtener_ruta_config_predeterminada() -> Path:
    if sys.platform == "win32":
        return Path.home() / "AppData" / "Roaming" / "WhenMusicArise"
    return Path.home() / ".config" / "when-music-arise"


def obtener_ruta_puntero_config() -> Path:
    return obtener_ruta_config_predeterminada() / NOMBRE_PUNTERO_CONFIG


def obtener_ruta_config() -> Path:
    variable = os.environ.get(VARIABLE_ENTORNO_CONFIG, "").strip()
    if variable:
        base = Path(variable).expanduser()
    else:
        ruta_puntero = obtener_ruta_puntero_config()
        try:
            contenido = ruta_puntero.read_text(encoding="utf-8").strip()
        except OSError:
            contenido = ""
        if contenido:
            base = Path(contenido).expanduser()
        else:
            base = obtener_ruta_config_predeterminada()

    base.mkdir(parents=True, exist_ok=True)
    return base


def establecer_ruta_config(directorio: str) -> Path:
    base = Path(directorio).expanduser()
    base.mkdir(parents=True, exist_ok=True)

    ruta_puntero = obtener_ruta_puntero_config()
    ruta_puntero.parent.mkdir(parents=True, exist_ok=True)
    ruta_puntero.write_text(str(base.resolve()), encoding="utf-8")
    logger.info("Carpeta de configuración establecida en: %s", base)
    return base


def restablecer_ruta_config() -> Path:
    ruta_puntero = obtener_ruta_puntero_config()
    try:
        ruta_puntero.unlink()
        logger.info("Puntero de configuración eliminado; se usa la ubicación por defecto.")
    except OSError:
        pass
    return obtener_ruta_config_predeterminada()


def eliminar_configuracion() -> None:
    directorio = obtener_ruta_config()
    for nombre in ("traveller.json", "artist.json"):
        archivo = directorio / nombre
        try:
            archivo.unlink()
            logger.info("Configuración eliminada: %s", archivo)
        except OSError as error:
            logger.warning("No se pudo eliminar %s: %s", archivo, error)

    restablecer_ruta_config()

    try:
        directorio.rmdir()
        logger.info("Carpeta de configuración eliminada: %s", directorio)
    except OSError:
        pass
