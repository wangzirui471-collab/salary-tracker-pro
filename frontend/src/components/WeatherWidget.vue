<template>
  <div class="weather-wrap">
    <!-- 放在签到徽章正上方的紧凑天气条 -->
    <button class="weather-pill" @click="openPicker" :title="'点击切换中国城市 · 更新于 ' + (weather?.timeText || '')">
      <span class="weather-city">📍 {{ city }}</span>
      <span class="weather-sep">·</span>
      <span v-if="weather" class="weather-desc">
        {{ weather.icon }} {{ weather.label }} <strong>{{ weather.temp }}°C</strong>
        <span class="weather-range" v-if="weather.minTemp !== null">（{{ weather.minTemp }}~{{ weather.maxTemp }}°）</span>
      </span>
      <span v-else-if="loading" class="weather-desc">获取天气中...</span>
      <span v-else class="weather-desc">点击选择城市</span>
      <span class="weather-switch">切换 ▾</span>
    </button>

    <!-- 中国城市选择弹窗（使用 Teleport 挂载到 body，避免受顶部导航栏 backdrop-filter 包含块裁剪） -->
    <Teleport to="body">
      <div v-if="showModal" class="modal-mask" :style="themeVars" @click.self="showModal = false">
      <div class="modal-box city-modal">
        <div style="display: flex; justify-content: space-between; align-items: center; gap: 8px;">
          <h3 style="font-size: 17px;">选择中国城市天气</h3>
          <div style="display: flex; gap: 6px; align-items: center;">
            <span v-if="lastUpdatedStr" class="hint">更新于 {{ lastUpdatedStr }}</span>
            <button class="btn btn-sm" @click="fetchWeather" :disabled="loading">{{ loading ? '刷新中...' : '🔄 立即刷新' }}</button>
            <button class="btn btn-sm" @click="showModal = false">关闭</button>
          </div>
        </div>

        <div style="display: flex; gap: 8px;">
          <input
            type="text"
            class="input"
            v-model="searchQuery"
            placeholder="输入任意中国城市中文名，例如：珠海、丽江、延吉..."
            @keyup.enter="searchCityOnline"
          />
          <button class="btn btn-primary" style="white-space: nowrap;" @click="searchCityOnline" :disabled="searching">
            {{ searching ? '搜索中...' : '搜索城市' }}
          </button>
        </div>

        <!-- 在线搜索结果 -->
        <div v-if="searchResults.length" style="text-align: left;">
          <div class="hint" style="margin-bottom: 6px;">搜索结果（点击切换）：</div>
          <div class="city-grid">
            <button
              v-for="(item, idx) in searchResults"
              :key="idx"
              class="city-chip"
              @click="pickCity(item)"
            >
              {{ item.name }}<span v-if="item.admin1" style="opacity: 0.7; font-size: 11px;"> · {{ item.admin1 }}</span>
            </button>
          </div>
        </div>
        <div v-else-if="searchError" class="hint" style="color: #f43f5e;">{{ searchError }}</div>

        <div style="text-align: left;">
          <div class="hint" style="margin-bottom: 8px;">常用中国城市（当前：{{ city }}）：</div>
          <div class="city-grid">
            <button
              v-for="c in CHINA_CITIES"
              :key="c.name"
              class="city-chip"
              :class="{ active: c.name === city }"
              @click="pickCity(c)"
            >
              {{ c.name }}
            </button>
          </div>
        </div>
      </div>
      </div>
    </Teleport>
  </div>
</template>

<script setup>
import { ref, watch, onMounted, onUnmounted } from 'vue'

const props = defineProps({
  city: { type: String, default: '北京' },
  lat: { type: Number, default: 39.9042 },
  lon: { type: Number, default: 116.4074 },
  themeVars: { type: Object, default: () => ({}) }
})

const emit = defineEmits(['update-city'])

