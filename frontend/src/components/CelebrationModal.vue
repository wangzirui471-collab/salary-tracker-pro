<template>
  <Teleport to="body">
    <div v-if="visible" class="celebrate-mask" :style="themeVars" @click.self="close">
      <!-- 柔和缓慢飘落的星光与樱花粒子 -->
      <div class="particle-layer" aria-hidden="true">
        <span
          v-for="p in particles"
          :key="p.id"
          class="particle-dot"
          :style="{
            left: p.left + '%',
            animationDelay: p.delay + 's',
            animationDuration: p.duration + 's',
            fontSize: p.size + 'px'
          }"
        >
          {{ p.symbol }}
        </span>
      </div>

      <div class="celebrate-card">
        <div class="celebrate-aura"></div>

        <!-- 上班深呼吸解压模式 -->
        <template v-if="breathingMode">
          <div class="breath-title">🌿 放下工作紧绷，跟着光环深呼吸 10 秒</div>
          <div class="breath-stage">
            <div class="breath-ring" :class="breathPhaseClass">
              <div class="breath-core">
                <div style="font-size: 18px; font-weight: 800;">{{ breathPhaseText }}</div>
                <div style="font-size: 13px; opacity: 0.82;">还剩 {{ breathSecLeft }} 秒</div>
              </div>
            </div>
          </div>
          <p class="celebrate-quote">赚钱是为了让自己更自由地生活，现在的你已经做得很棒啦 ✨</p>
          <div class="celebrate-actions">
            <button class="btn btn-primary" @click="breathingMode = false">感觉好多了，返回</button>
            <button class="btn" @click="close">收下鼓励</button>
          </div>
        </template>

        <!-- 正常治愈庆祝展示 -->
        <template v-else>
          <div class="celebrate-badge-tag">{{ badgeText }}</div>
          <div class="celebrate-icon-wrap">{{ icon }}</div>
          <h2 class="celebrate-title">{{ title }}</h2>
          <p v-if="subtitle" class="celebrate-sub">{{ subtitle }}</p>

          <div class="celebrate-quote-box">
            <div class="quote-text">“{{ quote }}”</div>
          </div>

          <div class="celebrate-actions">
            <button class="btn btn-primary" style="padding: 10px 22px;" @click="close">
              ✨ 开心收下这份小确幸
            </button>
            <button class="btn" @click="startBreathing">
              🌿 深呼吸解压 10 秒
            </button>
          </div>
        </template>
      </div>
    </div>
  </Teleport>
</template>

<script setup>
import { ref, computed, watch, onUnmounted } from 'vue'

const props = defineProps({
  visible: { type: Boolean, default: false },
  icon: { type: String, default: '🎉' },
  badgeText: { type: String, default: '温暖成就达成' },
  title: { type: String, default: '' },
  subtitle: { type: String, default: '' },
  quote: { type: String, default: '每一秒的坚持，都在悄悄变成你向往的风景。' },
  soundEnabled: { type: Boolean, default: true },
  themeVars: { type: Object, default: () => ({}) }
})

const emit = defineEmits(['close'])

const SYMBOLS = ['✨', '🌸', '⭐', '🫧', '💛', '🌿']
const particles = Array.from({ length: 22 }, (_, i) => ({
  id: i,
  left: (i * 4.7 + (i % 3) * 2) % 98,
  delay: (i * 0.25) % 3,
  duration: 4.5 + (i % 4) * 1.1,
  size: 14 + (i % 4) * 4,
  symbol: SYMBOLS[i % SYMBOLS.length]
}))

const breathingMode = ref(false)
const breathSecLeft = ref(10)
let breathTimer = null

const breathPhaseText = computed(() => {
  const s = 10 - breathSecLeft.value
  if (s < 4) return '慢慢吸气...'
  if (s < 6) return '轻轻屏息...'
  return '缓缓呼气...'
})

const breathPhaseClass = computed(() => {
  const s = 10 - breathSecLeft.value
  if (s < 4) return 'inhale'
  if (s < 6) return 'hold'
  return 'exhale'
})

// 用 Web Audio 合成轻柔治愈的风铃大三和弦（零外部依赖、护耳低音量）
function playGentleChime() {
  if (!props.soundEnabled) return
  try {
    const AudioCtx = window.AudioContext || window.webkitAudioContext
    if (!AudioCtx) return
    const ctx = new AudioCtx()
    const notes = [523.25, 659.25, 783.99, 1046.5] // C5 E5 G5 C6
    notes.forEach((freq, idx) => {
      const osc = ctx.createOscillator()
      const gain = ctx.createGain()
      osc.type = 'sine'
      osc.frequency.value = freq
      const start = ctx.currentTime + idx * 0.09
      gain.gain.setValueAtTime(0.0001, start)
      gain.gain.exponentialRampToValueAtTime(0.06, start + 0.04)
      gain.gain.exponentialRampToValueAtTime(0.0001, start + 0.75)
      osc.connect(gain)
      gain.connect(ctx.destination)
      osc.start(start)
      osc.stop(start + 0.8)
    })
  } catch {
    // 浏览器若禁止自动播放则静默跳过
  }
}

