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

# Comprobar permisos ANTES de detener nada: sin ellos no se puede instalar el servicio
# y MySQL quedaría apagado.
$principal = New-Object Security.Principal.WindowsPrincipal([Security.Principal.WindowsIdentity]::GetCurrent())
if (-not $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    throw 'Este script requiere una consola de PowerShell abierta como Administrador. MySQL no se ha detenido.'
}

if (Get-Service $NombreServicio -ErrorAction SilentlyContinue) {
    Start-Service $NombreServicio
    Write-Host "El servicio '$NombreServicio' ya existe; se ha iniciado."
    return
}

# En Windows mysqld se ejecuta como dos procesos (monitor + servidor): se apaga una sola vez
# y se espera a que ambos terminen. mysqladmin escribe en stderr, lo que con
# ErrorActionPreference = 'Stop' abortaría el script en PowerShell 5.1.
if (Get-Process mysqld -ErrorAction SilentlyContinue) {
    Write-Host 'Deteniendo la instancia de MySQL en ejecución...'
    $ErrorActionPreference = 'Continue'
    & "$MySqlBin\mysqladmin.exe" -h 127.0.0.1 -u root shutdown 2>&1 | Out-Null
    $ErrorActionPreference = 'Stop'

    for ($i = 0; $i -lt 30 -and (Get-Process mysqld -ErrorAction SilentlyContinue); $i++) {
        Start-Sleep -Milliseconds 500
    }
    if (Get-Process mysqld -ErrorAction SilentlyContinue) {
        throw 'MySQL no se detuvo a tiempo. Deténgalo manualmente y vuelva a ejecutar el script.'
    }
}

& "$MySqlBin\mysqld.exe" --install $NombreServicio --defaults-file="$ini"
if ($LASTEXITCODE -ne 0) {
    throw "No se pudo registrar el servicio '$NombreServicio' (código $LASTEXITCODE)."
}

Start-Service $NombreServicio
Write-Host "Servicio '$NombreServicio' instalado e iniciado."
