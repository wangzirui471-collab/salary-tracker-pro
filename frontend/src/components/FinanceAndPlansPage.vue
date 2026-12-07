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
            {{ budget.useLiveIncome ? `当前联动本月预计总收入 (${privacyMode ? '¥***' : `¥${formatFen(liveProjectedIncome)}`})` : '当前为自定义试算月收入' }}
          </button>
        </div>
      </div>

      <!-- 收入与存钱目标设置 -->
      <div class="form-grid" style="margin-bottom: 16px;">
        <div class="field">
          <label>本月计算收入（元）</label>
          <div v-if="privacyMode" class="input" style="font-weight: 700; color: var(--accent);">
            ¥***.**（防偷看隐私模式已隐藏）
          </div>
          <div v-else-if="budget.useLiveIncome" class="input" style="font-weight: 700; color: var(--accent);">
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
          <div v-if="privacyMode" class="input" style="font-weight: 700;">¥***.**</div>
          <input
            v-else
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
          <div class="kpi-label">本月算账收入<span v-if="monthExtraIncome > 0">（含外快）</span></div>
          <div class="kpi-val">{{ privacyMode ? '¥***.**' : `¥${formatFen(effectiveIncome)}` }}</div>
        </div>
        <div class="kpi-box">
          <div class="kpi-label">本月预计总开销<span v-if="monthExtraExpense > 0">（含随手记）</span></div>
          <div class="kpi-val" style="color: #fb923c;">{{ privacyMode ? '¥***.**' : `¥${formatFen(totalExpense)}` }}</div>
        </div>
        <div class="kpi-box">
          <div class="kpi-label">本月预计可存下</div>
          <div class="kpi-val" :style="{ color: projectedSaving >= 0 ? '#34d399' : '#f43f5e' }">
            {{ privacyMode ? '¥***.**' : `¥${formatFen(projectedSaving)}` }}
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
            {{ exp.icon }} {{ exp.name }} {{ privacyMode ? '¥***' : `¥${exp.amount}` }}
          </span>
          <span class="hint">
            <i class="dot" style="background: #34d399;"></i>
            💰 本月可存 {{ privacyMode ? '¥***' : `¥${formatFen(Math.max(0, projectedSaving))}` }}
          </span>
        </div>
      </div>

      <!-- 达标判定与庆祝按钮 -->
      <div class="status-banner" :class="{ achieved: isTargetAchieved }">
        <div>
          <strong v-if="isTargetAchieved">
            <template v-if="privacyMode">🎉 太棒了！本月储蓄目标已顺利达成（防偷看已隐藏金额）！</template>
            <template v-else>🎉 太棒了！本月预计可存 ¥{{ formatFen(projectedSaving) }}，已达成 ¥{{ formatFen(budget.targetMonthlySaving) }} 存钱计划！</template>
          </strong>
          <strong v-else>
            <template v-if="privacyMode">💪 本月存钱目标进度持续积累中（防偷看已隐藏金额）</template>
            <template v-else>💪 本月预计可存 ¥{{ formatFen(projectedSaving) }}，距离目标 ¥{{ formatFen(budget.targetMonthlySaving) }} 还差 ¥{{ formatFen(Math.max(0, budget.targetMonthlySaving - projectedSaving)) }}</template>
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
            <div v-if="privacyMode" class="input" style="width: 115px; text-align: center;">¥***</div>
            <input v-else type="number" step="50" min="0" class="input" style="width: 115px;" v-model.number="exp.amount" @change="$emit('save')" />
            <template v-if="confirmDeleteKey === 'exp_' + exp.id">
              <button class="btn btn-sm btn-danger" @click="removeExpense(idx); confirmDeleteKey = ''">确认删</button>
              <button class="btn btn-sm" @click="confirmDeleteKey = ''">取消</button>
            </template>
            <button v-else class="btn btn-sm btn-danger" @click="confirmDeleteKey = 'exp_' + exp.id">删</button>
          </div>
        </div>
      </div>

      <!-- 随手记一笔临时收支（奶茶、餐饮、电影、外快等） -->
      <div style="margin-top: 18px; border-top: 1px solid var(--border); padding-top: 16px;">
        <div class="section-head" style="margin-bottom: 10px;">
          <div>
            <strong style="font-size: 14px;">随手记一笔临时花销 / 外快（{{ currentMonthKey }}）</strong>
            <span class="hint" style="margin-left: 8px;">
              临时支出 {{ privacyMode ? '¥***' : `¥${formatFen(monthExtraExpense)}` }} · 临时外快 {{ privacyMode ? '¥***' : `¥${formatFen(monthExtraIncome)}` }}
            </span>
          </div>
        </div>

        <div class="quick-tx-bar">
          <select class="input" style="width: 112px;" v-model="newTx.type">
            <option value="expense">临时支出</option>
            <option value="income">外快收入</option>
          </select>
          <select class="input" style="width: 68px;" v-model="newTx.icon">
            <option value="☕">☕</option>
            <option value="🍔">🍔</option>
            <option value="🛍️">🛍️</option>
            <option value="🎬">🎬</option>
            <option value="🚗">🚗</option>
            <option value="🧧">🧧</option>
          </select>
          <input type="text" class="input" style="flex: 1; min-width: 120px;" v-model="newTx.note" placeholder="备注，如：买杯霸王茶姬 / 发小红包" @keyup.enter="addExtraTx" />
          <input type="number" step="1" min="0" class="input" style="width: 110px;" v-model.number="newTx.amount" placeholder="金额" @keyup.enter="addExtraTx" />
          <button class="btn btn-primary btn-sm" @click="addExtraTx">+ 记一笔</button>
        </div>

        <div v-if="monthExtraTxs.length" class="ledger-list" style="margin-top: 10px;">
          <div v-for="tx in monthExtraTxs" :key="tx.id" class="ledger-item">
            <div style="display: flex; align-items: center; gap: 8px; flex-wrap: wrap;">
              <span>{{ tx.icon }}</span>
              <span class="tag" :style="{ color: tx.type === 'income' ? '#34d399' : '#fb923c' }">
                {{ tx.type === 'income' ? '外快收入' : '临时支出' }}
              </span>
              <strong>{{ tx.note || '随手记账' }}</strong>
              <span class="hint">{{ tx.dateKey }}</span>
            </div>
            <div style="display: flex; align-items: center; gap: 10px;">
              <strong :style="{ color: tx.type === 'income' ? '#34d399' : '#fb923c', fontFamily: 'monospace' }">
                {{ tx.type === 'income' ? '+' : '-' }}¥{{ privacyMode ? '***' : formatFen(tx.amount) }}
              </strong>
              <button class="btn btn-sm btn-danger" @click="removeExtraTx(tx.id)">删</button>
            </div>
          </div>
        </div>
      </div>

      <!-- 每月有没有做到打卡账本 -->
      <div style="margin-top: 18px; border-top: 1px solid var(--border); padding-top: 16px;">
        <div class="section-head" style="margin-bottom: 10px;">
          <div>
            <strong style="font-size: 14px;">每月存钱达标打卡账本</strong>
            <span class="tag" style="margin-left: 8px;">已达标 {{ achievedMonthsCount }} / {{ ledgers.length }} 个月</span>
            <span class="tag" style="margin-left: 6px;">累计已存 {{ privacyMode ? '¥***' : `¥${formatFen(totalLedgerSaved)}` }}</span>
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
              <span v-if="privacyMode" class="hint">收入 ¥*** · 支出 ¥*** · 实际存下 <strong style="color: var(--accent);">¥***</strong>（目标 ¥***）</span>
              <span v-else class="hint">收入 ¥{{ formatFen(ld.income) }} · 支出 ¥{{ formatFen(ld.totalExpense) }} · 实际存下 <strong style="color: var(--accent);">¥{{ formatFen(ld.actualSaved) }}</strong>（目标 ¥{{ formatFen(ld.targetSaved) }}）</span>
            </div>
            <div style="display: flex; gap: 6px;">
              <template v-if="confirmDeleteKey === 'ld_' + ld.monthKey">
                <button class="btn btn-sm btn-danger" @click="removeLedger(idx); confirmDeleteKey = ''">确认删</button>
                <button class="btn btn-sm" @click="confirmDeleteKey = ''">取消</button>
              </template>
              <button v-else class="btn btn-sm btn-danger" @click="confirmDeleteKey = 'ld_' + ld.monthKey">删</button>
            </div>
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
        <div style="display: flex; gap: 8px; flex-wrap: wrap;">
          <button
            v-if="projectedSaving > 0 && pendingPlans.length > 0"
            class="btn btn-sm"
            @click="openSurplusAllocator"
          >
            ✨ 一键分配本月结余（{{ privacyMode ? '¥***' : `¥${Math.round(projectedSaving)}` }}）
          </button>
          <button class="btn btn-primary btn-sm" @click="showAddPlan = !showAddPlan">
            {{ showAddPlan ? '收起表单' : '+ 新建攒钱计划' }}
          </button>
        </div>
      </div>

      <!-- 月度结余一键分配面板 -->
      <div v-if="showAllocator" class="add-plan-box" style="border-color: var(--accent);">
        <div class="section-head" style="margin-bottom: 10px;">
          <div>
            <strong style="font-size: 14px;">💰 将本月预计结余存进你的心愿计划</strong>
            <div class="hint">
              本月可用结余约 {{ privacyMode ? '¥***' : `¥${Math.max(0, Math.round(projectedSaving))}` }}，可平均分摊或微调各计划分配金额
            </div>
          </div>
          <div style="display: flex; gap: 6px; flex-wrap: wrap;">
            <button class="btn btn-sm" @click="autoEvenAllocate">均分给未完成计划</button>
            <button class="btn btn-sm" @click="showAllocator = false">取消</button>
          </div>
        </div>
        <div style="display: grid; gap: 8px;">
          <div v-for="plan in pendingPlans" :key="'alloc-' + plan.id" style="display: flex; justify-content: space-between; align-items: center; gap: 10px; flex-wrap: wrap;">
            <span>{{ plan.icon || '🌟' }} <strong>{{ plan.name }}</strong> <span class="hint">（还差 {{ privacyMode ? '¥***' : `¥${formatFen(Math.max(0, plan.targetAmount - plan.savedAmount))}` }}）</span></span>
            <input type="number" step="50" min="0" class="input" style="width: 130px;" v-model.number="allocMap[plan.id]" />
          </div>
        </div>
        <div style="margin-top: 12px; display: flex; justify-content: space-between; align-items: center; flex-wrap: wrap; gap: 8px;">
          <span class="hint">本次合计存入：<strong style="color: var(--accent);">{{ privacyMode ? '¥***' : `¥${formatFen(totalAllocatedNow)}` }}</strong></span>
          <button class="btn btn-primary btn-sm" @click="commitSurplusAllocate">✓ 确认存入这些计划</button>
        </div>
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
                  <template v-else-if="privacyMode">
                    目标进度 {{ Math.min(100, (plan.savedAmount / Math.max(1, plan.targetAmount)) * 100).toFixed(1) }}% · 稳步攒钱中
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
            <div style="display: flex; gap: 4px; flex-shrink: 0;">
              <template v-if="confirmDeleteKey === 'plan_' + plan.id">
                <button class="btn btn-sm btn-danger" style="padding: 2px 7px;" @click="deletePlan(idx); confirmDeleteKey = ''">确认删</button>
                <button class="btn btn-sm" style="padding: 2px 7px;" @click="confirmDeleteKey = ''">取消</button>
              </template>
              <button v-else class="btn btn-sm btn-danger" style="padding: 2px 7px;" @click="confirmDeleteKey = 'plan_' + plan.id">删</button>
            </div>
          </div>

          <div>
            <div style="display: flex; justify-content: space-between; font-size: 13px; margin-bottom: 6px; font-family: monospace;">
              <span v-if="privacyMode">已攒 <strong style="color: var(--accent);">¥***</strong> / ¥***</span>
              <span v-else>已攒 <strong style="color: var(--accent);">¥{{ formatFen(plan.savedAmount) }}</strong> / ¥{{ formatFen(plan.targetAmount) }}</span>
              <strong>{{ Math.min(100, (plan.savedAmount / Math.max(1, plan.targetAmount)) * 100).toFixed(1) }}%</strong>
            </div>
            <div class="progress-bar" style="height: 11px;">
              <div class="progress-fill" :style="{ width: Math.min(100, (plan.savedAmount / Math.max(1, plan.targetAmount)) * 100) + '%' }"></div>
            </div>
          </div>

          <!-- 行内自定义修改金额 -->
          <div v-if="editingPlanId === plan.id" style="display: flex; gap: 6px; align-items: center; flex-wrap: wrap;">
            <input type="number" min="0" step="50" class="input" style="width: 120px; padding: 4px 8px; font-size: 12px;" v-model.number="editingPlanAmount" @keyup.enter="commitEditPlanAmount(plan)" />
            <button class="btn btn-primary btn-sm" @click="commitEditPlanAmount(plan)">✓ 确定</button>
            <button class="btn btn-sm" @click="editingPlanId = null">取消</button>
          </div>

          <div style="display: flex; flex-wrap: wrap; gap: 6px; align-items: center;">
            <button class="btn btn-sm" @click="depositPlan(plan, 100)">+¥100</button>
            <button class="btn btn-sm" @click="depositPlan(plan, 500)">+¥500</button>
            <button class="btn btn-sm" @click="depositPlan(plan, 1000)">+¥1000</button>
            <button class="btn btn-sm" :disabled="plan.savedAmount <= 0" @click="depositPlan(plan, -100)" title="手抖点多了可撤回100元">-¥100</button>
            <button class="btn btn-sm" @click="startEditPlanAmount(plan)" title="直接输入准确的已攒金额">✏️ 改金额</button>
            <button
              v-if="projectedSaving > 0"
              class="btn btn-sm"
              @click="depositPlan(plan, Math.round(projectedSaving))"
              title="按本月预计可存结余模拟存入"
            >
              +本月可存({{ privacyMode ? '¥***' : `¥${Math.round(projectedSaving)}` }})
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
  currentMonthKey: { type: String, required: true },
  privacyMode: { type: Boolean, default: false }
})

