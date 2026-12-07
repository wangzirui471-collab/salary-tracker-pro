<template>
  <!-- 原汁原味高清壁纸全屏嵌入层 -->
  <div class="bg-stage">
    <div
      class="bg-layer"
      :style="{
        backgroundImage: layerAUrl ? `url('${layerAUrl}')` : 'none',
        opacity: activeLayer === 'A' ? 1 : 0
      }"
    ></div>
    <div
      class="bg-layer"
      :style="{
        backgroundImage: layerBUrl ? `url('${layerBUrl}')` : 'none',
        opacity: activeLayer === 'B' ? 1 : 0
      }"
    ></div>
    <div class="bg-overlay" :style="{ '--bg-overlay-alpha': config?.skinConfig?.bgOverlayOpacity ?? 0 }"></div>
  </div>

  <!-- 顶部温和里程碑解锁提醒 / 久坐喝水提醒气泡 -->
  <div v-if="milestoneToast" class="milestone-toast" :style="themeCssVars">
    <span>{{ milestoneToast.icon }} 解锁激励：{{ config?.privacyMode ? '' : `赚到 ¥${milestoneToast.amount}，` }}{{ milestoneToast.text }}</span>
    <button class="btn btn-primary btn-sm" @click="openGoalCelebration(milestoneToast); milestoneToast = null">庆祝解压</button>
    <button class="btn btn-sm" @click="milestoneToast = null">×</button>
  </div>
  <div v-else-if="hydrateToast" class="milestone-toast" :style="themeCssVars">
    <span>💧 工作辛苦啦！起来喝口水、伸个懒腰吧（今日已打卡 {{ hydratedCountToday }} 杯）</span>
    <button class="btn btn-primary btn-sm" @click="confirmHydrated">💧 喝完啦</button>
    <button class="btn btn-sm" @click="hydrateToast = false">稍后</button>
  </div>

  <!-- 带薪放松 / 摸鱼实时计费条 -->
  <div v-if="paidBreakActive && loaded" class="glass-card break-floating-pill" :class="{ 'is-standard-mode': !desktopMode }" :style="themeCssVars">
    <span>{{ paidBreakPreset.icon }} {{ paidBreakPreset.label }}</span>
    <strong class="accent-readonly" style="font-family: monospace;">{{ formatDurationMs(paidBreakElapsedMs, false) }}</strong>
    <span class="hint">白赚 {{ config?.privacyMode ? '¥***.**' : `¥${formatFen(paidBreakEarned)}` }}</span>
    <button class="btn btn-primary btn-sm" @click="finishPaidBreak">回到工位</button>
  </div>

  <!-- 治愈系庆祝与深呼吸解压弹窗 -->
  <CelebrationModal
    :visible="celebration.visible"
    :icon="celebration.icon"
    :badge-text="celebration.badgeText"
    :title="celebration.title"
    :subtitle="celebration.subtitle"
    :quote="celebration.quote"
    :sound-enabled="config?.soundEnabled ?? true"
    :theme-vars="themeCssVars"
    @close="celebration.visible = false"
  />

  <!-- 纯享壁纸模式 -->
  <div v-if="pureWallpaperMode && loaded" class="glass-card pure-wallpaper-bar" :style="themeCssVars">
    <BrandLogo :size="24" :accent-color="currentStyle.accent" :secondary-color="currentStyle.secondary" :animated="false" />
    <span class="accent-readonly" style="font-family: monospace;">
      今日 {{ config?.privacyMode ? '¥***.**' : `¥${formatFen(todayEarnedTotal)}` }}
    </span>
    <span class="hint">·</span>
    <span class="hint">{{ stopwatchHeadline }} {{ stopwatchDigits }}</span>
    <button class="btn btn-primary btn-sm" @click="pureWallpaperMode = false">恢复面板</button>
    <button class="btn btn-sm" @click="nextWallpaper(true)">换张壁纸</button>
  </div>

  <!-- 单日出勤 6 态快捷设置弹窗 -->
  <div v-if="editingCalendarDay" class="modal-mask" @click.self="editingCalendarDay = null">
    <div class="modal-box" :style="themeCssVars">
      <h3>设置 {{ editingCalendarDay.dateKey }} 出勤状态</h3>
      <p class="hint">当前状态：{{ editingCalendarDay.reason }}（系统已自动联动本月薪资和工时）</p>
      <div class="day-mode-grid">
        <button class="day-mode-btn" :class="{ active: !editingCalendarDay.overrideKey }" @click="setCalendarDayMode(null)">
          <strong>🔄 按默认排班 / 节假日</strong>
          <span class="hint">恢复按周一到周日与调休自动判断</span>
        </button>
        <button class="day-mode-btn" :class="{ active: editingCalendarDay.overrideKey === 'paid_leave' }" @click="setCalendarDayMode('paid_leave')">
          <strong>🏖️ 带薪年假（全额照发）</strong>
          <span class="hint">当天 100% 计入日薪与补贴</span>
        </button>
        <button class="day-mode-btn" :class="{ active: editingCalendarDay.overrideKey === 'off' }" @click="setCalendarDayMode('off')">
          <strong>🚫 请假扣薪 / 休息</strong>
          <span class="hint">当天不计上班工时与工资</span>
        </button>
        <button class="day-mode-btn" :class="{ active: editingCalendarDay.overrideKey === 'work' }" @click="setCalendarDayMode('work')">
          <strong>🛠️ 正常补班 / 加班（1.0倍）</strong>
          <span class="hint">按常规工作日工资计算</span>
        </button>
        <button class="day-mode-btn" :class="{ active: editingCalendarDay.overrideKey === 'ot_15' }" @click="setCalendarDayMode('ot_15')">
          <strong>⚡ 工作日/休息加班（1.5倍）</strong>
          <span class="hint">当天基础日薪按 1.5 倍计算</span>
        </button>
        <button class="day-mode-btn" :class="{ active: editingCalendarDay.overrideKey === 'ot_20' }" @click="setCalendarDayMode('ot_20')">
          <strong>🔥 周末双倍加班（2.0倍）</strong>
          <span class="hint">当天基础日薪按 2.0 倍计算</span>
        </button>
      </div>
      <div class="modal-btn-end">
        <button class="btn btn-sm" @click="editingCalendarDay = null">取消</button>
      </div>
    </div>
  </div>

  <!-- 工作日首次进入签到弹窗 -->
  <div v-if="showCheckInModal" class="modal-mask" @click.self="showCheckInModal = false">
    <div class="modal-box" :style="themeCssVars">
      <div class="modal-logo-wrap">
        <BrandLogo :size="68" :accent-color="currentStyle.accent" :secondary-color="currentStyle.secondary" />
      </div>
      <h2>工作日打卡签到领奖金</h2>
      <p class="hint">今天是工作日（{{ todayDateKey }}），签到后今日金额立即直接增加：</p>
      <div class="checkin-amount-hero">+{{ formatFen(config.checkInBonus || 20) }} 元</div>
      <div class="modal-btn-row">
        <button class="btn btn-primary" @click="doCheckIn" :disabled="checkingIn">
          {{ checkingIn ? '签到中...' : `立即签到 +${Math.round(config.checkInBonus || 20)} 元` }}
        </button>
        <button class="btn" @click="showCheckInModal = false">稍后再说</button>
      </div>
    </div>
  </div>

  <!-- 桌面壁纸纯净模式悬浮控制 -->
  <template v-if="desktopMode && loaded && !pureWallpaperMode">
    <div
      v-if="!isEmbeddedWallpaperView"
      class="glass-card desktop-hover-tools"
      :class="{ 'is-editing': layoutEditMode, 'is-previewing': opacityPanelOpen }"
      :style="themeCssVars"
    >
      <BrandLogo :size="24" :accent-color="currentStyle.accent" :secondary-color="currentStyle.secondary" :animated="false" />
      <template v-if="activePage === 'today'">
        <button v-if="presetMode !== 'compact_sides'" class="btn btn-sm" @click="toggleLayoutEdit">
          {{ layoutEditMode ? '✓ 锁定' : '调表盘' }}
        </button>
        <button class="btn btn-sm" @click="togglePresetMode" title="切换经典双表盘与极简窄边看图">
          {{ presetMode === 'compact_sides' ? '经典' : '窄边' }}
        </button>
        <button v-if="layoutEditMode" class="btn btn-sm" @click="applyAvoidLeftIconsLayout">躲图标</button>
        <button v-if="layoutEditMode" class="btn btn-sm" @click="resetDialLayout">默认</button>
      </template>
      <button class="btn btn-sm" @click="togglePrivacyMode" :title="config?.privacyMode ? '关闭隐私打码 (Alt+P)' : '开启隐私打码防偷看 (Alt+P)'">{{ config?.privacyMode ? '👁️' : '🙈' }}</button>
      <button class="btn btn-sm" @click="togglePaidBreak" :title="paidBreakActive ? '结束带薪放松' : '开启带薪放松计费'">{{ paidBreakActive ? '🛑' : '☕' }}</button>
      <button
        class="btn btn-sm"
        :class="{ 'btn-primary': opacityPanelOpen }"
        data-opacity-toggle="1"
        @click.stop="opacityPanelOpen = !opacityPanelOpen"
        title="调节组件透明度与毛玻璃质感"
      >🫧</button>
      <button class="btn btn-sm" @click="prevWallpaper(true)" title="上一张壁纸">◀</button>
      <button class="btn btn-sm" @click="nextWallpaper(true)" title="换下一张壁纸">壁纸</button>
      <button class="btn btn-sm" @click="toggleCarousel" :title="config?.skinConfig?.carouselEnabled ? '暂停壁纸自动轮播' : '开启壁纸自动轮播'">{{ config?.skinConfig?.carouselEnabled ? '⏸' : '▶' }}</button>
      <button
        v-if="isWinAppMode && (winAppStatus.windowMode !== 'wallpaper_layer' || winAppStatus.isRaised)"
        class="btn btn-sm"
        @click="sendWinAppCommand('returnToWallpaper', true)"
      >📌 贴回壁纸</button>
      <button
        v-else-if="isWinAppMode"
        class="btn btn-sm"
        @click="sendWinAppCommand('setWindowMode', 'normal_window')"
      >独立窗</button>
      <button class="btn btn-primary btn-sm" @click="exitDesktopMode">完整栏</button>
    </div>

    <nav
      v-if="!isEmbeddedWallpaperView"
      class="glass-card desktop-floating-nav"
      :class="{ collapsed: desktopNavCollapsed, 'is-previewing': opacityPanelOpen }"
      :style="themeCssVars"
      aria-label="桌面纯净模式页面导航栏"
    >
      <template v-if="!desktopNavCollapsed">
        <button class="desktop-nav-btn" :class="{ active: activePage === 'today' }" @click="switchPage('today')">今日实时</button>
        <button class="desktop-nav-btn" :class="{ active: activePage === 'month' }" @click="switchPage('month')">月度总览</button>
        <button class="desktop-nav-btn" :class="{ active: activePage === 'finance' }" @click="switchPage('finance')">算账与计划</button>
        <button class="desktop-nav-btn" :class="{ active: activePage === 'theme' }" @click="switchPage('theme')">主题与壁纸</button>
        <button class="desktop-nav-btn" :class="{ active: activePage === 'settings' }" @click="switchPage('settings')">工资与设置</button>
        <button class="desktop-nav-collapse" @click="desktopNavCollapsed = true" title="收起导航条">▴</button>
      </template>
      <button v-else class="desktop-nav-btn active" @click="desktopNavCollapsed = false" title="展开页面导航条">🧭 导航菜单 ▾</button>
    </nav>

    <div class="glass-card desktop-mini-top-right" :style="themeCssVars">
      <WeatherWidget
        :city="config.weatherCity || '北京'"
        :lat="config.weatherLat ?? 39.9042"
        :lon="config.weatherLon ?? 116.4074"
        :theme-vars="themeCssVars"
        @update-city="onUpdateCity"
      />
      <div class="btn-row">
        <button v-if="todayIsWorkDay && !checkedInToday" class="btn btn-primary btn-sm" @click="showCheckInModal = true">
          签到 +{{ Math.round(config.checkInBonus || 20) }}元
        </button>
        <span v-else-if="todayIsWorkDay && checkedInToday" class="tag">✓ 已签到 +{{ formatFen(todayBonus) }}元</span>
        <span class="clock-time" style="font-size: 15px;">
          {{ pad2(bj.hour) }}:{{ pad2(bj.minute) }}:{{ pad2(bj.second) }}<span v-if="!config?.ecoMode" class="clock-ms">.{{ pad3(bj.ms) }}</span>
        </span>
      </div>
    </div>
  </template>

  <!-- 根级悬浮透明度调节面板（不继承顶栏透明度，边拖动边看背面实效） -->
  <div
    v-if="opacityPanelOpen && loaded && !pureWallpaperMode"
    ref="opacityPopoverRef"
    class="opacity-quick-popover"
    :class="{ 'is-desktop-pos': desktopMode }"
    :style="themeCssVars"
    @click.stop
  >
    <div class="glass-card opacity-popover-card">
      <OpacitySettingsPanel
        :skin-config="config.skinConfig"
        mode="popover"
        @schedule-autosave="scheduleAutoSave"
        @save="saveConfig"
        @close="opacityPanelOpen = false"
      />
    </div>
  </div>

  <!-- 主应用工作区 -->
  <div class="app-shell" :class="{ 'is-desktop-mode': desktopMode, 'is-opacity-preview': opacityPanelOpen }" :style="themeCssVars" v-if="loaded && !pureWallpaperMode">
    <div v-if="isWinAppMode && (winAppStatus.isRaised || winAppStatus.windowMode !== 'wallpaper_layer')" class="glass-card winapp-raised-banner">
      <div class="btn-row">
        <strong>✨ 正在操作看板与调整设置</strong>
        <span class="hint">修改后自动安全写入本机文件</span>
        <span v-if="saveBadgeVisible" class="save-badge-pill">✓ 已自动保存到本地</span>
        <span v-else-if="lastSavedTimeStr" class="hint">上次保存：{{ lastSavedTimeStr }}</span>
      </div>
      <button class="btn btn-primary btn-sm" @click="sendWinAppCommand('returnToWallpaper', true)">📌 完成并贴回桌面壁纸（按 Esc）</button>
    </div>

    <TopNavBar
      v-if="!desktopMode"
      ref="navbarRef"
      :current-style="currentStyle"
      :skin-name="currentSkin?.name || ''"
      :active-page="activePage"
      :today-is-work-day="todayIsWorkDay"
      :checked-in-today="checkedInToday"
      :check-in-bonus="Number(config.checkInBonus || 20)"
      :today-bonus="todayBonus"
      :layout-edit-mode="layoutEditMode"
      :privacy-mode="Boolean(config.privacyMode)"
      :paid-break-active="paidBreakActive"
      :sound-enabled="Boolean(config.soundEnabled)"
      :preset-mode="presetMode"
      :opacity-panel-open="opacityPanelOpen"
      :bj="bj"
      :eco-mode="Boolean(config.ecoMode)"
      :weather-city="config.weatherCity || '北京'"
      :weather-lat="config.weatherLat ?? 39.9042"
      :weather-lon="config.weatherLon ?? 116.4074"
      :theme-vars="themeCssVars"
      @switch-page="switchPage"
      @open-checkin="showCheckInModal = true"
      @toggle-layout-edit="toggleLayoutEdit"
      @toggle-privacy="togglePrivacyMode"
      @toggle-paid-break="togglePaidBreak"
      @toggle-preset-mode="togglePresetMode"
      @enter-desktop-mode="enterDesktopMode"
      @enter-pure-mode="pureWallpaperMode = true; opacityPanelOpen = false"
      @toggle-sound="toggleSound"
      @toggle-opacity-panel="opacityPanelOpen = !opacityPanelOpen"
      @update-city="onUpdateCity"
    />

    <TodayStage
      v-if="activePage === 'today'"
      ref="todayStageRef"
      :config="config"
      :preset-mode="presetMode"
      :layout-edit-mode="layoutEditMode"
      :min-top-px="desktopMode ? 68 : standardMinTopPx"
      :today-info="todayInfo"
      :today-progress="todayProgress"
      :today-earned-total="todayEarnedTotal"
      :today-target-total="todayTargetTotal"
      :today-bonus="todayBonus"
      :today-ratio="todayRatio"
      :per-second-rate="perSecondRate"
      :month-summary="monthSummary"
      :bj="bj"
      :current-style="currentStyle"
      :stopwatch-headline="stopwatchHeadline"
      :stopwatch-digits="stopwatchDigits"
      :segment-countdowns="segmentCountdowns"
      @ensure-free="ensureFreeLayout"
      @update-salary-rect="val => { config.dialLayout.salaryDial = val }"
      @update-offwork-rect="val => { config.dialLayout.offWorkDial = val }"
      @commit-layout="saveConfig"
      @switch-preset="switchPresetMode"
      @avoid-left-icons="applyAvoidLeftIconsLayout"
      @reset-layout="resetDialLayout"
      @lock-layout="toggleLayoutEdit"
      @go-settings="switchPage('settings')"
      @go-month="switchPage('month')"
    />

    <MonthOverviewPage
      v-if="activePage === 'month'"
      :config="config"
      :bj="bj"
      :month-summary="monthSummary"
      :payday-countdown="paydayCountdown"
      :effective-base-daily-wage="effectiveBaseDailyWage"
      :calendar-leading-blanks="calendarLeadingBlanks"
      :calendar-days="calendarDays"
      @switch-page="switchPage"
      @backfill-checkins="backfillMonthCheckIns"
      @clear-overrides="clearOverrides"
      @edit-day="toggleDayOverride"
      @toggle-day-checkin="toggleDayCheckIn"
    />

    <FinanceAndPlansPage
      v-if="activePage === 'finance'"
      :config="config"
      :live-projected-income="monthSummary.projectedTotal"
      :current-month-key="`${bj.year}-${pad2(bj.month)}`"
      :privacy-mode="Boolean(config.privacyMode)"
      @save="saveConfig"
      @celebrate="triggerCelebration"
    />

    <ThemeAndSkinsPage
      v-if="activePage === 'theme'"
      :styles="UI_STYLES"
      :skins="skins"
      :current-style="currentStyle"
      :current-skin="currentSkin"
      :current-wallpapers="currentWallpapers"
      :current-thumbnails="currentThumbnails"
      :current-wallpaper-index="currentWallpaperIndex"
      :custom-wallpapers-merged="customWallpapersMerged"
      :custom-wp-tip="customWpTip"
      v-model:newWallpaperUrl="newWallpaperUrl"
      v-model:newWallpaperName="newWallpaperName"
      :skin-config="config.skinConfig"
      :is-win-app-mode="isWinAppMode"
      :win-app-status="winAppStatus"
      :desktop-mode="desktopMode"
      :desktop-url-copied="desktopUrlCopied"
      @apply-preset-theme="applyPresetTheme"
      @select-style="selectStyle"
      @select-skin="selectSkin"
      @upload-local="onUploadLocalWallpapers"
      @add-custom-url="addCustomUrlWallpaper"
      @use-custom="useCustomWallpaper"
      @remove-custom="removeCustomWallpaper"
      @pick-wallpaper="pickWallpaper"
      @pick-favorite="pickFavoriteWallpaper"
      @toggle-favorite="toggleFavoriteWallpaper"
      @prev-wallpaper="prevWallpaper(true)"
      @next-wallpaper="nextWallpaper(true)"
      @save="saveConfig"
      @schedule-autosave="scheduleAutoSave"
      @copy-desktop-url="copyDesktopUrl"
      @enter-desktop-mode="enterDesktopMode"
      @winapp-cmd="sendWinAppCommand"
    />

    <SettingsPage
      v-if="activePage === 'settings'"
      :config="config"
      :this-week-type="thisWeekType"
      :month-standard-work-days="monthStandardWorkDays"
      :effective-base-daily-wage="effectiveBaseDailyWage"
      :payday-countdown="paydayCountdown"
      :hydrated-count-today="hydratedCountToday"
      :save-badge-visible="saveBadgeVisible"
      :last-saved-time-str="lastSavedTimeStr"
      :local-storage-path="localStoragePath"
      :win-app-status="winAppStatus"
      :is-win-app-mode="isWinAppMode"
      :backup-tip="backupTip"
      @save="saveConfig"
      @schedule-autosave="scheduleAutoSave"
      @switch-pay-mode="switchPayMode"
      @reset-default="resetDefault"
      @apply-schedule-preset="onApplySchedulePreset"
      @change-week-type="onThisWeekTypeChange"
      @add-slot="addSlot"
      @remove-slot="removeSlot"
      @toggle-privacy="togglePrivacyMode"
      @toggle-eco="toggleEcoMode"
      @preview-offwork="triggerOffWorkSummaryCelebration"
      @switch-preset="switchPresetMode"
      @avoid-left-icons="applyAvoidLeftIconsLayout"
      @reset-layout="resetDialLayout"
      @reload-local="reloadFromLocalStorage"
      @export-backup="exportBackupJson"
      @import-backup="onImportBackupJson"
      @winapp-cmd="sendWinAppCommand"
    />

    <MotivationWidget
      :today-earned="todayEarnedTotal"
      :month-earned="monthSummary.earnedNow"
      :base-daily-wage="effectiveBaseDailyWage"
      :today-target-total="todayTargetTotal"
      :check-in-bonus="Number(config.checkInBonus || 20)"
      :collapsed="Boolean(config.motivationCollapsed)"
      :force-compact="activePage !== 'today'"
      :custom-daily="config.customDailyIncentives || []"
      :custom-monthly="config.customMonthlyIncentives || []"
      :privacy-mode="Boolean(config.privacyMode)"
      @update:collapsed="onToggleMotivationCollapsed"
      @add-goal="onAddGoal"
      @remove-goal="onRemoveGoal"
      @celebrate-goal="openGoalCelebration"
      @milestone-unlocked="onMilestoneUnlocked"
    />
  </div>
