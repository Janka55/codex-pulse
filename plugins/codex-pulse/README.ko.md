# Codex Pulse · 사용 안내

[English](README.md) · [简体中文](README.zh-CN.md) · [繁體中文](README.zh-TW.md) · [日本語](README.ja.md) · **한국어** · [Русский](README.ru.md)

ZIP 언어는 플러그인 목록의 설명과 추천 문구에 적용됩니다. 어떤 패키지든 오버레이에서 같은 6개 언어를 사용할 수 있습니다.

## 설치와 실행

Windows ZIP을 고정 폴더에 모두 푸세요. 소스를 받았다면 이 폴더에서 먼저 `.\Build.ps1`을 실행하세요. `CodexPulse.exe`를 직접 열거나 `.agents`와 `plugins`가 있는 폴더에서 PowerShell을 열고 아래 명령을 실행하세요.

```powershell
codex plugin marketplace add .
codex plugin add codex-pulse@pulse-local
```

Codex의 새 대화에서 Codex Pulse를 선택한 후 다음과 같이 요청할 수 있습니다.

- Codex 대화 오버레이를 열어 줘
- 대화를 한 번에 최대 3개까지 보여 줘
- 오버레이 언어를 Codex에 맞춰 줘

## 창과 설정

- 마우스를 올리면 자동 전환이 멈춥니다. 행을 클릭하면 Codex에서 해당 대화를 열어 자세한 내용을 볼 수 있습니다.
- 가운데를 드래그해 이동하고 양쪽 끝으로 너비를 조절하세요(320~640, 기본 480). 우클릭 메뉴에서 표시 개수(1~99, 기본 3), 전환 간격(1~3600초, 기본 8), 불투명도(30~100%, 5% 단위, 기본 70%)를 설정할 수 있습니다. 화면에 들어가지 않는 대화는 다음 페이지에 표시됩니다. 오른쪽 클릭 메뉴와 드롭다운의 불투명도는 95%로 고정됩니다.
- 언어와 테마는 기본적으로 Codex를 따릅니다. 언어가 설정되지 않으면 Windows 언어를 확인하고 지원하지 않는 경우 영어를 사용합니다. 대화 원문은 유지됩니다. 기본값 복원을 한 번 더 누르면 창의 위치와 너비까지 초기화됩니다. 메뉴를 닫으면 취소됩니다.

## 상태와 알림

재연결 시 해당 페이지가 열리고 빨간 아이콘이 깜박입니다. 기록이 있으면 시도 횟수도 표시합니다. 별도로 네트워크를 검사하지 않고 Codex 재시도 이벤트를 사용합니다. 개별 도구 오류만으로 연결 끊김 경고를 표시하지 않습니다.

Codex에서 사용량 한도 도달을 알리면 해당 페이지로 전환되고 빨간색 계기판 아이콘이 깜박입니다. 대화를 열면 원래 오류 메시지와 메시지에 포함된 초기화 시간을 볼 수 있습니다. 요청 빈도 제한만으로는 이 경고가 표시되지 않습니다.

승인 대기, 응답 대기, 차단 및 오류가 있는 대화가 먼저 표시됩니다. 4분간 변경이 없으면 확인을 요청합니다. 완료된 대화는 읽기 전까지만 보이며 읽음 상태는 Codex가 관리합니다. ‘유휴 시 자동 숨김’은 기본적으로 꺼져 있습니다. 이 옵션을 켜면 표시할 대화가 없는 상태가 12초 동안 지속될 때 창이 숨겨집니다. 직접 숨긴 경우 트레이에서 다시 여세요.

실행 중에는 상대 시간을, 그 외에는 HH:mm 형식의 현지 시각을 표시합니다. 완료까지 걸린 시간은 기록이 있을 때만 보입니다. 컨텍스트 압축 등 가장 최근 동작만 표시합니다. 답변은 생성이 끝나야 보일 수 있습니다. 생각 중에는 단계만 보이며 빨간색과 녹색 숫자는 실제 파일 변경 내역에서 가져옵니다.

## 개인정보와 호환성

로컬 Codex 기록을 읽으며 모델을 호출하거나 대화를 전송하지 않습니다. 명령, 경로 및 출력에는 민감한 정보가 있을 수 있습니다. 대화 내용을 숨겨도 제목은 남습니다. 제목까지 숨기려면 트레이로 최소화하세요.

선택 사항인 PermissionRequest 훅은 현재 턴의 요청 시각만 기록하고 승인하거나 거부하지 않습니다. 사용하기 전에 Codex에서 훅을 확인하세요. 계정을 전환하려면 프로그램을 종료한 뒤 새 계정의 대화에서 다시 여세요.

## 명령줄과 제거

플러그인 폴더에서 각 명령을 별도로 실행하세요. 이미 실행 중이면 기존 창에 명령을 전달합니다.

```powershell
.\CodexPulse.exe --show
.\CodexPulse.exe --rows 3
.\CodexPulse.exe --language ko
.\CodexPulse.exe --language auto
.\CodexPulse.exe --next
.\CodexPulse.exe --hide
.\CodexPulse.exe --exit
```

Microsoft Store 버전에서 `.\FollowCodex.ps1`은 현재 사용자용 시작 작업을 만듭니다. 이동 또는 삭제 전에 `.\FollowCodex.ps1 -Disable`을 실행하세요. 프로그램을 종료한 후 플러그인을 등록한 경우에만 다음 명령을 실행하세요. 두 번째 명령은 전용 로컬 마켓플레이스를 제거합니다.

```powershell
codex plugin remove codex-pulse@pulse-local
codex plugin marketplace remove pulse-local
```

## 기술 정보

Codex 업데이트로 데이터 형식이 바뀔 수 있습니다. 데이터베이스 변경을 감지하며 실행 중에는 약 0.5초, 유휴 상태에서는 약 3초마다 다시 확인합니다. 레코드 한 개당 읽기 한도는 8 MiB입니다. 아래는 데이터와 설정 위치입니다.

- `CODEX_HOME` → `%USERPROFILE%\.codex`
- `config.toml` → `desktop.localeOverride`
- `state_*.sqlite`, `thread_history_*.sqlite`, `logs_*.sqlite`
- `thread_turns.duration_ms`
- `%LOCALAPPDATA%\CodexPulse`

```powershell
.\Build.ps1
python .\tests\run_feed_tests.py
```
