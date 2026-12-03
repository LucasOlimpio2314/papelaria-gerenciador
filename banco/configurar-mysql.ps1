# Configura o MySQL Server 8.4 como servico Windows (executar como administrador)
$ErrorActionPreference = 'Stop'
$log     = Join-Path $PSScriptRoot 'configurar-mysql.log'
Start-Transcript -Path $log -Force | Out-Null
try {
  $base    = 'C:\Program Files\MySQL\MySQL Server 8.4'
  $cfgDir  = 'C:\ProgramData\MySQL\MySQL Server 8.4'
  $dataDir = Join-Path $cfgDir 'Data'
  $ini     = Join-Path $cfgDir 'my.ini'

  New-Item -ItemType Directory -Force $cfgDir | Out-Null

  $conteudo = @"
[mysqld]
basedir="$($base -replace '\\','/')"
datadir="$($dataDir -replace '\\','/')"
port=3306
bind-address=127.0.0.1
character-set-server=utf8mb4
collation-server=utf8mb4_0900_ai_ci
default-time-zone='-03:00'
max_connections=100

[client]
port=3306
default-character-set=utf8mb4
"@
  [IO.File]::WriteAllText($ini, $conteudo, (New-Object Text.UTF8Encoding $false))

  if (-not (Test-Path (Join-Path $dataDir 'mysql'))) {
    & "$base\bin\mysqld.exe" --defaults-file="$ini" --initialize-insecure --console
    if ($LASTEXITCODE -ne 0) { throw "Falha ao inicializar datadir ($LASTEXITCODE)" }
  }

  if (-not (Get-Service MySQL84 -ErrorAction SilentlyContinue)) {
    & "$base\bin\mysqld.exe" --install MySQL84 --defaults-file="$ini"
    if ($LASTEXITCODE -ne 0) { throw "Falha ao instalar servico ($LASTEXITCODE)" }
  }
  Start-Service MySQL84
  Get-Service MySQL84 | Format-List Name, Status, StartType
  'OK'
} catch {
  "ERRO: $_"
} finally {
  Stop-Transcript | Out-Null
}
