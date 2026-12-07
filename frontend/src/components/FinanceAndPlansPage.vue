<template>
  <main style="display: grid; gap: 18px;">
    <!-- 板块 1：月度算账与储蓄达标系统 -->
    <section class="glass-card">
      <div class="section-head">
        <div>
          <div class="section-title">月度算账与存钱达标系统</div>
          <div class="hint">算清房租、交通、生活费后每月能存多少钱，追踪每个月有没有做到</div>
        </div>
        <div style="display: flex; gap: 8px; flex-wrap: wrap;">
          <button class="btn btn-primary btn-sm" @click="apply7kTemplate">一键填入月入7k经典模板</button>
          <button
            class="btn btn-sm"
            :class="{ 'btn-primary': !budget.useLiveIncome }"
            @click="toggleIncomeSource"
          >
            {{ budget.useLiveIncome ? `当前联动本月预计总收入 (¥${formatFen(liveProjectedIncome)})` : '当前为自定义试算月收入' }}
          </button>
        </div>
      </div>

      <!-- 收入与存钱目标设置 -->
      <div class="form-grid" style="margin-bottom: 16px;">
        <div class="field">
          <label>本月计算收入（元）</label>
          <div v-if="budget.useLiveIncome" class="input" style="font-weight: 700; color: var(--accent);">
            ¥{{ formatFen(effectiveIncome) }}（自动联动本月预计总收入）
          </div>
          <input
            v-else
            type="number"
            step="100"
            min="0"
            class="input"
            v-model.number="budget.manualMonthlyIncome"
            @change="$emit('save')"
          />
        </div>

        <div class="field">
          <label>本月计划存钱目标（元）</label>
          <input
            type="number"
            step="100"
            min="0"
            class="input"
            v-model.number="budget.targetMonthlySaving"
            @change="$emit('save')"
          />
        </div>
      </div>

      <!-- 算账核心指标卡 -->
      <div class="grid-4" style="margin-bottom: 14px;">
        <div class="kpi-box">
          <div class="kpi-label">本月算账收入</div>
          <div class="kpi-val">¥{{ formatFen(effectiveIncome) }}</div>
        </div>
        <div class="kpi-box">
          <div class="kpi-label">本月预计总开销</div>
          <div class="kpi-val" style="color: #fb923c;">¥{{ formatFen(totalExpense) }}</div>
        </div>
        <div class="kpi-box">
          <div class="kpi-label">本月预计可存下</div>
          <div class="kpi-val" :style="{ color: projectedSaving >= 0 ? '#34d399' : '#f43f5e' }">
            ¥{{ formatFen(projectedSaving) }}
          </div>
        </div>
        <div class="kpi-box">
          <div class="kpi-label">存钱目标达成率</div>
          <div class="kpi-val" :style="{ color: isTargetAchieved ? '#34d399' : 'var(--accent)' }">
            {{ savingRateText }}
          </div>
        </div>
      </div>

      <!-- 多彩分段收支结构可视化条 -->
      <div class="alloc-bar-wrap">
        <div class="alloc-bar">
          <div
            v-for="exp in budget.expenses"
            :key="exp.id"
            class="alloc-seg"
            :style="{
              width: barPct(exp.amount) + '%',
              background: exp.color || '#38bdf8'
            }"
            :title="`${exp.name}：¥${exp.amount}`"
          ></div>
          <div
            v-if="projectedSaving > 0"
            class="alloc-seg"
            :style="{ width: barPct(projectedSaving) + '%', background: '#34d399' }"
            :title="`可存下：¥${formatFen(projectedSaving)}`"
          ></div>
        </div>
        <div class="alloc-legend">
          <span v-for="exp in budget.expenses" :key="exp.id" class="hint">
            <i class="dot" :style="{ background: exp.color || '#38bdf8' }"></i>
            {{ exp.icon }} {{ exp.name }} ¥{{ exp.amount }}
          </span>
          <span class="hint">
            <i class="dot" style="background: #34d399;"></i>
            💰 本月可存 ¥{{ formatFen(Math.max(0, projectedSaving)) }}
          </span>
        </div>
      </div>

      <!-- 达标判定与庆祝按钮 -->
      <div class="status-banner" :class="{ achieved: isTargetAchieved }">
        <div>
          <strong v-if="isTargetAchieved">
            🎉 太棒了！本月预计可存 ¥{{ formatFen(projectedSaving) }}，已达成 ¥{{ formatFen(budget.targetMonthlySaving) }} 存钱计划！
          </strong>
          <strong v-else>
            💪 本月预计可存 ¥{{ formatFen(projectedSaving) }}，距离目标 ¥{{ formatFen(budget.targetMonthlySaving) }} 还差 ¥{{ formatFen(Math.max(0, budget.targetMonthlySaving - projectedSaving)) }}
          </strong>
          <div class="hint" style="margin-top: 2px;">你可以点击右侧按钮，把本月的账单状态正式记入“每月存钱打卡本”</div>
        </div>
        <div style="display: flex; gap: 8px; flex-wrap: wrap;">
          <button v-if="isTargetAchieved" class="btn btn-primary btn-sm" @click="celebrateMonthGoal">
            🎉 庆祝本月达标
          </button>
          <button class="btn btn-primary btn-sm" @click="recordCurrentMonthLedger">
            📝 记录 / 更新本月账单（{{ currentMonthKey }}）
          </button>
        </div>
      </div>

      <!-- 支出明细编辑 -->
      <div style="margin-top: 16px;">
        <div class="section-head" style="margin-bottom: 10px;">
          <strong style="font-size: 14px;">月度固定支出明细（可自由修改或添加）</strong>
          <button class="btn btn-sm" @click="addExpense">+ 添加支出项</button>
        </div>

        <div class="expense-grid">
          <div v-for="(exp, idx) in budget.expenses" :key="exp.id" class="expense-row">
            <input type="text" class="input" style="width: 52px; text-align: center;" v-model="exp.icon" @change="$emit('save')" />
            <input type="text" class="input" style="flex: 1;" v-model="exp.name" @change="$emit('save')" placeholder="项目名称" />
            <input type="number" step="50" min="0" class="input" style="width: 115px;" v-model.number="exp.amount" @change="$emit('save')" />
            <button class="btn btn-sm btn-danger" @click="removeExpense(idx)">删</button>
          </div>
        </div>
      </div>

      <!-- 每月有没有做到打卡账本 -->
      <div style="margin-top: 18px; border-top: 1px solid var(--border); padding-top: 16px;">
        <div class="section-head" style="margin-bottom: 10px;">
          <div>
            <strong style="font-size: 14px;">每月存钱达标打卡账本</strong>
            <span class="tag" style="margin-left: 8px;">已达标 {{ achievedMonthsCount }} / {{ ledgers.length }} 个月</span>
            <span class="tag" style="margin-left: 6px;">累计已存 ¥{{ formatFen(totalLedgerSaved) }}</span>
          </div>
        </div>

        <div v-if="ledgers.length === 0" class="hint" style="padding: 10px 0;">
          还没有归档的月份账单，点击上方「📝 记录 / 更新本月账单」即可记录本月有没有达成储蓄目标。
        </div>
        <div v-else class="ledger-list">
          <div v-for="(ld, idx) in ledgers" :key="ld.monthKey" class="ledger-item">
            <div style="display: flex; align-items: center; gap: 10px; flex-wrap: wrap;">
              <strong>{{ ld.monthKey }}</strong>
              <span class="tag" :style="{ background: ld.achieved ? 'rgba(52,211,153,0.22)' : 'rgba(244,63,94,0.18)', color: ld.achieved ? '#34d399' : '#fb7185' }">
                {{ ld.achieved ? '✓ 已做到' : '未达标' }}
              </span>
              <span class="hint">收入 ¥{{ formatFen(ld.income) }} · 支出 ¥{{ formatFen(ld.totalExpense) }} · 实际存下 <strong style="color: var(--accent);">¥{{ formatFen(ld.actualSaved) }}</strong>（目标 ¥{{ formatFen(ld.targetSaved) }}）</span>
            </div>
            <button class="btn btn-sm btn-danger" @click="removeLedger(idx)">删</button>
          </div>
        </div>
      </div>
    </section>

    <!-- 板块 2：大梦想攒钱计划（旅游、近视手术等） -->
    <section class="glass-card">
      <div class="section-head">
        <div>
          <div class="section-title">攒钱心愿计划（去欧洲旅游、做近视手术等）</div>
          <div class="hint">把大目标拆解成每一次存入，达成 100% 时立即送上治愈庆祝</div>
        </div>
        <button class="btn btn-primary btn-sm" @click="showAddPlan = !showAddPlan">
          {{ showAddPlan ? '收起表单' : '+ 新建攒钱计划' }}
        </button>
      </div>

      <!-- 新建计划表单 -->
      <div v-if="showAddPlan" class="add-plan-box">
        <div class="form-grid">
          <div class="field">
            <label>图标</label>
            <input type="text" class="input" v-model="newPlan.icon" placeholder="例如：✈️ / 👓 / 🏝️" />
          </div>
          <div class="field">
            <label>计划名称</label>
            <input type="text" class="input" v-model="newPlan.name" placeholder="例如：攒够1w去欧洲旅游" />
          </div>
          <div class="field">
            <label>目标金额（元）</label>
            <input type="number" step="100" min="1" class="input" v-model.number="newPlan.targetAmount" />
          </div>
          <div class="field">
            <label>目前已攒（元）</label>
            <input type="number" step="100" min="0" class="input" v-model.number="newPlan.savedAmount" />
          </div>
        </div>
        <div style="margin-top: 10px; display: flex; justify-content: flex-end;">
          <button class="btn btn-primary btn-sm" @click="createPlan">保存这个计划</button>
        </div>
      </div>

      <!-- 计划卡片网格 -->
      <div class="plan-grid">
        <div v-for="(plan, idx) in plans" :key="plan.id" class="plan-card" :class="{ done: plan.savedAmount >= plan.targetAmount }">
          <div style="display: flex; justify-content: space-between; align-items: start; gap: 8px;">
            <div style="display: flex; align-items: center; gap: 10px;">
              <span style="font-size: 30px;">{{ plan.icon || '🌟' }}</span>
              <div>
                <div style="font-weight: 800; font-size: 15px;">{{ plan.name }}</div>
                <div class="hint">
                  <template v-if="plan.savedAmount >= plan.targetAmount">
                    🏆 梦想目标已圆满达成！
                  </template>
                  <template v-else-if="projectedSaving > 0">
                    还差 ¥{{ formatFen(plan.targetAmount - plan.savedAmount) }} · 按月存 ¥{{ Math.round(projectedSaving) }} 约需 {{ Math.ceil((plan.targetAmount - plan.savedAmount) / projectedSaving) }} 个月
                  </template>
                  <template v-else>
                    还差 ¥{{ formatFen(plan.targetAmount - plan.savedAmount) }}
                  </template>
                </div>
              </div>
            </div>
            <button class="btn btn-sm btn-danger" style="padding: 2px 7px;" @click="deletePlan(idx)">删</button>
          </div>

          <div>
            <div style="display: flex; justify-content: space-between; font-size: 13px; margin-bottom: 6px; font-family: monospace;">
              <span>已攒 <strong style="color: var(--accent);">¥{{ formatFen(plan.savedAmount) }}</strong> / ¥{{ formatFen(plan.targetAmount) }}</span>
              <strong>{{ Math.min(100, (plan.savedAmount / Math.max(1, plan.targetAmount)) * 100).toFixed(1) }}%</strong>
            </div>
            <div class="progress-bar" style="height: 11px;">
              <div class="progress-fill" :style="{ width: Math.min(100, (plan.savedAmount / Math.max(1, plan.targetAmount)) * 100) + '%' }"></div>
            </div>
          </div>

          <div style="display: flex; flex-wrap: wrap; gap: 6px; align-items: center;">
            <button class="btn btn-sm" @click="depositPlan(plan, 100)">+¥100</button>
            <button class="btn btn-sm" @click="depositPlan(plan, 500)">+¥500</button>
            <button class="btn btn-sm" @click="depositPlan(plan, 1000)">+¥1000</button>
            <button
              v-if="projectedSaving > 0"
              class="btn btn-sm"
              @click="depositPlan(plan, Math.round(projectedSaving))"
              title="按本月预计可存结余模拟存入"
            >
              +本月可存(¥{{ Math.round(projectedSaving) }})
            </button>
            <button
              v-if="plan.savedAmount >= plan.targetAmount"
              class="btn btn-primary btn-sm"
              @click="triggerPlanCelebrate(plan)"
            >
              🎉 重温达成庆祝
            </button>
          </div>
        </div>
      </div>
    </section>
  </main>
