#requires -version 7
<#
.SYNOPSIS
    Checks that site pages hold the text they held at a base commit, once the parts a change of presentation may alter
    are removed, so a change of layout or markup drops, adds and moves no word. A one-off tool a plan's steps run to
    prove a change of presentation: build/gate.ps1 does not run it, and no test covers it, on purpose. Compare line by
    line, the default, when the change keeps every line break; add -Words when it moves words from one line to another,
    such as a rewrapped paragraph or headings turned into a list.
.DESCRIPTION
    Reads each page at -Base, with git show, and in the working tree, removes every match of each -Ignore pattern from
    every line of both, and compares what is left line by line, case-sensitively; with -Words, it compares the words
    left, each run of characters between whitespace, in order across line breaks instead. Prints nothing and exits 0
    when every page matches; otherwise prints 'Site page text: FAILED.' and, for each page that differs, its path and
    its first line that differs, or with -Words its first word that differs, and exits 1. A page missing at -Base or in
    the working tree differs.
.PARAMETER Base
    The commit the pages are compared with, such as a plan's base commit.
.PARAMETER Path
    The pages, from the repository root, such as docs/site/start/limits.mdx.
.PARAMETER Ignore
    Regular expressions, matched case-sensitively; each match is removed from every line before the comparison.
.PARAMETER Words
    Compares each page's words in order, across line breaks, instead of its lines, so a change that moves words from
    one line to another, or adds or removes only whitespace, line breaks or empty lines, passes.
.EXAMPLE
    ./build/Test-SitePageText.ps1 -Base 0123abc -Path docs/site/start/limits.mdx -Ignore '(?<=^\s*\x60{3}.*)\swrap(?=\s|$)'
.EXAMPLE
    ./build/Test-SitePageText.ps1 -Base 0123abc -Path docs/site/guides/verify-a-mac.mdx -Words -Ignore '^#{3} ', '^- '
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Base,
    [Parameter(Mandatory)][string[]]$Path,
    [string[]]$Ignore = @(),
    [switch]$Words
)
$ErrorActionPreference = 'Stop'
# git show writes UTF-8, which PowerShell reads in the console's encoding: on Windows that is not UTF-8, and a line
# with a character outside ASCII would differ from the same line read from the file.
$encoding = [Console]::OutputEncoding
[Console]::OutputEncoding = [Text.UTF8Encoding]::new($false)
Push-Location -LiteralPath (Split-Path -Parent $PSScriptRoot)
try {
    $problems = foreach ($page in $Path) {
        $before = @(git show "${Base}:$page" 2>$null)
        if ($LASTEXITCODE) { "${page}: not found at $Base"; continue }
        if (-not (Test-Path -LiteralPath $page)) { "${page}: not found in the working tree"; continue }
        $after = @(Get-Content -LiteralPath $page)
        foreach ($pattern in $Ignore) {
            $before = @($before | ForEach-Object { $_ -creplace $pattern, '' })
            $after = @($after | ForEach-Object { $_ -creplace $pattern, '' })
        }
        if ($Words) {
            # Each page's words in order, so a line break, a run of whitespace or an empty line never differs.
            $before = @(($before -join "`n") -split '\s+' | Where-Object { $_ -ne '' })
            $after = @(($after -join "`n") -split '\s+' | Where-Object { $_ -ne '' })
        }
        $count = [Math]::Max($before.Count, $after.Count)
        for ($index = 0; $index -lt $count; $index++) {
            if ($before[$index] -cne $after[$index]) {
                $at = if ($Words) { " word $($index + 1)" } else { "$($index + 1)" }
                "${page}:${at}: was '$($before[$index])', is '$($after[$index])'"
                break
            }
        }
    }
    if ($problems) { 'Site page text: FAILED.'; $problems; exit 1 }
}
finally {
    Pop-Location
    [Console]::OutputEncoding = $encoding
}