</template>

<script setup>
import { ref, computed, onMounted, onUnmounted, watch, nextTick } from 'vue'
import { UI_STYLES } from './styles24.js'
import { listLocalWallpapers, saveLocalWallpaperFile, deleteLocalWallpaper } from './utils/customWallpapers.js'
import {
  LOCAL_STORAGE_KEY,
  LEGACY_STORAGE_KEY,
  pad2,
  pad3,
  formatFen,
  formatDurationMs,
  getBeijingParts,
  formatDateKey,
  getWeekdayOfDate,
  getWeekMondayKey,
  getTotalMs,
  isBigWeekForConfig,
  getEffectiveSlotsWithConfig,
  getMonthStandardWorkDays,
  getEffectiveBaseDailyWage,
  getDayBaseTargetWage,
  getDateCheckInBonus,
  getDailyMealAllowance,
  getDailyInternSubsidy,
  computeTodayProgress,
  computeMonthSummary,
  computeCalendarDays,
  computePaydayCountdown,
  fillPastMonthCheckIns,
  applySchedulePreset,
  createDefaultConfig,
  mergeWithDefaults
} from './utils/salaryEngine.js'
import { useDesktopBridge } from './composables/useDesktopBridge.js'
import BrandLogo from './components/BrandLogo.vue'
import WeatherWidget from './components/WeatherWidget.vue'
import MotivationWidget from './components/MotivationWidget.vue'
import CelebrationModal from './components/CelebrationModal.vue'
import FinanceAndPlansPage from './components/FinanceAndPlansPage.vue'
import TopNavBar from './components/TopNavBar.vue'
import TodayStage from './components/TodayStage.vue'
import MonthOverviewPage from './components/MonthOverviewPage.vue'
import ThemeAndSkinsPage from './components/ThemeAndSkinsPage.vue'
import SettingsPage from './components/SettingsPage.vue'
import OpacitySettingsPanel from './components/OpacitySettingsPanel.vue'

