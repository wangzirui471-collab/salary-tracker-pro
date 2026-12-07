param(
    [switch]$PublishWeb
)

$ErrorActionPreference = "Stop"

$rootDir = Split-Path (Split-Path $MyInvocation.MyCommand.Path -Parent) -Parent
$sharedManifest = Join-Path $rootDir "shared\skins-manifest.json"
$frontendDir = Join-Path $rootDir "frontend"
$publicWpDir = Join-Path $frontendDir "public\wallpapers"
$publicThumbDir = Join-Path $frontendDir "public\wallpapers_thumbs"
$frontendSkinsJson = Join-Path $frontendDir "public\skins.json"
$frontendDist = Join-Path $frontendDir "dist"
$backendDir = Join-Path $rootDir "backend"
$backendStaticDir = Join-Path $backendDir "src\main\resources\static"
$desktopBuildScript = Join-Path $rootDir "desktop-app\build.ps1"
$desktopExe = Join-Path $rootDir "desktop-app\dist\实时工资看板.exe"
$wpVersion = "?v=9"

Write-Output "=== [1/6] 增量生成壁纸轻量缩略图 (320x180) ==="
Add-Type -AssemblyName System.Drawing
$jpegEnc = [System.Drawing.Imaging.ImageCodecInfo]::GetImageEncoders() | Where-Object { $_.MimeType -eq 'image/jpeg' }
$jpegParams = New-Object System.Drawing.Imaging.EncoderParameters(1)
$jpegParams.Param[0] = New-Object System.Drawing.Imaging.EncoderParameter([System.Drawing.Imaging.Encoder]::Quality, 78L)

$generatedCount = 0
$skippedCount = 0

Get-ChildItem -Path $publicWpDir -Directory | ForEach-Object {
    $folderName = $_.Name
    $dstFolder = Join-Path $publicThumbDir $folderName
    if (-not (Test-Path $dstFolder)) {
        New-Item -ItemType Directory -Force -Path $dstFolder | Out-Null
    }
    Get-ChildItem -Path $_.FullName -File | Where-Object { $_.Extension -match '\.(jpg|jpeg|png|webp)$' } | ForEach-Object {
        $srcFile = $_
        $dstFile = Join-Path $dstFolder $srcFile.Name
        if ((Test-Path $dstFile) -and ((Get-Item $dstFile).LastWriteTimeUtc -ge $srcFile.LastWriteTimeUtc)) {
            $skippedCount++
            return
        }
        try {
            $img = [System.Drawing.Image]::FromFile($srcFile.FullName)
            try {
                $tw = 320; $th = 180
                $scale = [Math]::Max($tw / $img.Width, $th / $img.Height)
                $sw = [int][Math]::Round($tw / $scale)
                $sh = [int][Math]::Round($th / $scale)
                $sx = [int][Math]::Floor(($img.Width - $sw) / 2.0)
                $sy = [int][Math]::Floor(($img.Height - $sh) / 2.0)

                $bmp = New-Object System.Drawing.Bitmap($tw, $th)
                $g = [System.Drawing.Graphics]::FromImage($bmp)
                $g.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
                $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::HighQuality
                $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
                $g.DrawImage(
                    $img,
                    (New-Object System.Drawing.Rectangle(0, 0, $tw, $th)),
                    (New-Object System.Drawing.Rectangle($sx, $sy, $sw, $sh)),
                    [System.Drawing.GraphicsUnit]::Pixel
                )
                $bmp.Save($dstFile, $jpegEnc, $jpegParams)
                $g.Dispose()
                $bmp.Dispose()
                $generatedCount++
            } finally {
                $img.Dispose()
            }
        } catch {
            Copy-Item -Path $srcFile.FullName -Destination $dstFile -Force
            $generatedCount++
        }
    }
}
Write-Output "缩略图处理完毕：新生成 $generatedCount 张，增量跳过 $skippedCount 张"

Write-Output "=== [2/6] 从唯一清单同步生成 frontend/public/skins.json ==="
$manifest = Get-Content -Path $sharedManifest -Raw -Encoding UTF8 | ConvertFrom-Json
$skinsOut = New-Object System.Collections.ArrayList

