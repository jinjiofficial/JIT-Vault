from __future__ import annotations

import sys
import tkinter as tk
from pathlib import Path
from tkinter import filedialog, messagebox

import customtkinter as ctk

if __package__ in (None, ""):
    sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
    from jit_vault.core import Vault, VaultError, backup_vault, generate_password, load_vault, save_vault
else:
    from .core import Vault, VaultError, backup_vault, generate_password, load_vault, save_vault

TEXT = {
    "en": {"subtitle": "Private. Local. Encrypted.", "create": "Create vault", "open": "Open vault", "title": "Passwords", "add": "+ Add entry", "edit": "Edit", "delete": "Delete", "copy": "Copy password", "generate": "Generate", "backup": "Backup", "lock": "Lock vault", "search": "Search entries…", "empty": "Your vault is empty", "empty_hint": "Add your first saved account to get started.", "site": "Site or service", "username": "Username / email", "password": "Password", "new_entry": "New entry", "edit_entry": "Edit entry", "master": "Master password", "confirm": "Confirm master password", "differ": "The two master passwords did not match.", "unlock": "Cannot unlock", "delete_title": "Delete entry?", "delete_detail": "This cannot be undone except from a backup.", "generated": "Password generated", "generated_detail": "A 20-character password was copied. Clipboard clears in 30 seconds.", "backup_done": "Backup complete", "backup_detail": "Encrypted vault backup created.", "backup_failed": "Backup failed", "cancel": "Cancel", "save": "Save", "vault_file": "JIT VAULT files", "backup_file": "Encrypted JIT VAULT backup", "status": "Auto-locks after 5 minutes of inactivity"},
    "ko": {"subtitle": "개인용 · 로컬 저장 · 암호화", "create": "새 보관함 만들기", "open": "기존 보관함 열기", "title": "저장된 비밀번호", "add": "+ 항목 추가", "edit": "수정", "delete": "삭제", "copy": "비밀번호 복사", "generate": "생성", "backup": "백업", "lock": "보관함 잠그기", "search": "항목 검색…", "empty": "보관함이 비어 있습니다", "empty_hint": "첫 계정 정보를 추가하여 시작하세요.", "site": "사이트 또는 서비스", "username": "사용자 이름 / 이메일", "password": "비밀번호", "new_entry": "새 항목", "edit_entry": "항목 수정", "master": "마스터 비밀번호", "confirm": "마스터 비밀번호 확인", "differ": "두 마스터 비밀번호가 일치하지 않습니다.", "unlock": "보관함을 열 수 없습니다", "delete_title": "항목을 삭제할까요?", "delete_detail": "백업을 제외하면 되돌릴 수 없습니다.", "generated": "비밀번호 생성됨", "generated_detail": "20자 비밀번호를 복사했습니다. 클립보드는 30초 뒤 비워집니다.", "backup_done": "백업 완료", "backup_detail": "암호화된 보관함 백업을 만들었습니다.", "backup_failed": "백업 실패", "cancel": "취소", "save": "저장", "vault_file": "JIT VAULT 파일", "backup_file": "암호화된 JIT VAULT 백업", "status": "5분 동안 사용하지 않으면 자동으로 잠깁니다"},
}


class FormDialog(ctk.CTkToplevel):
    def __init__(self, parent, title, fields, save, cancel):
        super().__init__(parent); self.result = None; self.title(title); self.resizable(False, False); self.transient(parent); self.grab_set()
        box = ctk.CTkFrame(self, corner_radius=16); box.pack(padx=20, pady=20, fill="both", expand=True)
        ctk.CTkLabel(box, text=title, font=ctk.CTkFont(size=20, weight="bold")).pack(anchor="w", padx=20, pady=(18, 12))
        self.inputs = {}
        for key, label, initial, secret in fields:
            ctk.CTkLabel(box, text=label).pack(anchor="w", padx=20, pady=(6, 2)); entry = ctk.CTkEntry(box, width=370, show="•" if secret else "")
            entry.insert(0, initial); entry.pack(padx=20, pady=(0, 4)); self.inputs[key] = entry
        actions = ctk.CTkFrame(box, fg_color="transparent"); actions.pack(fill="x", padx=20, pady=(16, 18))
        ctk.CTkButton(actions, text=cancel, command=self.destroy, fg_color="transparent", border_width=1).pack(side="right", padx=(8, 0))
        ctk.CTkButton(actions, text=save, command=self.submit).pack(side="right")
        next(iter(self.inputs.values())).focus_set(); self.bind("<Return>", lambda _event: self.submit())
    def submit(self): self.result = {key: entry.get() for key, entry in self.inputs.items()}; self.destroy()


