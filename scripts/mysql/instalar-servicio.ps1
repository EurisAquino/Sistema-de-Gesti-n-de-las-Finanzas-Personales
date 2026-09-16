<#
.SYNOPSIS
  Registra el MySQL local como servicio de Windows para que inicie automáticamente.
  Ejecutar en una consola de PowerShell como Administrador, después de iniciar-mysql.ps1.
#>
param(
    [string]$MySqlBin = 'C:\Program Files\MySQL\MySQL Server 8.4\bin',
    [string]$NombreServicio = 'FinanzasMySQL'
)

$ErrorActionPreference = 'Stop'
$ini = Join-Path $env:LOCALAPPDATA 'FinanzasMySQL\my.ini'

if (-not (Test-Path $ini)) {
    throw "No existe $ini. Ejecute primero scripts\mysql\iniciar-mysql.ps1."
}

Get-Process mysqld -ErrorAction SilentlyContinue | ForEach-Object {
    & "$MySqlBin\mysqladmin.exe" -u root shutdown 2>$null
}

& "$MySqlBin\mysqld.exe" --install $NombreServicio --defaults-file="$ini"
Start-Service $NombreServicio
Write-Host "Servicio '$NombreServicio' instalado e iniciado."
