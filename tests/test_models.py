import json

from src.models.artist_model import ModeloArtista
from src.models.traveller_model import ModeloViajero


def test_leer_estilos_devuelve_default_si_no_existe_archivo(tmp_path):
    modelo = ModeloArtista(directorio=tmp_path)
    assert modelo.leer_estilos() == {"tema": "Light"}


def test_guardar_y_releer_estilos(tmp_path):
    modelo = ModeloArtista(directorio=tmp_path)
    modelo.guardar_estilos({"tema": "Dracula"})
    assert modelo.leer_estilos()["tema"] == "Dracula"


def test_normaliza_tema_legacy_windows_classic(tmp_path):
    (tmp_path / "artist.json").write_text('{"tema": "Windows Classic"}', encoding="utf-8")
    modelo = ModeloArtista(directorio=tmp_path)
    assert modelo.leer_estilos()["tema"] == "Light"
    guardado = json.loads((tmp_path / "artist.json").read_text(encoding="utf-8"))
    assert guardado["tema"] == "Light"


def test_migra_artista_desde_basement(tmp_path, monkeypatch):
    legacy = tmp_path / "basement"
    legacy.mkdir()
    (legacy / "artist.json").write_text('{"tema": "Punk"}', encoding="utf-8")
    monkeypatch.chdir(tmp_path)

    config = tmp_path / "config"
    modelo = ModeloArtista(directorio=config)
    assert modelo.leer_estilos()["tema"] == "Punk"


def test_leer_rutas_devuelve_default_si_no_existe_archivo(tmp_path):
    modelo = ModeloViajero(directorio=tmp_path)
    assert modelo.leer_rutas() == {"ruta_descarga": "", "ruta_picard": ""}


def test_guardar_y_releer_rutas(tmp_path):
    modelo = ModeloViajero(directorio=tmp_path)
    modelo.guardar_rutas({"ruta_descarga": "/tmp", "ruta_picard": "/usr/bin/picard"})
    assert modelo.leer_rutas()["ruta_descarga"] == "/tmp"
