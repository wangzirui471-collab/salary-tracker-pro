<template>
  <main class="page-stack">
    <section class="glass-card">
      <div class="section-head">
        <div>
          <div class="month-title-row">
            <div class="section-title">{{ bj.year }}年{{ bj.month }}月 收入总览</div>
            <span class="tag" :class="{ 'tag-highlight': paydayCountdown.isToday }">
              💰 {{ paydayCountdown.text }}
            </span>
          </div>
          <div class="hint">本月前几日已自动补签 +{{ bonusInt }}元/天，可在下方日历随时单日开关补签或请假</div>
        </div>
        <div class="btn-row">
          <button class="btn btn-sm" @click="$emit('switch-page', 'today')">返回表盘日薪 →</button>
          <button class="btn btn-primary btn-sm" @click="$emit('switch-page', 'finance')">去月度算账与攒钱计划 →</button>
        </div>
      </div>

      <div class="month-hero-amount">
        <span class="month-hero-currency">¥</span>
        <span class="month-hero-value">
          {{ config.privacyMode ? '***.**' : formatFen(monthSummary.earnedNow) }}
        </span>
        <span class="hint">本月预计总收入：{{ config.privacyMode ? '¥***.**' : `¥${formatFen(monthSummary.projectedTotal)}` }}</span>
      </div>

      <div class="grid-4">
        <div class="kpi-box">
          <div class="kpi-label">基础工资累计（含今日实时）</div>
          <div class="kpi-val">{{ config.privacyMode ? '¥***.**' : `¥${formatFen(monthSummary.baseEarnedNow)}` }}</div>
        </div>
        <div class="kpi-box">
          <div class="kpi-label">工作日签到奖金累计</div>
          <div class="kpi-val">{{ config.privacyMode ? '¥***.**' : `¥${formatFen(monthSummary.earnedCheckInBonus)}` }}</div>
        </div>
        <div class="kpi-box">
          <div class="kpi-label">餐补累计</div>
          <div class="kpi-val">{{ config.privacyMode ? '¥***.**' : `¥${formatFen(monthSummary.mealEarnedNow)}` }}</div>
        </div>
        <div class="kpi-box">
          <div class="kpi-label">实习补贴累计</div>
          <div class="kpi-val">{{ config.privacyMode ? '¥***.**' : `¥${formatFen(monthSummary.internEarnedNow)}` }}</div>
        </div>
      </div>

      <div class="grid-4 kpi-sub-grid">
        <div class="kpi-box">
          <div class="kpi-label">当前等效基础日薪</div>
          <div class="kpi-val">{{ config.privacyMode ? '¥***.**/天' : `¥${formatFen(effectiveBaseDailyWage)}/天` }}</div>
        </div>
        <div class="kpi-box">
          <div class="kpi-label">本月出勤 / 总工作日</div>
          <div class="kpi-val">{{ monthSummary.workedDaysDisplay }} 天</div>
        </div>
        <div class="kpi-box">
          <div class="kpi-label">本月累计工时</div>
          <div class="kpi-val">{{ monthSummary.workedHoursNow.toFixed(2) }} 小时</div>
        </div>
        <div class="kpi-box">
          <div class="kpi-label">额外补贴 / 扣款</div>
          <div class="kpi-val">{{ config.privacyMode ? '¥***.**' : `¥${formatFen(config.monthAdjustment || 0)}` }}</div>
        </div>
      </div>
    </section>

    <section class="glass-card">
      <div class="section-head">
        <div>
          <div class="section-title">{{ bj.year }}年{{ bj.month }}月 出勤与签到日历</div>
          <div class="hint">点击任意日期可设置请假扣薪、带薪年假或 1.5倍/2倍加班；点击格内「✓+{{ bonusInt }} / +补签」开关签到</div>
        </div>
        <div class="btn-row">
          <button class="btn btn-primary btn-sm" @click="$emit('backfill-checkins')">一键补签本月前几日</button>
          <button class="btn btn-sm" @click="$emit('clear-overrides')">清除请假/加班标记</button>
        </div>
      </div>

      <div class="calendar-grid">
        <div v-for="w in ['一', '二', '三', '四', '五', '六', '日']" :key="w" class="cal-weekday">周{{ w }}</div>
        <div v-for="n in calendarLeadingBlanks" :key="'b' + n" class="cal-day empty"></div>
        <div
          v-for="item in calendarDays"
          :key="item.dateKey"
          class="cal-day"
          :class="{ today: item.isToday, future: item.isFuture, off: !item.isWorkDay }"
          @click="$emit('edit-day', item)"
        >
          <div class="cal-day-top">
            <span>{{ item.day }}{{ item.hasOverride ? '*' : '' }}</span>
            <span class="hint">{{ item.isWorkDay ? item.hours.toFixed(1) + 'h' : '休' }}</span>
          </div>
          <div class="hint cal-day-reason">{{ item.reason }}</div>
          <div class="cal-day-bottom">
            <span class="cal-day-money">
              {{ item.isWorkDay ? (config.privacyMode ? '¥***' : '¥' + formatFen(item.dayTotal)) : '-' }}
            </span>
            <button
              v-if="item.isWorkDay && !item.isFuture"
              class="checkin-mini-btn"
              :class="{ signed: item.checkedIn }"
              @click.stop="$emit('toggle-day-checkin', item.dateKey)"
              :title="item.checkedIn ? '点击取消当天签到' : `点击补签当天+${bonusInt}元`"
            >
              {{ item.checkedIn ? `✓+${bonusInt}` : '+补签' }}
            </button>
          </div>
        </div>
      </div>
    </section>
  </main>
</template>

<script setup>
import { computed } from 'vue'
import { formatFen } from '../utils/salaryEngine.js'

const props = defineProps({
  config: { type: Object, required: true },
  bj: { type: Object, required: true },
  monthSummary: { type: Object, required: true },
  paydayCountdown: { type: Object, required: true },
  effectiveBaseDailyWage: { type: Number, default: 0 },
  calendarLeadingBlanks: { type: Number, default: 0 },
  calendarDays: { type: Array, default: () => [] }
})

defineEmits(['switch-page', 'backfill-checkins', 'clear-overrides', 'edit-day', 'toggle-day-checkin'])

const bonusInt = computed(() => Math.round(Number(props.config?.checkInBonus || 20)))
</script>
