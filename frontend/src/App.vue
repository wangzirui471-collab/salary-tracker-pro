<template>
  <!-- 动态多背景轮播层 -->
  <div class="bg-stage">
    <div
      class="bg-layer"
      :style="{
        backgroundImage: layerAUrl ? `url('${layerAUrl}')` : 'none',
        opacity: activeLayer === 'A' ? 1 : 0,
        transform: activeLayer === 'A' ? 'scale(1.02)' : 'scale(1)'
      }"
    ></div>
    <div
      class="bg-layer"
      :style="{
        backgroundImage: layerBUrl ? `url('${layerBUrl}')` : 'none',
        opacity: activeLayer === 'B' ? 1 : 0,
        transform: activeLayer === 'B' ? 'scale(1.02)' : 'scale(1)'
      }"
    ></div>
    <div class="bg-overlay"></div>
  </div>

  <!-- 工作日首次进入自动弹出的签到窗口 -->
  <div v-if="showCheckInModal" class="modal-mask" @click.self="showCheckInModal = false">
    <div class="modal-box">
      <div class="modal-emoji">¥</div>
      <div>
        <h2 style="font-size: 21px; margin-bottom: 6px;">工作日打卡签到领奖金</h2>
        <p class="hint">今天是工作日（{{ todayDateKey }}），签到即可在今日日薪上直接增加：</p>
      </div>
      <div class="modal-bonus">+{{ formatFen(config.checkInBonus || 20) }} 元</div>
      <p class="hint">
        签到后将立即计入今日目标日薪并参与毫秒级实时累计！
      </p>
      <div style="display: flex; gap: 10px; justify-content: center;">
        <button class="btn btn-accent" style="padding: 11px 26px; font-size: 15px;" @click="doCheckIn" :disabled="checkingIn">
          {{ checkingIn ? '签到中...' : '立即签到 +20 元' }}
        </button>
        <button class="btn" @click="showCheckInModal = false">稍后再说</button>
      </div>
    </div>
  </div>

  <div class="app-shell" :style="themeCssVars" v-if="loaded">
    <!-- 顶部栏 -->
    <header class="glass-card topbar">
      <div class="brand">
        <div class="brand-icon">¥</div>
        <div>
          <h1>实时工资看板 · {{ currentSkin?.name || '主题版' }}</h1>
          <p>
            {{ config.payMode === 'monthly' ? '月薪折算模式' : '日薪模式' }} ·
            毫秒级工时追踪 · 大小周排班 · 精确到分
          </p>
        </div>
      </div>

      <div class="topbar-right">
        <!-- 签到状态按钮 -->
        <button
          v-if="todayIsWorkDay && !checkedInToday"
          class="btn btn-accent"
          @click="showCheckInModal = true"
        >
          今日可签到 +20元
        </button>
        <span v-else-if="todayIsWorkDay && checkedInToday" class="tag tag-green" style="padding: 7px 12px; font-size: 12px;">
          ✓ 今日已签到 +{{ formatFen(todayBonus) }}元
        </span>
        <span v-else class="tag" style="padding: 7px 12px; font-size: 12px;">
          今日休息日（工作日可签到+20元）
        </span>

        <!-- 快捷切换背景与皮肤抽屉按钮 -->
        <button class="btn btn-sm" @click="nextWallpaper" title="切换下一张背景图">
          换张壁纸 ({{ currentWallpaperIndex + 1 }}/{{ currentWallpapers.length || 1 }})
        </button>
        <button class="btn btn-sm" @click="scrollToSection('skinSection')">
          皮肤中心
        </button>

        <div class="beijing-clock">
          <div class="clock-label">
            <span class="live-dot"></span>
            <span>实时北京时间（东八区）</span>
          </div>
          <div class="clock-value">
            {{ clockText }}<span class="clock-ms">.{{ clockMs }}</span>
          </div>
        </div>
      </div>
    </header>

    <!-- 核心数据看板 -->
    <section class="hero-grid">
      <!-- 今日实时 -->
      <div class="glass-card hero-today">
        <div class="card-header">
          <span class="card-title">今日已赚工资（{{ todayDayName }} · {{ todayInfo.reason }}）</span>
          <div style="display: flex; align-items: center; gap: 8px;">
            <button class="btn btn-sm" @click="jumpToPayMode(config.payMode === 'daily' ? 'monthly' : 'daily')">
              {{ config.payMode === 'daily' ? '切换到月薪模式 →' : '切换回日薪模式 →' }}
            </button>
            <span class="status-badge" :class="todayProgress.statusClass">{{ todayProgress.statusText }}</span>
          </div>
        </div>

        <div>
          <div class="money-main">
            <span class="currency">¥</span>
            <span class="money-number">{{ formatFen(todayEarned) }}</span>
            <span class="hint" style="font-family: 'JetBrains Mono', Consolas, monospace;">
              <template v-if="todayInfo.isWorkDay">
                今日目标 ¥{{ formatFen(todayTargetWageWithBonus) }}
                <template v-if="todayBonus > 0">
                  （基础 ¥{{ formatFen(todayBaseTargetWage) }} + 签到 ¥{{ formatFen(todayBonus) }}）
                </template>
              </template>
              <template v-else>今日休息</template>
            </span>
          </div>
        </div>

        <div class="progress-wrap">
          <div class="progress-meta">
            <span>今日工作进度：<strong>{{ (todayRatio * 100).toFixed(2) }}%</strong></span>
            <span>已工作：<strong style="font-family: 'JetBrains Mono', Consolas, monospace;">{{ formatDurationMs(todayProgress.elapsedMs, true) }}</strong></span>
          </div>
          <div class="progress-bar">
            <div class="progress-fill" :style="{ width: Math.min(100, todayRatio * 100) + '%' }"></div>
          </div>
        </div>

        <div class="stats-row">
          <div class="mini-stat">
            <div class="mini-stat-label">今日应上时长</div>
            <div class="mini-stat-value">{{ (todayProgress.totalMs / 3600000).toFixed(2) }} 小时</div>
          </div>
          <div class="mini-stat">
            <div class="mini-stat-label">当前每秒收益</div>
            <div class="mini-stat-value">¥{{ perSecondRate.toFixed(4) }}/秒</div>
          </div>
          <div class="mini-stat">
            <div class="mini-stat-label">下个节点倒计时</div>
            <div class="mini-stat-value">
              {{ todayProgress.nextEventMs !== null ? `${todayProgress.nextEventLabel} ${formatDurationMs(todayProgress.nextEventMs, false)}` : (todayInfo.isWorkDay ? '已下班' : '休息中') }}
            </div>
          </div>
        </div>

        <div>
          <div class="card-title" style="margin-bottom: 8px;">今日时段安排</div>
          <div class="segment-list">
            <span v-if="!todayInfo.isWorkDay || todayInfo.slots.length === 0" class="segment-pill">今日无工作时段</span>
            <span
              v-for="(s, idx) in todayInfo.slots"
              :key="idx"
              class="segment-pill"
              :class="{ done: nowMsOfDay >= s.endMs, active: idx === todayProgress.currentSlotIndex }"
            >
              {{ s.startStr }} - {{ s.endStr }}
            </span>
          </div>
        </div>
      </div>

      <!-- 本月累计 -->
      <div class="glass-card hero-month">
        <div class="card-header">
          <span class="card-title">{{ bj.year }}年{{ bj.month }}月 累计已赚总额</span>
          <span class="tag tag-accent">
            {{ todayInfo.isWorkDay ? `本月第 ${monthSummary.todayOrdinal} 个工作日` : `本月已出勤 ${monthSummary.completedDays} 个工作日` }}
          </span>
        </div>

        <div>
          <div class="money-main">
            <span class="currency" style="color: #6ee7b7;">¥</span>
            <span class="month-number">{{ formatFen(monthSummary.earnedNow) }}</span>
          </div>
          <p class="hint" style="margin-top: 6px;">
            含历史工作日、今日实时累计、签到奖金（¥{{ formatFen(monthSummary.totalCheckInBonus) }}）及补贴调整
          </p>
        </div>

        <div class="stats-row" style="grid-template-columns: 1fr 1fr;">
          <div class="mini-stat">
            <div class="mini-stat-label">本月已出勤 / 总工作日</div>
            <div class="mini-stat-value">{{ monthSummary.workedDaysDisplay }} 天</div>
          </div>
          <div class="mini-stat">
            <div class="mini-stat-label">本月预计总工薪</div>
            <div class="mini-stat-value">¥{{ formatFen(monthSummary.projectedTotal) }}</div>
          </div>
          <div class="mini-stat">
            <div class="mini-stat-label">本月累计工时</div>
            <div class="mini-stat-value">{{ monthSummary.workedHoursNow.toFixed(2) }} 小时</div>
          </div>
          <div class="mini-stat">
            <div class="mini-stat-label">平均等效时薪</div>
            <div class="mini-stat-value">¥{{ monthSummary.avgHourly.toFixed(2) }}/时</div>
          </div>
        </div>

        <div class="mini-stat" style="display: flex; justify-content: space-between; align-items: center; gap: 10px;">
          <div>
            <div class="mini-stat-label">额外补贴 / 扣款调整（元）</div>
            <div class="hint">可填全勤奖、餐补或请假扣款</div>
          </div>
          <input
            type="number"
            step="0.01"
            class="input"
            style="width: 115px; text-align: right;"
            v-model.number="config.monthAdjustment"
            @change="saveConfig"
          />
        </div>
      </div>
    </section>

    <!-- 中部：工资算法设置 + 本月出勤日历 -->
    <section class="two-col" id="salaryConfigSection">
      <!-- 左侧：日薪 / 月薪 + 排班自定义 -->
      <div class="glass-card">
        <div class="card-header" style="margin-bottom: 14px;">
          <div style="display: flex; align-items: center; gap: 12px; flex-wrap: wrap;">
            <strong style="font-size: 16px;">工资与排班设置</strong>
            <div class="mode-tabs">
              <button
                class="mode-tab"
                :class="{ active: config.payMode === 'daily' }"
                @click="switchPayMode('daily')"
              >
                按日薪计算
              </button>
              <button
                class="mode-tab"
                :class="{ active: config.payMode === 'monthly' }"
                @click="switchPayMode('monthly')"
              >
                按月薪计算
              </button>
            </div>
          </div>
          <button class="btn btn-sm" @click="resetDefault">恢复默认 170元配置</button>
        </div>

        <!-- 日薪模式面板 -->
        <div v-if="config.payMode === 'daily'" class="form-grid">
          <div class="field">
            <label>基础日薪（人民币/天，签到后当天再 +20）</label>
            <div style="display: flex; gap: 8px;">
              <input type="number" step="0.01" min="0" class="input" v-model.number="config.dailyWage" @change="saveConfig" />
              <button class="btn btn-sm" style="white-space: nowrap;" @click="switchPayMode('monthly')">
                跳到月薪 →
              </button>
            </div>
          </div>
          <div class="field">
            <label>日薪计薪方式</label>
            <select class="input" v-model="config.dailyCalcRule" @change="saveConfig">
              <option value="daily_fixed">按固定日薪平摊到当天工作时长</option>
              <option value="hourly_rate">按时薪折算（基础日薪 ÷ 7.5小时）</option>
            </select>
          </div>
        </div>

        <!-- 月薪模式面板（别人用月薪算法） -->
        <div v-else class="form-grid">
          <div class="field">
            <label>税前 / 目标月薪（人民币/月）</label>
            <input type="number" step="100" min="0" class="input" v-model.number="config.monthlySalary" @change="saveConfig" />
          </div>
          <div class="field">
            <label>月薪折算日薪算法</label>
            <select class="input" v-model="config.monthlyCalcRule" @change="saveConfig">
              <option value="actual_workdays">按本月标准工作日平摊（月薪 ÷ {{ monthStandardWorkDays }}天）</option>
              <option value="legal_2175">按法定平均计薪天数（月薪 ÷ 21.75天）</option>
              <option value="custom_days">按自定义月计薪天数折算</option>
            </select>
          </div>
          <div class="field" v-if="config.monthlyCalcRule === 'custom_days'">
            <label>自定义每月计薪天数</label>
            <input type="number" step="0.25" min="1" class="input" v-model.number="config.customMonthDays" @change="saveConfig" />
          </div>
          <div class="field">
            <label>当前折算等效日薪（未含签到+20）</label>
            <div class="input" style="background: rgba(255,255,255,0.06); color: var(--theme-accent); font-weight: 700;">
              ¥{{ formatFen(effectiveBaseDailyWage) }} / 天
            </div>
          </div>
        </div>

        <!-- 大小周设置 -->
        <div class="form-grid">
          <div class="field">
            <label>大小周制度</label>
            <select class="input" v-model="config.bigSmallMode" @change="saveConfig">
              <option value="enabled">开启大小周（隔周周六上班）</option>
              <option value="every_sat">每周六都上班（单休）</option>
              <option value="disabled">关闭大小周（双休）</option>
            </select>
          </div>
          <div class="field">
            <label>本周类型（自动推算整月）</label>
            <select class="input" :disabled="config.bigSmallMode !== 'enabled'" :value="thisWeekType" @change="onThisWeekTypeChange($event.target.value)">
              <option value="big">本周是大周（本周六上班）</option>
              <option value="small">本周是小周（本周六休息）</option>
            </select>
          </div>
        </div>

        <!-- 每日工作时段编辑器 -->
        <div class="card-title" style="margin-bottom: 10px;">每日上班时段设置（可自由增删改，实时生效）</div>
        <div class="weekday-list">
          <div
            v-for="wd in displayOrder"
            :key="wd"
            class="weekday-item"
            :class="{ 'is-today': wd === bj.weekday }"
          >
            <div class="weekday-head">
              <div class="weekday-name">
                <span>{{ dayNames[wd] }}</span>
                <span class="tag">{{ getScheduleHours(wd).toFixed(2) }} 小时</span>
                <span v-if="wd === bj.weekday" class="tag tag-accent">今天</span>
                <span v-else-if="wd === 6 && config.bigSmallMode === 'enabled'" class="tag">大周上班 / 小周休</span>
              </div>
              <button class="btn btn-sm" @click="addSlot(wd)">+ 添加时段</button>
            </div>

            <div v-if="!config.schedules[wd] || config.schedules[wd].length === 0" class="hint">
              当天未安排工作时段（休息日）
            </div>
            <div v-else style="display: grid; gap: 8px;">
              <div v-for="(slot, idx) in config.schedules[wd]" :key="idx" class="slot-row">
                <input type="time" v-model="slot.start" @change="saveConfig" />
                <span class="hint">至</span>
                <input type="time" v-model="slot.end" @change="saveConfig" />
                <button class="btn btn-sm btn-danger" @click="removeSlot(wd, idx)">删除</button>
              </div>
            </div>
          </div>
        </div>
      </div>

      <!-- 右侧：本月出勤与收入日历 -->
      <div class="glass-card">
        <div class="card-header" style="margin-bottom: 12px;">
          <div>
            <strong style="font-size: 16px;">{{ bj.year }}年{{ bj.month }}月 出勤与收入日历</strong>
            <div class="hint">点击任意日期可切换：默认排班 → 强制上班 → 休息/请假</div>
          </div>
          <button class="btn btn-sm" @click="clearOverrides">清除手动标记</button>
        </div>

        <div class="calendar-grid">
          <div v-for="w in ['一', '二', '三', '四', '五', '六', '日']" :key="w" class="cal-weekday">周{{ w }}</div>
          <div v-for="n in calendarLeadingBlanks" :key="'b' + n" class="cal-day empty"></div>
          <div
            v-for="item in calendarDays"
            :key="item.dateKey"
            class="cal-day"
            :class="[item.styleClass, { today: item.isToday, future: item.isFuture }]"
            @click="toggleDayOverride(item)"
          >
            <div class="cal-day-num">
              <span>{{ item.day }}{{ item.hasOverride ? '*' : '' }}</span>
              <span style="font-size: 10px; color: var(--muted);">
                {{ item.isWorkDay ? item.hours.toFixed(1) + 'h' : '休' }}
              </span>
            </div>
            <div class="cal-day-info">
              {{ item.reason }}
              <span v-if="item.checkedIn" style="color: #6ee7b7; font-weight: 700;"> · ✓+20</span>
            </div>
            <div class="cal-day-money">
              {{ item.isWorkDay ? '¥' + formatFen(item.targetWage + item.bonus) : '-' }}
            </div>
          </div>
        </div>

        <div style="display: flex; flex-wrap: wrap; gap: 12px; margin-top: 14px;" class="hint">
          <span>■ 绿色：正常工作日</span>
          <span>■ 琥珀色：加班 / 大周周六</span>
          <span>■ 灰色：休息 / 请假</span>
          <span>✓+20：已签到领奖</span>
        </div>
      </div>
    </section>

    <!-- 底部：皮肤中心与多背景轮播设置 -->
    <section class="glass-card" id="skinSection">
      <div class="card-header" style="margin-bottom: 14px;">
        <div>
          <strong style="font-size: 16px;">主题皮肤与多背景轮播中心</strong>
          <div class="hint">每个主题均内置多张精选壁纸，支持自动轮播与卡片透明度调节</div>
        </div>

        <div style="display: flex; flex-wrap: wrap; align-items: center; gap: 12px;">
          <label class="hint" style="display: flex; align-items: center; gap: 6px; cursor: pointer;">
            <input type="checkbox" v-model="config.skinConfig.carouselEnabled" @change="saveConfig" />
            开启背景轮播
          </label>
          <label class="hint" style="display: flex; align-items: center; gap: 6px;">
            轮播间隔
            <select class="input" style="width: 88px; padding: 4px 8px;" v-model.number="config.skinConfig.carouselIntervalSec" @change="saveConfig">
              <option :value="5">5 秒</option>
              <option :value="8">8 秒</option>
              <option :value="15">15 秒</option>
              <option :value="30">30 秒</option>
            </select>
          </label>
          <label class="hint" style="display: flex; align-items: center; gap: 6px;">
            卡片浓度
            <input
              type="range"
              min="0.45"
              max="0.92"
              step="0.02"
              v-model.number="config.skinConfig.cardOpacity"
              @change="saveConfig"
            />
          </label>
        </div>
      </div>

      <div class="skin-grid">
        <div
          v-for="skin in skins"
          :key="skin.id"
          class="skin-card"
          :class="{ active: config.skinConfig.skinId === skin.id }"
          @click="selectSkin(skin.id)"
        >
          <div
            class="skin-thumb"
            :style="{ backgroundImage: skin.wallpapers.length ? `url('${skin.wallpapers[0]}')` : 'none' }"
          ></div>
          <div class="skin-body">
            <div class="skin-name" :style="{ color: skin.accentColor }">{{ skin.name }}</div>
            <div class="skin-meta">
              <span>{{ skin.category }}</span>
              <span>{{ skin.wallpapers.length }} 张壁纸</span>
            </div>
          </div>
        </div>
      </div>
    </section>
  </div>
