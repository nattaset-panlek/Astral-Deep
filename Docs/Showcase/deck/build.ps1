# Build both decks: python writes the command files, deckcraft-cli saves .deckcraft + .pdf and preview PNGs.
# Run from anywhere: powershell -File Docs\Showcase\deck\build.ps1
$ErrorActionPreference = "Stop"
$here = $PSScriptRoot
$cli = "D:\Program Files\ArtCraft\DeckCraft\deckcraft-cli.exe"
$decks = @(
    @{ Script = "build_deck.py"; Cmds = "deck_cmds.txt"; Out = "AstralDeep_VerticalSlice" },
    @{ Script = "build_concept.py"; Cmds = "concept_cmds.txt"; Out = "AstralDeep_Concept" }
)
foreach ($d in $decks) {
    python "$here\$($d.Script)"
    $cmds = "$here\$($d.Cmds)"
    $preview = "$here\preview\$($d.Out)"
    New-Item -ItemType Directory -Force $preview | Out-Null
    Remove-Item "$preview\*.png" -ErrorAction SilentlyContinue
    # the export goes in a command file: Windows PowerShell 5.1 mangles quoted JSON passed to a native exe
    $withExport = "$env:TEMP\$($d.Cmds)"
    Get-Content $cmds -Encoding UTF8 | Set-Content $withExport -Encoding UTF8
    Add-Content $withExport -Encoding UTF8 ('file.export={"path":"' + ("$preview\slide.png" -replace '\\', '/') + '","all":true,"scale":2}')
    & $cli run --cmd-file $withExport --save "$here\$($d.Out).deckcraft"
    & $cli run --cmd-file $cmds --save "$here\$($d.Out).pdf"
}
