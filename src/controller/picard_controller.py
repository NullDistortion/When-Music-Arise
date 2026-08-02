class ControladorPicard:
    def __init__(self, servicio_picard, modelo_viajero, callback_advertencia=None):
        self.servicio_picard = servicio_picard
        self.modelo_viajero = modelo_viajero
        self.callback_advertencia = callback_advertencia

    def abrir_picard(self):
        rutas = self.modelo_viajero.leer_rutas()
        ruta_ejecutable = rutas.get("ruta_picard", "").strip()
        ruta_descargas = rutas.get("ruta_descarga", "").strip()

        if not ruta_ejecutable:
            if self.callback_advertencia:
                self.callback_advertencia(
                    "Advertencia de Picard",
                    "No se ha configurado la ruta de MusicBrainz Picard.\n\nPor favor, dirígete a 'Rutas (Traveller)'.",
                )
            return

        self.servicio_picard.abrir_programa(ruta_ejecutable, ruta_descargas)

    def existen_audios_descargados(self, ruta_descarga: str) -> bool:
        return self.servicio_picard.existen_audios(ruta_descarga)