</template>

<script setup>
import { ref, computed, onMounted, onUnmounted, watch } from 'vue'

const BEIJING_OFFSET_MS = 8 * 60 * 60 * 1000
const dayNames = ['周日', '周一', '周二', '周三', '周四', '周五', '周六']
const displayOrder = [1, 2, 3, 4, 5, 6, 0]

const loaded = ref(false)
const config = ref(null)
const skins = ref([])
const todayDateKey = ref('')
const todayIsWorkDay = ref(false)
const checkedInToday = ref(false)
const showCheckInModal = ref(false)
const checkingIn = ref(false)

// 时钟偏移（服务器北京时间 - 本地时间戳）
const clockOffsetMs = ref(0)
const nowUtcMs = ref(Date.now())

// 背景双层轮播状态
const currentWallpaperIndex = ref(0)
const activeLayer = ref('A')
const layerAUrl = ref('')
const layerBUrl = ref('')

let rafId = null
let carouselTimer = null

function pad2(n) {
  return String(n).padStart(2, '0')
}
function pad3(n) {
  return String(n).padStart(3, '0')
}
function formatFen(val) {
  return (Math.round((Number(val || 0) + Number.EPSILON) * 100) / 100).toFixed(2)
}
function formatDurationMs(ms, withMs = true) {
  const clamped = Math.max(0, Math.floor(ms))
  const h = Math.floor(clamped / 3600000)
  const m = Math.floor((clamped % 3600000) / 60000)
  const s = Math.floor((clamped % 60000) / 1000)
  const rem = clamped % 1000
  return withMs ? `${pad2(h)}:${pad2(m)}:${pad2(s)}.${pad3(rem)}` : `${pad2(h)}:${pad2(m)}:${pad2(s)}`
}

