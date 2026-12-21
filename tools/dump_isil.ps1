# Dumps pseudo-assembly (ISIL) of the three games at the same time. Read-only on the game folders.
$p="$(Split-Path $PSScriptRoot)\re"; $b=(Get-Content "$PSScriptRoot\steam.txt").Trim()
$games=[ordered]@{isle='VoiceofCardsTheIsleDragonRoars';maiden='VoiceofCardsTheForsakenMaiden';beasts='VoiceofCardsTheBeastsofBurden'}
$exe="$b\$($games.isle)\MelonLoader\Dependencies\Il2CppAssemblyGenerator\Cpp2IL\Cpp2IL.exe"
$run=foreach($d in $games.Keys){
  $x=Start-Process $exe -ArgumentList "--game-path `"$b\$($games[$d])`" --output-as isil --output-to `"$p\$d\isil`"" -WorkingDirectory $p -RedirectStandardOutput "$p\$d\isil.log" -RedirectStandardError "$p\$d\isil.err" -NoNewWindow -PassThru
  $null=$x.Handle; [pscustomobject]@{Id=$d;P=$x} }
foreach($r in $run){ $r.P.WaitForExit(); $f=Get-ChildItem "$p\$($r.Id)\isil" -Recurse -File; "{0}: exit {1}, {2} files, {3:N0} MB" -f $r.Id,$r.P.ExitCode,$f.Count,(($f|Measure-Object Length -Sum).Sum/1MB) }
