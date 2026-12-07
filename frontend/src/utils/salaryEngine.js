import { getCnHolidayInfo } from './cnHolidays.js'

export const BEIJING_OFFSET_MS = 8 * 3600 * 1000
export const LOCAL_STORAGE_KEY = 'salary_tracker_pro_v5_config'
export const LEGACY_STORAGE_KEY = 'salary_tracker_pro_v4_config'
export const DAY_NAMES = ['周日', '周一', '周二', '周三', '周四', '周五', '周六']
export const DISPLAY_WEEK_ORDER = [1, 2, 3, 4, 5, 6, 0]

export const SCHEDULE_PRESETS = [
  {
    id: 'double_95',
    name: '朝九晚五双休',
    desc: '周一到周五 09:00-12:00 / 13:30-17:30，周末双休',
    bigSmallMode: 'disabled',
    payMode: 'monthly',
    monthlySalary: 8000,
    monthlyCalcRule: 'legal_2175',
    schedules: {
      1: [{ start: '09:00', end: '12:00' }, { start: '13:30', end: '17:30' }],
      2: [{ start: '09:00', end: '12:00' }, { start: '13:30', end: '17:30' }],
      3: [{ start: '09:00', end: '12:00' }, { start: '13:30', end: '17:30' }],
      4: [{ start: '09:00', end: '12:00' }, { start: '13:30', end: '17:30' }],
      5: [{ start: '09:00', end: '12:00' }, { start: '13:30', end: '17:30' }],
      6: [],
      0: []
    }
  },
  {
    id: 'big_small_standard',
    name: '标准大小周通班',
    desc: '大小周隔周周六上班，平日早9晚6',
    bigSmallMode: 'enabled',
    payMode: 'monthly',
    monthlySalary: 7000,
    monthlyCalcRule: 'actual_workdays',
    schedules: {
      1: [{ start: '09:00', end: '11:50' }, { start: '13:20', end: '18:00' }],
      2: [{ start: '09:00', end: '11:50' }, { start: '13:20', end: '18:00' }],
      3: [{ start: '09:00', end: '11:50' }, { start: '13:20', end: '18:00' }],
      4: [{ start: '09:00', end: '11:50' }, { start: '13:20', end: '18:00' }],
      5: [{ start: '09:00', end: '11:50' }, { start: '13:20', end: '18:00' }],
      6: [{ start: '09:30', end: '11:50' }, { start: '13:20', end: '18:00' }],
      0: []
    }
  },
  {
    id: 'hustle_995',
    name: '995 奋斗加班版',
    desc: '周一到周五 09:00-21:00，周末双休',
    bigSmallMode: 'disabled',
    payMode: 'monthly',
    monthlySalary: 12000,
    monthlyCalcRule: 'actual_workdays',
    schedules: {
      1: [{ start: '09:00', end: '12:00' }, { start: '13:30', end: '18:00' }, { start: '19:00', end: '21:00' }],
      2: [{ start: '09:00', end: '12:00' }, { start: '13:30', end: '18:00' }, { start: '19:00', end: '21:00' }],
      3: [{ start: '09:00', end: '12:00' }, { start: '13:30', end: '18:00' }, { start: '19:00', end: '21:00' }],
      4: [{ start: '09:00', end: '12:00' }, { start: '13:30', end: '18:00' }, { start: '19:00', end: '21:00' }],
      5: [{ start: '09:00', end: '12:00' }, { start: '13:30', end: '18:00' }, { start: '19:00', end: '21:00' }],
      6: [],
      0: []
    }
  },
  {
    id: 'intern_daily',
    name: '按天日薪实习版',
    desc: '170元/天基准排班（含周一三四晚加班及大周）',
    bigSmallMode: 'enabled',
    payMode: 'daily',
    dailyWage: 170,
    dailyCalcRule: 'daily_fixed',
    schedules: {
      1: [{ start: '09:00', end: '11:50' }, { start: '13:20', end: '18:00' }, { start: '19:00', end: '20:30' }],
      2: [{ start: '09:00', end: '11:50' }, { start: '13:20', end: '18:00' }],
      3: [{ start: '09:00', end: '11:50' }, { start: '13:20', end: '18:00' }, { start: '19:00', end: '20:30' }],
      4: [{ start: '09:00', end: '11:50' }, { start: '13:20', end: '18:00' }, { start: '19:00', end: '20:30' }],
      5: [{ start: '09:00', end: '11:50' }, { start: '13:20', end: '18:00' }],
      6: [{ start: '09:30', end: '11:50' }, { start: '13:20', end: '18:00' }],
      0: []
    }
  }
]

