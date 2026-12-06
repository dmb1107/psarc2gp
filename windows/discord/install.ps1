# Builds the Discord status helper and starts it now and at every sign-in (a shortcut in the Startup folder;
# no admin rights, no registry). Run windows\install-discord.cmd
#   (or: powershell -ExecutionPolicy Bypass -File install.ps1 [-AppId <Discord Application ID>] [-Uninstall])
param([string]$AppId, [switch]$Uninstall)
$ErrorActionPreference = 'Stop'
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$exe = Join-Path $here 'bin\Psarc2gpDiscord.exe'
$startup = [Environment]::GetFolderPath('Startup')
$lnkPath = Join-Path $startup 'Guitar Pro Discord status (psarc2gp).lnk'

# stopping it disconnects from Discord, which clears the status
function Stop-Helper {
  $p = Get-Process Psarc2gpDiscord -ErrorAction SilentlyContinue
  if ($p) { $p | Stop-Process -Force; Start-Sleep -Milliseconds 500 }
}

if ($Uninstall) {
  Stop-Helper
  Remove-Item -LiteralPath $lnkPath -ErrorAction SilentlyContinue
  Write-Host 'Removed the Discord status helper.'
  exit 0
}

$dotnet = Get-Command dotnet -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
if (-not $dotnet) {
  Write-Host 'Building the helper needs the .NET SDK: winget install Microsoft.DotNet.SDK.10, then run this again.' -ForegroundColor Yellow
  exit 1
}

Write-Host 'Building...'
$env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
$env:DOTNET_NOLOGO = '1'
Stop-Helper
& $dotnet.Source build (Join-Path $here 'Psarc2gpDiscord.csproj') -c Release -nologo -v q
if ($LASTEXITCODE -ne 0) {
  Write-Host 'The build failed; see the messages above.' -ForegroundColor Yellow
  exit 1
}

$shell = New-Object -ComObject WScript.Shell
$lnk = $shell.CreateShortcut($lnkPath)
$lnk.TargetPath = $exe
$lnk.Arguments = $AppId
$lnk.WorkingDirectory = Split-Path -Parent $exe
$lnk.Description = 'Shows the song open in Guitar Pro as your Discord status'
$lnk.Save()
# Start it through Explorer, from the shortcut: a process started directly is a child of whatever ran this
# script and can be closed with it (started from Claude Code's shell, it died when the Claude app restarted)
Start-Process -FilePath explorer.exe -ArgumentList "`"$lnkPath`""

Write-Host ''
Write-Host 'Installed and running. While Guitar Pro is open, Discord shows the song as your status.' -ForegroundColor Green
Write-Host 'Discord: User Settings > Activity Privacy > "Share my activity" must be on.'
Write-Host 'If you added Guitar Pro under Registered Games, remove it there, or Discord shows it twice.'
Write-Host 'To remove: windows\uninstall-discord.cmd'
