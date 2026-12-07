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

  <!-- 顶部温和里程碑解锁提醒 / 久坐喝水提醒气泡（不打断工作） -->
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

  <!-- 带薪放松 / 摸鱼实时计费条（桌面纯净模式放左上工具区下，标准模式放左下角避免压住标题） -->
  <div v-if="paidBreakActive && loaded" class="glass-card break-floating-pill" :class="{ 'is-standard-mode': !desktopMode }" :style="themeCssVars">
    <span>{{ paidBreakPreset.icon }} {{ paidBreakPreset.label }}</span>
    <strong style="font-family: monospace; color: var(--accent);">{{ formatDurationMs(paidBreakElapsedMs, false) }}</strong>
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

  <!-- 纯享壁纸模式：只留极小悬浮数字与恢复按钮，全屏欣赏高清壁纸 -->
  <div v-if="pureWallpaperMode && loaded" class="glass-card pure-wallpaper-bar" :style="themeCssVars">
    <BrandLogo :size="24" :accent-color="currentStyle.accent" :secondary-color="currentStyle.secondary" :animated="false" />
    <span style="font-family: monospace; font-weight: 800; color: var(--accent);">
      今日 {{ config?.privacyMode ? '¥***.**' : `¥${formatFen(todayEarnedTotal)}` }}
    </span>
    <span class="hint">·</span>
    <span class="hint">{{ stopwatchHeadline }} {{ stopwatchDigits }}</span>
    <button class="btn btn-primary btn-sm" @click="pureWallpaperMode = false">恢复面板</button>
    <button class="btn btn-sm" @click="nextWallpaper">换张壁纸</button>
  </div>

  <!-- 单日出勤 6 态快捷设置弹窗（支持请假扣薪 / 带薪年假 / 1.5倍2倍加班） -->
  <div v-if="editingCalendarDay" class="modal-mask" @click.self="editingCalendarDay = null">
    <div class="modal-box" :style="themeCssVars">
      <h3 style="font-size: 18px;">设置 {{ editingCalendarDay.dateKey }} 出勤状态</h3>
      <p class="hint">当前状态：{{ editingCalendarDay.reason }}（系统已自动联动本月薪资和工时）</p>
      <div class="day-mode-grid">
        <button class="day-mode-btn" :class="{ active: !editingCalendarDay.overrideKey }" @click="setCalendarDayMode(null)">
          <strong>🔄 按默认排班 / 节假日</strong>
          <span class="hint">恢复按周一到周日与2026调休自动判断</span>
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
      <div style="display: flex; justify-content: flex-end;">
        <button class="btn btn-sm" @click="editingCalendarDay = null">取消</button>
      </div>
    </div>
  </div>

  <!-- 工作日首次进入自动弹出的签到窗口 -->
  <div v-if="showCheckInModal" class="modal-mask" @click.self="showCheckInModal = false">
    <div class="modal-box" :style="themeCssVars">
      <div style="margin: 0 auto;">
        <BrandLogo :size="68" :accent-color="currentStyle.accent" :secondary-color="currentStyle.secondary" />
      </div>
      <h2 style="font-size: 20px;">工作日打卡签到领奖金</h2>
      <p class="hint">今天是工作日（{{ todayDateKey }}），签到后今日金额立即直接增加：</p>
      <div style="font-size: 36px; font-weight: 800; color: var(--accent); font-family: monospace;">
        +{{ formatFen(config.checkInBonus || 20) }} 元
      </div>
      <div style="display: flex; gap: 10px; justify-content: center;">
        <button class="btn btn-primary" style="padding: 10px 24px;" @click="doCheckIn" :disabled="checkingIn">
          {{ checkingIn ? '签到中...' : '立即签到 +20 元' }}
        </button>
        <button class="btn" @click="showCheckInModal = false">稍后再说</button>
      </div>
    </div>
  </div>

  <!-- 桌面壁纸纯净模式（纯壁纸底层时隐藏鼠标点不到的重复虚拟按钮，由原生可点击顶部操作条接管） -->
  <template v-if="desktopMode && loaded && !pureWallpaperMode">
    <div
      v-if="!isEmbeddedWallpaperView"
      class="glass-card desktop-hover-tools"
      :class="{ 'is-editing': layoutEditMode }"
      :style="themeCssVars"
    >
      <BrandLogo :size="24" :accent-color="currentStyle.accent" :secondary-color="currentStyle.secondary" :animated="false" />
      <template v-if="activePage === 'today'">
        <button class="btn btn-sm" @click="toggleLayoutEdit">
          {{ layoutEditMode ? '✓ 锁定' : '调表盘' }}
        </button>
        <button v-if="layoutEditMode" class="btn btn-sm" @click="applyAvoidLeftIconsLayout" title="把双表盘移到右侧，腾出桌面左侧留给软件图标">躲图标</button>
        <button v-if="layoutEditMode" class="btn btn-sm" @click="resetDialLayout">默认</button>
      </template>
      <button class="btn btn-sm" @click="togglePrivacyMode" :title="config?.privacyMode ? '关闭隐私打码 (Alt+P)' : '开启隐私打码防偷看 (Alt+P)'">
        {{ config?.privacyMode ? '👁️' : '🙈' }}
      </button>
      <button class="btn btn-sm" @click="togglePaidBreak" :title="paidBreakActive ? '结束带薪放松' : '开启带薪放松计费小彩蛋'">
        {{ paidBreakActive ? '🛑' : '☕' }}
      </button>
      <button class="btn btn-sm" @click="prevWallpaper(true)" title="上一张壁纸">◀</button>
      <button class="btn btn-sm" @click="nextWallpaper(true)" title="换下一张壁纸">换壁纸</button>
      <button class="btn btn-sm" @click="toggleCarousel" :title="config?.skinConfig?.carouselEnabled ? '暂停壁纸自动轮播' : '开启壁纸自动轮播'">
        {{ config?.skinConfig?.carouselEnabled ? '⏸ 暂停' : '▶ 轮播' }}
      </button>
      <button
        v-if="isWinAppMode && (winAppStatus.windowMode !== 'wallpaper_layer' || winAppStatus.isRaised)"
        class="btn btn-sm"
        @click="sendWinAppCommand('returnToWallpaper', true)"
        title="沉回电脑桌面壁纸层，桌面图标浮在上方可点击"
      >
        📌 贴回壁纸
      </button>
      <button
        v-else-if="isWinAppMode"
        class="btn btn-sm"
        @click="sendWinAppCommand('setWindowMode', 'normal_window')"
        title="切换为独立标准窗口"
      >
        独立窗
      </button>
      <button class="btn btn-primary btn-sm" @click="exitDesktopMode">完整栏</button>
    </div>

    <nav
      v-if="!isEmbeddedWallpaperView"
      class="glass-card desktop-floating-nav"
      :class="{ collapsed: desktopNavCollapsed }"
      :style="themeCssVars"
      aria-label="桌面纯净模式页面导航栏"
    >
      <template v-if="!desktopNavCollapsed">
        <button class="desktop-nav-btn" :class="{ active: activePage === 'today' }" @click="switchPage('today')">今日实时</button>
        <button class="desktop-nav-btn" :class="{ active: activePage === 'month' }" @click="switchPage('month')">月度总览</button>
        <button class="desktop-nav-btn" :class="{ active: activePage === 'finance' }" @click="switchPage('finance')">算账与计划</button>
        <button class="desktop-nav-btn" :class="{ active: activePage === 'theme' }" @click="switchPage('theme')">皮肤与风格</button>
        <button class="desktop-nav-btn" :class="{ active: activePage === 'settings' }" @click="switchPage('settings')">工资与设置</button>
        <button class="desktop-nav-collapse" @click="desktopNavCollapsed = true" title="收起导航条">▴</button>
      </template>
      <button v-else class="desktop-nav-btn active" @click="desktopNavCollapsed = false" title="展开页面导航条">
        🧭 导航菜单 ▾
      </button>
    </nav>

    <div class="glass-card desktop-mini-top-right" :style="themeCssVars">
      <WeatherWidget
        :city="config.weatherCity || '北京'"
        :lat="config.weatherLat ?? 39.9042"
        :lon="config.weatherLon ?? 116.4074"
        :theme-vars="themeCssVars"
        @update-city="onUpdateCity"
      />
      <div style="display: flex; align-items: center; gap: 10px;">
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

  <div class="app-shell" :class="{ 'is-desktop-mode': desktopMode }" :style="themeCssVars" v-if="loaded && !pureWallpaperMode">
    <!-- 桌面端临时浮起操作时，顶部提供超清晰回贴按钮与自动保存反馈 -->
    <div
      v-if="isWinAppMode && (winAppStatus.isRaised || winAppStatus.windowMode !== 'wallpaper_layer')"
      class="glass-card winapp-raised-banner"
    >
      <div style="display: flex; align-items: center; gap: 10px; flex-wrap: wrap;">
        <strong>✨ 正在操作看板与调整设置</strong>
        <span class="hint">修改后自动写入本机文件</span>
        <span v-if="saveBadgeVisible" class="save-badge-pill">✓ 已自动保存到本地</span>
        <span v-else-if="lastSavedTimeStr" class="hint">上次保存：{{ lastSavedTimeStr }}</span>
      </div>
      <div style="display: flex; gap: 8px; flex-wrap: wrap;">
        <button class="btn btn-primary btn-sm" @click="sendWinAppCommand('returnToWallpaper', true)">
          📌 完成并贴回桌面壁纸（按 Esc）
        </button>
      </div>
    </div>

    <!-- 顶部极简导航栏（桌面纯净模式下隐藏） -->
    <header v-if="!desktopMode" ref="navbarRef" class="glass-card navbar">
      <div class="nav-left">
        <div class="brand-badge">
          <BrandLogo :size="40" :accent-color="currentStyle.accent" :secondary-color="currentStyle.secondary" />
          <div>
            <div style="font-size: 15px; font-weight: 800;">实时工资看板</div>
            <div class="hint">{{ currentStyle.name }} · {{ currentSkin?.name }}</div>
          </div>
        </div>

        <nav class="nav-tabs">
          <button class="nav-tab" :class="{ active: activePage === 'today' }" @click="switchPage('today')">今日实时</button>
          <button class="nav-tab" :class="{ active: activePage === 'month' }" @click="switchPage('month')">月度总览</button>
          <button class="nav-tab" :class="{ active: activePage === 'finance' }" @click="switchPage('finance')">算账与计划</button>
          <button class="nav-tab" :class="{ active: activePage === 'theme' }" @click="switchPage('theme')">皮肤与风格</button>
          <button class="nav-tab" :class="{ active: activePage === 'settings' }" @click="switchPage('settings')">工资与设置</button>
        </nav>
      </div>

      <div class="nav-right">
        <!-- 天气系统（严格放在已签到+20元正上方） -->
        <div class="weather-checkin-stack">
          <WeatherWidget
            :city="config.weatherCity || '北京'"
            :lat="config.weatherLat ?? 39.9042"
            :lon="config.weatherLon ?? 116.4074"
            :theme-vars="themeCssVars"
            @update-city="onUpdateCity"
          />

          <div style="display: flex; align-items: center; gap: 6px; flex-wrap: wrap;">
            <button v-if="todayIsWorkDay && !checkedInToday" class="btn btn-primary btn-sm" @click="showCheckInModal = true">
              今日可签到 +{{ Math.round(config.checkInBonus || 20) }}元
            </button>
            <span v-else-if="todayIsWorkDay && checkedInToday" class="tag">
              ✓ 今日已签到 +{{ formatFen(todayBonus) }}元
            </span>
            <span v-else class="tag">今日休息日</span>

            <button
              v-if="activePage === 'today'"
              class="btn btn-sm"
              :class="{ 'btn-primary': layoutEditMode }"
              @click="toggleLayoutEdit"
              title="自由拖动两个表盘的位置与缩放大小"
            >
              {{ layoutEditMode ? '✓ 锁定布局' : '调整布局' }}
            </button>
            <button class="btn btn-sm" @click="togglePrivacyMode" :title="config?.privacyMode ? '恢复显示真实金额 (Alt+P)' : '开启隐私打码防偷看 (Alt+P)'">
              {{ config?.privacyMode ? '👁️ 已隐私' : '🙈 防偷看' }}
            </button>
            <button class="btn btn-sm" @click="togglePaidBreak" title="记录带薪喝水/发呆赚了多少钱">
              {{ paidBreakActive ? '🛑 回工位' : '☕ 带薪放松' }}
            </button>
            <button class="btn btn-sm" @click="enterDesktopMode" title="隐藏顶部菜单，保留悬浮导航条嵌入电脑桌面">桌面模式</button>
            <button class="btn btn-sm" @click="pureWallpaperMode = true" title="隐藏面板全屏看壁纸">纯享壁纸</button>
            <button class="btn btn-sm" @click="toggleSound" :title="config.soundEnabled ? '关闭庆祝风铃声' : '开启庆祝风铃声'">
              {{ config.soundEnabled ? '🔊' : '🔇' }}
            </button>
          </div>
        </div>

        <div class="clock-box">
          <div class="clock-date">{{ bj.year }}-{{ pad2(bj.month) }}-{{ pad2(bj.day) }} {{ dayNames[bj.weekday] }}</div>
          <div class="clock-time">
            {{ pad2(bj.hour) }}:{{ pad2(bj.minute) }}:{{ pad2(bj.second) }}<span v-if="!config?.ecoMode" class="clock-ms">.{{ pad3(bj.ms) }}</span>
          </div>
        </div>
      </div>
    </header>

    <!-- 布局编辑提示栏（全模式可用且固定置顶，彻底防止被大表盘挡住） -->
    <div v-if="activePage === 'today' && layoutEditMode" class="glass-card layout-edit-bar">
      <div style="font-size: 13px; font-weight: 700;">
        📐 自由排版模式：按住表盘顶部的拖动手柄可挪到屏幕任意位置，点 +/- 或拖动右下角 ◢ 可自由放大缩小
      </div>
      <div style="display: flex; gap: 8px; flex-wrap: wrap;">
        <button class="btn btn-sm" @click="applyAvoidLeftIconsLayout">➡️ 躲开桌面左侧图标</button>
        <button class="btn btn-sm" @click="resetDialLayout">恢复默认位置与大小</button>
        <button class="btn btn-primary btn-sm" @click="toggleLayoutEdit">✓ 锁定布局</button>
      </div>
    </div>

    <!-- 页面 1：极简今日实时（支持默认对称留白 + 自由拖动缩放位置） -->
    <main v-if="activePage === 'today'" class="today-stage">
      <DraggableResizableBox
        ref="salaryBoxRef"
        title="今日挣钱表盘"
        :editing="layoutEditMode"
        :free-mode="Boolean(config.dialLayout?.customPositioned)"
        :rect="config.dialLayout?.salaryDial"
        :min-top-px="desktopMode ? 68 : standardMinTopPx"
        @ensure-free="ensureFreeLayout"
        @update:rect="val => { config.dialLayout.salaryDial = val }"
        @commit="saveConfig"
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
          @go-settings="switchPage('settings')"
          @go-month="switchPage('month')"
        />
      </DraggableResizableBox>

      <!-- 中间通透留白区：专门留给高清壁纸主角 -->
      <div v-if="!config.dialLayout?.customPositioned" class="center-spacer"></div>

      <!-- 右侧：下班倒计时圆形表盘时钟 -->
      <DraggableResizableBox
        ref="offWorkBoxRef"
        title="下班倒计时表盘"
        :editing="layoutEditMode"
        :free-mode="Boolean(config.dialLayout?.customPositioned)"
        :rect="config.dialLayout?.offWorkDial"
        :min-top-px="desktopMode ? 68 : standardMinTopPx"
        @ensure-free="ensureFreeLayout"
        @update:rect="val => { config.dialLayout.offWorkDial = val }"
        @commit="saveConfig"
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
        />
      </DraggableResizableBox>
    </main>

    <!-- 页面 2：月度总览 -->
    <main v-if="activePage === 'month'" style="display: grid; gap: 18px;">
      <section class="glass-card">
        <div class="section-head">
          <div>
            <div style="display: flex; align-items: center; gap: 10px; flex-wrap: wrap;">
              <div class="section-title">{{ bj.year }}年{{ bj.month }}月 收入总览</div>
              <span class="tag" :style="paydayCountdown.isToday ? 'background: linear-gradient(135deg, var(--accent), var(--secondary)); color: #fff;' : ''">
                💰 {{ paydayCountdown.text }}
              </span>
            </div>
            <div class="hint">本月前几日已自动补签 +20元/天，可在下方日历随时单日开关补签或请假</div>
          </div>
          <div style="display: flex; gap: 8px; flex-wrap: wrap;">
            <button class="btn btn-sm" @click="activePage = 'today'">返回表盘日薪 →</button>
            <button class="btn btn-primary btn-sm" @click="activePage = 'finance'">去月度算账与攒钱计划 →</button>
          </div>
        </div>

        <div style="display: flex; align-items: baseline; gap: 10px; flex-wrap: wrap; margin-bottom: 16px;">
          <span style="font-size: 24px; font-weight: 800; color: var(--accent);">¥</span>
          <span style="font-family: monospace; font-size: clamp(36px, 5vw, 52px); font-weight: 800; color: var(--accent);">
            {{ config.privacyMode ? '***.**' : formatFen(monthSummary.earnedNow) }}
          </span>
          <span class="hint">本月预计总收入：{{ config.privacyMode ? '¥***.**' : `¥${formatFen(monthSummary.projectedTotal)}` }}</span>
        </div>

        <div class="grid-4">
          <div class="kpi-box">
            <div class="kpi-label">基础工资累计（含今日实时）</div>
            <div class="kpi-val">{{ config.privacyMode ? '¥***.**' : `¥${formatFen(monthSummary.baseEarnedNow)}` }}</div>
          </div>
          <div class="kpi-box">
            <div class="kpi-label">工作日签到奖金累计</div>
            <div class="kpi-val">{{ config.privacyMode ? '¥***.**' : `¥${formatFen(monthSummary.earnedCheckInBonus)}` }}</div>
          </div>
          <div class="kpi-box">
            <div class="kpi-label">餐补累计</div>
            <div class="kpi-val">{{ config.privacyMode ? '¥***.**' : `¥${formatFen(monthSummary.mealEarnedNow)}` }}</div>
          </div>
          <div class="kpi-box">
            <div class="kpi-label">实习补贴累计</div>
            <div class="kpi-val">{{ config.privacyMode ? '¥***.**' : `¥${formatFen(monthSummary.internEarnedNow)}` }}</div>
          </div>
        </div>

        <div class="grid-4" style="margin-top: 10px;">
          <div class="kpi-box">
            <div class="kpi-label">当前等效基础日薪</div>
            <div class="kpi-val">{{ config.privacyMode ? '¥***.**/天' : `¥${formatFen(effectiveBaseDailyWage)}/天` }}</div>
          </div>
          <div class="kpi-box">
            <div class="kpi-label">本月出勤 / 总工作日</div>
            <div class="kpi-val">{{ monthSummary.workedDaysDisplay }} 天</div>
          </div>
          <div class="kpi-box">
            <div class="kpi-label">本月累计工时</div>
            <div class="kpi-val">{{ monthSummary.workedHoursNow.toFixed(2) }} 小时</div>
          </div>
          <div class="kpi-box">
            <div class="kpi-label">额外补贴 / 扣款</div>
            <div class="kpi-val">{{ config.privacyMode ? '¥***.**' : `¥${formatFen(config.monthAdjustment || 0)}` }}</div>
          </div>
        </div>
      </section>

      <section class="glass-card">
        <div class="section-head">
          <div>
            <div class="section-title">{{ bj.year }}年{{ bj.month }}月 出勤与签到日历</div>
            <div class="hint">点击任意日期可设置请假扣薪、带薪年假或 1.5倍/2倍加班；点击格内「✓+20 / +补签」开关签到</div>
          </div>
          <div style="display: flex; gap: 8px; flex-wrap: wrap;">
            <button class="btn btn-primary btn-sm" @click="backfillMonthCheckIns">一键补签本月前几日</button>
            <button class="btn btn-sm" @click="clearOverrides">清除请假/加班标记</button>
          </div>
        </div>

        <div class="calendar-grid">
          <div v-for="w in ['一', '二', '三', '四', '五', '六', '日']" :key="w" class="cal-weekday">周{{ w }}</div>
          <div v-for="n in calendarLeadingBlanks" :key="'b' + n" class="cal-day empty"></div>
          <div
            v-for="item in calendarDays"
            :key="item.dateKey"
            class="cal-day"
            :class="{ today: item.isToday, future: item.isFuture, off: !item.isWorkDay }"
            @click="toggleDayOverride(item)"
          >
            <div style="display: flex; justify-content: space-between; font-size: 13px; font-weight: 700;">
              <span>{{ item.day }}{{ item.hasOverride ? '*' : '' }}</span>
              <span class="hint">{{ item.isWorkDay ? item.hours.toFixed(1) + 'h' : '休' }}</span>
            </div>
            <div class="hint" style="font-size: 11px;">{{ item.reason }}</div>
            <div style="display: flex; justify-content: space-between; align-items: center; gap: 4px;">
              <span style="font-size: 11px; font-weight: 700; color: var(--accent); font-family: monospace;">
                {{ item.isWorkDay ? '¥' + formatFen(item.dayTotal) : '-' }}
              </span>
              <button
                v-if="item.isWorkDay && !item.isFuture"
                class="checkin-mini-btn"
                :class="{ signed: item.checkedIn }"
                @click.stop="toggleDayCheckIn(item.dateKey)"
                :title="item.checkedIn ? '点击取消当天签到' : '点击补签当天+20元'"
              >
                {{ item.checkedIn ? '✓+20' : '+补签' }}
              </button>
            </div>
          </div>
        </div>
      </section>
    </main>

    <!-- 页面 3：算账与攒钱计划 -->
    <FinanceAndPlansPage
      v-if="activePage === 'finance'"
      :config="config"
      :live-projected-income="monthSummary.projectedTotal"
      :current-month-key="`${bj.year}-${pad2(bj.month)}`"
      :privacy-mode="Boolean(config.privacyMode)"
      @save="saveConfig"
      @celebrate="triggerCelebration"
    />

    <!-- 页面 4：皮肤与风格（24 种风格 + 自定义壁纸接入 + 全球经典壁纸 TOP + 动漫漫威壁纸） -->
    <main v-if="activePage === 'theme'" style="display: grid; gap: 18px;">
      <!-- 24 种界面风格 -->
      <section class="glass-card">
        <div class="section-head">
          <div>
            <div class="section-title">界面视觉风格（共 24 种风格）</div>
            <div class="hint">一键切换科技风、自然风、极简白、暗夜黑、赛博霓虹、樱花粉等 24 种质感主题</div>
          </div>
          <div style="display: flex; align-items: center; gap: 8px; flex-wrap: wrap;">
            <a href="./logo.svg" download="salary-tracker-logo.svg" class="btn btn-sm" style="text-decoration: none;">
              <BrandLogo :size="16" :accent-color="currentStyle.accent" :secondary-color="currentStyle.secondary" :animated="false" />
              下载专属标志
            </a>
            <span class="tag">当前：{{ currentStyle.name }}</span>
          </div>
        </div>

        <div class="style-grid">
          <div
            v-for="st in UI_STYLES"
            :key="st.id"
            class="style-chip"
            :class="{ active: config.skinConfig.styleId === st.id }"
            :style="{ background: `rgb(${st.cardBg})`, color: st.text, borderColor: config.skinConfig.styleId === st.id ? st.accent : st.border }"
            @click="selectStyle(st.id)"
          >
            <span class="style-dot" :style="{ background: `linear-gradient(135deg, ${st.accent}, ${st.secondary})` }"></span>
            <div>
              <div style="font-size: 13px; font-weight: 700;">{{ st.name }}</div>
              <div style="font-size: 10px; opacity: 0.78;">{{ st.tag }}</div>
            </div>
          </div>
        </div>
      </section>

      <!-- 我的自定义壁纸接入 -->
      <section class="glass-card">
        <div class="section-head">
          <div>
            <div class="section-title">接入我自己的壁纸（本地上传 / 网址链接）</div>
            <div class="hint">上传你自己的本地电脑/手机美图（自动压缩存入浏览器），或粘贴任何图片网址直接当背景</div>
          </div>
          <div style="display: flex; gap: 8px; flex-wrap: wrap;">
            <input ref="localFileInput" type="file" accept="image/*" multiple style="display: none;" @change="onUploadLocalWallpapers" />
            <button class="btn btn-primary btn-sm" @click="localFileInput?.click()">📁 上传本地图片</button>
            <button
              v-if="customWallpapersMerged.length"
              class="btn btn-sm"
              :class="{ 'btn-primary': config.skinConfig.skinId === 'custom_user' }"
              @click="selectSkin('custom_user')"
            >
              轮播我的壁纸 ({{ customWallpapersMerged.length }}张)
            </button>
          </div>
        </div>

        <!-- 粘贴网络图片链接接入 -->
        <div style="display: flex; gap: 8px; flex-wrap: wrap; margin-bottom: 12px;">
          <input type="text" class="input" style="flex: 2; min-width: 220px;" v-model="newWallpaperUrl" placeholder="粘贴图片直链（例如：https://.../my-wallpaper.jpg）" />
          <input type="text" class="input" style="flex: 1; min-width: 120px;" v-model="newWallpaperName" placeholder="起个名字（可选）" />
          <button class="btn btn-primary btn-sm" @click="addCustomUrlWallpaper">🔗 接入网址壁纸</button>
        </div>
        <div v-if="customWpTip" class="hint" style="margin-bottom: 8px; color: var(--accent);">{{ customWpTip }}</div>

        <div v-if="customWallpapersMerged.length === 0" class="hint">
          暂无自定义壁纸，点击上方「📁 上传本地图片」或输入网络图片链接即可添加。
        </div>
        <div v-else class="wp-preview-row">
          <div
            v-for="(item, idx) in customWallpapersMerged"
            :key="item.id"
            style="position: relative;"
          >
            <div
              class="wp-thumb"
              :class="{ active: config.skinConfig.skinId === 'custom_user' && currentWallpaperIndex === idx }"
              :style="{ backgroundImage: `url('${item.src}')` }"
              @click="useCustomWallpaper(idx)"
            ></div>
            <div style="display: flex; justify-content: space-between; align-items: center; margin-top: 4px;">
              <span class="hint" style="overflow: hidden; text-overflow: ellipsis; white-space: nowrap; max-width: 110px;">{{ item.name }}</span>
              <button class="btn btn-sm btn-danger" style="padding: 1px 6px; font-size: 10px;" @click="removeCustomWallpaper(item)">删</button>
            </div>
          </div>
        </div>
      </section>

      <!-- 高清精选壁纸库与分类筛选 -->
      <section class="glass-card">
        <div class="section-head">
          <div>
            <div class="section-title">高审美 4K 精选壁纸库与通透度调节（共 {{ skins.length }} 套专题）</div>
            <div class="hint">新增性感、可爱、御姐与国风 24 张全风格美女壁纸，并全系加量超跑、风景、旅游、斗破、鬼灭与漫威大片</div>
          </div>

          <div style="display: flex; flex-wrap: wrap; align-items: center; gap: 12px;">
            <label class="hint" style="display: flex; align-items: center; gap: 6px; cursor: pointer;">
              <input type="checkbox" v-model="config.skinConfig.carouselEnabled" @change="saveConfig" />
              自动轮播
            </label>
            <select
              v-if="config.skinConfig.carouselEnabled"
              class="input"
              style="width: 128px; padding: 5px 8px; font-size: 12px;"
              v-model.number="config.skinConfig.carouselIntervalSec"
              @change="saveConfig"
              title="壁纸自动切换时间间隔"
            >
              <option :value="15">每 15 秒</option>
              <option :value="30">每 30 秒</option>
              <option :value="60">每 1 分钟 (推荐)</option>
              <option :value="300">每 5 分钟</option>
              <option :value="900">每 15 分钟</option>
              <option :value="1800">每 30 分钟</option>
              <option :value="3600">每 1 小时</option>
            </select>
            <label class="hint" style="display: flex; align-items: center; gap: 6px;">
              背景压暗 {{ Math.round((config.skinConfig.bgOverlayOpacity ?? 0) * 100) }}%
              <input type="range" min="0" max="0.6" step="0.05" v-model.number="config.skinConfig.bgOverlayOpacity" @change="saveConfig" />
            </label>
            <label class="hint" style="display: flex; align-items: center; gap: 6px;">
              卡片浓度 {{ Math.round((config.skinConfig.cardOpacity ?? 0.44) * 100) }}%
              <input type="range" min="0.20" max="0.88" step="0.02" v-model.number="config.skinConfig.cardOpacity" @change="saveConfig" />
            </label>
            <button class="btn btn-sm" @click="prevWallpaper(true)">◀ 上一张</button>
            <button class="btn btn-sm" @click="nextWallpaper(true)">下一张 ▶</button>
          </div>
        </div>

        <!-- 分类筛选胶囊 -->
        <div class="skin-filter-bar">
          <button
            class="skin-filter-pill"
            :class="{ active: skinCategoryFilter === 'all' }"
            @click="skinCategoryFilter = 'all'"
          >全部 ({{ skins.length }})</button>
          <button
            class="skin-filter-pill"
            :class="{ active: skinCategoryFilter === 'favorites' || config.skinConfig.skinId === 'favorite_user' }"
            @click="skinCategoryFilter = 'favorites'"
          >❤️ 我的收藏 ({{ favoriteWallpapersList.length }})</button>
          <button
            class="skin-filter-pill"
            :class="{ active: skinCategoryFilter === 'beauty' }"
            @click="skinCategoryFilter = 'beauty'"
          >💃 绝美美女 ({{ beautySkins.length }})</button>
          <button
            class="skin-filter-pill"
            :class="{ active: skinCategoryFilter === 'featured' }"
            @click="skinCategoryFilter = 'featured'"
          >🌟 精选专题 ({{ featuredSkins.length }})</button>
          <button
            class="skin-filter-pill"
            :class="{ active: skinCategoryFilter === 'anime_hot' }"
            @click="skinCategoryFilter = 'anime_hot'"
          >🔥 爆款动漫与国漫 ({{ hotAnimeSkins.length }})</button>
          <button
            class="skin-filter-pill"
            :class="{ active: skinCategoryFilter === 'marvel' }"
            @click="skinCategoryFilter = 'marvel'"
          >⚡ 复仇者联盟 ({{ marvelSkins.length }})</button>
          <button
            class="skin-filter-pill"
            :class="{ active: skinCategoryFilter === 'classic_cute' }"
            @click="skinCategoryFilter = 'classic_cute'"
          >🎨 全球高赞与萌宠 ({{ classicCuteSkins.length }})</button>
        </div>

        <!-- 个人收藏夹专属混播视图（切到“我的收藏”筛选胶囊时显示） -->
        <div v-if="skinCategoryFilter === 'favorites'" style="margin-bottom: 18px; padding: 12px 14px; border-radius: 14px; background: var(--soft-bg); border: 1px solid var(--border);">
          <div style="display: flex; align-items: center; justify-content: space-between; flex-wrap: wrap; gap: 10px; margin-bottom: 8px;">
            <div class="hint" style="margin: 0;">
              ❤️ 已收藏 <strong>{{ favoriteWallpapersList.length }}</strong> 张精选壁纸，可随时开启“只播我的收藏”专属混播
            </div>
            <button
              v-if="favoriteWallpapersList.length"
              class="btn btn-sm"
              :class="{ 'btn-primary': config.skinConfig.skinId === 'favorite_user' }"
              @click="selectSkin('favorite_user')"
            >
              {{ config.skinConfig.skinId === 'favorite_user' ? '✓ 正在播放我的收藏夹' : '▶ 只播我的收藏壁纸' }}
            </button>
          </div>
          <div v-if="favoriteWallpapersList.length" class="wp-preview-row">
            <div
              v-for="(wp, i) in favoriteWallpapersList"
              :key="`fav_${wp}`"
              class="wp-thumb"
              :class="{ active: config.skinConfig.skinId === 'favorite_user' && currentWallpaperIndex === i }"
              :style="{ backgroundImage: `url('${wp}')` }"
              @click="pickFavoriteWallpaper(i)"
            >
              <button
                class="wp-fav-btn is-fav"
                title="取消收藏"
                @click.stop="toggleFavoriteWallpaper(wp)"
              >❤️</button>
            </div>
          </div>
          <div v-else class="hint" style="padding: 12px 0;">
            还没有收藏任何壁纸哦～在下方壁纸预览缩略图右上角点击 🤍，就能把心仪壁纸收进专属收藏夹！
          </div>
        </div>

        <!-- 当前选中主题的单张壁纸快速预览与小红心收藏墙（置顶免滚屏） -->
        <div v-if="skinCategoryFilter !== 'favorites' && currentWallpapers.length && config.skinConfig.skinId !== 'custom_user' && config.skinConfig.skinId !== 'favorite_user'" style="margin-bottom: 18px;">
          <div style="display: flex; align-items: center; justify-content: space-between; flex-wrap: wrap; gap: 8px;">
            <div class="hint">当前专题「{{ currentSkin?.name }}」第 {{ currentWallpaperIndex + 1 }} / {{ currentWallpapers.length }} 张（点击固定选用，右上角点 🤍 收藏）：</div>
          </div>
          <div class="wp-preview-row">
            <div
              v-for="(wp, i) in currentWallpapers"
              :key="wp"
              class="wp-thumb"
              :class="{ active: currentWallpaperIndex === i }"
              :style="{ backgroundImage: `url('${wp}')` }"
              @click="pickWallpaper(i)"
            >
              <button
                class="wp-fav-btn"
                :class="{ 'is-fav': isFavoriteWallpaper(wp) }"
                :title="isFavoriteWallpaper(wp) ? '移出我的收藏' : '加入我的收藏'"
                @click.stop="toggleFavoriteWallpaper(wp)"
              >{{ isFavoriteWallpaper(wp) ? '❤️' : '🤍' }}</button>
            </div>
          </div>
        </div>

        <!-- 分组0：绝美美女多风格专题（全风格轮播 / 性感迷人 / 元气可爱 / 冷艳御姐 / 国风唯美） -->
        <div v-if="skinCategoryFilter === 'all' || skinCategoryFilter === 'beauty'" style="margin-bottom: 20px;">
          <div class="section-title" style="font-size: 14px; margin-bottom: 10px;">💃 绝美美女专题：全风格轮播 · 性感 · 可爱 · 御姐 · 国风</div>
          <div class="skin-grid">
            <div
              v-for="skin in beautySkins"
              :key="skin.id"
              class="skin-card"
              :class="{ active: config.skinConfig.skinId === skin.id }"
              @click="selectSkin(skin.id)"
            >
              <div class="skin-thumb" :style="{ backgroundImage: skin.wallpapers.length ? `url('${skin.wallpapers[0]}')` : 'none' }">
                <span v-if="skin.badgeText" class="skin-badge">{{ skin.badgeText }}</span>
              </div>
              <div class="skin-info">
                <div>{{ skin.name }}</div>
                <div class="hint">{{ skin.category }} · {{ skin.wallpapers.length }}张</div>
              </div>
            </div>
          </div>
        </div>

        <!-- 分组1：精选专题（超跑 / 风景 / 旅游 / 经典名作） -->
        <div v-if="skinCategoryFilter === 'all' || skinCategoryFilter === 'featured'" style="margin-bottom: 20px;">
          <div class="section-title" style="font-size: 14px; margin-bottom: 10px;">🌟 热门精选专题：超跑 · 风景 · 旅游 · 经典</div>
          <div class="skin-grid">
            <div
              v-for="skin in featuredSkins"
              :key="skin.id"
              class="skin-card"
              :class="{ active: config.skinConfig.skinId === skin.id }"
              @click="selectSkin(skin.id)"
            >
              <div class="skin-thumb" :style="{ backgroundImage: skin.wallpapers.length ? `url('${skin.wallpapers[0]}')` : 'none' }">
                <span v-if="skin.badgeText" class="skin-badge">{{ skin.badgeText }}</span>
              </div>
              <div class="skin-info">
                <div>{{ skin.name }}</div>
                <div class="hint">{{ skin.category }} · {{ skin.wallpapers.length }}张</div>
              </div>
            </div>
          </div>
        </div>

        <!-- 分组2：爆款国漫与热血动漫 -->
        <div v-if="skinCategoryFilter === 'all' || skinCategoryFilter === 'anime_hot'" style="margin-bottom: 20px;">
          <div class="section-title" style="font-size: 14px; margin-bottom: 10px;">🔥 爆款国漫与热血动漫（斗破苍穹 · 鬼灭之刃 · 海贼王等）</div>
          <div class="skin-grid">
            <div
              v-for="skin in hotAnimeSkins"
              :key="skin.id"
              class="skin-card"
              :class="{ active: config.skinConfig.skinId === skin.id }"
              @click="selectSkin(skin.id)"
            >
              <div class="skin-thumb" :style="{ backgroundImage: skin.wallpapers.length ? `url('${skin.wallpapers[0]}')` : 'none' }">
                <span v-if="skin.badgeText" class="skin-badge">{{ skin.badgeText }}</span>
              </div>
              <div class="skin-info">
                <div>{{ skin.name }}</div>
                <div class="hint">{{ skin.category }} · {{ skin.wallpapers.length }}张</div>
              </div>
            </div>
          </div>
        </div>

        <!-- 分组3：复仇者联盟漫威史诗 -->
        <div v-if="skinCategoryFilter === 'all' || skinCategoryFilter === 'marvel'" style="margin-bottom: 20px;">
          <div class="section-title" style="font-size: 14px; margin-bottom: 10px;">⚡ 复仇者联盟 · 漫威史诗大片（全面换新）</div>
          <div class="skin-grid">
            <div
              v-for="skin in marvelSkins"
              :key="skin.id"
              class="skin-card"
              :class="{ active: config.skinConfig.skinId === skin.id }"
              @click="selectSkin(skin.id)"
            >
              <div class="skin-thumb" :style="{ backgroundImage: skin.wallpapers.length ? `url('${skin.wallpapers[0]}')` : 'none' }">
                <span v-if="skin.badgeText" class="skin-badge">{{ skin.badgeText }}</span>
              </div>
              <div class="skin-info">
                <div>{{ skin.name }}</div>
                <div class="hint">{{ skin.category }} · {{ skin.wallpapers.length }}张</div>
              </div>
            </div>
          </div>
        </div>

        <!-- 分组4：全球高赞经典与治愈萌宠 -->
        <div v-if="skinCategoryFilter === 'all' || skinCategoryFilter === 'classic_cute'">
          <div class="section-title" style="font-size: 14px; margin-bottom: 10px;">🎨 全球高赞经典榜与治愈萌宠</div>
          <div class="skin-grid">
            <div
              v-for="skin in classicCuteSkins"
              :key="skin.id"
              class="skin-card"
              :class="{ active: config.skinConfig.skinId === skin.id }"
              @click="selectSkin(skin.id)"
            >
              <div class="skin-thumb" :style="{ backgroundImage: skin.wallpapers.length ? `url('${skin.wallpapers[0]}')` : 'none' }">
                <span v-if="skin.badgeText" class="skin-badge">{{ skin.badgeText }}</span>
              </div>
              <div class="skin-info">
                <div>{{ skin.name }}</div>
                <div class="hint">{{ skin.category }} · {{ skin.wallpapers.length }}张</div>
              </div>
            </div>
          </div>
        </div>
      </section>

      <!-- 嵌入 Windows 电脑桌面指引与桌面客户端联动控制 -->
      <section class="glass-card">
        <div class="section-head">
          <div>
            <div class="section-title">🖥️ 把实时工资看板直接嵌入 Windows 电脑桌面</div>
            <div class="hint">无需额外壁纸软件，使用本机桌面小软件即可一键贴进桌面底层、融合底部任务栏小条并保留导航切换</div>
          </div>
          <div style="display: flex; gap: 8px; flex-wrap: wrap;">
            <button class="btn btn-primary btn-sm" @click="copyDesktopUrl">
              {{ desktopUrlCopied ? '✓ 已复制桌面网址' : '📋 复制桌面纯净模式网址' }}
            </button>
            <button v-if="!desktopMode" class="btn btn-sm" @click="enterDesktopMode">🖥️ 立即预览桌面模式</button>
          </div>
        </div>

        <div v-if="isWinAppMode" class="winapp-control-panel">
          <div style="display: flex; flex-wrap: wrap; gap: 8px; align-items: center; justify-content: space-between;">
            <span style="font-size: 13px; font-weight: 700;">✨ 桌面客户端联动控制（已连接本机桌面程序）</span>
            <div style="display: flex; gap: 8px; flex-wrap: wrap;">
              <button
                class="btn btn-sm"
                :class="{ 'btn-primary': winAppStatus.windowMode === 'wallpaper_layer' }"
                @click="sendWinAppCommand('setWindowMode', 'wallpaper_layer')"
              >🖼️ 纯壁纸底层（桌面图标可点·推荐）</button>
              <button
                class="btn btn-sm"
                :class="{ 'btn-primary': winAppStatus.windowMode === 'normal_window' }"
                @click="sendWinAppCommand('setWindowMode', 'normal_window')"
              >独立标准窗口</button>
              <button
                class="btn btn-sm"
                :class="{ 'btn-primary': winAppStatus.windowMode === 'desktop_interactive' }"
                @click="sendWinAppCommand('setWindowMode', 'desktop_interactive')"
              >桌面铺满交互</button>
              <button
                class="btn btn-sm"
                :class="{ 'btn-primary': winAppStatus.showTaskbarWidget }"
                @click="sendWinAppCommand('toggleTaskbarWidget', !winAppStatus.showTaskbarWidget)"
              >{{ winAppStatus.showTaskbarWidget ? '✓ 底部任务栏小条已开启' : '开启任务栏小条' }}</button>
              <button
                class="btn btn-sm"
                :class="{ 'btn-primary': winAppStatus.autoStart }"
                @click="sendWinAppCommand('toggleAutoStart', !winAppStatus.autoStart)"
              >{{ winAppStatus.autoStart ? '✓ 开机自启已开启' : '开启开机自启' }}</button>
            </div>
          </div>
          <div class="hint" style="margin-top: 8px;">
            提示：贴回壁纸底层后，桌面软件图标会浮在上面随便双击；随时点底部任务栏小条或按 Alt+Shift+W 浮上来操作看板。
          </div>
        </div>

        <div class="desktop-guide-steps">
          <div class="desktop-guide-step">
            <strong>方式一：双击桌面专属小软件</strong>
            <span class="hint">直接双击桌面上的「实时工资看板」快捷方式，即可免第三方软件贴进桌面最底层、显示底部任务栏实时金额与下班倒计时，并右键托盘随时切换形态。</span>
          </div>
          <div class="desktop-guide-step">
            <strong>方式二：配合动态壁纸软件</strong>
            <span class="hint">也支持在免费开源的 <b>Lively Wallpaper</b> 或 <b>Wallpaper Engine</b> 中选择“添加网址壁纸”，粘贴本页提供的「桌面纯净模式网址」。</span>
          </div>
          <div class="desktop-guide-step">
            <strong>自由导航与拖动表盘</strong>
            <span class="hint">嵌入桌面后，顶部正中保留半透明悬浮导航条可直达 5 大功能页，点击「调整表盘」还能自由拖动两块表盘的位置与大小。</span>
          </div>
        </div>
      </section>
    </main>

    <!-- 页面 5：工资与排班设置 -->
    <main v-if="activePage === 'settings'" style="display: grid; gap: 18px;">
      <section class="glass-card">
        <div class="section-head">
          <div>
            <div class="section-title">薪资模式与补贴设置</div>
            <div class="hint">
              修改数值后会自动保存到本地
              <span v-if="saveBadgeVisible" class="save-badge-pill" style="margin-left: 6px;">✓ 已保存</span>
            </div>
          </div>
          <div style="display: flex; gap: 8px; flex-wrap: wrap;">
            <button class="btn btn-sm" :class="{ 'btn-primary': config.payMode === 'daily' }" @click="switchPayMode('daily')">按日薪计算</button>
            <button class="btn btn-sm" :class="{ 'btn-primary': config.payMode === 'monthly' }" @click="switchPayMode('monthly')">按月薪计算</button>
            <button class="btn btn-sm" @click="resetDefault">恢复默认 170元配置</button>
          </div>
        </div>

        <div v-if="config.payMode === 'daily'" class="form-grid" style="margin-bottom: 16px;">
          <div class="field">
            <label>基础日薪（元/天）</label>
            <input type="number" step="0.01" min="0" class="input" v-model.number="config.dailyWage" @input="scheduleAutoSave" @change="saveConfig" />
          </div>
          <div class="field">
            <label>日薪计算规则</label>
            <select class="input" v-model="config.dailyCalcRule" @change="saveConfig">
              <option value="daily_fixed">固定日薪平摊到当天工时</option>
              <option value="hourly_rate">按标准7.5小时折算时薪</option>
            </select>
          </div>
        </div>

        <div v-else class="form-grid" style="margin-bottom: 16px;">
          <div class="field">
            <label>月薪金额（元/月）</label>
            <input type="number" step="100" min="0" class="input" v-model.number="config.monthlySalary" @input="scheduleAutoSave" @change="saveConfig" />
          </div>
          <div class="field">
            <label>月薪折算日薪算法</label>
            <select class="input" v-model="config.monthlyCalcRule" @change="saveConfig">
              <option value="actual_workdays">按本月标准工作日平摊（月薪 ÷ {{ monthStandardWorkDays }}天）</option>
              <option value="legal_2175">按法定平均计薪天数（月薪 ÷ 21.75天）</option>
              <option value="custom_days">按自定义月计薪天数折算</option>
            </select>
          </div>
          <div class="field" v-if="config.monthlyCalcRule === 'custom_days'">
            <label>自定义每月计薪天数</label>
            <input type="number" step="0.25" min="1" class="input" v-model.number="config.customMonthDays" @input="scheduleAutoSave" @change="saveConfig" />
          </div>
          <div class="field">
            <label>折算等效基础日薪</label>
            <div class="input" style="font-weight: 700; color: var(--accent);">¥{{ formatFen(effectiveBaseDailyWage) }} / 天</div>
          </div>
        </div>

        <div class="section-title" style="font-size: 14px; margin: 14px 0 10px;">餐补、实习补贴、签到奖金与发薪日</div>
        <div class="form-grid">
          <div class="field">
            <label>餐补发放方式</label>
            <select class="input" v-model="config.mealAllowanceMode" @change="saveConfig">
              <option value="daily">按工作日每天补贴</option>
              <option value="monthly">按每月固定补贴</option>
            </select>
          </div>
          <div class="field">
            <label>餐补金额（元/{{ config.mealAllowanceMode === 'daily' ? '工作日' : '月' }}）</label>
            <input type="number" step="1" min="0" class="input" v-model.number="config.mealAllowanceAmount" @input="scheduleAutoSave" @change="saveConfig" />
          </div>
          <div class="field">
            <label>实习补贴发放方式</label>
            <select class="input" v-model="config.internSubsidyMode" @change="saveConfig">
              <option value="monthly">按每月固定补贴</option>
              <option value="daily">按工作日每天补贴</option>
            </select>
          </div>
          <div class="field">
            <label>实习补贴金额（元/{{ config.internSubsidyMode === 'daily' ? '工作日' : '月' }}）</label>
            <input type="number" step="1" min="0" class="input" v-model.number="config.internSubsidyAmount" @input="scheduleAutoSave" @change="saveConfig" />
          </div>
          <div class="field">
            <label>工作日签到奖金（元/天）</label>
            <input type="number" step="1" min="0" class="input" v-model.number="config.checkInBonus" @input="scheduleAutoSave" @change="saveConfig" />
          </div>
          <div class="field">
            <label>其他补贴 / 扣款调整（元）</label>
            <input type="number" step="0.01" class="input" v-model.number="config.monthAdjustment" @input="scheduleAutoSave" @change="saveConfig" />
          </div>
          <div class="field">
            <label>每月发薪日（1~31 日）</label>
            <input type="number" step="1" min="1" max="31" class="input" v-model.number="config.paydayDay" @input="scheduleAutoSave" @change="saveConfig" />
          </div>
          <div class="field">
            <label>发薪日倒计时预览</label>
            <div class="input" style="font-weight: 700; color: var(--accent);">{{ paydayCountdown.text }}</div>
          </div>
        </div>
      </section>

      <section class="glass-card">
        <div class="section-head">
          <div class="section-title">大小周与上班时段设置</div>
        </div>

        <div class="form-grid" style="margin-bottom: 16px;">
          <div class="field">
            <label>大小周制度</label>
            <select class="input" v-model="config.bigSmallMode" @change="saveConfig">
              <option value="enabled">开启大小周（隔周周六上班）</option>
              <option value="every_sat">每周六都上班（单休）</option>
              <option value="disabled">关闭大小周（双休）</option>
            </select>
          </div>
          <div class="field">
            <label>本周类型</label>
            <select class="input" :disabled="config.bigSmallMode !== 'enabled'" :value="thisWeekType" @change="onThisWeekTypeChange($event.target.value)">
              <option value="big">本周是大周（本周六上班）</option>
              <option value="small">本周是小周（本周六休息）</option>
            </select>
          </div>
        </div>

        <div style="display: grid; gap: 10px;">
          <div
            v-for="wd in displayOrder"
            :key="wd"
            style="padding: 12px; border-radius: 12px; background: var(--soft-bg); border: 1px solid var(--border); display: grid; gap: 8px;"
          >
            <div style="display: flex; justify-content: space-between; align-items: center;">
              <div style="font-weight: 700;">
                {{ dayNames[wd] }}
                <span class="tag" style="margin-left: 6px;">{{ getScheduleHours(wd).toFixed(2) }} 小时</span>
              </div>
              <button class="btn btn-sm" @click="addSlot(wd)">+ 添加时段</button>
            </div>
            <div v-if="!config.schedules[wd] || config.schedules[wd].length === 0" class="hint">休息日</div>
            <div v-else style="display: flex; flex-wrap: wrap; gap: 10px;">
              <div v-for="(slot, idx) in config.schedules[wd]" :key="idx" style="display: flex; align-items: center; gap: 6px;">
                <input type="time" class="input" style="width: auto; padding: 5px 8px;" v-model="slot.start" @change="saveConfig" />
                <span class="hint">-</span>
                <input type="time" class="input" style="width: auto; padding: 5px 8px;" v-model="slot.end" @change="saveConfig" />
                <button class="btn btn-sm btn-danger" @click="removeSlot(wd, idx)">删</button>
              </div>
            </div>
          </div>
        </div>
      </section>

      <!-- 体验优化：隐私、省电、节假日调休与情绪陪伴 -->
      <section class="glass-card">
        <div class="section-head">
          <div>
            <div class="section-title">隐私防护、省电运行、中国节假日与情绪陪伴</div>
            <div class="hint">防偷看打码、桌面节能降帧、全年调休识别与下班治愈总结</div>
          </div>
          <button class="btn btn-sm" @click="triggerOffWorkSummaryCelebration">🎉 预览今日下班收工总结</button>
        </div>

        <div style="display: grid; gap: 10px;">
          <div class="setting-switch-row">
            <div>
              <strong>🙈 隐私打码模式 / 老板键（网页 Alt+P · 客户端 Alt+Shift+P）</strong>
              <div class="hint">开启后隐藏表盘、月总览、激励浮窗和底部任务栏具体金额，只保留进度条与下班倒计时</div>
            </div>
            <button class="btn btn-sm" :class="{ 'btn-primary': config.privacyMode }" @click="togglePrivacyMode">
              {{ config.privacyMode ? '✓ 已开启隐私打码' : '未开启' }}
            </button>
          </div>

          <div class="setting-switch-row">
            <div>
              <strong>🔋 省电模式（降帧运行 · 隐藏毫秒尾数）</strong>
              <div class="hint">勾选后每秒刷新一次而不是 60 帧高刷，显著降低笔记本电量和显卡占用</div>
            </div>
            <button class="btn btn-sm" :class="{ 'btn-primary': config.ecoMode }" @click="toggleEcoMode">
              {{ config.ecoMode ? '✓ 省电模式运行中' : '默认丝滑刷新' }}
            </button>
          </div>

          <div class="setting-switch-row">
            <div>
              <strong>🇨🇳 自动识别 2026 - 2027 年中国法定节假日与调休补班</strong>
              <div class="hint">自动识别元旦、春节、清明、五一、端午、中秋、国庆放假及对应调休补班日</div>
            </div>
            <button class="btn btn-sm" :class="{ 'btn-primary': config.holidayAutoEnabled !== false }" @click="config.holidayAutoEnabled = !(config.holidayAutoEnabled !== false); saveConfig()">
              {{ config.holidayAutoEnabled !== false ? '✓ 已开启自动识别' : '已关闭' }}
            </button>
          </div>

          <div class="setting-switch-row">
            <div>
              <strong>🌙 下班时刻自动弹出温柔收工总结</strong>
              <div class="hint">每天工作时段结束时，弹出今日已赚总额与放松寄语（每天仅温柔触发一次）</div>
            </div>
            <button class="btn btn-sm" :class="{ 'btn-primary': config.offWorkSummaryEnabled !== false }" @click="config.offWorkSummaryEnabled = !(config.offWorkSummaryEnabled !== false); saveConfig()">
              {{ config.offWorkSummaryEnabled !== false ? '✓ 已开启' : '已关闭' }}
            </button>
          </div>

          <div class="setting-switch-row">
            <div>
              <strong>💧 久坐喝水与伸懒腰轻提醒频率</strong>
              <div class="hint">在上班时段按间隔温柔弹出喝水提醒，今日已打卡喝水 {{ hydratedCountToday }} 杯</div>
            </div>
            <select class="input" style="width: 188px;" v-model.number="config.hydrateReminderMin" @change="saveConfig">
              <option :value="45">每 45 分钟</option>
              <option :value="60">每 60 分钟（推荐）</option>
              <option :value="90">每 90 分钟</option>
              <option :value="0">关闭提醒</option>
            </select>
          </div>

          <div class="setting-switch-row">
            <div>
              <strong>➡️ 桌面表盘布局快捷预设</strong>
              <div class="hint">如果桌面上左边习惯放微信、文件夹等常用图标，点右侧一键把两块表盘移到中右侧空白区</div>
            </div>
            <div style="display: flex; gap: 6px; flex-wrap: wrap;">
              <button class="btn btn-primary btn-sm" @click="applyAvoidLeftIconsLayout">一键躲开左侧图标</button>
              <button class="btn btn-sm" @click="resetDialLayout">恢复居中对称</button>
            </div>
          </div>
        </div>
      </section>

      <!-- 本地文件保存、读取与备份恢复 -->
      <section class="glass-card">
        <div class="section-head">
          <div>
            <div class="section-title">📦 本地文件记录、重新读取与备份恢复</div>
            <div class="hint">
              所有设置都会自动记在你电脑本地文件里；如果手动改过文件或刚启动想确认，可一键从本地重读
              <span v-if="lastSavedTimeStr" style="margin-left: 6px;">（最近保存：{{ lastSavedTimeStr }}）</span>
            </div>
          </div>
          <div style="display: flex; gap: 8px; flex-wrap: wrap;">
            <button class="btn btn-primary btn-sm" @click="reloadFromLocalStorage">🔄 从本地文件重新读取</button>
            <button class="btn btn-sm" @click="saveConfig">💾 立即保存到本地</button>
            <button v-if="isWinAppMode" class="btn btn-sm" @click="sendWinAppCommand('openDataFolder', true)">📂 打开本地数据文件夹</button>
            <button class="btn btn-sm" @click="exportBackupJson">⬇️ 另存备份文件</button>
            <input ref="backupFileInput" type="file" accept=".json,application/json" style="display: none;" @change="onImportBackupJson" />
            <button class="btn btn-sm" @click="backupFileInput?.click()">⬆️ 选择任意本地文件读取</button>
          </div>
        </div>
        <div class="local-path-box">
          本机配置文件位置：<strong>{{ localStoragePath || winAppStatus.localDataPath || '浏览器本地存储（可用上方“另存/选择文件”读取本机文件）' }}</strong>
        </div>
        <div v-if="backupTip" class="hint" style="color: var(--accent); font-weight: 700;">{{ backupTip }}</div>
      </section>
    </main>

    <!-- 右下角挣钱激励悬浮卡片 -->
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
import { getCnHolidayInfo } from './utils/cnHolidays.js'
import BrandLogo from './components/BrandLogo.vue'
import WeatherWidget from './components/WeatherWidget.vue'
import SalaryClockDial from './components/SalaryClockDial.vue'
import OffWorkClockDial from './components/OffWorkClockDial.vue'
import MotivationWidget from './components/MotivationWidget.vue'
import CelebrationModal from './components/CelebrationModal.vue'
import FinanceAndPlansPage from './components/FinanceAndPlansPage.vue'
import DraggableResizableBox from './components/DraggableResizableBox.vue'

