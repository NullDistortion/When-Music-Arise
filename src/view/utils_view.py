import customtkinter as ctk
from customtkinter import filedialog
import sys

from src.utils.icon_helper import aplicar_icono


class UtilsView(ctk.CTkToplevel):
    def __init__(self, master):
        super().__init__(master)
        self.title("Configuración de Rutas (Traveller)")
        self.geometry("620x430")
        self.grab_set()
        aplicar_icono(self)

        self.lbl_descarga = ctk.CTkLabel(self, text="Carpeta de descarga:", font=("Arial", 12, "bold"))
        self.lbl_descarga.pack(anchor="w", padx=20, pady=(15, 5))

        fila_descarga = ctk.CTkFrame(self, fg_color="transparent")
        fila_descarga.pack(fill="x", padx=20, pady=5)

        self.entrada_descarga = ctk.CTkEntry(fila_descarga, width=430)
        self.entrada_descarga.pack(side="left", padx=(0, 10))

        self.btn_exp_descarga = ctk.CTkButton(fila_descarga, text="Explorar...", width=100, command=self._seleccionar_carpeta)
        self.btn_exp_descarga.pack(side="left")

        self.lbl_picard = ctk.CTkLabel(self, text="Ruta del ejecutable de Picard:", font=("Arial", 12, "bold"))
        self.lbl_picard.pack(anchor="w", padx=20, pady=(15, 5))

        fila_picard = ctk.CTkFrame(self, fg_color="transparent")
        fila_picard.pack(fill="x", padx=20, pady=5)

        self.entrada_picard = ctk.CTkEntry(fila_picard, width=430)
        self.entrada_picard.pack(side="left", padx=(0, 10))

        self.btn_exp_picard = ctk.CTkButton(fila_picard, text="Explorar...", width=100, command=self._seleccionar_archivo)
        self.btn_exp_picard.pack(side="left")

        self.lbl_config = ctk.CTkLabel(self, text="Carpeta de Configuración (Settings):", font=("Arial", 12, "bold"))
        self.lbl_config.pack(anchor="w", padx=20, pady=(15, 5))

        fila_config = ctk.CTkFrame(self, fg_color="transparent")
        fila_config.pack(fill="x", padx=20, pady=5)

        self.entrada_config = ctk.CTkEntry(fila_config, width=430)
        self.entrada_config.pack(side="left", padx=(0, 10))

        self.btn_exp_config = ctk.CTkButton(fila_config, text="Explorar...", width=100, command=self._seleccionar_carpeta_config)
        self.btn_exp_config.pack(side="left")

        frame_acciones = ctk.CTkFrame(self, fg_color="transparent")
        frame_acciones.pack(pady=20)

        self.btn_guardar = ctk.CTkButton(frame_acciones, text="Guardar Rutas", fg_color="green")
        self.btn_guardar.pack(side="left", padx=10)

        self.btn_borrar = ctk.CTkButton(frame_acciones, text="Borrar Configuración", fg_color="#b03a2e", hover_color="#8b2a20")
        self.btn_borrar.pack(side="left", padx=10)

    def _seleccionar_carpeta(self):
        carpeta = filedialog.askdirectory(title="Seleccionar carpeta de descarga")
        if carpeta:
            self.entrada_descarga.delete(0, "end")
            self.entrada_descarga.insert(0, carpeta)

    def _seleccionar_archivo(self):
        filtros = [("Ejecutables", "*.exe"), ("Todos", "*.*")] if sys.platform == "win32" else [("Todos los archivos", "*.*")]
        archivo = filedialog.askopenfilename(title="Seleccionar Picard", filetypes=filtros)
        if archivo:
            self.entrada_picard.delete(0, "end")
            self.entrada_picard.insert(0, archivo)

    def _seleccionar_carpeta_config(self):
        carpeta = filedialog.askdirectory(title="Seleccionar carpeta de configuración")
        if carpeta:
            self.entrada_config.delete(0, "end")
            self.entrada_config.insert(0, carpeta)

    def vincular_guardado(self, callback): self.btn_guardar.configure(command=callback)

    def vincular_borrado(self, callback): self.btn_borrar.configure(command=callback)

    def obtener_rutas(self) -> dict:
        return {
            "ruta_descarga": self.entrada_descarga.get(),
            "ruta_picard": self.entrada_picard.get(),
            "ruta_config": self.entrada_config.get(),
        }

    def cargar_rutas(self, ruta_descarga: str, ruta_picard: str, ruta_config: str):
        self.entrada_descarga.delete(0, "end")
        self.entrada_descarga.insert(0, ruta_descarga)
        self.entrada_picard.delete(0, "end")
        self.entrada_picard.insert(0, ruta_picard)
        self.entrada_config.delete(0, "end")
        self.entrada_config.insert(0, ruta_config)