</template>

<script setup>
import { ref, computed } from 'vue'

const props = defineProps({
  config: { type: Object, required: true },
  liveProjectedIncome: { type: Number, default: 0 },
  currentMonthKey: { type: String, required: true }
})

const emit = defineEmits(['save', 'celebrate'])

const budget = computed(() => props.config.budgetConfig)
const plans = computed(() => props.config.savingsPlans || [])
const ledgers = computed(() => props.config.monthlyLedgers || [])

const effectiveIncome = computed(() =>
  budget.value.useLiveIncome ? Number(props.liveProjectedIncome || 0) : Number(budget.value.manualMonthlyIncome || 0)
)
const totalExpense = computed(() =>
  (budget.value.expenses || []).reduce((sum, e) => sum + Math.max(0, Number(e.amount || 0)), 0)
)
const projectedSaving = computed(() => effectiveIncome.value - totalExpense.value)
const isTargetAchieved = computed(() => projectedSaving.value >= Number(budget.value.targetMonthlySaving || 0))
const savingRateText = computed(() => {
  const target = Number(budget.value.targetMonthlySaving || 0)
  if (target <= 0) return '100%'
  return `${Math.max(0, (projectedSaving.value / target) * 100).toFixed(1)}%`
})

const achievedMonthsCount = computed(() => ledgers.value.filter(l => l.achieved).length)
const totalLedgerSaved = computed(() => ledgers.value.reduce((s, l) => s + Number(l.actualSaved || 0), 0))