export function pad2(n) { return String(n).padStart(2, '0') }
export function pad3(n) { return String(n).padStart(3, '0') }

export function formatFen(val) {
  return (Math.round((Number(val || 0) + Number.EPSILON) * 100) / 100).toFixed(2)
}

export function formatDurationMs(ms, withMs = false) {
  const clamped = Math.max(0, Math.floor(ms))
  const h = Math.floor(clamped / 3600000)
  const m = Math.floor((clamped % 3600000) / 60000)
  const s = Math.floor((clamped % 60000) / 1000)
  const rem = clamped % 1000
  return withMs ? `${pad2(h)}:${pad2(m)}:${pad2(s)}.${pad3(rem)}` : `${pad2(h)}:${pad2(m)}:${pad2(s)}`
}

export function getBeijingParts(utcMs) {
  const d = new Date(utcMs + BEIJING_OFFSET_MS)
  return {
    year: d.getUTCFullYear(),
    month: d.getUTCMonth() + 1,
    day: d.getUTCDate(),
    weekday: d.getUTCDay(),
    hour: d.getUTCHours(),
    minute: d.getUTCMinutes(),
    second: d.getUTCSeconds(),
    ms: d.getUTCMilliseconds()
  }
}

export function formatDateKey(y, m, d) {
  return `${y}-${pad2(m)}-${pad2(d)}`
}

export function getWeekdayOfDate(y, m, d) {
  return new Date(Date.UTC(y, m - 1, d)).getUTCDay()
}

export function getWeekMondayKey(y, m, d) {
  const wd = getWeekdayOfDate(y, m, d)
  const diff = wd === 0 ? -6 : 1 - wd
  const dt = new Date(Date.UTC(y, m - 1, d + diff))
  return formatDateKey(dt.getUTCFullYear(), dt.getUTCMonth() + 1, dt.getUTCDate())
}

export function diffWeeksBetweenMondays(keyA, keyB) {
  const [ya, ma, da] = keyA.split('-').map(Number)
  const [yb, mb, db] = keyB.split('-').map(Number)
  return Math.round((Date.UTC(yb, mb - 1, db) - Date.UTC(ya, ma - 1, da)) / (7 * 86400000))
}

export function isBigWeekForConfig(cfg, y, m, d) {
  if (!cfg) return false
  if (cfg.bigSmallMode === 'every_sat') return true
  if (cfg.bigSmallMode === 'disabled') return false
  const monday = getWeekMondayKey(y, m, d)
  return Math.abs(diffWeeksBetweenMondays(cfg.bigWeekAnchorMonday, monday)) % 2 === 0
}

export function parseTimeToMs(str) {
  if (!str || !str.includes(':')) return null
  const [h, m] = str.split(':').map(Number)
  if (Number.isNaN(h) || Number.isNaN(m)) return null
  return (h * 3600 + m * 60) * 1000
}

export function getTotalMs(slots) {
  return (slots || []).reduce((sum, s) => sum + (s.endMs - s.startMs), 0)
}

export function getScheduleHours(cfg, wd) {
  const raw = (cfg?.schedules?.[wd] || [])
    .map(s => ({ startMs: parseTimeToMs(s.start), endMs: parseTimeToMs(s.end) }))
    .filter(s => s.startMs !== null && s.endMs !== null && s.endMs > s.startMs)
  return getTotalMs(raw) / 3600000
}

