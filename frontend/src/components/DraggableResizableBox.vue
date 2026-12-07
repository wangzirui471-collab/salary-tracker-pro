<template>
  <div
    ref="boxRef"
    class="drb-box"
    :class="{
      'is-editing': editing,
      'is-free': freeMode,
      'is-dragging': isDragging
    }"
    :style="boxStyle"
  >
    <!-- 编辑态顶部拖动手柄与快捷缩放条 -->
    <div
      v-if="editing"
      class="drb-toolbar"
      @pointerdown="onDragStart"
      title="按住这里自由拖动位置"
    >
      <span class="drb-handle">⋮⋮ 拖动 · {{ title }}</span>
      <div class="drb-scale-ctrl" @pointerdown.stop>
        <button class="drb-btn" @click="stepScale(-0.05)" title="缩小">−</button>
        <span class="drb-pct">{{ Math.round(rawScale * 100) }}%</span>
        <button class="drb-btn" @click="stepScale(0.05)" title="放大">+</button>
      </div>
    </div>

    <!-- 包裹的表盘内容 -->
    <div class="drb-content">
      <slot></slot>
    </div>

    <!-- 编辑态右下角无级缩放角标 -->
    <div
      v-if="editing"
      class="drb-resizer"
      @pointerdown.stop="onResizeStart"
      title="按住斜向拖动调整大小"
    >
      ◢
    </div>
  </div>
</template>

<script setup>
import { ref, computed, onMounted, onUnmounted } from 'vue'

const props = defineProps({
  title: { type: String, default: '表盘' },
  editing: { type: Boolean, default: false },
  freeMode: { type: Boolean, default: false },
  minTopPx: { type: Number, default: 112 },
  rect: {
    type: Object,
    default: () => ({ leftPct: 4, topPct: 14, scale: 1 })
  }
})

const emit = defineEmits(['ensure-free', 'update:rect', 'commit'])

const boxRef = ref(null)
const isDragging = ref(false)
const viewportW = ref(typeof window !== 'undefined' ? window.innerWidth : 1440)
const viewportH = ref(typeof window !== 'undefined' ? window.innerHeight : 900)
const baseW = ref(390)
const baseH = ref(470)

let resizeObserver = null

function updateViewportAndBase() {
  viewportW.value = Math.max(320, window.innerWidth)
  viewportH.value = Math.max(320, window.innerHeight)
  if (boxRef.value) {
    baseW.value = boxRef.value.offsetWidth || 390
    baseH.value = boxRef.value.offsetHeight || 470
  }
}

onMounted(() => {
  updateViewportAndBase()
  window.addEventListener('resize', updateViewportAndBase)
  if (typeof ResizeObserver !== 'undefined' && boxRef.value) {
    resizeObserver = new ResizeObserver(() => {
      if (boxRef.value) {
        baseW.value = boxRef.value.offsetWidth || 390
        baseH.value = boxRef.value.offsetHeight || 470
      }
    })
    resizeObserver.observe(boxRef.value)
  }
})

onUnmounted(() => {
  window.removeEventListener('resize', updateViewportAndBase)
  if (resizeObserver) {
    resizeObserver.disconnect()
    resizeObserver = null
  }
})

function clamp(val, min, max) {
  return Math.min(max, Math.max(min, val))
}

const rawScale = computed(() => clamp(Number(props.rect?.scale ?? 1), 0.65, 1.35))

// 仅在渲染阶段做视口保护（绝不覆写用户原本在大屏保存的 rect.scale）
const effectiveScale = computed(() => {
  const s = rawScale.value
  const vw = viewportW.value
  const vh = viewportH.value
  if (vw <= 768) return 1
  const safeTop = props.editing ? Math.max(props.minTopPx, 108) : props.minTopPx
  const maxWidthScale = Math.max(0.65, (vw * 0.455) / Math.max(1, baseW.value))
  const maxHeightScale = Math.max(0.65, (vh - safeTop - 22) / Math.max(1, baseH.value))
  const fitCap = props.freeMode
    ? Math.min(maxWidthScale, maxHeightScale, 1.35)
    : Math.min(maxHeightScale, 1.35)
  return Number(clamp(s, 0.65, Math.max(0.65, fitCap)).toFixed(3))
})