const { isWinAppMode, winAppStatus, isEmbeddedWallpaperView, sendWinAppCommand, pushWinAppTelemetry: postBridgeTelemetry } = useDesktopBridge()

const activePage = ref('today')
const desktopMode = ref(false)
const desktopNavCollapsed = ref(false)
const pureWallpaperMode = ref(false)
const localStoragePath = ref('')
const lastSavedTimeStr = ref('')
const saveBadgeVisible = ref(false)
const layoutEditMode = ref(false)
const opacityPanelOpen = ref(false)
const opacityPopoverRef = ref(null)
const desktopUrlCopied = ref(false)
const navbarRef = ref(null)
const todayStageRef = ref(null)
const standardMinTopPx = ref(118)
const loaded = ref(false)
const backendAvailable = ref(false)
const config = ref(null)
const skins = ref([])
const localWallpapers = ref([])
const newWallpaperUrl = ref('')
const newWallpaperName = ref('')
const customWpTip = ref('')
const backupTip = ref('')
const editingCalendarDay = ref(null)
const hydrateToast = ref(false)
const hydratedCountToday = ref(0)
const powerPaused = ref(false)
const documentHidden = ref(false)
const paidBreakActive = ref(false)
const paidBreakStartMs = ref(0)
const paidBreakPreset = ref({ icon: '☕', label: '接水喝茶放松中' })

const todayDateKey = ref('')
const todayIsWorkDay = ref(false)
const checkedInToday = ref(false)
const showCheckInModal = ref(false)
const checkingIn = ref(false)
const celebration = ref({ visible: false, icon: '🎉', badgeText: '', title: '', subtitle: '', quote: '' })
const milestoneToast = ref(null)
const clockOffsetMs = ref(0)
const nowUtcMs = ref(Date.now())

const currentWallpaperIndex = ref(0)
const activeLayer = ref('A')
const layerAUrl = ref('')
const layerBUrl = ref('')

let rafId = null
let ecoTimer = null
let hydrateTimer = null
let carouselTimer = null
let toastTimer = null
let telemetryTimer = null
let saveBadgeTimer = null
let autoSaveTimer = null
let navbarResizeObserver = null

