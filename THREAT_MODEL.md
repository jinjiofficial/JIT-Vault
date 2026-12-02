# Threat model

## Assets to protect

* Entry passwords, usernames, and service names.
* Master password (never persisted by the application).
* Vault integrity and availability.

## Trust boundary and assumptions

JIT VAULT is local-only. It assumes the user controls the device and filesystem permissions, obtains dependencies from trusted sources, and chooses a strong master password. The encrypted vault file and its backup may be copied by an attacker; they should not be modified without detection.

## Mitigations

| Threat | Mitigation | Remaining risk |
| --- | --- | --- |
| Stolen vault file / offline guessing | Per-vault salt with Argon2id memory-hard key derivation, AES-256-GCM encryption | Weak master passwords remain guessable; tune KDF parameters as hardware changes. |
| File modification | AES-GCM authentication and fixed associated data | Corruption is detected but cannot be repaired without a backup. |
| Accidental plaintext storage | No plaintext export or password logging; encrypted opaque backup only | Users can still paste secrets into other apps or take screenshots. |
| Forgotten password | No recovery or escrow mechanism by design | Vault is unrecoverable; keep tested encrypted backups. |
| Inattentive unlocked session | Five-minute inactivity lock and best-effort clipboard clearing after 30 seconds | OS clipboard history, active malware, or someone at the keyboard may still capture data. |
| Privacy loss through logs | Encrypted audit list stores only action and timestamp, never entry details | Event timing can still reveal usage patterns after unlock. |

## Explicitly out of scope

This version does not defend against a compromised operating system, keyloggers, screen capture, memory inspection, malicious dependencies, physical coercion, cloud-sync conflicts, or sophisticated forensic recovery. It has not been independently audited. Do not use it as the sole safeguard for high-value accounts until that review and a release-security process are complete.
