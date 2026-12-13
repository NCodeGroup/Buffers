# Copyright © NCode Group
# SPDX-License-Identifier: Apache-2.0

#requires -version 7
<#
.SYNOPSIS
    Publishes tests/NCode.Buffers.AotSmoke as a native AOT binary and runs it (ADR-1037).
.DESCRIPTION
    The library sets IsAotCompatible, so its build reports a trim or AOT warning as an error. This script proves the
    claim at run time too: it publishes the smoke application with PublishAot for the current platform, which fails on
    any compiler warning, then runs the native binary, which exits 0 only when every check passes. Publishing needs the
    platform's native toolchain: the MSVC build tools on Windows, clang and zlib1g-dev on Linux.
#>
[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root 'tests/NCode.Buffers.AotSmoke/NCode.Buffers.AotSmoke.csproj'
$output = Join-Path $root 'artifacts/aot-smoke'

if (Test-Path -LiteralPath $output) { Remove-Item -LiteralPath $output -Recurse -Force }

dotnet publish $project --configuration Release --output $output --nologo
if ($LASTEXITCODE) { exit $LASTEXITCODE }

$name = if ($IsWindows) { 'NCode.Buffers.AotSmoke.exe' } else { 'NCode.Buffers.AotSmoke' }
$binary = Join-Path $output $name
# A native AOT publish writes the native binary and no managed assembly of the application.
if (-not (Test-Path -LiteralPath $binary) -or (Test-Path -LiteralPath (Join-Path $output 'NCode.Buffers.AotSmoke.dll'))) {
    Write-Error "The publish did not write only a native binary at $binary."
    exit 1
}

& $binary
if ($LASTEXITCODE) {
    Write-Error "The native AOT smoke application exited with code $LASTEXITCODE."
    exit 1
}
'Native AOT smoke: PASSED'
