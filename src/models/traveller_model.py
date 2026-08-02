from src.models.base_model import BaseModel


class ModeloViajero(BaseModel):
    _nombre_archivo = "traveller.json"
    _defaults = {"ruta_descarga": "", "ruta_picard": ""}

    def leer_rutas(self) -> dict:
        return self._leer()

    def guardar_rutas(self, rutas: dict):
        self._guardar(rutas)