const showAddPlan = ref(false)
const newPlan = ref({ icon: '🏖️', name: '', targetAmount: 5000, savedAmount: 0 })

function formatFen(val) {
  return (Math.round((Number(val || 0) + Number.EPSILON) * 100) / 100).toFixed(2)
}

function barPct(val) {
  const base = Math.max(effectiveIncome.value, totalExpense.value, 1)
  return Math.max(0, (Number(val || 0) / base) * 100)
}

function toggleIncomeSource() {
  budget.value.useLiveIncome = !budget.value.useLiveIncome
  emit('save')
}

function apply7kTemplate() {
  budget.value.useLiveIncome = false
  budget.value.manualMonthlyIncome = 7000
  budget.value.targetMonthlySaving = 2500
  budget.value.expenses = [
    { id: 'exp_rent', name: '房租住宿', icon: '🏠', amount: 2000, color: '#38bdf8' },
    { id: 'exp_traffic', name: '交通出行', icon: '🚇', amount: 500, color: '#a78bfa' },
    { id: 'exp_life', name: '日常餐饮生活费', icon: '🍜', amount: 2000, color: '#fb923c' }
  ]
  emit('save')
}

function addExpense() {
  const palette = ['#38bdf8', '#a78bfa', '#fb923c', '#f472b6', '#facc15']
  budget.value.expenses.push({
    id: 'exp_' + Date.now(),
    name: '新增支出',
    icon: '💳',
    amount: 0,
    color: palette[budget.value.expenses.length % palette.length]
  })
  emit('save')
}

