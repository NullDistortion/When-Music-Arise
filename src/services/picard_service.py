import logging
import os
import subprocess
import sys
from pathlib import Path

logger = logging.getLogger(__name__)


class ServicioPicard:
    def abrir_programa(self, ruta_ejecutable: str, ruta_descargas: str):
        if not os.path.exists(ruta_ejecutable):
            logger.warning("La ruta de Picard no existe: %s", ruta_ejecutable)
            return

        try:
            argumentos = [ruta_ejecutable]
            if os.path.exists(ruta_descargas):
                argumentos.append(ruta_descargas)

            if sys.platform == "win32":
                flags = 0x00000008 | 0x00000200  # DETACHED_PROCESS | CREATE_NEW_PROCESS_GROUP
                subprocess.Popen(argumentos, creationflags=flags, close_fds=True)
            else:
                subprocess.Popen(argumentos, start_new_session=True, close_fds=True)

            logger.info("Ejecutando Picard en: %s", ruta_descargas)

        except Exception as error:
            logger.exception("Fallo al intentar abrir Picard: %s", error)

    def existen_audios(self, ruta_descarga: str) -> bool:
        directorio = Path(ruta_descarga)
        return directorio.is_dir() and bool(list(directorio.glob("*.mp3")))