function measureStandardMinTop() {
  if (desktopMode.value || !navbarRef.value) return
  const rect = navbarRef.value.getBoundingClientRect()
  if (rect && rect.bottom > 0) standardMinTopPx.value = Math.max(96, Math.ceil(rect.bottom) + 12)
}

function bindNavbarResizeObserver() {
  if (navbarResizeObserver) { navbarResizeObserver.disconnect(); navbarResizeObserver = null }
  const el = navbarRef.value?.getElement?.()
  if (typeof ResizeObserver !== 'undefined' && el && !desktopMode.value) {
    navbarResizeObserver = new ResizeObserver(measureStandardMinTop)
    navbarResizeObserver.observe(el)
  }
}

const bj = computed(() => getBeijingParts(nowUtcMs.value + clockOffsetMs.value))
const nowMsOfDay = computed(() => (bj.value.hour * 3600 + bj.value.minute * 60 + bj.value.second) * 1000 + bj.value.ms)
const presetMode = computed(() => config.value?.dialLayout?.presetMode || 'classic')
const todayInfo = computed(() => getEffectiveSlotsWithConfig(config.value, bj.value.year, bj.value.month, bj.value.day))
const todayProgress = computed(() => computeTodayProgress(todayInfo.value.slots, nowMsOfDay.value))

const stopwatchHeadline = computed(() => {
  if (!todayInfo.value.isWorkDay) return '今天不用上班，好好休息'
  return todayProgress.value.nextEventMs !== null ? todayProgress.value.nextEventLabel : '今日工作已全部结束'
})
const stopwatchDigits = computed(() => (!todayInfo.value.isWorkDay || todayProgress.value.nextEventMs === null) ? '00:00:00' : formatDurationMs(todayProgress.value.nextEventMs, false))

const segmentCountdowns = computed(() => {
  const nowMs = nowMsOfDay.value
  return todayInfo.value.slots.map((s, idx) => {
    const durHrs = ((s.endMs - s.startMs) / 3600000).toFixed(1)
    const label = s.startMs < 12 * 3600000 ? '上午班' : s.startMs < 18 * 3600000 + 60000 ? '下午班' : `晚上加班`
    const state = nowMs >= s.endMs ? 'done' : nowMs >= s.startMs ? 'active' : 'pending'
    const countdownText = state === 'done' ? '已完成 ✓' : state === 'active'
      ? `剩余 ${formatDurationMs(s.endMs - nowMs, false)}` : `${formatDurationMs(s.startMs - nowMs, false)} 后开始`
    return { label: label || `第 ${idx + 1} 时段`, startStr: s.startStr, endStr: s.endStr, durationLabel: `${durHrs}小时`, state, countdownText }
  })
})

const monthStandardWorkDays = computed(() => getMonthStandardWorkDays(config.value, bj.value.year, bj.value.month))
const effectiveBaseDailyWage = computed(() => getEffectiveBaseDailyWage(config.value, monthStandardWorkDays.value))
const todayBonus = computed(() => getDateCheckInBonus(config.value, formatDateKey(bj.value.year, bj.value.month, bj.value.day)))
const todayBaseTargetWage = computed(() => todayInfo.value.isWorkDay ? getDayBaseTargetWage(config.value, todayProgress.value.totalMs, effectiveBaseDailyWage.value) * Number(todayInfo.value.wageMultiplier ?? 1) : 0)
const todayMealAllowance = computed(() => todayInfo.value.isWorkDay ? getDailyMealAllowance(config.value, monthStandardWorkDays.value) : 0)
const todayInternSubsidy = computed(() => todayInfo.value.isWorkDay ? getDailyInternSubsidy(config.value, monthStandardWorkDays.value) : 0)
const todayTargetTotal = computed(() => todayInfo.value.isWorkDay ? todayBaseTargetWage.value + todayBonus.value + todayMealAllowance.value + todayInternSubsidy.value : 0)
const todayRatio = computed(() => !todayInfo.value.isWorkDay ? 0 : todayInfo.value.isPaidLeave ? 1 : (todayProgress.value.totalMs > 0 ? todayProgress.value.elapsedMs / todayProgress.value.totalMs : 0))
const todayEarnedTotal = computed(() => todayInfo.value.isWorkDay ? (todayBaseTargetWage.value + todayMealAllowance.value + todayInternSubsidy.value) * todayRatio.value + todayBonus.value : 0)
const perSecondRate = computed(() => todayProgress.value.totalMs <= 0 ? 0 : (todayBaseTargetWage.value + todayMealAllowance.value + todayInternSubsidy.value) / (todayProgress.value.totalMs / 1000))
const paidBreakElapsedMs = computed(() => paidBreakActive.value ? Math.max(0, nowUtcMs.value - paidBreakStartMs.value) : 0)
const paidBreakEarned = computed(() => (paidBreakElapsedMs.value / 1000) * perSecondRate.value)

const monthSummary = computed(() => computeMonthSummary(config.value, bj.value, {
  todayRatio: todayRatio.value,
  todayBaseTargetWage: todayBaseTargetWage.value,
  todayMealAllowance: todayMealAllowance.value,
  todayInternSubsidy: todayInternSubsidy.value,
  todayBonus: todayBonus.value,
  todayInfo: todayInfo.value,
  todayProgress: todayProgress.value
}))
const thisWeekType = computed(() => isBigWeekForConfig(config.value, bj.value.year, bj.value.month, bj.value.day) ? 'big' : 'small')
const calendarLeadingBlanks = computed(() => { const wd = getWeekdayOfDate(bj.value.year, bj.value.month, 1); return wd === 0 ? 6 : wd - 1 })
const calendarDays = computed(() => computeCalendarDays(config.value, bj.value))
const paydayCountdown = computed(() => computePaydayCountdown(config.value, bj.value))

const customWallpapersMerged = computed(() => [
  ...localWallpapers.value.map(x => ({ id: x.id, name: x.name, src: x.dataUrl, isLocal: true })),
  ...(config.value?.customWallpaperUrls || []).map((x, idx) => ({ id: x.id, name: x.name || '网络壁纸', src: x.url, isLocal: false, urlIndex: idx }))
])
const currentStyle = computed(() => UI_STYLES.find(s => s.id === config.value?.skinConfig?.styleId) || UI_STYLES[0])
const favoriteWallpapersList = computed(() => Array.isArray(config.value?.skinConfig?.favoriteWallpapers) ? config.value.skinConfig.favoriteWallpapers : [])
const currentSkin = computed(() => {
  const sid = config.value?.skinConfig?.skinId
  if (sid === 'custom_user') return { id: 'custom_user', name: '我的自定义壁纸', wallpapers: customWallpapersMerged.value.map(x => x.src), thumbs: [] }
  if (sid === 'favorite_user' && favoriteWallpapersList.value.length) return { id: 'favorite_user', name: '我的收藏精选', wallpapers: favoriteWallpapersList.value, thumbs: [] }
  return skins.value.find(s => s.id === sid) || skins.value[0]
})
const currentWallpapers = computed(() => currentSkin.value?.wallpapers || [])
const currentThumbnails = computed(() => currentSkin.value?.thumbs || [])

const themeCssVars = computed(() => {
  const st = currentStyle.value
  const sc = config.value?.skinConfig || {}
  const rawCardAlpha = Math.max(0, Math.min(1, Number(sc.cardOpacity ?? 0.44)))
  const compAlpha = Math.max(0.15, Math.min(1, Number(sc.componentOpacity ?? 1)))
  const glassBlurPx = Math.max(0, Math.min(24, Math.round(Number(sc.glassBlur ?? 14))))
  const navAlpha = sc.navOpacity !== null && sc.navOpacity !== undefined
    ? Math.max(0.15, Math.min(1, Number(sc.navOpacity)))
    : compAlpha
  const dialAlpha = sc.dialOpacity !== null && sc.dialOpacity !== undefined
    ? Math.max(0.15, Math.min(1, Number(sc.dialOpacity)))
    : compAlpha
  const motivationAlpha = sc.motivationOpacity !== null && sc.motivationOpacity !== undefined
    ? Math.max(0.15, Math.min(1, Number(sc.motivationOpacity)))
    : compAlpha
  const softAlpha = st.isLight ? +(0.04 + rawCardAlpha * 0.08).toFixed(3) : +(0.05 + rawCardAlpha * 0.12).toFixed(3)
  const inputAlpha = st.isLight ? +(0.38 + rawCardAlpha * 0.56).toFixed(3) : +(0.18 + rawCardAlpha * 0.42).toFixed(3)
  const dynamicTextShadow = st.isLight
    ? (rawCardAlpha < 0.35 ? '0 1px 6px rgba(255, 255, 255, 0.78)' : 'none')
    : '0 1px 8px rgba(0, 0, 0, 0.45)'
  return {
    '--accent': st.accent,
    '--secondary': st.secondary,
    '--card-rgb': st.cardBg,
    '--card-alpha': rawCardAlpha,
    '--glass-backdrop': glassBlurPx > 0 ? `blur(${glassBlurPx}px) saturate(150%)` : 'none',
    '--dial-center-inner': +(Math.min(0.62, rawCardAlpha * 1.15)).toFixed(3),
    '--dial-center-outer': +(Math.min(0.22, rawCardAlpha * 0.36)).toFixed(3),
    '--dial-center-backdrop': glassBlurPx > 0 ? `blur(${Math.round(glassBlurPx * 0.55)}px)` : 'none',
    '--widget-opacity': compAlpha,
    '--nav-opacity': navAlpha,
    '--dial-opacity': dialAlpha,
    '--motivation-opacity': motivationAlpha,
    '--text': st.text,
    '--muted': st.muted,
    '--border': st.border,
    '--glow': rawCardAlpha <= 0.06 ? '0 8px 20px rgba(0, 0, 0, 0.10)' : st.glow,
    '--radius': st.radius,
    '--soft-bg': st.isLight ? `rgba(15, 23, 42, ${softAlpha})` : `rgba(255, 255, 255, ${softAlpha})`,
    '--input-bg': st.isLight ? `rgba(255, 255, 255, ${inputAlpha})` : `rgba(15, 23, 42, ${inputAlpha})`,
    '--text-shadow': dynamicTextShadow
  }
})