function getBeijingParts(utcMs) {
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

const bj = computed(() => getBeijingParts(nowUtcMs.value + clockOffsetMs.value))
const clockText = computed(() => {
  const b = bj.value
  return `${b.year}年${pad2(b.month)}月${pad2(b.day)}日 ${dayNames[b.weekday]} ${pad2(b.hour)}:${pad2(b.minute)}:${pad2(b.second)}`
})
const clockMs = computed(() => pad3(bj.value.ms))
const nowMsOfDay = computed(() => {
  const b = bj.value
  return (b.hour * 3600 + b.minute * 60 + b.second) * 1000 + b.ms
})
const todayDayName = computed(() => dayNames[bj.value.weekday])

function formatDateKey(y, m, d) {
  return `${y}-${pad2(m)}-${pad2(d)}`
}
function getWeekdayOfDate(y, m, d) {
  return new Date(Date.UTC(y, m - 1, d)).getUTCDay()
}
function getWeekMondayKey(y, m, d) {
  const wd = getWeekdayOfDate(y, m, d)
  const diff = wd === 0 ? -6 : 1 - wd
  const dt = new Date(Date.UTC(y, m - 1, d + diff))
  return formatDateKey(dt.getUTCFullYear(), dt.getUTCMonth() + 1, dt.getUTCDate())
}
function diffWeeksBetweenMondays(keyA, keyB) {
  const [ya, ma, da] = keyA.split('-').map(Number)
  const [yb, mb, db] = keyB.split('-').map(Number)
  return Math.round((Date.UTC(yb, mb - 1, db) - Date.UTC(ya, ma - 1, da)) / (7 * 86400000))
}
function isBigWeek(y, m, d) {
  if (!config.value) return false
  if (config.value.bigSmallMode === 'every_sat') return true
  if (config.value.bigSmallMode === 'disabled') return false
  const monday = getWeekMondayKey(y, m, d)
  return Math.abs(diffWeeksBetweenMondays(config.value.bigWeekAnchorMonday, monday)) % 2 === 0
}
function parseTimeToMs(str) {
  if (!str || !str.includes(':')) return null
  const [h, m] = str.split(':').map(Number)
  if (Number.isNaN(h) || Number.isNaN(m)) return null
  return (h * 3600 + m * 60) * 1000
}
function getTotalMs(slots) {
  return slots.reduce((sum, s) => sum + (s.endMs - s.startMs), 0)
}
function getScheduleHours(wd) {
  const raw = (config.value?.schedules?.[wd] || [])
    .map(s => ({ startMs: parseTimeToMs(s.start), endMs: parseTimeToMs(s.end) }))
    .filter(s => s.startMs !== null && s.endMs !== null && s.endMs > s.startMs)
  return getTotalMs(raw) / 3600000
}

function getEffectiveSlotsForDate(y, m, d) {
  const cfg = config.value
  if (!cfg) return { isWorkDay: false, slots: [], reason: '加载中' }
  const key = formatDateKey(y, m, d)
  const wd = getWeekdayOfDate(y, m, d)
  const override = cfg.dayOverrides?.[key]

  if (override === 'off') {
    return { isWorkDay: false, slots: [], reason: '请假/休息' }
  }

  let rawSlots = (cfg.schedules?.[wd] || []).filter(s => {
    const st = parseTimeToMs(s.start)
    const en = parseTimeToMs(s.end)
    return st !== null && en !== null && en > st
  })

  if (wd === 6 && override !== 'work' && !isBigWeek(y, m, d)) {
    return { isWorkDay: false, slots: [], reason: '小周休息' }
  }

  if (override === 'work' && rawSlots.length === 0) {
    rawSlots = [{ start: '09:00', end: '11:50' }, { start: '13:20', end: '18:00' }]
  }

  if (rawSlots.length === 0) {
    return { isWorkDay: false, slots: [], reason: '休息日' }
  }

  const slots = rawSlots
    .map(s => ({
      startStr: s.start,
      endStr: s.end,
      startMs: parseTimeToMs(s.start),
      endMs: parseTimeToMs(s.end)
    }))
    .sort((a, b) => a.startMs - b.startMs)

  const hrs = getTotalMs(slots) / 3600000
  return {
    isWorkDay: true,
    slots,
    reason: wd === 6 ? '大周周六' : (hrs > 7.6 ? '加班日' : '正常班')
  }
}

// 计算本月标准排班工作日（不含临时请假/加班覆盖，用于月薪模式折算日薪分母）
const monthStandardWorkDays = computed(() => {
  if (!config.value) return 22
  const { year, month } = bj.value
  const daysInMonth = new Date(Date.UTC(year, month, 0)).getUTCDate()
  let count = 0
  for (let d = 1; d <= daysInMonth; d++) {
    const wd = getWeekdayOfDate(year, month, d)
    const rawSlots = (config.value.schedules?.[wd] || []).filter(s => {
      const st = parseTimeToMs(s.start)
      const en = parseTimeToMs(s.end)
      return st !== null && en !== null && en > st
    })
    if (wd === 6 && !isBigWeek(year, month, d)) continue
    if (rawSlots.length > 0) count++
  }
  return Math.max(1, count)
})

// 计算本月实际出勤工作日（含日历手动请假/加班覆盖，用于出勤天数展示）
const monthTotalWorkDays = computed(() => {
  if (!config.value) return 22
  const { year, month } = bj.value
  const daysInMonth = new Date(Date.UTC(year, month, 0)).getUTCDate()
  let count = 0
  for (let d = 1; d <= daysInMonth; d++) {
    if (getEffectiveSlotsForDate(year, month, d).isWorkDay) count++
  }
  return Math.max(0, count)
})

// 等效基础日薪（不含当天签到+20）
const effectiveBaseDailyWage = computed(() => {
  const cfg = config.value
  if (!cfg) return 0
  if (cfg.payMode === 'monthly') {
    const monthly = Number(cfg.monthlySalary || 0)
    if (cfg.monthlyCalcRule === 'legal_2175') return monthly / 21.75
    if (cfg.monthlyCalcRule === 'custom_days') return monthly / Math.max(1, Number(cfg.customMonthDays || 22))
    return monthly / monthStandardWorkDays.value
  }
  return Number(cfg.dailyWage || 0)
})

function getDayBaseTargetWage(totalMs) {
  const cfg = config.value
  if (!cfg || totalMs <= 0) return 0
  const baseDaily = effectiveBaseDailyWage.value
  if (cfg.payMode === 'daily' && cfg.dailyCalcRule === 'hourly_rate') {
    return baseDaily * (totalMs / (7.5 * 3600000))
  }
  return baseDaily
}

function getDateCheckInBonus(dateKey) {
  const rec = config.value?.checkInRecords?.[dateKey]
  return rec && rec.checkedIn ? Number(rec.bonusAmount || 20) : 0
}

const todayInfo = computed(() => {
  const b = bj.value
  return getEffectiveSlotsForDate(b.year, b.month, b.day)
})

const todayProgress = computed(() => {
  const slots = todayInfo.value.slots
  const nowMs = nowMsOfDay.value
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
      nextEventLabel = i === slots.length - 1 ? '距下班' : '距本段结束'
      break
    } else {
      if (nextEventMs === null) {
        nextEventMs = s.startMs - nowMs
        nextEventLabel = i === 0 ? '距上班' : '距下段开始'
      }
      break
    }
  }

  const totalMs = getTotalMs(slots)
  let statusText = '今日休息'
  let statusClass = 'status-off'
  if (totalMs > 0) {
    if (inWorkNow) {
      statusText = '正在挣钱中'
      statusClass = 'status-working'
    } else if (nowMs < slots[0].startMs) {
      statusText = '尚未上班'
    } else if (nowMs >= slots[slots.length - 1].endMs) {
      statusText = '今日已下班'
    } else {
      statusText = '午休 / 间休中'
      statusClass = 'status-break'
    }
  }
  return { elapsedMs, totalMs, inWorkNow, currentSlotIndex, nextEventMs, nextEventLabel, statusText, statusClass }
})

