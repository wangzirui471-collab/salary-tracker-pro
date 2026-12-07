<template>
  <div class="opacity-panel" :class="{ 'is-popover': mode === 'popover' }">
    <div class="opacity-panel-head">
      <div>
        <div class="opacity-panel-title">🫧 组件透明度与毛玻璃质感设置</div>
        <div v-if="mode === 'card'" class="hint">
          自由调节组件整体通透度、背景底色浓淡、毛玻璃模糊度，也可分别单调各区域
        </div>
      </div>
      <div class="btn-row">
        <button class="btn btn-sm" @click="resetDefaults" title="恢复为经典磨砂默认透明度">恢复默认</button>
        <button v-if="mode === 'popover'" class="btn btn-sm" @click="$emit('close')" title="关闭调节浮窗 (Esc)">×</button>
      </div>
    </div>

    <!-- 4 套一键透明度质感预设 -->
    <div class="opacity-presets-grid">
      <button
        v-for="preset in OPACITY_PRESETS"
        :key="preset.id"
        type="button"
        class="opacity-preset-btn"
        :class="{ active: isPresetActive(preset) }"
        @click="applyPreset(preset)"
      >
        <span class="opacity-preset-label">{{ preset.label }}</span>
        <span class="opacity-preset-desc">{{ preset.desc }}</span>
      </button>
    </div>

    <!-- 4 条全局实时调节滑块 -->
    <div class="opacity-sliders-stack">
      <label v-for="item in GLOBAL_SLIDERS" :key="item.key" class="opacity-slider-row">
        <div class="opacity-slider-meta">
          <span class="opacity-slider-name">{{ item.label }}</span>
          <span class="opacity-slider-val">{{ item.format(skinConfig[item.key] ?? item.fallback) }}</span>
        </div>
        <input
          type="range"
          class="opacity-range"
          :min="item.min"
          :max="item.max"
          :step="item.step"
          :value="skinConfig[item.key] ?? item.fallback"
          @input="onGlobalInput(item.key, $event.target.value)"
          @change="$emit('save')"
        />
      </label>
    </div>

    <!-- 可折叠：按组件单独调节 -->
    <div class="opacity-advanced-wrap">
      <button type="button" class="opacity-advanced-toggle" @click="showPerComponent = !showPerComponent">
        <span>
          🎛️ 按组件单独调节
          <span v-if="hasAnyComponentOverride" class="opacity-override-dot">已单独设置</span>
        </span>
        <span class="hint">{{ showPerComponent ? '收起 ▴' : '展开微调 ▾' }}</span>
      </button>

      <div v-if="showPerComponent" class="opacity-advanced-body">
        <div v-for="comp in COMPONENT_ITEMS" :key="comp.key" class="opacity-comp-row">
          <div class="opacity-slider-meta">
            <span class="opacity-slider-name">{{ comp.label }}</span>
            <div class="btn-row">
              <span class="opacity-slider-val">
                {{
                  hasComponentValue(comp.key)
                    ? `${Math.round(Number(skinConfig[comp.key]) * 100)}%`
                    : `跟随整体 (${Math.round((skinConfig.componentOpacity ?? 1) * 100)}%)`
                }}
              </span>
              <button
                v-if="hasComponentValue(comp.key)"
                type="button"
                class="btn btn-sm opacity-follow-btn"
                @click="clearComponentOpacity(comp.key)"
              >
                跟随整体
              </button>
            </div>
          </div>
          <input
            type="range"
            class="opacity-range"
            min="0.15"
            max="1"
            step="0.01"
            :value="hasComponentValue(comp.key) ? skinConfig[comp.key] : (skinConfig.componentOpacity ?? 1)"
            @input="onComponentInput(comp.key, $event.target.value)"
            @change="$emit('save')"
          />
        </div>
      </div>
    </div>
  </div>
</template>

<script setup>
import { ref, computed } from 'vue'

