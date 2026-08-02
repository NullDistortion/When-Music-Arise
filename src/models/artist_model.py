from src.models.base_model import BaseModel
from src.utils.constants import DEFAULT_TEMA


class ModeloArtista(BaseModel):
    _nombre_archivo = "artist.json"
    _defaults = {"tema": DEFAULT_TEMA}

    def leer_estilos(self) -> dict:
        estilos = self._leer()

        if estilos.get("tema", DEFAULT_TEMA) == "Windows Classic":
            estilos["tema"] = DEFAULT_TEMA
            self._guardar(estilos)

        return estilos

    def guardar_estilos(self, estilos: dict):
        self._guardar(estilos)
