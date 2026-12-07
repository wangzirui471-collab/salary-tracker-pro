<template>
  <header class="glass-card navbar" :class="{ 'popover-open': showMore }" ref="rootEl">
    <div class="nav-left">
      <div class="brand-badge">
        <BrandLogo :size="38" :accent-color="currentStyle.accent" :secondary-color="currentStyle.secondary" />
        <div>
          <div class="brand-title">实时工资看板</div>
          <div class="hint">{{ currentStyle.name }} · {{ skinName }}</div>
        </div>
      </div>

      <nav class="nav-tabs" aria-label="主导航">
        <button class="nav-tab" :class="{ active: activePage === 'today' }" @click="$emit('switch-page', 'today')">今日实时</button>
        <button class="nav-tab" :class="{ active: activePage === 'month' }" @click="$emit('switch-page', 'month')">月度总览</button>
        <button class="nav-tab" :class="{ active: activePage === 'finance' }" @click="$emit('switch-page', 'finance')">算账与计划</button>
        <button class="nav-tab" :class="{ active: activePage === 'theme' }" @click="$emit('switch-page', 'theme')">主题与壁纸</button>
        <button class="nav-tab" :class="{ active: activePage === 'settings' }" @click="$emit('switch-page', 'settings')">工资与设置</button>
      </nav>
    </div>

    <div class="nav-right">
      <div class="weather-checkin-stack">
        <WeatherWidget
          :city="weatherCity"
          :lat="weatherLat"
          :lon="weatherLon"
          :theme-vars="themeVars"
          @update-city="$emit('update-city', $event)"
        />

        <div class="nav-quick-actions">
          <button v-if="todayIsWorkDay && !checkedInToday" class="btn btn-primary btn-sm" @click="$emit('open-checkin')">
            今日可签到 +{{ Math.round(checkInBonus) }}元
          </button>
          <span v-else-if="todayIsWorkDay && checkedInToday" class="tag">
            ✓ 今日已签到 +{{ formatFen(todayBonus) }}元
          </span>
          <span v-else class="tag">今日休息日</span>

          <button
            v-if="activePage === 'today' && presetMode !== 'compact_sides'"
            class="btn btn-sm"
            :class="{ 'btn-primary': layoutEditMode }"
            @click="$emit('toggle-layout-edit')"
            title="自由拖动两个表盘的位置与缩放大小"
          >
            {{ layoutEditMode ? '✓ 锁定布局' : '调整布局' }}
          </button>

          <button
            class="btn btn-sm"
            :class="{ 'btn-primary': privacyMode }"
            @click="$emit('toggle-privacy')"
            :title="privacyMode ? '恢复显示真实金额 (Alt+P)' : '开启隐私打码防偷看 (Alt+P)'"
          >
            {{ privacyMode ? '👁️ 已隐私' : '🙈 防偷看' }}
          </button>

          <button
            class="btn btn-sm"
            :class="{ 'btn-primary': paidBreakActive }"
            @click="$emit('toggle-paid-break')"
            title="记录带薪喝水/发呆赚了多少钱"
          >
            {{ paidBreakActive ? '🛑 回工位' : '☕ 带薪放松' }}
          </button>

          <button
            class="btn btn-sm"
            :class="{ 'btn-primary': opacityPanelOpen }"
            data-opacity-toggle="1"
            @click.stop="showMore = false; $emit('toggle-opacity-panel')"
            title="调节组件透明度、背景浓度与毛玻璃模糊度"
          >
            🫧 透明度
          </button>

          <!-- 低频工具统一收入精致「更多」浮动菜单，精简顶栏保持大气留白 -->
          <div class="more-menu-wrap" ref="moreWrapRef">
            <button
              class="btn btn-sm"
              :class="{ 'btn-primary': showMore }"
              @click.stop="showMore = !showMore"
              title="切换表盘版式、桌面纯净模式、纯享壁纸与音效"
            >
              ⚙️ 更多 ▾
            </button>
            <div v-if="showMore" class="glass-card more-menu-dropdown" :style="themeVars" @click.stop>
              <button class="more-menu-item" @click="pickAction('toggle-preset-mode')">
                <span>{{ presetMode === 'compact_sides' ? '📐 切回经典双表盘' : '🖼️ 极简窄边看大图' }}</span>
                <span class="hint">{{ presetMode === 'compact_sides' ? '当前：窄边' : '腾出中央' }}</span>
              </button>
              <button class="more-menu-item" @click="pickAction('enter-desktop-mode')">
                <span>🖥️ 桌面纯净模式</span>
                <span class="hint">隐藏顶栏</span>
              </button>
              <button class="more-menu-item" @click="pickAction('enter-pure-mode')">
                <span>✨ 纯享壁纸模式</span>
                <span class="hint">全屏赏图</span>
              </button>
              <button class="more-menu-item" @click="pickAction('toggle-sound')">
                <span>{{ soundEnabled ? '🔊 庆祝风铃：开' : '🔇 庆祝风铃：关' }}</span>
                <span class="hint">点击切换</span>
              </button>
            </div>
          </div>
        </div>
      </div>

      <div class="clock-box">
        <div class="clock-date">{{ bj.year }}-{{ pad2(bj.month) }}-{{ pad2(bj.day) }} {{ dayNames[bj.weekday] }}</div>
        <div class="clock-time">
          {{ pad2(bj.hour) }}:{{ pad2(bj.minute) }}:{{ pad2(bj.second) }}<span v-if="!ecoMode" class="clock-ms">.{{ pad3(bj.ms) }}</span>
        </div>
      </div>
    </div>
  </header>
