import customtkinter as ctk

from src.utils.theme_provider import TEMAS
from src.utils.icon_helper import aplicar_icono


class DavinciView(ctk.CTkToplevel):
    def __init__(self, master):
        super().__init__(master)
        self.title("Estilos Visuales")
        self.geometry("400x200")  # Tamaño reducido ya que quitamos opciones
        self.grab_set()
        aplicar_icono(self)

        self.lbl_color = ctk.CTkLabel(self, text="Estilo Visual (Tema):", font=("Arial", 12, "bold"))
        self.lbl_color.pack(pady=(20, 5))

        self.combo_color = ctk.CTkComboBox(self, values=list(TEMAS.keys()))
        self.combo_color.pack(pady=5)

        self.btn_guardar = ctk.CTkButton(self, text="Aplicar y Guardar", fg_color="green")
        self.btn_guardar.pack(pady=30)

    def vincular_guardado(self, callback):
        self.btn_guardar.configure(command=callback)

    def obtener_estilos(self) -> dict:
        return {"tema": self.combo_color.get()}

    def cargar_estilos(self, tema: str):
        self.combo_color.set(tema)