function applyWallpaperUrl(url) {
  if (!url) return
  if (activeLayer.value === 'A') { layerBUrl.value = url; activeLayer.value = 'B' }
  else { layerAUrl.value = url; activeLayer.value = 'A' }
}
function nextWallpaper(manual = true) {
  const list = currentWallpapers.value
  if (!list.length) return
  currentWallpaperIndex.value = (currentWallpaperIndex.value + 1) % list.length
  if (config.value?.skinConfig) config.value.skinConfig.selectedWallpaperIndex = currentWallpaperIndex.value
  applyWallpaperUrl(list[currentWallpaperIndex.value])
  if (manual !== false) saveConfig()
}
function prevWallpaper(manual = true) {
  const list = currentWallpapers.value
  if (!list.length) return
  currentWallpaperIndex.value = (currentWallpaperIndex.value - 1 + list.length) % list.length
  if (config.value?.skinConfig) config.value.skinConfig.selectedWallpaperIndex = currentWallpaperIndex.value
  applyWallpaperUrl(list[currentWallpaperIndex.value])
  if (manual !== false) saveConfig()
}
function pickWallpaper(idx) {
  const list = currentWallpapers.value
  if (!list[idx]) return
  currentWallpaperIndex.value = idx
  if (config.value?.skinConfig) { config.value.skinConfig.selectedWallpaperIndex = idx; config.value.skinConfig.carouselEnabled = false }
  applyWallpaperUrl(list[idx]); saveConfig()
}
function toggleCarousel() {
  if (!config.value?.skinConfig) return
  config.value.skinConfig.carouselEnabled = !config.value.skinConfig.carouselEnabled
  restartCarousel(); saveConfig()
}
function toggleFavoriteWallpaper(wp) {
  if (!wp || !config.value?.skinConfig) return
  const list = [...favoriteWallpapersList.value]
  const idx = list.indexOf(wp)
  if (idx >= 0) list.splice(idx, 1)
  else list.unshift(wp)
  config.value.skinConfig.favoriteWallpapers = list
  if (config.value.skinConfig.skinId === 'favorite_user') {
    if (!list.length && skins.value[0]) {
      config.value.skinConfig.skinId = skins.value[0].id
      currentWallpaperIndex.value = 0; config.value.skinConfig.selectedWallpaperIndex = 0
      if (skins.value[0].wallpapers?.length) applyWallpaperUrl(skins.value[0].wallpapers[0])
    } else if (list.length) {
      currentWallpaperIndex.value = Math.max(0, Math.min(currentWallpaperIndex.value, list.length - 1))
      config.value.skinConfig.selectedWallpaperIndex = currentWallpaperIndex.value
      applyWallpaperUrl(list[currentWallpaperIndex.value])
    }
  }
  saveConfig()
}
function pickFavoriteWallpaper(idx) {
  const list = favoriteWallpapersList.value
  if (!list[idx] || !config.value?.skinConfig) return
  config.value.skinConfig.skinId = 'favorite_user'
  config.value.skinConfig.selectedWallpaperIndex = idx
  currentWallpaperIndex.value = idx
  applyWallpaperUrl(list[idx]); restartCarousel(); saveConfig()
}
function restartCarousel() {
  if (carouselTimer) { clearInterval(carouselTimer); carouselTimer = null }
  const list = currentWallpapers.value
  if (isPowerSaveActive.value || !list.length || !config.value?.skinConfig?.carouselEnabled || list.length <= 1) return
  const sec = Math.max(5, Number(config.value.skinConfig.carouselIntervalSec || 60))
  carouselTimer = setInterval(() => nextWallpaper(false), sec * 1000)
}
function selectSkin(skinId) {
  if (skinId === 'favorite_user' && !favoriteWallpapersList.value.length) return
  config.value.skinConfig.skinId = skinId; config.value.skinConfig.selectedWallpaperIndex = 0; currentWallpaperIndex.value = 0
  if (currentWallpapers.value.length) applyWallpaperUrl(currentWallpapers.value[0])
  restartCarousel(); saveConfig()
}
function selectStyle(styleId) { config.value.skinConfig.styleId = styleId; saveConfig() }
function applyPresetTheme(preset) {
  if (!preset || !config.value?.skinConfig) return
  config.value.skinConfig.styleId = preset.id
  if (preset.recommendedSkinId && skins.value.some(s => s.id === preset.recommendedSkinId)) {
    config.value.skinConfig.skinId = preset.recommendedSkinId
    config.value.skinConfig.selectedWallpaperIndex = 0; currentWallpaperIndex.value = 0
    if (currentWallpapers.value.length) applyWallpaperUrl(currentWallpapers.value[0])
    restartCarousel()
  }
  saveConfig()
}

async function onUploadLocalWallpapers(e) {
  const files = Array.from(e.target.files || [])
  if (!files.length) return
  customWpTip.value = '正在压缩并导入壁纸...'
  for (const f of files) { try { await saveLocalWallpaperFile(f) } catch { customWpTip.value = '部分文件格式不支持，已跳过' } }
  localWallpapers.value = await listLocalWallpapers()
  config.value.skinConfig.skinId = 'custom_user'; currentWallpaperIndex.value = 0
  if (currentWallpapers.value.length) applyWallpaperUrl(currentWallpapers.value[0])
  restartCarousel(); saveConfig(); customWpTip.value = '本地壁纸已成功接入并设为当前背景！'
}
function addCustomUrlWallpaper() {
  const u = newWallpaperUrl.value.trim()
  if (!u || (!u.startsWith('http://') && !u.startsWith('https://'))) { customWpTip.value = '请输入有效的 http/https 图片链接'; return }
  customWpTip.value = '正在校验图片链接...'
  const img = new Image()
  img.onload = () => {
    if (!config.value.customWallpaperUrls) config.value.customWallpaperUrls = []
    config.value.customWallpaperUrls.unshift({ id: 'url_' + Date.now(), name: newWallpaperName.value.trim() || '网络美图', url: u })
    newWallpaperUrl.value = ''; newWallpaperName.value = ''
    config.value.skinConfig.skinId = 'custom_user'; currentWallpaperIndex.value = localWallpapers.value.length
    applyWallpaperUrl(u); restartCarousel(); saveConfig(); customWpTip.value = '网络壁纸链接接入成功！'
  }
  img.onerror = () => { customWpTip.value = '该图片链接无法加载，请更换直链或上传本地图片。' }
  img.src = u
}
function useCustomWallpaper(idx) {
  config.value.skinConfig.skinId = 'custom_user'; currentWallpaperIndex.value = idx
  applyWallpaperUrl(customWallpapersMerged.value[idx]?.src); restartCarousel(); saveConfig()
}
async function removeCustomWallpaper(item) {
  if (item.isLocal) { await deleteLocalWallpaper(item.id); localWallpapers.value = await listLocalWallpapers() }
  else { config.value.customWallpaperUrls.splice(item.urlIndex, 1); saveConfig() }
  if (config.value.skinConfig.skinId === 'custom_user') {
    if (!customWallpapersMerged.value.length) selectSkin('maltese')
    else { currentWallpaperIndex.value = 0; applyWallpaperUrl(customWallpapersMerged.value[0].src) }
  }
}

