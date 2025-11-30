# Script de build va chay ASP.NET MVC project
Write-Host "=== BUILD VA CHAY PROJECT ===" -ForegroundColor Green
Write-Host ""

# Tim MSBuild
$msbuildPaths = @(
    "${env:ProgramFiles}\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe",
    "${env:ProgramFiles}\Microsoft Visual Studio\2022\Professional\MSBuild\Current\Bin\MSBuild.exe",
    "${env:ProgramFiles(x86)}\Microsoft Visual Studio\2019\Community\MSBuild\Current\Bin\MSBuild.exe",
    "${env:windir}\Microsoft.NET\Framework64\v4.0.30319\MSBuild.exe"
)

$msbuild = $null
foreach ($path in $msbuildPaths) {
    if (Test-Path $path) {
        $msbuild = $path
        Write-Host "Tim thay MSBuild: $msbuild" -ForegroundColor Green
        break
    }
}

if (-not $msbuild) {
    Write-Host "ERROR: Khong tim thay MSBuild!" -ForegroundColor Red
    exit 1
}

# Build project
Write-Host ""
Write-Host "Dang build project..." -ForegroundColor Cyan
$solutionPath = "21DH110135_MyStore.sln"
& $msbuild $solutionPath /p:Configuration=Debug /p:Platform="Any CPU" /t:Rebuild /v:minimal

if ($LASTEXITCODE -ne 0) {
    Write-Host ""
    Write-Host "Build that bai! Xem loi o tren." -ForegroundColor Red
    Write-Host ""
    Write-Host "Neu gap loi ve Microsoft.WebApplication.targets, co the:" -ForegroundColor Yellow
    Write-Host "1. Mo file .sln trong Visual Studio va build o do" -ForegroundColor Yellow
    Write-Host "2. Hoac cai Visual Studio Community de co day du tools" -ForegroundColor Yellow
    exit 1
}

Write-Host ""
Write-Host "Build thanh cong!" -ForegroundColor Green

# Tim IIS Express
$iisExpress = "${env:ProgramFiles(x86)}\IIS Express\iisexpress.exe"
if (-not (Test-Path $iisExpress)) {
    $iisExpress = "${env:ProgramFiles}\IIS Express\iisexpress.exe"
}

if (-not (Test-Path $iisExpress)) {
    Write-Host ""
    Write-Host "ERROR: Khong tim thay IIS Express!" -ForegroundColor Red
    exit 1
}

Write-Host ""
Write-Host "=== KHOI DONG IIS EXPRESS ===" -ForegroundColor Green
Write-Host "Project URL: http://localhost:60778/" -ForegroundColor Cyan
Write-Host "Nhan Ctrl+C de dung server" -ForegroundColor Yellow
Write-Host ""

# Chay IIS Express voi tham so don gian
$projectDir = Resolve-Path "21DH110135_MyStore"
$port = 60778

# Chay IIS Express truc tiep voi cac tham so
& $iisExpress /path:"$projectDir" /port:$port

