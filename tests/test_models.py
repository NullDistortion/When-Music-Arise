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


def test_leer_rutas_devuelve_default_si_no_existe_archivo(tmp_path):
    modelo = ModeloViajero(directorio=tmp_path)
    assert modelo.leer_rutas() == {"ruta_descarga": "", "ruta_picard": ""}


def test_guardar_y_releer_rutas(tmp_path):
    modelo = ModeloViajero(directorio=tmp_path)
    modelo.guardar_rutas({"ruta_descarga": "/tmp", "ruta_picard": "/usr/bin/picard"})
    assert modelo.leer_rutas()["ruta_descarga"] == "/tmp"


def test_establecer_directorio_redirige_el_modelo(tmp_path):
    primer_directorio = tmp_path / "primero"
    segundo_directorio = tmp_path / "segundo"

    modelo = ModeloViajero(directorio=primer_directorio)
    modelo.guardar_rutas({"ruta_descarga": "/tmp", "ruta_picard": ""})

    modelo.establecer_directorio(segundo_directorio)
    assert not (segundo_directorio / "traveller.json").exists()
    assert modelo.leer_rutas() == {"ruta_descarga": "", "ruta_picard": ""}

    modelo.guardar_rutas({"ruta_descarga": "/otro", "ruta_picard": ""})
    assert (segundo_directorio / "traveller.json").exists()
    assert (primer_directorio / "traveller.json").exists()
