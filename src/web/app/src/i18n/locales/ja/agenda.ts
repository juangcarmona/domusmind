export default {
  "googleCalendarPartial": "{{account}} の Google カレンダーが最新でないため、予定表が不完全な場合があります。",
  "calendarLastRefresh": "最終更新成功日時: {{time}}。",
  "calendarConnections": "カレンダー接続",
  "outlookExpired": "Outlook の再接続が必要です。それまで予定は更新されません。",
  "outlookReconnect": "再接続する",
  "addFor": "{{name}}、{{date}} に追加",
  "pausedRoutines": "一時停止中のルーティン ({{count}})",
  "timelineNotes": {
    "title": "予定表のメモ",
    "add": "メモを追加",
    "text": "メモ",
    "save": "メモを保存",
    "cancel": "キャンセル",
    "saveFailed": "メモを保存できませんでした。",
    "loadFailed": "メモを読み込めませんでした。",
    "retry": "再試行"
  },
  "nav": {
    "back": "戻る",
    "prevDay": "前の日",
    "nextDay": "次の日",
    "prevWeek": "前の週",
    "nextWeek": "次の週",
    "prevMonth": "前の月",
    "nextMonth": "次の月",
    "today": "今日"
  },
  "views": {
    "day": "日",
    "week": "週",
    "month": "月"
  },
  "day": {
    "backlog": "バックログ",
    "timeline": "タイムライン",
    "nothingScheduled": "--- 予定なし ---",
    "noBacklogItems": "未スケジュールのアイテムなし",
    "completedSection": "完了",
    "allDay": "終日",
    "overdue": "期限超過",
    "unscheduled": "未スケジュール",
    "summary": {
      "overdue": "{{count}} 期限を過ぎました",
      "untimed": "{{count}} 予定外",
      "timed": "{{count}} 時間指定",
      "done": "{{count}}完了"
    },
    "timed": "予定されている",
    "drillIn": "オープン日の様子"
  },
  "week": {
    "title": "週",
    "empty": "今週は何もありません",
    "dayStrip": "平日"
  },
  "month": {
    "title": "月",
    "empty": "今月は何もありません"
  },
  "loading": "読み込み中…",
  "error": "アジェンダを読み込めませんでした。",
  "shared": {
    "label": "共有"
  },
  "memberNotFound": "メンバーが見つかりません。",
  "addEntry": "エントリを追加",
  "dateCard": {
    "today": "今日"
  },
  "item": {
    "typeListItem": "リスト項目",
    "checked": "チェック済み",
    "unchecked": "未チェック",
    "listName": "リスト",
    "itemArea": "エリア",
    "targetMember": "対象",
    "timeSummary": "日時",
    "note": "メモ",
    "openInLists": "リストで開く",
    "openLinkedList": "{{name}} を開く、残り {{count}}",
    "edit": "編集",
    "openInProvider": "Outlook で開く",
    "externalCalendar": "外部カレンダー",
    "importedReadOnly": "インポート済み · 読み取り専用",
    "readOnly": "読み取り専用",
    "typeRoutine": "ルーティン",
    "typeTask": "タスク",
    "typePlan": "プラン",
    "participants": "参加者",
    "status": "ステータス",
    "dueDate": "期限",
    "noDueDate": "期限なし",
    "recurrence": "繰り返し",
    "scope": "スコープ",
    "calendar": "カレンダー",
    "location": "場所",
    "externalHydrationError": "エントリを読み込めませんでした。",
    "listItemHydrationError": "リスト項目をロードできませんでした。",
    "listItemNotFound": "エントリが見つかりません。",
    "entryNotFound": "エントリが見つかりません。",
    "entryLoadFailed": "エントリのロードに失敗しました。",
    "externalEntryLoading": "エントリーの詳細を読み込み中…",
    "externalEntryUnavailable": "エントリが見つかりません。",
    "externalEntryLoadFailed": "エントリのロードに失敗しました。"
  },
  "inspector": {
    "idleHint": "アイテムを選択して詳細を確認。",
    "loadIssue": "選択はできません"
  },
  "sharing": {
    "loadError": "イベントの可視性を読み込めませんでした。",
    "detail": "家族の可視性",
    "inherit": "カレンダーのデフォルト",
    "full": "詳細",
    "label": "ラベルと時間を表示する",
    "labelText": "ラベル (例: 仕事)",
    "providerPrivate": "Outlook のプライベート イベントとプライバシー チェックを待機しているイベントには、[予定あり] とその時間のみが表示されます。",
    "identityWarning": "Outlook がイベントを再作成または移動すると、個々の選択が失われ、新しい予定表のデフォルトが適用される場合があります。デフォルトで完全な詳細が表示される場合、元の詳細が表示される可能性があります。機密性の高いイベントの場合は、縮小されたカレンダーのデフォルトを使用します。",
    "saveError": "可視性を保存できませんでした。もう一度試してください。",
    "saving": "保存中…",
    "save": "可視性を保存"
  },
  "household": "家庭"
} as const;
