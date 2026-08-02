import logging
import os
import sys
import tkinter as tk

from src.utils.path_helper import obtener_ruta_absoluta

logger = logging.getLogger(__name__)


def aplicar_icono(ventana, after_ms: int = 200):
    if sys.platform == "win32":
        ruta = obtener_ruta_absoluta(os.path.join("assets", "imgs", "logo.ico"))
        if os.path.exists(ruta):
            ventana.after(after_ms, lambda: ventana.iconbitmap(ruta))
    else:
        ruta = obtener_ruta_absoluta(os.path.join("assets", "imgs", "logo.png"))
        if os.path.exists(ruta):
            try:
                img = tk.PhotoImage(file=ruta)
                ventana.after(after_ms, lambda: ventana.iconphoto(False, img))
            except Exception as error:
                logger.debug("No se pudo aplicar el icono: %s", error)