</template>

<script setup>
import { ref, onMounted, onUnmounted } from 'vue'
import BrandLogo from './BrandLogo.vue'
import WeatherWidget from './WeatherWidget.vue'
import { pad2, pad3, formatFen, DAY_NAMES } from '../utils/salaryEngine.js'

defineProps({
  currentStyle: { type: Object, required: true },
  skinName: { type: String, default: '' },
  activePage: { type: String, required: true },
  todayIsWorkDay: { type: Boolean, default: false },
  checkedInToday: { type: Boolean, default: false },
  checkInBonus: { type: Number, default: 20 },
  todayBonus: { type: Number, default: 0 },
  layoutEditMode: { type: Boolean, default: false },
  privacyMode: { type: Boolean, default: false },
  paidBreakActive: { type: Boolean, default: false },
  soundEnabled: { type: Boolean, default: true },
  presetMode: { type: String, default: 'classic' },
  opacityPanelOpen: { type: Boolean, default: false },
  bj: { type: Object, required: true },
  ecoMode: { type: Boolean, default: false },
  weatherCity: { type: String, default: '北京' },
  weatherLat: { type: Number, default: 39.9042 },
  weatherLon: { type: Number, default: 116.4074 },
  themeVars: { type: Object, required: true }
})

const emit = defineEmits([
  'switch-page',
  'open-checkin',
  'toggle-layout-edit',
  'toggle-privacy',
  'toggle-paid-break',
  'toggle-preset-mode',
  'enter-desktop-mode',
  'enter-pure-mode',
  'toggle-sound',
  'toggle-opacity-panel',
  'update-city'
])

const dayNames = DAY_NAMES
const rootEl = ref(null)
const moreWrapRef = ref(null)
const showMore = ref(false)

function pickAction(eventName) {
  showMore.value = false
  emit(eventName)
}

function handleOutsideClick(e) {
  if (!showMore.value) return
  if (moreWrapRef.value && !moreWrapRef.value.contains(e.target)) {
    showMore.value = false
  }
}

onMounted(() => document.addEventListener('click', handleOutsideClick))
onUnmounted(() => document.removeEventListener('click', handleOutsideClick))

defineExpose({
  getBoundingClientRect: () => rootEl.value?.getBoundingClientRect() || null,
  getElement: () => rootEl.value
})
</script>
