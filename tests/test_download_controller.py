from src.controller.download_controller import ControladorDescarga


class _EtiquetaFake:
    def __init__(self):
        self.texto = None

    def configure(self, **kwargs):
        self.texto = kwargs.get("text")


class _VistaFake:
    def __init__(self):
        self.cola = []
        self.lbl_estado = _EtiquetaFake()
        self.progresos = []

    def after(self, ms, callback):
        self.cola.append(callback)

    def ejecutar(self):
        while self.cola:
            callback = self.cola.pop(0)
            callback()

    def actualizar_progreso(self, porcentaje, mensaje):
        self.progresos.append((porcentaje, mensaje))


def test_mensaje_no_toca_widget_directo_desde_otro_hilo():
    controlador = ControladorDescarga(None, None)
    vista = _VistaFake()
    controlador.vista_activa = vista

    controlador.despachar_mensaje_vista("Iniciando...")

    assert vista.lbl_estado.texto is None
    assert len(vista.cola) == 1

    vista.ejecutar()
    assert vista.lbl_estado.texto == "Iniciando..."


def test_progreso_se_coalesce_en_un_solo_refresco():
    controlador = ControladorDescarga(None, None)
    vista = _VistaFake()
    controlador.vista_activa = vista
    controlador.estado_texto = "Descargando..."

    controlador.actualizar_progreso_vista(10.0)
    controlador.actualizar_progreso_vista(45.5)

    assert len(vista.cola) == 1
    assert vista.progresos == []

    vista.ejecutar()
    assert vista.progresos == [(45.5, "Descargando...")]


def test_no_programa_refresco_si_vista_no_tiene_barra():
    controlador = ControladorDescarga(None, None)

    class _VistaSinBarra:
        def __init__(self):
            self.cola = []

        def after(self, ms, callback):
            self.cola.append(callback)

    vista = _VistaSinBarra()
    controlador.vista_activa = vista

    controlador.actualizar_progreso_vista(50.0)

    assert vista.cola == []
