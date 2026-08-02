import pytest

from src.utils import path_helper
from src.utils.path_helper import (
    NOMBRE_PUNTERO_CONFIG,
    VARIABLE_ENTORNO_CONFIG,
    eliminar_configuracion,
    establecer_ruta_config,
    obtener_ruta_config,
    obtener_ruta_config_predeterminada,
    restablecer_ruta_config,
)


@pytest.fixture
def ruta_predeterminada(tmp_path, monkeypatch):
    base = tmp_path / "config_por_defecto"
    monkeypatch.setattr(path_helper, "obtener_ruta_config_predeterminada", lambda: base)
    return base


def test_obtener_ruta_config_usa_ubicacion_por_defecto(ruta_predeterminada, monkeypatch):
    monkeypatch.delenv(VARIABLE_ENTORNO_CONFIG, raising=False)
    ruta = obtener_ruta_config()
    assert ruta == ruta_predeterminada
    assert ruta.exists()


def test_obtener_ruta_config_respeta_variable_entorno(tmp_path, monkeypatch):
    carpeta = tmp_path / "config_env"
    monkeypatch.setenv(VARIABLE_ENTORNO_CONFIG, str(carpeta))
    assert obtener_ruta_config() == carpeta
    assert carpeta.exists()


def test_establecer_y_restablecer_ruta_config(tmp_path, monkeypatch, ruta_predeterminada):
    nueva = tmp_path / "config_personalizada"
    monkeypatch.delenv(VARIABLE_ENTORNO_CONFIG, raising=False)

    resultado = establecer_ruta_config(str(nueva))
    assert resultado == nueva

    puntero = ruta_predeterminada / NOMBRE_PUNTERO_CONFIG
    assert puntero.exists()
    assert obtener_ruta_config() == nueva

    restablecer_ruta_config()
    assert not puntero.exists()
    assert obtener_ruta_config() == ruta_predeterminada


def test_eliminar_configuracion_borra_json_y_puntero(tmp_path, monkeypatch, ruta_predeterminada):
    monkeypatch.delenv(VARIABLE_ENTORNO_CONFIG, raising=False)
    carpeta = tmp_path / "config_activa"
    establecer_ruta_config(str(carpeta))
    (carpeta / "traveller.json").write_text("{}", encoding="utf-8")
    (carpeta / "artist.json").write_text("{}", encoding="utf-8")
    (carpeta / "datos_personales.json").write_text("{}", encoding="utf-8")

    eliminar_configuracion()

    assert not (carpeta / "traveller.json").exists()
    assert not (carpeta / "artist.json").exists()
    assert (carpeta / "datos_personales.json").exists()
    assert not (ruta_predeterminada / NOMBRE_PUNTERO_CONFIG).exists()
