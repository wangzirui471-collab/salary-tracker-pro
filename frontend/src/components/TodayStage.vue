<template>
  <!-- 置顶布局编辑引导条（全模式可见且层级最高，支持切换极简窄边看图版式） -->
  <div v-if="layoutEditMode && presetMode !== 'compact_sides'" class="glass-card layout-edit-bar">
    <div class="layout-edit-tip">
      📐 自由排版模式：按住表盘顶部手柄可拖到任意位置，点 +/- 或拖右下角可自由缩放
    </div>
    <div class="layout-edit-actions">
      <button class="btn btn-sm" @click="$emit('switch-preset', 'compact_sides')">🖼️ 极简窄边看大图</button>
      <button class="btn btn-sm" @click="$emit('avoid-left-icons')">➡️ 躲开左侧图标</button>
      <button class="btn btn-sm" @click="$emit('reset-layout')">恢复默认</button>
      <button class="btn btn-primary btn-sm" @click="$emit('lock-layout')">✓ 锁定布局</button>
    </div>
  </div>

  <!-- 形态 B：极简窄边栏看大图版式（左右超窄贴边小条，正中 75%+ 全屏留白赏图） -->
  <main v-if="presetMode === 'compact_sides'" class="compact-stage">
    <aside class="glass-card compact-side-card compact-side-left">
      <div class="compact-head-tags">
        <span class="tag">{{ todayInfo.reason }}</span>
        <span class="tag tag-click" @click="$emit('go-settings')">{{ config.payMode === 'monthly' ? '月薪 ✎' : '日薪 ✎' }}</span>
      </div>
      <div class="compact-status">{{ todayProgress.statusText }}</div>
      <div class="compact-main-money">{{ config.privacyMode ? '¥***.**' : `¥${formatFen(todayEarnedTotal)}` }}</div>
      <div class="hint">今日目标 {{ config.privacyMode ? '¥***' : `¥${formatFen(todayTargetTotal)}` }}</div>
      <div class="compact-progress-track">
        <div class="compact-progress-fill" :style="{ width: `${Math.min(100, todayRatio * 100)}%` }"></div>
      </div>
      <div class="compact-stats-list">
        <div class="compact-stat-row">
          <span class="hint">实时增速</span>
          <strong>{{ config.privacyMode ? '¥*.****/秒' : `¥${perSecondRate.toFixed(4)}/秒` }}</strong>
        </div>
        <div class="compact-stat-row">
          <span class="hint">今日工时</span>
          <strong>{{ (todayProgress.totalMs / 3600000).toFixed(2) }}h</strong>
        </div>
        <div class="compact-stat-row">
          <span class="hint">本月累计</span>
          <strong>{{ config.privacyMode ? '¥***.**' : `¥${formatFen(monthSummary.earnedNow)}` }}</strong>
        </div>
      </div>
      <button class="btn btn-sm" @click="$emit('go-month')">查看月度总览 →</button>
    </aside>

    <aside class="glass-card compact-side-card compact-side-right">
      <div class="compact-head-tags">
        <span class="tag">下班倒计时</span>
        <span class="hint">{{ todayInfo.isWorkDay ? `${(todayRatio * 100).toFixed(1)}%` : '休息' }}</span>
      </div>
      <div class="compact-status">{{ stopwatchHeadline }}</div>
      <div class="compact-digits">{{ stopwatchDigits }}</div>
      <div class="compact-segments">
        <div v-for="seg in segmentCountdowns" :key="seg.label" class="compact-seg-item" :class="seg.state">
          <span>{{ seg.label }}</span>
          <span>{{ seg.countdownText }}</span>
        </div>
      </div>
      <button class="btn btn-sm" @click="$emit('switch-preset', 'classic')">📐 切回经典双表盘</button>
    </aside>
  </main>

  <!-- 形态 A：经典对称双表盘（支持自由拖拽、缩放与小屏智能避让） -->
  <main v-else class="today-stage">
    <DraggableResizableBox
      ref="salaryBoxRef"
      title="今日挣钱表盘"
      :editing="layoutEditMode"
      :free-mode="Boolean(config.dialLayout?.customPositioned)"
      :rect="config.dialLayout?.salaryDial"
      :min-top-px="minTopPx"
      @ensure-free="$emit('ensure-free')"
      @update:rect="val => $emit('update-salary-rect', val)"
      @commit="$emit('commit-layout')"
    >
      <SalaryClockDial
        :today-earned-total="todayEarnedTotal"
        :today-target-total="todayTargetTotal"
        :today-bonus="todayBonus"
        :today-ratio="todayRatio"
        :total-ms="todayProgress.totalMs"
        :per-second-rate="perSecondRate"
        :elapsed-formatted="formatDurationMs(todayProgress.elapsedMs, !config?.ecoMode)"
        :status-text="todayProgress.statusText"
        :reason="todayInfo.reason"
        :pay-mode="config.payMode"
        :is-work-day="todayInfo.isWorkDay"
        :month-earned="monthSummary.earnedNow"
        :today-ordinal="monthSummary.todayOrdinal"
        :beijing-second="bj.second"
        :beijing-ms="bj.ms"
        :accent-color="currentStyle.accent"
        :secondary-color="currentStyle.secondary"
        :privacy-mode="Boolean(config.privacyMode)"
        :eco-mode="Boolean(config.ecoMode)"
        @go-settings="$emit('go-settings')"
        @go-month="$emit('go-month')"
      />
    </DraggableResizableBox>

    <div v-if="!config.dialLayout?.customPositioned" class="center-spacer"></div>

    <DraggableResizableBox
      ref="offWorkBoxRef"
      title="下班倒计时表盘"
      :editing="layoutEditMode"
      :free-mode="Boolean(config.dialLayout?.customPositioned)"
      :rect="config.dialLayout?.offWorkDial"
      :min-top-px="minTopPx"
      @ensure-free="$emit('ensure-free')"
      @update:rect="val => $emit('update-offwork-rect', val)"
      @commit="$emit('commit-layout')"
    >
      <OffWorkClockDial
        :headline="stopwatchHeadline"
        :main-digits="stopwatchDigits"
        :status-text="todayProgress.statusText"
        :today-ratio="todayRatio"
        :total-ms="todayProgress.totalMs"
        :elapsed-ms="todayProgress.elapsedMs"
        :is-work-day="todayInfo.isWorkDay"
        :segments="segmentCountdowns"
        :beijing-second="bj.second"
        :beijing-ms="bj.ms"
        :accent-color="currentStyle.accent"
        :secondary-color="currentStyle.secondary"
        :eco-mode="Boolean(config.ecoMode)"
      />
    </DraggableResizableBox>
  </main>
