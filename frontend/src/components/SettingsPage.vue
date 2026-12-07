<template>
  <main class="page-stack">
    <!-- 设置分段导航条，告别冗长一滚到底 -->
    <div class="glass-card settings-subnav">
      <button class="nav-tab" :class="{ active: section === 'salary' }" @click="section = 'salary'">💰 薪资与补贴</button>
      <button class="nav-tab" :class="{ active: section === 'schedule' }" @click="section = 'schedule'">📅 排班与模板</button>
      <button class="nav-tab" :class="{ active: section === 'prefs' }" @click="section = 'prefs'">🛡️ 提醒与显示</button>
      <button class="nav-tab" :class="{ active: section === 'backup' }" @click="section = 'backup'">📦 本地数据与备份</button>
    </div>

    <!-- 分组 1：薪资模式与补贴 -->
    <section v-if="section === 'salary'" class="glass-card">
      <div class="section-head">
        <div>
          <div class="section-title">薪资模式与补贴设置</div>
          <div class="hint">
            修改数值后会自动保存到本地
            <span v-if="saveBadgeVisible" class="save-badge-pill">✓ 已保存</span>
          </div>
        </div>
        <div class="btn-row">
          <button class="btn btn-sm" :class="{ 'btn-primary': config.payMode === 'daily' }" @click="$emit('switch-pay-mode', 'daily')">按日薪计算</button>
          <button class="btn btn-sm" :class="{ 'btn-primary': config.payMode === 'monthly' }" @click="$emit('switch-pay-mode', 'monthly')">按月薪计算</button>
          <button class="btn btn-sm" @click="confirmReset = true" v-if="!confirmReset">恢复默认配置</button>
          <template v-else>
            <button class="btn btn-sm btn-danger" @click="confirmReset = false; $emit('reset-default')">确认恢复默认</button>
            <button class="btn btn-sm" @click="confirmReset = false">取消</button>
          </template>
        </div>
      </div>

      <div v-if="config.payMode === 'daily'" class="form-grid form-grid-spaced">
        <div class="field">
          <label>基础日薪（元/天）</label>
          <input type="number" step="0.01" min="0" class="input" v-model.number="config.dailyWage" @input="$emit('schedule-autosave')" @change="$emit('save')" />
        </div>
        <div class="field">
          <label>日薪计算规则</label>
          <select class="input" v-model="config.dailyCalcRule" @change="$emit('save')">
            <option value="daily_fixed">固定日薪平摊到当天工时</option>
            <option value="hourly_rate">按标准7.5小时折算时薪</option>
          </select>
        </div>
      </div>

      <div v-else class="form-grid form-grid-spaced">
        <div class="field">
          <label>月薪金额（元/月）</label>
          <input type="number" step="100" min="0" class="input" v-model.number="config.monthlySalary" @input="$emit('schedule-autosave')" @change="$emit('save')" />
        </div>
        <div class="field">
          <label>月薪折算日薪算法</label>
          <select class="input" v-model="config.monthlyCalcRule" @change="$emit('save')">
            <option value="actual_workdays">按本月标准工作日平摊（月薪 ÷ {{ monthStandardWorkDays }}天）</option>
            <option value="legal_2175">按法定平均计薪天数（月薪 ÷ 21.75天）</option>
            <option value="custom_days">按自定义月计薪天数折算</option>
          </select>
        </div>
        <div class="field" v-if="config.monthlyCalcRule === 'custom_days'">
          <label>自定义每月计薪天数</label>
          <input type="number" step="0.25" min="1" class="input" v-model.number="config.customMonthDays" @input="$emit('schedule-autosave')" @change="$emit('save')" />
        </div>
        <div class="field">
          <label>折算等效基础日薪</label>
          <div class="input accent-readonly">¥{{ formatFen(effectiveBaseDailyWage) }} / 天</div>
        </div>
      </div>

      <div class="section-title sub-section-title">餐补、实习补贴、签到奖金与发薪日</div>
      <div class="form-grid">
        <div class="field">
          <label>餐补发放方式</label>
          <select class="input" v-model="config.mealAllowanceMode" @change="$emit('save')">
            <option value="daily">按工作日每天补贴</option>
            <option value="monthly">按每月固定补贴</option>
          </select>
        </div>
        <div class="field">
          <label>餐补金额（元/{{ config.mealAllowanceMode === 'daily' ? '工作日' : '月' }}）</label>
          <input type="number" step="1" min="0" class="input" v-model.number="config.mealAllowanceAmount" @input="$emit('schedule-autosave')" @change="$emit('save')" />
        </div>
        <div class="field">
          <label>实习补贴发放方式</label>
          <select class="input" v-model="config.internSubsidyMode" @change="$emit('save')">
            <option value="monthly">按每月固定补贴</option>
            <option value="daily">按工作日每天补贴</option>
          </select>
        </div>
        <div class="field">
          <label>实习补贴金额（元/{{ config.internSubsidyMode === 'daily' ? '工作日' : '月' }}）</label>
          <input type="number" step="1" min="0" class="input" v-model.number="config.internSubsidyAmount" @input="$emit('schedule-autosave')" @change="$emit('save')" />
        </div>
        <div class="field">
          <label>工作日签到奖金（元/天）</label>
          <input type="number" step="1" min="0" class="input" v-model.number="config.checkInBonus" @input="$emit('schedule-autosave')" @change="$emit('save')" />
        </div>
        <div class="field">
          <label>其他补贴 / 扣款调整（元）</label>
          <input type="number" step="0.01" class="input" v-model.number="config.monthAdjustment" @input="$emit('schedule-autosave')" @change="$emit('save')" />
        </div>
        <div class="field">
          <label>每月发薪日（1~31 日）</label>
          <input type="number" step="1" min="1" max="31" class="input" v-model.number="config.paydayDay" @input="$emit('schedule-autosave')" @change="$emit('save')" />
        </div>
        <div class="field">
          <label>发薪日倒计时预览</label>
          <div class="input accent-readonly">{{ paydayCountdown.text }}</div>
        </div>
      </div>
    </section>

    <!-- 分组 2：一键模板与每周作息排班 -->
    <section v-if="section === 'schedule'" class="glass-card">
      <div class="section-head">
        <div>
          <div class="section-title">⚡ 一键薪资排班预设模板</div>
          <div class="hint">刚上手不想逐天填排班表？点选下方常用制度并确认后即可一键套用</div>
        </div>
      </div>

      <div class="preset-template-grid">
        <div v-for="p in SCHEDULE_PRESETS" :key="p.id" class="preset-template-card">
          <div>
            <strong>{{ p.name }}</strong>
            <div class="hint">{{ p.desc }}</div>
          </div>
          <div v-if="confirmPresetId === p.id" class="btn-row">
            <button class="btn btn-primary btn-sm" @click="applyPresetConfirmed(p.id)">确认套用</button>
            <button class="btn btn-sm" @click="confirmPresetId = ''">取消</button>
          </div>
          <button v-else class="btn btn-sm" @click="confirmPresetId = p.id">套用此模板</button>
        </div>
      </div>

      <div class="section-head section-divider-head">
        <div class="section-title">大小周与周一到周日上班时段详情</div>
      </div>

      <div class="form-grid form-grid-spaced">
        <div class="field">
          <label>大小周制度</label>
          <select class="input" v-model="config.bigSmallMode" @change="$emit('save')">
            <option value="enabled">开启大小周（隔周周六上班）</option>
            <option value="every_sat">每周六都上班（单休）</option>
            <option value="disabled">关闭大小周（双休）</option>
          </select>
        </div>
        <div class="field">
          <label>本周类型</label>
          <select class="input" :disabled="config.bigSmallMode !== 'enabled'" :value="thisWeekType" @change="$emit('change-week-type', $event.target.value)">
            <option value="big">本周是大周（本周六上班）</option>
            <option value="small">本周是小周（本周六休息）</option>
          </select>
        </div>
      </div>

      <div class="schedule-days-stack">
        <div v-for="wd in DISPLAY_WEEK_ORDER" :key="wd" class="schedule-day-row">
          <div class="schedule-day-head">
            <div class="schedule-day-title">
              {{ DAY_NAMES[wd] }}
              <span class="tag">{{ getScheduleHours(config, wd).toFixed(2) }} 小时</span>
            </div>
            <button class="btn btn-sm" @click="$emit('add-slot', wd)">+ 添加时段</button>
          </div>
          <div v-if="!config.schedules[wd] || config.schedules[wd].length === 0" class="hint">休息日</div>
          <div v-else class="schedule-slots-row">
            <div v-for="(slot, idx) in config.schedules[wd]" :key="idx" class="schedule-slot-item">
              <input type="time" class="input time-input" v-model="slot.start" @change="$emit('save')" />
              <span class="hint">-</span>
              <input type="time" class="input time-input" v-model="slot.end" @change="$emit('save')" />
              <button class="btn btn-sm btn-danger" @click="$emit('remove-slot', wd, idx)">删</button>
            </div>
          </div>
        </div>
      </div>
    </section>

    <!-- 分组 3：隐私防护、省电运行、节假日识别与健康提醒 -->
    <section v-if="section === 'prefs'" class="glass-card">
      <div class="section-head">
        <div>
          <div class="section-title">隐私防护、省电运行、中国节假日与情绪陪伴</div>
          <div class="hint">防偷看打码、桌面节能降帧、全年调休识别与下班治愈总结</div>
        </div>
        <button class="btn btn-sm" @click="$emit('preview-offwork')">🎉 预览今日下班收工总结</button>
      </div>

      <div class="prefs-stack">
        <div class="setting-switch-row">
          <div>
            <strong>🙈 隐私打码模式 / 老板键（网页 Alt+P · 客户端 Alt+Shift+P）</strong>
            <div class="hint">开启后隐藏表盘、月总览、算账计划、激励浮窗和底部任务栏具体金额，只保留进度与倒计时</div>
          </div>
          <button class="btn btn-sm" :class="{ 'btn-primary': config.privacyMode }" @click="$emit('toggle-privacy')">
            {{ config.privacyMode ? '✓ 已开启打码' : '点击开启' }}
          </button>
        </div>

        <div class="setting-switch-row">
          <div>
            <strong>🔋 省电 / 低占用模式（每秒刷新一次）</strong>
            <div class="hint">平时毫秒级刷新；办公本电池供电或挂机看壁纸时可切换为每秒 1 跳（全屏遮挡软件盖住时也会自动降频）</div>
          </div>
          <button class="btn btn-sm" :class="{ 'btn-primary': config.ecoMode }" @click="$emit('toggle-eco')">
            {{ config.ecoMode ? '✓ 省电模式运行中' : '默认丝滑刷新' }}
          </button>
        </div>

        <div class="setting-switch-row">
          <div>
            <strong>🇨🇳 自动识别 2026 - 2027 年中国法定节假日与调休补班</strong>
            <div class="hint">自动识别元旦、春节、清明、五一、端午、中秋、国庆放假及对应调休补班日</div>
          </div>
          <button
            class="btn btn-sm"
            :class="{ 'btn-primary': config.holidayAutoEnabled !== false }"
            @click="config.holidayAutoEnabled = !(config.holidayAutoEnabled !== false); $emit('save')"
          >
            {{ config.holidayAutoEnabled !== false ? '✓ 已开启自动识别' : '已关闭' }}
          </button>
        </div>

        <div class="setting-switch-row">
          <div>
            <strong>🌙 下班时刻自动弹出温柔收工总结</strong>
            <div class="hint">每天工作时段结束时，弹出今日已赚总额与放松寄语（每天仅温柔触发一次）</div>
          </div>
          <button
            class="btn btn-sm"
            :class="{ 'btn-primary': config.offWorkSummaryEnabled !== false }"
            @click="config.offWorkSummaryEnabled = !(config.offWorkSummaryEnabled !== false); $emit('save')"
          >
            {{ config.offWorkSummaryEnabled !== false ? '✓ 已开启' : '已关闭' }}
          </button>
        </div>

        <div class="setting-switch-row">
          <div>
            <strong>💧 久坐喝水与伸懒腰轻提醒频率</strong>
            <div class="hint">在上班时段按间隔温柔弹出喝水提醒，今日已打卡喝水 {{ hydratedCountToday }} 杯</div>
          </div>
          <select class="input hydrate-select" v-model.number="config.hydrateReminderMin" @change="$emit('save')">
            <option :value="45">每 45 分钟</option>
            <option :value="60">每 60 分钟（推荐）</option>
            <option :value="90">每 90 分钟</option>
            <option :value="0">关闭提醒</option>
          </select>
        </div>

        <div class="setting-switch-row">
          <div>
            <strong>➡️ 桌面表盘布局快捷预设</strong>
            <div class="hint">如果桌面上左边习惯放微信、文件夹等常用图标，或想只看中间超大图壁纸，点右侧一键切换</div>
          </div>
          <div class="btn-row">
            <button class="btn btn-sm" @click="$emit('switch-preset', 'compact_sides')">🖼️ 极简窄边看大图</button>
            <button class="btn btn-primary btn-sm" @click="$emit('avoid-left-icons')">一键躲开左侧图标</button>
            <button class="btn btn-sm" @click="$emit('reset-layout')">恢复经典对称</button>
          </div>
        </div>
      </div>
    </section>

    <!-- 分组 4：本地文件保存、读取与备份恢复 -->
    <section v-if="section === 'backup'" class="glass-card">
      <div class="section-head">
        <div>
          <div class="section-title">📦 本地文件记录、重新读取与备份恢复</div>
          <div class="hint">
            所有设置都会自动采用原子安全写盘并保留 `.bak` 上一版防损坏备份
            <span v-if="lastSavedTimeStr" class="save-time-note">（最近保存：{{ lastSavedTimeStr }}）</span>
          </div>
        </div>
        <div class="btn-row">
          <button class="btn btn-primary btn-sm" @click="$emit('reload-local')">🔄 从本地文件重新读取</button>
          <button class="btn btn-sm" @click="$emit('save')">💾 立即保存到本地</button>
          <button v-if="isWinAppMode" class="btn btn-sm" @click="$emit('winapp-cmd', 'openDataFolder', true)">📂 打开本地数据文件夹</button>
          <button class="btn btn-sm" @click="$emit('export-backup')">⬇️ 另存备份文件</button>
          <input ref="backupFileInput" type="file" accept=".json,application/json" style="display: none;" @change="$emit('import-backup', $event)" />
          <button class="btn btn-sm" @click="backupFileInput?.click()">⬆️ 选择任意本地文件读取</button>
        </div>
      </div>
      <div class="local-path-box">
        本机配置文件位置：<strong>{{ localStoragePath || winAppStatus.localDataPath || '浏览器本地存储（可用上方“另存/选择文件”读取本机文件）' }}</strong>
      </div>
      <div v-if="backupTip" class="hint backup-tip-text">{{ backupTip }}</div>
    </section>
  </main>