export function getEffectiveSlotsWithConfig(cfg, y, m, d) {
  if (!cfg) return { isWorkDay: false, slots: [], reason: '加载中', wageMultiplier: 0, isPaidLeave: false }
  const key = formatDateKey(y, m, d)
  const wd = getWeekdayOfDate(y, m, d)
  const override = cfg.dayOverrides?.[key]
  const defaultWorkSlots = [{ start: '09:00', end: '11:50' }, { start: '13:20', end: '18:00' }]

  let rawSlots = (cfg.schedules?.[wd] || []).filter(s => {
    const st = parseTimeToMs(s.start)
    const en = parseTimeToMs(s.end)
    return st !== null && en !== null && en > st
  })

  const holidayInfo = cfg.holidayAutoEnabled !== false ? getCnHolidayInfo(key) : { type: null, name: '' }
  let reason = ''
  let isWorkDay = false
  let wageMultiplier = 1
  let isPaidLeave = false

  if (override === 'off') {
    return { isWorkDay: false, slots: [], reason: '请假扣薪', wageMultiplier: 0, isPaidLeave: false }
  } else if (override === 'paid_leave') {
    isWorkDay = true
    isPaidLeave = true
    wageMultiplier = 1
    reason = '带薪年假'
    if (rawSlots.length === 0) rawSlots = defaultWorkSlots
  } else if (override === 'ot_15') {
    isWorkDay = true
    wageMultiplier = 1.5
    reason = '1.5倍加班'
    if (rawSlots.length === 0) rawSlots = defaultWorkSlots
  } else if (override === 'ot_20') {
    isWorkDay = true
    wageMultiplier = 2.0
    reason = '2倍加班'
    if (rawSlots.length === 0) rawSlots = defaultWorkSlots
  } else if (override === 'work') {
    isWorkDay = true
    wageMultiplier = 1
    reason = '补班/加班'
    if (rawSlots.length === 0) rawSlots = defaultWorkSlots
  } else if (holidayInfo.type === 'holiday') {
    return { isWorkDay: false, slots: [], reason: holidayInfo.name, wageMultiplier: 0, isPaidLeave: false }
  } else if (holidayInfo.type === 'makeup') {
    isWorkDay = true
    wageMultiplier = 1
    reason = holidayInfo.name
    if (rawSlots.length === 0) rawSlots = defaultWorkSlots
  } else if (wd === 6 && !isBigWeekForConfig(cfg, y, m, d)) {
    return { isWorkDay: false, slots: [], reason: '小周休息', wageMultiplier: 0, isPaidLeave: false }
  } else if (rawSlots.length === 0) {
    return { isWorkDay: false, slots: [], reason: '休息日', wageMultiplier: 0, isPaidLeave: false }
  } else {
    isWorkDay = true
    const rawHrs = rawSlots.reduce((sum, s) => sum + (parseTimeToMs(s.end) - parseTimeToMs(s.start)), 0) / 3600000
    reason = wd === 6 ? '大周周六' : (rawHrs > 7.6 ? '加班日' : '正常班')
  }

  const slots = rawSlots
    .map(s => ({ startStr: s.start, endStr: s.end, startMs: parseTimeToMs(s.start), endMs: parseTimeToMs(s.end) }))
    .sort((a, b) => a.startMs - b.startMs)

  return { isWorkDay, slots, reason, wageMultiplier, isPaidLeave }
}

export function getMonthStandardWorkDays(cfg, year, month) {
  if (!cfg) return 22
  const daysInMonth = new Date(Date.UTC(year, month, 0)).getUTCDate()
  let count = 0
  for (let d = 1; d <= daysInMonth; d++) {
    const wd = getWeekdayOfDate(year, month, d)
    const rawSlots = (cfg.schedules?.[wd] || []).filter(s => {
      const st = parseTimeToMs(s.start)
      const en = parseTimeToMs(s.end)
      return st !== null && en !== null && en > st
    })
    if (wd === 6 && !isBigWeekForConfig(cfg, year, month, d)) continue
    if (rawSlots.length > 0) count++
  }
  return Math.max(1, count)
}

export function getMonthTotalWorkDays(cfg, year, month) {
  if (!cfg) return 22
  const daysInMonth = new Date(Date.UTC(year, month, 0)).getUTCDate()
  let count = 0
  for (let d = 1; d <= daysInMonth; d++) {
    if (getEffectiveSlotsWithConfig(cfg, year, month, d).isWorkDay) count++
  }
  return Math.max(0, count)
}

export function getEffectiveBaseDailyWage(cfg, monthStdDays) {
  if (!cfg) return 0
  if (cfg.payMode === 'monthly') {
    const monthly = Number(cfg.monthlySalary || 0)
    if (cfg.monthlyCalcRule === 'legal_2175') return monthly / 21.75
    if (cfg.monthlyCalcRule === 'custom_days') return monthly / Math.max(1, Number(cfg.customMonthDays || 22))
    return monthly / Math.max(1, monthStdDays)
  }
  return Number(cfg.dailyWage || 0)
}

