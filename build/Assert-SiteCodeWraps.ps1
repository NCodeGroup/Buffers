#requires -version 7
<#
.SYNOPSIS
    Checks that every code block on the documentation site wraps its long lines: each fenced block in a page under
    docs/site carries wrap in its info string.
.DESCRIPTION
    A code line longer than the page's content column makes the reader scroll sideways, and in a window 1280 px wide a
    line of about 80 characters already does, so every block wraps instead, whatever the length of its lines. The
    site's toolchain passes wrap on to the code block (NCodeGroup/docs CONTRACT.md section 4).

    A block opens with a line of three backticks and a language, after any indentation; wrap is a word of its own in the
    rest of that line, outside a quoted value such as title="…". A line inside a block fenced with four or more
    backticks, which shows the syntax as text, opens no block.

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
        $outer = 0
        $number = 0
        foreach ($line in Get-Content -LiteralPath $page.FullName) {
            $number++
            if ($outer) {
                if ($line -cmatch "^\s*``{$outer,}\s*$") { $outer = 0 }
                continue
            }
            if ($line -cmatch '^\s*(`{4,})') { $outer = $Matches[1].Length; continue }
            if ($line -cnotmatch '^\s*```\s*[A-Za-z]') { continue }
            $info = $line -creplace '"[^"]*"', '' -creplace "'[^']*'", ''
            if ($info -cnotmatch '\swrap(\s|$)') { $problems.Add("${name}:${number}: the code block does not wrap; add wrap to its info string") }
        }
    }
    if ($problems.Count) { 'Site code: FAILED.'; $problems; exit 1 }
}
finally { Pop-Location }
