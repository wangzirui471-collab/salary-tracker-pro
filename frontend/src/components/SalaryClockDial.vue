<template>
  <section class="glass-card dial-card">
    <div class="dial-top-bar">
      <div style="display: flex; align-items: center; gap: 6px; flex-wrap: wrap;">
        <span class="tag">{{ reason }}</span>
        <span class="tag tag-click" @click="$emit('go-settings')">
          {{ payMode === 'monthly' ? '月薪折算 ✎' : '日薪模式 ✎' }}
        </span>
      </div>
      <button class="btn btn-sm" @click="$emit('go-month')">
        {{ privacyMode ? '查看月度总览 →' : `本月已赚 ¥${formatFen(monthEarned)} →` }}
      </button>
    </div>

    <!-- 腕表风格圆形薪资表盘时钟 -->
    <div class="dial-stage">
      <svg class="dial-svg" viewBox="0 0 360 360">
        <defs>
          <linearGradient id="dialGrad" x1="0%" y1="0%" x2="100%" y2="100%">
            <stop offset="0%" :stop-color="secondaryColor" />
            <stop offset="100%" :stop-color="accentColor" />
          </linearGradient>
          <filter id="glowBlur" x="-20%" y="-20%" width="140%" height="140%">
            <feGaussianBlur stdDeviation="3.5" result="blur" />
            <feMerge>
              <feMergeNode in="blur" />
              <feMergeNode in="SourceGraphic" />
            </feMerge>
          </filter>
        </defs>

        <!-- 外圈微光轨道 -->
        <circle cx="180" cy="180" r="158" fill="none" stroke="currentColor" stroke-opacity="0.12" stroke-width="2" />
        <circle cx="180" cy="180" r="142" fill="none" stroke="currentColor" stroke-opacity="0.14" stroke-width="10" />

        <!-- 60 个表盘刻度 -->
        <g v-for="tick in 60" :key="tick">
          <line
            x1="180"
            :y1="tick % 5 === 0 ? 18 : 22"
            x2="180"
            :y2="tick % 5 === 0 ? 31 : 28"
            stroke="currentColor"
            :stroke-opacity="tick % 5 === 0 ? 0.55 : 0.22"
            :stroke-width="tick % 5 === 0 ? 2.4 : 1.2"
            stroke-linecap="round"
            :transform="`rotate(${tick * 6} 180 180)`"
          />
        </g>

        <!-- 今日挣钱进度发光圆弧 -->
        <circle
          cx="180"
          cy="180"
          r="142"
          fill="none"
          stroke="url(#dialGrad)"
          stroke-width="10"
          stroke-linecap="round"
          :stroke-dasharray="circumference"
          :stroke-dashoffset="dashOffset"
          transform="rotate(-90 180 180)"
          filter="url(#glowBlur)"
        />

        <!-- 实时走秒脉冲指针点（每60秒走一圈，始终让表盘像活时钟一样转动） -->
        <g :transform="`rotate(${secondAngle} 180 180)`">
          <circle cx="180" cy="22" r="4" :fill="secondaryColor" filter="url(#glowBlur)" />
        </g>

        <!-- 挣钱进度主指针（随今日工作比例旋转） -->
        <g :transform="`rotate(${progressAngle} 180 180)`" filter="url(#glowBlur)">
          <line x1="180" y1="180" x2="180" y2="48" :stroke="accentColor" stroke-width="2.5" stroke-opacity="0.65" stroke-linecap="round" />
          <circle cx="180" cy="38" r="6.5" :fill="accentColor" stroke="#fff" stroke-width="2" />
        </g>
      </svg>

      <!-- 表盘中央数字区 -->
      <div class="dial-center">
        <div class="dial-status">{{ statusText }}</div>
        <div class="dial-money">
          <span class="dial-yen">¥</span>{{ privacyMode ? '***.**' : formatFen(todayEarnedTotal) }}
        </div>
        <div class="dial-target" v-if="isWorkDay">
          <template v-if="privacyMode">今日目标 ¥*** · 专注保护中</template>
          <template v-else>
            今日目标 ¥{{ formatFen(todayTargetTotal) }}
            <span v-if="todayBonus > 0" class="dial-bonus">（含签到+{{ Math.round(todayBonus) }}）</span>
          </template>
        </div>
        <div class="dial-target" v-else>今日休息 · 放松一下</div>

        <div class="dial-sub-stats">
          <span>{{ elapsedFormatted }}</span>
          <span>·</span>
          <span>{{ (todayRatio * 100).toFixed(2) }}%</span>
        </div>
      </div>
    </div>

    <!-- 底部极简信息条 -->
    <div class="dial-bottom-kpis">
      <div class="mini-pill">
        <span class="hint">今日应上</span>
        <strong>{{ (totalMs / 3600000).toFixed(2) }} 小时</strong>
      </div>
      <div class="mini-pill">
        <span class="hint">每秒收益</span>
        <strong>{{ privacyMode ? '¥***.**/秒' : `¥${perSecondRate.toFixed(4)}/秒` }}</strong>
      </div>
      <div class="mini-pill">
        <span class="hint">本月出勤</span>
        <strong>第 {{ todayOrdinal }} 个工作日</strong>
      </div>
    </div>
  </section>