const CHINA_CITIES = [
  { name: '北京', lat: 39.9042, lon: 116.4074 },
  { name: '上海', lat: 31.2304, lon: 121.4737 },
  { name: '广州', lat: 23.1291, lon: 113.2644 },
  { name: '深圳', lat: 22.5431, lon: 114.0579 },
  { name: '杭州', lat: 30.2741, lon: 120.1551 },
  { name: '成都', lat: 30.5728, lon: 104.0668 },
  { name: '重庆', lat: 29.5630, lon: 106.5516 },
  { name: '武汉', lat: 30.5928, lon: 114.3055 },
  { name: '西安', lat: 34.3416, lon: 108.9398 },
  { name: '南京', lat: 32.0603, lon: 118.7969 },
  { name: '苏州', lat: 31.2989, lon: 120.5853 },
  { name: '天津', lat: 39.3434, lon: 117.3616 },
  { name: '长沙', lat: 28.2282, lon: 112.9388 },
  { name: '郑州', lat: 34.7466, lon: 113.6253 },
  { name: '青岛', lat: 36.0671, lon: 120.3826 },
  { name: '厦门', lat: 24.4798, lon: 118.0894 },
  { name: '大连', lat: 38.9140, lon: 121.6147 },
  { name: '沈阳', lat: 41.8057, lon: 123.4315 },
  { name: '哈尔滨', lat: 45.8038, lon: 126.5349 },
  { name: '济南', lat: 36.6512, lon: 117.1201 },
  { name: '福州', lat: 26.0745, lon: 119.2965 },
  { name: '合肥', lat: 31.8206, lon: 117.2272 },
  { name: '昆明', lat: 24.8801, lon: 102.8329 },
  { name: '南宁', lat: 22.8170, lon: 108.3665 },
  { name: '贵阳', lat: 26.6470, lon: 106.6302 },
  { name: '南昌', lat: 28.6829, lon: 115.8582 },
  { name: '太原', lat: 37.8706, lon: 112.5489 },
  { name: '石家庄', lat: 38.0428, lon: 114.5149 },
  { name: '长春', lat: 43.8171, lon: 125.3235 },
  { name: '海口', lat: 20.0440, lon: 110.1983 },
  { name: '拉萨', lat: 29.6500, lon: 91.1000 },
  { name: '乌鲁木齐', lat: 43.8256, lon: 87.6168 },
  { name: '宁波', lat: 29.8683, lon: 121.5440 },
  { name: '无锡', lat: 31.4912, lon: 120.3119 },
  { name: '东莞', lat: 23.0207, lon: 113.7518 },
  { name: '香港', lat: 22.3193, lon: 114.1694 },
  { name: '澳门', lat: 22.1987, lon: 113.5439 },
  { name: '台北', lat: 25.0330, lon: 121.5654 }
]

const weather = ref(null)
const loading = ref(false)
const showModal = ref(false)
const searchQuery = ref('')
const searching = ref(false)
const searchResults = ref([])
const searchError = ref('')
const lastUpdatedStr = ref('')
let weatherTimer = null

function mapWeatherCode(code) {
  if (code === 0) return { icon: '☀️', label: '晴' }
  if (code === 1 || code === 2) return { icon: '⛅', label: '多云' }
  if (code === 3) return { icon: '☁️', label: '阴' }
  if (code === 45 || code === 48) return { icon: '🌫️', label: '有雾' }
  if (code >= 51 && code <= 57) return { icon: '🌦️', label: '毛毛雨' }
  if (code >= 61 && code <= 67) return { icon: '🌧️', label: '雨' }
  if (code >= 71 && code <= 77) return { icon: '❄️', label: '雪' }
  if (code >= 80 && code <= 82) return { icon: '🌦️', label: '阵雨' }
  if (code >= 85 && code <= 86) return { icon: '🌨️', label: '阵雪' }
  if (code >= 95) return { icon: '⛈️', label: '雷阵雨' }
  return { icon: '🌤️', label: '晴好' }
}

const WEATHER_CACHE_PREFIX = 'salary_weather_cache_v1_'

function getCacheKey(lat, lon) {
  return `${WEATHER_CACHE_PREFIX}${Number(lat).toFixed(2)}_${Number(lon).toFixed(2)}`
}

function loadCachedWeather() {
  try {
    const raw = localStorage.getItem(getCacheKey(props.lat, props.lon))
    if (!raw) return
    const cached = JSON.parse(raw)
    if (cached?.data && typeof cached.data.temp === 'number') {
      weather.value = cached.data
      lastUpdatedStr.value = cached.updatedAt || ''
    }
  } catch {}
}

function saveCachedWeather(data, updatedStr) {
  try {
    localStorage.setItem(getCacheKey(props.lat, props.lon), JSON.stringify({
      savedAt: Date.now(),
      updatedAt: updatedStr,
      data
    }))
  } catch {}
}