const emit = defineEmits(['save', 'celebrate'])

const budget = computed(() => props.config.budgetConfig)
const plans = computed(() => props.config.savingsPlans || [])
const pendingPlans = computed(() => plans.value.filter(p => Number(p.savedAmount || 0) < Number(p.targetAmount || 0)))
const ledgers = computed(() => props.config.monthlyLedgers || [])

const monthExtraTxs = computed(() =>
  (props.config.extraTransactions || []).filter(t => t.monthKey === props.currentMonthKey)
)
const monthExtraIncome = computed(() =>
  monthExtraTxs.value.filter(t => t.type === 'income').reduce((s, t) => s + Math.max(0, Number(t.amount || 0)), 0)
)
const monthExtraExpense = computed(() =>
  monthExtraTxs.value.filter(t => t.type !== 'income').reduce((s, t) => s + Math.max(0, Number(t.amount || 0)), 0)
)

const effectiveIncome = computed(() =>
  (budget.value.useLiveIncome ? Number(props.liveProjectedIncome || 0) : Number(budget.value.manualMonthlyIncome || 0)) + monthExtraIncome.value
)
const totalExpense = computed(() =>
  (budget.value.expenses || []).reduce((sum, e) => sum + Math.max(0, Number(e.amount || 0)), 0) + monthExtraExpense.value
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
const newTx = ref({ type: 'expense', icon: '☕', note: '', amount: '' })
const showAllocator = ref(false)
const allocMap = ref({})
const confirmDeleteKey = ref('')
const editingPlanId = ref(null)
const editingPlanAmount = ref(0)
const totalAllocatedNow = computed(() =>
  pendingPlans.value.reduce((sum, p) => sum + Math.max(0, Number(allocMap.value[p.id] || 0)), 0)
)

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
  plan.savedAmount = Math.max(0, Number(plan.savedAmount || 0) + Number(delta || 0))
  const isNowDone = plan.savedAmount >= plan.targetAmount
  if (isNowDone && (!wasDone || !plan.celebrated)) {
    plan.celebrated = true
    triggerPlanCelebrate(plan)
  } else if (!isNowDone) {
    plan.celebrated = false
  }
  emit('save')
}

