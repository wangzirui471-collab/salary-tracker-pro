<template>
  <section class="glass-card dial-card">
    <div class="dial-top-bar">
      <div style="display: flex; align-items: center; gap: 6px; flex-wrap: wrap;">
        <span class="tag">下班倒计时表盘</span>
        <span class="tag">{{ statusText }}</span>
      </div>
      <span class="hint" style="font-family: monospace;">
        {{ isWorkDay ? `下班进度 ${(todayRatio * 100).toFixed(1)}%` : '今日全天自由' }}
      </span>
    </div>

    <!-- 与左侧完全对称的下班倒计时圆形表盘时钟 -->
    <div class="dial-stage">
      <svg class="dial-svg" viewBox="0 0 360 360">
        <defs>
          <linearGradient id="offWorkGrad" x1="0%" y1="0%" x2="100%" y2="100%">
            <stop offset="0%" :stop-color="accentColor" />
            <stop offset="100%" :stop-color="secondaryColor" />
          </linearGradient>
          <filter id="offGlowBlur" x="-20%" y="-20%" width="140%" height="140%">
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

        <!-- 今日下班推进发光圆弧 -->
        <circle
          cx="180"
          cy="180"
          r="142"
          fill="none"
          stroke="url(#offWorkGrad)"
          stroke-width="10"
          stroke-linecap="round"
          :stroke-dasharray="circumference"
          :stroke-dashoffset="dashOffset"
          transform="rotate(-90 180 180)"
          filter="url(#offGlowBlur)"
        />

        <!-- 实时走秒脉冲圆点 -->
        <g :transform="`rotate(${secondAngle} 180 180)`">
          <circle cx="180" cy="22" r="4" :fill="accentColor" filter="url(#offGlowBlur)" />
        </g>

        <!-- 下班进度指针 -->
        <g :transform="`rotate(${progressAngle} 180 180)`" filter="url(#offGlowBlur)">
          <line x1="180" y1="180" x2="180" y2="48" :stroke="secondaryColor" stroke-width="2.5" stroke-opacity="0.7" stroke-linecap="round" />
          <circle cx="180" cy="38" r="6.5" :fill="secondaryColor" stroke="#fff" stroke-width="2" />
        </g>
      </svg>

      <!-- 表盘中央倒计时数字区 -->
      <div class="dial-center">
        <div class="dial-status">{{ headline }}</div>
        <div class="dial-countdown">{{ mainDigits }}</div>
        <div class="dial-target" v-if="isWorkDay">
          距完全下班还剩 {{ totalRemainingText }}
        </div>
        <div class="dial-target" v-else>享受愉快的休息时光</div>
        <div class="dial-comfort">{{ comfortWord }}</div>
      </div>
    </div>

    <!-- 下方紧凑分段倒计时列表（上午班 / 下午班 / 晚上加班） -->
    <div class="segment-mini-list">
      <div v-if="segments.length === 0" class="hint" style="text-align: center; padding: 8px 0;">
        今日无上班安排
      </div>
      <div
        v-for="(seg, idx) in segments"
        :key="idx"
        class="seg-mini-row"
        :class="{ active: seg.state === 'active', done: seg.state === 'done' }"
      >
        <div class="seg-mini-left">
          <strong>{{ seg.label }}</strong>
          <span class="hint">{{ seg.startStr }}-{{ seg.endStr }}</span>
        </div>
        <span class="seg-mini-cd">{{ seg.countdownText }}</span>
      </div>
    </div>
  </section>
</template>

<script setup>
import { computed } from 'vue'

const props = defineProps({
  headline: { type: String, default: '距离今日下班还有' },
  mainDigits: { type: String, default: '00:00:00' },
  statusText: { type: String, default: '计算中' },
  todayRatio: { type: Number, default: 0 },
  totalMs: { type: Number, default: 0 },
  elapsedMs: { type: Number, default: 0 },
  isWorkDay: { type: Boolean, default: true },
  segments: { type: Array, default: () => [] },
  beijingSecond: { type: Number, default: 0 },
  beijingMs: { type: Number, default: 0 },
  accentColor: { type: String, default: '#38bdf8' },
  secondaryColor: { type: String, default: '#6366f1' }
})

const radius = 142
const circumference = 2 * Math.PI * radius
const clampedRatio = computed(() => Math.max(0, Math.min(1, props.todayRatio)))
const dashOffset = computed(() => circumference * (1 - clampedRatio.value))
const progressAngle = computed(() => clampedRatio.value * 360)
const secondAngle = computed(() => ((props.beijingSecond + props.beijingMs / 1000) / 60) * 360)

const totalRemainingText = computed(() => {
  const rem = Math.max(0, props.totalMs - props.elapsedMs)
  const h = Math.floor(rem / 3600000)
  const m = Math.floor((rem % 3600000) / 60000)
  const s = Math.floor((rem % 60000) / 1000)
  return `${String(h).padStart(2, '0')}:${String(m).padStart(2, '0')}:${String(s).padStart(2, '0')}`
})

const comfortWord = computed(() => {
  if (!props.isWorkDay) return '☕ 好好休息，别想工作'
  if (clampedRatio.value >= 1) return '🎉 下班啦！今天辛苦了'
  if (clampedRatio.value >= 0.75) return '🌅 曙光就在前方，冲刺收尾！'
  if (clampedRatio.value >= 0.5) return '✨ 已熬过一半，下班不远啦'
  if (clampedRatio.value >= 0.2) return '🥤 喝口水伸个懒腰，稳步挣钱'
  return '🌱 元气满满开启新的一天'
})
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
  font-size: 11px;
  font-weight: 700;
  padding: 3px 10px;
  border-radius: 999px;
  background: var(--soft-bg);
  border: 1px solid var(--border);
}
.dial-countdown {
  font-family: "JetBrains Mono", Consolas, monospace;
  font-size: clamp(30px, 4vw, 38px);
  font-weight: 800;
  color: var(--secondary);
  line-height: 1.08;
  font-variant-numeric: tabular-nums;
  text-shadow: 0 2px 14px rgba(0, 0, 0, 0.3);
}
.dial-target {
  font-size: 12px;
  color: var(--text);
  opacity: 0.92;
  font-family: "JetBrains Mono", Consolas, monospace;
}
.dial-comfort {
  font-size: 11px;
  color: var(--muted);
}
.segment-mini-list {
  display: grid;
  gap: 6px;
}
.seg-mini-row {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
  padding: 7px 11px;
  border-radius: 10px;
  background: var(--soft-bg);
  border: 1px solid transparent;
  font-size: 12px;
}
.seg-mini-row.active {
  border-color: var(--accent);
}
.seg-mini-row.done {
  opacity: 0.6;
}
.seg-mini-left {
  display: flex;
  align-items: center;
  gap: 6px;
}
.seg-mini-cd {
  font-family: "JetBrains Mono", Consolas, monospace;
  font-weight: 700;
  color: var(--accent);
  font-variant-numeric: tabular-nums;
}
</style>
