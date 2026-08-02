import customtkinter as ctk

from src.utils.icon_helper import aplicar_icono


class ErrorReportView(ctk.CTkToplevel):
    def __init__(self, master, errores: list):
        super().__init__(master)
        self.title("Reporte de Elementos Omitidos")
        self.geometry("550x350")
        self.grab_set()
        aplicar_icono(self)

        lbl_titulo = ctk.CTkLabel(
            self, text="⚠ Se omitieron algunos elementos:",
            font=("Arial", 16, "bold"), text_color="#d68910"
        )
        lbl_titulo.pack(pady=(15, 5))

        caja_texto = ctk.CTkTextbox(self, width=500, height=200, font=("Arial", 12))
        caja_texto.pack(pady=10)

        texto_final = ""
        for i, error_txt in enumerate(errores, start=1):
            texto_final += f"{i}) {error_txt}\n\n"

        caja_texto.insert("0.0", texto_final)
        caja_texto.configure(state="disabled")

        btn_aceptar = ctk.CTkButton(self, text="Entendido", command=self.destroy)
        btn_aceptar.pack(pady=10)
