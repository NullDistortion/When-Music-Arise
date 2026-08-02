import logging


def configurar_logging(nivel: int = logging.INFO):
    logging.basicConfig(
        level=nivel,
        format="%(asctime)s [%(levelname)s] %(name)s: %(message)s",
        handlers=[
            logging.FileHandler("wma_debug.log", encoding="utf-8"),
            logging.StreamHandler(),
        ],
    )
