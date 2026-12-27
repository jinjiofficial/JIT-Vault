# JIT VAULT 1.1.2

**JIT STUDIO · Windows x64 · C# / .NET 10 LTS / WinUI 3**

[공식 사이트 / Website](https://jinjiofficial.github.io/JIT-Vault/) · [Windows x64 단일 실행 파일 / Download](https://github.com/jinjiofficial/JIT-Vault/releases/download/v1.1.2/JIT-VAULT.exe) · [SHA-256](https://github.com/jinjiofficial/JIT-Vault/releases/download/v1.1.2/SHA256SUMS.txt) · [All releases](https://github.com/jinjiofficial/JIT-Vault/releases)

![한국어 다크 모드. 예시 계정만 표시한 보관함](docs/accounts.png)

## 한국어

**v1.1.2**는 항목이 들어 있는 기존 보관함을 열 때의 화면 전환을 수정합니다. 별도 파일 변환이 필요 없습니다. 원본을 보관하고 복사본으로 먼저 확인하세요. 문제가 계속되면 비밀번호나 보관함을 공유하지 말고 화면에 표시되는 오류 코드만 알려 주세요.

JIT VAULT는 계정 가입, 외부 서버, 클라우드 동기화 없이 로컬 파일로 사용하는 비밀번호 관리자입니다. .NET과 Windows App SDK를 포함한 단일 실행 파일입니다. 처음 실행할 때 런타임 파일이 사용자별 폴더에 풀립니다. Python이나 추가 런타임 설치는 필요 없습니다.

1. 릴리스의 `JIT-VAULT.exe`와 `SHA256SUMS.txt`를 받으세요. PowerShell에서 `Get-FileHash .\JIT-VAULT.exe -Algorithm SHA256` 결과를 비교하세요. **이 빌드는 코드 서명이 없습니다.** 체크섬은 게시자 신원을 증명하지 않습니다.
2. **새 보관함 만들기**에서 로컬 폴더와 새 파일 이름을 지정하고 길고 고유한 마스터 비밀번호를 두 번 입력하세요. 최소 4자이며, 추측하기 쉬운 짧은 암호보다 12자 이상의 긴 암호를 권장합니다. 잊어버리면 복구할 수 없습니다.
3. v1.0.0과 v1.1.0 사용자는 먼저 원본을 복사해 두고 **보관함 열기**로 복사본을 여세요. 공식 기본 설정의 `JIT-VAULT-1` 파일에 별도 변환은 필요 없습니다. 잠금 해제와 잠금도 암호화된 활동 기록을 갱신하므로 쓰기 권한이 필요합니다.
4. **항목 추가**에서 서비스명, 사용자 이름과 비밀번호를 저장하세요. 계정 검색, 수정, 삭제, 비밀번호 생성과 복사가 가능합니다. **Ctrl+L**로 잠그거나 5분간 입력이 없으면 자동으로 잠깁니다.
5. **백업**은 기존 파일을 덮어쓰지 않습니다. 신뢰할 수 있는 별도 저장 장치에 새 이름으로 저장하세요. 복원 시험은 백업의 복사본을 열어 진행하세요.

### 마스터 비밀번호 없이 사용하기

**새 보관함 만들기 → 마스터 비밀번호 없이 사용**을 선택하면 Windows 계정으로 암호화 키를 보호합니다. 해당 보관함을 열 때는 **Windows 계정으로 열기**를 누르세요. 로그인된 계정을 사용하는 사람과 같은 계정 권한의 프로그램도 접근할 수 있습니다. 5분 자동 잠금은 세션 키를 지우지만 Windows 재인증을 요구하지 않습니다.

**기존 보관함**은 먼저 정상적으로 잠금을 해제하고 **설정 → 보호 방식을 선택해 복사본 만들기**에서 새 파일을 만드세요. 원본은 계속 열려 있으며 두 파일은 따로 관리됩니다. 새 복사본을 사용하려면 잠근 뒤 복사본을 여세요.

**다른 PC로 옮기거나 Windows를 재설치하기 전**에는 위 메뉴에서 체크를 해제하고 마스터 비밀번호를 설정한 복사본을 만든 뒤 열리는지 확인하세요. Windows 계정 방식의 일반 백업은 원래 사용자 프로필을 잃으면 복구하지 못할 수 있습니다. 비밀번호 없는 형식은 v1.1.1 이상에서 지원합니다.

암호화된 파일은 최대 16 MiB입니다. 공식 버전과 다른 KDF 설정, 확장 필드가 있는 자체 제작 파일은 거부될 수 있습니다. 클립보드 삭제는 최선의 노력으로 수행되며 외부 클립보드 프로그램의 복사본까지 지울 수 없습니다. 독립 보안 감사를 받지 않았습니다. [위협 모델과 한계](THREAT_MODEL.md) 및 [기능 비교와 검증 범위](docs/VERIFICATION.md)를 먼저 확인하세요.

## English

**v1.1.2** changes how populated vaults open. No file conversion is needed. Try a copy first. If the problem persists, share the displayed error code only, never your vault or password.

A local password manager for Windows x64. No account, sync service, telemetry client or remote key store. The self-contained EXE bundles .NET and the Windows App SDK. Dependencies are extracted at launch. The executable is unsigned. Check the release checksum before use. A matching hash does not authenticate the publisher.

Choose **Create a vault** with an unused local filename and a unique master passphrase of at least 4 characters. Short passwords are easy to guess. Prefer 12 or more characters. Lost master passwords cannot be recovered. To open a v1.0.0 vault, first make an encrypted copy and select **Open vault**. Opening a vault writes an encrypted activity event. Keep an untouched backup. Use **Backup** to make an opaque copy under a new name. Test restoration by opening a copy of that backup.

**Use Windows without a master password** is an opt-in choice for a new vault. It protects the random AES key using Windows DPAPI for the current user. Anyone using that signed-in account can reopen the vault. It is not limited to a particular executable. Auto-lock clears the session without requiring fresh Windows authentication.

To change protection, unlock the original and choose **Settings → New copy with different protection**. Open the new copy separately. The original remains unchanged and the two files do not sync. Before moving PCs or reinstalling Windows, create and test a password-protected copy. Ordinary backups retain their existing protection and may be unusable if the original Windows profile is lost. Earlier versions cannot open Windows-protected vaults.

Search by service or username. Add, edit and remove logins, generate passwords, or copy a password when needed. **Ctrl+L** locks immediately. Inactivity locks the vault after five minutes. Clipboard clearing after 30 seconds is best effort. The app has **not** been independently audited.

![Light theme with synthetic accounts](docs/light.png)

## Build and verify

Use Windows x64 with the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). The release build used SDK 10.0.405. Package restore needs NuGet access. Runtime use is local. The declared Windows baseline is build 19041. Test on the intended Windows version before deployment.

```powershell
dotnet restore --locked-mode
dotnet build -c Release --no-restore
dotnet run --project tests/Check -c Release
dotnet run --project src/Windows
dotnet publish src/Windows -c Release -p:RestoreLockedMode=true -o dist
```

Distribute `dist/JIT-VAULT.exe` with a freshly generated SHA-256 checksum. Debug symbols are optional for development. See [verification](docs/VERIFICATION.md) for Python interoperability and view checks.

- `src/Core` targets plain .NET 10. It owns the format, cryptography, file commits, generation and session lifecycle.
- `src/Windows` owns WinUI, native pickers, clipboard, timers and language/theme preferences.
- `legacy` preserves the Python implementation as a compatibility reference. It is excluded from the executable.
- macOS and Linux would require new UI and OS integrations plus filesystem and security testing. No builds for those platforms are provided.

[Threat model](THREAT_MODEL.md) · [Changes](CHANGELOG.md) · [MIT license](LICENSE) · [Third-party notices](THIRD-PARTY-NOTICES.txt)

Created by jinji_official with Codex.
