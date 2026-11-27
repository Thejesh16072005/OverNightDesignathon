$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $root

Write-Host 'PersonaUX setup' -ForegroundColor Cyan

foreach ($directory in @('apps/DemoShop', 'apps/PersonaUX', 'automation')) {
  Set-Location (Join-Path $root $directory)
  npm install
}

Set-Location (Join-Path $root 'automation')
npx playwright install chromium

Write-Host 'Setup complete. Run .\launch-all.ps1 to start the demo.' -ForegroundColor Green