</template>

<script setup>
import { ref } from 'vue'
import DraggableResizableBox from './DraggableResizableBox.vue'
import SalaryClockDial from './SalaryClockDial.vue'
import OffWorkClockDial from './OffWorkClockDial.vue'
import { formatFen, formatDurationMs } from '../utils/salaryEngine.js'

defineProps({
  config: { type: Object, required: true },
  presetMode: { type: String, default: 'classic' },
  layoutEditMode: { type: Boolean, default: false },
  minTopPx: { type: Number, default: 118 },
  todayInfo: { type: Object, required: true },
  todayProgress: { type: Object, required: true },
  todayEarnedTotal: { type: Number, default: 0 },
  todayTargetTotal: { type: Number, default: 0 },
  todayBonus: { type: Number, default: 0 },
  todayRatio: { type: Number, default: 0 },
  perSecondRate: { type: Number, default: 0 },
  monthSummary: { type: Object, required: true },
  bj: { type: Object, required: true },
  currentStyle: { type: Object, required: true },
  stopwatchHeadline: { type: String, default: '' },
  stopwatchDigits: { type: String, default: '00:00:00' },
  segmentCountdowns: { type: Array, default: () => [] }
})

defineEmits([
  'ensure-free',
  'update-salary-rect',
  'update-offwork-rect',
  'commit-layout',
  'switch-preset',
  'avoid-left-icons',
  'reset-layout',
  'lock-layout',
  'go-settings',
  'go-month'
])

const salaryBoxRef = ref(null)
const offWorkBoxRef = ref(null)

defineExpose({
  measureBoxes: () => ({
    salaryRect: salaryBoxRef.value?.measureCurrentPct() || null,
    offWorkRect: offWorkBoxRef.value?.measureCurrentPct() || null
  })
})
</script>
