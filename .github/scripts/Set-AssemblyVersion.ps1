param(
    [Parameter(Mandatory = $true)]
    [ValidatePattern('^\d+\.\d+\.\d+\.\d+$')]
    [string]$Version
)

$assemblyInfoPath = Join-Path $PSScriptRoot '..\..\WFInfo\Properties\AssemblyInfo.cs'
$content = [System.IO.File]::ReadAllText($assemblyInfoPath)
$pattern = '(?m)^(\[assembly: Assembly(?:File)?Version\(")[0-9]+\.[0-9]+\.[0-9]+\.[0-9]+("\)\])(?=\r?$)'
$count = 0
$updated = [regex]::Replace($content, $pattern, [System.Text.RegularExpressions.MatchEvaluator]{
    param($match)
    $script:count++
    return $match.Groups[1].Value + $Version + $match.Groups[2].Value
})

if ($count -ne 2) {
    throw "Expected to update AssemblyVersion and AssemblyFileVersion; matched $count attributes."
}

[System.IO.File]::WriteAllText($assemblyInfoPath, $updated, [System.Text.UTF8Encoding]::new($false))
