# 1.1.2 verification

## 기존 보관함 열기

v1.1.1에서 항목을 저장한 뒤 다시 열 때 비밀번호 입력 직후 종료되는 현상이 보고되었습니다. 테스트 PC에서 기존 버전의 동일한 종료 현상은 재현되지 않아 정확한 예외를 특정하지 못했습니다. 실제 사용자 파일이나 비밀번호는 사용하지 않았습니다.

- v1.1.1 코드로 만든 테스트 파일의 복사본을 사용했습니다. 별도 단일 EXE Release 테스트 빌드에서 항목이 들어 있는 파일을 최초 화면으로 열고, 목록 렌더링과 재잠금을 총 10회 확인했습니다.
- Debug WinUI 검사에서 20개 화면 상태를 렌더링했습니다. 비밀번호 오류와 쓰기 충돌 시 원본 유지, 중복 제출, 사용자 이름이 비어 있는 항목, 한글과 이모지, 44개 계정의 첫 페이지와 마지막 페이지, Windows 계정 방식의 재열기를 검사했습니다.
- 화면 전환 실패를 모의해 세션의 항목 참조를 정리하고 잠금 화면으로 돌아온 뒤 정상적으로 재시도할 수 있는지 검사했습니다.

## Unlock regression scope

The original exit was not reproduced on the test PC. A separate instrumented Release single-file build opened a synthetic v1.1.1 fixture with a saved account, rendered the workspace and locked it ten times. The Debug harness exercises the submit delegate directly with synthetic data, including duplicate submissions, failed opens, an injected view failure, retry and paging. These are component checks, not a manual run of the file picker on the affected machine. No real user vaults were inspected. The release excludes the test hooks.

## 1.1.1 verification

## 핫픽스 검증

- Windows x64에서 .NET 검사 60개와 Python 재열기 4개, 원본 pytest 4개를 통과했습니다. 실제 Windows DPAPI CurrentUser를 사용했습니다.
- 숫자 4자리, 유니코드 4자, 4자 미만 거부, 잘못된 비밀번호, Windows 계정 보호 보관함 생성과 재열기, 키·논스·인증 태그 변경 거부, 동일 계정 백업 복원, 서로 다른 보호 방식으로 복사 및 원본 보존을 확인했습니다.
- Debug WinUI 검사에서 16개 화면을 렌더링했습니다. 제목 표시줄 색상, 체크박스 전환 시 입력값 지우기, 비밀번호 재확인, 두 방식의 자동 잠금을 확인했습니다. 시간 경과는 모의 처리했습니다.
- 실제 다른 Windows 계정과 다른 PC, 운영체제 재설치 후 복원, 파일 선택 대화상자의 수동 전체 사용 흐름은 검증하지 않았습니다. Windows 계정 방식으로 만든 일반 백업은 다른 PC에서 열리지 않을 수 있습니다.

## Hotfix coverage

The 60 .NET checks include a real Windows DPAPI round trip, mode separation, four-character validation, tamper rejection and both copy directions. Four Python read-backs and four original tests passed. The Debug harness rendered 16 states and checked control validation, clearing, title colors and simulated idle lock. No real second user, Windows reinstallation, cross-machine restore or complete manual file-picker flow was tested.

## 1.1.0 baseline verification

## 기준과 변경 사항

