import { computed, ref } from 'vue'

export function useDesktopBridge() {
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

  function sendWinAppCommand(action, value = null) {
    const bridge = window.chrome?.webview
    if (!bridge || typeof bridge.postMessage !== 'function') return false
    try {
      bridge.postMessage(JSON.stringify({ type: 'cmd', action, value }))
      return true
    } catch {
      return false
    }
  }

  function pushWinAppTelemetry(payload) {
    const bridge = window.chrome?.webview
    if (!bridge || typeof bridge.postMessage !== 'function') return
    try {
      bridge.postMessage(JSON.stringify({ type: 'telemetry', ...payload }))
    } catch {}
  }

  return {
    isWinAppMode,
    winAppStatus,
    isEmbeddedWallpaperView,
    sendWinAppCommand,
    pushWinAppTelemetry
  }
}
