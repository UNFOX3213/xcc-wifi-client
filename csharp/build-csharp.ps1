$ErrorActionPreference = 'Stop'

$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$projectDir = Split-Path -Parent $here
$fx = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
if (-not (Test-Path -LiteralPath (Join-Path $fx 'csc.exe'))) {
    $fx = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319'
}
$csc = Join-Path $fx 'csc.exe'
if (-not (Test-Path -LiteralPath $csc)) {
    throw "找不到 .NET Framework 4.x 的 csc.exe"
}

$refs = @(
    (Join-Path $fx 'WPF\PresentationFramework.dll'),
    (Join-Path $fx 'WPF\PresentationCore.dll'),
    (Join-Path $fx 'WPF\WindowsBase.dll'),
    (Join-Path $fx 'System.Xaml.dll'),
    (Join-Path $fx 'System.dll'),
    (Join-Path $fx 'System.Core.dll'),
    (Join-Path $fx 'System.Web.Extensions.dll'),
    (Join-Path $fx 'System.Security.dll'),
    (Join-Path $fx 'System.ServiceProcess.dll'),
    (Join-Path $fx 'System.Drawing.dll'),
    (Join-Path $fx 'System.Windows.Forms.dll')
)
foreach ($r in $refs) {
    if (-not (Test-Path -LiteralPath $r)) { throw "缺少引用程序集: $r" }
}

$sources = Get-ChildItem -LiteralPath $here -Filter '*.cs' |
    Where-Object { $_.Name -notlike 'SelfTest*.cs' -and $_.Name -notlike 'UiSmoke*.cs' } |
    ForEach-Object { $_.FullName }

$out = Join-Path $projectDir 'XccWifiClient.exe'
$manifest = Join-Path $here 'app.manifest'
$icon = Join-Path $here 'assets\app.ico'
$logo = Join-Path $here 'assets\logo.png'
$badgeDark = Join-Path $here 'assets\badge_dark.png'
$badgeLight = Join-Path $here 'assets\badge_light.png'
foreach ($f in @($manifest, $icon, $logo, $badgeDark, $badgeLight)) {
    if (-not (Test-Path -LiteralPath $f)) { throw "缺少构建资源: $f" }
}

$cscArgs = @(
    '/nologo',
    '/target:winexe',
    '/platform:anycpu',
    '/optimize+',
    '/codepage:65001',
    ('/out:' + $out),
    ('/win32manifest:' + $manifest),
    ('/win32icon:' + $icon),
    ('/resource:' + $logo + ',XccWifi.logo.png'),
    ('/resource:' + $icon + ',XccWifi.app.ico'),
    ('/resource:' + $badgeDark + ',XccWifi.badge_dark.png'),
    ('/resource:' + $badgeLight + ',XccWifi.badge_light.png')
)
foreach ($r in $refs) { $cscArgs += ('/reference:' + $r) }
foreach ($s in $sources) { $cscArgs += $s }

& $csc @cscArgs
if ($LASTEXITCODE -ne 0) {
    throw "C# 编译失败，退出码 $LASTEXITCODE"
}
Write-Host "已生成: $out"