const clampedFreePos = computed(() => {
  const vw = viewportW.value
  const vh = viewportH.value
  const s = effectiveScale.value
  const renderedW = baseW.value * s
  const renderedH = baseH.value * s
  const minTop = props.editing ? Math.max(props.minTopPx, 108) : props.minTopPx
  const maxLeft = Math.max(12, vw - renderedW - 12)
  const maxTop = Math.max(minTop, vh - Math.min(renderedH, vh - minTop - 16) - 16)
  const rawLeft = (Number(props.rect?.leftPct ?? 4) / 100) * vw
  const rawTop = (Number(props.rect?.topPct ?? 14) / 100) * vh
  return {
    leftPx: clamp(rawLeft, 12, maxLeft),
    topPx: clamp(rawTop, minTop, maxTop)
  }
})

const boxStyle = computed(() => {
  const s = effectiveScale.value
  if (props.freeMode) {
    return {
      left: `${clampedFreePos.value.leftPx}px`,
      top: `${clampedFreePos.value.topPx}px`,
      transform: `scale(${s})`,
      transformOrigin: 'top left'
    }
  }
  return {
    transform: s !== 1 ? `scale(${s})` : 'none',
    transformOrigin: 'top center'
  }
})

function measureCurrentPct() {
  if (!boxRef.value) return null
  const r = boxRef.value.getBoundingClientRect()
  const vw = Math.max(1, window.innerWidth)
  const vh = Math.max(1, window.innerHeight)
  return {
    leftPct: Number(((r.left / vw) * 100).toFixed(2)),
    topPct: Number(((r.top / vh) * 100).toFixed(2)),
    scale: rawScale.value
  }
}

defineExpose({ measureCurrentPct })

function stepScale(delta) {
  if (!props.freeMode) {
    emit('ensure-free')
  }
  const nextScale = Number(clamp(rawScale.value + delta, 0.65, 1.35).toFixed(2))
  emit('update:rect', { ...props.rect, scale: nextScale })
  emit('commit')
}

function onDragStart(e) {
  if (!props.editing) return
  e.preventDefault()

  let startRect = { ...props.rect }
  if (!props.freeMode) {
    emit('ensure-free')
    const measured = measureCurrentPct()
    if (measured) startRect = measured
  }

  const vw = Math.max(1, window.innerWidth)
  const vh = Math.max(1, window.innerHeight)
  const startX = e.clientX
  const startY = e.clientY
  const origLeftPx = clampedFreePos.value.leftPx
  const origTopPx = clampedFreePos.value.topPx
  const s = effectiveScale.value
  const renderedW = (boxRef.value?.offsetWidth || 390) * s
  const renderedH = (boxRef.value?.offsetHeight || 470) * s
  const minTop = Math.max(props.minTopPx, 108)

  isDragging.value = true
  const target = e.currentTarget
  target.setPointerCapture?.(e.pointerId)

  const onMove = (ev) => {
    const dx = ev.clientX - startX
    const dy = ev.clientY - startY
    const maxLeftPx = Math.max(12, vw - renderedW - 12)
    const maxTopPx = Math.max(minTop, vh - Math.min(renderedH, vh - minTop - 16) - 16)
    const nextLeftPx = clamp(origLeftPx + dx, 12, maxLeftPx)
    const nextTopPx = clamp(origTopPx + dy, minTop, maxTopPx)
    emit('update:rect', {
      ...startRect,
      leftPct: Number(((nextLeftPx / vw) * 100).toFixed(2)),
      topPct: Number(((nextTopPx / vh) * 100).toFixed(2))
    })
  }

  const onUp = () => {
    isDragging.value = false
    window.removeEventListener('pointermove', onMove)
    window.removeEventListener('pointerup', onUp)
    window.removeEventListener('pointercancel', onUp)
    emit('commit')
  }

  window.addEventListener('pointermove', onMove)
  window.addEventListener('pointerup', onUp)
  window.addEventListener('pointercancel', onUp)
}

