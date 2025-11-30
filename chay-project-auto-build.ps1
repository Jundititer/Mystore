# Script de build va chay ASP.NET MVC project voi tu dong build lai khi co thay doi
Write-Host "=== BUILD VA CHAY PROJECT (AUTO REBUILD) ===" -ForegroundColor Green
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

$solutionPath = "21DH110135_MyStore.sln"
$projectDir = Resolve-Path "21DH110135_MyStore"
$port = 60778
$iisExpressProcess = $null

# Ham build project
function Build-Project {
    Write-Host ""
    Write-Host "[$(Get-Date -Format 'HH:mm:ss')] Dang build project..." -ForegroundColor Cyan
    & $msbuild $solutionPath /p:Configuration=Debug /p:Platform="Any CPU" /t:Build /v:minimal /nologo
    
    if ($LASTEXITCODE -eq 0) {
        Write-Host "[$(Get-Date -Format 'HH:mm:ss')] Build thanh cong!" -ForegroundColor Green
        return $true
    } else {
        Write-Host "[$(Get-Date -Format 'HH:mm:ss')] Build that bai!" -ForegroundColor Red
        return $false
    }
}

# Ham start IIS Express
function Start-IISExpress {
    param([string]$Path, [int]$Port)
    
    $iisExpress = "${env:ProgramFiles(x86)}\IIS Express\iisexpress.exe"
    if (-not (Test-Path $iisExpress)) {
        $iisExpress = "${env:ProgramFiles}\IIS Express\iisexpress.exe"
    }
    
    if (-not (Test-Path $iisExpress)) {
        Write-Host "ERROR: Khong tim thay IIS Express!" -ForegroundColor Red
        return $null
    }
    
    $processInfo = New-Object System.Diagnostics.ProcessStartInfo
    $processInfo.FileName = $iisExpress
    $processInfo.Arguments = "/path:`"$Path`" /port:$Port"
    $processInfo.UseShellExecute = $false
    $processInfo.RedirectStandardOutput = $true
    $processInfo.RedirectStandardError = $true
    $processInfo.CreateNoWindow = $false
    
    $process = New-Object System.Diagnostics.Process
    $process.StartInfo = $processInfo
    $process.Start() | Out-Null
    
    return $process
}

# Ham stop IIS Express
function Stop-IISExpress {
    param($Process)
    if ($Process -and -not $Process.HasExited) {
        try {
            Write-Host "[$(Get-Date -Format 'HH:mm:ss')] Dang dung IIS Express..." -ForegroundColor Yellow
            $Process.Kill()
            $Process.WaitForExit(3000)
        } catch {
            # Ignore errors
        }
    }
    # Kill all iisexpress processes if needed
    Get-Process | Where-Object { $_.ProcessName -eq "iisexpress" } | Stop-Process -Force -ErrorAction SilentlyContinue
}

# Build lan dau
if (-not (Build-Project)) {
    Write-Host "Build lan dau that bai! Thoat." -ForegroundColor Red
    exit 1
}

# Start IIS Express
Write-Host ""
Write-Host "=== KHOI DONG IIS EXPRESS ===" -ForegroundColor Green
Write-Host "Project URL: http://localhost:$port/" -ForegroundColor Cyan
Write-Host "Dang theo doi thay doi file..." -ForegroundColor Yellow
Write-Host "Nhan Ctrl+C de dung" -ForegroundColor Yellow
Write-Host ""

$iisExpressProcess = Start-IISExpress -Path $projectDir -Port $port

if (-not $iisExpressProcess) {
    Write-Host "Khong the khoi dong IIS Express!" -ForegroundColor Red
    exit 1
}

# Theo doi file thay doi
$watcher = New-Object System.IO.FileSystemWatcher
$watcher.Path = $projectDir
$watcher.IncludeSubdirectories = $true
$watcher.Filter = "*.*"
$watcher.EnableRaisingEvents = $true

# Chi theo doi file .cs, .cshtml, .config
$fileExtensions = @('.cs', '.cshtml', '.config', '.csproj')

# Thoi gian doi de tranh build nhieu lan
$script:lastBuildTime = Get-Date
$buildDelay = 3 # seconds

$action = {
    $path = $Event.SourceEventArgs.FullPath
    $changeType = $Event.SourceEventArgs.ChangeType
    $fileName = Split-Path $path -Leaf
    
    # Bo qua cac thu muc khong can thiet
    $excludePaths = @('\bin\', '\obj\', '\packages\', '\.vs\', '\App_Data\')
    $shouldExclude = $false
    foreach ($excludePath in $excludePaths) {
        if ($path -like "*$excludePath*") {
            $shouldExclude = $true
            break
        }
    }
    
    if ($shouldExclude) {
        return
    }
    
    # Chi build neu la file can thiet
    $ext = [System.IO.Path]::GetExtension($path).ToLower()
    if ($fileExtensions -contains $ext) {
        $timeSinceLastBuild = (Get-Date) - $script:lastBuildTime
        if ($timeSinceLastBuild.TotalSeconds -gt $script:buildDelay) {
            $script:lastBuildTime = Get-Date
            Write-Host ""
            Write-Host "[$(Get-Date -Format 'HH:mm:ss')] Phat hien thay doi: $fileName ($changeType)" -ForegroundColor Magenta
            
            # Build lai
            Write-Host "[$(Get-Date -Format 'HH:mm:ss')] Dang build project..." -ForegroundColor Cyan
            & $script:msbuild $script:solutionPath /p:Configuration=Debug /p:Platform="Any CPU" /t:Build /v:minimal /nologo
            
            if ($LASTEXITCODE -eq 0) {
                Write-Host "[$(Get-Date -Format 'HH:mm:ss')] Build thanh cong! IIS Express se tu dong reload khi co request." -ForegroundColor Green
            } else {
                Write-Host "[$(Get-Date -Format 'HH:mm:ss')] Build that bai!" -ForegroundColor Red
            }
        }
    }
}

# Luu bien vao script scope de event handler co the truy cap
$script:msbuild = $msbuild
$script:solutionPath = $solutionPath
$script:buildDelay = $buildDelay

# Dang ky event
$changedEvent = Register-ObjectEvent -InputObject $watcher -EventName "Changed" -Action $action
$createdEvent = Register-ObjectEvent -InputObject $watcher -EventName "Created" -Action $action

# Cleanup function
function Cleanup {
    param($Watcher, $IISProcess, $Events)
    
    Write-Host ""
    Write-Host "Dang dong..." -ForegroundColor Yellow
    
    if ($IISProcess) {
        Stop-IISExpress -Process $IISProcess
    }
    
    if ($Watcher) {
        $Watcher.EnableRaisingEvents = $false
        $Watcher.Dispose()
    }
    
    if ($Events) {
        $Events | ForEach-Object { Unregister-Event -SourceIdentifier $_.Name -ErrorAction SilentlyContinue }
    }
    
    Write-Host "Da dong!" -ForegroundColor Green
}

Write-Host "=== SAN SANG ===" -ForegroundColor Green
Write-Host "Script dang chay... Theo doi thay doi file tu dong build lai." -ForegroundColor Cyan
Write-Host "Cac file duoc theo doi: .cs, .cshtml, .config, .csproj" -ForegroundColor Cyan
Write-Host ""

# Cho den khi nhan Ctrl+C
try {
    while ($true) {
        Start-Sleep -Seconds 1
        
        # Kiem tra IIS Express con chay khong
        if ($iisExpressProcess -and $iisExpressProcess.HasExited) {
            Write-Host "[$(Get-Date -Format 'HH:mm:ss')] IIS Express da dong. Khoi dong lai..." -ForegroundColor Yellow
            $iisExpressProcess = Start-IISExpress -Path $projectDir -Port $port
        }
    }
} catch {
    Write-Host "Loi: $_" -ForegroundColor Red
} finally {
    Cleanup -Watcher $watcher -IISProcess $iisExpressProcess -Events @($changedEvent, $createdEvent)
}