function Get-TrailingSortNum([string]$name) {
    if ($name -match '(\d+)\.[^.]+$') {
        return [int]$matches[1]
    }
    return [int]::MaxValue
}

foreach ($item in $manifest) {
    $wpUrls = New-Object System.Collections.ArrayList
    $thumbUrls = New-Object System.Collections.ArrayList
    foreach ($folder in $item.folders) {
        $dirPath = Join-Path $publicWpDir $folder
        if (Test-Path $dirPath) {
            $files = Get-ChildItem -Path $dirPath -File |
                Where-Object { $_.Extension -match '\.(jpg|jpeg|png|webp)$' } |
                Sort-Object { Get-TrailingSortNum $_.Name }, Name
            foreach ($f in $files) {
                [void]$wpUrls.Add("wallpapers/$folder/$($f.Name)$wpVersion")
                $thumbPath = Join-Path (Join-Path $publicThumbDir $folder) $f.Name
                if (Test-Path $thumbPath) {
                    [void]$thumbUrls.Add("wallpapers_thumbs/$folder/$($f.Name)$wpVersion")
                } else {
                    [void]$thumbUrls.Add("wallpapers/$folder/$($f.Name)$wpVersion")
                }
            }
        }
    }
    [void]$skinsOut.Add([ordered]@{
        id = $item.id
        name = $item.name
        category = $item.category
        group = $item.group
        accentColor = $item.accentColor
        secondaryColor = $item.secondaryColor
        badgeText = $item.badgeText
        wallpapers = @($wpUrls)
        thumbs = @($thumbUrls)
    })
}

$utf8NoBom = New-Object System.Text.UTF8Encoding($false)
$skinsJsonText = ConvertTo-Json -InputObject @($skinsOut) -Depth 6
[System.IO.File]::WriteAllText($frontendSkinsJson, $skinsJsonText, $utf8NoBom)
Write-Output "已同步生成 $($skinsOut.Count) 套皮肤配置到 skins.json"

Write-Output "=== [3/6] 运行前端自动化单元测试与生产构建 ==="
Push-Location $frontendDir
try {
    npm test
    if ($LASTEXITCODE -ne 0) { throw "前端单元测试失败，退出码: $LASTEXITCODE" }
    npm run build
    if ($LASTEXITCODE -ne 0) { throw "前端生产构建失败，退出码: $LASTEXITCODE" }
} finally {
    Pop-Location
}

Write-Output "=== [4/6] 同步前端打包产物至后端静态目录 ==="
if (Test-Path $backendStaticDir) {
    Remove-Item -Path "$backendStaticDir\*" -Recurse -Force
}
New-Item -ItemType Directory -Force -Path $backendStaticDir | Out-Null
Copy-Item -Path "$frontendDist\*" -Destination $backendStaticDir -Recurse -Force

Write-Output "=== [5/6] 执行后端 JUnit 测试与 Maven 打包 ==="
Push-Location $backendDir
try {
    mvn clean package -q
    if ($LASTEXITCODE -ne 0) { throw "后端编译测试打包失败，退出码: $LASTEXITCODE" }
} finally {
    Pop-Location
}

Write-Output "=== [6/6] 编译 64 位桌面端并运行开机自检 ==="
& powershell -NoProfile -ExecutionPolicy Bypass -File $desktopBuildScript
if ($LASTEXITCODE -ne 0) { throw "桌面端编译失败，退出码: $LASTEXITCODE" }
& $desktopExe --self-test
if ($LASTEXITCODE -ne 0) { throw "桌面端自检失败，退出码: $LASTEXITCODE" }

Write-Output "=== 全栈构建、双端单测与自检全部通过 ==="

if ($PublishWeb) {
    Write-Output "=== [附加] 同步发布在线静态网页到 gh-pages 分支 ==="
    & powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $rootDir "scripts\publish-web.ps1")
    if ($LASTEXITCODE -ne 0) { throw "发布在线静态网页失败，退出码: $LASTEXITCODE" }
}