function triggerCelebration(payload) { celebration.value = { visible: true, ...payload } }
function openGoalCelebration(goal) {
  triggerCelebration({
    icon: goal.icon || '🎉', badgeText: '开心消费目标已达成',
    title: `赚到 ¥${goal.amount}，${goal.text}`, subtitle: '打工人专属正向多巴胺补给站',
    quote: '工作再累，也要把赚到的每一块钱变成让自己开心的小确幸呀 ✨'
  })
}
function onMilestoneUnlocked(goal) {
  milestoneToast.value = goal
  if (toastTimer) clearTimeout(toastTimer)
  toastTimer = setTimeout(() => { milestoneToast.value = null }, 8000)
}
function toggleSound() { config.value.soundEnabled = !config.value.soundEnabled; saveConfig() }
function switchPage(page) {
  activePage.value = page
  if (page !== 'today') layoutEditMode.value = false
  if (page === 'theme') opacityPanelOpen.value = false
  if (desktopMode.value) window.scrollTo({ top: 0, behavior: 'smooth' })
}
function toggleLayoutEdit() { const next = !layoutEditMode.value; layoutEditMode.value = next; if (!next) saveConfig() }
function onToggleMotivationCollapsed(val) { if (!config.value) return; config.value.motivationCollapsed = Boolean(val); saveConfig() }
function ensureFreeLayout() {
  if (!config.value.dialLayout) config.value.dialLayout = { customPositioned: false, presetMode: 'classic', salaryDial: { leftPct: 4, topPct: 14, scale: 1 }, offWorkDial: { leftPct: 66, topPct: 14, scale: 1 } }
  if (!config.value.dialLayout.customPositioned) {
    const rects = todayStageRef.value?.measureBoxes?.()
    if (rects?.salaryRect) config.value.dialLayout.salaryDial = rects.salaryRect
    if (rects?.offWorkRect) config.value.dialLayout.offWorkDial = rects.offWorkRect
    config.value.dialLayout.customPositioned = true
  }
}
function switchPresetMode(mode) {
  if (!config.value) return
  if (!config.value.dialLayout) ensureFreeLayout()
  config.value.dialLayout.presetMode = mode || 'classic'
  if (mode === 'compact_sides') layoutEditMode.value = false
  saveConfig()
}
function togglePresetMode() { switchPresetMode(presetMode.value === 'compact_sides' ? 'classic' : 'compact_sides') }
function resetDialLayout() {
  config.value.dialLayout = { customPositioned: false, presetMode: 'classic', salaryDial: { leftPct: 4, topPct: 14, scale: 1 }, offWorkDial: { leftPct: 66, topPct: 14, scale: 1 } }
  saveConfig()
}
function applyAvoidLeftIconsLayout() {
  config.value.dialLayout = { customPositioned: true, presetMode: 'classic', salaryDial: { leftPct: 35, topPct: 14, scale: 0.90 }, offWorkDial: { leftPct: 67, topPct: 14, scale: 0.90 } }
  layoutEditMode.value = false; saveConfig()
}
function togglePrivacyMode() { if (!config.value) return; config.value.privacyMode = !config.value.privacyMode; saveConfig() }
function toggleEcoMode() { if (!config.value) return; config.value.ecoMode = !config.value.ecoMode; saveConfig() }
function togglePaidBreak() {
  if (!paidBreakActive.value) {
    const presets = [{ icon: '☕', label: '接茶伸懒腰中' }, { icon: '🚶', label: '去趟洗手间散步中' }, { icon: '🫧', label: '深呼吸放空休息中' }]
    paidBreakPreset.value = presets[Math.floor(Math.random() * presets.length)]
    paidBreakStartMs.value = Date.now(); paidBreakActive.value = true
  } else finishPaidBreak()
}
function finishPaidBreak() {
  if (!paidBreakActive.value) return
  const secs = Math.max(1, Math.round(paidBreakElapsedMs.value / 1000))
  const earned = formatFen(paidBreakEarned.value); paidBreakActive.value = false
  triggerCelebration({
    icon: paidBreakPreset.value.icon || '☕', badgeText: '带薪喘口气小确幸',
    title: config.value?.privacyMode ? `刚刚带薪放松了 ${secs} 秒！` : `刚刚带薪放松 ${secs} 秒，白赚 ¥${earned}！`,
    subtitle: '适当离开工位喝水远眺，精力瞬间回满', quote: '工作永远做不完，但好心情和健康的身体最值钱 ✨'
  })
}
function confirmHydrated() { hydratedCountToday.value += 1; hydrateToast.value = false }
function triggerOffWorkSummaryCelebration() {
  if (!config.value) return
  const earnedStr = config.value.privacyMode ? '***.**' : formatFen(todayEarnedTotal.value)
  const hrsStr = (todayProgress.value.elapsedMs / 3600000).toFixed(2)
  triggerCelebration({
    icon: '🌙', badgeText: '今日顺利收工结算',
    title: config.value.privacyMode ? `今日 ${hrsStr} 小时班稳稳下班啦！` : `辛苦啦！今日入账 ¥${earnedStr}！`,
    subtitle: `全天累计奋斗 ${hrsStr} 小时，快去享受属于自己的自由夜生活吧`, quote: '今天也把自己照顾得很好，合上电脑休息吧 🌇'
  })
}

function enterDesktopMode() { desktopMode.value = true; desktopNavCollapsed.value = false; activePage.value = 'today' }
function exitDesktopMode() { desktopMode.value = false; desktopNavCollapsed.value = false }
function pushTelemetrySnapshot() {
  if (!loaded.value) return
  postBridgeTelemetry({
    todayEarned: Number(todayEarnedTotal.value || 0),
    todayTarget: Number(todayTargetTotal.value || 0),
    monthEarned: Number(monthSummary.value?.earnedNow || 0),
    statusText: todayProgress.value.statusText,
    countdownLabel: stopwatchHeadline.value,
    countdownDigits: stopwatchDigits.value,
    progressPct: Math.round((todayRatio.value || 0) * 1000) / 10,
    checkedIn: checkedInToday.value,
    isWorkDay: todayInfo.value.isWorkDay,
    activePage: activePage.value,
    privacyMode: Boolean(config.value?.privacyMode),
    ecoMode: Boolean(config.value?.ecoMode),
    carouselEnabled: Boolean(config.value?.skinConfig?.carouselEnabled),
    accentColor: currentStyle.value?.accent || '#38bdf8',
    secondaryColor: currentStyle.value?.secondary || '#6366f1',
    isLight: Boolean(currentStyle.value?.isLight),
    skinName: currentSkin.value?.name || ''
  })
}

async function copyDesktopUrl() {
  const url = `${window.location.origin}${window.location.pathname}?mode=desktop`
  try { await navigator.clipboard.writeText(url); desktopUrlCopied.value = true; setTimeout(() => { desktopUrlCopied.value = false }, 3000) }
  catch { window.prompt('请手动复制以下桌面纯净模式网址：', url) }
}
function loadLocalConfig() {
  try {
    const raw = localStorage.getItem(LOCAL_STORAGE_KEY) || localStorage.getItem(LEGACY_STORAGE_KEY)
    if (!raw) return createDefaultConfig()
    const merged = mergeWithDefaults(JSON.parse(raw)); fillPastMonthCheckIns(merged); return merged
  } catch { return createDefaultConfig() }
}
function saveLocalConfig() { try { localStorage.setItem(LOCAL_STORAGE_KEY, JSON.stringify(config.value)) } catch {} }

function normalizeSkinsPayload(list) {
  return (list || []).map(s => ({
    ...s,
    wallpapers: (s.wallpapers || []).map(w => (w.startsWith('/') ? w.slice(1) : w)),
    thumbs: (s.thumbs || []).map(t => (t.startsWith('/') ? t.slice(1) : t))
  }))
}

async function fetchInitData() {
  localWallpapers.value = await listLocalWallpapers()
  const isStaticHost = window.location.protocol === 'file:'
  try {
    if (isStaticHost) throw new Error('static')
    const [stateRes, skinsRes] = await Promise.all([fetch('./api/state'), fetch('./api/skins')])
    if (stateRes.ok && skinsRes.ok && stateRes.headers.get('content-type')?.includes('application/json')) {
      const stateData = await stateRes.json()
      skins.value = normalizeSkinsPayload(await skinsRes.json())
      config.value = mergeWithDefaults(stateData.config || {})
      todayDateKey.value = stateData.todayDateKey; todayIsWorkDay.value = stateData.todayIsWorkDay; checkedInToday.value = stateData.checkedInToday
      clockOffsetMs.value = stateData.serverBeijingEpochMs - Date.now(); localStoragePath.value = stateData.storagePath || ''; lastSavedTimeStr.value = stateData.lastSavedAt || ''; backendAvailable.value = true
    } else throw new Error('fallback')
  } catch {
    backendAvailable.value = false
    const skinsRes = await fetch('./skins.json?t=' + Date.now())
    skins.value = normalizeSkinsPayload(await skinsRes.json())
    config.value = loadLocalConfig()
    const b = getBeijingParts(Date.now()); const key = formatDateKey(b.year, b.month, b.day)
    todayDateKey.value = key; todayIsWorkDay.value = getEffectiveSlotsWithConfig(config.value, b.year, b.month, b.day).isWorkDay
    checkedInToday.value = Boolean(config.value.checkInRecords?.[key]?.checkedIn); clockOffsetMs.value = 0
  }
  loaded.value = true
  if (currentWallpapers.value.length) {
    const safeIdx = Math.max(0, Math.min(Number(config.value?.skinConfig?.selectedWallpaperIndex || 0), currentWallpapers.value.length - 1))
    currentWallpaperIndex.value = safeIdx; layerAUrl.value = currentWallpapers.value[safeIdx]; activeLayer.value = 'A'
  }
  restartCarousel()
  if (todayIsWorkDay.value && !checkedInToday.value) showCheckInModal.value = true
}

