<#
.SYNOPSIS
    House Edge Windows build'ini Unity batchmode ile alir ve (Release'te) zip'ler.

.DESCRIPTION
    Unity'yi -quit -batchmode ile, -executeMethod olarak
    HouseEdge.Editor.BuildTools.BuildWindowsRelease (ya da Development) calistirir.
    Asil build mantigi BuildTools.cs'tedir; bu script sadece batchmode saricidir.

    UYARI: Ayni proje Unity Editor'de acikken batchmode build calismaz (ikinci
    Unity ornegi projeyi kilitler). Script, Temp\UnityLockfile varsa uyarir ve
    cikmadan once durur. Editor aciksa ya Editor'u kapatin ya da ayni build'i
    Editor icinden menuyle alin: House Edge > Build > Windows (Release).

    Cikti: Builds\Windows\<Configuration>\HouseEdge.exe
    Ozet:  Builds\Windows\<Configuration>\build_report.txt
    Log:   Builds\Windows\<Configuration>\unity_build.log
    Zip:   Builds\Windows\HouseEdge_v<version>_win64.zip  (yalniz Release, -SkipZip yoksa)

.PARAMETER UnityPath
    Unity Editor executable yolu. Varsayilan:
    C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe

.PARAMETER ProjectPath
    Proje koku. Varsayilan: bu scriptin iki ust klasoru (repo koku).

.PARAMETER Configuration
    Release (varsayilan) ya da Development.

.PARAMETER SkipZip
    Build sonrasi zip adimini atlar.

.EXAMPLE
    .\tools\build\build_windows.ps1
    .\tools\build\build_windows.ps1 -Configuration Development
    .\tools\build\build_windows.ps1 -UnityPath "D:\Unity\Unity.exe" -SkipZip
#>
param(
    [string]$UnityPath = "C:\Program Files\Unity\Hub\Editor\6000.7.0f1\Editor\Unity.exe",
    [string]$ProjectPath = "",
    [ValidateSet("Release", "Development")]
    [string]$Configuration = "Release",
    [switch]$SkipZip
)

$ErrorActionPreference = "Stop"

if ([string]::IsNullOrWhiteSpace($ProjectPath)) {
    # tools\build\build_windows.ps1 -> repo koku
    $RepoRoot = (Get-Item $PSScriptRoot).Parent.Parent.FullName
} else {
    $RepoRoot = (Resolve-Path $ProjectPath).Path
}

if (-not (Test-Path $UnityPath)) {
    Write-Host "HATA: Unity bulunamadi: $UnityPath" -ForegroundColor Red
    Write-Host "Farkli bir kurulum icin -UnityPath ile yolu verin."
    exit 2
}

# Ayni proje acik Editor'de kilitliyse batchmode ikinci ornek baslatamaz.
$lockfile = Join-Path $RepoRoot "Temp\UnityLockfile"
if (Test-Path $lockfile) {
    Write-Host "UYARI: $lockfile bulundu - Unity Editor bu projede acik gorunuyor." -ForegroundColor Yellow
    Write-Host "Batchmode build, acik Editor varken calismaz; build alinmadi." -ForegroundColor Yellow
    Write-Host "Ya Editor'u kapatip bu scripti tekrar calistirin ya da Editor acikken" -ForegroundColor Yellow
    Write-Host "menuyu kullanin: House Edge > Build > Windows (Release) / (Development)." -ForegroundColor Yellow
    exit 2
}

$outputDir = Join-Path $RepoRoot "Builds\Windows\$Configuration"
$exePath = Join-Path $outputDir "HouseEdge.exe"
$reportPath = Join-Path $outputDir "build_report.txt"
$logFile = Join-Path $outputDir "unity_build.log"
New-Item -ItemType Directory -Force -Path $outputDir | Out-Null

$method = if ($Configuration -eq "Development") {
    "HouseEdge.Editor.BuildTools.BuildWindowsDevelopment"
} else {
    "HouseEdge.Editor.BuildTools.BuildWindowsRelease"
}

$argumentList = @(
    "-quit"
    "-batchmode"
    "-projectPath", "`"$RepoRoot`""
    "-executeMethod", $method
    "-logFile", "`"$logFile`""
)

Write-Host "Windows build basliyor ($Configuration)..."
Write-Host "  Unity:   $UnityPath"
Write-Host "  Proje:   $RepoRoot"
Write-Host "  Metot:   $method"
Write-Host "  Log:     $logFile"

$process = Start-Process -FilePath $UnityPath -ArgumentList $argumentList -Wait -PassThru -NoNewWindow
$exitCode = $process.ExitCode

if (Test-Path $reportPath) {
    Write-Host ""
    Write-Host "--- build_report.txt ---"
    Get-Content $reportPath
    Write-Host "------------------------"
}

if ($exitCode -ne 0) {
    Write-Host "HATA: Unity build basarisiz (cikis kodu $exitCode). Log: $logFile" -ForegroundColor Red
    exit $exitCode
}

if (-not (Test-Path $exePath)) {
    Write-Host "HATA: Build basarili gorunuyor ama exe yok: $exePath" -ForegroundColor Red
    Write-Host "Log: $logFile" -ForegroundColor Red
    exit 1
}

Write-Host "Build tamam: $exePath"

if (-not $SkipZip -and $Configuration -eq "Release") {
    # Surum: once build_report.txt, sonra git commit sayisi (BuildTools ile ayni kural), sonra PlayerSettings.
    $version = $null
    if (Test-Path $reportPath) {
        $match = Select-String -Path $reportPath -Pattern '^Version:\s*(\S+)' | Select-Object -First 1
        if ($match) { $version = $match.Matches[0].Groups[1].Value }
    }
    if (-not $version) {
        try {
            $count = & git -C $RepoRoot rev-list --count HEAD 2>$null
        } catch {
            $count = $null
        }
        if ($count -match '^\d+$' -and [int]$count -gt 0) {
            $version = "0.1.$count"
        }
    }
    if (-not $version) {
        $settingsPath = Join-Path $RepoRoot "ProjectSettings\ProjectSettings.asset"
        if (Test-Path $settingsPath) {
            $match = Select-String -Path $settingsPath -Pattern 'bundleVersion:\s*(\S+)' | Select-Object -First 1
            if ($match) { $version = $match.Matches[0].Groups[1].Value }
        }
    }
    if (-not $version) {
        Write-Host "UYARI: Surum bulunamadi, zip adi icin 0.1.0 kullanilacak." -ForegroundColor Yellow
        $version = "0.1.0"
    }

    $zipPath = Join-Path $RepoRoot "Builds\Windows\HouseEdge_v${version}_win64.zip"
    if (Test-Path $zipPath) { Remove-Item $zipPath -Force }

    # Log/rapor zip'e girmez; oyun dosyalari (exe, HouseEdge_Data, ...) kokte olur.
    $items = Get-ChildItem $outputDir |
        Where-Object { $_.Name -notin @("build_report.txt", "unity_build.log") }
    if (-not $items) {
        Write-Host "HATA: Zip'lenecek build ciktisi yok: $outputDir" -ForegroundColor Red
        exit 1
    }

    Compress-Archive -Path $items.FullName -DestinationPath $zipPath -CompressionLevel Optimal
    Write-Host "Zip olusturuldu: $zipPath"
} elseif (-not $SkipZip) {
    Write-Host "Development build zip'lenmedi (zip yalniz Release icindir; ayni dosya adini kullanir)."
}

exit 0
