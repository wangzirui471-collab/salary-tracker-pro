<template>
  <svg
    class="brand-logo-svg"
    :class="{ animated }"
    :width="size"
    :height="size"
    viewBox="0 0 128 128"
    fill="none"
    xmlns="http://www.w3.org/2000/svg"
    aria-label="实时工资看板专属标志"
  >
    <defs>
      <linearGradient :id="`${uid}_bg`" x1="12" y1="8" x2="116" y2="120" gradientUnits="userSpaceOnUse">
        <stop offset="0%" stop-color="#0f172a" />
        <stop offset="52%" stop-color="#1e1b4b" />
        <stop offset="100%" stop-color="#092338" />
      </linearGradient>
      <linearGradient :id="`${uid}_shine`" x1="20" y1="10" x2="90" y2="75" gradientUnits="userSpaceOnUse">
        <stop offset="0%" stop-color="#ffffff" stop-opacity="0.24" />
        <stop offset="100%" stop-color="#ffffff" stop-opacity="0" />
      </linearGradient>
      <linearGradient :id="`${uid}_arc`" x1="64" y1="20" x2="20" y2="84" gradientUnits="userSpaceOnUse">
        <stop offset="0%" :stop-color="accentColor" />
        <stop offset="55%" stop-color="#34d399" />
        <stop offset="100%" :stop-color="secondaryColor" />
      </linearGradient>
      <linearGradient :id="`${uid}_yen`" x1="64" y1="36" x2="64" y2="96" gradientUnits="userSpaceOnUse">
        <stop offset="0%" stop-color="#fef3c7" />
        <stop offset="55%" :stop-color="secondaryColor" />
        <stop offset="100%" stop-color="#f59e0b" />
      </linearGradient>
      <filter :id="`${uid}_glow`" x="-25%" y="-25%" width="150%" height="150%">
        <feGaussianBlur stdDeviation="2.6" result="blur" />
        <feMerge>
          <feMergeNode in="blur" />
          <feMergeNode in="SourceGraphic" />
        </feMerge>
      </filter>
    </defs>

    <!-- 超椭圆基底与玻璃高光 -->
    <rect x="6" y="6" width="116" height="116" rx="30" :fill="`url(#${uid}_bg)`" />
    <rect x="7" y="7" width="114" height="114" rx="29" :stroke="accentColor" stroke-opacity="0.42" stroke-width="2" />
    <path d="M36 7 H92 C108 7 121 20 121 36 V44 C92 56 42 56 7 42 V36 C7 20 20 7 36 7 Z" :fill="`url(#${uid}_shine)`" />

    <!-- 时钟刻度盘底环 -->
    <circle cx="64" cy="64" r="42" stroke="#ffffff" stroke-opacity="0.14" stroke-width="6.5" />
    <circle cx="64" cy="14" r="2.2" fill="#94a3b8" fill-opacity="0.7" />
    <circle cx="114" cy="64" r="2.2" fill="#94a3b8" fill-opacity="0.7" />
    <circle cx="64" cy="114" r="2.2" fill="#94a3b8" fill-opacity="0.7" />
    <circle cx="14" cy="64" r="2.2" fill="#94a3b8" fill-opacity="0.7" />

    <!-- 主题渐变进度弧与公转光珠 -->
    <g class="orbit-group">
      <circle
        cx="64"
        cy="64"
        r="42"
        :stroke="`url(#${uid}_arc)`"
        stroke-width="6.5"
        stroke-linecap="round"
        stroke-dasharray="198 264"
        transform="rotate(-90 64 64)"
        :filter="`url(#${uid}_glow)`"
      />
      <circle cx="22" cy="64" r="6" :fill="secondaryColor" fill-opacity="0.38" />
      <circle cx="22" cy="64" r="4" fill="#ffffff" :stroke="secondaryColor" stroke-width="2" />
    </g>

    <!-- 居中现代圆角“¥”金属渐变符号 -->
    <g :filter="`url(#${uid}_glow)`">
      <path d="M47 40 L64 60 L81 40" :stroke="`url(#${uid}_yen)`" stroke-width="7.8" stroke-linecap="round" stroke-linejoin="round" />
      <path d="M64 59 V91" :stroke="`url(#${uid}_yen)`" stroke-width="7.8" stroke-linecap="round" />
      <path d="M48 64 H80" :stroke="`url(#${uid}_yen)`" stroke-width="7" stroke-linecap="round" />
      <path d="M50 76 H78" :stroke="`url(#${uid}_yen)`" stroke-width="7" stroke-linecap="round" />
    </g>

    <!-- 右上角闪耀四角希望星芒 -->
    <path
      class="hope-star"
      d="M95 21 L97.6 28.4 L105 31 L97.6 33.6 L95 41 L92.4 33.6 L85 31 L92.4 28.4 Z"
      fill="#fef3c7"
      :filter="`url(#${uid}_glow)`"
    />
  </svg>
</template>

<script setup>
defineProps({
  size: { type: [Number, String], default: 40 },
  accentColor: { type: String, default: '#38bdf8' },
  secondaryColor: { type: String, default: '#fbbf24' },
  animated: { type: Boolean, default: true }
})

// 为每个实例生成唯一 SVG ID 前缀，避免同一页面多个实例发生渐变冲突
const uid = `bl_${Math.random().toString(36).slice(2, 9)}`
</script>

<style scoped>
.brand-logo-svg {
  display: block;
  flex-shrink: 0;
  filter: drop-shadow(0 6px 14px rgba(0, 0, 0, 0.28));
  transition: transform 0.25s ease;
}

.brand-logo-svg.animated .orbit-group {
  transform-origin: 64px 64px;
  animation: gentleOrbit 18s linear infinite;
}

.brand-logo-svg.animated:hover {
  transform: scale(1.06);
}

.brand-logo-svg.animated:hover .orbit-group {
  animation-duration: 5s;
}

.brand-logo-svg.animated .hope-star {
  transform-origin: 95px 31px;
  animation: starTwinkle 2.8s ease-in-out infinite;
}

@keyframes gentleOrbit {
  from { transform: rotate(0deg); }
  to { transform: rotate(360deg); }
}

@keyframes starTwinkle {
  0%, 100% { opacity: 0.88; transform: scale(1); }
  50% { opacity: 1; transform: scale(1.16); }
}
</style>