</template>

<script setup>
import { ref } from 'vue'
import {
  DAY_NAMES,
  DISPLAY_WEEK_ORDER,
  SCHEDULE_PRESETS,
  formatFen,
  getScheduleHours
} from '../utils/salaryEngine.js'

defineProps({
  config: { type: Object, required: true },
  thisWeekType: { type: String, default: 'big' },
  monthStandardWorkDays: { type: Number, default: 22 },
  effectiveBaseDailyWage: { type: Number, default: 0 },
  paydayCountdown: { type: Object, required: true },
  hydratedCountToday: { type: Number, default: 0 },
  saveBadgeVisible: { type: Boolean, default: false },
  lastSavedTimeStr: { type: String, default: '' },
  localStoragePath: { type: String, default: '' },
  winAppStatus: { type: Object, required: true },
  isWinAppMode: { type: Boolean, default: false },
  backupTip: { type: String, default: '' }
})

const emit = defineEmits([
  'save',
  'schedule-autosave',
  'switch-pay-mode',
  'reset-default',
  'apply-schedule-preset',
  'change-week-type',
  'add-slot',
  'remove-slot',
  'toggle-privacy',
  'toggle-eco',
  'preview-offwork',
  'switch-preset',
  'avoid-left-icons',
  'reset-layout',
  'reload-local',
  'export-backup',
  'import-backup',
  'winapp-cmd'
])

const section = ref('salary')
const backupFileInput = ref(null)
const confirmReset = ref(false)
const confirmPresetId = ref('')

function applyPresetConfirmed(presetId) {
  confirmPresetId.value = ''
  emit('apply-schedule-preset', presetId)
}
</script>