const BEIJING_OFFSET_MS = 8 * 60 * 60 * 1000
const LOCAL_STORAGE_KEY = 'salary_tracker_pro_v4'
const LEGACY_STORAGE_KEY = 'salary_tracker_pro_v3'
const dayNames = ['周日', '周一', '周二', '周三', '周四', '周五', '周六']
const displayOrder = [1, 2, 3, 4, 5, 6, 0]

const activePage = ref('today')
const pureWallpaperMode = ref(false)
const desktopMode = ref(false)
const desktopNavCollapsed = ref(false)
const isWinAppMode = ref(false)
const winAppStatus = ref({
  windowMode: 'wallpaper_layer',
  isRaised: false,
  showTaskbarWidget: true,
  showDesktopNavBar: true,
  autoStart: false,
  localDataPath: ''
})
const isEmbeddedWallpaperView = computed(() =>
  isWinAppMode.value && winAppStatus.value.windowMode === 'wallpaper_layer' && !winAppStatus.value.isRaised
)
const localStoragePath = ref('')
const lastSavedTimeStr = ref('')
const saveBadgeVisible = ref(false)
const layoutEditMode = ref(false)
const desktopUrlCopied = ref(false)
const salaryBoxRef = ref(null)
const offWorkBoxRef = ref(null)
const navbarRef = ref(null)
const standardMinTopPx = ref(118)
const loaded = ref(false)
const backendAvailable = ref(false)
const config = ref(null)
const skins = ref([])
const skinCategoryFilter = ref('all')
const localWallpapers = ref([])
const localFileInput = ref(null)
const newWallpaperUrl = ref('')
const newWallpaperName = ref('')
const customWpTip = ref('')

