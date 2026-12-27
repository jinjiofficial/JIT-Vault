"""Cryptographic storage and domain logic. Secrets are never logged."""
from __future__ import annotations

import base64
import json
import os
import secrets
import string
import tempfile
from dataclasses import dataclass, field
from datetime import datetime, timezone
from pathlib import Path
from typing import Any

from argon2.low_level import Type, hash_secret_raw
from cryptography.exceptions import InvalidTag
from cryptography.hazmat.primitives.ciphers.aead import AESGCM

FORMAT = "JIT-VAULT-1"
AAD = b"JIT VAULT encrypted vault v1"
KDF = {"time_cost": 3, "memory_cost": 65536, "parallelism": 2, "hash_len": 32}


class VaultError(Exception):
    """Base error that is safe to show to a user."""


class UnlockError(VaultError):
    """Raised for an incorrect password or altered vault; never distinguishes them."""


def _b64(data: bytes) -> str:
    return base64.b64encode(data).decode("ascii")


def _unb64(value: str) -> bytes:
    return base64.b64decode(value.encode("ascii"), validate=True)


def _derive_key(password: str, salt: bytes, settings: dict[str, int]) -> bytes:
    if not password:
        raise VaultError("A master password is required.")
    return hash_secret_raw(password.encode("utf-8"), salt, settings["time_cost"],
                           settings["memory_cost"], settings["parallelism"],
                           settings["hash_len"], Type.ID)


def generate_password(length: int = 20) -> str:
    if length < 12:
        raise ValueError("Use at least 12 characters.")
    groups = (string.ascii_lowercase, string.ascii_uppercase, string.digits, "!@#$%^&*()-_=+[]{}")
    value = [secrets.choice(group) for group in groups]
    alphabet = "".join(groups)
    value.extend(secrets.choice(alphabet) for _ in range(length - len(value)))
    secrets.SystemRandom().shuffle(value)
    return "".join(value)


@dataclass
class Vault:
    entries: list[dict[str, str]] = field(default_factory=list)
    audit: list[dict[str, str]] = field(default_factory=list)

    def event(self, action: str) -> None:
        # No site, username, password, path, IP address, or clipboard content is recorded.
        self.audit.append({"at": datetime.now(timezone.utc).isoformat(), "action": action})
        self.audit = self.audit[-100:]

    def to_bytes(self) -> bytes:
        return json.dumps({"entries": self.entries, "audit": self.audit}, separators=(",", ":")).encode("utf-8")

    @classmethod
    def from_bytes(cls, data: bytes) -> "Vault":
        decoded = json.loads(data.decode("utf-8"))
        if not isinstance(decoded.get("entries"), list) or not isinstance(decoded.get("audit"), list):
            raise VaultError("Vault contents have an invalid structure.")
        return cls(entries=decoded["entries"], audit=decoded["audit"])


def save_vault(path: Path, password: str, vault: Vault, *, salt: bytes | None = None, settings: dict[str, int] | None = None) -> None:
    settings = settings or KDF
    salt = salt or os.urandom(16)
    key = _derive_key(password, salt, settings)
    nonce = os.urandom(12)
    try:
        cipher = AESGCM(key).encrypt(nonce, vault.to_bytes(), AAD)
        payload = {"format": FORMAT, "kdf": {"name": "argon2id", **settings}, "salt": _b64(salt), "nonce": _b64(nonce), "ciphertext": _b64(cipher)}
        path.parent.mkdir(parents=True, exist_ok=True)
        with tempfile.NamedTemporaryFile("w", encoding="utf-8", dir=path.parent, delete=False) as tmp:
            json.dump(payload, tmp, separators=(",", ":"))
            tmp.flush()
            os.fsync(tmp.fileno())
            temporary = Path(tmp.name)
        os.replace(temporary, path)
    finally:
        del key


def load_vault(path: Path, password: str) -> tuple[Vault, bytes, dict[str, int]]:
    try:
        payload: dict[str, Any] = json.loads(path.read_text(encoding="utf-8"))
        if payload.get("format") != FORMAT or payload.get("kdf", {}).get("name") != "argon2id":
            raise VaultError("This is not a supported JIT VAULT file.")
        settings = {key: int(payload["kdf"][key]) for key in KDF}
        salt, nonce, ciphertext = _unb64(payload["salt"]), _unb64(payload["nonce"]), _unb64(payload["ciphertext"])
        key = _derive_key(password, salt, settings)
        try:
            data = AESGCM(key).decrypt(nonce, ciphertext, AAD)
        finally:
            del key
        return Vault.from_bytes(data), salt, settings
    except (OSError, ValueError, KeyError, TypeError, json.JSONDecodeError, InvalidTag) as exc:
        raise UnlockError("Unable to unlock the vault. Check the master password or file integrity.") from exc


def backup_vault(source: Path, target: Path) -> None:
    """Copy the opaque encrypted file only; never export decrypted data."""
    if source.resolve() == target.resolve():
        raise VaultError("Choose a different location for the backup.")
    target.write_bytes(source.read_bytes())
