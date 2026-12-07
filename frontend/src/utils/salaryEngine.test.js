import test from 'node:test'
import assert from 'node:assert/strict'
import {
  createDefaultConfig,
  mergeWithDefaults,
  isBigWeekForConfig,
  getEffectiveSlotsWithConfig,
  getMonthStandardWorkDays,
  getEffectiveBaseDailyWage,
  getDayBaseTargetWage,
  computeTodayProgress,
  computeMonthSummary,
  computePaydayCountdown,
  applySchedulePreset,
  parseTimeToMs,
  getTotalMs
} from './salaryEngine.js'

test('1. 默认配置与老版本 8 秒轮播迁移及新增字段兜底', () => {
  const merged = mergeWithDefaults({
    skinConfig: { carouselIntervalSec: 8, skinId: 'beauty_all' },
    dialLayout: { customPositioned: true }
  })
  assert.equal(merged.skinConfig.carouselIntervalSec, 60)
  assert.equal(merged.dialLayout.presetMode, 'classic')
  assert.deepEqual(merged.skinConfig.favoriteWallpapers, [])
  assert.equal(merged.motivationCollapsed, false)
})

test('2. 大小周隔周周六与单休/双休切换逻辑精确', () => {
  const cfg = createDefaultConfig()
  cfg.bigSmallMode = 'enabled'
  cfg.bigWeekAnchorMonday = '2026-03-02'

  // 2026-03-07 是锚点当周周六 -> 大周上班
  assert.equal(isBigWeekForConfig(cfg, 2026, 3, 7), true)
  assert.equal(getEffectiveSlotsWithConfig(cfg, 2026, 3, 7).isWorkDay, true)
  assert.equal(getEffectiveSlotsWithConfig(cfg, 2026, 3, 7).reason, '大周周六')

  // 2026-03-14 是隔周周六 -> 小周休息
  assert.equal(isBigWeekForConfig(cfg, 2026, 3, 14), false)
  assert.equal(getEffectiveSlotsWithConfig(cfg, 2026, 3, 14).isWorkDay, false)
  assert.equal(getEffectiveSlotsWithConfig(cfg, 2026, 3, 14).reason, '小周休息')
})

test('3. 共享唯一数据源中的 2026 与 2027 中国法定节假日及补班正确生效', () => {
  const cfg = createDefaultConfig()
  cfg.holidayAutoEnabled = true

  assert.equal(getEffectiveSlotsWithConfig(cfg, 2026, 10, 1).isWorkDay, false)
  assert.equal(getEffectiveSlotsWithConfig(cfg, 2026, 10, 1).reason, '国庆节')

  assert.equal(getEffectiveSlotsWithConfig(cfg, 2027, 2, 7).isWorkDay, false)
  assert.equal(getEffectiveSlotsWithConfig(cfg, 2027, 2, 7).reason, '春节初一')

  assert.equal(getEffectiveSlotsWithConfig(cfg, 2026, 10, 10).isWorkDay, true)
  assert.equal(getEffectiveSlotsWithConfig(cfg, 2026, 10, 10).reason, '国庆调休补班')
})

test('4. 单日 6 态覆盖（请假、带薪年假、1.5倍与2倍加班）优先于节假日', () => {
  const cfg = createDefaultConfig()
  cfg.dayOverrides = {
    '2026-10-01': 'ot_20',
    '2026-10-02': 'ot_15',
    '2026-10-08': 'off',
    '2026-10-09': 'paid_leave'
  }

  const d1 = getEffectiveSlotsWithConfig(cfg, 2026, 10, 1)
  assert.equal(d1.isWorkDay, true)
  assert.equal(d1.wageMultiplier, 2.0)

  const d2 = getEffectiveSlotsWithConfig(cfg, 2026, 10, 2)
  assert.equal(d2.wageMultiplier, 1.5)

  const d8 = getEffectiveSlotsWithConfig(cfg, 2026, 10, 8)
  assert.equal(d8.isWorkDay, false)
  assert.equal(d8.reason, '请假扣薪')

  const d9 = getEffectiveSlotsWithConfig(cfg, 2026, 10, 9)
  assert.equal(d9.isWorkDay, true)
  assert.equal(d9.isPaidLeave, true)
})

test('5. 月薪三种日薪折算模式与时薪倍率准确计算', () => {
  const cfg = createDefaultConfig()
  cfg.payMode = 'monthly'
  cfg.monthlySalary = 8700
  cfg.monthlyCalcRule = 'legal_2175'
  assert.equal(Math.round(getEffectiveBaseDailyWage(cfg, 22)), 400)

  cfg.monthlyCalcRule = 'custom_days'
  cfg.customMonthDays = 20
  assert.equal(getEffectiveBaseDailyWage(cfg, 22), 435)

  cfg.monthlyCalcRule = 'actual_workdays'
  assert.equal(getEffectiveBaseDailyWage(cfg, 24), 8700 / 24)

  // 日薪按 7.5 小时折算时薪，上 9 小时应是 1.2 倍基础日薪
  cfg.payMode = 'daily'
  cfg.dailyWage = 150
  cfg.dailyCalcRule = 'hourly_rate'
  assert.equal(Math.round(getDayBaseTargetWage(cfg, 9 * 3600000, 150)), 180)
})

