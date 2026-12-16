$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$cli = Join-Path $root 'dist\shouji-cli.exe'
if (-not (Test-Path -LiteralPath $cli)) { throw ('missing ' + $cli + '; run scripts\build.ps1 first') }

$dir = Join-Path $root ('artifacts\cli-test-' + (Get-Date -Format 'yyyyMMdd-HHmmss') + '-' + $PID)
New-Item -ItemType Directory -Path $dir -Force | Out-Null
$notesPath = Join-Path $dir 'notes.json'

$utf8 = New-Object System.Text.UTF8Encoding($false)
try { [Console]::OutputEncoding = $utf8 } catch { }
$OutputEncoding = $utf8

$script:passed = 0
$script:failed = 0

function Check {
    param([bool]$Condition, [string]$Name)
    if ($Condition) {
        $script:passed++
        Write-Host ('PASS ' + $Name)
    } else {
        $script:failed++
        Write-Host ('FAIL ' + $Name)
    }
}

function InvokeCli {
    param([string[]]$CliArgs, [string]$StdinText)
    $previous = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try {
        if ($PSBoundParameters.ContainsKey('StdinText')) {
            $text = $StdinText | & $cli --data-dir $dir @CliArgs 2>&1 | Out-String
        } else {
            $text = & $cli --data-dir $dir @CliArgs 2>&1 | Out-String
        }
        $code = $LASTEXITCODE
    } finally {
        $ErrorActionPreference = $previous
    }
    return [pscustomobject]@{ Exit = $code; Out = $text }
}

function ReadNotes {
    return (Get-Content -LiteralPath $notesPath -Raw -Encoding UTF8 | ConvertFrom-Json)
}

# A little Unicode phrase built from code points so this script stays pure ASCII.
$phrase = ([char]0x6D4B).ToString() + ([char]0x8BD5).ToString() + ' cli note'

$r = InvokeCli @('search')
Check ($r.Exit -eq 0) 'empty search exit 0'
Check ($r.Out -match 'matches: 0') 'empty search reports zero matches'
Check (-not (Test-Path -LiteralPath $notesPath)) 'search does not create data file'

$r = InvokeCli @('add', 'preview only text')
Check ($r.Exit -eq 0) 'add preview exit 0'
Check ($r.Out -match 'PREVIEW add') 'add preview is labelled'
Check (-not (Test-Path -LiteralPath $notesPath)) 'add preview writes nothing'

$r = InvokeCli @('add', '--confirm', $phrase)
Check ($r.Exit -eq 0) 'add confirm exit 0'
$data = ReadNotes
Check (@($data.notes).Count -eq 1) 'add writes one note'
$fullId1 = $data.notes[0].id
$id1 = $fullId1.Substring(0, 8)
Check ($r.Out -match ('ADDED ' + $id1)) 'add reports short id'
Check ($data.notes[0].text -eq $phrase) 'add persists UTF-8 text'
Check ($data.notes[0].archived -ne $true -and $data.notes[0].isArchived -ne $true) 'new note is not archived'

$r = InvokeCli @('add', '--confirm', 'alpha beta gamma')
Check ($r.Exit -eq 0) 'second add exit 0'
$data = ReadNotes
Check (@($data.notes).Count -eq 2) 'second add persisted'
$id2 = $null
foreach ($n in @($data.notes)) { if ($n.id -ne $fullId1) { $id2 = $n.id.Substring(0, 8) } }
Check ($id2 -ne $null) 'second note id found'

$multi = 'line one' + "`n" + 'line two'
$r = InvokeCli @('add', '--confirm', '--stdin') $multi
Check ($r.Exit -eq 0) 'stdin add exit 0'
$data = ReadNotes
Check (@($data.notes).Count -eq 3) 'stdin add wrote a note'
$stdinNote = $null
foreach ($n in @($data.notes)) { if ($n.text -eq $multi) { $stdinNote = $n } }
Check ($stdinNote -ne $null) 'stdin multiline text keeps LF newlines'
$id3 = $stdinNote.id.Substring(0, 8)

$r = InvokeCli @('search', 'line two')
Check ($r.Exit -eq 0) 'search exit 0'
Check ($r.Out -match 'matches: 1') 'search finds multiline note'
Check ($r.Out -match $id3) 'search lists short id'

$r = InvokeCli @('search', '--limit', '2')
Check ($r.Out -match 'matches: 3') 'search reports total matches'
Check ($r.Out -match 'more; narrow the query') 'search reports truncation hint'

$r = InvokeCli @('search', '--view', 'archived')
Check ($r.Exit -eq 0 -and $r.Out -match 'matches: 0') 'archived view is separate from active'

$r = InvokeCli @('get', $id1)
Check ($r.Exit -eq 0) 'get exit 0'
Check ($r.Out.Contains('id: ' + $fullId1)) 'get prints full id'
Check ($r.Out.Contains($phrase)) 'get prints full text'

$r = InvokeCli @('edit', $id1, 'preview replacement')
Check ($r.Exit -eq 0) 'edit preview exit 0'
Check ($r.Out -match 'PREVIEW edit') 'edit preview is labelled'
$data = ReadNotes
Check ($data.notes[0].text -eq $phrase) 'edit preview writes nothing'

$edited = $phrase + ' edited'
$r = InvokeCli @('edit', $id1, '--confirm', $edited)
Check ($r.Exit -eq 0) 'edit confirm exit 0'
$data = ReadNotes
Check ($data.notes[0].text -eq $edited) 'edit confirm changes text'

$r = InvokeCli @('archive', $id1)
Check ($r.Exit -eq 0) 'archive preview exit 0'
Check ($r.Out -match 'PREVIEW archive') 'archive preview is labelled'
$data = ReadNotes
Check ($data.notes[0].isArchived -ne $true) 'archive preview writes nothing'

$r = InvokeCli @('archive', $id1, '--confirm')
Check ($r.Exit -eq 0) 'archive confirm exit 0'
$data = ReadNotes
Check ($data.notes[0].isArchived -eq $true) 'archive confirm sets flag'

$r = InvokeCli @('search', 'edited')
Check ($r.Out -match 'matches: 0') 'archived note left the active view'
$r = InvokeCli @('search', 'edited', '--view', 'archived')
Check ($r.Out -match 'matches: 1' -and $r.Out -match $id1) 'archived view lists the note'

$r = InvokeCli @('restore', $id1, '--confirm')
Check ($r.Exit -eq 0) 'restore confirm exit 0'
$data = ReadNotes
Check ($data.notes[0].isArchived -ne $true) 'restore confirm clears flag'
$r = InvokeCli @('search', 'edited')
Check ($r.Out -match 'matches: 1') 'restored note back in active view'

$r = InvokeCli @('get', 'zzzz')
Check ($r.Exit -eq 64) 'unknown id is a usage error (exit 64)'
$r = InvokeCli @('no-such-command')
Check ($r.Exit -eq 64) 'unknown command is a usage error (exit 64)'

Write-Host ''
Write-Host ('CLI_TEST passed=' + $script:passed + ' failed=' + $script:failed)
Write-Host ('data dir: ' + $dir)
if ($script:failed -gt 0) { exit 1 }
exit 0
