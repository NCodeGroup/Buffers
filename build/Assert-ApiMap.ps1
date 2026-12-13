#requires -version 7
<#
.SYNOPSIS
    Checks the API map against PublicAPI.Shipped.txt: every shipped line is in exactly one entry of the map, every
    line the map lists is shipped, and the API map page draws every group of the map.
.DESCRIPTION
    The API map on /reference/api-map/ is the data in docs/site/_components/data/api-map.json, which the
    toolchain's ApiMap component draws. Each of its entries lists in `api` the lines of
    src/NCode.Buffers/PublicAPI.Shipped.txt it covers. The shipped lines are those the file holds without its
    trailing white space, leaving out empty lines and lines that start with #. Lines are compared as ordinal
    strings.

    Reports, in this order: the map file is missing, which stops the check; each shipped line no entry lists, in file
    order; each line an entry lists that is not shipped, in entry order; each line listed more than once, in the order
    it is first listed, with the id of each entry that lists it; each group of the map that the page
    docs/site/reference/api-map.mdx does not draw with <ApiMap group="id" /> on a line of its own, outside an MDX
    comment and a fenced code block, in group order, all of them when that page is missing. Prints nothing when none
    holds; otherwise prints 'API map: FAILED.' and each problem, and exits 1. build/Test-SiteEvidence.ps1 runs it, and
    build/gate.ps1 runs build/Test-AssertApiMap.ps1, which tests it, before.
.PARAMETER Root
    The repository root; build/Test-AssertApiMap.ps1 points it at a fixture folder.
#>
[CmdletBinding()]
param([string]$Root = (Split-Path -Parent $PSScriptRoot))
$ErrorActionPreference = 'Stop'
Push-Location -LiteralPath $Root
try {
    $shippedPath = 'src/NCode.Buffers/PublicAPI.Shipped.txt'
    $mapPath = 'docs/site/_components/data/api-map.json'
    if (-not (Test-Path -LiteralPath $mapPath -PathType Leaf)) {
        'API map: FAILED.'
        "API map: $mapPath does not exist"
        exit 1
    }
    $shipped = [Collections.Generic.List[string]]::new()
    foreach ($line in [IO.File]::ReadLines([IO.Path]::Combine($PWD.Path, $shippedPath))) {
        $text = $line.TrimEnd()
        if ($text.Length -and -not $text.StartsWith('#', [StringComparison]::Ordinal)) { $shipped.Add($text) }
    }
    $map = Get-Content -LiteralPath $mapPath -Raw | ConvertFrom-Json -AsHashtable
    # The map's lines in entry order, and the ids of the entries that list each one, in the order it is first listed.
    $listings = [Collections.Generic.List[object]]::new()
    $ids = [Collections.Generic.Dictionary[string, [Collections.Generic.List[string]]]]::new([StringComparer]::Ordinal)
    $first = [Collections.Generic.List[string]]::new()
    foreach ($entry in $map['entries']) {
        if (-not $entry.ContainsKey('api')) { continue }
        foreach ($line in $entry['api']) {
            $listings.Add([pscustomobject]@{ Line = $line; Id = $entry['id'] })
            if (-not $ids.ContainsKey($line)) {
                $ids[$line] = [Collections.Generic.List[string]]::new()
                $first.Add($line)
            }
            $ids[$line].Add($entry['id'])
        }
    }
    $pagePath = 'docs/site/reference/api-map.mdx'
    $page = if (Test-Path -LiteralPath $pagePath -PathType Leaf) { [string](Get-Content -LiteralPath $pagePath -Raw) } else { '' }
    # A draw inside an MDX comment or a code block renders no group, so the page is read without its comments and its
    # fenced code blocks, an unclosed one running to the end, and a draw counts only on a line of its own, where no
    # inline code span can hold it.
    $page = [regex]::Replace($page.Replace("`r`n", "`n"), '\{/\*[\s\S]*?\*/\}', '')
    $page = [regex]::Replace($page, '(?ms)^[ \t]*(`{3,}|~{3,}).*?(?:^[ \t]*\1[ \t]*$|\z)', '')
    $shippedSet = [Collections.Generic.HashSet[string]]::new($shipped, [StringComparer]::Ordinal)
    $problems = @(
        $shipped | Where-Object { -not $ids.ContainsKey($_) } | ForEach-Object { "API map: no entry for '$_'" }
        $listings | Where-Object { -not $shippedSet.Contains($_.Line) } | ForEach-Object { "API map: '$($_.Line)' (entry $($_.Id)) is not in PublicAPI.Shipped.txt" }
        $first | Where-Object { $ids[$_].Count -gt 1 } | ForEach-Object { "API map: '$_' is listed $($ids[$_].Count) times: $($ids[$_] -join ', ')" }
        foreach ($group in $map['groups']) {
            $draw = '(?m)^[ \t]*' + [regex]::Escape("<ApiMap group=`"$($group['id'])`" />") + '[ \t]*$'
            if (-not [regex]::IsMatch($page, $draw)) { "API map: group '$($group['id'])' is not drawn on $pagePath" }
        }
    )
    if ($problems) { 'API map: FAILED.'; $problems; exit 1 }
}
finally { Pop-Location }
