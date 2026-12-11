#requires -version 7
<#
.SYNOPSIS
    Checks that every code block on the documentation site wraps its long lines: each fenced block in a page under
    docs/site carries wrap in its info string.
.DESCRIPTION
    A code line longer than the page's content column makes the reader scroll sideways, and in a window 1280 px wide a
    line of about 80 characters already does, so every block wraps instead, whatever the length of its lines. The
    site's toolchain passes wrap on to the code block (NCodeGroup/docs CONTRACT.md section 4).

    A block opens with a fence, a line of three or more backticks or tildes after any indentation, and closes with a
    line of only the same character, at least as long; a line inside a block opens none, so a block can show another
    block's syntax as text. A block whose info string, the rest of its opening fence, starts with a language carries
    wrap there, as a word of its own outside a quoted value such as title="…".

    Reads every .mdx file under docs/site. Prints nothing when every block wraps; otherwise prints 'Site code: FAILED.'
    and one line per block that does not, and exits 1. Finding no page is a problem too, so a broken listing fails
    instead of passing. build/gate.ps1 runs it.
.PARAMETER Root
    The repository root; build/Test-AssertSiteCodeWraps.ps1 points it at a fixture folder.
#>
[CmdletBinding()]
param([string]$Root = (Split-Path -Parent $PSScriptRoot))
$ErrorActionPreference = 'Stop'
Push-Location -LiteralPath $Root
try {
    $site = Join-Path (Get-Location).Path 'docs/site'
    $pages = @(if (Test-Path -LiteralPath $site) { Get-ChildItem -LiteralPath $site -Recurse -File -Filter '*.mdx' | Sort-Object FullName })
    $problems = [Collections.Generic.List[string]]::new()
    if (-not $pages.Count) { $problems.Add('No page under docs/site.') }
    foreach ($page in $pages) {
        $name = [IO.Path]::GetRelativePath((Get-Location).Path, $page.FullName).Replace('\', '/')
        # The fence of the block the line is in, such as ``` or ~~~~, or '' outside a block.
        $open = ''
        $number = 0
        foreach ($line in Get-Content -LiteralPath $page.FullName) {
            $number++
            if ($open) {
                if ($line -cmatch '^\s*(`{3,}|~{3,})\s*$' -and $Matches[1][0] -ceq $open[0] -and $Matches[1].Length -ge $open.Length) { $open = '' }
                continue
            }
            if ($line -cnotmatch '^\s*(`{3,}|~{3,})(.*)$') { continue }
            $open = $Matches[1]
            $info = $Matches[2] -creplace '"[^"]*"', '' -creplace "'[^']*'", ''
            if ($info -cmatch '^\s*[A-Za-z]' -and $info -cnotmatch '\swrap(\s|$)') { $problems.Add("${name}:${number}: the code block does not wrap; add wrap to its info string") }
        }
    }
    if ($problems.Count) { 'Site code: FAILED.'; $problems; exit 1 }
}
finally { Pop-Location }