const backupFileInput = ref(null)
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
  if (rect && rect.bottom > 0) {
    standardMinTopPx.value = Math.max(96, Math.ceil(rect.bottom) + 12)
  }
}

function bindNavbarResizeObserver() {
  if (navbarResizeObserver) {
    navbarResizeObserver.disconnect()
    navbarResizeObserver = null
  }
  if (typeof ResizeObserver !== 'undefined' && navbarRef.value && !desktopMode.value) {
    navbarResizeObserver = new ResizeObserver(() => {
      measureStandardMinTop()
    })
    navbarResizeObserver.observe(navbarRef.value)
  }
}

function pad2(n) { return String(n).padStart(2, '0') }
function pad3(n) { return String(n).padStart(3, '0') }
function formatFen(val) {
  return (Math.round((Number(val || 0) + Number.EPSILON) * 100) / 100).toFixed(2)
}
function formatDurationMs(ms, withMs = false) {
  const clamped = Math.max(0, Math.floor(ms))
  const h = Math.floor(clamped / 3600000)
  const m = Math.floor((clamped % 3600000) / 60000)
  const s = Math.floor((clamped % 60000) / 1000)
  const rem = clamped % 1000
  return withMs ? `${pad2(h)}:${pad2(m)}:${pad2(s)}.${pad3(rem)}` : `${pad2(h)}:${pad2(m)}:${pad2(s)}`
}