[공식 v1.0.0](https://github.com/jinjiofficial/JIT-Vault/tree/v1.0.0) 태그는 `75d7c1e`입니다. 작업 시작 시 main은 `1a723b4`였고 태그 이후에는 README만 변경됐습니다. Python 패키지의 메타데이터는 0.1.0으로 남아 있어 공개 릴리스와 태그를 비교 기준으로 삼았습니다. 원본의 코드, 테스트, 설치 파일은 내용 변경 없이 legacy 아래로 옮겼습니다. 기존 MIT 라이선스와 커밋 이력을 유지했습니다.

| 기능 | Python v1.0.0 | C# v1.1.0 |
| --- | --- | --- |
| 보관함 | JSON, JIT-VAULT-1 | 공식 기본 프로필로 양방향 호환. 16 MiB 제한 |
| 키 | 세션에서 마스터 비밀번호를 보관하고 저장 시 재파생 | 파생 키만 유지하고 잠금 시 지움 |
| 인증 암호화 | argon2-cffi, cryptography | Bouncy Castle Argon2id, .NET AesGcm. AAD와 태그 배치 유지 |
| 계정 | 추가, 검색, 수정, 삭제, 비밀번호 복사 | 모두 유지. 목록과 상세 분리, 사용자 이름 복사 추가 |
| 생성기 | 20자, 네 가지 문자군 | 기본 20자. 12~64자 선택, 편집기에서 생성 가능 |
| 잠금·클립보드 | 5분, 30초 | 시간 유지. Ctrl+L, 클립보드 변경 여부 확인 |
| 활동 기록 | 최근 100개 암호화 | 기존 이벤트 유지, 전용 조회 화면 |
| 저장·백업 | 임시 파일 교체, 암호화 복사 | 쓰기 충돌 검사, 원본 교체, 새 파일에만 백업 |
| 화면 | CustomTkinter, 다크, 한국어·영어 | WinUI 3, 자체 벡터 아이콘, 라이트·다크, 언어 및 테마 기억 |

## Executed checks

Windows x64 build 26200, .NET SDK 10.0.405, Windows App SDK WinUI 2.7.2, Bouncy Castle 2.7.0, Python 3.14.2. All test credentials were synthetic.

- Original pytest suite passed all four tests.
- The interoperability run passed 32 .NET checks and two Python read-backs. It used the actual original implementation. Korean text, emoji, empty usernames, edits, audit actions, new files and a rewritten Python file were covered.
- Other checks included wrong passwords, altered nonce/salt/tag, truncation, malformed header, oversized file, nonstandard KDF, fresh nonce, backup restoration, create collisions, busy and stale writers, failed-save rollback, audit retention, key-session disposal behavior, search and generator classes.
- Debug-only WinUI render checks produced 10 images for welcome, unlock, empty vault, Korean dark accounts, English light accounts, history, generator, settings, compact layout and relock. The harness constructs picker and dialog components and advances the idle timestamp to test expiry. It does not simulate user input. Images in this directory show synthetic data.
- Release build and single-file publish succeeded. The standalone process opened a responsive JIT VAULT window. NuGet reported no known vulnerabilities for the scanned direct and transitive packages at test time.

## Reproduce

From the repository root, use a Windows desktop session, .NET 10 SDK, Python 3.10+ and PowerShell.

```powershell
python -m venv .venv
.\.venv\Scripts\python -m pip install -r legacy/requirements.txt pytest
$env:PYTHONPATH = "legacy/src"
.\.venv\Scripts\python -m pytest -q legacy
.\.venv\Scripts\python tests/interop.py
dotnet package list --vulnerable --include-transitive
dotnet build src/Windows -c Debug -p:ViewChecks=true
$exe = (Get-ChildItem src/Windows/bin/Debug/*/win-x64/JIT-VAULT.exe).FullName
& $exe | Out-Null
Get-ChildItem "$env:TEMP/jit-view-*" | Sort-Object CreationTime -Descending | Select-Object -First 1
```

Check `result.txt` and the PNG files in that test directory. Rebuild without ViewChecks for everyday use. The render harness is excluded from Release builds.

## Remaining validation

No independent audit or code signature. Manual end-to-end picker, dialog, clipboard and screen-reader interactions, real multi-monitor DPI changes, a clean Windows 10 machine, long-duration stress and power-loss behavior remain unverified. The five-minute check simulated elapsed time. The app does not promise recovery from disk failure, unsupported vault variants or simultaneous changes by other programs. macOS and Linux are future targets.
