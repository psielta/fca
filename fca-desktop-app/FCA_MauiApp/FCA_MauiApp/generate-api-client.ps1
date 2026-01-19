# Script para gerar o cliente da API usando NSwag
# Uso: .\generate-api-client.ps1

$ErrorActionPreference = "Stop"

Write-Host "Gerando cliente da API..." -ForegroundColor Cyan

# Caminho do NSwag (instalado via NuGet)
$nswagPath = "$env:USERPROFILE\.nuget\packages\nswag.msbuild\14.2.0\tools\Net80\dotnet-nswag.dll"

if (-Not (Test-Path $nswagPath)) {
    Write-Host "NSwag nao encontrado. Restaurando pacotes..." -ForegroundColor Yellow
    dotnet restore
}

# Verificar se o backend esta rodando
try {
    $response = Invoke-WebRequest -Uri "http://localhost:5000/swagger/v1/swagger.json" -UseBasicParsing -TimeoutSec 5
    Write-Host "Backend encontrado!" -ForegroundColor Green
} catch {
    Write-Host "AVISO: Backend nao esta rodando em http://localhost:5000" -ForegroundColor Yellow
    Write-Host "Certifique-se de que o backend esteja rodando antes de gerar o cliente." -ForegroundColor Yellow
    exit 1
}

# Gerar o cliente
dotnet $nswagPath run nswag.json

if ($LASTEXITCODE -eq 0) {
    Write-Host "Cliente da API gerado com sucesso em ApiClient/Generated/ApiClient.g.cs" -ForegroundColor Green
} else {
    Write-Host "Erro ao gerar cliente da API" -ForegroundColor Red
    exit 1
}
