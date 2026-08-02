import tkinter.messagebox as messagebox

from src.utils.path_helper import (
    eliminar_configuracion,
    establecer_ruta_config,
    obtener_ruta_config,
    restablecer_ruta_config,
)


class ControladorConfig:
    def __init__(self, modelo_viajero, modelo_artista):
        self.modelo_viajero = modelo_viajero
        self.modelo_artista = modelo_artista
        self.vista_utils = None

    def establecer_vista(self, vista):
        self.vista_utils = vista

        rutas_actuales = self.modelo_viajero.leer_rutas()
        descarga = rutas_actuales.get("ruta_descarga", "")
        picard = rutas_actuales.get("ruta_picard", "")
        ruta_config = str(obtener_ruta_config())

        self.vista_utils.cargar_rutas(descarga, picard, ruta_config)
        self.vista_utils.vincular_guardado(self.guardar_rutas)
        self.vista_utils.vincular_borrado(self._solicitar_borrado)

    def guardar_rutas(self):
        nuevas_rutas = self.vista_utils.obtener_rutas()

        ruta_config_nueva = nuevas_rutas.get("ruta_config", "").strip()
        if ruta_config_nueva:
            if ruta_config_nueva != str(obtener_ruta_config()):
                establecer_ruta_config(ruta_config_nueva)
                self._reapuntar_modelos(ruta_config_nueva)
        else:
            restablecer_ruta_config()
            self._reapuntar_modelos(str(obtener_ruta_config()))

        rutas_persistibles = {
            clave: valor
            for clave, valor in nuevas_rutas.items()
            if clave != "ruta_config"
        }
        self.modelo_viajero.guardar_rutas(rutas_persistibles)
        self.vista_utils.destroy()

    def _reapuntar_modelos(self, directorio: str):
        self.modelo_viajero.establecer_directorio(directorio)
        self.modelo_artista.establecer_directorio(directorio)

    def _solicitar_borrado(self):
        confirmado = messagebox.askyesno(
            "Borrar Configuración",
            "Se eliminarán todos los ajustes guardados (rutas, temas y carpeta de configuración).\n\n¿Deseas continuar?",
            parent=self.vista_utils,
        )
        if not confirmado:
            return

        eliminar_configuracion()
        self._reapuntar_modelos(str(obtener_ruta_config()))
        self.vista_utils.destroy()
