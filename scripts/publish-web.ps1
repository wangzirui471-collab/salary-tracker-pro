param(
    [switch]$Rebuild,
    [string]$Branch = "gh-pages"
)

$ErrorActionPreference = "Stop"

$rootDir = Split-Path (Split-Path $MyInvocation.MyCommand.Path -Parent) -Parent
$frontendDir = Join-Path $rootDir "frontend"
$frontendDist = Join-Path $frontendDir "dist"
$frontendThumbsDir = Join-Path $frontendDir "public\wallpapers_thumbs"
$frontendSkinsJson = Join-Path $frontendDir "public\skins.json"
$distIndex = Join-Path $frontendDist "index.html"
$distSkins = Join-Path $frontendDist "skins.json"
$distThumbs = Join-Path $frontendDist "wallpapers_thumbs"
$buildAllScript = Join-Path $rootDir "scripts\build-all.ps1"

$missingBaseAssets = (-not (Test-Path $frontendThumbsDir)) -or (-not (Test-Path $frontendSkinsJson))
$missingDistAssets = (-not (Test-Path $distIndex)) -or (-not (Test-Path $distSkins)) -or (-not (Test-Path $distThumbs))

if ($missingBaseAssets -or $missingDistAssets) {
    Write-Output "=== 检测到静态网页构建产物不完整，先执行全栈构建 ==="
    & powershell -NoProfile -ExecutionPolicy Bypass -File $buildAllScript
    if ($LASTEXITCODE -ne 0) { throw "全栈构建失败，退出码: $LASTEXITCODE" }
} elseif ($Rebuild) {
    Write-Output "=== 正在重新构建前端静态网页产物 ==="
    Push-Location $frontendDir
    try {
        & npm run build
        if ($LASTEXITCODE -ne 0) { throw "前端生产构建失败，退出码: $LASTEXITCODE" }
    } finally {
        Pop-Location
    }
}

$remoteUrl = (& git -C $rootDir remote get-url origin).Trim()
if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrWhiteSpace($remoteUrl)) {
    throw "未能获取主仓库远端地址 origin"
}

$shortHash = (& git -C $rootDir rev-parse --short HEAD).Trim()
if ($LASTEXITCODE -ne 0 -or [string]::IsNullOrWhiteSpace($shortHash)) {
    $shortHash = "latest"
}

$gitUserName = (& git -C $rootDir config user.name 2>$null)
if ([string]::IsNullOrWhiteSpace($gitUserName)) {
    $gitUserName = "wangzirui471-collab"
} else {
    $gitUserName = $gitUserName.Trim()
}

$gitUserEmail = (& git -C $rootDir config user.email 2>$null)
if ([string]::IsNullOrWhiteSpace($gitUserEmail)) {
    $gitUserEmail = "wangzirui471-collab@users.noreply.github.com"
} else {
    $gitUserEmail = $gitUserEmail.Trim()
}

$tmpDir = Join-Path $env:TEMP ("salary-tracker-gh-pages-" + (Get-Random))
New-Item -ItemType Directory -Force -Path $tmpDir | Out-Null

try {
    Write-Output "=== [1/3] 打包静态网页产物到临时发布目录 ==="
    Copy-Item -Path (Join-Path $frontendDist "*") -Destination $tmpDir -Recurse -Force
    New-Item -ItemType File -Path (Join-Path $tmpDir ".nojekyll") -Force | Out-Null

    Push-Location $tmpDir
    try {
        Write-Output "=== [2/3] 生成独立单提交发布分支 $Branch ==="
        & git init -q
        if ($LASTEXITCODE -ne 0) { throw "初始化临时提交目录失败" }
        & git checkout -B $Branch -q
        if ($LASTEXITCODE -ne 0) { throw "切换发布分支 $Branch 失败" }
        & git config user.name $gitUserName
        & git config user.email $gitUserEmail
        & git add -A
        if ($LASTEXITCODE -ne 0) { throw "添加静态网页文件失败" }
        & git commit -m "deploy: 发布在线静态网页 (同步自 $shortHash)" -q
        if ($LASTEXITCODE -ne 0) { throw "提交静态网页版本失败" }
        & git remote add origin $remoteUrl
        if ($LASTEXITCODE -ne 0) { throw "配置远端仓库地址失败" }

        Write-Output "=== [3/3] 推送静态网页到云端分支 $Branch ==="
        & git -c http.postBuffer=524288000 push -f origin "${Branch}:${Branch}"
        if ($LASTEXITCODE -ne 0) { throw "推送静态网页分支失败，退出码: $LASTEXITCODE" }
    } finally {
        Pop-Location
    }

    Write-Output "=== 公网静态网页发布完成 ==="
    Write-Output "在线访问地址：https://wangzirui471-collab.github.io/salary-tracker-pro/"
} finally {
    if (Test-Path $tmpDir) {
        Remove-Item -Path $tmpDir -Recurse -Force -ErrorAction SilentlyContinue
    }
}
