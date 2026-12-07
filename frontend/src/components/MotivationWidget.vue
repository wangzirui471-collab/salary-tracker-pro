<template>
  <div class="motivation-dock">
    <!-- 收起态胶囊（非今日主页面时默认自动紧凑收起，避免遮挡列表按钮；可随时点开查看） -->
    <button v-if="isCompactNow" class="glass-card dock-collapsed" @click="togglePanelOpen(true)">
      <span>🎯</span>
      <span v-if="nextGoal">
        <template v-if="privacyMode">下一小目标进度 <strong>{{ Math.min(100, (currentAmount / Math.max(1, nextGoal.amount)) * 100).toFixed(1) }}%</strong></template>
        <template v-else>距「{{ nextGoal.text }}」还差 <strong>¥{{ formatFen(nextGoal.amount - currentAmount) }}</strong></template>
      </span>
      <span v-else>🏆 全部激励目标已达成！</span>
      <span style="color: var(--accent);">展开 ▴</span>
    </button>

    <!-- 展开态激励卡片 -->
    <div v-else class="glass-card dock-panel">
      <div class="dock-head">
        <div class="dock-tabs">
          <button class="dock-tab" :class="{ active: tab === 'daily' }" @click="tab = 'daily'">日薪激励</button>
          <button class="dock-tab" :class="{ active: tab === 'monthly' }" @click="tab = 'monthly'">月薪激励</button>
        </div>
        <div style="display: flex; gap: 6px;">
          <button class="btn btn-sm" @click="showAll = !showAll">{{ showAll ? '收起列表' : '全部 / 自定义' }}</button>
          <button class="btn btn-sm" @click="togglePanelOpen(false)" title="收起并记住状态">▾</button>
        </div>
      </div>

      <!-- 当前已解锁成就 -->
      <div class="achieve-box">
        <div v-if="latestUnlocked" class="achieve-unlocked">
          <span class="achieve-badge">已解锁</span>
          <span v-if="privacyMode">{{ latestUnlocked.icon }} 已解锁小确幸：{{ latestUnlocked.text }}</span>
          <span v-else>{{ latestUnlocked.icon }} 赚到 ¥{{ latestUnlocked.amount }}，{{ latestUnlocked.text }}</span>
        </div>
        <div v-else class="hint">
          <template v-if="privacyMode">💪 正在向第一个解压小目标前进！</template>
          <template v-else>💪 当前 ¥{{ formatFen(currentAmount) }}，冲向第一个目标（¥{{ nextGoal?.amount || 0 }}）！</template>
        </div>
      </div>

      <!-- 下一目标进度条 -->
      <div v-if="nextGoal" class="next-goal-box">
        <div style="display: flex; justify-content: space-between; font-size: 12px; gap: 8px;">
          <span>下一目标：<strong>{{ nextGoal.icon }} {{ nextGoal.text }}</strong></span>
          <span style="color: var(--accent); font-weight: 700; white-space: nowrap;">
            <template v-if="privacyMode">完成 {{ Math.min(100, (currentAmount / Math.max(1, nextGoal.amount)) * 100).toFixed(1) }}%</template>
            <template v-else>还差 ¥{{ formatFen(Math.max(0, nextGoal.amount - currentAmount)) }}</template>
          </span>
        </div>
        <div class="progress-bar" style="height: 8px; margin-top: 6px;">
          <div class="progress-fill" :style="{ width: Math.min(100, (currentAmount / nextGoal.amount) * 100) + '%' }"></div>
        </div>
      </div>
      <div v-else class="next-goal-box" style="text-align: center; font-size: 12px; color: var(--accent); font-weight: 700;">
        🎉 本组激励目标已全部解锁！
      </div>

      <!-- 展开全部阶梯 & 自定义添加 -->
      <div v-if="showAll" class="goal-list-wrap">
        <div class="goal-list">
          <div
            v-for="(item, idx) in activeGoals"
            :key="idx"
            class="goal-row"
            :class="{ done: currentAmount >= item.amount }"
          >
            <span>{{ currentAmount >= item.amount ? '✅' : '⏳' }} {{ item.icon }} {{ privacyMode ? '' : `¥${item.amount} · ` }}{{ item.text }}</span>
            <div style="display: flex; gap: 4px;">
              <button
                v-if="currentAmount >= item.amount"
                class="btn btn-sm"
                style="padding: 1px 6px; font-size: 11px;"
                @click="$emit('celebrate-goal', item)"
                title="重温解压鼓励"
              >
                ✨
              </button>
              <button
                v-if="item.isCustom"
                class="btn btn-sm btn-danger"
                style="padding: 1px 6px; font-size: 11px;"
                @click="$emit('remove-goal', { mode: tab, index: item.customIndex })"
              >
                删
              </button>
            </div>
          </div>
        </div>

        <div class="add-goal-row">
          <input type="number" class="input" style="width: 80px; padding: 5px 8px; font-size: 12px;" v-model.number="newAmount" placeholder="金额" />
          <input type="text" class="input" style="flex: 1; padding: 5px 8px; font-size: 12px;" v-model="newText" placeholder="例如：买一杯大杯奶茶" />
          <button class="btn btn-primary btn-sm" @click="submitGoal">添加</button>
        </div>
      </div>
    </div>
  </div>