async function fetchWeather() {
  loadCachedWeather()
  loading.value = true
  const controller = typeof AbortController !== 'undefined' ? new AbortController() : null
  const timer = controller ? setTimeout(() => controller.abort(), 6000) : null
  try {
    const url = `https://api.open-meteo.com/v1/forecast?latitude=${props.lat}&longitude=${props.lon}&current=temperature_2m,relative_humidity_2m,apparent_temperature,weather_code,wind_speed_10m&daily=temperature_2m_max,temperature_2m_min&timezone=Asia%2FShanghai&forecast_days=1`
    const res = await fetch(url, controller ? { signal: controller.signal } : undefined)
    if (!res.ok) throw new Error('weather error')
    const data = await res.json()
    const cur = data.current || {}
    const info = mapWeatherCode(cur.weather_code)
    const nextWeather = {
      icon: info.icon,
      label: info.label,
      temp: Math.round(cur.temperature_2m ?? 0),
      minTemp: data.daily?.temperature_2m_min?.[0] != null ? Math.round(data.daily.temperature_2m_min[0]) : null,
      maxTemp: data.daily?.temperature_2m_max?.[0] != null ? Math.round(data.daily.temperature_2m_max[0]) : null,
      timeText: cur.time || ''
    }
    weather.value = nextWeather
    const now = new Date()
    const updatedStr = `${String(now.getHours()).padStart(2, '0')}:${String(now.getMinutes()).padStart(2, '0')}`
    lastUpdatedStr.value = updatedStr
    saveCachedWeather(nextWeather, updatedStr)
  } catch {
    // 弱网或接口超时保留最近一次本地缓存，避免强行清零闪烁
  } finally {
    if (timer) clearTimeout(timer)
    loading.value = false
  }
}

function openPicker() {
  showModal.value = true
  searchError.value = ''
}

function pickCity(c) {
  emit('update-city', { name: c.name, lat: Number(c.lat), lon: Number(c.lon) })
  showModal.value = false
}

async function searchCityOnline() {
  const q = searchQuery.value.trim()
  if (!q) return
  searching.value = true
  searchError.value = ''
  searchResults.value = []
  try {
    const url = `https://geocoding-api.open-meteo.com/v1/search?name=${encodeURIComponent(q)}&count=8&language=zh&countryCode=CN`
    const res = await fetch(url)
    const data = await res.json()
    const list = (data.results || []).map(r => ({
      name: r.name,
      admin1: r.admin1 || '',
      lat: r.latitude,
      lon: r.longitude
    }))
    if (!list.length) {
      searchError.value = `未找到“${q}”，请换个城市名或直接点选下方常用城市`
    } else {
      searchResults.value = list
    }
  } catch {
    searchError.value = '搜索城市失败，请直接点选下方常用城市'
  } finally {
    searching.value = false
  }
}

watch(() => [props.lat, props.lon], fetchWeather)
onMounted(() => {
  fetchWeather()
  weatherTimer = setInterval(fetchWeather, 30 * 60 * 1000)
})
onUnmounted(() => {
  if (weatherTimer) clearInterval(weatherTimer)
})
</script>

<style scoped>
.weather-wrap {
  display: flex;
  justify-content: flex-end;
}
.weather-pill {
  display: inline-flex;
  align-items: center;
  gap: 6px;
  padding: 5px 11px;
  border-radius: 999px;
  border: 1px solid var(--border);
  background: var(--soft-bg);
  color: var(--text);
  font-size: 12px;
  cursor: pointer;
  transition: all 0.16s ease;
  backdrop-filter: blur(10px);
}
.weather-pill:hover {
  border-color: var(--accent);
  transform: translateY(-1px);
}
.weather-city {
  font-weight: 700;
}
.weather-switch {
  color: var(--accent);
  font-weight: 600;
  margin-left: 2px;
}
.weather-range {
  opacity: 0.78;
  font-size: 11px;
}
.city-modal {
  max-width: 540px;
  max-height: 85vh;
  overflow-y: auto;
  text-align: left;
}
.city-grid {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(96px, 1fr));
  gap: 8px;
}
.city-chip {
  padding: 7px 8px;
  border-radius: 10px;
  border: 1px solid var(--border);
  background: var(--soft-bg);
  color: var(--text);
  font-size: 12px;
  font-weight: 600;
  cursor: pointer;
  transition: all 0.14s;
  text-align: center;
}
.city-chip:hover,
.city-chip.active {
  border-color: var(--accent);
  background: linear-gradient(135deg, var(--accent), var(--secondary));
  color: #fff;
}
</style>
