window.PULSE_COPY = {
  en: {
    title: "Codex Pulse — A live overlay for Windows",
    description: "Track Codex chats in a small, always-on-top Windows overlay. See file edits, connection retries, usage limits, and approval requests without switching windows.",
    nav: ["Overview", "Features", "Install", "FAQ"],
    language: "Language",
    release: "Release notes",
    hero: ["Codex,", "at a glance."],
    intro: "A small Windows overlay shows what Codex is working on and when it needs your attention.",
    download: "Download for Windows",
    github: "View on GitHub",
    requirements: "Windows 10/11 · x64",
    preview: "Interactive preview",
    modes: ["Activity", "Alerts", "Privacy"],
    previews: [
      [
        ["Fix the sidebar layout", "Sidebar.tsx", "5s ago"],
        ["Deploy the preview", "Waiting for your approval", "14:34"],
        ["Run regression tests", "All 32 tests passed.", "14:32"]
      ],
      [
        ["Update the search index", "Connection lost · Retrying 2/5", "17s ago"],
        ["Review the migration plan", "Usage limit reached", "14:34"],
        ["Set up the staging server", "Which region should I use?", "14:32"]
      ],
      [
        ["Fix the sidebar layout", "", "5s ago"],
        ["Deploy the preview", "", "14:34"],
        ["Run regression tests", "", "14:32"]
      ]
    ],
    featuresTitle: "Keep working while Codex runs.",
    features: [
      ["Jump back into a chat", "Each row shows the latest activity. Click it to open that chat in Codex."],
      ["Spot a stalled task", "A red icon flashes when Codex retries a connection or runs out of usage. The overlay brings that page into view."],
      ["Keep chats on your PC", "Pulse reads local Codex logs in read-only mode. It never uploads chats or calls a model."]
    ],
    gallery: "See the Windows app",
    light: "Light",
    dark: "Dark",
    shotAlt: "Codex Pulse on Windows showing sample chats, alerts, and the right-click settings menu.",
    installTitle: "Get started",
    install: [
      ["Open Codex", "Sign in to the Codex desktop app on Windows 10 or 11 (x64) and start a chat."],
      ["Extract the ZIP", "Download the Windows ZIP and extract the entire archive into its own folder. The executable is unsigned."],
      ["Launch Pulse", "Open CodexPulse and run the executable below. Right-click the overlay to adjust its appearance and behavior."]
    ],
    guide: "Read the guide",
    command: "Optional chat controls",
    commandHint: "With the Codex CLI installed, run these commands in the extracted CodexPulse folder. Then mention @Codex Pulse in a new chat.",
    copy: "Copy commands",
    copied: "Copied",
    faqTitle: "Common questions",
    faq: [
      ["Does Pulse use my Codex quota?", "The overlay makes no model calls. It reads activity that the Codex desktop app saves locally, so new messages can take a moment to appear."],
      ["Can I hide messages while sharing my screen?", "Right-click and select Hide chat content to keep only the icons, titles, and times. If titles are sensitive too, select Minimize to tray."],
      ["How do updates and hook approvals work?", "Pulse checks GitHub at startup. Choose Update in the right-click menu to install a new version and keep your settings. Codex may ask you to review the optional approval alert hook again because the plugin files changed. The overlay works without it."],
      ["Which language should I download?", "The ZIP language determines the plugin listing and starter prompts. Every package supports six interface languages. Pulse follows Codex by default, and you can change the language in the right-click menu."]
    ],
    footer: "Independent open-source project. Not affiliated with OpenAI.",
    top: "Back to top"
  },
  "zh-CN": {
    title: "Codex Pulse — Windows 桌面对话浮窗",
    description: "用 Windows 置顶浮窗查看 Codex 对话的最新进展。文件改动、断线重试、额度耗尽和待审批提醒，无需切换窗口就能看到。",
    nav: ["概览", "功能", "安装", "常见问题"],
    language: "语言",
    release: "更新日志",
    hero: ["Codex 进展，", "一目了然。"],
    intro: "Codex 在后台运行，浮窗显示最新进展。\n遇到断线重试或等待审批，及时提醒你。",
    download: "下载 Windows 版",
    github: "在 GitHub 查看",
    requirements: "Windows 10/11 · x64",
    preview: "交互预览",
    modes: ["动态", "提醒", "隐藏内容"],
    previews: [
      [
        ["修复侧边栏布局", "Sidebar.tsx", "5 秒前"],
        ["发布预览版本", "等待你确认操作权限", "14:34"],
        ["运行回归测试", "32 项测试全部通过。", "14:32"]
      ],
      [
        ["更新搜索索引", "连接中断，正在重试 2/5", "17 秒前"],
        ["检查迁移方案", "额度已耗尽", "14:34"],
        ["配置预发布服务器", "要部署到哪个区域？", "14:32"]
      ],
      [
        ["修复侧边栏布局", "", "5 秒前"],
        ["发布预览版本", "", "14:34"],
        ["运行回归测试", "", "14:32"]
      ]
    ],
    featuresTitle: "让 Codex 在后台跑，进展随时看。",
    features: [
      ["一键回到对话", "每行显示一条对话的最新动态。点击任意一行，就能在 Codex 打开对应对话。"],
      ["及时发现任务停滞", "遇到断线重试或额度耗尽，浮窗会切到对应页面，红色图标闪烁提醒。"],
      ["对话留在本机", "Pulse 以只读方式查看本机的 Codex 日志，不上传对话，也不调用模型。"]
    ],
    gallery: "Windows 实机界面",
    light: "浅色",
    dark: "深色",
    shotAlt: "Windows 上的 Codex Pulse 浮窗，展示示例对话、异常提醒和右键设置菜单。",
    installTitle: "快速开始",
    install: [
      ["打开 Codex", "在 Windows 10 或 11（x64）上登录 Codex 桌面端，发起一次对话。"],
      ["解压安装包", "下载 Windows 版 ZIP，将完整压缩包解压到独立目录。程序尚未签名。"],
      ["启动浮窗", "进入 CodexPulse 文件夹，运行下方程序。右键点击浮窗即可调整外观和轮播设置。"]
    ],
    guide: "查看使用手册",
    command: "在对话中控制浮窗（可选）",
    commandHint: "安装 Codex CLI 后，在解压得到的 CodexPulse 文件夹中运行以下命令。然后在新对话中选择 @Codex Pulse。",
    copy: "复制命令",
    copied: "已复制",
    faqTitle: "常见问题",
    faq: [
      ["浮窗会消耗 Codex 额度吗？", "浮窗本身不调用模型。它读取 Codex 桌面端保存在本机的动态，因此新消息可能要等片刻才会显示。"],
      ["共享屏幕时怎样隐藏消息？", "右键选择「隐藏对话内容」，仅保留图标、标题和时间。如果标题也需要保密，请选择「收起到托盘」。"],
      ["如何更新？为什么升级后要重新确认钩子？", "Pulse 启动时会检查 GitHub。发现新版后，在右键菜单点击「更新」即可升级并保留设置。插件文件变更后，Codex 可能要求重新确认用于待审批提醒的钩子。跳过这一步，浮窗仍可正常使用。"],
      ["应该下载哪个语言的安装包？", "安装包语言决定插件市场文案和推荐提示词。每个安装包都支持六种界面语言，浮窗默认跟随 Codex，也可在右键菜单中切换。"]
    ],
    footer: "独立开源项目，与 OpenAI 无隶属关系。",
    top: "返回顶部"
  },
  "zh-TW": {
    title: "Codex Pulse — Windows 桌面對話浮窗",
    description: "透過 Windows 置頂浮窗掌握 Codex 對話進度。檔案變更、連線重試、額度用盡和待核准提醒，無須切換視窗就能看到。",
    nav: ["概覽", "功能", "安裝", "常見問題"],
    language: "語言",
    release: "更新紀錄",
    hero: ["Codex 進度，", "一目了然。"],
    intro: "Codex 在背景執行，浮窗顯示最新進度。\n遇到斷線重試或等待核准，立即提醒你。",
    download: "下載 Windows 版",
    github: "在 GitHub 查看",
    requirements: "Windows 10/11 · x64",
    preview: "互動預覽",
    modes: ["動態", "提醒", "隱藏內容"],
    previews: [
      [
        ["修正側邊欄版面配置", "Sidebar.tsx", "5 秒前"],
        ["發佈預覽版本", "等待你核准操作權限", "14:34"],
        ["執行回歸測試", "32 項測試全部通過。", "14:32"]
      ],
      [
        ["更新搜尋索引", "連線中斷，正在重試 2/5", "17 秒前"],
        ["檢查移轉計畫", "額度已用盡", "14:34"],
        ["設定預備環境伺服器", "要部署到哪個區域？", "14:32"]
      ],
      [
        ["修正側邊欄版面配置", "", "5 秒前"],
        ["發佈預覽版本", "", "14:34"],
        ["執行回歸測試", "", "14:32"]
      ]
    ],
    featuresTitle: "專心工作，隨時掌握 Codex 進度。",
    features: [
      ["按一下就能回到對話", "每一列都會顯示一則對話的最新動態。按一下，即可在 Codex 開啟對應的對話。"],
      ["及時發現工作停滯", "連線中斷重試或額度用盡時，浮窗會切換到對應頁面，紅色圖示會閃爍提醒。"],
      ["對話留在本機", "Pulse 僅以唯讀方式存取本機的 Codex 記錄，不上傳對話，也不呼叫模型。"]
    ],
    gallery: "Windows 實際介面",
    light: "淺色",
    dark: "深色",
    shotAlt: "Windows 上的 Codex Pulse 浮窗，顯示範例對話、異常提醒與右鍵設定選單。",
    installTitle: "快速開始",
    install: [
      ["開啟 Codex", "在 Windows 10 或 11（x64）上登入 Codex 桌面版，開始一則對話。"],
      ["解壓縮", "下載 Windows 版 ZIP，將所有檔案解壓縮至獨立資料夾。程式尚未經過數位簽章。"],
      ["啟動浮窗", "進入 CodexPulse 資料夾，執行下方程式。在浮窗上按右鍵即可調整外觀與輪播設定。"]
    ],
    guide: "閱讀使用手冊",
    command: "在對話中控制浮窗（選用）",
    commandHint: "安裝 Codex CLI 後，在解壓縮得到的 CodexPulse 資料夾中執行以下指令，再於新對話中選取 @Codex Pulse。",
    copy: "複製指令",
    copied: "已複製",
    faqTitle: "常見問題",
    faq: [
      ["浮窗會消耗 Codex 額度嗎？", "浮窗本身不呼叫模型。它會讀取 Codex 桌面版儲存在本機的動態，因此新訊息可能要稍等片刻才會顯示。"],
      ["分享螢幕時，如何隱藏訊息？", "按右鍵選取「隱藏對話內容」，只保留圖示、標題和時間。若要一併隱藏標題，請選取「縮小至系統匣」。"],
      ["如何更新？為什麼更新後要重新確認掛鉤？", "Pulse 啟動時會檢查 GitHub。有新版時，在右鍵選單按「更新」即可升級並保留設定。外掛檔案變更後，Codex 可能會要求重新確認待核准提醒用的掛鉤。略過這一步，浮窗仍可正常使用。"],
      ["該下載哪一種語言的套件？", "套件語言決定外掛市集的說明與建議提示詞。每個套件都支援六種介面語言，浮窗預設會跟隨 Codex，也可以在右鍵選單中切換。"]
    ],
    footer: "獨立開放原始碼專案，與 OpenAI 無隸屬關係。",
    top: "回到頂端"
  },
  ja: {
    title: "Codex Pulse — Windows で Codex の進捗を常に表示",
    description: "Windows の最前面に表示される小窓で、Codex のチャットを確認。ファイルの変更、再接続、利用上限、承認待ちにすぐ気づけます。",
    nav: ["概要", "機能", "導入", "よくある質問"],
    language: "言語",
    release: "リリースノート",
    hero: ["Codex の進捗を", "ひと目で。"],
    intro: "作業中の画面で Codex の進み具合を確認。対応が必要なときは小窓でお知らせ。",
    download: "Windows 版をダウンロード",
    github: "GitHub で見る",
    requirements: "Windows 10/11 · x64",
    preview: "表示プレビュー",
    modes: ["進捗", "通知", "内容を隠す"],
    previews: [
      [
        ["サイドバーのレイアウトを修正", "Sidebar.tsx", "5秒前"],
        ["プレビュー版を公開", "操作の承認待ち", "14:34"],
        ["回帰テストを実行", "32 件のテストがすべて合格しました。", "14:32"]
      ],
      [
        ["検索インデックスを更新", "接続が切れました · 再試行中 2/5", "17秒前"],
        ["移行計画を確認", "利用上限に達しました", "14:34"],
        ["検証用サーバーを設定", "どのリージョンにデプロイしますか？", "14:32"]
      ],
      [
        ["サイドバーのレイアウトを修正", "", "5秒前"],
        ["プレビュー版を公開", "", "14:34"],
        ["回帰テストを実行", "", "14:32"]
      ]
    ],
    featuresTitle: "Codex が動く間も、自分の作業に集中。",
    features: [
      ["クリックでチャットへ", "各行にチャットの最新の動きが表示されます。クリックすると、該当のチャットが Codex で開きます。"],
      ["作業の中断に気づける", "接続の再試行中や利用上限に達したときは、そのチャットのあるページに切り替わり、赤いアイコンが点滅します。"],
      ["チャットは PC 内に", "Pulse はローカルの Codex ログを読み取り専用で参照します。チャットのアップロードやモデルの呼び出しは行いません。"]
    ],
    gallery: "Windows 版の画面",
    light: "ライト",
    dark: "ダーク",
    shotAlt: "Windows 版 Codex Pulse のチャット例、通知、右クリックで開く設定メニュー。",
    installTitle: "使い始める",
    install: [
      ["Codex を開く", "Windows 10 または 11（x64）で Codex デスクトップアプリにログインし、チャットを始めます。"],
      ["ZIP を展開する", "Windows 版の ZIP をダウンロードし、専用のフォルダーにすべて展開します。実行ファイルは未署名です。"],
      ["Pulse を起動する", "CodexPulse フォルダーを開き、下記のファイルを実行します。小窓を右クリックすると、外観やページの切替間隔を調整できます。"]
    ],
    guide: "使い方を読む",
    command: "チャットからの操作（任意）",
    commandHint: "Codex CLI をインストールし、展開した CodexPulse フォルダーで次のコマンドを実行します。新しいチャットで @Codex Pulse を選んでください。",
    copy: "コマンドをコピー",
    copied: "コピーしました",
    faqTitle: "よくある質問",
    faq: [
      ["Codex の利用枠を消費しますか？", "小窓の表示にモデルは使いません。Codex デスクトップアプリが PC に保存した記録を読み取るため、新しいメッセージの表示には少し時間がかかる場合があります。"],
      ["画面共有中に本文を隠せますか？", "右クリックで「会話の内容を隠す」を選ぶと、アイコン、タイトル、時刻だけが残ります。タイトルも隠すには「トレイに格納」を選びます。"],
      ["更新の方法と、フックの再確認が必要な理由は？", "起動時に GitHub で新版を確認します。右クリックメニューで「更新」を選ぶと設定を引き継いで更新できます。プラグインのファイルが変わると、Codex が承認待ち通知用のフックの再確認を求めることがあります。確認をスキップしても小窓は使えます。"],
      ["どの言語の ZIP をダウンロードすればいいですか？", "ZIP の言語はプラグイン一覧の説明とプロンプト例に使われます。どの版も 6 言語に対応しています。表示言語は初期設定で Codex に合わせますが、右クリックメニューで変更できます。"]
    ],
    footer: "独立したオープンソースプロジェクトです。OpenAI との提携はありません。",
    top: "ページの先頭へ"
  },
  ko: {
    title: "Codex Pulse — Windows용 실시간 채팅 오버레이",
    description: "Windows에서 창을 전환하지 않고도 Codex 채팅의 진행 상황을 확인하세요. 작은 오버레이에서 파일 변경, 연결 재시도, 사용량 한도 및 승인 요청을 알려 드립니다.",
    nav: ["개요", "기능", "설치", "자주 묻는 질문"],
    language: "언어",
    release: "릴리스 노트",
    hero: ["Codex 진행 상황을", "한눈에."],
    intro: "작은 오버레이에서 Codex의 진행 상황을 확인하세요. 직접 처리할 일이 생기면 알려 드립니다.",
    download: "Windows용 다운로드",
    github: "GitHub에서 보기",
    requirements: "Windows 10/11 · x64",
    preview: "오버레이 미리 보기",
    modes: ["진행 상황", "알림", "내용 숨기기"],
    previews: [
      [
        ["사이드바 레이아웃 수정", "Sidebar.tsx", "5초 전"],
        ["미리 보기 버전 배포", "작업 승인 대기 중", "14:34"],
        ["회귀 테스트 실행", "테스트 32개를 모두 통과했습니다.", "14:32"]
      ],
      [
        ["검색 색인 업데이트", "연결 끊김 · 재시도 중 2/5", "17초 전"],
        ["마이그레이션 계획 검토", "사용량 한도에 도달했습니다", "14:34"],
        ["스테이징 서버 설정", "어느 리전에 배포할까요?", "14:32"]
      ],
      [
        ["사이드바 레이아웃 수정", "", "5초 전"],
        ["미리 보기 버전 배포", "", "14:34"],
        ["회귀 테스트 실행", "", "14:32"]
      ]
    ],
    featuresTitle: "Codex가 실행 중이어도 내 일에 집중하세요.",
    features: [
      ["클릭 한 번으로 채팅 열기", "각 행에서 채팅의 최신 활동을 확인하고 클릭해 Codex에서 해당 채팅을 바로 열 수 있습니다."],
      ["작업이 멈추면 바로 확인", "연결을 재시도하거나 사용량 한도에 도달하면 해당 페이지로 전환되고 빨간색 아이콘이 깜박입니다."],
      ["채팅은 내 PC에만", "Pulse는 로컬 Codex 로그를 읽기 전용으로 열며 채팅을 업로드하거나 모델을 호출하지 않습니다."]
    ],
    gallery: "Windows 앱 살펴보기",
    light: "라이트",
    dark: "다크",
    shotAlt: "예시 채팅, 알림, 우클릭 설정 메뉴가 표시된 Windows용 Codex Pulse 화면.",
    installTitle: "시작하기",
    install: [
      ["Codex 열기", "Windows 10 또는 11(x64)에서 Codex 데스크톱 앱에 로그인하고 채팅을 시작하세요."],
      ["ZIP 압축 풀기", "Windows용 ZIP을 다운로드하고 별도 폴더에 모든 파일의 압축을 푸세요. 실행 파일은 서명되지 않았습니다."],
      ["Pulse 시작하기", "CodexPulse 폴더에서 아래 파일을 실행하세요. 오버레이를 마우스 오른쪽 버튼으로 클릭하면 모양과 페이지 전환 간격을 조정할 수 있습니다."]
    ],
    guide: "사용 가이드 읽기",
    command: "채팅에서 제어하기 (선택 사항)",
    commandHint: "Codex CLI를 설치하고 압축을 푼 CodexPulse 폴더에서 다음 명령을 실행하세요. 그런 다음 새 채팅에서 @Codex Pulse를 선택하세요.",
    copy: "명령 복사",
    copied: "복사됨",
    faqTitle: "자주 묻는 질문",
    faq: [
      ["오버레이가 Codex 사용량을 소모하나요?", "오버레이 자체는 모델을 호출하지 않습니다. Codex 데스크톱 앱이 PC에 저장한 기록을 읽으므로 새 메시지가 표시되기까지 잠시 걸릴 수 있습니다."],
      ["화면을 공유할 때 메시지를 숨길 수 있나요?", "우클릭 메뉴에서 ‘대화 내용 숨기기’를 선택하면 아이콘, 제목, 시간만 표시됩니다. 제목까지 숨기려면 ‘트레이로 최소화’를 선택하세요."],
      ["업데이트는 어떻게 하나요? 훅을 다시 검토해야 하는 이유는 무엇인가요?", "Pulse는 시작할 때 GitHub에서 새 버전을 확인합니다. 우클릭 메뉴의 ‘업데이트’를 누르면 설정을 유지한 채 업데이트됩니다. 플러그인 파일이 바뀌면 Codex에서 승인 대기 알림용 훅을 다시 검토해 달라고 요청할 수 있습니다. 건너뛰어도 오버레이를 사용할 수 있습니다."],
      ["어떤 언어 버전을 다운로드해야 하나요?", "ZIP 언어에 따라 플러그인 목록과 추천 프롬프트가 달라집니다. 모든 패키지가 6개 언어를 지원합니다. 기본적으로 Codex의 언어를 따르며 우클릭 메뉴에서 변경할 수 있습니다."]
    ],
    footer: "OpenAI와 제휴 관계가 없는 독립 오픈 소스 프로젝트입니다.",
    top: "맨 위로"
  },
  ru: {
    title: "Codex Pulse — Панель активности Codex для Windows",
    description: "Следите за чатами Codex в небольшой панели поверх окон Windows. Видны правки файлов, попытки переподключения, исчерпание лимита и запросы разрешений.",
    nav: ["Обзор", "Возможности", "Установка", "Вопросы"],
    language: "Язык",
    release: "Что нового",
    hero: ["Codex", "как на ладони."],
    intro: "Панель поверх окон Windows покажет, над чем работает Codex и когда нужно ваше участие.",
    download: "Скачать для Windows",
    github: "Открыть на GitHub",
    requirements: "Windows 10/11 · x64",
    preview: "Интерактивный пример",
    modes: ["Активность", "Оповещения", "Скрыть текст"],
    previews: [
      [
        ["Исправить боковую панель", "Sidebar.tsx", "5 с назад"],
        ["Опубликовать сборку", "Ожидание вашего разрешения", "14:34"],
        ["Запустить регрессионные тесты", "Все 32 теста пройдены.", "14:32"]
      ],
      [
        ["Обновить поисковый индекс", "Соединение прервано · Повтор 2/5", "17 с назад"],
        ["Проверить план миграции", "Лимит использования исчерпан", "14:34"],
        ["Настроить тестовый сервер", "Какой регион выбрать?", "14:32"]
      ],
      [
        ["Исправить боковую панель", "", "5 с назад"],
        ["Опубликовать сборку", "", "14:34"],
        ["Запустить регрессионные тесты", "", "14:32"]
      ]
    ],
    featuresTitle: "Codex работает в фоне. Прогресс на виду.",
    features: [
      ["Вернитесь в чат одним щелчком", "В каждой строке видно последнее действие. Нажмите на строку, чтобы открыть чат в Codex."],
      ["Замечайте паузы в работе", "Если Codex пытается восстановить связь или исчерпал лимит, панель покажет нужную страницу и мигающий красный значок."],
      ["Чаты остаются на компьютере", "Pulse открывает локальные журналы Codex только для чтения. Панель не отправляет чаты на сервер и не вызывает модель."]
    ],
    gallery: "Интерфейс в Windows",
    light: "Светлая",
    dark: "Тёмная",
    shotAlt: "Панель Codex Pulse в Windows с примерами чатов, оповещениями и контекстным меню настроек.",
    installTitle: "Начало работы",
    install: [
      ["Откройте Codex", "Войдите в приложение Codex на компьютере с Windows 10 или 11 (x64) и начните чат."],
      ["Распакуйте ZIP", "Скачайте ZIP для Windows и извлеките все файлы в отдельную папку. У программы нет цифровой подписи."],
      ["Запустите Pulse", "Откройте папку CodexPulse и запустите указанный ниже файл. Щёлкните правой кнопкой по панели, чтобы настроить её вид и смену страниц."]
    ],
    guide: "Открыть руководство",
    command: "Управление из чата (по желанию)",
    commandHint: "Установите Codex CLI и выполните эти команды в распакованной папке CodexPulse. Затем упомяните @Codex Pulse в новом чате.",
    copy: "Копировать команды",
    copied: "Скопировано",
    faqTitle: "Частые вопросы",
    faq: [
      ["Расходует ли панель лимит Codex?", "Сама панель не вызывает модель. Она читает записи, которые приложение Codex сохраняет на компьютере, поэтому новые сообщения могут появляться с небольшой задержкой."],
      ["Как скрыть сообщения при показе экрана?", "Выберите «Скрыть содержимое чата» в контекстном меню. Останутся только значки, заголовки и время. Чтобы скрыть и заголовки, выберите «Свернуть в трей»."],
      ["Как обновить Pulse и почему нужно снова проверять хук?", "При запуске Pulse проверяет обновления на GitHub. Выберите «Обновить» в контекстном меню, чтобы установить новую версию и сохранить настройки. После изменения файлов плагина Codex может попросить снова проверить хук для уведомлений о запросах разрешений. Панель работает и без него."],
      ["Какой язык выбрать при загрузке?", "От языка ZIP зависят описание плагина и примеры запросов. Все сборки поддерживают шесть языков интерфейса. По умолчанию панель использует язык Codex. Сменить его можно в контекстном меню."]
    ],
    footer: "Независимый проект с открытым кодом. Не связан с OpenAI.",
    top: "Наверх"
  }
};
