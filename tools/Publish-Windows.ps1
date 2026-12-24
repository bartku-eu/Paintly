[CmdletBinding()]
param(
    [switch]$SkipChecks,
    [string]$Phase = 'Beta',
    [int]$Keep = 3
)
$ErrorActionPreference = 'Stop'
& (Join-Path $PSScriptRoot 'Build.ps1') -Publish -SkipChecks:$SkipChecks -Phase $Phase -Keep $Keep