const todayBonus = computed(() => {
  const b = bj.value
  return getDateCheckInBonus(formatDateKey(b.year, b.month, b.day))
})
const todayBaseTargetWage = computed(() => (todayInfo.value.isWorkDay ? getDayBaseTargetWage(todayProgress.value.totalMs) : 0))
const todayTargetWageWithBonus = computed(() => todayBaseTargetWage.value + (todayInfo.value.isWorkDay ? todayBonus.value : 0))
const todayRatio = computed(() => (todayProgress.value.totalMs > 0 ? todayProgress.value.elapsedMs / todayProgress.value.totalMs : 0))
const todayEarned = computed(() => todayTargetWageWithBonus.value * todayRatio.value)
const perSecondRate = computed(() => (todayProgress.value.totalMs > 0 ? todayTargetWageWithBonus.value / (todayProgress.value.totalMs / 1000) : 0))

const monthSummary = computed(() => {
  const b = bj.value
  const daysInMonth = new Date(Date.UTC(b.year, b.month, 0)).getUTCDate()
  let completedMoney = 0
  let completedDays = 0
  let completedMs = 0
  let projectedTotal = 0
  let totalCheckInBonus = 0
  let todayOrdinal = 0

  for (let d = 1; d <= daysInMonth; d++) {
    const key = formatDateKey(b.year, b.month, d)
    const info = getEffectiveSlotsForDate(b.year, b.month, d)
    const dMs = getTotalMs(info.slots)
    const dBonus = info.isWorkDay ? getDateCheckInBonus(key) : 0
    const dWage = info.isWorkDay ? getDayBaseTargetWage(dMs) : 0

    if (info.isWorkDay) {
      projectedTotal += dWage + dBonus
      totalCheckInBonus += dBonus
    }
    if (d < b.day && info.isWorkDay) {
      completedDays++
      completedMoney += dWage + dBonus
      completedMs += dMs
    } else if (d === b.day) {
      todayOrdinal = info.isWorkDay ? completedDays + 1 : completedDays
    }
  }

  const adj = Number(config.value?.monthAdjustment || 0)
  const earnedNow = completedMoney + todayEarned.value + adj
  const workedHoursNow = (completedMs + todayProgress.value.elapsedMs) / 3600000
  const avgHourly = workedHoursNow > 0 ? (completedMoney + todayEarned.value) / workedHoursNow : 0

  return {
    completedDays,
    totalWorkDays: monthTotalWorkDays.value,
    workedDaysDisplay: todayInfo.value.isWorkDay ? `${completedDays + 1} / ${monthTotalWorkDays.value}` : `${completedDays} / ${monthTotalWorkDays.value}`,
    earnedNow,
    projectedTotal: projectedTotal + adj,
    workedHoursNow,
    avgHourly,
    totalCheckInBonus,
    todayOrdinal
  }
})