function showSavedFeedback(timeStr) {
  const b = getBeijingParts(Date.now())
  lastSavedTimeStr.value = timeStr || `${b.year}-${pad2(b.month)}-${pad2(b.day)} ${pad2(b.hour)}:${pad2(b.minute)}:${pad2(b.second)}`
  saveBadgeVisible.value = true
  if (saveBadgeTimer) clearTimeout(saveBadgeTimer)
  saveBadgeTimer = setTimeout(() => { saveBadgeVisible.value = false }, 2600)
}
function scheduleAutoSave() { if (autoSaveTimer) clearTimeout(autoSaveTimer); autoSaveTimer = setTimeout(() => saveConfig(), 450) }
async function saveConfig() {
  if (autoSaveTimer) { clearTimeout(autoSaveTimer); autoSaveTimer = null }
  if (backendAvailable.value) {
    const res = await fetch('./api/config', { method: 'PUT', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(config.value) })
    config.value = mergeWithDefaults(await res.json())
  } else {
    saveLocalConfig()
    const b = getBeijingParts(Date.now()); todayIsWorkDay.value = getEffectiveSlotsWithConfig(config.value, b.year, b.month, b.day).isWorkDay
    if (isWinAppMode.value) sendWinAppCommand('saveLocalConfigFile', config.value)
  }
  showSavedFeedback(); restartCarousel(); pushTelemetrySnapshot()
}

async function reloadFromLocalStorage() {
  try {
    if (backendAvailable.value) {
      const res = await fetch('./api/reload', { method: 'POST' })
      if (res.ok) {
        const st = await res.json(); config.value = mergeWithDefaults(st.config || {}); localStoragePath.value = st.storagePath || localStoragePath.value
        lastSavedTimeStr.value = st.lastSavedAt || lastSavedTimeStr.value; todayIsWorkDay.value = st.todayIsWorkDay; checkedInToday.value = st.checkedInToday
        backupTip.value = '✓ 已从本机硬盘文件重新读取最新配置！'
      }
    } else if (isWinAppMode.value) { sendWinAppCommand('loadLocalConfigFile', true); backupTip.value = '✓ 已通知桌面端重新读取本地配置！' }
    else { config.value = loadLocalConfig(); backupTip.value = '✓ 已重新读取本地保存的配置！' }
    if (currentWallpapers.value.length) {
      const idx = Math.max(0, Math.min(Number(config.value?.skinConfig?.selectedWallpaperIndex || 0), currentWallpapers.value.length - 1))
      currentWallpaperIndex.value = idx; applyWallpaperUrl(currentWallpapers.value[idx])
    }
    restartCarousel()
  } catch { backupTip.value = '⚠️ 从本地读取失败，请确认文件权限正常' }
}

function exportBackupJson() {
  try {
    const blob = new Blob([JSON.stringify({ app: 'salary-tracker-pro', exportedAt: new Date().toISOString(), config: config.value }, null, 2)], { type: 'application/json' })
    const url = URL.createObjectURL(blob); const a = document.createElement('a'); a.href = url; a.download = `实时工资看板备份_${todayDateKey.value || 'backup'}.json`; a.click()
    URL.revokeObjectURL(url); backupTip.value = '✓ 已导出完整备份文件到默认下载目录'
  } catch { backupTip.value = '导出失败，请重试' }
}
function onImportBackupJson(e) {
  const file = e.target.files?.[0]; if (!file) return
  const reader = new FileReader()
  reader.onload = async () => {
    try {
      const parsed = JSON.parse(String(reader.result || '{}')); const rawCfg = parsed?.config || parsed
      if (!rawCfg || typeof rawCfg !== 'object' || (!rawCfg.schedules && !rawCfg.dailyWage && !rawCfg.monthlySalary)) { backupTip.value = '⚠️ 文件格式无效'; return }
      config.value = mergeWithDefaults(rawCfg); await saveConfig()
      checkedInToday.value = Boolean(config.value.checkInRecords?.[todayDateKey.value]?.checkedIn)
      if (currentWallpapers.value.length) applyWallpaperUrl(currentWallpapers.value[0])
      backupTip.value = '✓ 备份恢复成功！'
    } catch { backupTip.value = '⚠️ 解析备份文件失败，请确认文件未损坏' } finally { e.target.value = '' }
  }
  reader.readAsText(file)
}

async function doCheckIn() {
  checkingIn.value = true
  try {
    if (backendAvailable.value) {
      const res = await fetch('./api/checkin', { method: 'POST' }); const data = await res.json()
      if (data.success) { config.value = mergeWithDefaults(data.config); checkedInToday.value = true; showCheckInModal.value = false }
    } else {
      const b = getBeijingParts(Date.now()); const key = formatDateKey(b.year, b.month, b.day); const bonus = Number(config.value.checkInBonus || 20)
      config.value.checkInRecords[key] = { checkedIn: true, bonusAmount: bonus, checkInTime: key }; saveLocalConfig(); checkedInToday.value = true; showCheckInModal.value = false
    }
    triggerCelebration({
      icon: '☀️', badgeText: '工作日元气签到成功', title: `今日日薪直接 +${Math.round(config.value.checkInBonus || 20)} 元！`,
      subtitle: '已实时计入你的表盘与本月总额中', quote: '又是努力生活的一天，先深呼吸放松一下肩膀，稳稳赚钱呀 ✨'
    })
  } finally { checkingIn.value = false }
}
async function toggleDayCheckIn(dateKey) {
  if (backendAvailable.value) {
    const res = await fetch(`./api/checkin/toggle/${dateKey}`, { method: 'POST' }); const data = await res.json()
    if (data.success) config.value = mergeWithDefaults(data.config)
  } else {
    if (config.value.checkInRecords[dateKey]?.checkedIn) delete config.value.checkInRecords[dateKey]
    else config.value.checkInRecords[dateKey] = { checkedIn: true, bonusAmount: Number(config.value.checkInBonus || 20), checkInTime: `${dateKey} 09:00:00` }
    saveLocalConfig()
  }
  checkedInToday.value = Boolean(config.value.checkInRecords?.[todayDateKey.value]?.checkedIn)
}
async function backfillMonthCheckIns() {
  if (backendAvailable.value) { const res = await fetch('./api/checkin/backfill', { method: 'POST' }); config.value = mergeWithDefaults(await res.json()) }
  else { fillPastMonthCheckIns(config.value); saveLocalConfig() }
}
async function resetDefault() {
  if (backendAvailable.value) { const res = await fetch('./api/reset', { method: 'POST' }); config.value = mergeWithDefaults(await res.json()) }
  else { config.value = createDefaultConfig(); saveLocalConfig() }
  checkedInToday.value = Boolean(config.value.checkInRecords?.[todayDateKey.value]?.checkedIn)
  if (currentWallpapers.value.length) applyWallpaperUrl(currentWallpapers.value[0])
  restartCarousel()
}
function onApplySchedulePreset(presetId) { const applied = applySchedulePreset(config.value, presetId); if (applied) { saveConfig(); backupTip.value = `✓ 已套用「${applied.name}」排班与计薪预设` } }
function onUpdateCity({ name, lat, lon }) { config.value.weatherCity = name; config.value.weatherLat = lat; config.value.weatherLon = lon; saveConfig() }
function onAddGoal({ mode, item }) { const k = mode === 'daily' ? 'customDailyIncentives' : 'customMonthlyIncentives'; if (!config.value[k]) config.value[k] = []; config.value[k].push(item); saveConfig() }
function onRemoveGoal({ mode, index }) { (mode === 'daily' ? config.value.customDailyIncentives : config.value.customMonthlyIncentives).splice(index, 1); saveConfig() }
function switchPayMode(mode) { config.value.payMode = mode; saveConfig() }
function onThisWeekTypeChange(val) {
  const thisMonday = getWeekMondayKey(bj.value.year, bj.value.month, bj.value.day)
  if (val === 'big') config.value.bigWeekAnchorMonday = thisMonday
  else { const [y, m, d] = thisMonday.split('-').map(Number); const prev = new Date(Date.UTC(y, m - 1, d - 7)); config.value.bigWeekAnchorMonday = formatDateKey(prev.getUTCFullYear(), prev.getUTCMonth() + 1, prev.getUTCDate()) }
  saveConfig()
}
function addSlot(wd) { if (!config.value.schedules[wd]) config.value.schedules[wd] = []; config.value.schedules[wd].push({ start: '09:00', end: '18:00' }); saveConfig() }
function removeSlot(wd, idx) { config.value.schedules[wd].splice(idx, 1); saveConfig() }
function toggleDayOverride(item) { editingCalendarDay.value = item }
function setCalendarDayMode(mode) {
  const item = editingCalendarDay.value; if (!item) return
  if (!mode) delete config.value.dayOverrides[item.dateKey]; else config.value.dayOverrides[item.dateKey] = mode
  editingCalendarDay.value = null; saveConfig()
}
function clearOverrides() { config.value.dayOverrides = {}; saveConfig() }

