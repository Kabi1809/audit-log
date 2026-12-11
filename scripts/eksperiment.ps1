# Pokreće ceo eksperiment: isti scenario u režimu Manual (pre) i Interceptor (posle).
# Za svaki režim: podigne API, sačeka da proradi, pusti eksperiment (3 ponavljanja), ugasi API.
# Rezultati: .\rezultati\rezultati_<rezim>_<vreme>.md i .csv
#
# Pokretanje iz korena repozitorijuma:  .\scripts\eksperiment.ps1  [-Ponavljanja 3]
param([int]$Ponavljanja = 3)

$ErrorActionPreference = "Stop"
$koren = Resolve-Path (Join-Path $PSScriptRoot "..")
Set-Location $koren
$url = "http://localhost:5080"

dotnet build Ambulanta.slnx -c Release | Out-Null
if ($LASTEXITCODE -ne 0) { throw "Build nije uspeo." }

$apiDll = Join-Path $koren "src/Ambulanta.Api/bin/Release/net10.0/Ambulanta.Api.dll"
$expDll = Join-Path $koren "tools/Ambulanta.Experiment/bin/Release/net10.0/Ambulanta.Experiment.dll"

foreach ($rezim in @("Manual", "Interceptor")) {
    Write-Host "`n════ Režim: $rezim ════" -ForegroundColor Cyan

    $api = Start-Process dotnet `
        -ArgumentList "`"$apiDll`"", "--Audit:Mode=$rezim", "--urls", $url, "--environment", "Development" `
        -WorkingDirectory (Join-Path $koren "src/Ambulanta.Api") `
        -PassThru -WindowStyle Minimized

    try {
        $spreman = $false
        for ($i = 0; $i -lt 60 -and -not $spreman; $i++) {
            Start-Sleep -Milliseconds 500
            try { $spreman = (Invoke-WebRequest "$url/health" -UseBasicParsing -TimeoutSec 2).StatusCode -eq 200 } catch { }
        }
        if (-not $spreman) { throw "API se nije podigao za 30 s." }

        dotnet $expDll $url "--ponavljanja=$Ponavljanja" "--izlaz=$koren/rezultati"
        if ($LASTEXITCODE -ne 0) { throw "Eksperiment nije uspeo." }
    }
    finally {
        Stop-Process -Id $api.Id -Force -ErrorAction SilentlyContinue
        Start-Sleep -Seconds 1
    }
}

Write-Host "`nGotovo. Rezultati su u folderu 'rezultati'." -ForegroundColor Green