test('6. 今日进度、工时累计与下班倒计时准确无误', () => {
  const slots = [
    { startStr: '09:00', endStr: '12:00', startMs: parseTimeToMs('09:00'), endMs: parseTimeToMs('12:00') },
    { startStr: '13:30', endStr: '18:00', startMs: parseTimeToMs('13:30'), endMs: parseTimeToMs('18:00') }
  ]
  assert.equal(getTotalMs(slots), 7.5 * 3600000)

  // 上午 10:30：已挣 1.5h，距离本段休息还有 1.5h
  const midMorning = computeTodayProgress(slots, parseTimeToMs('10:30'))
  assert.equal(midMorning.statusText, '正在挣钱中')
  assert.equal(midMorning.elapsedMs, 1.5 * 3600000)
  assert.equal(midMorning.nextEventLabel, '距离本段休息还有')

  // 午休 12:30：已挣 3h，等待 1h 后开始下午班
  const lunch = computeTodayProgress(slots, parseTimeToMs('12:30'))
  assert.equal(lunch.statusText, '午休 / 间休中')
  assert.equal(lunch.elapsedMs, 3 * 3600000)
  assert.equal(lunch.nextEventMs, 1 * 3600000)
})

test('7. 全月累计金额与餐补、实习补贴按月折算计算一致', () => {
  const cfg = createDefaultConfig()
  cfg.bigSmallMode = 'disabled'
  cfg.holidayAutoEnabled = false
  cfg.payMode = 'daily'
  cfg.dailyWage = 200
  cfg.mealAllowanceMode = 'daily'
  cfg.mealAllowanceAmount = 20
  cfg.internSubsidyMode = 'monthly'
  cfg.internSubsidyAmount = 0
  cfg.monthAdjustment = 100
  cfg.checkInRecords = { '2026-03-02': { checkedIn: true, bonusAmount: 20 } }

  const stdDays = getMonthStandardWorkDays(cfg, 2026, 3)
  assert.equal(stdDays, 22) // 2026年3月共22个周一~周五

  const summary = computeMonthSummary(
    cfg,
    { year: 2026, month: 3, day: 2 },
    {
      todayRatio: 0.5,
      todayBaseTargetWage: 200,
      todayMealAllowance: 20,
      todayInternSubsidy: 0,
      todayBonus: 20,
      todayInfo: { isWorkDay: true },
      todayProgress: { elapsedMs: 4 * 3600000 }
    }
  )
  // 3月2日是周一，当天半天赚 (200+20)*0.5 + 签到20 + 月调整100 = 230
  assert.equal(Math.round(summary.earnedNow), 230)
})

test('8. 发薪日跨月与月末 31 号遇到小月自动贴合月末', () => {
  const cfg = createDefaultConfig()
  cfg.paydayDay = 31

  // 2026年2月只有28天，因此2月28日当天就是发薪日
  const feb28 = computePaydayCountdown(cfg, { year: 2026, month: 2, day: 28 })
  assert.equal(feb28.isToday, true)

  // 2月20日距2月28日还有8天
  const feb20 = computePaydayCountdown(cfg, { year: 2026, month: 2, day: 20 })
  assert.equal(feb20.days, 8)
})

test('9. 一键薪资排班预设模板切换后可同步更改制度、双休与日/月薪字段', () => {
  const cfg = createDefaultConfig()
  const applied = applySchedulePreset(cfg, 'double_95')
  assert.equal(applied.name, '朝九晚五双休')
  assert.equal(cfg.bigSmallMode, 'disabled')
  assert.equal(cfg.payMode, 'monthly')
  assert.equal(cfg.schedules[6].length, 0)
})

test('10. 一键切换至按天日薪预设与日历列表生成完整校验', async () => {
  const { computeCalendarDays } = await import('./salaryEngine.js')
  const cfg = createDefaultConfig()
  const p = applySchedulePreset(cfg, 'intern_daily')
  assert.equal(p.name, '按天日薪实习版')
  assert.equal(cfg.payMode, 'daily')
  assert.equal(cfg.dailyWage, 170)

  const days = computeCalendarDays(cfg, { year: 2026, month: 3, day: 10 })
  assert.equal(days.length, 31)
  assert.equal(days[9].isToday, true)
  assert.equal(days[10].isFuture, true)
})

test('11. 组件透明度设置支持零值保留、旧配置兜底与越界安全裁剪', () => {
  const legacy = mergeWithDefaults({ skinConfig: { skinId: 'naiwa' } })
  assert.equal(legacy.skinConfig.componentOpacity, 1)
  assert.equal(legacy.skinConfig.glassBlur, 14)
  assert.equal(legacy.skinConfig.navOpacity, null)
  assert.equal(legacy.skinConfig.dialOpacity, null)
  assert.equal(legacy.skinConfig.motivationOpacity, null)

  const zeroKept = mergeWithDefaults({
    skinConfig: { cardOpacity: 0, bgOverlayOpacity: 0, glassBlur: 0, componentOpacity: 0.55, dialOpacity: 0.4 }
  })
  assert.equal(zeroKept.skinConfig.cardOpacity, 0)
  assert.equal(zeroKept.skinConfig.bgOverlayOpacity, 0)
  assert.equal(zeroKept.skinConfig.glassBlur, 0)
  assert.equal(zeroKept.skinConfig.componentOpacity, 0.55)
  assert.equal(zeroKept.skinConfig.dialOpacity, 0.4)
  assert.equal(zeroKept.skinConfig.navOpacity, null)

  const clamped = mergeWithDefaults({
    skinConfig: { cardOpacity: -1, bgOverlayOpacity: 2, glassBlur: 99, componentOpacity: 0.02, navOpacity: 0.01 }
  })
  assert.equal(clamped.skinConfig.cardOpacity, 0)
  assert.equal(clamped.skinConfig.bgOverlayOpacity, 0.6)
  assert.equal(clamped.skinConfig.glassBlur, 24)
  assert.equal(clamped.skinConfig.componentOpacity, 0.15)
  assert.equal(clamped.skinConfig.navOpacity, 0.15)
})
