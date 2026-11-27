$root = Split-Path -Parent $MyInvocation.MyCommand.Path

Start-Process powershell -ArgumentList '-NoExit', '-Command', "Set-Location '$root\apps\DemoShop'; npm.cmd run dev"
Start-Process powershell -ArgumentList '-NoExit', '-Command', "Set-Location '$root\apps\PersonaUX'; npm.cmd run dev"

$dotnet = Get-Command dotnet -ErrorAction SilentlyContinue
if ($dotnet) {
  Start-Process powershell -ArgumentList '-NoExit', '-Command', "Set-Location '$root\backend\PersonaUX.Api'; dotnet run --urls http://localhost:5200"
} else {
  Write-Host 'PersonaUX frontend is running in demo-safe mode because .NET 8 SDK/dotnet was not found.' -ForegroundColor Yellow
}

Start-Process 'http://localhost:5173'
Start-Process 'http://localhost:4173'
