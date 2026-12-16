$wshShell = New-Object -ComObject WScript.Shell
$desktopPath = [System.Environment]::GetFolderPath('Desktop')
$shortcutPath = Join-Path $desktopPath "Reset Webcam Zoom.lnk"
$targetPath = Join-Path $PSScriptRoot "CamMgr.exe"

$shortcut = $wshShell.CreateShortcut($shortcutPath)
$shortcut.TargetPath = $targetPath
$shortcut.Arguments = "--reset"
$shortcut.WorkingDirectory = $PSScriptRoot
$shortcut.Description = "Reset Webcam Zoom to 0"
$shortcut.IconLocation = "$targetPath,0"
$shortcut.Save()

Write-Host "Desktop shortcut created successfully at: $shortcutPath"
