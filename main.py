from src.utils.logging_setup import configurar_logging

from src.view.main_view import MainView

from src.models.artist_model import ModeloArtista
from src.models.traveller_model import ModeloViajero

from src.services.download_service import ServicioDescarga
from src.services.picard_service import ServicioPicard

from src.controller.main_controller import ControladorPrincipal


def iniciar_aplicacion():
    configurar_logging()

    modelo_artista = ModeloArtista()
    modelo_viajero = ModeloViajero()

    servicio_descarga = ServicioDescarga()
    servicio_picard = ServicioPicard()

    vista_principal = MainView()

    ControladorPrincipal(
        vista_principal=vista_principal,
        modelo_artista=modelo_artista,
        modelo_viajero=modelo_viajero,
        servicio_descarga=servicio_descarga,
        servicio_picard=servicio_picard
    )

    vista_principal.mainloop()


if __name__ == "__main__":
    iniciar_aplicacion()
