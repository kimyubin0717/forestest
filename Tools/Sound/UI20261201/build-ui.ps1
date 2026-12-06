$ErrorActionPreference = 'Stop'
$soundTool = Join-Path $env:USERPROFILE '.sound-skill/sfx.cmd'
$projectRoot = (Resolve-Path (Join-Path $PSScriptRoot '../../..')).Path
$outputFolder = Join-Path $projectRoot 'Assets/Sound/UI'
& $soundTool select -o (Join-Path $outputFolder 'UI_Select.wav') --dur 0.10 --pitch -8 --volume -14 --fade-in 0.012 --fade-out 0.035
& $soundTool select -o (Join-Path $outputFolder 'UI_Cancel.wav') --dur 0.12 --pitch -10 --volume -15 --fade-in 0.012 --fade-out 0.04
& $soundTool select -o (Join-Path $outputFolder 'UI_Denied.wav') --dur 0.14 --pitch -12 --volume -16 --fade-in 0.014 --fade-out 0.045