export function getDayBaseTargetWage(cfg, totalMs, baseDaily) {
  if (!cfg || totalMs <= 0) return 0
  if (cfg.payMode === 'daily' && cfg.dailyCalcRule === 'hourly_rate') {
    return baseDaily * (totalMs / (7.5 * 3600000))
  }
  return baseDaily
}

export function getDateCheckInBonus(cfg, dateKey) {
  const rec = cfg?.checkInRecords?.[dateKey]
  return rec && rec.checkedIn ? Number(rec.bonusAmount ?? cfg?.checkInBonus ?? 20) : 0
}

export function getDailyMealAllowance(cfg, monthStdDays) {
  if (!cfg) return 0
  const amt = Number(cfg.mealAllowanceAmount || 0)
  if (amt <= 0) return 0
  return cfg.mealAllowanceMode === 'monthly' ? amt / Math.max(1, monthStdDays) : amt
}

export function getDailyInternSubsidy(cfg, monthStdDays) {
  if (!cfg) return 0
  const amt = Number(cfg.internSubsidyAmount || 0)
  if (amt <= 0) return 0
  return cfg.internSubsidyMode === 'monthly' ? amt / Math.max(1, monthStdDays) : amt
}

export function computeTodayProgress(slots, nowMs) {
  let elapsedMs = 0
  let inWorkNow = false
  let currentSlotIndex = -1
  let nextEventMs = null
  let nextEventLabel = ''

  for (let i = 0; i < slots.length; i++) {
    const s = slots[i]
    if (nowMs >= s.endMs) {
      elapsedMs += s.endMs - s.startMs
    } else if (nowMs >= s.startMs && nowMs < s.endMs) {
      elapsedMs += nowMs - s.startMs
      inWorkNow = true
      currentSlotIndex = i
      nextEventMs = s.endMs - nowMs
      nextEventLabel = i === slots.length - 1 ? '距离今日下班还有' : '距离本段休息还有'
      break
    } else {
      if (nextEventMs === null) {
        nextEventMs = s.startMs - nowMs
        nextEventLabel = i === 0 ? '距离今日上班还有' : '休息中 · 距离下段上班还有'
      }
      break
    }
  }

  const totalMs = getTotalMs(slots)
  let statusText = '今日休息'
  if (totalMs > 0) {
    if (inWorkNow) statusText = '正在挣钱中'
    else if (nowMs < slots[0].startMs) statusText = '尚未上班'
    else if (nowMs >= slots[slots.length - 1].endMs) statusText = '今日已下班'
    else statusText = '午休 / 间休中'
  }
  return { elapsedMs, totalMs, inWorkNow, currentSlotIndex, nextEventMs, nextEventLabel, statusText }
}

export function computeMonthSummary(cfg, bjParts, todayState) {
  const daysInMonth = new Date(Date.UTC(bjParts.year, bjParts.month, 0)).getUTCDate()
  const monthStdDays = getMonthStandardWorkDays(cfg, bjParts.year, bjParts.month)
  const totalWorkDays = getMonthTotalWorkDays(cfg, bjParts.year, bjParts.month)
  const baseDaily = getEffectiveBaseDailyWage(cfg, monthStdDays)
  const dailyMeal = getDailyMealAllowance(cfg, monthStdDays)
  const dailyIntern = getDailyInternSubsidy(cfg, monthStdDays)

  let completedBase = 0
  let completedMeal = 0
  let completedIntern = 0
  let completedBonus = 0
  let completedDays = 0
  let completedMs = 0
  let projectedTotal = 0
  let todayOrdinal = 0

  for (let d = 1; d <= daysInMonth; d++) {
    const key = formatDateKey(bjParts.year, bjParts.month, d)
    const info = getEffectiveSlotsWithConfig(cfg, bjParts.year, bjParts.month, d)
    const dMs = getTotalMs(info.slots)
    const dBonus = info.isWorkDay ? getDateCheckInBonus(cfg, key) : 0
    const dBase = info.isWorkDay ? getDayBaseTargetWage(cfg, dMs, baseDaily) * Number(info.wageMultiplier ?? 1) : 0

    if (info.isWorkDay) projectedTotal += dBase + dBonus + dailyMeal + dailyIntern
    if (d < bjParts.day && info.isWorkDay) {
      completedDays++
      completedBase += dBase
      completedBonus += dBonus
      completedMeal += dailyMeal
      completedIntern += dailyIntern
      completedMs += dMs
    } else if (d === bjParts.day) {
      todayOrdinal = info.isWorkDay ? completedDays + 1 : completedDays
    }
  }

  const ratio = todayState.todayRatio
  const baseEarnedNow = completedBase + todayState.todayBaseTargetWage * ratio
  const mealEarnedNow = completedMeal + todayState.todayMealAllowance * ratio
  const internEarnedNow = completedIntern + todayState.todayInternSubsidy * ratio
  const earnedCheckInBonus = completedBonus + (todayState.todayInfo.isWorkDay ? todayState.todayBonus : 0)
  const adj = Number(cfg?.monthAdjustment || 0)

  return {
    completedDays,
    workedDaysDisplay: todayState.todayInfo.isWorkDay ? `${completedDays + 1} / ${totalWorkDays}` : `${completedDays} / ${totalWorkDays}`,
    earnedNow: baseEarnedNow + mealEarnedNow + internEarnedNow + earnedCheckInBonus + adj,
    projectedTotal: projectedTotal + adj,
    baseEarnedNow,
    mealEarnedNow,
    internEarnedNow,
    earnedCheckInBonus,
    workedHoursNow: (completedMs + todayState.todayProgress.elapsedMs) / 3600000,
    todayOrdinal
  }
}

