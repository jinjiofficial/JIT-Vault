import json
from pathlib import Path

import pytest

from jit_vault.core import UnlockError, Vault, backup_vault, generate_password, load_vault, save_vault


def test_round_trip_and_wrong_password(tmp_path: Path):
    path = tmp_path / "vault.jvault"
    vault = Vault(entries=[{"site": "example", "username": "me", "password": "not-plain-in-file"}])
    save_vault(path, "correct horse battery staple", vault)
    loaded, _, _ = load_vault(path, "correct horse battery staple")
    assert loaded.entries == vault.entries
    assert b"not-plain-in-file" not in path.read_bytes()
    with pytest.raises(UnlockError): load_vault(path, "wrong")


def test_tampering_is_rejected(tmp_path: Path):
    path = tmp_path / "vault.jvault"; save_vault(path, "passphrase", Vault())
    payload = json.loads(path.read_text()); payload["ciphertext"] = payload["ciphertext"][:-2] + "AA"; path.write_text(json.dumps(payload))
    with pytest.raises(UnlockError): load_vault(path, "passphrase")


def test_password_has_required_classes():
    password = generate_password(20)
    assert len(password) == 20
    assert any(c.islower() for c in password) and any(c.isupper() for c in password)
    assert any(c.isdigit() for c in password) and any(not c.isalnum() for c in password)


def test_backup_is_opaque_copy(tmp_path: Path):
    source, target = tmp_path / "a.jvault", tmp_path / "b.jvault"
    save_vault(source, "passphrase", Vault())
    backup_vault(source, target)
    assert source.read_bytes() == target.read_bytes()
