import logging
import os
import re
import subprocess
import sys
import threading
from pathlib import Path

from src.utils.constants import ARGS_CALIDAD, calidad_por_valor
from src.utils.path_helper import obtener_ruta_absoluta

logger = logging.getLogger(__name__)

NOMBRE_MOTOR = "yt-dlp.exe" if sys.platform == "win32" else "yt-dlp"


class ServicioDescarga:
    def __init__(self):
        self.proceso = None
        self._pausar_evento = threading.Event()
        self._cancelar_evento = threading.Event()
        self._pausar_evento.set()

    def pausar_descarga(self):
        self._pausar_evento.clear()

    def reanudar_descarga(self):
        self._pausar_evento.set()

    def cancelar_descarga(self):
        self._cancelar_evento.set()
        self._pausar_evento.set()
        if self.proceso:
            try:
                self.proceso.terminate()
            except Exception:
                logger.exception("Error al terminar el proceso del motor de descarga")

    def limpiar_temporales(self, ruta_destino: str):
        directorio = Path(ruta_destino)
        if not directorio.is_dir():
            return

        for patron in ["*.part", "*.ytdl", "*.temp"]:
            for archivo in directorio.glob(patron):
                try:
                    archivo.unlink()
                    logger.info("Eliminado temporal: %s", archivo)
                except OSError:
                    logger.exception("No se pudo eliminar el temporal %s", archivo)

    def ejecutar_descarga(self, enlace: str, calidad: str, ruta_destino: str, callback_progreso, callback_texto, callback_fin):
        self._pausar_evento.set()
        self._cancelar_evento.clear()

        hilo_descarga = threading.Thread(
            target=self._tarea_en_segundo_plano,
            args=(enlace, calidad, ruta_destino, callback_progreso, callback_texto, callback_fin),
            daemon=True,
        )
        hilo_descarga.start()

    def _construir_comando(self, enlace: str, calidad: str, ruta_destino: str) -> list:
        argumentos_calidad = ARGS_CALIDAD[calidad_por_valor(calidad)]
        ruta_motor = obtener_ruta_absoluta(os.path.join("bin", NOMBRE_MOTOR))

        return [
            ruta_motor, "--no-update", "-x", "--audio-format", "mp3",

            # 1. Extracción inteligente de metadatos desde el título
            "--parse-metadata", "title:%(artist)s - %(track)s",

            # 2. Formato de nombre de archivo con lógica condicional de respaldo (fallback)
            "--output", f"{ruta_destino}/%(artist,uploader)s - %(track,title)s.%(ext)s",

            # 3. Limpieza dual de etiquetas para el título original y la pista extraída
            "--replace-in-metadata", "title", r"(?i)\s*[\(\[].*?(?:official|music|video|audio|lyric).*?[\)\]]\s*", "",
            "--replace-in-metadata", "track", r"(?i)\s*[\(\[].*?(?:official|music|video|audio|lyric).*?[\)\]]\s*", "",

            *argumentos_calidad, "--newline", enlace,
        ]

    def _traducir_error(self, linea: str) -> str:
        texto = linea.lower()

        if "sign in to confirm your age" in texto:
            return "Restricción de edad (+18)"
        if "private video" in texto:
            return "Video privado"
        if "unavailable" in texto:
            return "Video no disponible / Eliminado"
        if "members-only" in texto:
            return "Video exclusivo para miembros"
        return "Error desconocido de descarga"

    def _tarea_en_segundo_plano(self, enlace: str, calidad: str, ruta_destino: str, callback_progreso, callback_texto, callback_fin):
        exito_operacion = False
        errores_detectados = []
        callback_texto("Iniciando conexión con el servidor...")

        comando = self._construir_comando(enlace, calidad, ruta_destino)

        if not os.path.exists(comando[0]):
            callback_texto(f"Error Crítico: No se encontró el motor en {comando[0]}")
            callback_fin(False, errores_detectados)
            return

        opciones_proceso = {
            "stdout": subprocess.PIPE,
            "stderr": subprocess.STDOUT,
            "text": True,
        }
        if sys.platform == "win32":
            opciones_proceso["creationflags"] = subprocess.CREATE_NO_WINDOW

        try:
            self.proceso = subprocess.Popen(comando, **opciones_proceso)

            pista_actual = "Pista Individual"
            id_actual = ""

            for linea in self.proceso.stdout:
                self._pausar_evento.wait()
                if self._cancelar_evento.is_set():
                    break

                linea_limpia = linea.strip()
                if not linea_limpia:
                    continue

                # 1. Rastrear posición en la playlist
                match_item = re.search(r"Downloading item (\d+ of \d+)", linea_limpia)
                if match_item:
                    pista_actual = f"Pista {match_item.group(1)}"

                # 2. Rastrear ID del video actual
                match_url = re.search(r"watch\?v=([a-zA-Z0-9_-]+)", linea_limpia)
                if match_url:
                    id_actual = match_url.group(1)

                # 3. Capturar y traducir el error
                if linea_limpia.startswith("ERROR:"):
                    motivo = self._traducir_error(linea_limpia)
                    enlace_fallido = f"https://youtube.com/watch?v={id_actual}" if id_actual else "Enlace desconocido"
                    mensaje_amigable = f"{pista_actual} -> {motivo}\n   Link: {enlace_fallido}"
                    if mensaje_amigable not in errores_detectados:
                        errores_detectados.append(mensaje_amigable)

                callback_texto(linea_limpia)

                patron_porcentaje = re.search(r"(\d+\.\d+)%", linea_limpia)
                if patron_porcentaje:
                    callback_progreso(float(patron_porcentaje.group(1)))

            self.proceso.wait()

            if not self._cancelar_evento.is_set():
                if self.proceso.returncode == 0:
                    callback_texto("✔ Descarga completada con éxito.")
                    callback_progreso(100.0)
                    exito_operacion = True
                else:
                    callback_texto(f"⚠ Ocurrió un error o advertencia. Código: {self.proceso.returncode}")
                    exito_operacion = False

        except Exception as error:
            logger.exception("Error inesperado en el hilo de descarga")
            error_str = f"Error inesperado: {error}"
            callback_texto(error_str)
            errores_detectados.append(error_str)
        finally:
            callback_fin(exito_operacion, errores_detectados)