export function computeCalendarDays(cfg, bjParts) {
  const { year, month, day } = bjParts
  const daysInMonth = new Date(Date.UTC(year, month, 0)).getUTCDate()
  const monthStdDays = getMonthStandardWorkDays(cfg, year, month)
  const baseDaily = getEffectiveBaseDailyWage(cfg, monthStdDays)
  const dailyMeal = getDailyMealAllowance(cfg, monthStdDays)
  const dailyIntern = getDailyInternSubsidy(cfg, monthStdDays)
  const list = []

  for (let d = 1; d <= daysInMonth; d++) {
    const dateKey = formatDateKey(year, month, d)
    const info = getEffectiveSlotsWithConfig(cfg, year, month, d)
    const totalMs = getTotalMs(info.slots)
    const bonus = info.isWorkDay ? getDateCheckInBonus(cfg, dateKey) : 0
    const baseWage = info.isWorkDay ? getDayBaseTargetWage(cfg, totalMs, baseDaily) * Number(info.wageMultiplier ?? 1) : 0
    const dayTotal = info.isWorkDay ? baseWage + bonus + dailyMeal + dailyIntern : 0
    const ov = cfg?.dayOverrides?.[dateKey] || ''
    list.push({
      day: d,
      dateKey,
      isWorkDay: info.isWorkDay,
      hours: totalMs / 3600000,
      reason: info.reason,
      dayTotal,
      checkedIn: bonus > 0,
      hasOverride: Boolean(ov),
      overrideKey: ov,
      isToday: d === day,
      isFuture: d > day
    })
  }
  return list
}

export function computePaydayCountdown(cfg, bjParts) {
  const targetDay = Math.max(1, Math.min(31, Number(cfg?.paydayDay || 15)))
  const daysThisMonth = new Date(Date.UTC(bjParts.year, bjParts.month, 0)).getUTCDate()
  const payThis = Math.min(targetDay, daysThisMonth)

  if (bjParts.day === payThis) {
    return { days: 0, text: '🎉 今天就是发薪日！', isToday: true }
  }
  if (bjParts.day < payThis) {
    const diff = payThis - bjParts.day
    return { days: diff, text: `距发薪日还有 ${diff} 天（每月 ${targetDay} 日）`, isToday: false }
  }
  const nextMonthFirst = new Date(Date.UTC(bjParts.year, bjParts.month, 1))
  const ny = nextMonthFirst.getUTCFullYear()
  const nm = nextMonthFirst.getUTCMonth() + 1
  const daysNextMonth = new Date(Date.UTC(ny, nm, 0)).getUTCDate()
  const payNext = Math.min(targetDay, daysNextMonth)
  const diff = Math.round((Date.UTC(ny, nm - 1, payNext) - Date.UTC(bjParts.year, bjParts.month - 1, bjParts.day)) / 86400000)
  return { days: diff, text: `距发薪日还有 ${diff} 天（每月 ${targetDay} 日）`, isToday: false }
}