const thisWeekType = computed(() => {
  const b = bj.value
  return isBigWeek(b.year, b.month, b.day) ? 'big' : 'small'
})

// 日历计算
const calendarLeadingBlanks = computed(() => {
  const { year, month } = bj.value
  const wd = getWeekdayOfDate(year, month, 1)
  return wd === 0 ? 6 : wd - 1
})

const calendarDays = computed(() => {
  const { year, month, day } = bj.value
  const daysInMonth = new Date(Date.UTC(year, month, 0)).getUTCDate()
  const list = []
  for (let d = 1; d <= daysInMonth; d++) {
    const dateKey = formatDateKey(year, month, d)
    const info = getEffectiveSlotsForDate(year, month, d)
    const totalMs = getTotalMs(info.slots)
    const hours = totalMs / 3600000
    const bonus = info.isWorkDay ? getDateCheckInBonus(dateKey) : 0
    const targetWage = info.isWorkDay ? getDayBaseTargetWage(totalMs) : 0

    let styleClass = 'off'
    if (info.isWorkDay) {
      styleClass = hours > 7.6 || getWeekdayOfDate(year, month, d) === 6 ? 'overtime' : 'work'
    }

    list.push({
      day: d,
      dateKey,
      isWorkDay: info.isWorkDay,
      hours,
      reason: info.reason,
      targetWage,
      bonus,
      checkedIn: bonus > 0,
      hasOverride: Boolean(config.value?.dayOverrides?.[dateKey]),
      isToday: d === day,
      isFuture: d > day,
      styleClass
    })
  }
  return list
})

