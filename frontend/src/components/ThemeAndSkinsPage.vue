<template>
  <main class="page-stack">
    <!-- 顶部新增：高定一键主题套装（线条小狗 / 科技炫酷 / 森系自然 / 晴空自然 / 全息科技 / 奶娃暖橙） -->
    <section class="glass-card">
      <div class="section-head">
        <div>
          <div class="section-title">✨ 高定精选主题套装（一键换配色 + 配套壁纸）</div>
          <div class="hint">为你精心搭配了线条小狗软萌、科技炫酷机甲、森系/晴空自然风、全息科技与奶娃暖橙，点一下整套生效</div>
        </div>
        <span class="tag">当前风格：{{ currentStyle.name }}</span>
      </div>

      <div class="featured-preset-grid">
        <button
          v-for="preset in featuredStyles"
          :key="preset.id"
          class="featured-preset-card"
          :class="{ active: skinConfig.styleId === preset.id && skinConfig.skinId === preset.recommendedSkinId }"
          :style="{
            background: `linear-gradient(135deg, rgba(${preset.cardBg}, 0.92), rgba(${preset.cardBg}, 0.72))`,
            color: preset.text,
            borderColor: skinConfig.styleId === preset.id ? preset.accent : preset.border
          }"
          @click="$emit('apply-preset-theme', preset)"
        >
          <span class="featured-preset-icon" :style="{ background: `linear-gradient(135deg, ${preset.accent}, ${preset.secondary})` }">
            {{ preset.badgeIcon || '✨' }}
          </span>
          <div class="featured-preset-meta">
            <div class="featured-preset-name">{{ preset.name }}</div>
            <div class="featured-preset-tag">{{ preset.tag }}</div>
          </div>
        </button>
      </div>
    </section>

    <!-- 全部 30 种界面视觉风格 -->
    <section class="glass-card">
      <div class="section-head">
        <div>
          <div class="section-title">界面视觉风格（共 {{ styles.length }} 种风格自由配）</div>
          <div class="hint">支持单独调整卡片配色材质，不影响当前已选背景壁纸</div>
        </div>
        <div class="btn-row">
          <a href="./logo.svg" download="salary-tracker-logo.svg" class="btn btn-sm link-btn">
            <BrandLogo :size="16" :accent-color="currentStyle.accent" :secondary-color="currentStyle.secondary" :animated="false" />
            下载专属标志
          </a>
          <span class="tag">当前：{{ currentStyle.name }}</span>
        </div>
      </div>

      <div class="style-grid">
        <div
          v-for="st in styles"
          :key="st.id"
          class="style-chip"
          :class="{ active: skinConfig.styleId === st.id }"
          :style="{ background: `rgb(${st.cardBg})`, color: st.text, borderColor: skinConfig.styleId === st.id ? st.accent : st.border }"
          @click="$emit('select-style', st.id)"
        >
          <span class="style-dot" :style="{ background: `linear-gradient(135deg, ${st.accent}, ${st.secondary})` }"></span>
          <div>
            <div class="style-name">{{ st.name }}</div>
            <div class="style-tag">{{ st.tag }}</div>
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
        <div class="btn-row">
          <input ref="localFileInput" type="file" accept="image/*" multiple style="display: none;" @change="$emit('upload-local', $event)" />
          <button class="btn btn-primary btn-sm" @click="localFileInput?.click()">📁 上传本地图片</button>
          <button
            v-if="customWallpapersMerged.length"
            class="btn btn-sm"
            :class="{ 'btn-primary': skinConfig.skinId === 'custom_user' }"
            @click="$emit('select-skin', 'custom_user')"
          >
            轮播我的壁纸 ({{ customWallpapersMerged.length }}张)
          </button>
        </div>
      </div>

      <div class="custom-url-row">
        <input
          type="text"
          class="input url-input-main"
          :value="newWallpaperUrl"
          @input="$emit('update:newWallpaperUrl', $event.target.value)"
          placeholder="粘贴图片直链（例如：https://.../my-wallpaper.jpg）"
        />
        <input
          type="text"
          class="input url-input-name"
          :value="newWallpaperName"
          @input="$emit('update:newWallpaperName', $event.target.value)"
          placeholder="起个名字（可选）"
        />
        <button class="btn btn-primary btn-sm" @click="$emit('add-custom-url')">🔗 接入网址壁纸</button>
      </div>
      <div v-if="customWpTip" class="hint custom-tip-text">{{ customWpTip }}</div>

      <div v-if="customWallpapersMerged.length === 0" class="hint">
        暂无自定义壁纸，点击上方「📁 上传本地图片」或输入网络图片链接即可添加。
      </div>
      <div v-else class="wp-preview-row">
        <div v-for="(item, idx) in customWallpapersMerged" :key="item.id" class="custom-wp-item">
          <div
            class="wp-thumb"
            :class="{ active: skinConfig.skinId === 'custom_user' && currentWallpaperIndex === idx }"
            :style="{ backgroundImage: `url('${item.src}')` }"
            @click="$emit('use-custom', idx)"
          ></div>
          <div class="custom-wp-foot">
            <span class="hint custom-wp-name">{{ item.name }}</span>
            <button class="btn btn-sm btn-danger mini-del-btn" @click="$emit('remove-custom', item)">删</button>
          </div>
        </div>
      </div>
    </section>

    <!-- 高清精选壁纸库与轻量缩略图墙 -->
    <section class="glass-card">
      <div class="section-head">
        <div>
          <div class="section-title">高审美 4K 精选壁纸库与通透度调节（共 {{ skins.length }} 套专题）</div>
          <div class="hint">卡片缩略图已开启轻量化压缩加速加载；选中小图可放大为全屏高清背景</div>
        </div>
        <div class="wp-controls-row">
          <label class="hint check-label">
            <input type="checkbox" v-model="skinConfig.carouselEnabled" @change="$emit('save')" />
            自动轮播
          </label>
          <select
            v-if="skinConfig.carouselEnabled"
            class="input interval-select"
            v-model.number="skinConfig.carouselIntervalSec"
            @change="$emit('save')"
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
          <label class="hint range-label">
            背景压暗 {{ Math.round((skinConfig.bgOverlayOpacity ?? 0) * 100) }}%
            <input type="range" min="0" max="0.6" step="0.05" v-model.number="skinConfig.bgOverlayOpacity" @change="$emit('save')" />
          </label>
          <label class="hint range-label">
            卡片浓度 {{ Math.round((skinConfig.cardOpacity ?? 0.44) * 100) }}%
            <input type="range" min="0.20" max="0.88" step="0.02" v-model.number="skinConfig.cardOpacity" @change="$emit('save')" />
          </label>
          <button class="btn btn-sm" @click="$emit('prev-wallpaper')">◀ 上一张</button>
          <button class="btn btn-sm" @click="$emit('next-wallpaper')">下一张 ▶</button>
        </div>
      </div>

      <div class="skin-filter-bar">
        <button class="skin-filter-pill" :class="{ active: skinCategoryFilter === 'all' }" @click="skinCategoryFilter = 'all'">
          全部 ({{ skins.length }})
        </button>
        <button
          class="skin-filter-pill"
          :class="{ active: skinCategoryFilter === 'favorites' || skinConfig.skinId === 'favorite_user' }"
          @click="skinCategoryFilter = 'favorites'"
        >
          ❤️ 我的收藏 ({{ favoriteWallpapersList.length }})
        </button>
        <button class="skin-filter-pill" :class="{ active: skinCategoryFilter === 'beauty' }" @click="skinCategoryFilter = 'beauty'">
          💃 绝美美女 ({{ beautySkins.length }})
        </button>
        <button class="skin-filter-pill" :class="{ active: skinCategoryFilter === 'featured' }" @click="skinCategoryFilter = 'featured'">
          🌟 精选专题 ({{ featuredSkins.length }})
        </button>
        <button class="skin-filter-pill" :class="{ active: skinCategoryFilter === 'anime_hot' }" @click="skinCategoryFilter = 'anime_hot'">
          🔥 爆款动漫与国漫 ({{ hotAnimeSkins.length }})
        </button>
        <button class="skin-filter-pill" :class="{ active: skinCategoryFilter === 'marvel' }" @click="skinCategoryFilter = 'marvel'">
          ⚡ 复仇者联盟 ({{ marvelSkins.length }})
        </button>
        <button class="skin-filter-pill" :class="{ active: skinCategoryFilter === 'classic_cute' }" @click="skinCategoryFilter = 'classic_cute'">
          🎨 全球高赞与萌宠 ({{ classicCuteSkins.length }})
        </button>
      </div>

      <!-- 收藏夹视图 -->
      <div v-if="skinCategoryFilter === 'favorites'" class="favorites-box">
        <div class="favorites-head">
          <div class="hint">
            ❤️ 已收藏 <strong>{{ favoriteWallpapersList.length }}</strong> 张精选壁纸，可随时开启“只播我的收藏”专属混播
          </div>
          <button
            v-if="favoriteWallpapersList.length"
            class="btn btn-sm"
            :class="{ 'btn-primary': skinConfig.skinId === 'favorite_user' }"
            @click="$emit('select-skin', 'favorite_user')"
          >
            {{ skinConfig.skinId === 'favorite_user' ? '✓ 正在播放我的收藏夹' : '▶ 只播我的收藏壁纸' }}
          </button>
        </div>
        <div v-if="favoriteWallpapersList.length" class="wp-preview-row">
          <div
            v-for="(wp, i) in favoriteWallpapersList"
            :key="`fav_${wp}`"
            class="wp-thumb"
            :class="{ active: skinConfig.skinId === 'favorite_user' && currentWallpaperIndex === i }"
            :style="{ backgroundImage: `url('${resolveThumbForUrl(wp)}')` }"
            @click="$emit('pick-favorite', i)"
          >
            <button class="wp-fav-btn is-fav" title="取消收藏" @click.stop="$emit('toggle-favorite', wp)">❤️</button>
          </div>
        </div>
        <div v-else class="hint favorites-empty">
          还没有收藏任何壁纸哦～在下方壁纸预览缩略图右上角点击 🤍，就能把心仪壁纸收进专属收藏夹！
        </div>
      </div>

      <!-- 置顶免滚动：当前专题单张预览墙 -->
      <div
        v-if="skinCategoryFilter !== 'favorites' && currentWallpapers.length && skinConfig.skinId !== 'custom_user' && skinConfig.skinId !== 'favorite_user'"
        class="current-preview-wall"
      >
        <div class="hint">
          当前专题「{{ currentSkin?.name }}」第 {{ currentWallpaperIndex + 1 }} / {{ currentWallpapers.length }} 张（点击固定选用，右上角点 🤍 收藏）：
        </div>
        <div class="wp-preview-row">
          <div
            v-for="(wp, i) in currentWallpapers"
            :key="wp"
            class="wp-thumb"
            :class="{ active: currentWallpaperIndex === i }"
            :style="{ backgroundImage: `url('${currentThumbnails[i] || wp}')` }"
            @click="$emit('pick-wallpaper', i)"
          >
            <button
              class="wp-fav-btn"
              :class="{ 'is-fav': isFav(wp) }"
              :title="isFav(wp) ? '移出我的收藏' : '加入我的收藏'"
              @click.stop="$emit('toggle-favorite', wp)"
            >{{ isFav(wp) ? '❤️' : '🤍' }}</button>
          </div>
        </div>
      </div>

      <!-- 专题分类展示（循环渲染消除 5 倍重复模板） -->
      <div v-for="sec in visibleSections" :key="sec.key" class="skin-section-group">
        <div class="section-title skin-group-title">{{ sec.title }}</div>
        <div class="skin-grid">
          <div
            v-for="skin in sec.items"
            :key="skin.id"
            class="skin-card"
            :class="{ active: skinConfig.skinId === skin.id }"
            @click="$emit('select-skin', skin.id)"
          >
            <div class="skin-thumb" :style="{ backgroundImage: getCoverThumb(skin) ? `url('${getCoverThumb(skin)}')` : 'none' }">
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
        <div class="btn-row">
          <button class="btn btn-primary btn-sm" @click="$emit('copy-desktop-url')">
            {{ desktopUrlCopied ? '✓ 已复制桌面网址' : '📋 复制桌面纯净模式网址' }}
          </button>
          <button v-if="!desktopMode" class="btn btn-sm" @click="$emit('enter-desktop-mode')">🖥️ 立即预览桌面模式</button>
        </div>
      </div>

      <div v-if="isWinAppMode" class="winapp-control-panel">
        <div class="winapp-control-head">
          <span class="winapp-control-title">✨ 桌面客户端联动控制（已连接本机桌面程序）</span>
          <div class="btn-row">
            <button
              class="btn btn-sm"
              :class="{ 'btn-primary': winAppStatus.windowMode === 'wallpaper_layer' }"
              @click="$emit('winapp-cmd', 'setWindowMode', 'wallpaper_layer')"
            >🖼️ 纯壁纸底层（桌面图标可点·推荐）</button>
            <button
              class="btn btn-sm"
              :class="{ 'btn-primary': winAppStatus.windowMode === 'normal_window' }"
              @click="$emit('winapp-cmd', 'setWindowMode', 'normal_window')"
            >独立标准窗口</button>
            <button
              class="btn btn-sm"
              :class="{ 'btn-primary': winAppStatus.windowMode === 'desktop_interactive' }"
              @click="$emit('winapp-cmd', 'setWindowMode', 'desktop_interactive')"
            >桌面铺满交互</button>
            <button
              class="btn btn-sm"
              :class="{ 'btn-primary': winAppStatus.showTaskbarWidget }"
              @click="$emit('winapp-cmd', 'toggleTaskbarWidget', !winAppStatus.showTaskbarWidget)"
            >{{ winAppStatus.showTaskbarWidget ? '✓ 底部任务栏小条已开启' : '开启任务栏小条' }}</button>
            <button
              class="btn btn-sm"
              :class="{ 'btn-primary': winAppStatus.autoStart }"
              @click="$emit('winapp-cmd', 'toggleAutoStart', !winAppStatus.autoStart)"
            >{{ winAppStatus.autoStart ? '✓ 开机自启已开启' : '开启开机自启' }}</button>
          </div>
        </div>
        <div class="hint winapp-control-tip">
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
</template>

