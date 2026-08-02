import json
import logging
from pathlib import Path

from src.utils.path_helper import obtener_ruta_config

logger = logging.getLogger(__name__)


class BaseModel:
    _nombre_archivo: str = ""
    _defaults: dict = {}

    def __init__(self, directorio=None):
        if directorio is None:
            directorio = obtener_ruta_config()
        self._directorio = Path(directorio)
        self._directorio.mkdir(parents=True, exist_ok=True)
        self._ruta = self._directorio / self._nombre_archivo
        self._migrar_desde_basement()

    def _migrar_desde_basement(self):
        if self._ruta.exists():
            return

        ruta_legacy = Path("basement") / self._nombre_archivo
        if not ruta_legacy.exists():
            return

        try:
            self._ruta.write_text(ruta_legacy.read_text(encoding="utf-8"), encoding="utf-8")
            logger.info("Migrado %s desde basement/ a %s", self._nombre_archivo, self._directorio)
        except OSError as error:
            logger.warning("No se pudo migrar %s: %s", self._nombre_archivo, error)

    def _leer(self) -> dict:
        try:
            datos = json.loads(self._ruta.read_text(encoding="utf-8"))
            if isinstance(datos, dict):
                return datos
            logger.warning("%s no contiene un objeto JSON válido", self._ruta)
        except FileNotFoundError:
            pass
        except (json.JSONDecodeError, OSError) as error:
            logger.warning("No se pudo leer %s: %s", self._ruta, error)
        return dict(self._defaults)

    def _guardar(self, datos: dict):
        self._ruta.write_text(json.dumps(datos, indent=4), encoding="utf-8")
