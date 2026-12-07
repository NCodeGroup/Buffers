#requires -version 7
<#
.SYNOPSIS
    Tests the source-link rules of build/SourceLink.ps1, offline.
.DESCRIPTION
    Covers Get-SourceLink for a source with one line, a range, an anchor, no line and no anchor, a branch and a label,
    and Get-ApiMapSourceProblem for an entry whose source is its link, whose href or label differs, whose source is a
    string, and whose source has no label. Each expected string is compared case-sensitively. Exits 1 on the first
    failed check. build/gate.ps1 runs it before the API map check.
#>
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'SourceLink.ps1')
$repository = 'https://github.com/o/r'
$commit = 'abc'
$dash = [char]0x2013

function Assert-Link([string]$Name, [hashtable]$Source, [string]$Label, [string]$Href) {
    try {
        $link = Get-SourceLink $Source $repository $commit
        if ($link.label -cne $Label) { throw "label was '$($link.label)' instead of '$Label'" }
        if ($link.href -cne $Href) { throw "href was '$($link.href)' instead of '$Href'" }
    }
    catch { Write-Host "FAILED: $Name`n$_"; exit 1 }
    Write-Host "ok: $Name"
}

function Assert-Problem([string]$Name, [hashtable]$Entry, [string[]]$Expected = @()) {
    try {
        $sources = @{ s = @{ file = 'src/A.cs'; lines = @(5, 5) } }
        $printed = @(Get-ApiMapSourceProblem @($Entry) $sources $repository $commit)
        if (($printed -join "`n") -cne ($Expected -join "`n")) { throw "printed:`n$($printed -join "`n")" }
    }
    catch { Write-Host "FAILED: $Name`n$_"; exit 1 }
    Write-Host "ok: $Name"
}

Assert-Link 'one line' @{ file = 'src/A.cs'; lines = @(5, 5) } 'A.cs:5' 'https://github.com/o/r/blob/abc/src/A.cs#L5'
Assert-Link 'a range' @{ file = 'src/A.cs'; lines = @(5, 9) } "A.cs:5${dash}9" 'https://github.com/o/r/blob/abc/src/A.cs#L5-L9'
Assert-Link 'an anchor' @{ file = 'src/A.cs'; anchor = 'top' } 'A.cs' 'https://github.com/o/r/blob/abc/src/A.cs#top'
Assert-Link 'no lines and no anchor' @{ file = 'src/A.cs' } 'A.cs' 'https://github.com/o/r/blob/abc/src/A.cs'
Assert-Link 'a branch' @{ file = 'src/A.cs'; branch = 'main'; lines = @(5, 5) } 'A.cs:5' 'https://github.com/o/r/blob/main/src/A.cs#L5'
Assert-Link 'a label' @{ file = 'src/A.cs'; label = 'The A'; lines = @(5, 5) } 'The A' 'https://github.com/o/r/blob/abc/src/A.cs#L5'

$label = 'A.cs:5'
$href = 'https://github.com/o/r/blob/abc/src/A.cs#L5'
Assert-Problem 'an entry whose source is its link' @{ id = 'e'; source = @{ label = $label; href = $href } }
Assert-Problem 'an entry whose href differs' @{ id = 'e'; source = @{ label = $label; href = "$href-x" } } `
    'API map entry e: its source is not the link of a source evidence.json lists'
Assert-Problem 'an entry whose label differs' @{ id = 'e'; source = @{ label = 'B.cs:5'; href = $href } } `
    'API map entry e: its source is not the link of a source evidence.json lists'
Assert-Problem 'an entry whose source is a string' @{ id = 'e'; source = "$label $href" } `
    'API map entry e: its source is not the link of a source evidence.json lists'
Assert-Problem 'an entry whose source has no label' @{ id = 'e'; source = @{ href = $href } } `
    'API map entry e: its source is not the link of a source evidence.json lists'
exit 0
