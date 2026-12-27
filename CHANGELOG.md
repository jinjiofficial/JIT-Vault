# Changelog

## [1.1.0](https://github.com/jinjiofficial/JIT-Vault/releases/tag/v1.1.0) — 2026-12-27

### Added

- C# core for .NET 10 and a native WinUI 3 desktop application. Single-file, self-contained Windows x64 deployment.
- Original Cyan visual system, Korean and English, light and dark themes, split account/detail view, settings, encrypted activity viewer and a 12–64 character password generator.
- Cross-language compatibility checks, stale-writer and failure tests, and an opt-in Debug view check.

### Changed

- Retained the official JIT-VAULT-1 format, Argon2id profile, AES-256-GCM, five-minute lock, 30-second clipboard timeout, 100-event limit and opaque backups.
- New vaults require a 12-character minimum in the UI. Existing nonempty passphrases still work. Derive once per unlock and clear the session key on lock.
- Validate the official KDF profile before derivation. Limit files to 16 MiB and reject unsupported fields to avoid silent loss on rewrite.
- Create and backup require unused paths. Stage writes beside the destination, flush, check the previous file and replace. Keep in-memory state unchanged on failed commits.
- Request exclusion from Windows clipboard history and roaming. Check the clipboard sequence before clearing.
- The original Python package, tests and build metadata now live under `legacy/` with their contents unchanged. The project license is unchanged.

### Known limitations

Unsigned Windows build. No independent security audit. Windows only. See [verification](docs/VERIFICATION.md) and [threat model](THREAT_MODEL.md).

## [1.0.0](https://github.com/jinjiofficial/JIT-Vault/releases/tag/v1.0.0) — 2026-12-02

First public Python release with local encrypted vaults, master password authentication, password generation, Windows x64 executable and SHA-256 checksum.