class VaultApp(ctk.CTk):
    AUTOLOCK_MS = 5 * 60 * 1000
    def __init__(self):
        super().__init__(); ctk.set_appearance_mode("dark"); ctk.set_default_color_theme("blue")
        self.title("JIT VAULT — AEGIS"); self.geometry("940x620"); self.minsize(780, 520); self.language = "en"
        self.vault = self.path = self.password = self.salt = self.settings = None; self.lock_timer = None; self.selected_index = None
        self.protocol("WM_DELETE_WINDOW", self.lock_and_exit); self.bind_all("<Key>", self.reset_timer); self.bind_all("<Button>", self.reset_timer); self.show_welcome()
    def t(self, key): return TEXT[self.language][key]
    def clear(self):
        for child in self.winfo_children(): child.destroy()
    def language_switch(self, value): self.language = "ko" if value == "한국어" else "en"; self.show_vault() if self.vault else self.show_welcome()
    def language_picker(self, parent):
        control = ctk.CTkSegmentedButton(parent, values=["English", "한국어"], command=self.language_switch, width=170); control.set("한국어" if self.language == "ko" else "English"); control.pack(side="right", padx=20, pady=15)
    def header(self):
        header = ctk.CTkFrame(self, height=64, corner_radius=0); header.pack(fill="x")
        ctk.CTkLabel(header, text="◆  JIT VAULT", font=ctk.CTkFont(size=20, weight="bold")).pack(side="left", padx=24, pady=18); self.language_picker(header); return header
    def show_welcome(self):
        self.clear(); self.header(); center = ctk.CTkFrame(self, corner_radius=18, width=480, height=360); center.pack(expand=True, padx=30, pady=40); center.pack_propagate(False)
        ctk.CTkLabel(center, text="◆", text_color="#4f8cff", font=ctk.CTkFont(size=52)).pack(pady=(44, 0)); ctk.CTkLabel(center, text="JIT VAULT", font=ctk.CTkFont(size=30, weight="bold")).pack(pady=(4, 0)); ctk.CTkLabel(center, text=self.t("subtitle"), text_color="gray70", font=ctk.CTkFont(size=15)).pack(pady=(4, 26))
        ctk.CTkButton(center, text=self.t("create"), command=self.create, width=300, height=42).pack(pady=6); ctk.CTkButton(center, text=self.t("open"), command=self.open, width=300, height=42, fg_color="transparent", border_width=1).pack(pady=6)
    def ask_values(self, title, fields):
        dialog = FormDialog(self, title, fields, self.t("save"), self.t("cancel")); self.wait_window(dialog); return dialog.result
    def ask_master(self, confirm=False):
        fields = [("password", self.t("master"), "", True)] + ([("confirm", self.t("confirm"), "", True)] if confirm else []); values = self.ask_values(self.t("master"), fields)
        if not values: return None
        if confirm and values["password"] != values["confirm"]: messagebox.showerror(self.t("master"), self.t("differ"), parent=self); return None
        return values["password"]
    def create(self):
        path = filedialog.asksaveasfilename(parent=self, defaultextension=".jvault", filetypes=[(self.t("vault_file"), "*.jvault")]); password = self.ask_master(True) if path else None
        if not path or not password: return
        self.path, self.password, self.vault = Path(path), password, Vault(); self.vault.event("vault_created"); save_vault(self.path, password, self.vault); self.vault, self.salt, self.settings = load_vault(self.path, password); self.show_vault()
    def open(self):
        path = filedialog.askopenfilename(parent=self, filetypes=[(self.t("vault_file"), "*.jvault")]); password = self.ask_master() if path else None
        if not path or password is None: return
        try:
            self.vault, self.salt, self.settings = load_vault(Path(path), password); self.path, self.password = Path(path), password; self.vault.event("vault_unlocked"); self.persist(); self.show_vault()
        except VaultError as exc: messagebox.showerror(self.t("unlock"), str(exc), parent=self)
    def show_vault(self):
        self.clear(); self.reset_timer(); self.selected_index = None; header = self.header(); ctk.CTkButton(header, text=self.t("lock"), width=105, command=self.lock, fg_color="transparent", border_width=1).pack(side="right", padx=(0, 18), pady=14)
        content = ctk.CTkFrame(self, fg_color="transparent"); content.pack(fill="both", expand=True, padx=24, pady=20); top = ctk.CTkFrame(content, fg_color="transparent"); top.pack(fill="x", pady=(0, 12)); ctk.CTkLabel(top, text=self.t("title"), font=ctk.CTkFont(size=26, weight="bold")).pack(side="left"); ctk.CTkButton(top, text=self.t("add"), command=self.add, width=115).pack(side="right")
        self.search = ctk.CTkEntry(content, placeholder_text=self.t("search"), height=38); self.search.pack(fill="x", pady=(0, 12)); self.search.bind("<KeyRelease>", lambda _event: self.refresh()); self.list_frame = ctk.CTkScrollableFrame(content, corner_radius=12); self.list_frame.pack(fill="both", expand=True)
        actions = ctk.CTkFrame(content, fg_color="transparent"); actions.pack(fill="x", pady=(12, 0))
        for label, command in [(self.t("edit"), self.edit), (self.t("delete"), self.delete), (self.t("copy"), self.copy), (self.t("generate"), self.generate), (self.t("backup"), self.backup)]: ctk.CTkButton(actions, text=label, command=command, width=105, fg_color="transparent", border_width=1).pack(side="left", padx=(0, 8))
        ctk.CTkLabel(self, text=self.t("status"), text_color="gray55", font=ctk.CTkFont(size=12)).pack(pady=(0, 12)); self.refresh()
    def refresh(self):
        query = self.search.get().strip().lower()
        for child in self.list_frame.winfo_children(): child.destroy()
        visible = [(i, e) for i, e in enumerate(self.vault.entries) if query in e.get("site", "").lower() or query in e.get("username", "").lower()]
        if not visible: ctk.CTkLabel(self.list_frame, text=self.t("empty"), font=ctk.CTkFont(size=18, weight="bold")).pack(pady=(80, 4)); ctk.CTkLabel(self.list_frame, text=self.t("empty_hint"), text_color="gray60").pack()
        for index, entry in visible: ctk.CTkButton(self.list_frame, text=f"{entry.get('site', '')}     {entry.get('username', '')}", anchor="w", height=52, fg_color="#315a9c" if index == self.selected_index else ("#303030", "#292929"), command=lambda value=index: self.select(value)).pack(fill="x", padx=5, pady=4)
    def select(self, index): self.selected_index = index; self.refresh()
    def selected(self): return (self.selected_index, self.vault.entries[self.selected_index]) if self.selected_index is not None else (None, None)
    def add(self):
        values = self.ask_values(self.t("new_entry"), [("site", self.t("site"), "", False), ("username", self.t("username"), "", False), ("password", self.t("password"), "", True)])
        if values and values["site"] and values["password"]: self.vault.entries.append(values); self.vault.event("entry_added"); self.persist(); self.refresh()
    def edit(self):
        index, entry = self.selected()
        if entry is None: return
        values = self.ask_values(self.t("edit_entry"), [("site", self.t("site"), entry["site"], False), ("username", self.t("username"), entry["username"], False), ("password", self.t("password"), entry["password"], True)])
        if values and values["site"] and values["password"]: self.vault.entries[index] = values; self.vault.event("entry_edited"); self.persist(); self.refresh()
    def delete(self):
        index, entry = self.selected()
        if entry is not None and messagebox.askyesno(self.t("delete_title"), self.t("delete_detail"), parent=self): del self.vault.entries[index]; self.selected_index = None; self.vault.event("entry_deleted"); self.persist(); self.refresh()
    def copy(self):
        _, entry = self.selected()
        if entry is None: return
        self.clipboard_clear(); self.clipboard_append(entry["password"]); self.update(); self.after(30_000, self.clear_clipboard); self.vault.event("password_copied"); self.persist()
    def clear_clipboard(self):
        try: self.clipboard_clear()
        except tk.TclError: pass
    def generate(self): self.clipboard_clear(); self.clipboard_append(generate_password()); self.update(); self.after(30_000, self.clear_clipboard); messagebox.showinfo(self.t("generated"), self.t("generated_detail"), parent=self)
    def backup(self):
        target = filedialog.asksaveasfilename(parent=self, defaultextension=".jvault", filetypes=[(self.t("backup_file"), "*.jvault")])
        if target:
            try: backup_vault(self.path, Path(target)); messagebox.showinfo(self.t("backup_done"), self.t("backup_detail"), parent=self)
            except VaultError as exc: messagebox.showerror(self.t("backup_failed"), str(exc), parent=self)
    def persist(self): save_vault(self.path, self.password, self.vault, salt=self.salt, settings=self.settings)
    def reset_timer(self, _event=None):
        if self.vault:
            if self.lock_timer: self.after_cancel(self.lock_timer)
            self.lock_timer = self.after(self.AUTOLOCK_MS, self.lock)
    def lock(self):
        if self.vault: self.vault.event("vault_locked"); self.persist()
        self.clear_clipboard(); self.vault = self.path = self.password = self.salt = self.settings = None
        if self.lock_timer: self.after_cancel(self.lock_timer); self.lock_timer = None
        self.show_welcome()
    def lock_and_exit(self): self.lock(); self.destroy()

def main(): VaultApp().mainloop()
if __name__ == "__main__": main()