<script setup>
import { ref, computed } from 'vue'
import BrandLogo from './BrandLogo.vue'

const props = defineProps({
  styles: { type: Array, required: true },
  skins: { type: Array, required: true },
  currentStyle: { type: Object, required: true },
  currentSkin: { type: Object, default: null },
  currentWallpapers: { type: Array, default: () => [] },
  currentThumbnails: { type: Array, default: () => [] },
  currentWallpaperIndex: { type: Number, default: 0 },
  customWallpapersMerged: { type: Array, default: () => [] },
  customWpTip: { type: String, default: '' },
  newWallpaperUrl: { type: String, default: '' },
  newWallpaperName: { type: String, default: '' },
  skinConfig: { type: Object, required: true },
  isWinAppMode: { type: Boolean, default: false },
  winAppStatus: { type: Object, required: true },
  desktopMode: { type: Boolean, default: false },
  desktopUrlCopied: { type: Boolean, default: false }
})

defineEmits([
  'apply-preset-theme',
  'select-style',
  'select-skin',
  'upload-local',
  'add-custom-url',
  'use-custom',
  'remove-custom',
  'pick-wallpaper',
  'pick-favorite',
  'toggle-favorite',
  'prev-wallpaper',
  'next-wallpaper',
  'save',
  'copy-desktop-url',
  'enter-desktop-mode',
  'winapp-cmd',
  'update:newWallpaperUrl',
  'update:newWallpaperName'
])

