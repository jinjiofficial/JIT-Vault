
<p align="center">
  <a href="https://github.com/jinjiofficial/JIT-Vault/releases/download/v1.0.0/JIT-VAULT.exe">
    <img src="https://img.shields.io/badge/DOWNLOAD-WINDOWS%20x64-435BD8?style=for-the-badge&logo=windows&logoColor=white" alt="Download JIT VAULT/JIT VAULT 다운로드하기">
  </a>
</p>

<p align="center">
  <a href="https://github.com/jinjiofficial/JIT-Vault/releases">
    View all releases/모든 릴리즈 보기
  </a>
</p>


# JIT VAULT

## 한국어 안내

JIT VAULT는 서버나 클라우드 계정 없이 기기 안에서만 동작하는 Python 데스크톱 비밀번호 관리자입니다. AEGIS 보안 모델(Identity, Integrity, Guard, Monitor, Vault)을 적용하며, 보관함은 Argon2id와 AES-256-GCM으로 암호화됩니다. 마스터 비밀번호와 저장 비밀번호는 파일에 평문으로 저장하지 않습니다.

기본 화면 언어는 영어이며, 오른쪽 위의 **English / 한국어** 전환 버튼으로 한국어 인터페이스를 사용할 수 있습니다. 새 보관함을 만들고, 긴 고유 마스터 비밀번호를 사용하세요. 백업은 암호화된 `.jvault` 파일 복사본만 만들며 마스터 비밀번호를 잊으면 복구할 수 없습니다.

이 프로젝트는 독립적인 보안 감사를 아직 받지 않았습니다. 악성코드, 운영체제 클립보드 기록, 잠금 해제된 기기, 약한 마스터 비밀번호를 완전히 막을 수는 없습니다. 중요한 계정의 유일한 방어 수단으로 사용하기 전에는 반드시 별도 보안 검토를 받으세요.

### 실행

```powershell
python -m pip install -e .[test]
python -m jit_vault.app
```

VS Code의 실행 버튼으로 `src\jit_vault\app.py`를 직접 열어 실행해도 됩니다.

---

JIT VAULT is a native Python/Tkinter password manager designed for local-only use. It implements the AEGIS model:

| AEGIS area | Implementation |
| --- | --- |
| Identity | Master-password-derived key; the master password is never saved. |
| Integrity | AES-256-GCM authenticated encryption rejects modified ciphertext. |
| Guard | Auto-lock after five minutes; clipboard clearing after 30 seconds. |
| Monitor | Encrypted, privacy-aware audit events with timestamps and action type only. |
| Vault | Encrypted `.jvault` file; no account, server, or cloud sync. |

## Security design

* Uses vetted libraries: `argon2-cffi` for Argon2id and `cryptography` for AES-GCM.
* Derives a 256-bit encryption key with Argon2id (64 MiB memory, 3 iterations, 2 lanes); each vault has a unique 16-byte salt.
* Uses a fresh 96-bit AES-GCM nonce per save and atomic replacement to reduce partial-write risk.
* The master password, entry passwords, and audit content are decrypted only while the app is unlocked. Passwords are never written to logs.
* A backup is an opaque encrypted copy. It does not create a recovery password, escrow key, or plaintext export.

## Important limitations

This is a project starter, not a security certification. It has **not** received an independent security review. A compromised device, malware with access to your logged-in session, OS clipboard history, memory inspection, weak master passwords, or insecure backups can still expose secrets. Clipboard clearing is best effort because operating systems or clipboard managers may retain history. If the master password is lost, the vault is intentionally unrecoverable.

## Install and run

Requires Python 3.10+ and a supported Tk installation.

```powershell
python -m venv .venv
.\.venv\Scripts\Activate.ps1
python -m pip install --upgrade pip
python -m pip install -e .[test]
jit-vault
```

You can also run it from VS Code with either of these commands:

```powershell
# Preferred package-aware form
python -m jit_vault.app

# The editor's “Run Python File” button is also supported
python .\src\jit_vault\app.py
```

If the optional test extra is unavailable, use:

```powershell
python -m pip install -r requirements.txt pytest
python -m pytest
```

## Use

1. Create a new `.jvault` file and choose a long, unique master password.
2. Add entries or generate strong passwords.
3. Copy a password only when needed; JIT VAULT requests clipboard clearing after 30 seconds.
4. Use **Backup encrypted vault** to create an encrypted copy on a separate trusted storage device.
5. Restore by opening that backup with the same master password.

Never put the master password in a text file or next to the backup. Before relying on it, test restoring a backup on a separate machine or directory.

## Packaging

For a Windows executable, build in a clean environment and sign the produced installer/binary through your organization’s release process:

```powershell
python -m pip install pyinstaller
pyinstaller --noconfirm --windowed --name JIT-VAULT --collect-all argon2 jit_vault/app.py
```

Publish checksums (and ideally signed release artifacts) with every release. Do not claim the application is audited or use it for high-value accounts before an independent review.


made by jinji_official with my codex
