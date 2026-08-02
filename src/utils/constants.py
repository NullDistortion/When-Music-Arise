from enum import Enum


class CalidadAudio(Enum):
    MAXIMA = "Máxima Calidad"
    MEDIA = "Calidad Media"
    RAPIDA = "Audio Rápido"


ARGS_CALIDAD = {
    CalidadAudio.RAPIDA: ["-f", "worstaudio/worst"],
    CalidadAudio.MEDIA: ["-f", "bestaudio/best", "--audio-quality", "5"],
    CalidadAudio.MAXIMA: ["-f", "bestaudio/best", "--audio-quality", "0"],
}

VALORES_CALIDAD = [calidad.value for calidad in CalidadAudio]


def calidad_por_valor(valor: str) -> CalidadAudio:
    for calidad in CalidadAudio:
        if calidad.value == valor:
            return calidad
    return CalidadAudio.MAXIMA


TEMAS_CLAROS = {"Light", "Kwaii"}

DEFAULT_TEMA = "Light"