// 皮肤与多背景轮播
const currentSkin = computed(() => skins.value.find(s => s.id === config.value?.skinConfig?.skinId) || skins.value[0])
const currentWallpapers = computed(() => currentSkin.value?.wallpapers || [])
const themeCssVars = computed(() => ({
  '--theme-accent': currentSkin.value?.accentColor || '#fbbf24',
  '--theme-secondary': currentSkin.value?.secondaryColor || '#38bdf8',
  '--card-alpha': config.value?.skinConfig?.cardOpacity ?? 0.8
}))

function applyWallpaperUrl(url) {
  if (!url) return
  if (activeLayer.value === 'A') {
    layerBUrl.value = url
    activeLayer.value = 'B'
  } else {
    layerAUrl.value = url
    activeLayer.value = 'A'
  }
}

function nextWallpaper() {
  const list = currentWallpapers.value
  if (!list.length) return
  currentWallpaperIndex.value = (currentWallpaperIndex.value + 1) % list.length
  applyWallpaperUrl(list[currentWallpaperIndex.value])
}

function restartCarousel() {
  if (carouselTimer) clearInterval(carouselTimer)
  const list = currentWallpapers.value
  if (!list.length || !config.value?.skinConfig?.carouselEnabled || list.length <= 1) return
  const sec = Math.max(3, Number(config.value.skinConfig.carouselIntervalSec || 8))
  carouselTimer = setInterval(nextWallpaper, sec * 1000)
}

