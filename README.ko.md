# Codex Pulse

[English](README.md) · [简体中文](README.zh-CN.md) · [繁體中文](README.zh-TW.md) · [日本語](README.ja.md) · **한국어** · [Русский](README.ru.md)

Codex를 백그라운드에서 실행하는 동안에도 각 대화의 진행 상황을 확인하세요. Windows에서 항상 위에 표시되는 작은 창이 연결 재시도, 작업 중단, 승인 대기 상태를 알려 줍니다.

**[Windows x64용 다운로드](https://github.com/Janka55/codex-pulse/releases/latest/download/CodexPulse-Windows-x64-ko.zip)** · [공식 사이트](https://janka55.github.io/codex-pulse/?lang=ko) · [모든 릴리스](https://github.com/Janka55/codex-pulse/releases) · [사용 안내](plugins/codex-pulse/README.ko.md) · [MIT](LICENSE)

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/screenshots/ko-dark.png">
  <img src="docs/screenshots/ko-light.png" alt="파일 변경, 재연결 및 사용량 한도 알림을 표시하는 Codex Pulse 화면. 우클릭 메뉴에 현재 버전이 표시되며 GitHub 아이콘 왼쪽의 지구본 아이콘으로 공식 사이트를 열 수 있습니다." width="841">
</picture>

[밝은 테마](docs/screenshots/ko-light.png) · [어두운 테마](docs/screenshots/ko-dark.png)

## 시작하기

ZIP 언어는 플러그인 목록의 설명과 추천 문구에 적용됩니다. 어떤 패키지든 오버레이에서 같은 6개 언어를 사용할 수 있습니다.

1. Windows 10 또는 11(x64)에서 Codex 데스크톱 앱에 로그인한 뒤 대화를 시작하세요.
2. Releases에서 **CodexPulse-Windows-x64-ko.zip** 파일을 내려받아 전체 압축을 푸세요. `CodexPulse` 폴더에서 `plugins/codex-pulse/CodexPulse.exe`를 실행하세요. 실행 파일은 디지털 서명이 없으며 소스 코드 압축 파일은 직접 빌드해야 합니다.
3. 기본적으로 대화를 한 번에 최대 3개까지 표시하며 유휴 상태에서도 창이 유지됩니다. 우클릭 메뉴에서 ‘유휴 시 자동 숨김’을 켜면 표시할 대화가 없는 상태가 12초 동안 지속될 때 창이 숨겨집니다.

## 사용 방법

- 마우스를 올리면 자동 전환이 멈춥니다. 행을 클릭하면 Codex에서 해당 대화를 열어 자세한 내용을 볼 수 있습니다.
- 가운데를 드래그해 창을 옮기고 양쪽 가장자리를 드래그해 너비를 조절하세요. 마우스 오른쪽 버튼을 클릭하면 최대 표시 개수, 전환 간격, 불투명도, 언어, 테마를 설정할 수 있습니다.
- 실행 중인 작업은 글자 위로 빛이 왼쪽에서 오른쪽으로 흐릅니다. 녹색과 빨간색 숫자는 파일에서 추가하거나 삭제한 줄 수입니다. 연결을 재시도하면 빨간 아이콘이 깜박입니다. 완료된 대화는 읽기 전까지만 표시됩니다.
- 우클릭 메뉴에서 ‘현재 버전’을 확인하세요. Windows 배포판은 시작할 때 GitHub에서 업데이트를 확인합니다. 새 버전이 있으면 버전 번호 오른쪽에 ‘업데이트’가 나타납니다. 누르면 다운로드 백분율과 원형 진행률이 표시됩니다. 검증 후 기존 설정을 유지한 채 자동으로 다시 시작합니다.

> **화면을 공유하기 전에**
>
> 메시지와 경로, 명령 및 출력에 민감한 정보가 있을 수 있습니다. **대화 내용 숨기기**를 켜도 제목은 보입니다. 모두 숨기려면 시스템 트레이로 최소화하세요.

## 작동 방식

독립적으로 개발한 도구입니다. 로컬 Codex 기록과 상태 로그를 읽기 전용으로 열며 모델을 호출하거나 대화를 업로드하지 않습니다. 메시지는 Codex가 저장한 뒤에 표시될 수 있으며 앱 업데이트로 데이터 형식이 달라질 수 있습니다.

## 채팅에서 오버레이 제어하기

오버레이를 단독으로 사용할 수 있습니다. Codex 대화에서 제어하려면 압축을 푼 뒤 `.agents`와 `plugins`가 있는 폴더에서 다음 명령을 실행하고 해당 폴더를 그대로 유지하세요.

```powershell
codex plugin marketplace add .
codex plugin add codex-pulse@pulse-local
```

새 채팅에서 **@Codex Pulse** 를 선택하면 스킬이 로컬 명령으로 오버레이를 제어합니다. 다음과 같이 요청해 보세요.

- “너비를 420으로 설정하고 화면 오른쪽 위로 옮겨 줘.”
- “대화 내용을 숨기고 10초마다 페이지를 넘겨 줘.”
- “업데이트가 있는지 확인만 하고 아직 설치하지 마.”

**승인 대기 알림은 선택 사항입니다.** `PermissionRequest` 훅은 승인을 기다리는 채팅을 표시하며 요청을 대신 승인하거나 거절하지 않습니다. Codex는 훅 정의와 플러그인 파일을 함께 확인합니다. 명령이 같아도 업데이트 후 다시 검토해야 할 수 있습니다. 건너뛰어도 오버레이와 채팅 제어 기능은 계속 사용할 수 있습니다.

Microsoft Store 버전의 Codex와 함께 시작하려면 플러그인 폴더에서 `.\FollowCodex.ps1`을 실행해 현재 사용자용 시작 작업을 등록하세요. 폴더 이동 또는 삭제 전에 `.\FollowCodex.ps1 -Disable`을 실행하세요.

## 소스에서 빌드하기

Windows x64에서 저장소 루트를 열고 PowerShell로 다음 명령을 실행하세요. 빌드에는 .NET Framework 컴파일러를 사용하며 Python 3은 테스트에만 필요합니다.

```powershell
.\plugins\codex-pulse\Build.ps1
.\plugins\codex-pulse\CodexPulse.exe
```

**테스트**

```powershell
python .\plugins\codex-pulse\tests\run_feed_tests.py
```

## 라이선스

[MIT](LICENSE) © 2026 Janka55
