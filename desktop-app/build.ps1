$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$libDir = Join-Path $root "lib"
$pkgDir = Join-Path $libDir "pkg"
$distDir = Join-Path $root "dist"
$assetsDir = Join-Path $root "assets"
$srcDir = Join-Path $root "src"

New-Item -ItemType Directory -Path $libDir, $distDir, $assetsDir -Force | Out-Null

# 1. 确保官方 WebView2 包存在
$coreDll = Join-Path $pkgDir "lib\net462\Microsoft.Web.WebView2.Core.dll"
$winformsDll = Join-Path $pkgDir "lib\net462\Microsoft.Web.WebView2.WinForms.dll"
$nativeLoader = Join-Path $pkgDir "runtimes\win-x64\native\WebView2Loader.dll"

if (-not ((Test-Path $coreDll) -and (Test-Path $winformsDll) -and (Test-Path $nativeLoader))) {
    Write-Output "正在从 NuGet 下载 Microsoft.Web.WebView2 稳定包..."
    $resp = Invoke-RestMethod -Uri "https://api.nuget.org/v3-flatcontainer/microsoft.web.webview2/index.json" -TimeoutSec 20
    $ver = ($resp.versions | Where-Object { $_ -notmatch '-' } | Select-Object -Last 1)
    $nupkgUrl = "https://api.nuget.org/v3-flatcontainer/microsoft.web.webview2/$ver/microsoft.web.webview2.$ver.nupkg"
    $zipPath = Join-Path $libDir "webview2.zip"
    if (Test-Path $pkgDir) { Remove-Item $pkgDir -Recurse -Force }
    Invoke-WebRequest -Uri $nupkgUrl -OutFile $zipPath -TimeoutSec 60
    Expand-Archive -Path $zipPath -DestinationPath $pkgDir -Force
}

# 2. 复制运行库到 dist 目录
Copy-Item -Path $coreDll -Destination $distDir -Force
Copy-Item -Path $winformsDll -Destination $distDir -Force
Copy-Item -Path $nativeLoader -Destination $distDir -Force

$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) {
    throw "未找到 64 位 C# 编译器: $csc"
}

$exeName = "实时工资看板.exe"
$outExe = Join-Path $distDir $exeName
$manifestPath = Join-Path $root "app.manifest"
$icoPath = Join-Path $assetsDir "app.ico"
$srcFiles = Get-ChildItem -Path $srcDir -Filter "*.cs" | ForEach-Object { $_.FullName }

$refs = @(
    "/r:System.dll",
    "/r:System.Drawing.dll",
    "/r:System.Windows.Forms.dll",
    "/r:System.Web.Extensions.dll",
    "/r:$distDir\Microsoft.Web.WebView2.Core.dll",
    "/r:$distDir\Microsoft.Web.WebView2.WinForms.dll"
)

# 3. 首次无图标编译并导出统一风格品牌 .ico 图标
$pass1Args = @(
    "/nologo",
    "/target:winexe",
    "/platform:x64",
    "/optimize+",
    "/win32manifest:$manifestPath",
    "/out:$outExe"
) + $refs + $srcFiles

& $csc @pass1Args
if ($LASTEXITCODE -ne 0) {
    throw "第 1 次编译失败，退出码: $LASTEXITCODE"
}

$iconProc = Start-Process -FilePath $outExe -ArgumentList @("--export-icon", "`"$icoPath`"") -Wait -PassThru -NoNewWindow
if ($iconProc.ExitCode -ne 0 -or -not (Test-Path $icoPath)) {
    throw "导出品牌图标失败，退出码: $($iconProc.ExitCode)"
}

# 4. 嵌入图标正式编译
$pass2Args = @(
    "/nologo",
    "/target:winexe",
    "/platform:x64",
    "/optimize+",
    "/win32manifest:$manifestPath",
    "/win32icon:$icoPath",
    "/out:$outExe"
) + $refs + $srcFiles

& $csc @pass2Args
if ($LASTEXITCODE -ne 0) {
    throw "第 2 次嵌入图标编译失败，退出码: $LASTEXITCODE"
}

# 5. 在用户桌面创建快捷方式
$desktopDir = [Environment]::GetFolderPath("Desktop")
$lnkPath = Join-Path $desktopDir "实时工资看板.lnk"
$wsh = New-Object -ComObject WScript.Shell
$sc = $wsh.CreateShortcut($lnkPath)
$sc.TargetPath = $outExe
$sc.WorkingDirectory = $distDir
$sc.IconLocation = "$icoPath,0"
$sc.Description = "实时工资看板 - 桌面嵌入式动态赚米双表盘与任务栏小条"
$sc.Save()

Write-Output "编译打包成功: $outExe"
Write-Output "已创建桌面快捷方式: $lnkPath"