function selectSkin(skinId) {
  config.value.skinConfig.skinId = skinId
  currentWallpaperIndex.value = 0
  const list = currentWallpapers.value
  if (list.length) applyWallpaperUrl(list[0])
  restartCarousel()
  saveConfig()
}

const LOCAL_STORAGE_KEY = 'salary_tracker_pro_static_v1'
const backendAvailable = ref(false)

function createDefaultConfig() {
  const b = getBeijingParts(Date.now())
  const monday = getWeekMondayKey(b.year, b.month, b.day)
  return {
    payMode: 'daily',
    dailyWage: 170,
    dailyCalcRule: 'daily_fixed',
    monthlySalary: 5500,
    monthlyCalcRule: 'actual_workdays',
    customMonthDays: 22,
    bigSmallMode: 'enabled',
    bigWeekAnchorMonday: monday,
    monthAdjustment: 0,
    checkInBonus: 20,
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
      carouselEnabled: true,
      carouselIntervalSec: 8,
      cardOpacity: 0.8
    }
  }
}

function loadLocalConfig() {
  try {
    const raw = localStorage.getItem(LOCAL_STORAGE_KEY)
    if (!raw) return createDefaultConfig()
    const parsed = JSON.parse(raw)
    const def = createDefaultConfig()
    return {
      ...def,
      ...parsed,
      schedules: { ...def.schedules, ...(parsed.schedules || {}) },
      dayOverrides: parsed.dayOverrides || {},
      checkInRecords: parsed.checkInRecords || {},
      skinConfig: { ...def.skinConfig, ...(parsed.skinConfig || {}) }
    }
  } catch {
    return createDefaultConfig()
  }
}

function saveLocalConfig() {
  try {
    localStorage.setItem(LOCAL_STORAGE_KEY, JSON.stringify(config.value))
  } catch {
    // ignore
  }
}