function startEditPlanAmount(plan) {
  editingPlanId.value = plan.id
  editingPlanAmount.value = Number(plan.savedAmount || 0)
}

function commitEditPlanAmount(plan) {
  const nextVal = Math.max(0, Number(editingPlanAmount.value || 0))
  const wasDone = plan.savedAmount >= plan.targetAmount
  plan.savedAmount = nextVal
  const isNowDone = plan.savedAmount >= plan.targetAmount
  if (isNowDone && (!wasDone || !plan.celebrated)) {
    plan.celebrated = true
    triggerPlanCelebrate(plan)
  } else if (!isNowDone) {
    plan.celebrated = false
  }
  editingPlanId.value = null
  emit('save')
}

function addExtraTx() {
  const amt = Number(newTx.value.amount)
  if (!amt || amt <= 0) return
  if (!props.config.extraTransactions) props.config.extraTransactions = []
  const now = new Date()
  const dk = `${now.getFullYear()}-${String(now.getMonth() + 1).padStart(2, '0')}-${String(now.getDate()).padStart(2, '0')}`
  props.config.extraTransactions.unshift({
    id: 'tx_' + Date.now(),
    dateKey: dk,
    monthKey: props.currentMonthKey,
    type: newTx.value.type,
    icon: newTx.value.icon || '☕',
    note: (newTx.value.note || '').trim() || (newTx.value.type === 'income' ? '临时外快' : '随手支出'),
    amount: amt
  })
  newTx.value.note = ''
  newTx.value.amount = ''
  emit('save')
}

