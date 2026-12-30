# Builds the Windows game from the command line. Close the project in Unity first.
#
#   powershell -ExecutionPolicy Bypass -File build.ps1
#   powershell -ExecutionPolicy Bypass -File build.ps1 -Development
#   powershell -ExecutionPolicy Bypass -File build.ps1 -Unity "D:\Unity\6000.3.31f1\Editor\Unity.exe"
#
# The game lands in Builds\Windows, and what Unity said in Logs.
param(
    [string]$Unity = "",
    [switch]$Development
)
$ErrorActionPreference = "Stop"
$project = $PSScriptRoot
$logs = Join-Path $project "Logs"

function Stop-With([string]$message) {
    Write-Host ""
    Write-Host $message -ForegroundColor Red
    exit 1
}

function Find-Unity {
    $wanted = (@(Get-Content (Join-Path $project "ProjectSettings/ProjectVersion.txt")) -match "^m_EditorVersion:")[0].Split(":")[1].Trim()
    $folders = @()
    if ($env:ProgramFiles) { $folders += Join-Path $env:ProgramFiles "Unity/Hub/Editor" }
    # The Hub writes down where else editors are installed.
    if ($env:APPDATA) {
        $other = Join-Path $env:APPDATA "UnityHub/secondaryInstallPath.json"
        if (Test-Path $other) {
            $path = (Get-Content $other -Raw).Trim().Trim('"').Replace("\\", "\")
            if ($path) { $folders += $path }
        }
    }
    $folders = @($folders | Where-Object { Test-Path $_ })
    foreach ($folder in $folders) {
        $exe = Join-Path $folder "$wanted/Editor/Unity.exe"
        if (Test-Path $exe) { return $exe }
    }
    # Another patch of the same version will do.
    $near = @($folders | ForEach-Object { Get-ChildItem $_ -Directory -Filter "6000.3.*" } | Sort-Object { [int](($_.Name -replace "^6000\.3\.", "") -replace "\D.*$", "") } -Descending)
    foreach ($folder in $near) {
        $exe = Join-Path $folder.FullName "Editor/Unity.exe"
        if (Test-Path $exe) {
            Write-Host "Unity $wanted is not installed. Using $($folder.Name)." -ForegroundColor Yellow
            return $exe
        }
    }
    Stop-With "Unity $wanted was not found. Install it with the Unity Hub, or name it: build.ps1 -Unity `"C:\...\Unity.exe`""
}

function Test-ProjectOpen {
    $lock = Join-Path $project "Temp/UnityLockfile"
    if (-not (Test-Path $lock)) { return $false }
    try { [IO.File]::Open($lock, "Open", "ReadWrite", "None").Close(); return $false } catch { return $true }
}

# Reads what has been added to a log since the last call.
function Read-New([string]$file, [ref]$position) {
    if (-not (Test-Path $file)) { return @() }
    $stream = New-Object IO.FileStream($file, [IO.FileMode]::Open, [IO.FileAccess]::Read, [IO.FileShare]::ReadWrite)
    try {
        if ($stream.Length -le $position.Value) { return @() }
        [void]$stream.Seek($position.Value, [IO.SeekOrigin]::Begin)
        $text = (New-Object IO.StreamReader($stream)).ReadToEnd()
        $position.Value = $stream.Length
        return $text -split "`r?`n"
    }
    finally { $stream.Dispose() }
}

function Invoke-Unity([string]$title, [string]$method, [string[]]$more) {
    $log = Join-Path $logs "$method.log"
    if (Test-Path $log) { Remove-Item $log }
    Write-Host "$title  (log: $log)" -ForegroundColor Cyan
    $arguments = @("-batchmode", "-quit", "-buildTarget", "Win64", "-projectPath", "`"$project`"", "-executeMethod", "LongNight.Editor.Build.$method", "-logFile", "`"$log`"") + $more
    $process = Start-Process -FilePath $Unity -ArgumentList $arguments -PassThru
    # Without this line PowerShell forgets the exit code.
    [void]$process.Handle
    $position = [long]0
    do {
        $over = $process.WaitForExit(2000)
        Read-New $log ([ref]$position) | Where-Object { $_ -match "^\[Long Night\]" } | ForEach-Object { Write-Host "  $_" }
    } until ($over)
    if ($process.ExitCode -eq 0) { return }
    Write-Host ""
    if (Test-Path $log) {
        Select-String -Path $log -Pattern "error CS\d+", "^\[Long Night\].*(fail|could not|cannot|missing)", "Exception:", "Shader error", "BuildFailed", "No valid Unity Editor license", "Scripts have compiler errors" |
            Select-Object -First 25 | ForEach-Object { Write-Host "  $($_.Line)" -ForegroundColor Red }
    }
    Stop-With "Unity stopped with code $($process.ExitCode). Send back the file $log"
}

if (-not $Unity) { $Unity = Find-Unity }
if (-not (Test-Path $Unity)) { Stop-With "There is no $Unity" }
if (Test-ProjectOpen) { Stop-With "The project is open in Unity. Close it there first." }
New-Item -ItemType Directory -Force $logs | Out-Null

# Two starts, because Unity should have written every setting to disk before the game is made from them.
Invoke-Unity "1 of 2: materials, characters, sounds and the world" "BuildEverything.Batch" @()
$more = @()
if ($Development) { $more += "-development" }
Invoke-Unity "2 of 2: the game for Windows" "PlayerBuild.Batch" $more

$exe = Join-Path $project "Builds/Windows/The Long Night.exe"
if (-not (Test-Path $exe)) { Stop-With "Unity reported no error, but $exe is not there. Send back the files in $logs" }
Write-Host ""
Write-Host "Done: $exe" -ForegroundColor Green
