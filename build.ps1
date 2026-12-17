$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$net = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
$wpf = "$net\WPF"
$outExe = Join-Path $root "AgyCapsule.exe"
$manifest = Join-Path $root "src\app.manifest"

if (-not (Test-Path $csc)) {
    throw "未找到 .NET Framework 4.x 编译器: $csc"
}

$sources = @(
    (Join-Path $root "src\Models.cs"),
    (Join-Path $root "src\Theme.cs"),
    (Join-Path $root "src\AgyClient.cs"),
    (Join-Path $root "src\GeminiPet.cs"),
    (Join-Path $root "src\DetailWindow.cs"),
    (Join-Path $root "src\CapsuleWindow.cs"),
    (Join-Path $root "src\Program.cs")
)

$argsList = @(
    "/nologo",
    "/target:winexe",
    "/optimize+",
    "/utf8output",
    "/win32manifest:$manifest",
    "/out:$outExe",
    "/r:$wpf\PresentationFramework.dll",
    "/r:$wpf\PresentationCore.dll",
    "/r:$wpf\WindowsBase.dll",
    "/r:$net\System.Xaml.dll",
    "/r:$net\System.Web.Extensions.dll",
    "/r:$net\System.Windows.Forms.dll",
    "/r:$net\System.Drawing.dll"
) + $sources

Write-Host "Building AgyCapsule.exe..." -ForegroundColor Cyan
& $csc @argsList
if ($LASTEXITCODE -ne 0) {
    throw "编译失败，退出码: $LASTEXITCODE"
}

$info = Get-Item $outExe
Write-Host ("Build succeeded: {0} ({1:N1} KB)" -f $info.FullName, ($info.Length / 1KB)) -ForegroundColor Green
