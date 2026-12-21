# New machine setup: backs up the saves and Steam cloud copies, then installs MelonLoader 0.7.3 and steam_appid.txt
# (development only: lets the games start from their exe) into each game folder that has none. Never overwrites a file.
$ErrorActionPreference='Stop'
$proj=Split-Path $PSScriptRoot; $common=(Get-Content "$PSScriptRoot\steam.txt").Trim(); $steam=Split-Path (Split-Path $common)
$bk="$proj\backup\$(Get-Date -Format yyyy-MM-dd)-$env:COMPUTERNAME"
if(Get-Process | Where-Object ProcessName -like 'VoiceofCards*'){ throw 'A Voice of Cards game is running; close it first.' }
Get-ChildItem "$env:USERPROFILE\Documents\My Games" -Directory -Filter 'VoiceofCards*' -ErrorAction SilentlyContinue | ForEach-Object { New-Item -ItemType Directory -Force "$bk\MyGames" | Out-Null; Copy-Item $_.FullName "$bk\MyGames\" -Recurse -Force }
$games=[ordered]@{VoiceofCardsTheIsleDragonRoars=1113570;VoiceofCardsTheForsakenMaiden=1748660;VoiceofCardsTheBeastsofBurden=1890740}
foreach($g in $games.Keys){
  $id=$games[$g]; $d="$common\$g"
  Get-ChildItem "$steam\userdata" -Directory | ForEach-Object { $u="$($_.FullName)\$id"; if(Test-Path $u){ $to="$bk\steam-userdata\$($_.Name)"; New-Item -ItemType Directory -Force $to | Out-Null; Copy-Item $u $to -Recurse -Force } }
  if(Test-Path "$d\version.dll"){ "$g already has a version.dll, left alone" } else {
    Copy-Item "$proj\downloads\melonloader\x64\*" $d -Recurse
    foreach($f in 'Mods','Plugins','UserData','UserLibs'){ New-Item -ItemType Directory -Force "$d\$f" | Out-Null } }
  if(-not (Test-Path "$d\steam_appid.txt")){ Set-Content "$d\steam_appid.txt" $id -NoNewline }
  "$g loader $(Test-Path "$d\version.dll"), appid $(Get-Content "$d\steam_appid.txt")"
}
"backup: $bk"