function removeExtraTx(id) {
  const list = props.config.extraTransactions || []
  const idx = list.findIndex(x => x.id === id)
  if (idx >= 0) {
    list.splice(idx, 1)
    emit('save')
  }
}

function autoEvenAllocate() {
  const surplus = Math.max(0, Math.round(projectedSaving.value))
  const list = pendingPlans.value
  const map = {}
  if (list.length > 0 && surplus > 0) {
    const each = Math.floor(surplus / list.length)
    let rem = surplus - each * list.length
    for (const p of list) {
      const gap = Math.max(0, Math.round(p.targetAmount - p.savedAmount))
      const add = Math.min(gap, each + (rem > 0 ? 1 : 0))
      if (rem > 0) rem--
      map[p.id] = add
    }
  }
  allocMap.value = map
}

function openSurplusAllocator() {
  showAllocator.value = !showAllocator.value
  if (showAllocator.value) autoEvenAllocate()
}

function commitSurplusAllocate() {
  let celebratedPlan = null
  for (const p of pendingPlans.value) {
    const add = Math.max(0, Number(allocMap.value[p.id] || 0))
    if (add <= 0) continue
    const wasDone = p.savedAmount >= p.targetAmount
    p.savedAmount = Number(p.savedAmount || 0) + add
    if (p.savedAmount >= p.targetAmount && (!wasDone || !p.celebrated)) {
      p.celebrated = true
      celebratedPlan = p
    }
  }
  showAllocator.value = false
  emit('save')
  if (celebratedPlan) triggerPlanCelebrate(celebratedPlan)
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
.quick-tx-bar {
  display: flex;
  flex-wrap: wrap;
  gap: 8px;
  align-items: center;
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