const isPowerSaveActive = computed(() => powerPaused.value || documentHidden.value || Boolean(config.value?.ecoMode))
function startClockLoop() {
  if (rafId) { cancelAnimationFrame(rafId); rafId = null }
  if (ecoTimer) { clearInterval(ecoTimer); ecoTimer = null }
  if (isPowerSaveActive.value) { nowUtcMs.value = Date.now(); ecoTimer = setInterval(() => { nowUtcMs.value = Date.now() }, 1000) }
  else { const loop = () => { nowUtcMs.value = Date.now(); rafId = requestAnimationFrame(loop) }; rafId = requestAnimationFrame(loop) }
}
function restartHydrateTimer() {
  if (hydrateTimer) { clearInterval(hydrateTimer); hydrateTimer = null }
  const mins = Number(config.value?.hydrateReminderMin ?? 60)
  if (!mins || mins <= 0) return
  hydrateTimer = setInterval(() => { if (todayProgress.value.inWorkNow && !celebration.value.visible) hydrateToast.value = true }, mins * 60 * 1000)
}

const liveBjDateKey = computed(() => formatDateKey(bj.value.year, bj.value.month, bj.value.day))
watch(liveBjDateKey, async (newKey) => {
  if (!loaded.value || !newKey || newKey === todayDateKey.value) return
  todayDateKey.value = newKey; hydratedCountToday.value = 0
  if (backendAvailable.value) {
    try {
      const res = await fetch('./api/state')
      if (res.ok) { const st = await res.json(); config.value = mergeWithDefaults(st.config || {}); todayIsWorkDay.value = st.todayIsWorkDay; checkedInToday.value = st.checkedInToday; clockOffsetMs.value = st.serverBeijingEpochMs - Date.now() }
    } catch {}
  } else {
    todayIsWorkDay.value = getEffectiveSlotsWithConfig(config.value, bj.value.year, bj.value.month, bj.value.day).isWorkDay
    checkedInToday.value = Boolean(config.value?.checkInRecords?.[newKey]?.checkedIn)
  }
  if (todayIsWorkDay.value && !checkedInToday.value) showCheckInModal.value = true
})
watch(() => todayProgress.value.statusText, (newStatus, oldStatus) => {
  if (!loaded.value || config.value?.offWorkSummaryEnabled === false) return
  if (oldStatus === '正在挣钱中' && newStatus === '今日已下班') {
    const flag = 'salary_offwork_done_' + todayDateKey.value
    try { if (!localStorage.getItem(flag)) { localStorage.setItem(flag, '1'); triggerOffWorkSummaryCelebration() } } catch {}
  }
})
watch(isPowerSaveActive, () => { startClockLoop(); if (loaded.value) restartCarousel() })
watch(() => config.value?.hydrateReminderMin, () => { if (loaded.value) restartHydrateTimer() })
watch(() => [config.value?.skinConfig?.carouselEnabled, config.value?.skinConfig?.carouselIntervalSec], () => { if (loaded.value) restartCarousel() })
watch(() => [desktopMode.value, activePage.value, loaded.value, winAppStatus.value.isRaised], () => nextTick(() => { bindNavbarResizeObserver(); measureStandardMinTop() }), { immediate: true })

function handleGlobalPointerDown(e) {
  if (!opacityPanelOpen.value) return
  const target = e.target
  if (opacityPopoverRef.value?.contains(target)) return
  if (target?.closest?.('[data-opacity-toggle]')) return
  opacityPanelOpen.value = false
}
function onVisibilityChange() { documentHidden.value = document.hidden }
function onGlobalKeyDown(e) {
  if (e.altKey && !e.ctrlKey && !e.shiftKey && e.key.toLowerCase() === 'p') { e.preventDefault(); togglePrivacyMode(); return }
  if (e.key === 'Escape' && opacityPanelOpen.value) { e.preventDefault(); opacityPanelOpen.value = false; return }
  if (e.key === 'Escape' && layoutEditMode.value) { e.preventDefault(); layoutEditMode.value = false; saveConfig(); return }
  if (e.key === 'Escape' && isWinAppMode.value && winAppStatus.value.isRaised && !showCheckInModal.value && !celebration.value.visible && !editingCalendarDay.value) {
    sendWinAppCommand('returnToWallpaper', true)
  }
}

onMounted(() => {
  const params = new URLSearchParams(window.location.search)
  if (params.get('mode') === 'desktop') { desktopMode.value = true; activePage.value = 'today' }
  if (params.get('client') === 'winapp' || Boolean(window.chrome?.webview)) isWinAppMode.value = true
  window.__salaryDesktopAction = (action, payload) => {
    if (action === 'navigate' && payload) switchPage(String(payload))
    else if (action === 'nextWallpaper') nextWallpaper(true)
    else if (action === 'prevWallpaper') prevWallpaper(true)
    else if (action === 'toggleCarousel') toggleCarousel()
    else if (action === 'toggleLayoutEdit') { switchPage('today'); toggleLayoutEdit() }
    else if (action === 'resetLayout') resetDialLayout()
    else if (action === 'applyAvoidLeftLayout') { switchPage('today'); applyAvoidLeftIconsLayout() }
    else if (action === 'togglePrivacy') togglePrivacyMode()
    else if (action === 'toggleEcoMode') toggleEcoMode()
    else if (action === 'setPowerPause') powerPaused.value = Boolean(payload)
    else if (action === 'openCheckIn') showCheckInModal.value = true
    else if (action === 'localFileSaved' && payload) showSavedFeedback(String(payload))
    else if (action === 'applyLocalConfigFile' && payload && typeof payload === 'object') {
      config.value = mergeWithDefaults(payload); saveLocalConfig()
      checkedInToday.value = Boolean(config.value.checkInRecords?.[todayDateKey.value]?.checkedIn)
      if (currentWallpapers.value.length) {
        const idx = Math.max(0, Math.min(Number(config.value?.skinConfig?.selectedWallpaperIndex || 0), currentWallpapers.value.length - 1))
        currentWallpaperIndex.value = idx; applyWallpaperUrl(currentWallpapers.value[idx])
      }
      restartCarousel()
    } else if (action === 'syncClientState' && payload && typeof payload === 'object') winAppStatus.value = { ...winAppStatus.value, ...payload }
  }
  document.addEventListener('visibilitychange', onVisibilityChange)
  document.addEventListener('pointerdown', handleGlobalPointerDown)
  window.addEventListener('keydown', onGlobalKeyDown)
  window.addEventListener('resize', measureStandardMinTop)
  fetchInitData().then(() => { restartHydrateTimer(); nextTick(() => { bindNavbarResizeObserver(); measureStandardMinTop() }) })
  startClockLoop()
  telemetryTimer = setInterval(pushTelemetrySnapshot, 500)
})

onUnmounted(() => {
  if (rafId) cancelAnimationFrame(rafId)
  if (ecoTimer) clearInterval(ecoTimer)
  if (hydrateTimer) clearInterval(hydrateTimer)
  if (carouselTimer) clearInterval(carouselTimer)
  if (toastTimer) clearTimeout(toastTimer)
  if (telemetryTimer) clearInterval(telemetryTimer)
  if (saveBadgeTimer) clearTimeout(saveBadgeTimer)
  if (autoSaveTimer) clearTimeout(autoSaveTimer)
  if (navbarResizeObserver) { navbarResizeObserver.disconnect(); navbarResizeObserver = null }
  document.removeEventListener('visibilitychange', onVisibilityChange)
  document.removeEventListener('pointerdown', handleGlobalPointerDown)
  window.removeEventListener('keydown', onGlobalKeyDown)
  window.removeEventListener('resize', measureStandardMinTop)
  delete window.__salaryDesktopAction
})
</script>