const OPACITY_PRESETS = [
  { id: 'minimal', label: '💎 极简通透', desc: '全透无模糊显大图', componentOpacity: 0.78, cardOpacity: 0.10, glassBlur: 0, bgOverlayOpacity: 0 },
  { id: 'crystal', label: '🫧 水晶轻玻', desc: '清透微虚化边框感', componentOpacity: 0.92, cardOpacity: 0.24, glassBlur: 6, bgOverlayOpacity: 0 },
  { id: 'classic', label: '🌫️ 经典磨砂', desc: '均衡通透推荐默认', componentOpacity: 1.0, cardOpacity: 0.44, glassBlur: 14, bgOverlayOpacity: 0 },
  { id: 'solid', label: '🛡️ 清晰实感', desc: '强对比度超清易读', componentOpacity: 1.0, cardOpacity: 0.80, glassBlur: 18, bgOverlayOpacity: 0.15 }
]

const GLOBAL_SLIDERS = [
  {
    key: 'componentOpacity',
    label: '组件整体不透明度',
    min: 0.15,
    max: 1,
    step: 0.01,
    fallback: 1,
    format: v => `${Math.round(Number(v) * 100)}%`
  },
  {
    key: 'cardOpacity',
    label: '卡片背景底色浓度',
    min: 0,
    max: 1,
    step: 0.02,
    fallback: 0.44,
    format: v => `${Math.round(Number(v) * 100)}%`
  },
  {
    key: 'glassBlur',
    label: '毛玻璃模糊度',
    min: 0,
    max: 24,
    step: 1,
    fallback: 14,
    format: v => (Math.round(Number(v)) === 0 ? '0 像素（无模糊）' : `${Math.round(Number(v))} 像素`)
  },
  {
    key: 'bgOverlayOpacity',
    label: '背景壁纸压暗遮罩',
    min: 0,
    max: 0.6,
    step: 0.02,
    fallback: 0,
    format: v => `${Math.round(Number(v) * 100)}%`
  }
]

const COMPONENT_ITEMS = [
  { key: 'navOpacity', label: '顶部导航栏与悬浮条' },
  { key: 'dialOpacity', label: '主表盘与窄边栏' },
  { key: 'motivationOpacity', label: '右下角激励卡片' }
]

const props = defineProps({
  skinConfig: { type: Object, required: true },
  mode: { type: String, default: 'card' }
})

const emit = defineEmits(['save', 'schedule-autosave', 'close'])

const showPerComponent = ref(false)

function hasComponentValue(key) {
  const val = props.skinConfig?.[key]
  return val !== null && val !== undefined && val !== ''
}

const hasAnyComponentOverride = computed(() => COMPONENT_ITEMS.some(c => hasComponentValue(c.key)))

function isPresetActive(preset) {
  if (hasAnyComponentOverride.value) return false
  const sc = props.skinConfig || {}
  return (
    Math.abs(Number(sc.componentOpacity ?? 1) - preset.componentOpacity) < 0.015 &&
    Math.abs(Number(sc.cardOpacity ?? 0.44) - preset.cardOpacity) < 0.015 &&
    Math.round(Number(sc.glassBlur ?? 14)) === preset.glassBlur &&
    Math.abs(Number(sc.bgOverlayOpacity ?? 0) - preset.bgOverlayOpacity) < 0.015
  )
}

function applyPreset(preset) {
  props.skinConfig.componentOpacity = preset.componentOpacity
  props.skinConfig.cardOpacity = preset.cardOpacity
  props.skinConfig.glassBlur = preset.glassBlur
  props.skinConfig.bgOverlayOpacity = preset.bgOverlayOpacity
  for (const item of COMPONENT_ITEMS) {
    props.skinConfig[item.key] = null
  }
  emit('save')
}

function resetDefaults() {
  applyPreset(OPACITY_PRESETS[2])
}

function onGlobalInput(key, rawValue) {
  const num = Number(rawValue)
  if (!Number.isFinite(num)) return
  props.skinConfig[key] = key === 'glassBlur' ? Math.round(num) : num
  emit('schedule-autosave')
}

function onComponentInput(key, rawValue) {
  const num = Number(rawValue)
  if (!Number.isFinite(num)) return
  props.skinConfig[key] = num
  emit('schedule-autosave')
}

function clearComponentOpacity(key) {
  props.skinConfig[key] = null
  emit('save')
}
</script>
