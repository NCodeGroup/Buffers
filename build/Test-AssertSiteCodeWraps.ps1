#requires -version 7
<#
.SYNOPSIS
    Tests build/Assert-SiteCodeWraps.ps1 against fixture folders, offline.
.DESCRIPTION
    Covers pages whose every block wraps, in any language and at any indentation, with the closing fences and other
    lines the check must not read as a block; a block without wrap; wrap only inside a quoted value, or as part of a
    longer word; a block shown as text inside a block fenced with four backticks; a fence line inside a block of three
    backticks; blocks fenced with tildes; a block that only a bare fence of its own character, at least as long,
    closes; an opening fence of four backticks without wrap; a page in a nested folder; and no page at all. Each case
    checks the exit code and every line the check prints. Exits 1 on the first failed check. build/gate.ps1 runs it
    before the check.
#>
$ErrorActionPreference = 'Stop'
$script = Join-Path $PSScriptRoot 'Assert-SiteCodeWraps.ps1'
$utf8 = [Text.UTF8Encoding]::new($false)
$fence = '```'

# $Pages maps each fixture page, from the repository root, to its lines. $Expected is every line the check prints, in
# order; none means it passes.
function Invoke-Case {
    param([string]$Name, [hashtable]$Pages = @{}, [string[]]$Expected = @())
    $root = Join-Path ([IO.Path]::GetTempPath()) "site-code-test-$([guid]::NewGuid().ToString('N'))"
    New-Item -ItemType Directory -Path $root | Out-Null
    try {
        foreach ($path in $Pages.Keys) {
            $file = Join-Path $root $path
            New-Item -ItemType Directory -Path (Split-Path -Parent $file) -Force | Out-Null
            [IO.File]::WriteAllText($file, ((@($Pages[$path]) -join "`n") + "`n"), $utf8)
        }
        $global:LASTEXITCODE = 0
        $output = @(& $script -Root $root)
        $code = $LASTEXITCODE
        $want = $Expected.Count ? 1 : 0
        if ($code -ne $want) { "FAIL ${Name}: exit code $code, expected $want"; $output; exit 1 }
        if (($output -join "`n") -cne ($Expected -join "`n")) {
            "FAIL ${Name}: printed"; $output; 'expected'; $Expected; exit 1
        }
        "ok $Name"
    }
    finally { Remove-Item -LiteralPath $root -Recurse -Force }
}

$clean = @(
    '---', 'title: A page', '---', '',
    "$fence  cs snippet=SiteKey title=`"Keys.cs`" wrap", $fence, '',
    "- A step:", '', "  ${fence}sh wrap", '  dotnet add package NCode.Buffers', "  $fence", '',
    "${fence}xml file=Directory.Build.props from=`"<ItemGroup`" to=`"</ItemGroup>`" wrap", $fence, '',
    'Text with `code` and a closing fence below.', $fence
)
Invoke-Case 'every block wraps' -Pages @{ 'docs/site/start/a.mdx' = $clean }
Invoke-Case 'a page in a nested folder' -Pages @{ 'docs/site/guides/more/b.mdx' = $clean }

Invoke-Case 'a block without wrap' -Pages @{ 'docs/site/guides/a.mdx' = @('# A', '', "${fence}cs snippet=SiteKey title=`"Keys.cs`"", $fence) } -Expected @(
    'Site code: FAILED.'
    'docs/site/guides/a.mdx:3: the code block does not wrap; add wrap to its info string'
)
Invoke-Case 'wrap only in a quoted value' -Pages @{ 'docs/site/a.mdx' = @("${fence}cs title=`"Lines that wrap`"", $fence, "${fence}sh title='wrap'", $fence) } -Expected @(
    'Site code: FAILED.'
    'docs/site/a.mdx:1: the code block does not wrap; add wrap to its info string'
    'docs/site/a.mdx:3: the code block does not wrap; add wrap to its info string'
)
Invoke-Case 'wrap as part of a longer word' -Pages @{ 'docs/site/a.mdx' = @("${fence}cs title=x wrapper", $fence, "${fence}cs nowrap", $fence) } -Expected @(
    'Site code: FAILED.'
    'docs/site/a.mdx:1: the code block does not wrap; add wrap to its info string'
    'docs/site/a.mdx:3: the code block does not wrap; add wrap to its info string'
)
Invoke-Case 'a block shown as text' -Pages @{ 'docs/site/a.mdx' = @('````mdx wrap', "${fence}cs snippet=SiteKey", $fence, '````', '', "${fence}cs", $fence) } -Expected @(
    'Site code: FAILED.'
    'docs/site/a.mdx:6: the code block does not wrap; add wrap to its info string'
)
Invoke-Case 'a fence line inside a block of three backticks' -Pages @{ 'docs/site/a.mdx' = @("${fence}md wrap", "${fence}cs", $fence, '', "${fence}cs", $fence) } -Expected @(
    'Site code: FAILED.'
    'docs/site/a.mdx:5: the code block does not wrap; add wrap to its info string'
)
Invoke-Case 'blocks fenced with tildes' -Pages @{ 'docs/site/a.mdx' = @('~~~cs wrap', '~~~', '', '~~~sh', '~~~') } -Expected @(
    'Site code: FAILED.'
    'docs/site/a.mdx:4: the code block does not wrap; add wrap to its info string'
)
Invoke-Case 'a block that only a bare fence of its own character closes' -Pages @{ 'docs/site/a.mdx' = @('~~~~md wrap', '~~~', $fence, "${fence}cs", '~~~~~', '', "${fence}cs", $fence) } -Expected @(
    'Site code: FAILED.'
    'docs/site/a.mdx:7: the code block does not wrap; add wrap to its info string'
)
Invoke-Case 'an opening fence of four backticks without wrap' -Pages @{ 'docs/site/a.mdx' = @('````mdx', "${fence}cs wrap", $fence, '````') } -Expected @(
    'Site code: FAILED.'
    'docs/site/a.mdx:1: the code block does not wrap; add wrap to its info string'
)
Invoke-Case 'pages in two folders, in order' -Pages @{ 'docs/site/b.mdx' = @("${fence}cs", $fence); 'docs/site/a/c.mdx' = @("${fence}sh", $fence) } -Expected @(
    'Site code: FAILED.'
    'docs/site/a/c.mdx:1: the code block does not wrap; add wrap to its info string'
    'docs/site/b.mdx:1: the code block does not wrap; add wrap to its info string'
)
Invoke-Case 'no page' -Expected @('Site code: FAILED.', 'No page under docs/site.')
# Every case passed. The last one left the check's exit code, 1, in $LASTEXITCODE, which build/gate.ps1 reads.
'Site code check tests: passed.'
exit 0