function onResizeStart(e) {
  if (!props.editing) return
  e.preventDefault()

  let startRect = { ...props.rect }
  if (!props.freeMode) {
    emit('ensure-free')
    const measured = measureCurrentPct()
    if (measured) startRect = measured
  }

  const startX = e.clientX
  const startY = e.clientY
  const origScale = Number(startRect.scale ?? 1)
  const baseWidth = boxRef.value?.offsetWidth || 390

  isDragging.value = true
  const target = e.currentTarget
  target.setPointerCapture?.(e.pointerId)

  const onMove = (ev) => {
    const delta = ((ev.clientX - startX) + (ev.clientY - startY)) * 0.5
    const nextScale = Number(clamp(origScale + delta / baseWidth, 0.65, 1.35).toFixed(2))
    emit('update:rect', { ...startRect, scale: nextScale })
  }

  const onUp = () => {
    isDragging.value = false
    window.removeEventListener('pointermove', onMove)
    window.removeEventListener('pointerup', onUp)
    window.removeEventListener('pointercancel', onUp)
    emit('commit')
  }

  window.addEventListener('pointermove', onMove)
  window.addEventListener('pointerup', onUp)
  window.addEventListener('pointercancel', onUp)
}
</script>

<style scoped>
.drb-box {
  position: relative;
  width: 100%;
  transition: box-shadow 0.2s ease;
}

.drb-box.is-free {
  position: fixed;
  width: 390px;
  max-width: 92vw;
  z-index: 20;
  margin: 0;
}

.drb-box.is-editing {
  outline: 2px dashed var(--accent, #38bdf8);
  outline-offset: 6px;
  border-radius: var(--radius, 20px);
}

.drb-box.is-dragging {
  z-index: 45;
  user-select: none;
}

.drb-toolbar {
  position: absolute;
  top: -36px;
  left: 0;
  right: 0;
  height: 30px;
  padding: 0 10px;
  border-radius: 999px;
  background: rgba(var(--card-rgb, 15, 23, 42), 0.94);
  border: 1px solid var(--accent, #38bdf8);
  color: var(--text, #f8fafc);
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
  font-size: 12px;
  font-weight: 700;
  cursor: grab;
  user-select: none;
  box-shadow: 0 6px 18px rgba(0, 0, 0, 0.35);
  z-index: 5;
}

.drb-toolbar:active {
  cursor: grabbing;
}

.drb-handle {
  white-space: nowrap;
  overflow: hidden;
  text-overflow: ellipsis;
}

.drb-scale-ctrl {
  display: inline-flex;
  align-items: center;
  gap: 4px;
}

.drb-btn {
  width: 22px;
  height: 22px;
  border-radius: 50%;
  border: 1px solid var(--border, rgba(255, 255, 255, 0.25));
  background: var(--soft-bg, rgba(255, 255, 255, 0.14));
  color: var(--text, #f8fafc);
  font-size: 14px;
  line-height: 1;
  font-weight: 800;
  cursor: pointer;
  display: grid;
  place-items: center;
}

.drb-btn:hover {
  background: var(--accent, #38bdf8);
  color: #fff;
}

.drb-pct {
  min-width: 38px;
  text-align: center;
  font-family: "JetBrains Mono", Consolas, monospace;
  font-size: 11px;
}

.drb-resizer {
  position: absolute;
  right: -6px;
  bottom: -6px;
  width: 26px;
  height: 26px;
  border-radius: 50%;
  background: linear-gradient(135deg, var(--accent, #38bdf8), var(--secondary, #6366f1));
  color: #fff;
  display: grid;
  place-items: center;
  font-size: 12px;
  cursor: nwse-resize;
  user-select: none;
  box-shadow: 0 4px 12px rgba(0, 0, 0, 0.35);
  z-index: 5;
}

@media (max-width: 768px) {
  .drb-box.is-free {
    position: relative !important;
    left: auto !important;
    top: auto !important;
    width: 100% !important;
    transform: none !important;
  }
}
</style>