</template>

<script setup>
import { ref, computed, watch } from 'vue'

const DAILY_TREAT_GOALS = [
  { amount: 5, icon: '🥤', text: '买一杯蜜雪冰城冰鲜柠檬水' },
  { amount: 15, icon: '☕', text: '炫一杯霸王茶姬 / 生椰拿铁' },
  { amount: 20, icon: '🍟', text: '可以买麦当劳薯条四重奏了！' },
  { amount: 35, icon: '🍖', text: '安排一份豪华猪脚饭加鸡腿卤蛋' },
  { amount: 50, icon: '🍗', text: '可以 v 我 50 买疯狂星期四了！' },
  { amount: 80, icon: '🍲', text: '请自己吃一顿热乎乎的小火锅' },
  { amount: 120, icon: '🎮', text: '入手一款心仪的精品游戏或盲盒' }
]

const DEFAULT_MONTHLY_GOALS = [
  { amount: 300, icon: '⌨️', text: '换一套趁手的机械键盘或耳机' },
  { amount: 600, icon: '🍣', text: '安排一顿高档日料自助或周末露营' },
  { amount: 1000, icon: '🚄', text: '可以去近一点的地方旅游了！' },
  { amount: 2000, icon: '✈️', text: '来一场说走就走的跨省高铁游' },
  { amount: 3500, icon: '📱', text: '拿下新款平板电脑或游戏掌机' },
  { amount: 5000, icon: '🏝️', text: '安排一次海岛 / 雪山深度度假游' },
  { amount: 8000, icon: '💻', text: '全款拿下最新旗舰手机或轻薄本' },
  { amount: 10000, icon: '👑', text: '月入过万达成，小金库闪闪发光！' }
]

const props = defineProps({
  todayEarned: { type: Number, default: 0 },
  monthEarned: { type: Number, default: 0 },
  baseDailyWage: { type: Number, default: 170 },
  todayTargetTotal: { type: Number, default: 190 },
  checkInBonus: { type: Number, default: 20 },
  collapsed: { type: Boolean, default: false },
  forceCompact: { type: Boolean, default: false },
  customDaily: { type: Array, default: () => [] },
  customMonthly: { type: Array, default: () => [] },
  privacyMode: { type: Boolean, default: false }
})

const emit = defineEmits(['add-goal', 'remove-goal', 'celebrate-goal', 'milestone-unlocked', 'update:collapsed'])

const tab = ref('daily')
const showAll = ref(false)
const tempExpandedInOtherPage = ref(false)
const newAmount = ref('')
const newText = ref('')

// 当切换到其他子页面时默认紧凑折叠不遮挡表单按钮；回主表盘后按本地保存的 collapsed 状态显示
watch(
  () => props.forceCompact,
  (val) => {
    if (val) tempExpandedInOtherPage.value = false
  }
)

const isCompactNow = computed(() => {
  if (props.forceCompact) return !tempExpandedInOtherPage.value
  return Boolean(props.collapsed)
})

function togglePanelOpen(open) {
  if (props.forceCompact) {
    tempExpandedInOtherPage.value = open
  } else {
    emit('update:collapsed', !open)
  }
}

// 动态生成与当前真实薪资设置匹配的日薪激励档位
const dynamicDailyDefaults = computed(() => {
  const fullTarget = Math.max(0, Math.round(Number(props.todayTargetTotal || 0)))
  const baseTarget = Math.max(0, Math.round(Number(props.baseDailyWage || 0)))
  const list = DAILY_TREAT_GOALS.filter(g => fullTarget <= 0 || g.amount < (baseTarget > 0 ? baseTarget : fullTarget) - 5)
  if (baseTarget > 0) {
    list.push({ amount: baseTarget, icon: '💼', text: `今日基础日薪（¥${baseTarget}）满额落袋！` })
  }
  if (fullTarget > baseTarget + 1) {
    list.push({ amount: fullTarget, icon: '🏆', text: `今日含补贴全额目标（¥${fullTarget}）达成，血赚！` })
  }
  return list
})