function getBeijingParts(utcMs) {
  const d = new Date(utcMs + BEIJING_OFFSET_MS)
  return {
    year: d.getUTCFullYear(),
    month: d.getUTCMonth() + 1,
    day: d.getUTCDate(),
    weekday: d.getUTCDay(),
    hour: d.getUTCHours(),
    minute: d.getUTCMinutes(),
    second: d.getUTCSeconds(),
    ms: d.getUTCMilliseconds()
  }
}

const bj = computed(() => getBeijingParts(nowUtcMs.value + clockOffsetMs.value))
const nowMsOfDay = computed(() => {
  const b = bj.value
  return (b.hour * 3600 + b.minute * 60 + b.second) * 1000 + b.ms
})

function formatDateKey(y, m, d) { return `${y}-${pad2(m)}-${pad2(d)}` }
function getWeekdayOfDate(y, m, d) { return new Date(Date.UTC(y, m - 1, d)).getUTCDay() }
function getWeekMondayKey(y, m, d) {
  const wd = getWeekdayOfDate(y, m, d)
  const diff = wd === 0 ? -6 : 1 - wd
  const dt = new Date(Date.UTC(y, m - 1, d + diff))
  return formatDateKey(dt.getUTCFullYear(), dt.getUTCMonth() + 1, dt.getUTCDate())
}
function diffWeeksBetweenMondays(keyA, keyB) {
  const [ya, ma, da] = keyA.split('-').map(Number)
  const [yb, mb, db] = keyB.split('-').map(Number)
  return Math.round((Date.UTC(yb, mb - 1, db) - Date.UTC(ya, ma - 1, da)) / (7 * 86400000))
}
function isBigWeekForConfig(cfg, y, m, d) {
  if (!cfg) return false
  if (cfg.bigSmallMode === 'every_sat') return true
  if (cfg.bigSmallMode === 'disabled') return false
  const monday = getWeekMondayKey(y, m, d)
  return Math.abs(diffWeeksBetweenMondays(cfg.bigWeekAnchorMonday, monday)) % 2 === 0
}
function parseTimeToMs(str) {
  if (!str || !str.includes(':')) return null
  const [h, m] = str.split(':').map(Number)
  if (Number.isNaN(h) || Number.isNaN(m)) return null
  return (h * 3600 + m * 60) * 1000
}
function getTotalMs(slots) { return slots.reduce((sum, s) => sum + (s.endMs - s.startMs), 0) }
function getScheduleHours(wd) {
  const raw = (config.value?.schedules?.[wd] || [])
    .map(s => ({ startMs: parseTimeToMs(s.start), endMs: parseTimeToMs(s.end) }))
    .filter(s => s.startMs !== null && s.endMs !== null && s.endMs > s.startMs)
  return getTotalMs(raw) / 3600000
}

