<#
.SYNOPSIS
  Desinstala PassDesk del usuario actual.

.DESCRIPTION
  Elimina el programa y sus accesos directos. La bóveda cifrada (%LOCALAPPDATA%\PassDesk) se CONSERVA
  salvo que se indique -RemoveData; en ese caso se pide escribir BORRAR para confirmar, porque la
  eliminación de la bóveda no se puede deshacer (exporta antes una copia de seguridad si la necesitas).
#>
param(
    [string]$InstallDir = (Join-Path $env:LOCALAPPDATA "Programs\PassDesk"),
    [switch]$RemoveData
)

$ErrorActionPreference = "Stop"

$running = Get-Process -Name PassDesk -ErrorAction SilentlyContinue
if ($running) { throw "Cierra PassDesk antes de desinstalarlo (si está en la bandeja del sistema: icono › Salir)." }

foreach ($link in @(
        (Join-Path ([Environment]::GetFolderPath("Programs")) "PassDesk.lnk"),
        (Join-Path ([Environment]::GetFolderPath("Desktop")) "PassDesk.lnk"))) {
    if (Test-Path $link) { Remove-Item $link -Force }
}

# Registro del conector de navegadores (extensión de PassDesk), si se instaló con install-browser.ps1. El programa se borra
# más abajo; sin esto, el navegador seguiría apuntando a un conector que ya no existe. No toca los datos.
$browserScript = Join-Path $PSScriptRoot "uninstall-browser.ps1"
if (Test-Path $browserScript) { & $browserScript -InstallDir $InstallDir }

# Entrada de «Iniciar con Windows», si se activó en Ajustes desde esta copia. La de otra copia de PassDesk (winget, una
# carpeta descomprimida) no se toca.
$runKey = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Run"
$startupEntry = (Get-ItemProperty -Path $runKey -Name "PassDesk" -ErrorAction SilentlyContinue).PassDesk
if ($startupEntry -and $startupEntry.StartsWith("`"$(Join-Path $InstallDir 'PassDesk.exe')`"", [StringComparison]::OrdinalIgnoreCase)) {
    Remove-ItemProperty -Path $runKey -Name "PassDesk"
}

if (Test-Path (Join-Path $InstallDir "PassDesk.exe")) {
    Remove-Item $InstallDir -Recurse -Force
    Write-Host "Programa eliminado de $InstallDir" -ForegroundColor Green
}
else {
    Write-Host "No se encontró PassDesk en $InstallDir"
}

$data = Join-Path $env:LOCALAPPDATA "PassDesk"
if ($RemoveData -and (Test-Path $data)) {
    $answer = Read-Host "Se borrará la bóveda cifrada en $data. Escribe BORRAR para confirmar"
    if ($answer -ceq "BORRAR") {
        Remove-Item $data -Recurse -Force
        Write-Host "Datos eliminados." -ForegroundColor Yellow
    }
    else {
        Write-Host "Datos conservados."
    }
}
elseif (Test-Path $data) {
    Write-Host "Tus datos cifrados se conservan en $data"
}
