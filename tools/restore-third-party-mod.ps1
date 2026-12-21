# Puts jeremdo95's VoiceOfCardsAccess (found on the laptop) back into The Isle Dragon Roars and takes ours out.
$ErrorActionPreference='Stop'
$m="$((Get-Content "$PSScriptRoot\steam.txt").Trim())\VoiceofCardsTheIsleDragonRoars\Mods"
$ours="$m\VoiceOfCards.Accessibility.dll"; if(Test-Path $ours){ Remove-Item $ours -Confirm:$false }
Copy-Item "$(Split-Path $PSScriptRoot)\backup\2026-12-20\third-party-mod\VoiceOfCardsAccess.dll" $m
'VoiceOfCardsAccess is back in place.'