function getEffectiveSlotsWithConfig(cfg, y, m, d) {
  if (!cfg) return { isWorkDay: false, slots: [], reason: '加载中', wageMultiplier: 0, isPaidLeave: false }
  const key = formatDateKey(y, m, d)
  const wd = getWeekdayOfDate(y, m, d)
  const override = cfg.dayOverrides?.[key]
  const defaultWorkSlots = [{ start: '09:00', end: '11:50' }, { start: '13:20', end: '18:00' }]

  let rawSlots = (cfg.schedules?.[wd] || []).filter(s => {
    const st = parseTimeToMs(s.start)
    const en = parseTimeToMs(s.end)
    return st !== null && en !== null && en > st
  })

  const holidayInfo = cfg.holidayAutoEnabled !== false ? getCnHolidayInfo(key) : { type: null, name: '' }
  let reason = ''
  let isWorkDay = false
  let wageMultiplier = 1
  let isPaidLeave = false

  if (override === 'off') {
    return { isWorkDay: false, slots: [], reason: '请假扣薪', wageMultiplier: 0, isPaidLeave: false }
  } else if (override === 'paid_leave') {
    isWorkDay = true
    isPaidLeave = true
    wageMultiplier = 1
    reason = '带薪年假'
    if (rawSlots.length === 0) rawSlots = defaultWorkSlots
  } else if (override === 'ot_15') {
    isWorkDay = true
    wageMultiplier = 1.5
    reason = '1.5倍加班'
    if (rawSlots.length === 0) rawSlots = defaultWorkSlots
  } else if (override === 'ot_20') {
    isWorkDay = true
    wageMultiplier = 2.0
    reason = '2倍加班'
    if (rawSlots.length === 0) rawSlots = defaultWorkSlots
  } else if (override === 'work') {
    isWorkDay = true
    wageMultiplier = 1
    reason = '补班/加班'
    if (rawSlots.length === 0) rawSlots = defaultWorkSlots
  } else if (holidayInfo.type === 'holiday') {
    return { isWorkDay: false, slots: [], reason: holidayInfo.name, wageMultiplier: 0, isPaidLeave: false }
  } else if (holidayInfo.type === 'makeup') {
    isWorkDay = true
    wageMultiplier = 1
    reason = holidayInfo.name
    if (rawSlots.length === 0) rawSlots = defaultWorkSlots
  } else if (wd === 6 && !isBigWeekForConfig(cfg, y, m, d)) {
    return { isWorkDay: false, slots: [], reason: '小周休息', wageMultiplier: 0, isPaidLeave: false }
  } else if (rawSlots.length === 0) {
    return { isWorkDay: false, slots: [], reason: '休息日', wageMultiplier: 0, isPaidLeave: false }
  } else {
    isWorkDay = true
    const rawHrs = rawSlots.reduce((sum, s) => sum + (parseTimeToMs(s.end) - parseTimeToMs(s.start)), 0) / 3600000
    reason = wd === 6 ? '大周周六' : (rawHrs > 7.6 ? '加班日' : '正常班')
  }

  const slots = rawSlots
    .map(s => ({ startStr: s.start, endStr: s.end, startMs: parseTimeToMs(s.start), endMs: parseTimeToMs(s.end) }))
    .sort((a, b) => a.startMs - b.startMs)

  return { isWorkDay, slots, reason, wageMultiplier, isPaidLeave }
}

function getEffectiveSlotsForDate(y, m, d) {
  return getEffectiveSlotsWithConfig(config.value, y, m, d)
}

const monthStandardWorkDays = computed(() => {
  if (!config.value) return 22
  const { year, month } = bj.value
  const daysInMonth = new Date(Date.UTC(year, month, 0)).getUTCDate()
  let count = 0
  for (let d = 1; d <= daysInMonth; d++) {
    const wd = getWeekdayOfDate(year, month, d)
    const rawSlots = (config.value.schedules?.[wd] || []).filter(s => {
      const st = parseTimeToMs(s.start)
      const en = parseTimeToMs(s.end)
      return st !== null && en !== null && en > st
    })
    if (wd === 6 && !isBigWeekForConfig(config.value, year, month, d)) continue
    if (rawSlots.length > 0) count++
  }
  return Math.max(1, count)
})

const monthTotalWorkDays = computed(() => {
  if (!config.value) return 22
  const { year, month } = bj.value
  const daysInMonth = new Date(Date.UTC(year, month, 0)).getUTCDate()
  let count = 0
  for (let d = 1; d <= daysInMonth; d++) {
    if (getEffectiveSlotsForDate(year, month, d).isWorkDay) count++
  }
  return Math.max(0, count)
})

const effectiveBaseDailyWage = computed(() => {
  const cfg = config.value
  if (!cfg) return 0
  if (cfg.payMode === 'monthly') {
    const monthly = Number(cfg.monthlySalary || 0)
    if (cfg.monthlyCalcRule === 'legal_2175') return monthly / 21.75
    if (cfg.monthlyCalcRule === 'custom_days') return monthly / Math.max(1, Number(cfg.customMonthDays || 22))
    return monthly / monthStandardWorkDays.value
  }
  return Number(cfg.dailyWage || 0)
})

function getDayBaseTargetWage(totalMs) {
  const cfg = config.value
  if (!cfg || totalMs <= 0) return 0
  const baseDaily = effectiveBaseDailyWage.value
  if (cfg.payMode === 'daily' && cfg.dailyCalcRule === 'hourly_rate') {
    return baseDaily * (totalMs / (7.5 * 3600000))
  }
  return baseDaily
}

function getDateCheckInBonus(dateKey) {
  const rec = config.value?.checkInRecords?.[dateKey]
  return rec && rec.checkedIn ? Number(rec.bonusAmount ?? config.value?.checkInBonus ?? 20) : 0
}

function getDailyMealAllowance() {
  const cfg = config.value
  if (!cfg) return 0
  const amt = Number(cfg.mealAllowanceAmount || 0)
  if (amt <= 0) return 0
  return cfg.mealAllowanceMode === 'monthly' ? amt / monthStandardWorkDays.value : amt
}

function getDailyInternSubsidy() {
  const cfg = config.value
  if (!cfg) return 0
  const amt = Number(cfg.internSubsidyAmount || 0)
  if (amt <= 0) return 0
  return cfg.internSubsidyMode === 'monthly' ? amt / monthStandardWorkDays.value : amt
}

const todayInfo = computed(() => getEffectiveSlotsForDate(bj.value.year, bj.value.month, bj.value.day))

const todayProgress = computed(() => {
  const slots = todayInfo.value.slots
  const nowMs = nowMsOfDay.value
  let elapsedMs = 0
  let inWorkNow = false
  let currentSlotIndex = -1
  let nextEventMs = null
  let nextEventLabel = ''

  for (let i = 0; i < slots.length; i++) {
    const s = slots[i]
    if (nowMs >= s.endMs) {
      elapsedMs += s.endMs - s.startMs
    } else if (nowMs >= s.startMs && nowMs < s.endMs) {
      elapsedMs += nowMs - s.startMs
      inWorkNow = true
      currentSlotIndex = i
      nextEventMs = s.endMs - nowMs
      nextEventLabel = i === slots.length - 1 ? '距离今日下班还有' : '距离本段休息还有'
      break
    } else {
      if (nextEventMs === null) {
        nextEventMs = s.startMs - nowMs
        nextEventLabel = i === 0 ? '距离今日上班还有' : '休息中 · 距离下段上班还有'
      }
      break
    }
  }

  const totalMs = getTotalMs(slots)
  let statusText = '今日休息'
  if (totalMs > 0) {
    if (inWorkNow) statusText = '正在挣钱中'
    else if (nowMs < slots[0].startMs) statusText = '尚未上班'
    else if (nowMs >= slots[slots.length - 1].endMs) statusText = '今日已下班'
    else statusText = '午休 / 间休中'
  }
  return { elapsedMs, totalMs, inWorkNow, currentSlotIndex, nextEventMs, nextEventLabel, statusText }
})

const stopwatchHeadline = computed(() => {
  if (!todayInfo.value.isWorkDay) return '今天不用上班，好好休息'
  if (todayProgress.value.nextEventMs !== null) return todayProgress.value.nextEventLabel
  return '今日工作已全部结束'
})
const stopwatchDigits = computed(() => {
  if (!todayInfo.value.isWorkDay || todayProgress.value.nextEventMs === null) return '00:00:00'
  return formatDurationMs(todayProgress.value.nextEventMs, false)
})

const segmentCountdowns = computed(() => {
  const slots = todayInfo.value.slots
  const nowMs = nowMsOfDay.value
  return slots.map((s, idx) => {
    const durHrs = ((s.endMs - s.startMs) / 3600000).toFixed(1)
    let label = `第 ${idx + 1} 时段`
    if (s.startMs < 12 * 3600000) label = '上午班'
    else if (s.startMs < 18 * 3600000 + 60000) label = '下午班'
    else label = '晚上加班'

    let state = 'pending'
    let countdownText = `待开始（${durHrs}h）`
    if (nowMs >= s.endMs) {
      state = 'done'
      countdownText = '已完成 ✓'
    } else if (nowMs >= s.startMs) {
      state = 'active'
      countdownText = `剩余 ${formatDurationMs(s.endMs - nowMs, false)}`
    } else {
      countdownText = `${formatDurationMs(s.startMs - nowMs, false)} 后开始`
    }

    return { label, startStr: s.startStr, endStr: s.endStr, durationLabel: `${durHrs}小时`, state, countdownText }
  })
})

const todayBonus = computed(() => getDateCheckInBonus(formatDateKey(bj.value.year, bj.value.month, bj.value.day)))
const todayBaseTargetWage = computed(() => {
  if (!todayInfo.value.isWorkDay) return 0
  return getDayBaseTargetWage(todayProgress.value.totalMs) * Number(todayInfo.value.wageMultiplier ?? 1)
})
const todayMealAllowance = computed(() => (todayInfo.value.isWorkDay ? getDailyMealAllowance() : 0))
const todayInternSubsidy = computed(() => (todayInfo.value.isWorkDay ? getDailyInternSubsidy() : 0))
const todayTargetTotal = computed(() => {
  if (!todayInfo.value.isWorkDay) return 0
  return todayBaseTargetWage.value + todayBonus.value + todayMealAllowance.value + todayInternSubsidy.value
})
const todayRatio = computed(() => {
  if (!todayInfo.value.isWorkDay) return 0
  if (todayInfo.value.isPaidLeave) return 1
  return todayProgress.value.totalMs > 0 ? todayProgress.value.elapsedMs / todayProgress.value.totalMs : 0
})
const todayEarnedTotal = computed(() => {
  if (!todayInfo.value.isWorkDay) return 0
  return (todayBaseTargetWage.value + todayMealAllowance.value + todayInternSubsidy.value) * todayRatio.value + todayBonus.value
})
const perSecondRate = computed(() => {
  if (todayProgress.value.totalMs <= 0) return 0
  return (todayBaseTargetWage.value + todayMealAllowance.value + todayInternSubsidy.value) / (todayProgress.value.totalMs / 1000)
})

const paidBreakElapsedMs = computed(() => (paidBreakActive.value ? Math.max(0, nowUtcMs.value - paidBreakStartMs.value) : 0))
const paidBreakEarned = computed(() => (paidBreakElapsedMs.value / 1000) * perSecondRate.value)

const monthSummary = computed(() => {
  const b = bj.value
  const daysInMonth = new Date(Date.UTC(b.year, b.month, 0)).getUTCDate()
  let completedBase = 0
  let completedMeal = 0
  let completedIntern = 0
  let completedBonus = 0
  let completedDays = 0
  let completedMs = 0
  let projectedTotal = 0
  let todayOrdinal = 0

  const dailyMeal = getDailyMealAllowance()
  const dailyIntern = getDailyInternSubsidy()

  for (let d = 1; d <= daysInMonth; d++) {
    const key = formatDateKey(b.year, b.month, d)
    const info = getEffectiveSlotsForDate(b.year, b.month, d)
    const dMs = getTotalMs(info.slots)
    const dBonus = info.isWorkDay ? getDateCheckInBonus(key) : 0
    const dBase = info.isWorkDay ? getDayBaseTargetWage(dMs) * Number(info.wageMultiplier ?? 1) : 0

    if (info.isWorkDay) projectedTotal += dBase + dBonus + dailyMeal + dailyIntern
    if (d < b.day && info.isWorkDay) {
      completedDays++
      completedBase += dBase
      completedBonus += dBonus
      completedMeal += dailyMeal
      completedIntern += dailyIntern
      completedMs += dMs
    } else if (d === b.day) {
      todayOrdinal = info.isWorkDay ? completedDays + 1 : completedDays
    }
  }

  const ratio = todayRatio.value
  const baseEarnedNow = completedBase + todayBaseTargetWage.value * ratio
  const mealEarnedNow = completedMeal + todayMealAllowance.value * ratio
  const internEarnedNow = completedIntern + todayInternSubsidy.value * ratio
  const earnedCheckInBonus = completedBonus + (todayInfo.value.isWorkDay ? todayBonus.value : 0)
  const adj = Number(config.value?.monthAdjustment || 0)

  return {
    completedDays,
    workedDaysDisplay: todayInfo.value.isWorkDay ? `${completedDays + 1} / ${monthTotalWorkDays.value}` : `${completedDays} / ${monthTotalWorkDays.value}`,
    earnedNow: baseEarnedNow + mealEarnedNow + internEarnedNow + earnedCheckInBonus + adj,
    projectedTotal: projectedTotal + adj,
    baseEarnedNow,
    mealEarnedNow,
    internEarnedNow,
    earnedCheckInBonus,
    workedHoursNow: (completedMs + todayProgress.value.elapsedMs) / 3600000,
    todayOrdinal
  }
})

