export default {
  "googleCalendarPartial": "{{account}} 的 Google 日历尚未更新，日程可能不完整。",
  "calendarLastRefresh": "上次成功更新时间：{{time}}。",
  "calendarConnections": "日历连接",
  "outlookExpired": "Outlook 需要重新连接。在此之前，其事件不会更新。",
  "outlookReconnect": "重新连接",
  "addFor": "为 {{name}} 添加，{{date}}",
  "pausedRoutines": "已暂停的例行事项 ({{count}})",
  "timelineNotes": {
    "title": "日程备注",
    "add": "添加备注",
    "text": "备注",
    "save": "保存备注",
    "cancel": "取消",
    "saveFailed": "无法保存备注。",
    "loadFailed": "无法加载备注。",
    "retry": "重试"
  },
  "nav": {
    "back": "返回",
    "prevDay": "前一天",
    "nextDay": "后一天",
    "prevWeek": "上一周",
    "nextWeek": "下一周",
    "prevMonth": "上一月",
    "nextMonth": "下一月",
    "today": "今天"
  },
  "views": {
    "day": "日",
    "week": "周",
    "month": "月"
  },
  "day": {
    "backlog": "待办事项",
    "timeline": "时间轴",
    "nothingScheduled": "--- 没有安排 ---",
    "noBacklogItems": "没有未安排的事项",
    "completedSection": "已完成",
    "allDay": "全天",
    "overdue": "已逾期",
    "unscheduled": "未安排",
    "summary": {
      "overdue": "{{count}} 逾期",
      "untimed": "{{count}} 未安排",
      "timed": "{{count}} 定时",
      "done": "{{count}} 完成"
    },
    "timed": "预定",
    "drillIn": "开放日景观"
  },
  "week": {
    "title": "周",
    "empty": "本周没有安排",
    "dayStrip": "工作日"
  },
  "month": {
    "title": "月",
    "empty": "本月没有安排"
  },
  "loading": "加载中…",
  "error": "无法加载日程。",
  "shared": {
    "label": "共享"
  },
  "memberNotFound": "未找到成员。",
  "addEntry": "添加条目",
  "dateCard": {
    "today": "今天"
  },
  "item": {
    "typeListItem": "清单项目",
    "checked": "已勾选",
    "unchecked": "未勾选",
    "listName": "清单",
    "itemArea": "领域",
    "targetMember": "对象",
    "timeSummary": "时间",
    "note": "备注",
    "openInLists": "在清单中打开",
    "openLinkedList": "打开 {{name}}，剩余 {{count}}",
    "edit": "编辑",
    "openInProvider": "在 Outlook 中打开",
    "externalCalendar": "外部日历",
    "importedReadOnly": "已导入 · 只读",
    "readOnly": "只读",
    "typeRoutine": "日常事务",
    "typeTask": "任务",
    "typePlan": "计划",
    "participants": "参与者",
    "status": "状态",
    "dueDate": "截止日期",
    "noDueDate": "无截止日期",
    "recurrence": "重复",
    "scope": "范围",
    "calendar": "日历",
    "location": "地点",
    "externalHydrationError": "无法加载条目。",
    "listItemHydrationError": "无法加载列表项。",
    "listItemNotFound": "未找到条目。",
    "entryNotFound": "未找到条目。",
    "entryLoadFailed": "无法加载条目。",
    "externalEntryLoading": "正在加载条目详细信息...",
    "externalEntryUnavailable": "未找到条目。",
    "externalEntryLoadFailed": "无法加载条目。"
  },
  "inspector": {
    "idleHint": "选择一项以查看详情。",
    "loadIssue": "无法选择"
  },
  "sharing": {
    "loadError": "无法加载事件可见性。",
    "detail": "家庭能见度",
    "inherit": "日历默认值",
    "full": "详细信息",
    "label": "显示标签和时间",
    "labelText": "标签，例如“工作”",
    "providerPrivate": "Outlook 私人事件和等待隐私检查的事件仅显示“忙碌”及其时间。",
    "identityWarning": "如果 Outlook 重新创建或移动事件，则其单独的选择可能会丢失，并应用新的日历默认值。如果该默认显示完整详细信息，则原始详细信息可能会变得可见。对于敏感事件，请使用简化的日历默认值。",
    "saveError": "无法保存可见性。请再试一次。",
    "saving": "正在保存...",
    "save": "保存可见性"
  },
  "household": "家庭"
} as const;