function removeExpense(idx) {
  budget.value.expenses.splice(idx, 1)
  emit('save')
}

function celebrateMonthGoal() {
  emit('celebrate', {
    icon: '💎',
    badgeText: '月度储蓄达标',
    title: `本月预计可存 ¥${formatFen(projectedSaving.value)}！`,
    subtitle: `成功达成 ¥${formatFen(budget.value.targetMonthlySaving)} 存钱目标`,
    quote: '你不仅扛住了打工的日常，还稳稳守住了自己的小金库。离理想生活又近了一大步！'
  })
}

function recordCurrentMonthLedger() {
  const item = {
    monthKey: props.currentMonthKey,
    income: Number(effectiveIncome.value.toFixed(2)),
    totalExpense: Number(totalExpense.value.toFixed(2)),
    actualSaved: Number(projectedSaving.value.toFixed(2)),
    targetSaved: Number(budget.value.targetMonthlySaving || 0),
    achieved: isTargetAchieved.value,
    note: ''
  }
  if (!props.config.monthlyLedgers) props.config.monthlyLedgers = []
  const idx = props.config.monthlyLedgers.findIndex(l => l.monthKey === props.currentMonthKey)
  if (idx >= 0) props.config.monthlyLedgers[idx] = item
  else props.config.monthlyLedgers.unshift(item)
  emit('save')
  if (item.achieved) {
    celebrateMonthGoal()
  }
}