// 交互操作（自动兼容 Spring Boot 后端 与 GitHub Pages 纯静态模式）
async function fetchInitData() {
  const isStaticHost = window.location.hostname.endsWith('github.io') || window.location.protocol === 'file:'
  try {
    if (isStaticHost) throw new Error('static host')
    const [stateRes, skinsRes] = await Promise.all([fetch('./api/state'), fetch('./api/skins')])
    if (stateRes.ok && skinsRes.ok && stateRes.headers.get('content-type')?.includes('application/json')) {
      const stateData = await stateRes.json()
      skins.value = (await skinsRes.json()).map(s => ({
        ...s,
        wallpapers: (s.wallpapers || []).map(w => (w.startsWith('/') ? w.slice(1) : w))
      }))
      config.value = stateData.config
      todayDateKey.value = stateData.todayDateKey
      todayIsWorkDay.value = stateData.todayIsWorkDay
      checkedInToday.value = stateData.checkedInToday
      clockOffsetMs.value = stateData.serverBeijingEpochMs - Date.now()
      backendAvailable.value = true
    } else {
      throw new Error('fallback to static')
    }
  } catch {
    backendAvailable.value = false
    const skinsRes = await fetch('./skins.json?t=' + Date.now())
    skins.value = await skinsRes.json()
    config.value = loadLocalConfig()
    const b = getBeijingParts(Date.now())
    const key = formatDateKey(b.year, b.month, b.day)
    todayDateKey.value = key
    todayIsWorkDay.value = getEffectiveSlotsForDate(b.year, b.month, b.day).isWorkDay
    checkedInToday.value = Boolean(config.value.checkInRecords?.[key]?.checkedIn)
    clockOffsetMs.value = 0
  }

  loaded.value = true

  const list = currentWallpapers.value
  if (list.length) {
    layerAUrl.value = list[0]
    activeLayer.value = 'A'
  }
  restartCarousel()

  // 一进门若是工作日且尚未签到，立即弹出签到弹窗
  if (todayIsWorkDay.value && !checkedInToday.value) {
    showCheckInModal.value = true
  }
}

async function saveConfig() {
  if (backendAvailable.value) {
    const res = await fetch('./api/config', {
      method: 'PUT',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(config.value)
    })
    config.value = await res.json()
  } else {
    saveLocalConfig()
    const b = getBeijingParts(Date.now())
    todayIsWorkDay.value = getEffectiveSlotsForDate(b.year, b.month, b.day).isWorkDay
  }
  restartCarousel()
}

async function doCheckIn() {
  checkingIn.value = true
  try {
    if (backendAvailable.value) {
      const res = await fetch('./api/checkin', { method: 'POST' })
      const data = await res.json()
      if (data.success) {
        config.value = data.config
        checkedInToday.value = true
        showCheckInModal.value = false
      } else {
        alert(data.message || '签到失败')
      }
    } else {
      const b = getBeijingParts(Date.now())
      const key = formatDateKey(b.year, b.month, b.day)
      if (!getEffectiveSlotsForDate(b.year, b.month, b.day).isWorkDay) {
        alert('今天是休息日，仅工作日可签到领取 +20 元奖励')
        return
      }
      const bonus = Number(config.value.checkInBonus || 20)
      config.value.checkInRecords[key] = {
        checkedIn: true,
        bonusAmount: bonus,
        checkInTime: `${key} ${pad2(b.hour)}:${pad2(b.minute)}:${pad2(b.second)}`
      }
      saveLocalConfig()
      checkedInToday.value = true
      showCheckInModal.value = false
    }
  } finally {
    checkingIn.value = false
  }
}

async function resetDefault() {
  if (backendAvailable.value) {
    const res = await fetch('./api/reset', { method: 'POST' })
    config.value = await res.json()
  } else {
    const preserved = config.value.checkInRecords || {}
    config.value = createDefaultConfig()
    config.value.checkInRecords = preserved
    saveLocalConfig()
  }
  const list = currentWallpapers.value
  if (list.length) applyWallpaperUrl(list[0])
  restartCarousel()
}

function switchPayMode(mode) {
  config.value.payMode = mode
  saveConfig()
}

function jumpToPayMode(mode) {
  switchPayMode(mode)
  scrollToSection('salaryConfigSection')
}

function scrollToSection(id) {
  document.getElementById(id)?.scrollIntoView({ behavior: 'smooth', block: 'start' })
}

function onThisWeekTypeChange(val) {
  const b = bj.value
  const thisMonday = getWeekMondayKey(b.year, b.month, b.day)
  if (val === 'big') {
    config.value.bigWeekAnchorMonday = thisMonday
  } else {
    const [y, m, d] = thisMonday.split('-').map(Number)
    const prev = new Date(Date.UTC(y, m - 1, d - 7))
    config.value.bigWeekAnchorMonday = formatDateKey(prev.getUTCFullYear(), prev.getUTCMonth() + 1, prev.getUTCDate())
  }
  saveConfig()
}

function addSlot(wd) {
  if (!config.value.schedules[wd]) config.value.schedules[wd] = []
  config.value.schedules[wd].push({ start: '09:00', end: '18:00' })
  saveConfig()
}

function removeSlot(wd, idx) {
  config.value.schedules[wd].splice(idx, 1)
  saveConfig()
}

function toggleDayOverride(item) {
  const cur = config.value.dayOverrides[item.dateKey]
  if (!cur) {
    config.value.dayOverrides[item.dateKey] = item.isWorkDay ? 'off' : 'work'
  } else if (cur === 'work') {
    config.value.dayOverrides[item.dateKey] = 'off'
  } else {
    delete config.value.dayOverrides[item.dateKey]
  }
  saveConfig()
}

function clearOverrides() {
  config.value.dayOverrides = {}
  saveConfig()
}

function startTick() {
  const loop = () => {
    nowUtcMs.value = Date.now()
    rafId = requestAnimationFrame(loop)
  }
  rafId = requestAnimationFrame(loop)
}

watch(
  () => [config.value?.skinConfig?.carouselEnabled, config.value?.skinConfig?.carouselIntervalSec],
  () => {
    if (loaded.value) restartCarousel()
  }
)

onMounted(() => {
  fetchInitData()
  startTick()
})

onUnmounted(() => {
  if (rafId) cancelAnimationFrame(rafId)
  if (carouselTimer) clearInterval(carouselTimer)
})
</script>
