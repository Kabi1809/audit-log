# Prvo pokretanje: alat za migracije, restore, build i inicijalna migracija.
# Pokreni iz korena repozitorijuma:  .\scripts\setup.ps1
$ErrorActionPreference = "Stop"
Set-Location (Join-Path $PSScriptRoot "..")

Write-Host "1/4 dotnet-ef alat..." -ForegroundColor Cyan
dotnet tool update --global dotnet-ef

Write-Host "2/4 restore + build..." -ForegroundColor Cyan
dotnet build Ambulanta.slnx

$migracije = "src/Ambulanta.Infrastructure/Persistence/Migrations"
if (-not (Test-Path $migracije)) {
    Write-Host "3/4 inicijalna migracija..." -ForegroundColor Cyan
    dotnet ef migrations add Inicijalna `
        --project src/Ambulanta.Infrastructure `
        --startup-project src/Ambulanta.Api `
        --output-dir Persistence/Migrations
} else {
    Write-Host "3/4 migracije već postoje – preskačem." -ForegroundColor Yellow
}

Write-Host "4/4 kreiranje baze..." -ForegroundColor Cyan
dotnet ef database update --project src/Ambulanta.Infrastructure --startup-project src/Ambulanta.Api

Write-Host "Gotovo. Pokreni API:  dotnet run --project src/Ambulanta.Api --launch-profile 'Interceptor (posle)'" -ForegroundColor Green