function removeLedger(idx) {
  props.config.monthlyLedgers.splice(idx, 1)
  emit('save')
}

function createPlan() {
  const name = newPlan.value.name.trim()
  const target = Number(newPlan.value.targetAmount)
  if (!name || !target || target <= 0) return
  if (!props.config.savingsPlans) props.config.savingsPlans = []
  const saved = Math.max(0, Number(newPlan.value.savedAmount || 0))
  const plan = {
    id: 'plan_' + Date.now(),
    name,
    icon: newPlan.value.icon || '🌟',
    targetAmount: target,
    savedAmount: saved,
    celebrated: saved >= target
  }
  props.config.savingsPlans.push(plan)
  newPlan.value = { icon: '🏖️', name: '', targetAmount: 5000, savedAmount: 0 }
  showAddPlan.value = false
  emit('save')
  if (saved >= target) triggerPlanCelebrate(plan)
}

function deletePlan(idx) {
  props.config.savingsPlans.splice(idx, 1)
  emit('save')
}

function triggerPlanCelebrate(plan) {
  emit('celebrate', {
    icon: plan.icon || '🏆',
    badgeText: '梦想计划达成',
    title: `「${plan.name}」攒满啦！`,
    subtitle: `目标金额 ¥${formatFen(plan.targetAmount)} 已 100% 完成`,
    quote: '曾经写下的愿望，今天终于被自己亲手实现！所有的加班与早起，此刻都闪闪发光 ✨'
  })
}

function depositPlan(plan, delta) {
  const wasDone = plan.savedAmount >= plan.targetAmount
  plan.savedAmount = Number(plan.savedAmount || 0) + Number(delta || 0)
  const isNowDone = plan.savedAmount >= plan.targetAmount
  if (isNowDone && (!wasDone || !plan.celebrated)) {
    plan.celebrated = true
    triggerPlanCelebrate(plan)
  }
  emit('save')
}
</script>

<style scoped>
.alloc-bar-wrap {
  display: grid;
  gap: 8px;
  margin-bottom: 14px;
}
.alloc-bar {
  height: 14px;
  border-radius: 999px;
  overflow: hidden;
  display: flex;
  background: var(--soft-bg);
}
.alloc-seg {
  height: 100%;
  transition: width 0.25s ease;
}
.alloc-legend {
  display: flex;
  flex-wrap: wrap;
  gap: 12px;
}
.dot {
  width: 9px;
  height: 9px;
  border-radius: 50%;
  display: inline-block;
  margin-right: 4px;
}
.status-banner {
  padding: 13px 16px;
  border-radius: 14px;
  background: var(--soft-bg);
  border: 1px solid var(--border);
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: 12px;
  flex-wrap: wrap;
}
.status-banner.achieved {
  border-color: #34d399;
  background: rgba(52, 211, 153, 0.14);
}
.expense-grid {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(300px, 1fr));
  gap: 10px;
}
.expense-row {
  display: flex;
  align-items: center;
  gap: 8px;
}
.ledger-list {
  display: grid;
  gap: 8px;
}
.ledger-item {
  display: flex;
  justify-content: space-between;
  align-items: center;
  gap: 10px;
  padding: 10px 12px;
  border-radius: 12px;
  background: var(--soft-bg);
  border: 1px solid var(--border);
}
.add-plan-box {
  padding: 14px;
  border-radius: 14px;
  background: var(--soft-bg);
  border: 1px solid var(--border);
  margin-bottom: 14px;
}
.plan-grid {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(320px, 1fr));
  gap: 14px;
}
.plan-card {
  padding: 16px;
  border-radius: 16px;
  background: var(--soft-bg);
  border: 1px solid var(--border);
  display: grid;
  gap: 12px;
}
.plan-card.done {
  border-color: #fbbf24;
  box-shadow: 0 0 22px rgba(251, 191, 36, 0.16);
}
</style>
