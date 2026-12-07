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
        <span class="drb-pct">{{ Math.round(scale * 100) }}%</span>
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
import { ref, computed } from 'vue'

const props = defineProps({
  title: { type: String, default: '表盘' },
  editing: { type: Boolean, default: false },
  freeMode: { type: Boolean, default: false },
  rect: {
    type: Object,
    default: () => ({ leftPct: 4, topPct: 14, scale: 1 })
  }
})

const emit = defineEmits(['ensure-free', 'update:rect', 'commit'])

const boxRef = ref(null)
const isDragging = ref(false)

const scale = computed(() => Math.min(1.35, Math.max(0.65, Number(props.rect?.scale ?? 1))))

const boxStyle = computed(() => {
  const s = scale.value
  if (props.freeMode) {
    return {
      left: `${props.rect.leftPct}%`,
      top: `${props.rect.topPct}%`,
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
    scale: scale.value
  }
}

defineExpose({ measureCurrentPct })

function clamp(val, min, max) {
  return Math.min(max, Math.max(min, val))
}

function stepScale(delta) {
  if (!props.freeMode) {
    emit('ensure-free')
  }
  const nextScale = Number(clamp(scale.value + delta, 0.65, 1.35).toFixed(2))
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
  const origLeftPx = (startRect.leftPct / 100) * vw
  const origTopPx = (startRect.topPct / 100) * vh
  const boxW = (boxRef.value?.offsetWidth || 380) * scale.value
  const boxH = (boxRef.value?.offsetHeight || 420) * scale.value

  isDragging.value = true
  const target = e.currentTarget
  target.setPointerCapture?.(e.pointerId)

  const onMove = (ev) => {
    const dx = ev.clientX - startX
    const dy = ev.clientY - startY
    const maxLeftPx = Math.max(20, vw - Math.min(boxW, vw * 0.85))
    const maxTopPx = Math.max(20, vh - Math.min(boxH * 0.45, vh * 0.82))
    const nextLeftPx = clamp(origLeftPx + dx, 6, maxLeftPx)
    const nextTopPx = clamp(origTopPx + dy, 8, maxTopPx)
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
  const baseWidth = boxRef.value?.offsetWidth || 380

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
  background: rgba(var(--card-rgb, 15, 23, 42), 0.92);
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