const thisWeekType = computed(() => isBigWeekForConfig(config.value, bj.value.year, bj.value.month, bj.value.day) ? 'big' : 'small')
const calendarLeadingBlanks = computed(() => {
  const wd = getWeekdayOfDate(bj.value.year, bj.value.month, 1)
  return wd === 0 ? 6 : wd - 1
})
const calendarDays = computed(() => {
  const { year, month, day } = bj.value
  const daysInMonth = new Date(Date.UTC(year, month, 0)).getUTCDate()
  const dailyMeal = getDailyMealAllowance()
  const dailyIntern = getDailyInternSubsidy()
  const list = []
  for (let d = 1; d <= daysInMonth; d++) {
    const dateKey = formatDateKey(year, month, d)
    const info = getEffectiveSlotsForDate(year, month, d)
    const totalMs = getTotalMs(info.slots)
    const bonus = info.isWorkDay ? getDateCheckInBonus(dateKey) : 0
    const baseWage = info.isWorkDay ? getDayBaseTargetWage(totalMs) * Number(info.wageMultiplier ?? 1) : 0
    const dayTotal = info.isWorkDay ? baseWage + bonus + dailyMeal + dailyIntern : 0
    const ov = config.value?.dayOverrides?.[dateKey] || ''
    list.push({
      day: d,
      dateKey,
      isWorkDay: info.isWorkDay,
      hours: totalMs / 3600000,
      reason: info.reason,
      dayTotal,
      checkedIn: bonus > 0,
      hasOverride: Boolean(ov),
      overrideKey: ov,
      isToday: d === day,
      isFuture: d > day
    })
  }
  return list
})

// 皮肤分组与自定义壁纸合并
const beautySkins = computed(() => skins.value.filter(s => s.group === 'beauty'))
const featuredSkins = computed(() => skins.value.filter(s => s.group === 'featured'))
const hotAnimeSkins = computed(() => skins.value.filter(s => s.group === 'anime_hot'))
const marvelSkins = computed(() => skins.value.filter(s => s.group === 'marvel'))
const classicCuteSkins = computed(() => skins.value.filter(s => s.group === 'global' || s.group === 'cute'))
const customWallpapersMerged = computed(() => {
  const locals = localWallpapers.value.map(x => ({ id: x.id, name: x.name, src: x.dataUrl, isLocal: true }))
  const urls = (config.value?.customWallpaperUrls || []).map((x, idx) => ({ id: x.id, name: x.name || '网络壁纸', src: x.url, isLocal: false, urlIndex: idx }))
  return [...locals, ...urls]
})

const currentStyle = computed(() => UI_STYLES.find(s => s.id === config.value?.skinConfig?.styleId) || UI_STYLES[0])
const favoriteWallpapersList = computed(() => {
  const arr = config.value?.skinConfig?.favoriteWallpapers
  return Array.isArray(arr) ? arr : []
})
const currentSkin = computed(() => {
  if (config.value?.skinConfig?.skinId === 'custom_user') {
    return { id: 'custom_user', name: '我的自定义壁纸', wallpapers: customWallpapersMerged.value.map(x => x.src) }
  }
  if (config.value?.skinConfig?.skinId === 'favorite_user' && favoriteWallpapersList.value.length) {
    return { id: 'favorite_user', name: '我的收藏精选', wallpapers: favoriteWallpapersList.value }
  }
  return skins.value.find(s => s.id === config.value?.skinConfig?.skinId) || skins.value[0]
})
const currentWallpapers = computed(() => currentSkin.value?.wallpapers || [])

const themeCssVars = computed(() => {
  const st = currentStyle.value
  const baseAlpha = config.value?.skinConfig?.cardOpacity ?? 0.44
  return {
    '--accent': st.accent,
    '--secondary': st.secondary,
    '--card-rgb': st.cardBg,
    '--card-alpha': st.isLight ? Math.max(0.76, baseAlpha) : baseAlpha,
    '--text': st.text,
    '--muted': st.muted,
    '--border': st.border,
    '--glow': st.glow,
    '--radius': st.radius,
    '--soft-bg': st.isLight ? 'rgba(15, 23, 42, 0.08)' : 'rgba(255, 255, 255, 0.12)',
    '--input-bg': st.isLight ? 'rgba(255, 255, 255, 0.92)' : 'rgba(15, 23, 42, 0.50)',
    '--text-shadow': st.isLight ? 'none' : '0 1px 8px rgba(0, 0, 0, 0.45)'
  }
})

function applyWallpaperUrl(url) {
  if (!url) return
  if (activeLayer.value === 'A') {
    layerBUrl.value = url
    activeLayer.value = 'B'
  } else {
    layerAUrl.value = url
    activeLayer.value = 'A'
  }
}

function isFavoriteWallpaper(wp) {
  return favoriteWallpapersList.value.includes(wp)
}

function toggleFavoriteWallpaper(wp) {
  if (!wp || !config.value?.skinConfig) return
  const list = [...favoriteWallpapersList.value]
  const idx = list.indexOf(wp)
  if (idx >= 0) {
    list.splice(idx, 1)
  } else {
    list.unshift(wp)
  }
  config.value.skinConfig.favoriteWallpapers = list
  // 若正在收藏专场且移出了最后一张，回退到首个可用主题避免空白
  if (config.value.skinConfig.skinId === 'favorite_user' && list.length === 0) {
    const firstSkin = skins.value[0]
    if (firstSkin) {
      config.value.skinConfig.skinId = firstSkin.id
      config.value.skinConfig.selectedWallpaperIndex = 0
      currentWallpaperIndex.value = 0
      if (firstSkin.wallpapers?.length) applyWallpaperUrl(firstSkin.wallpapers[0])
    }
  } else if (config.value.skinConfig.skinId === 'favorite_user') {
    currentWallpaperIndex.value = Math.max(0, Math.min(currentWallpaperIndex.value, list.length - 1))
    config.value.skinConfig.selectedWallpaperIndex = currentWallpaperIndex.value
    if (list.length) applyWallpaperUrl(list[currentWallpaperIndex.value])
  }
  saveConfig()
}

function pickFavoriteWallpaper(idx) {
  const list = favoriteWallpapersList.value
  if (!list[idx] || !config.value?.skinConfig) return
  config.value.skinConfig.skinId = 'favorite_user'
  config.value.skinConfig.selectedWallpaperIndex = idx
  currentWallpaperIndex.value = idx
  applyWallpaperUrl(list[idx])
  restartCarousel()
  saveConfig()
}

function nextWallpaper(manual = true) {
  const list = currentWallpapers.value
  if (!list.length) return
  currentWallpaperIndex.value = (currentWallpaperIndex.value + 1) % list.length
  if (config.value?.skinConfig) {
    config.value.skinConfig.selectedWallpaperIndex = currentWallpaperIndex.value
  }
  applyWallpaperUrl(list[currentWallpaperIndex.value])
  if (manual !== false) saveConfig()
}

function prevWallpaper(manual = true) {
  const list = currentWallpapers.value
  if (!list.length) return
  currentWallpaperIndex.value = (currentWallpaperIndex.value - 1 + list.length) % list.length
  if (config.value?.skinConfig) {
    config.value.skinConfig.selectedWallpaperIndex = currentWallpaperIndex.value
  }
  applyWallpaperUrl(list[currentWallpaperIndex.value])
  if (manual !== false) saveConfig()
}

function toggleCarousel() {
  if (!config.value?.skinConfig) return
  config.value.skinConfig.carouselEnabled = !config.value.skinConfig.carouselEnabled
  restartCarousel()
  saveConfig()
  pushWinAppTelemetry()
}

function pickWallpaper(idx) {
  const list = currentWallpapers.value
  if (!list[idx]) return
  currentWallpaperIndex.value = idx
  if (config.value?.skinConfig) {
    config.value.skinConfig.selectedWallpaperIndex = idx
    config.value.skinConfig.carouselEnabled = false
  }
  applyWallpaperUrl(list[idx])
  saveConfig()
  pushWinAppTelemetry()
}

function restartCarousel() {
  if (carouselTimer) {
    clearInterval(carouselTimer)
    carouselTimer = null
  }
  const list = currentWallpapers.value
  if (isPowerSaveActive.value || !list.length || !config.value?.skinConfig?.carouselEnabled || list.length <= 1) return
  const sec = Math.max(5, Number(config.value.skinConfig.carouselIntervalSec || 60))
  carouselTimer = setInterval(() => nextWallpaper(false), sec * 1000)
}

function selectSkin(skinId) {
  if (skinId === 'favorite_user' && !favoriteWallpapersList.value.length) return
  config.value.skinConfig.skinId = skinId
  config.value.skinConfig.selectedWallpaperIndex = 0
  currentWallpaperIndex.value = 0
  if (currentWallpapers.value.length) applyWallpaperUrl(currentWallpapers.value[0])
  restartCarousel()
  saveConfig()
}

function selectStyle(styleId) {
  config.value.skinConfig.styleId = styleId
  saveConfig()
}

async function onUploadLocalWallpapers(e) {
  const files = Array.from(e.target.files || [])
  if (!files.length) return
  customWpTip.value = '正在压缩并导入壁纸...'
  for (const f of files) {
    try {
      await saveLocalWallpaperFile(f)
    } catch {
      customWpTip.value = '部分文件格式不支持，已跳过'
    }
  }
  localWallpapers.value = await listLocalWallpapers()
  config.value.skinConfig.skinId = 'custom_user'
  currentWallpaperIndex.value = 0
  if (currentWallpapers.value.length) applyWallpaperUrl(currentWallpapers.value[0])
  restartCarousel()
  saveConfig()
  customWpTip.value = '本地壁纸已成功接入并设为当前背景！'
  e.target.value = ''
}

function addCustomUrlWallpaper() {
  const u = newWallpaperUrl.value.trim()
  if (!u || (!u.startsWith('http://') && !u.startsWith('https://') && !u.startsWith('data:image/'))) {
    customWpTip.value = '请输入有效的图片链接（以 http:// 或 https:// 开头）'
    return
  }
  customWpTip.value = '正在校验图片链接...'
  const img = new Image()
  img.onload = () => {
    if (!config.value.customWallpaperUrls) config.value.customWallpaperUrls = []
    config.value.customWallpaperUrls.unshift({
      id: 'url_' + Date.now(),
      name: newWallpaperName.value.trim() || '网络美图',
      url: u
    })
    newWallpaperUrl.value = ''
    newWallpaperName.value = ''
    config.value.skinConfig.skinId = 'custom_user'
    currentWallpaperIndex.value = localWallpapers.value.length
    applyWallpaperUrl(u)
    restartCarousel()
    saveConfig()
    customWpTip.value = '网络壁纸链接接入成功，已为你设为当前背景！'
  }
  img.onerror = () => {
    customWpTip.value = '该图片链接无法在浏览器加载（可能存在防盗链或地址不是图片文件），请换一个链接或使用本地上传。'
  }
  img.src = u
}

function useCustomWallpaper(idx) {
  config.value.skinConfig.skinId = 'custom_user'
  currentWallpaperIndex.value = idx
  applyWallpaperUrl(customWallpapersMerged.value[idx]?.src)
  restartCarousel()
  saveConfig()
}

async function removeCustomWallpaper(item) {
  if (item.isLocal) {
    await deleteLocalWallpaper(item.id)
    localWallpapers.value = await listLocalWallpapers()
  } else {
    config.value.customWallpaperUrls.splice(item.urlIndex, 1)
    saveConfig()
  }
  if (config.value.skinConfig.skinId === 'custom_user') {
    if (customWallpapersMerged.value.length === 0) selectSkin('maltese')
    else {
      currentWallpaperIndex.value = 0
      applyWallpaperUrl(customWallpapersMerged.value[0].src)
    }
  }
}

// 激励弹窗与轻提醒控制
function triggerCelebration(payload) {
  celebration.value = { visible: true, ...payload }
}

function openGoalCelebration(goal) {
  triggerCelebration({
    icon: goal.icon || '🎉',
    badgeText: '开心消费目标已达成',
    title: `赚到 ¥${goal.amount}，${goal.text}`,
    subtitle: '打工人专属正向多巴胺补给站',
    quote: '工作再累，也要把赚到的每一块钱变成让自己开心的小确幸呀！现在深呼吸，给自己点个赞 ✨'
  })
}

function onMilestoneUnlocked(goal) {
  milestoneToast.value = goal
  if (toastTimer) clearTimeout(toastTimer)
  toastTimer = setTimeout(() => { milestoneToast.value = null }, 8000)
}

function toggleSound() {
  config.value.soundEnabled = !config.value.soundEnabled
  saveConfig()
}

function switchPage(page) {
  activePage.value = page
  if (page !== 'today') layoutEditMode.value = false
  if (desktopMode.value) window.scrollTo({ top: 0, behavior: 'smooth' })
}

function toggleLayoutEdit() {
  const next = !layoutEditMode.value
  layoutEditMode.value = next
  if (!next) saveConfig()
}

function onToggleMotivationCollapsed(val) {
  if (!config.value) return
  config.value.motivationCollapsed = Boolean(val)
  saveConfig()
}

function ensureFreeLayout() {
  if (!config.value.dialLayout) {
    config.value.dialLayout = {
      customPositioned: false,
      salaryDial: { leftPct: 4, topPct: 14, scale: 1 },
      offWorkDial: { leftPct: 66, topPct: 14, scale: 1 }
    }
  }
  if (!config.value.dialLayout.customPositioned) {
    const sRect = salaryBoxRef.value?.measureCurrentPct()
    const oRect = offWorkBoxRef.value?.measureCurrentPct()
    if (sRect) config.value.dialLayout.salaryDial = sRect
    if (oRect) config.value.dialLayout.offWorkDial = oRect
    config.value.dialLayout.customPositioned = true
  }
}

function resetDialLayout() {
  config.value.dialLayout = {
    customPositioned: false,
    salaryDial: { leftPct: 4, topPct: 14, scale: 1 },
    offWorkDial: { leftPct: 66, topPct: 14, scale: 1 }
  }
  saveConfig()
}

function applyAvoidLeftIconsLayout() {
  config.value.dialLayout = {
    customPositioned: true,
    salaryDial: { leftPct: 35, topPct: 14, scale: 0.90 },
    offWorkDial: { leftPct: 67, topPct: 14, scale: 0.90 }
  }
  layoutEditMode.value = false
  saveConfig()
}

function togglePrivacyMode() {
  if (!config.value) return
  config.value.privacyMode = !config.value.privacyMode
  saveConfig()
  pushWinAppTelemetry()
}

