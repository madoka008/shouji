$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$cli = Join-Path $root 'dist\shouji-cli.exe'
$core = Join-Path $root 'dist\ShouJi.Core.dll'
if (-not (Test-Path -LiteralPath $cli)) { throw ('missing ' + $cli + '; run scripts\build.ps1 first') }
if (-not (Test-Path -LiteralPath $core)) { throw ('missing ' + $core + '; run scripts\build.ps1 first') }

$outDir = Join-Path $root ('artifacts\benchmark-ai-channel-' + (Get-Date -Format 'yyyyMMdd-HHmmss'))
$dataDir = Join-Path $outDir 'data'
New-Item -ItemType Directory -Path $dataDir -Force | Out-Null
$notesPath = Join-Path $dataDir 'notes.json'

$utf8 = New-Object System.Text.UTF8Encoding($false)
try { [Console]::OutputEncoding = $utf8 } catch { }
$OutputEncoding = $utf8
Add-Type -Path $core

$noteCount = 200
$needleEvery = 10
$filler = 'Synthetic note body for measuring the shouji AI channel. It talks about milk, meetings, schedules and ideas. '

$store = New-Object -TypeName ShouJi.Core.NoteStore -ArgumentList $notesPath
$sw = [System.Diagnostics.Stopwatch]::StartNew()
for ($i = 0; $i -lt $noteCount; $i++) {
    $tag = ''
    if (($i % $needleEvery) -eq 0) { $tag = ' needle' }
    $body = 'Bench ' + $i + $tag + "`n" + $filler + $filler + ' item=' + $i
    [void]$store.Add($body)
}
$sw.Stop()
$generateMs = [Math]::Round($sw.Elapsed.TotalMilliseconds, 1)

function InvokeCliText {
    param([string[]]$CliArgs)
    $previous = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try {
        $out = & $cli --data-dir $dataDir @CliArgs 2>$null | Out-String
        $exit = $LASTEXITCODE
    } finally {
        $ErrorActionPreference = $previous
    }
    if ($exit -ne 0) { throw ('cli failed (' + $exit + '): ' + ($CliArgs -join ' ')) }
    return $out
}

function MeasureCli {
    param([string[]]$CliArgs, [int]$Runs = 5)
    $times = New-Object System.Collections.ArrayList
    $lastText = ''
    for ($r = 0; $r -lt $Runs; $r++) {
        $watch = [System.Diagnostics.Stopwatch]::StartNew()
        $lastText = InvokeCliText $CliArgs
        $watch.Stop()
        [void]$times.Add([Math]::Round($watch.Elapsed.TotalMilliseconds, 1))
    }
    $sorted = @($times | Sort-Object)
    $median = $sorted[[int][Math]::Floor($sorted.Count / 2)]
    return [pscustomobject]@{ Text = $lastText; Min = $sorted[0]; Median = $median; All = ($times -join ',') }
}

function MeasureLocal {
    param([scriptblock]$Action, [int]$Runs = 5)
    $times = New-Object System.Collections.ArrayList
    for ($r = 0; $r -lt $Runs; $r++) {
        $watch = [System.Diagnostics.Stopwatch]::StartNew()
        & $Action | Out-Null
        $watch.Stop()
        [void]$times.Add([Math]::Round($watch.Elapsed.TotalMilliseconds, 2))
    }
    $sorted = @($times | Sort-Object)
    return [pscustomobject]@{ Min = $sorted[0]; Median = $sorted[[int][Math]::Floor($sorted.Count / 2)]; All = ($times -join ',') }
}

$bytes = [System.IO.File]::ReadAllBytes($notesPath)
$whole = [System.IO.File]::ReadAllText($notesPath, $utf8)

$localLoad = MeasureLocal -Action { $l = New-Object -TypeName ShouJi.Core.NoteStore -ArgumentList $notesPath } -Runs 5
$localRead = MeasureLocal -Action { $t = [System.IO.File]::ReadAllText($notesPath, $utf8) } -Runs 5

$helpRun = MeasureCli -CliArgs @('help') -Runs 5
$searchRun = MeasureCli -CliArgs @('search', 'needle', '--limit', '5') -Runs 5
$searchOut = $searchRun.Text

