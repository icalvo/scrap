# Registers the Chrome Native Messaging host for scrap site-config (Windows).
# Usage:
#   .\install-host.ps1 -ExtensionId <id from chrome://extensions>
# Optional:
#   .\install-host.ps1 -ExtensionId <id> -Browser Chrome

[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string] $ExtensionId,

    [ValidateSet('Chrome', 'Edge')]
    [string] $Browser = 'Chrome'
)

$ErrorActionPreference = 'Stop'
$here = $PSScriptRoot
$hostPs1 = Join-Path $here 'scrap_extension_host.ps1'
if (-not (Test-Path $hostPs1)) {
    throw "Missing host script: $hostPs1"
}

# Wrapper .cmd so Chrome can launch without powershell policy issues
$cmdPath = Join-Path $here 'scrap_extension_host.cmd'
@"
@echo off
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0scrap_extension_host.ps1"
"@ | Set-Content -Path $cmdPath -Encoding ASCII

$manifestPath = Join-Path $here 'com.icalvo.scrap.extension.installed.json'
$manifest = @{
    name            = 'com.icalvo.scrap.extension'
    description     = 'scrap site-config native host (traverse / resources)'
    path            = $cmdPath
    type            = 'stdio'
    allowed_origins = @("chrome-extension://$ExtensionId/")
} | ConvertTo-Json -Depth 5

Set-Content -Path $manifestPath -Value $manifest -Encoding UTF8

$regKey = if ($Browser -eq 'Edge') {
    'HKCU:\Software\Microsoft\Edge\NativeMessagingHosts\com.icalvo.scrap.extension'
}
else {
    'HKCU:\Software\Google\Chrome\NativeMessagingHosts\com.icalvo.scrap.extension'
}

New-Item -Path $regKey -Force | Out-Null
Set-ItemProperty -Path $regKey -Name '(default)' -Value $manifestPath

Write-Host "Installed native host for $Browser"
Write-Host "  Manifest: $manifestPath"
Write-Host "  Registry: $regKey"
Write-Host "Reload the extension, then use Ping host / scrap traverse in the side panel."
