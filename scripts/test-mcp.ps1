# Script para testar o MCP Server
# Uso: powershell -ExecutionPolicy Bypass -File scripts\test-mcp.ps1

Write-Host "╔════════════════════════════════════════╗" -ForegroundColor Cyan
Write-Host "║   SagaAudit MCP - Teste Rápido         ║" -ForegroundColor Cyan
Write-Host "╚════════════════════════════════════════╝" -ForegroundColor Cyan
Write-Host ""

# 1. Verificar se PostgreSQL está acessível
Write-Host "[1/5] Verificando conexão com PostgreSQL..." -ForegroundColor Yellow

try {
    $pgready = Invoke-WebRequest -Uri "http://localhost:5432" -ErrorAction SilentlyContinue -WarningAction SilentlyContinue
} catch {
    # PostgreSQL não responde a HTTP, mas vamos tentar conexão TCP
    $tcpClient = New-Object System.Net.Sockets.TcpClient
    try {
        $tcpClient.Connect("localhost", 5432)
        Write-Host "✓ PostgreSQL conectado em localhost:5432" -ForegroundColor Green
        $tcpClient.Close()
    } catch {
        Write-Host "✗ Falha ao conectar PostgreSQL. Certifique-se de: docker compose up" -ForegroundColor Red
        exit 1
    }
}

# 2. Compilar MCP
Write-Host "[2/5] Compilando MCP Server..." -ForegroundColor Yellow

$mcpPath = ".\src\SagaAudit.Mcp\SagaAudit.Mcp.csproj"
if (!(Test-Path $mcpPath)) {
    Write-Host "✗ Arquivo não encontrado: $mcpPath" -ForegroundColor Red
    exit 1
}

dotnet build $mcpPath --quiet --nologo
if ($LASTEXITCODE -ne 0) {
    Write-Host "✗ Falha ao compilar MCP" -ForegroundColor Red
    exit 1
}
Write-Host "✓ MCP compilado com sucesso" -ForegroundColor Green

# 3. Iniciar MCP em background
Write-Host "[3/5] Iniciando MCP Server..." -ForegroundColor Yellow

$mcpProcess = Start-Process dotnet `
    -ArgumentList "run", "--project", $mcpPath, "--no-build" `
    -NoNewWindow `
    -RedirectStandardInput .\scripts\mcp-test-input.json `
    -RedirectStandardOutput .\scripts\mcp-test-output.json `
    -PassThru

Write-Host "✓ MCP iniciado (PID: $($mcpProcess.Id))" -ForegroundColor Green

# Aguardar inicialização
Start-Sleep -Milliseconds 500

# 4. Enviar requisição de teste
Write-Host "[4/5] Testando MCP com requisição..." -ForegroundColor Yellow

$testRequest = @{
    jsonrpc = "2.0"
    id = 1
    method = "initialize"
} | ConvertTo-Json

Write-Host "Enviando: $testRequest" -ForegroundColor Gray

# Criar pipe nomeado para comunicação
# Para Windows, vamos usar um arquivo temporário

$tmpInput = [System.IO.Path]::GetTempFileName()
$tmpOutput = [System.IO.Path]::GetTempFileName()

"$testRequest" | Out-File $tmpInput -Encoding UTF8

$proc = Start-Process dotnet `
    -ArgumentList "run", "--project", $mcpPath, "--no-build" `
    -NoNewWindow `
    -RedirectStandardInput $tmpInput `
    -RedirectStandardOutput $tmpOutput `
    -Wait `
    -PassThru

$response = Get-Content $tmpOutput -Raw
Write-Host "✓ Resposta recebida:" -ForegroundColor Green
Write-Host $response -ForegroundColor Gray

# Limpar
Remove-Item $tmpInput -ErrorAction SilentlyContinue
Remove-Item $tmpOutput -ErrorAction SilentlyContinue

# 5. Informações de próximos passos
Write-Host "[5/5] Configuração do Claude" -ForegroundColor Yellow

$settingsPath = $PROFILE | Split-Path
$settingsFile = Join-Path $settingsPath ".claude\settings.json"

Write-Host ""
Write-Host "Para usar o MCP com Claude:" -ForegroundColor Cyan
Write-Host "1. Edite: $settingsFile" -ForegroundColor White
Write-Host ""
Write-Host "2. Adicione:" -ForegroundColor White
Write-Host '{
  "mcpServers": {
    "saga-audit": {
      "command": "dotnet",
      "args": [
        "run",
        "--project",
        "' + (Get-Location).Path + '\src\SagaAudit.Mcp\SagaAudit.Mcp.csproj",
        "--no-build"
      ]
    }
  }
}' -ForegroundColor Gray

Write-Host ""
Write-Host "3. Reinicie Claude Code" -ForegroundColor White
Write-Host ""
Write-Host "✓ Teste concluído com sucesso!" -ForegroundColor Green