const currentAmount = computed(() => (tab.value === 'daily' ? props.todayEarned : props.monthEarned))

const activeGoals = computed(() => {
  const base = (tab.value === 'daily' ? dynamicDailyDefaults.value : DEFAULT_MONTHLY_GOALS).map(g => ({ ...g, isCustom: false }))
  const custom = (tab.value === 'daily' ? props.customDaily : props.customMonthly).map((g, i) => ({
    ...g,
    icon: g.icon || '🌟',
    isCustom: true,
    customIndex: i
  }))
  return [...base, ...custom].sort((a, b) => a.amount - b.amount)
})

const latestUnlocked = computed(() => {
  const unlocked = activeGoals.value.filter(g => currentAmount.value >= g.amount)
  return unlocked.length ? unlocked[unlocked.length - 1] : null
})

const nextGoal = computed(() => activeGoals.value.find(g => currentAmount.value < g.amount) || null)

let initializedDaily = false
let lastDailyAmount = 0
watch(
  () => props.todayEarned,
  (val) => {
    if (!initializedDaily) {
      initializedDaily = true
      lastDailyAmount = val
      return
    }
    const allDaily = [...dynamicDailyDefaults.value, ...(props.customDaily || [])].sort((a, b) => a.amount - b.amount)
    for (const g of allDaily) {
      if (lastDailyAmount < g.amount && val >= g.amount) {
        emit('milestone-unlocked', g)
      }
    }
    lastDailyAmount = val
  }
)

function formatFen(val) {
  return (Math.round((Number(val || 0) + Number.EPSILON) * 100) / 100).toFixed(2)
}

function submitGoal() {
  const amt = Number(newAmount.value)
  const txt = newText.value.trim()
  if (!amt || amt <= 0 || !txt) return
  emit('add-goal', { mode: tab.value, item: { amount: amt, icon: '🌟', text: txt } })
  newAmount.value = ''
  newText.value = ''
}
</script>

<style scoped>
.motivation-dock {
  position: fixed;
  right: 18px;
  bottom: 18px;
  z-index: 35;
  max-width: calc(100vw - 36px);
}
.dock-collapsed {
  padding: 8px 14px;
  border-radius: 999px;
  display: inline-flex;
  align-items: center;
  gap: 8px;
  font-size: 12px;
  cursor: pointer;
  color: var(--text);
}
.dock-panel {
  width: 345px;
  max-width: 100%;
  padding: 14px 16px;
  display: grid;
  gap: 10px;
}
.dock-head {
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: 8px;
}
.dock-tabs {
  display: inline-flex;
  background: var(--soft-bg);
  padding: 3px;
  border-radius: 10px;
  border: 1px solid var(--border);
  gap: 3px;
}
.dock-tab {
  padding: 4px 10px;
  border: none;
  border-radius: 7px;
  background: transparent;
  color: var(--muted);
  font-size: 12px;
  font-weight: 700;
  cursor: pointer;
}
.dock-tab.active {
  background: linear-gradient(135deg, var(--accent), var(--secondary));
  color: #fff;
}
.achieve-box {
  font-size: 12px;
  padding: 8px 10px;
  border-radius: 10px;
  background: var(--soft-bg);
}
.achieve-unlocked {
  display: flex;
  align-items: center;
  gap: 6px;
  font-weight: 600;
}
.achieve-badge {
  background: linear-gradient(135deg, var(--accent), var(--secondary));
  color: #fff;
  padding: 2px 7px;
  border-radius: 999px;
  font-size: 10px;
  font-weight: 800;
  flex-shrink: 0;
}
.next-goal-box {
  padding: 8px 10px;
  border-radius: 10px;
  background: var(--soft-bg);
}
.goal-list-wrap {
  border-top: 1px solid var(--border);
  padding-top: 8px;
  display: grid;
  gap: 8px;
}
.goal-list {
  max-height: 155px;
  overflow-y: auto;
  display: grid;
  gap: 5px;
}
.goal-row {
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: 6px;
  font-size: 11px;
  opacity: 0.72;
}
.goal-row.done {
  opacity: 1;
  color: var(--accent);
  font-weight: 600;
}
.add-goal-row {
  display: flex;
  gap: 6px;
}
@media (max-width: 600px) {
  .motivation-dock {
    position: static;
    margin-top: 6px;
  }
  .dock-panel {
    width: 100%;
  }
}
</style>
