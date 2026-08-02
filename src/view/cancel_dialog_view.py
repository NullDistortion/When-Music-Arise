import customtkinter as ctk

from src.utils.icon_helper import aplicar_icono


class CancelDialogView(ctk.CTkToplevel):
    def __init__(self, master, on_confirmar, on_cancelar):
        super().__init__(master)
        self.title("⚠ Confirmar Cancelación")
        self.geometry("380x150")
        self.grab_set()
        self.protocol("WM_DELETE_WINDOW", on_cancelar)
        aplicar_icono(self)

        lbl_pregunta = ctk.CTkLabel(
            self,
            text="¿Estás seguro de que deseas cancelar la descarga?\nSe borrarán los archivos incompletos.",
            font=("Arial", 12, "bold")
        )
        lbl_pregunta.pack(pady=(20, 15))

        frame_botones = ctk.CTkFrame(self, fg_color="transparent")
        frame_botones.pack()

        btn_si = ctk.CTkButton(frame_botones, text="Sí, Cancelar", fg_color="red", width=120, command=on_confirmar)
        btn_si.pack(side="left", padx=10)

        btn_no = ctk.CTkButton(frame_botones, text="No, Continuar", width=120, command=on_cancelar)
        btn_no.pack(side="left", padx=10)
