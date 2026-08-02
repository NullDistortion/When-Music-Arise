import pytest

from src.controller.config_controller import ControladorConfig
from src.utils import path_helper


class _ModeloFake:
    def __init__(self):
        self.directorio = None
        self.rutas = {}

    def leer_rutas(self):
        return self.rutas

    def guardar_rutas(self, rutas):
        self.rutas = rutas

    def establecer_directorio(self, directorio):
        self.directorio = directorio


class _VistaFake:
    def __init__(self, datos):
        self.datos = datos
        self.destruida = False

    def cargar_rutas(self, descarga, picard, config):
        pass

    def vincular_guardado(self, callback):
        pass

    def vincular_borrado(self, callback):
        pass

    def obtener_rutas(self):
        return self.datos

    def destroy(self):
        self.destruida = True


@pytest.fixture
def ruta_predeterminada(tmp_path, monkeypatch):
    base = tmp_path / "config_por_defecto"
    monkeypatch.setattr(path_helper, "obtener_ruta_config_predeterminada", lambda: base)
    return base


def test_guardar_rutas_con_campo_config_vacio_restablece_default(tmp_path, monkeypatch, ruta_predeterminada):
    monkeypatch.delenv(path_helper.VARIABLE_ENTORNO_CONFIG, raising=False)
    activa = tmp_path / "config_activa"
    path_helper.establecer_ruta_config(str(activa))

    modelo_viajero = _ModeloFake()
    modelo_artista = _ModeloFake()
    controlador = ControladorConfig(modelo_viajero, modelo_artista)

    vista = _VistaFake({"ruta_descarga": "/tmp", "ruta_picard": "", "ruta_config": ""})
    controlador.vista_utils = vista
    controlador.guardar_rutas()

    assert modelo_viajero.rutas == {"ruta_descarga": "/tmp", "ruta_picard": ""}
    assert modelo_viajero.directorio == str(ruta_predeterminada)
    assert modelo_artista.directorio == str(ruta_predeterminada)


def test_borrado_reapunta_a_carpeta_activa(tmp_path, monkeypatch, ruta_predeterminada):
    activa = tmp_path / "config_env"
    monkeypatch.setenv(path_helper.VARIABLE_ENTORNO_CONFIG, str(activa))
    monkeypatch.setattr(
        "src.controller.config_controller.messagebox.askyesno",
        lambda *args, **kwargs: True,
    )

    modelo_viajero = _ModeloFake()
    modelo_artista = _ModeloFake()
    controlador = ControladorConfig(modelo_viajero, modelo_artista)

    vista = _VistaFake({})
    controlador.vista_utils = vista
    controlador._solicitar_borrado()

    assert modelo_viajero.directorio == str(activa)
    assert modelo_artista.directorio == str(activa)
    assert vista.destruida
