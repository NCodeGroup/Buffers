#requires -version 7
# The functions that build/Test-SiteEvidence.ps1 and its offline test, build/Test-SourceLink.ps1, dot-source: the link
# of a source and the check of the API map's sources against those links.

# A source's link as sourceLink in docs/site/_components/lib/evidence.ts writes it: its label and its address.
function Get-SourceLink([hashtable]$Source, [string]$Repository, [string]$Commit) {
    $file = ($Source.file -split '/')[-1]
    $from, $to = $Source.lines
    $lines = if ($null -eq $from) { '' } elseif ($from -eq $to) { ":$from" } else { ":$from$([char]0x2013)$to" }
    $fragment = if ($null -eq $from) { if ($Source.anchor) { "#$($Source.anchor)" } else { '' } } elseif ($from -eq $to) { "#L$from" } else { "#L$from-L$to" }
    $base = if ($Source.branch) { "$Repository/blob/$($Source.branch)" } else { "$Repository/blob/$Commit" }
    [ordered]@{ label = if ($Source.label) { $Source.label } else { "$file$lines" }; href = "$base/$($Source.file)$fragment" }
}

# An API map entry's source is the { label, href } link of a source evidence.json lists; one problem per entry whose
# source is not.
function Get-ApiMapSourceProblem([object[]]$Entries, [hashtable]$Sources, [string]$Repository, [string]$Commit) {
    $links = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    foreach ($id in $Sources.Keys) {
        $link = Get-SourceLink $Sources[$id] $Repository $Commit
        [void]$links.Add("$($link.label) $($link.href)")
    }
    foreach ($entry in $Entries) {
        if ($entry.source -isnot [Collections.IDictionary] -or -not $links.Contains("$($entry.source.label) $($entry.source.href)")) {
            "API map entry $($entry.id): its source is not the link of a source evidence.json lists"
        }
    }
}