function toggleEcoMode() {
  if (!config.value) return
  config.value.ecoMode = !config.value.ecoMode
  saveConfig()
  pushWinAppTelemetry()
}

function togglePaidBreak() {
  if (!paidBreakActive.value) {
    const presets = [
      { icon: '☕', label: '接茶伸懒腰中' },
      { icon: '🚶', label: '去趟洗手间散步中' },
      { icon: '🫧', label: '深呼吸放空休息中' }
    ]
    paidBreakPreset.value = presets[Math.floor(Math.random() * presets.length)]
    paidBreakStartMs.value = Date.now()
    paidBreakActive.value = true
  } else {
    finishPaidBreak()
  }
}

function finishPaidBreak() {
  if (!paidBreakActive.value) return
  const secs = Math.max(1, Math.round(paidBreakElapsedMs.value / 1000))
  const earned = formatFen(paidBreakEarned.value)
  paidBreakActive.value = false
  triggerCelebration({
    icon: paidBreakPreset.value.icon || '☕',
    badgeText: '带薪喘口气小确幸',
    title: config.value?.privacyMode
      ? `刚刚带薪放松了 ${secs} 秒！`
      : `刚刚带薪放松 ${secs} 秒，白赚 ¥${earned}！`,
    subtitle: '适当离开工位喝水远眺，精力瞬间回满',
    quote: '工作永远做不完，但好心情和健康的身体最值钱，继续稳步前进吧 ✨'
  })
}

function confirmHydrated() {
  hydratedCountToday.value += 1
  hydrateToast.value = false
}

function triggerOffWorkSummaryCelebration() {
  if (!config.value) return
  const earnedStr = config.value.privacyMode ? '***.**' : formatFen(todayEarnedTotal.value)
  const hrsStr = (todayProgress.value.elapsedMs / 3600000).toFixed(2)
  triggerCelebration({
    icon: '🌙',
    badgeText: '今日顺利收工结算',
    title: config.value.privacyMode
      ? `今日 ${hrsStr} 小时班稳稳下班啦！`
      : `辛苦啦！今日入账 ¥${earnedStr}！`,
    subtitle: `全天累计奋斗 ${hrsStr} 小时，快去享受属于自己的自由夜生活吧`,
    quote: '今天也把自己照顾得很好，合上电脑，把加班和烦恼都留在昨天吧 🌇'
  })
}

function exportBackupJson() {
  try {
    const payload = {
      app: 'salary-tracker-pro',
      exportedAt: new Date().toISOString(),
      config: config.value
    }
    const blob = new Blob([JSON.stringify(payload, null, 2)], { type: 'application/json' })
    const url = URL.createObjectURL(blob)
    const a = document.createElement('a')
    a.href = url
    a.download = `实时工资看板备份_${todayDateKey.value || 'backup'}.json`
    a.click()
    URL.revokeObjectURL(url)
    backupTip.value = '✓ 已导出完整备份文件到默认下载目录'
  } catch {
    backupTip.value = '导出失败，请重试'
  }
}

function onImportBackupJson(e) {
  const file = e.target.files?.[0]
  if (!file) return
  const reader = new FileReader()
  reader.onload = async () => {
    try {
      const parsed = JSON.parse(String(reader.result || '{}'))
      const rawCfg = parsed?.config || parsed
      if (!rawCfg || typeof rawCfg !== 'object' || (!rawCfg.schedules && !rawCfg.dailyWage && !rawCfg.monthlySalary)) {
        backupTip.value = '⚠️ 文件格式无效，请选择本工具导出的备份文件'
        return
      }
      config.value = mergeWithDefaults(rawCfg)
      await saveConfig()
      checkedInToday.value = Boolean(config.value.checkInRecords?.[todayDateKey.value]?.checkedIn)
      if (currentWallpapers.value.length) applyWallpaperUrl(currentWallpapers.value[0])
      backupTip.value = '✓ 备份恢复成功！工资设置、日历与攒钱账本已全部同步。'
    } catch {
      backupTip.value = '⚠️ 解析备份文件失败，请确认文件未损坏'
    } finally {
      e.target.value = ''
    }
  }
  reader.readAsText(file)
}

function enterDesktopMode() {
  activePage.value = 'today'
  desktopMode.value = true
  window.scrollTo({ top: 0, behavior: 'smooth' })
}

function exitDesktopMode() {
  desktopMode.value = false
}

function sendWinAppCommand(action, value) {
  const bridge = window.chrome?.webview
  if (!bridge || typeof bridge.postMessage !== 'function') return
  try {
    if (action === 'setWindowMode') {
      winAppStatus.value.windowMode = String(value)
      winAppStatus.value.isRaised = false
    }
    if (action === 'returnToWallpaper') {
      winAppStatus.value.windowMode = 'wallpaper_layer'
      winAppStatus.value.isRaised = false
    }
    if (action === 'toggleTaskbarWidget') winAppStatus.value.showTaskbarWidget = Boolean(value)
    if (action === 'toggleAutoStart') winAppStatus.value.autoStart = Boolean(value)
    bridge.postMessage(JSON.stringify({ type: 'cmd', action, value }))
  } catch {}
}

function pushWinAppTelemetry() {
  const bridge = window.chrome?.webview
  if (!bridge || typeof bridge.postMessage !== 'function' || !loaded.value) return
  try {
    bridge.postMessage(JSON.stringify({
      type: 'telemetry',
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
    }))
  } catch {}
}

async function copyDesktopUrl() {
  const url = `${window.location.origin}${window.location.pathname}?mode=desktop`
  try {
    await navigator.clipboard.writeText(url)
    desktopUrlCopied.value = true
    setTimeout(() => { desktopUrlCopied.value = false }, 3000)
  } catch {
    window.prompt('请手动复制以下桌面纯净模式网址：', url)
  }
}

function fillPastMonthCheckIns(cfg) {
  const b = getBeijingParts(Date.now())
  const bonus = Number(cfg.checkInBonus || 20)
  for (let d = 1; d < b.day; d++) {
    const info = getEffectiveSlotsWithConfig(cfg, b.year, b.month, d)
    if (info.isWorkDay) {
      const key = formatDateKey(b.year, b.month, d)
      if (!cfg.checkInRecords[key]) {
        cfg.checkInRecords[key] = { checkedIn: true, bonusAmount: bonus, checkInTime: `${key} 09:00:00` }
      }
    }
  }
}

function createDefaultConfig() {
  const b = getBeijingParts(Date.now())
  const cfg = {
    payMode: 'daily',
    dailyWage: 170,
    dailyCalcRule: 'daily_fixed',
    monthlySalary: 5500,
    monthlyCalcRule: 'actual_workdays',
    customMonthDays: 22,
    bigSmallMode: 'enabled',
    bigWeekAnchorMonday: getWeekMondayKey(b.year, b.month, b.day),
    monthAdjustment: 0,
    mealAllowanceMode: 'daily',
    mealAllowanceAmount: 0,
    internSubsidyMode: 'monthly',
    internSubsidyAmount: 0,
    checkInBonus: 20,
    weatherCity: '北京',
    weatherLat: 39.9042,
    weatherLon: 116.4074,
    customDailyIncentives: [],
    customMonthlyIncentives: [],
    soundEnabled: true,
    privacyMode: false,
    ecoMode: false,
    motivationCollapsed: false,
    holidayAutoEnabled: true,
    offWorkSummaryEnabled: true,
    hydrateReminderMin: 60,
    paydayDay: 15,
    extraTransactions: [],
    budgetConfig: {
      useLiveIncome: true,
      manualMonthlyIncome: 7000,
      targetMonthlySaving: 2500,
      expenses: [
        { id: 'exp_rent', name: '房租住宿', icon: '🏠', amount: 2000, color: '#38bdf8' },
        { id: 'exp_traffic', name: '交通出行', icon: '🚇', amount: 500, color: '#a78bfa' },
        { id: 'exp_life', name: '日常餐饮生活费', icon: '🍜', amount: 2000, color: '#fb923c' },
        { id: 'exp_other', name: '休闲购物备用', icon: '🛍️', amount: 0, color: '#f472b6' }
      ]
    },
    monthlyLedgers: [],
    savingsPlans: [
      { id: 'plan_eu', name: '攒够 1w 去欧洲旅游', icon: '✈️', targetAmount: 10000, savedAmount: 2500, celebrated: false },
      { id: 'plan_eye', name: '做近视激光手术摘掉眼镜', icon: '👓', targetAmount: 15000, savedAmount: 1500, celebrated: false },
      { id: 'plan_trip', name: '国内治愈海边短途旅游', icon: '🚄', targetAmount: 2000, savedAmount: 800, celebrated: false }
    ],
    customWallpaperUrls: [],
    dialLayout: {
      customPositioned: false,
      salaryDial: { leftPct: 4, topPct: 14, scale: 1 },
      offWorkDial: { leftPct: 66, topPct: 14, scale: 1 }
    },
    schedules: {
      1: [{ start: '09:00', end: '11:50' }, { start: '13:20', end: '18:00' }, { start: '19:00', end: '20:30' }],
      2: [{ start: '09:00', end: '11:50' }, { start: '13:20', end: '18:00' }],
      3: [{ start: '09:00', end: '11:50' }, { start: '13:20', end: '18:00' }, { start: '19:00', end: '20:30' }],
      4: [{ start: '09:00', end: '11:50' }, { start: '13:20', end: '18:00' }, { start: '19:00', end: '20:30' }],
      5: [{ start: '09:00', end: '11:50' }, { start: '13:20', end: '18:00' }],
      6: [{ start: '09:30', end: '11:50' }, { start: '13:20', end: '18:00' }],
      0: []
    },
    dayOverrides: {},
    checkInRecords: {},
    skinConfig: {
      skinId: 'maltese',
      styleId: 'tech',
      carouselEnabled: true,
      carouselIntervalSec: 60,
      cardOpacity: 0.44,
      bgOverlayOpacity: 0,
      selectedWallpaperIndex: 0,
      favoriteWallpapers: []
    }
  }
  fillPastMonthCheckIns(cfg)
  return cfg
}

function mergeWithDefaults(parsed) {
  const def = createDefaultConfig()
  return {
    ...def,
    ...parsed,
    schedules: { ...def.schedules, ...(parsed.schedules || {}) },
    dayOverrides: parsed.dayOverrides || {},
    checkInRecords: parsed.checkInRecords || {},
    skinConfig: {
      ...def.skinConfig,
      ...(parsed.skinConfig || {}),
      carouselIntervalSec: Number(parsed.skinConfig?.carouselIntervalSec || 0) <= 10 ? 60 : Number(parsed.skinConfig.carouselIntervalSec),
      favoriteWallpapers: Array.isArray(parsed.skinConfig?.favoriteWallpapers) ? parsed.skinConfig.favoriteWallpapers : []
    },
    motivationCollapsed: Boolean(parsed.motivationCollapsed),
    budgetConfig: {
      ...def.budgetConfig,
      ...(parsed.budgetConfig || {}),
      expenses: parsed.budgetConfig?.expenses || def.budgetConfig.expenses
    },
    monthlyLedgers: parsed.monthlyLedgers || def.monthlyLedgers,
    savingsPlans: parsed.savingsPlans || def.savingsPlans,
    extraTransactions: parsed.extraTransactions || [],
    customWallpaperUrls: parsed.customWallpaperUrls || [],
    dialLayout: {
      customPositioned: Boolean(parsed.dialLayout?.customPositioned),
      salaryDial: { ...def.dialLayout.salaryDial, ...(parsed.dialLayout?.salaryDial || {}) },
      offWorkDial: { ...def.dialLayout.offWorkDial, ...(parsed.dialLayout?.offWorkDial || {}) }
    }
  }
}

function loadLocalConfig() {
  try {
    const raw = localStorage.getItem(LOCAL_STORAGE_KEY) || localStorage.getItem(LEGACY_STORAGE_KEY)
    if (!raw) return createDefaultConfig()
    const merged = mergeWithDefaults(JSON.parse(raw))
    fillPastMonthCheckIns(merged)
    return merged
  } catch {
    return createDefaultConfig()
  }
}

function saveLocalConfig() {
  try { localStorage.setItem(LOCAL_STORAGE_KEY, JSON.stringify(config.value)) } catch {}
}

async function fetchInitData() {
  localWallpapers.value = await listLocalWallpapers()
  const isStaticHost = window.location.hostname.endsWith('github.io') || window.location.protocol === 'file:'
  try {
    if (isStaticHost) throw new Error('static')
    const [stateRes, skinsRes] = await Promise.all([fetch('./api/state'), fetch('./api/skins')])
    if (stateRes.ok && skinsRes.ok && stateRes.headers.get('content-type')?.includes('application/json')) {
      const stateData = await stateRes.json()
      skins.value = (await skinsRes.json()).map(s => ({
        ...s,
        wallpapers: (s.wallpapers || []).map(w => (w.startsWith('/') ? w.slice(1) : w))
      }))
      config.value = mergeWithDefaults(stateData.config || {})
      todayDateKey.value = stateData.todayDateKey
      todayIsWorkDay.value = stateData.todayIsWorkDay
      checkedInToday.value = stateData.checkedInToday
      clockOffsetMs.value = stateData.serverBeijingEpochMs - Date.now()
      localStoragePath.value = stateData.storagePath || ''
      lastSavedTimeStr.value = stateData.lastSavedAt || ''
      backendAvailable.value = true
    } else {
      throw new Error('fallback')
    }
  } catch {
    backendAvailable.value = false
    const skinsRes = await fetch('./skins.json?t=' + Date.now())
    skins.value = await skinsRes.json()
    config.value = loadLocalConfig()
    const b = getBeijingParts(Date.now())
    const key = formatDateKey(b.year, b.month, b.day)
    todayDateKey.value = key
    todayIsWorkDay.value = getEffectiveSlotsForDate(b.year, b.month, b.day).isWorkDay
    checkedInToday.value = Boolean(config.value.checkInRecords?.[key]?.checkedIn)
    clockOffsetMs.value = 0
  }

  loaded.value = true
  if (currentWallpapers.value.length) {
    const savedIdx = Number(config.value?.skinConfig?.selectedWallpaperIndex || 0)
    const safeIdx = Math.max(0, Math.min(savedIdx, currentWallpapers.value.length - 1))
    currentWallpaperIndex.value = safeIdx
    layerAUrl.value = currentWallpapers.value[safeIdx]
    activeLayer.value = 'A'
  }
  restartCarousel()
  if (todayIsWorkDay.value && !checkedInToday.value) {
    showCheckInModal.value = true
  }
}

function showSavedFeedback(timeStr) {
  const b = getBeijingParts(Date.now())
  lastSavedTimeStr.value = timeStr || `${b.year}-${pad2(b.month)}-${pad2(b.day)} ${pad2(b.hour)}:${pad2(b.minute)}:${pad2(b.second)}`
  saveBadgeVisible.value = true
  if (saveBadgeTimer) clearTimeout(saveBadgeTimer)
  saveBadgeTimer = setTimeout(() => { saveBadgeVisible.value = false }, 2600)
}

function scheduleAutoSave() {
  if (autoSaveTimer) clearTimeout(autoSaveTimer)
  autoSaveTimer = setTimeout(() => {
    saveConfig()
  }, 450)
}

