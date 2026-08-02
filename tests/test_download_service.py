from src.services.download_service import ServicioDescarga
from src.utils.constants import ARGS_CALIDAD, CalidadAudio, calidad_por_valor


def test_calidad_por_valor_mapea_enum():
    assert calidad_por_valor("Audio Rápido") == CalidadAudio.RAPIDA
    assert calidad_por_valor("Calidad Media") == CalidadAudio.MEDIA
    assert calidad_por_valor("Máxima Calidad") == CalidadAudio.MAXIMA


def test_calidad_por_valor_desconocida_usa_maxima():
    assert calidad_por_valor("Cualquier Cosa") == CalidadAudio.MAXIMA


def test_args_calidad_tiene_argumentos_por_enum():
    assert ARGS_CALIDAD[CalidadAudio.RAPIDA] == ["-f", "worstaudio/worst"]
    assert ARGS_CALIDAD[CalidadAudio.MEDIA] == ["-f", "bestaudio/best", "--audio-quality", "5"]
    assert ARGS_CALIDAD[CalidadAudio.MAXIMA] == ["-f", "bestaudio/best", "--audio-quality", "0"]


def test_limpiar_temporales_elimina_solo_archivos_incompletos(tmp_path):
    (tmp_path / "a.part").write_text("x", encoding="utf-8")
    (tmp_path / "b.ytdl").write_text("x", encoding="utf-8")
    (tmp_path / "c.temp").write_text("x", encoding="utf-8")
    (tmp_path / "cancion.mp3").write_text("x", encoding="utf-8")

    ServicioDescarga().limpiar_temporales(str(tmp_path))

    assert not (tmp_path / "a.part").exists()
    assert not (tmp_path / "b.ytdl").exists()
    assert not (tmp_path / "c.temp").exists()
    assert (tmp_path / "cancion.mp3").exists()


def test_limpiar_temporales_no_falla_si_directorio_no_existe(tmp_path):
    ServicioDescarga().limpiar_temporales(str(tmp_path / "no-existe"))


def test_traducir_error_reconoce_motivos_comunes():
    servicio = ServicioDescarga()
    assert "Restricción de edad" in servicio._traducir_error("ERROR: Sign in to confirm your age")
    assert "Video privado" in servicio._traducir_error("ERROR: Private video")
    assert "no disponible" in servicio._traducir_error("ERROR: Video unavailable")
    assert "miembros" in servicio._traducir_error("ERROR: members-only content")
    assert "desconocido" in servicio._traducir_error("ERROR: otra cosa rara")
