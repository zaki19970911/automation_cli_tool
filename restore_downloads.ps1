param(
    [string]$Source = (Join-Path $PSScriptRoot "downloads"),
    [string]$Config = (Join-Path $PSScriptRoot "config.example.json")
)

$ErrorActionPreference = "Stop"

if (-not (Test-Path -LiteralPath $Source -PathType Container)) {
    Write-Host "Error: source directory does not exist: $Source" -ForegroundColor Red
    exit 1
}

if (-not (Test-Path -LiteralPath $Config -PathType Leaf)) {
    Write-Host "Error: config file does not exist: $Config" -ForegroundColor Red
    exit 1
}

try {
    $configData = Get-Content -LiteralPath $Config -Raw -Encoding UTF8 | ConvertFrom-Json
} catch {
    Write-Host "Error: cannot read config file: $($_.Exception.Message)" -ForegroundColor Red
    exit 1
}

$categoryNames = @($configData.categories.PSObject.Properties.Name)
if ($null -ne $configData.unknown_category) {
    $categoryNames += [string]$configData.unknown_category
}
$categoryNames = @($categoryNames | Select-Object -Unique)

$moved = 0
$skipped = 0
$failed = 0

foreach ($categoryName in $categoryNames) {
    $categoryPath = Join-Path $Source $categoryName

    if (-not (Test-Path -LiteralPath $categoryPath -PathType Container)) {
        continue
    }

    $files = @(Get-ChildItem -LiteralPath $categoryPath -File)
    foreach ($file in $files) {
        $targetPath = Join-Path $Source $file.Name

        if (Test-Path -LiteralPath $targetPath) {
            Write-Host "[SKIP] A file with the same name already exists: $targetPath" -ForegroundColor Yellow
            $skipped += 1
            continue
        }

        try {
            Move-Item -LiteralPath $file.FullName -Destination $targetPath
            Write-Host "[RESTORED] $($file.FullName) -> $targetPath"
            $moved += 1
        } catch {
            Write-Host "[FAILED] $($file.FullName): $($_.Exception.Message)" -ForegroundColor Red
            $failed += 1
        }
    }

    if (-not (Get-ChildItem -LiteralPath $categoryPath -Force)) {
        Remove-Item -LiteralPath $categoryPath
    }
}

Write-Host ("Restore complete: moved {0}, skipped {1}, failed {2}" -f $moved, $skipped, $failed)

if ($failed -gt 0) {
    exit 1
}
