# Removes the MyRig XR OpenXR layer registration (HKCU and HKLM) and binaries.
# Keeps config.ini. Asks for admin to clean the machine-wide (HKLM) entry.
param([string]$Root = (Join-Path $env:LOCALAPPDATA 'XRWindowPanels'))

$isAdmin = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $isAdmin) {
  $p = Start-Process powershell -Verb RunAs -Wait -PassThru -ArgumentList "-NoProfile -ExecutionPolicy Bypass -File `"$PSCommandPath`" -Root `"$Root`""
  exit $p.ExitCode
}

$manifest = Join-Path $Root 'bin\XR_APILAYER_NOVENDOR_window_panels.json'
foreach ($hive in 'HKLM:', 'HKCU:') {
  $key = "$hive\SOFTWARE\Khronos\OpenXR\1\ApiLayers\Implicit"
  if (Test-Path $key) { Remove-ItemProperty -Path $key -Name $manifest -ErrorAction SilentlyContinue }
}
Remove-Item -Recurse -Force (Join-Path $Root 'bin') -ErrorAction SilentlyContinue
foreach ($name in 'MyRig XR', 'XR Window Panels') {  # the second is the name used until 0.10
  Remove-Item (Join-Path ([Environment]::GetFolderPath('Desktop')) "$name.lnk") -ErrorAction SilentlyContinue
}
# What MyRigXR-Setup.exe adds
Remove-Item (Join-Path ([Environment]::GetFolderPath('Programs')) 'MyRig XR.lnk') -ErrorAction SilentlyContinue
Remove-Item (Join-Path $Root 'MyRigXR-Uninstall.exe') -ErrorAction SilentlyContinue
Remove-Item 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\MyRigXR' -Recurse -ErrorAction SilentlyContinue
Remove-ItemProperty -Path 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run' -Name 'XRWindowPanels' -ErrorAction SilentlyContinue
Write-Host 'Uninstalled (config.ini kept).' -ForegroundColor Green
Read-Host 'Press Enter to close'
