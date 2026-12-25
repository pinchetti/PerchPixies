# Starts Johnny when Windows starts. Run with -Off to undo.
param([switch]$Off)
$exe = Join-Path (Split-Path $PSScriptRoot) 'bin\PerchPixies.exe'
$link = Join-Path ([Environment]::GetFolderPath('Startup')) 'PerchPixies.lnk'
if ($Off) { if (Test-Path $link) { Remove-Item $link }; 'Johnny no longer starts with Windows.'; exit }
$s = (New-Object -ComObject WScript.Shell).CreateShortcut($link)
$s.TargetPath = $exe; $s.WorkingDirectory = Split-Path $PSScriptRoot; $s.Description = 'Johnny, the first PerchPixie'; $s.Save()
$c = (New-Object -ComObject WScript.Shell).CreateShortcut($link)
"Shortcut: $link"; "Starts: $($c.TargetPath)"; "Program found: $(Test-Path $c.TargetPath)"
