from src.view.cancel_dialog_view import CancelDialogView


class GestorCancelacion:
    """Coordina el flujo de pausa, confirmación y limpieza al cancelar una descarga."""

    def __init__(self, servicio_descarga, modelo_viajero, controlador_descarga):
        self.servicio_descarga = servicio_descarga
        self.modelo_viajero = modelo_viajero
        self.controlador_descarga = controlador_descarga
        self.ventana_confirmacion = None

    def solicitar_cancelacion(self):
        self.servicio_descarga.pausar_descarga()

        self.ventana_confirmacion = CancelDialogView(
            self.controlador_descarga.vista_activa,
            on_confirmar=self._ejecutar_cancelacion,
            on_cancelar=self._reanudar,
        )

    def _reanudar(self):
        if self.ventana_confirmacion:
            self.ventana_confirmacion.destroy()
        self.servicio_descarga.reanudar_descarga()

    def _ejecutar_cancelacion(self):
        if self.ventana_confirmacion:
            self.ventana_confirmacion.destroy()

        self.controlador_descarga.despachar_mensaje_vista("Cancelando proceso y limpiando archivos...")

        self.servicio_descarga.cancelar_descarga()

        rutas = self.modelo_viajero.leer_rutas()
        ruta_destino = rutas.get("ruta_descarga", "")
        self.servicio_descarga.limpiar_temporales(ruta_destino)

        self.controlador_descarga.despachar_mensaje_vista("❌ Descarga cancelada por el usuario.")