const localFileInput = ref(null)
const skinCategoryFilter = ref('all')

const featuredStyles = computed(() => props.styles.filter(s => s.featured))
const beautySkins = computed(() => props.skins.filter(s => s.group === 'beauty'))
const featuredSkins = computed(() => props.skins.filter(s => s.group === 'featured'))
const hotAnimeSkins = computed(() => props.skins.filter(s => s.group === 'anime_hot'))
const marvelSkins = computed(() => props.skins.filter(s => s.group === 'marvel'))
const classicCuteSkins = computed(() => props.skins.filter(s => s.group === 'global' || s.group === 'cute'))

const favoriteWallpapersList = computed(() => {
  const arr = props.skinConfig?.favoriteWallpapers
  return Array.isArray(arr) ? arr : []
})

const thumbLookupMap = computed(() => {
  const map = new Map()
  for (const s of props.skins) {
    const wps = s.wallpapers || []
    const ths = s.thumbs || []
    for (let i = 0; i < wps.length; i++) {
      if (ths[i]) map.set(wps[i], ths[i])
    }
  }
  return map
})

function resolveThumbForUrl(url) {
  return thumbLookupMap.value.get(url) || url
}

function getCoverThumb(skin) {
  if (skin.thumbs && skin.thumbs.length) return skin.thumbs[0]
  if (skin.wallpapers && skin.wallpapers.length) return skin.wallpapers[0]
  return ''
}

function isFav(wp) {
  return favoriteWallpapersList.value.includes(wp)
}

const allSections = computed(() => [
  { key: 'beauty', title: '💃 绝美美女专题：全风格轮播 · 性感 · 可爱 · 御姐 · 国风', items: beautySkins.value },
  { key: 'featured', title: '🌟 热门精选专题：超跑 · 风景 · 旅游 · 经典', items: featuredSkins.value },
  { key: 'anime_hot', title: '🔥 爆款国漫与热血动漫（斗破苍穹 · 鬼灭之刃 · 海贼王等）', items: hotAnimeSkins.value },
  { key: 'marvel', title: '⚡ 复仇者联盟 · 漫威史诗大片（全面换新）', items: marvelSkins.value },
  { key: 'classic_cute', title: '🎨 全球高赞经典榜与治愈萌宠', items: classicCuteSkins.value }
])

const visibleSections = computed(() => {
  if (skinCategoryFilter.value === 'all') return allSections.value
  return allSections.value.filter(s => s.key === skinCategoryFilter.value)
})
</script>