export function fillPastMonthCheckIns(cfg, referenceUtcMs = Date.now()) {
  const b = getBeijingParts(referenceUtcMs)
  const bonus = Number(cfg.checkInBonus || 20)
  for (let d = 1; d < b.day; d++) {
    const info = getEffectiveSlotsWithConfig(cfg, b.year, b.month, d)
    if (info.isWorkDay) {
      const key = formatDateKey(b.year, b.month, d)
      if (!cfg.checkInRecords[key]) {
        cfg.checkInRecords[key] = { checkedIn: true, bonusAmount: bonus, checkInTime: `${key} 09:00:00` }
      }
    }
  }
}

export function applySchedulePreset(cfg, presetId) {
  const preset = SCHEDULE_PRESETS.find(p => p.id === presetId)
  if (!preset || !cfg) return null
  cfg.bigSmallMode = preset.bigSmallMode
  cfg.payMode = preset.payMode
  if (typeof preset.monthlySalary === 'number') cfg.monthlySalary = preset.monthlySalary
  if (preset.monthlyCalcRule) cfg.monthlyCalcRule = preset.monthlyCalcRule
  if (typeof preset.dailyWage === 'number') cfg.dailyWage = preset.dailyWage
  if (preset.dailyCalcRule) cfg.dailyCalcRule = preset.dailyCalcRule
  cfg.schedules = JSON.parse(JSON.stringify(preset.schedules))
  return preset
}

export function createDefaultConfig(referenceUtcMs = Date.now()) {
  const b = getBeijingParts(referenceUtcMs)
  const cfg = {
    payMode: 'daily',
    dailyWage: 170,
    dailyCalcRule: 'daily_fixed',
    monthlySalary: 5500,
    monthlyCalcRule: 'actual_workdays',
    customMonthDays: 22,
    bigSmallMode: 'enabled',
    bigWeekAnchorMonday: getWeekMondayKey(b.year, b.month, b.day),
    monthAdjustment: 0,
    mealAllowanceMode: 'daily',
    mealAllowanceAmount: 0,
    internSubsidyMode: 'monthly',
    internSubsidyAmount: 0,
    checkInBonus: 20,
    weatherCity: '北京',
    weatherLat: 39.9042,
    weatherLon: 116.4074,
    customDailyIncentives: [],
    customMonthlyIncentives: [],
    soundEnabled: true,
    privacyMode: false,
    ecoMode: false,
    motivationCollapsed: false,
    holidayAutoEnabled: true,
    offWorkSummaryEnabled: true,
    hydrateReminderMin: 60,
    paydayDay: 15,
    extraTransactions: [],
    budgetConfig: {
      useLiveIncome: true,
      manualMonthlyIncome: 7000,
      targetMonthlySaving: 2500,
      expenses: [
        { id: 'exp_rent', name: '房租住宿', icon: '🏠', amount: 2000, color: '#38bdf8' },
        { id: 'exp_traffic', name: '交通出行', icon: '🚇', amount: 500, color: '#a78bfa' },
        { id: 'exp_life', name: '日常餐饮生活费', icon: '🍜', amount: 2000, color: '#fb923c' },
        { id: 'exp_other', name: '休闲购物备用', icon: '🛍️', amount: 0, color: '#f472b6' }
      ]
    },
    monthlyLedgers: [],
    savingsPlans: [
      { id: 'plan_eu', name: '攒够 1w 去欧洲旅游', icon: '✈️', targetAmount: 10000, savedAmount: 2500, celebrated: false },
      { id: 'plan_eye', name: '做近视激光手术摘掉眼镜', icon: '👓', targetAmount: 15000, savedAmount: 1500, celebrated: false },
      { id: 'plan_trip', name: '国内治愈海边短途旅游', icon: '🚄', targetAmount: 2000, savedAmount: 800, celebrated: false }
    ],
    customWallpaperUrls: [],
    dialLayout: {
      customPositioned: false,
      presetMode: 'classic',
      salaryDial: { leftPct: 4, topPct: 14, scale: 1 },
      offWorkDial: { leftPct: 66, topPct: 14, scale: 1 }
    },
    schedules: {
      1: [{ start: '09:00', end: '11:50' }, { start: '13:20', end: '18:00' }, { start: '19:00', end: '20:30' }],
      2: [{ start: '09:00', end: '11:50' }, { start: '13:20', end: '18:00' }],
      3: [{ start: '09:00', end: '11:50' }, { start: '13:20', end: '18:00' }, { start: '19:00', end: '20:30' }],
      4: [{ start: '09:00', end: '11:50' }, { start: '13:20', end: '18:00' }, { start: '19:00', end: '20:30' }],
      5: [{ start: '09:00', end: '11:50' }, { start: '13:20', end: '18:00' }],
      6: [{ start: '09:30', end: '11:50' }, { start: '13:20', end: '18:00' }],
      0: []
    },
    dayOverrides: {},
    checkInRecords: {},
    skinConfig: {
      skinId: 'maltese',
      styleId: 'tech',
      carouselEnabled: true,
      carouselIntervalSec: 60,
      cardOpacity: 0.44,
      bgOverlayOpacity: 0,
      componentOpacity: 1,
      glassBlur: 14,
      navOpacity: null,
      dialOpacity: null,
      motivationOpacity: null,
      selectedWallpaperIndex: 0,
      favoriteWallpapers: []
    }
  }
  fillPastMonthCheckIns(cfg, referenceUtcMs)
  return cfg
}

