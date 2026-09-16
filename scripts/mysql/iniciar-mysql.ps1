<#
.SYNOPSIS
  Inicia un servidor MySQL local para desarrollo (sin requerir permisos de administrador).
.DESCRIPTION
  Usa el MySQL Server 8.4 instalado con winget y un directorio de datos en %LOCALAPPDATA%\FinanzasMySQL.
  La primera vez inicializa el directorio de datos y genera el my.ini.
#>
param(
    [string]$MySqlBin = 'C:\Program Files\MySQL\MySQL Server 8.4\bin',
    [int]$Puerto = 3306
)

$ErrorActionPreference = 'Stop'

$base = Join-Path $env:LOCALAPPDATA 'FinanzasMySQL'
$data = Join-Path $base 'data'
$ini = Join-Path $base 'my.ini'

New-Item -ItemType Directory -Force $base | Out-Null

if (-not (Test-Path $data)) {
    Write-Host 'Inicializando directorio de datos...'
    & "$MySqlBin\mysqld.exe" --initialize-insecure --datadir="$data" --console
}

if (-not (Test-Path $ini)) {
    @"
[mysqld]
basedir=$($MySqlBin -replace '\\bin$', '' -replace '\\', '/')
datadir=$($data -replace '\\', '/')
port=$Puerto
bind-address=127.0.0.1
character-set-server=utf8mb4
collation-server=utf8mb4_0900_ai_ci
"@ | Set-Content -Path $ini -Encoding ascii
}

if (Get-Process mysqld -ErrorAction SilentlyContinue) {
    Write-Host 'MySQL ya se está ejecutando.'
    return
}

Start-Process -FilePath "$MySqlBin\mysqld.exe" -ArgumentList "--defaults-file=`"$ini`"" -WindowStyle Hidden
Write-Host "MySQL iniciado en 127.0.0.1:$Puerto (datos: $data)"