$idMatch = [regex]::Match($searchOut, '(?m)^([0-9a-f]{8})\s')
if (-not $idMatch.Success) { throw 'could not parse a short id from search output' }
$shortId = $idMatch.Groups[1].Value

$getRun = MeasureCli -CliArgs @('get', $shortId) -Runs 5
$getOut = $getRun.Text
$fullMatch = [regex]::Match($getOut, 'id: ([0-9a-f]{32})')
if (-not $fullMatch.Success) { throw 'could not parse the full id from get output' }
$fullId = $fullMatch.Groups[1].Value

$one = $store.Get($fullId)
$newText = $one.Text + "`n[benchmark edit]"
$previewRun = MeasureCli -CliArgs @('edit', $shortId, $newText) -Runs 3
$confirmRun = MeasureCli -CliArgs @('edit', $shortId, '--confirm', $newText) -Runs 3

$searchChars = $searchOut.Trim().Length
$getChars = $getOut.Trim().Length
$readNew = $searchChars + $getChars
$previewChars = $previewRun.Text.Trim().Length
$confirmChars = $confirmRun.Text.Trim().Length
$writeNew = $previewChars + $confirmChars

$fileBytes = $bytes.Length
$wholeChars = $whole.Length
$readReduction = [Math]::Round((1 - ($readNew / $wholeChars)) * 100, 1)
$writeReduction = [Math]::Round((1 - ($writeNew / $wholeChars)) * 100, 1)
$readRatio = [Math]::Round($wholeChars / $readNew, 1)
$writeRatio = [Math]::Round($wholeChars / $writeNew, 1)

$summary = @(
    'shouji AI channel benchmark'
    ('date: ' + (Get-Date -Format 'yyyy-MM-dd HH:mm:ss'))
    ('notes: ' + $noteCount + ' (synthetic, needle every ' + $needleEvery + 'th note)')
    ('notes.json: ' + $fileBytes + ' bytes, ' + $wholeChars + ' chars; generation ' + $generateMs + ' ms')
    ''
    'READ PATH (AI context size)'
    ('  old whole-file read: ' + $wholeChars + ' chars')
    ('  new CLI search --limit 5: ' + $searchChars + ' chars')
    ('  new CLI get <id>: ' + $getChars + ' chars')
    ('  new search + get one: ' + $readNew + ' chars')
    ('  reduction: ' + $readReduction + ' %; ratio: x' + $readRatio)
    ''
    'WRITE PATH (AI context size, edit one note via preview then confirm)'
    ('  old whole-file read (baseline): ' + $wholeChars + ' chars')
    ('  new edit preview: ' + $previewChars + ' chars')
    ('  new edit confirm: ' + $confirmChars + ' chars')
    ('  new preview + confirm: ' + $writeNew + ' chars')
    ('  reduction: ' + $writeReduction + ' %; ratio: x' + $writeRatio)
    ''
    'TIMING (ms; median and all runs; includes PowerShell pipeline decoding)'
    ('  in-process full NoteStore load: median ' + $localLoad.Median + ' all ' + $localLoad.All)
    ('  in-process File.ReadAllText: median ' + $localRead.Median + ' all ' + $localRead.All)
    ('  CLI help (process startup baseline): median ' + $helpRun.Median + ' all ' + $helpRun.All)
    ('  CLI search --limit 5: median ' + $searchRun.Median + ' all ' + $searchRun.All)
    ('  CLI get: median ' + $getRun.Median + ' all ' + $getRun.All)
    ('  CLI edit preview: median ' + $previewRun.Median + ' all ' + $previewRun.All)
    ('  CLI edit confirm: median ' + $confirmRun.Median + ' all ' + $confirmRun.All)
    ''
    'NOTES'
    '  chars = .NET string length of the text an AI would need to read; no tokenizer is available here.'
    '  old path = reading the entire notes.json; timing of old path is in-process only.'
    '  new path timing is one CLI process per command, including .NET Framework startup.'
    '  data directory is under artifacts\ and contains only synthetic notes.'
)
$summaryText = ($summary -join "`r`n") + "`r`n"
[System.IO.File]::WriteAllText((Join-Path $outDir 'summary.txt'), $summaryText, $utf8)
Write-Host $summaryText
Write-Host ('result dir: ' + $outDir)