function clampNum(val, min, max, fallback) {
  if (val === null || val === undefined || val === '') return fallback
  const num = Number(val)
  if (!Number.isFinite(num)) return fallback
  return Math.min(max, Math.max(min, num))
}

function clampNullable(val, min, max) {
  if (val === null || val === undefined || val === '') return null
  const num = Number(val)
  if (!Number.isFinite(num)) return null
  return Math.min(max, Math.max(min, num))
}

export function mergeWithDefaults(parsed, referenceUtcMs = Date.now()) {
  const def = createDefaultConfig(referenceUtcMs)
  const safe = parsed && typeof parsed === 'object' ? parsed : {}
  const rawSc = safe.skinConfig && typeof safe.skinConfig === 'object' ? safe.skinConfig : {}
  return {
    ...def,
    ...safe,
    schedules: { ...def.schedules, ...(safe.schedules || {}) },
    dayOverrides: safe.dayOverrides || {},
    checkInRecords: safe.checkInRecords || {},
    skinConfig: {
      ...def.skinConfig,
      ...rawSc,
      carouselIntervalSec: Number(rawSc.carouselIntervalSec || 0) <= 10 ? 60 : Number(rawSc.carouselIntervalSec),
      cardOpacity: clampNum(rawSc.cardOpacity, 0, 1, def.skinConfig.cardOpacity),
      bgOverlayOpacity: clampNum(rawSc.bgOverlayOpacity, 0, 0.6, def.skinConfig.bgOverlayOpacity),
      componentOpacity: clampNum(rawSc.componentOpacity, 0.15, 1, def.skinConfig.componentOpacity),
      glassBlur: Math.round(clampNum(rawSc.glassBlur, 0, 24, def.skinConfig.glassBlur)),
      navOpacity: clampNullable(rawSc.navOpacity, 0.15, 1),
      dialOpacity: clampNullable(rawSc.dialOpacity, 0.15, 1),
      motivationOpacity: clampNullable(rawSc.motivationOpacity, 0.15, 1),
      favoriteWallpapers: Array.isArray(rawSc.favoriteWallpapers) ? rawSc.favoriteWallpapers : []
    },
    motivationCollapsed: Boolean(safe.motivationCollapsed),
    budgetConfig: {
      ...def.budgetConfig,
      ...(safe.budgetConfig || {}),
      expenses: safe.budgetConfig?.expenses || def.budgetConfig.expenses
    },
    monthlyLedgers: safe.monthlyLedgers || def.monthlyLedgers,
    savingsPlans: safe.savingsPlans || def.savingsPlans,
    extraTransactions: safe.extraTransactions || [],
    customWallpaperUrls: safe.customWallpaperUrls || [],
    dialLayout: {
      customPositioned: Boolean(safe.dialLayout?.customPositioned),
      presetMode: safe.dialLayout?.presetMode || 'classic',
      salaryDial: { ...def.dialLayout.salaryDial, ...(safe.dialLayout?.salaryDial || {}) },
      offWorkDial: { ...def.dialLayout.offWorkDial, ...(safe.dialLayout?.offWorkDial || {}) }
    }
  }
}
