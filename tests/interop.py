"""Round-trip real v1.0.0 Python storage in both directions with synthetic secrets."""
import subprocess
import sys
import tempfile
from pathlib import Path

repo = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(repo / "legacy" / "src"))
from jit_vault.core import Vault, load_vault, save_vault

with tempfile.TemporaryDirectory() as folder:
    password = "테스트🌊 pass phrase!"
    old = Path(folder) / "old.jvault"
    original = Vault(entries=[dict(site="한글", username="tester", password="abc 🔒")])
    original.event("vault_created")
    save_vault(old, password, original)
    subprocess.run(["dotnet", "run", "--project", str(repo / "tests/Check"),
                    "-c", "Release", "--", folder], check=True)
    changed, _, _ = load_vault(old, password)
    assert changed.entries == original.entries + [dict(site="added", username="other", password="값")]
    assert changed.audit[-1]["action"] == "vault_locked"
    print("PASS C# update of Python vault -> Python")
    new, _, _ = load_vault(Path(folder) / "new.jvault", password)
    assert new.entries == [dict(site="수정", username="tester", password="🔒")]
    print("PASS new C# vault -> Python")
    four, _, _ = load_vault(Path(folder) / "four.jvault", "1234")
    assert four.entries[0]["site"] == "Demo"
    print("PASS four-character password -> Python")
    if sys.platform == "win32":
        converted, _, _ = load_vault(Path(folder) / "portable.jvault", "새암호🌊")
        assert converted.entries[1]["site"] == "Local"
        print("PASS Windows-protected vault re-encrypted with password -> Python")
