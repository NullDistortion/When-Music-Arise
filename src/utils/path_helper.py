import os
import sys
from pathlib import Path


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


def obtener_ruta_config() -> Path:
    if sys.platform == "win32":
        base = Path.home() / "AppData" / "Roaming" / "WhenMusicArise"
    else:
        base = Path.home() / ".config" / "when-music-arise"
    base.mkdir(parents=True, exist_ok=True)
    return base