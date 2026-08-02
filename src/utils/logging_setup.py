import logging

from src.utils.path_helper import obtener_ruta_config


def configurar_logging(nivel: int = logging.INFO):
    ruta_log = obtener_ruta_config() / "wma_debug.log"
    logging.basicConfig(
        level=nivel,
        format="%(asctime)s [%(levelname)s] %(name)s: %(message)s",
        handlers=[
            logging.FileHandler(ruta_log, encoding="utf-8"),
            logging.StreamHandler(),
        ],
    )