function startBreathing() {
  breathingMode.value = true
  breathSecLeft.value = 10
  if (breathTimer) clearInterval(breathTimer)
  breathTimer = setInterval(() => {
    if (breathSecLeft.value > 1) {
      breathSecLeft.value--
    } else {
      clearInterval(breathTimer)
      breathTimer = null
      breathingMode.value = false
    }
  }, 1000)
}

function close() {
  if (breathTimer) {
    clearInterval(breathTimer)
    breathTimer = null
  }
  breathingMode.value = false
  emit('close')
}

watch(() => props.visible, (val) => {
  if (val) {
    breathingMode.value = false
    playGentleChime()
  } else if (breathTimer) {
    clearInterval(breathTimer)
    breathTimer = null
  }
})

onUnmounted(() => {
  if (breathTimer) clearInterval(breathTimer)
})
</script>

<style scoped>
.celebrate-mask {
  position: fixed;
  inset: 0;
  z-index: 80;
  background: rgba(10, 14, 28, 0.55);
  backdrop-filter: blur(10px);
  display: grid;
  place-items: center;
  padding: 16px;
  overflow: hidden;
}

.particle-layer {
  position: absolute;
  inset: 0;
  pointer-events: none;
  overflow: hidden;
}

.particle-dot {
  position: absolute;
  top: -10%;
  opacity: 0;
  animation-name: gentleFall;
  animation-timing-function: ease-in-out;
  animation-iteration-count: infinite;
}

@keyframes gentleFall {
  0% { transform: translateY(0) rotate(0deg); opacity: 0; }
  15% { opacity: 0.85; }
  85% { opacity: 0.75; }
  100% { transform: translateY(110vh) rotate(180deg); opacity: 0; }
}

.celebrate-card {
  position: relative;
  width: 100%;
  max-width: 460px;
  border-radius: 26px;
  padding: 28px 26px;
  text-align: center;
  background: rgba(var(--card-rgb, 15, 23, 42), 0.92);
  border: 1px solid rgba(255, 255, 255, 0.28);
  color: var(--text, #f8fafc);
  box-shadow: 0 28px 70px rgba(0, 0, 0, 0.45), inset 0 1px 0 rgba(255, 255, 255, 0.3);
  display: grid;
  gap: 14px;
  overflow: hidden;
}

.celebrate-aura {
  position: absolute;
  inset: -40%;
  background: radial-gradient(circle, rgba(251, 191, 36, 0.16) 0%, rgba(56, 189, 248, 0.12) 40%, transparent 70%);
  pointer-events: none;
}

.celebrate-badge-tag {
  margin: 0 auto;
  padding: 4px 12px;
  border-radius: 999px;
  font-size: 12px;
  font-weight: 700;
  background: linear-gradient(135deg, var(--accent, #38bdf8), var(--secondary, #a78bfa));
  color: #fff;
}

.celebrate-icon-wrap {
  font-size: 54px;
  line-height: 1.1;
  filter: drop-shadow(0 6px 16px rgba(0, 0, 0, 0.25));
}

.celebrate-title {
  font-size: 22px;
  font-weight: 800;
}

.celebrate-sub {
  font-size: 14px;
  color: var(--accent, #38bdf8);
  font-weight: 700;
}

.celebrate-quote-box {
  padding: 14px 16px;
  border-radius: 16px;
  background: var(--soft-bg, rgba(255, 255, 255, 0.1));
  border: 1px solid var(--border, rgba(255, 255, 255, 0.2));
}

.quote-text {
  font-size: 14px;
  line-height: 1.65;
  opacity: 0.95;
}

.celebrate-actions {
  display: flex;
  flex-wrap: wrap;
  gap: 10px;
  justify-content: center;
  margin-top: 4px;
}

/* 深呼吸光环 */
.breath-title {
  font-size: 16px;
  font-weight: 800;
}

.breath-stage {
  height: 170px;
  display: grid;
  place-items: center;
}

.breath-ring {
  width: 110px;
  height: 110px;
  border-radius: 50%;
  background: radial-gradient(circle, rgba(52, 211, 153, 0.45), rgba(56, 189, 248, 0.25));
  border: 2px solid rgba(110, 231, 183, 0.8);
  display: grid;
  place-items: center;
  transition: transform 3.8s ease-in-out, box-shadow 2s ease;
  box-shadow: 0 0 32px rgba(52, 211, 153, 0.35);
}

.breath-ring.inhale {
  transform: scale(1.42);
}

.breath-ring.hold {
  transform: scale(1.42);
  box-shadow: 0 0 46px rgba(56, 189, 248, 0.55);
}

.breath-ring.exhale {
  transform: scale(0.95);
}

.breath-core {
  text-align: center;
}
</style>