async function saveConfig() {
  if (autoSaveTimer) {
    clearTimeout(autoSaveTimer)
    autoSaveTimer = null
  }
  if (backendAvailable.value) {
    const res = await fetch('./api/config', {
      method: 'PUT',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(config.value)
    })
    config.value = mergeWithDefaults(await res.json())
  } else {
    saveLocalConfig()
    const b = getBeijingParts(Date.now())
    todayIsWorkDay.value = getEffectiveSlotsForDate(b.year, b.month, b.day).isWorkDay
    if (isWinAppMode.value) {
      sendWinAppCommand('saveLocalConfigFile', config.value)
    }
  }
  showSavedFeedback()
  restartCarousel()
  pushWinAppTelemetry()
}

async function reloadFromLocalStorage() {
  try {
    if (backendAvailable.value) {
      const res = await fetch('./api/reload', { method: 'POST' })
      if (res.ok) {
        const st = await res.json()
        config.value = mergeWithDefaults(st.config || {})
        localStoragePath.value = st.storagePath || localStoragePath.value
        lastSavedTimeStr.value = st.lastSavedAt || lastSavedTimeStr.value
        todayIsWorkDay.value = st.todayIsWorkDay
        checkedInToday.value = st.checkedInToday
        backupTip.value = '✓ 已从本机硬盘文件重新读取最新配置！'
      }
    } else if (isWinAppMode.value) {
      sendWinAppCommand('loadLocalConfigFile', true)
      backupTip.value = '✓ 已通知桌面端重新读取本地配置！'
    } else {
      config.value = loadLocalConfig()
      backupTip.value = '✓ 已重新读取本地保存的配置！'
    }
    if (currentWallpapers.value.length) {
      const idx = Math.max(0, Math.min(Number(config.value?.skinConfig?.selectedWallpaperIndex || 0), currentWallpapers.value.length - 1))
      currentWallpaperIndex.value = idx
      applyWallpaperUrl(currentWallpapers.value[idx])
    }
    restartCarousel()
  } catch {
    backupTip.value = '⚠️ 从本地读取失败，请确认本地文件权限正常'
  }
}

async function doCheckIn() {
  checkingIn.value = true
  try {
    if (backendAvailable.value) {
      const res = await fetch('./api/checkin', { method: 'POST' })
      const data = await res.json()
      if (data.success) {
        config.value = mergeWithDefaults(data.config)
        checkedInToday.value = true
        showCheckInModal.value = false
      }
    } else {
      const b = getBeijingParts(Date.now())
      const key = formatDateKey(b.year, b.month, b.day)
      const bonus = Number(config.value.checkInBonus || 20)
      config.value.checkInRecords[key] = { checkedIn: true, bonusAmount: bonus, checkInTime: key }
      saveLocalConfig()
      checkedInToday.value = true
      showCheckInModal.value = false
    }
    triggerCelebration({
      icon: '☀️',
      badgeText: '工作日元气签到成功',
      title: `今日日薪直接 +${Math.round(config.value.checkInBonus || 20)} 元！`,
      subtitle: '已实时计入你的表盘与本月总额中',
      quote: '又是努力生活的一天，先深呼吸放松一下肩膀，慢慢来，今天也要开心摸鱼、稳稳赚钱呀 ✨'
    })
  } finally {
    checkingIn.value = false
  }
}

async function toggleDayCheckIn(dateKey) {
  if (backendAvailable.value) {
    const res = await fetch(`./api/checkin/toggle/${dateKey}`, { method: 'POST' })
    const data = await res.json()
    if (data.success) config.value = mergeWithDefaults(data.config)
  } else {
    if (config.value.checkInRecords[dateKey]?.checkedIn) delete config.value.checkInRecords[dateKey]
    else config.value.checkInRecords[dateKey] = { checkedIn: true, bonusAmount: Number(config.value.checkInBonus || 20), checkInTime: `${dateKey} 09:00:00` }
    saveLocalConfig()
  }
  checkedInToday.value = Boolean(config.value.checkInRecords?.[todayDateKey.value]?.checkedIn)
}

async function backfillMonthCheckIns() {
  if (backendAvailable.value) {
    const res = await fetch('./api/checkin/backfill', { method: 'POST' })
    config.value = mergeWithDefaults(await res.json())
  } else {
    fillPastMonthCheckIns(config.value)
    saveLocalConfig()
  }
}

async function resetDefault() {
  if (backendAvailable.value) {
    const res = await fetch('./api/reset', { method: 'POST' })
    config.value = mergeWithDefaults(await res.json())
  } else {
    config.value = createDefaultConfig()
    saveLocalConfig()
  }
  checkedInToday.value = Boolean(config.value.checkInRecords?.[todayDateKey.value]?.checkedIn)
  if (currentWallpapers.value.length) applyWallpaperUrl(currentWallpapers.value[0])
  restartCarousel()
}

function onUpdateCity({ name, lat, lon }) {
  config.value.weatherCity = name
  config.value.weatherLat = lat
  config.value.weatherLon = lon
  saveConfig()
}

function onAddGoal({ mode, item }) {
  if (mode === 'daily') {
    if (!config.value.customDailyIncentives) config.value.customDailyIncentives = []
    config.value.customDailyIncentives.push(item)
  } else {
    if (!config.value.customMonthlyIncentives) config.value.customMonthlyIncentives = []
    config.value.customMonthlyIncentives.push(item)
  }
  saveConfig()
}

function onRemoveGoal({ mode, index }) {
  if (mode === 'daily') config.value.customDailyIncentives.splice(index, 1)
  else config.value.customMonthlyIncentives.splice(index, 1)
  saveConfig()
}

function switchPayMode(mode) { config.value.payMode = mode; saveConfig() }
function onThisWeekTypeChange(val) {
  const b = bj.value
  const thisMonday = getWeekMondayKey(b.year, b.month, b.day)
  if (val === 'big') config.value.bigWeekAnchorMonday = thisMonday
  else {
    const [y, m, d] = thisMonday.split('-').map(Number)
    const prev = new Date(Date.UTC(y, m - 1, d - 7))
    config.value.bigWeekAnchorMonday = formatDateKey(prev.getUTCFullYear(), prev.getUTCMonth() + 1, prev.getUTCDate())
  }
  saveConfig()
}
function addSlot(wd) {
  if (!config.value.schedules[wd]) config.value.schedules[wd] = []
  config.value.schedules[wd].push({ start: '09:00', end: '18:00' })
  saveConfig()
}
function removeSlot(wd, idx) { config.value.schedules[wd].splice(idx, 1); saveConfig() }
function toggleDayOverride(item) {
  editingCalendarDay.value = item
}

function setCalendarDayMode(mode) {
  const item = editingCalendarDay.value
  if (!item) return
  if (!mode) {
    delete config.value.dayOverrides[item.dateKey]
  } else {
    config.value.dayOverrides[item.dateKey] = mode
  }
  editingCalendarDay.value = null
  saveConfig()
}

function clearOverrides() { config.value.dayOverrides = {}; saveConfig() }

const isPowerSaveActive = computed(() => powerPaused.value || documentHidden.value || Boolean(config.value?.ecoMode))

function startClockLoop() {
  if (rafId) {
    cancelAnimationFrame(rafId)
    rafId = null
  }
  if (ecoTimer) {
    clearInterval(ecoTimer)
    ecoTimer = null
  }
  if (isPowerSaveActive.value) {
    nowUtcMs.value = Date.now()
    ecoTimer = setInterval(() => {
      nowUtcMs.value = Date.now()
    }, 1000)
  } else {
    const loop = () => {
      nowUtcMs.value = Date.now()
      rafId = requestAnimationFrame(loop)
    }
    rafId = requestAnimationFrame(loop)
  }
}

function restartHydrateTimer() {
  if (hydrateTimer) {
    clearInterval(hydrateTimer)
    hydrateTimer = null
  }
  const mins = Number(config.value?.hydrateReminderMin ?? 60)
  if (!mins || mins <= 0) return
  hydrateTimer = setInterval(() => {
    if (todayProgress.value.inWorkNow && !celebration.value.visible) {
      hydrateToast.value = true
    }
  }, mins * 60 * 1000)
}

const liveBjDateKey = computed(() => formatDateKey(bj.value.year, bj.value.month, bj.value.day))

const paydayCountdown = computed(() => {
  const b = bj.value
  const targetDay = Math.max(1, Math.min(31, Number(config.value?.paydayDay || 15)))
  const daysThisMonth = new Date(Date.UTC(b.year, b.month, 0)).getUTCDate()
  const payThis = Math.min(targetDay, daysThisMonth)
  if (b.day === payThis) {
    return { days: 0, text: `今天是发薪日（每月 ${targetDay} 日）`, isToday: true }
  }
  if (b.day < payThis) {
    const diff = payThis - b.day
    return { days: diff, text: `距发薪日还有 ${diff} 天（每月 ${targetDay} 日）`, isToday: false }
  }
  const nextMonthFirst = new Date(Date.UTC(b.year, b.month, 1))
  const ny = nextMonthFirst.getUTCFullYear()
  const nm = nextMonthFirst.getUTCMonth() + 1
  const daysNextMonth = new Date(Date.UTC(ny, nm, 0)).getUTCDate()
  const payNext = Math.min(targetDay, daysNextMonth)
  const diff = Math.round((Date.UTC(ny, nm - 1, payNext) - Date.UTC(b.year, b.month - 1, b.day)) / 86400000)
  return { days: diff, text: `距发薪日还有 ${diff} 天（每月 ${targetDay} 日）`, isToday: false }
})

watch(liveBjDateKey, async (newKey) => {
  if (!loaded.value || !newKey || newKey === todayDateKey.value) return
  todayDateKey.value = newKey
  hydratedCountToday.value = 0
  if (backendAvailable.value) {
    try {
      const res = await fetch('./api/state')
      if (res.ok) {
        const st = await res.json()
        config.value = mergeWithDefaults(st.config || {})
        todayIsWorkDay.value = st.todayIsWorkDay
        checkedInToday.value = st.checkedInToday
        clockOffsetMs.value = st.serverBeijingEpochMs - Date.now()
      }
    } catch {}
  } else {
    const b = bj.value
    todayIsWorkDay.value = getEffectiveSlotsForDate(b.year, b.month, b.day).isWorkDay
    checkedInToday.value = Boolean(config.value?.checkInRecords?.[newKey]?.checkedIn)
  }
  if (todayIsWorkDay.value && !checkedInToday.value) {
    showCheckInModal.value = true
  }
})

watch(
  () => todayProgress.value.statusText,
  (newStatus, oldStatus) => {
    if (!loaded.value || config.value?.offWorkSummaryEnabled === false) return
    if (oldStatus === '正在挣钱中' && newStatus === '今日已下班') {
      const storageFlag = 'salary_offwork_done_' + todayDateKey.value
      try {
        if (!localStorage.getItem(storageFlag)) {
          localStorage.setItem(storageFlag, '1')
          triggerOffWorkSummaryCelebration()
        }
      } catch {}
    }
  }
)

watch(isPowerSaveActive, () => {
  startClockLoop()
  if (loaded.value) restartCarousel()
})
watch(() => config.value?.hydrateReminderMin, () => { if (loaded.value) restartHydrateTimer() })

watch(
  () => [config.value?.skinConfig?.carouselEnabled, config.value?.skinConfig?.carouselIntervalSec],
  () => { if (loaded.value) restartCarousel() }
)

watch(
  () => [desktopMode.value, activePage.value, loaded.value, winAppStatus.value.isRaised],
  () => {
    nextTick(() => {
      bindNavbarResizeObserver()
      measureStandardMinTop()
    })
  },
  { immediate: true }
)

function onVisibilityChange() {
  documentHidden.value = document.hidden
}

function onGlobalKeyDown(e) {
  if (e.altKey && !e.ctrlKey && !e.shiftKey && e.key.toLowerCase() === 'p') {
    e.preventDefault()
    togglePrivacyMode()
    return
  }
  if (e.key === 'Escape' && layoutEditMode.value) {
    e.preventDefault()
    layoutEditMode.value = false
    saveConfig()
    return
  }
  if (e.key === 'Escape' && isWinAppMode.value && winAppStatus.value.isRaised &&
      !showCheckInModal.value && !celebration.value.visible && !editingCalendarDay.value) {
    sendWinAppCommand('returnToWallpaper', true)
  }
}

onMounted(() => {
  const params = new URLSearchParams(window.location.search)
  if (params.get('mode') === 'desktop') {
    desktopMode.value = true
    activePage.value = 'today'
  }
  if (params.get('client') === 'winapp' || Boolean(window.chrome?.webview)) {
    isWinAppMode.value = true
  }
  window.__salaryDesktopAction = (action, payload) => {
    if (action === 'navigate' && payload) switchPage(String(payload))
    else if (action === 'nextWallpaper') nextWallpaper(true)
    else if (action === 'prevWallpaper') prevWallpaper(true)
    else if (action === 'toggleCarousel') toggleCarousel()
    else if (action === 'toggleLayoutEdit') {
      switchPage('today')
      toggleLayoutEdit()
    } else if (action === 'resetLayout') {
      resetDialLayout()
    } else if (action === 'applyAvoidLeftLayout') {
      switchPage('today')
      applyAvoidLeftIconsLayout()
    } else if (action === 'togglePrivacy') {
      togglePrivacyMode()
    } else if (action === 'toggleEcoMode') {
      toggleEcoMode()
    } else if (action === 'setPowerPause') {
      powerPaused.value = Boolean(payload)
    } else if (action === 'openCheckIn') {
      showCheckInModal.value = true
    } else if (action === 'localFileSaved' && payload) {
      showSavedFeedback(String(payload))
    } else if (action === 'applyLocalConfigFile' && payload && typeof payload === 'object') {
      config.value = mergeWithDefaults(payload)
      saveLocalConfig()
      checkedInToday.value = Boolean(config.value.checkInRecords?.[todayDateKey.value]?.checkedIn)
      if (currentWallpapers.value.length) {
        const idx = Math.max(0, Math.min(Number(config.value?.skinConfig?.selectedWallpaperIndex || 0), currentWallpapers.value.length - 1))
        currentWallpaperIndex.value = idx
        applyWallpaperUrl(currentWallpapers.value[idx])
      }
      restartCarousel()
    } else if (action === 'syncClientState' && payload && typeof payload === 'object') {
      winAppStatus.value = { ...winAppStatus.value, ...payload }
    }
  }
  document.addEventListener('visibilitychange', onVisibilityChange)
  window.addEventListener('keydown', onGlobalKeyDown)
  window.addEventListener('resize', measureStandardMinTop)
  fetchInitData().then(() => {
    restartHydrateTimer()
    nextTick(() => {
      bindNavbarResizeObserver()
      measureStandardMinTop()
    })
  })
  startClockLoop()
  telemetryTimer = setInterval(pushWinAppTelemetry, 500)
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
  if (navbarResizeObserver) {
    navbarResizeObserver.disconnect()
    navbarResizeObserver = null
  }
  document.removeEventListener('visibilitychange', onVisibilityChange)
  window.removeEventListener('keydown', onGlobalKeyDown)
  window.removeEventListener('resize', measureStandardMinTop)
  delete window.__salaryDesktopAction
})
</script>
