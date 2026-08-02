from src.utils.constants import DEFAULT_TEMA


class ControladorEstilo:
    def __init__(self, on_estilo_guardado, modelo_artista):
        self.on_estilo_guardado = on_estilo_guardado
        self.modelo_artista = modelo_artista
        self.vista_davinci = None

    def establecer_vista(self, vista):
        self.vista_davinci = vista

        estilos_actuales = self.modelo_artista.leer_estilos()
        tema = estilos_actuales.get("tema", DEFAULT_TEMA)

        self.vista_davinci.cargar_estilos(tema)
        self.vista_davinci.vincular_guardado(self.guardar_y_aplicar)

    def guardar_y_aplicar(self):
        nuevos_estilos = self.vista_davinci.obtener_estilos()
        self.modelo_artista.guardar_estilos(nuevos_estilos)
        self.on_estilo_guardado()
        self.vista_davinci.destroy()
