# JIT VAULT 1.1.1 threat model

## 보호 범위

기기의 운영체제와 사용자 계정을 신뢰할 수 있고 비밀번호 방식에서는 강한 암호를 사용한다는 전제에서, 복사된 파일의 기밀성과 변조 탐지를 목표로 합니다. 파일 삭제, 예전 파일로의 교체, 약한 비밀번호, 악성코드, 잠금 해제 중의 화면·메모리 노출을 막을 수 없습니다. 마스터 비밀번호 복구 기능이 없으며 독립 보안 감사를 받지 않았습니다. 원본과 별도의 암호화 백업을 보관하세요.

## Assets and trust boundary

Protect login details, master password, session key, activity metadata and integrity of the encrypted file. Assume a trusted Windows session, filesystem, dependencies and application binary. Treat vaults and backups as potentially copied or modified. The app supplies no server, cloud integration, analytics, password recovery, key escrow or plaintext export. Windows, storage providers and user-selected sync folders operate outside this boundary. Use a private local directory.

Windows 계정 보호를 선택하면 로그인된 해당 계정의 사람이나 프로그램이 별도의 비밀번호 없이 보관함을 열 수 있습니다. 4자 비밀번호는 추측하기 쉬우므로 길고 고유한 암호를 권장합니다.

## Windows account protection in 1.1.1

- **Explicit opt-in.** A new `JIT-VAULT-WINDOWS-1` envelope contains format, wrapped_key, nonce and ciphertext. The last three fields are Base64. Generate a random 32-byte data key per vault using the OS CSPRNG. Protect it with .NET ProtectedData using [Windows DPAPI CurrentUser](https://learn.microsoft.com/en-us/windows/win32/api/dpapi/nf-dpapi-cryptprotectdata). No blank password or shared hard-coded key is used. The fixed optional entropy label is public format context, not a secret.
- **File integrity.** Encrypt the same entries and audit JSON with AES-256-GCM, a fresh 12-byte nonce, 16-byte appended tag and separate AAD `JIT VAULT Windows DPAPI CurrentUser v1`. Refuse invalid wrapped keys, unexpected key lengths, authentication failures and mismatched formats. No automatic fallback or conversion on open.
- **Boundary.** DPAPI is tied to the Windows user context, not to JIT VAULT alone. Same-user processes may access the key. Lock clears app state, but reopening locally does not require reauthentication. This mode is unsuitable for shared sign-ins.
- **Recovery.** Losing the Windows profile or moving to another computer may make even a valid encrypted backup unreadable. Use an unlocked session to create a new password-protected copy before migration. Creating a copy verifies the source and writes a new file with independent key material. Normal backup remains byte-for-byte.
- **Compatibility.** Password vaults retain the following original format, including v1.0.0 and v1.1.0. The four-character minimum is a user-requested convenience trade-off for new password vaults. It does not change Argon2id costs. Very short passwords offer little resistance to offline guessing.

## JIT-VAULT-1 compatibility

The outer UTF-8 JSON contains `format`, `kdf`, `salt`, `nonce` and `ciphertext`. The last three fields use standard Base64. File name, size, modification times and the outer header are visible.

| AEGIS area | Implementation and rationale | Residual risk |
| --- | --- | --- |
| Identity | UTF-8 password without normalization. Bouncy Castle Argon2id v1.3, 16 random salt bytes per vault, time_cost 3, memory_cost 65536 KiB, parallelism 2, hash_len 32. New password vaults require at least 4 Unicode scalar values. Prefer 12 or more. Legacy nonempty passwords remain valid. | Attackers with a file can make offline guesses. Length alone does not ensure strength. |
| Integrity | .NET AesGcm with a 256-bit key, fresh random 12-byte nonce per save, fixed AAD `JIT VAULT encrypted vault v1`. The 16-byte authentication tag follows ciphertext. Decryption precedes parsing of the inner JSON. | Authentication detects changed encrypted content. It cannot detect deletion or rollback to a valid older file. JSON whitespace is not authenticated. |
| Guard | Derive once per session to avoid retaining the master password. Clear the password byte buffer, owned plaintext serialization buffers and pinned key using CryptographicOperations.ZeroMemory. Drop entry references on lock. Lock after five minutes without input or Ctrl+L. | UI strings, .NET copies, OS paging, crash dumps and library internals cannot be reliably erased. UI-thread stalls can delay timers. Unsubmitted edits are discarded on lock. |
| Monitor | Inner JSON stores `entries` with site, username and password, plus `audit` with at and action. Only the last 100 events are retained. No entry detail, path or password is added to events. | An unlocked session exposes usage patterns. This log can be rolled back with the file and is not proof of identity. Lock still drops the key if its audit write fails. |
| Vault | Same-directory temporary encrypted file, disk flush, then replace. A create-only sidecar lease coordinates v1.1.x writers. A SHA-256 comparison against the opened file checks for external edits before replace and backup. New vaults and backups never overwrite existing files. | Failure can leave encrypted temporary files or a stale lease. Uncooperative writers can race the check. Hardware faults, remote filesystems and sync conflicts can defeat durability. Keep separate tested backups. |

## Additional controls and limits

- Validate the exact official profile before Argon2 allocation. Bound input and output to 16 MiB, check lengths and reject duplicate or unrecognized fields instead of discarding unsupported data. This limits resource use and prevents accidental format conversion. Custom Python settings and nonstandard variants may be rejected. Do not edit headers to force compatibility.
- An incorrect password and authentication failure produce the same message. File access and write conflicts have separate messages. Opening, locking and copying a stored password attempt encrypted audit writes. Read-only media must be copied to writable storage first.
- Windows clipboard history and roaming are explicitly opted out for app copy operations. After 30 seconds, on lock or normal exit, the app attempts to clear only an unchanged clipboard sequence. Other clients can read or retain data and a race between the check and clearing remains possible.
- Only language and theme are stored in the app preference file under LocalAppData. Native file dialogs and the OS may maintain recent-file information. No application-managed list of vault paths is persisted.
- Dependency lock files and release hashes help detect changes. The EXE is unsigned. Compromised distribution channels, malicious dependencies and replacement of extracted runtime files are outside the protection of vault encryption.

## Out of scope

Compromised operating systems, keyloggers, memory inspection, screen capture, physical coercion, forensic recovery and availability against destructive actors. No independent security review has been conducted. Avoid relying on this application as the only safeguard for high-value accounts until independently reviewed.