</template>

<script setup>
import { computed } from 'vue'

const props = defineProps({
  todayEarnedTotal: { type: Number, default: 0 },
  todayTargetTotal: { type: Number, default: 0 },
  todayBonus: { type: Number, default: 0 },
  todayRatio: { type: Number, default: 0 },
  totalMs: { type: Number, default: 0 },
  perSecondRate: { type: Number, default: 0 },
  elapsedFormatted: { type: String, default: '00:00:00.000' },
  statusText: { type: String, default: '计算中' },
  reason: { type: String, default: '正常班' },
  payMode: { type: String, default: 'daily' },
  isWorkDay: { type: Boolean, default: true },
  monthEarned: { type: Number, default: 0 },
  todayOrdinal: { type: Number, default: 1 },
  beijingSecond: { type: Number, default: 0 },
  beijingMs: { type: Number, default: 0 },
  accentColor: { type: String, default: '#38bdf8' },
  secondaryColor: { type: String, default: '#6366f1' },
  privacyMode: { type: Boolean, default: false },
  ecoMode: { type: Boolean, default: false }
})

defineEmits(['go-settings', 'go-month'])

const radius = 142
const circumference = 2 * Math.PI * radius
const clampedRatio = computed(() => Math.max(0, Math.min(1, props.todayRatio)))
const dashOffset = computed(() => circumference * (1 - clampedRatio.value))
const progressAngle = computed(() => clampedRatio.value * 360)
const secondAngle = computed(() => {
  const s = props.ecoMode ? props.beijingSecond : (props.beijingSecond + props.beijingMs / 1000)
  return (s / 60) * 360
})

function formatFen(val) {
  return (Math.round((Number(val || 0) + Number.EPSILON) * 100) / 100).toFixed(2)
}
</script>

<style scoped>
.dial-card {
  display: flex;
  flex-direction: column;
  justify-content: space-between;
  gap: 14px;
}
.dial-top-bar {
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: 8px;
  flex-wrap: wrap;
}
.tag-click {
  cursor: pointer;
}
.dial-stage {
  position: relative;
  width: min(328px, 100%);
  aspect-ratio: 1 / 1;
  margin: 0 auto;
  display: grid;
  place-items: center;
}
.dial-svg {
  width: 100%;
  height: 100%;
  color: var(--text);
}
.dial-center {
  position: absolute;
  inset: 44px;
  border-radius: 50%;
  display: flex;
  flex-direction: column;
  align-items: center;
  justify-content: center;
  text-align: center;
  gap: 6px;
  background: radial-gradient(circle, rgba(var(--card-rgb), var(--dial-center-inner, 0.45)) 0%, rgba(var(--card-rgb), var(--dial-center-outer, 0.14)) 100%);
  backdrop-filter: var(--dial-center-backdrop, blur(8px));
  -webkit-backdrop-filter: var(--dial-center-backdrop, blur(8px));
  padding: 12px;
}
.dial-status {
  font-size: 12px;
  font-weight: 700;
  padding: 3px 10px;
  border-radius: 999px;
  background: var(--soft-bg);
  border: 1px solid var(--border);
}
.dial-money {
  font-family: "JetBrains Mono", Consolas, monospace;
  font-size: clamp(34px, 4.4vw, 44px);
  font-weight: 800;
  color: var(--accent);
  line-height: 1.08;
  font-variant-numeric: tabular-nums;
  text-shadow: 0 2px 14px rgba(0, 0, 0, 0.3);
}
.dial-yen {
  font-size: 22px;
  margin-right: 2px;
}
.dial-target {
  font-size: 12px;
  color: var(--text);
  opacity: 0.9;
  font-family: "JetBrains Mono", Consolas, monospace;
}
.dial-bonus {
  color: var(--accent);
  font-weight: 700;
}
.dial-sub-stats {
  display: flex;
  gap: 6px;
  font-size: 12px;
  color: var(--muted);
  font-family: "JetBrains Mono", Consolas, monospace;
  font-variant-numeric: tabular-nums;
}
.dial-bottom-kpis {
  display: grid;
  grid-template-columns: repeat(3, 1fr);
  gap: 8px;
}
.mini-pill {
  padding: 8px 5px;
  border-radius: 12px;
  background: var(--soft-bg);
  border: 1px solid var(--border);
  display: grid;
  gap: 2px;
  text-align: center;
  font-size: 12px;
  min-width: 0;
}
.mini-pill strong {
  font-family: "JetBrains Mono", Consolas, monospace;
  font-variant-numeric: tabular-nums;
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
}
@media (max-width: 520px) {
  .dial-bottom-kpis {
    grid-template-columns: 1fr;
  }
}
</style>
