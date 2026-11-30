$ErrorActionPreference = "Stop"

$projectRoot = Split-Path -Parent $PSScriptRoot
$applicationProject = Join-Path $projectRoot "src\MouseBinder\MouseBinder.csproj"
$installerProject = Join-Path $projectRoot "installer\MouseBinder.Installer.wixproj"
$bundleProject = Join-Path $projectRoot "installer\bundle\MouseBinder.Bundle.wixproj"
$payloadPath = Join-Path $projectRoot "dist\installer-payload"
$installerOutputPath = Join-Path $projectRoot "dist\installer"
$dotnetPath = (Get-Command dotnet -ErrorAction Stop).Source

function Invoke-DotNetProcess([string[]]$Arguments, [string]$FailureMessage) {
    $quotedArguments = $Arguments | ForEach-Object {
        if ($_ -match '\s') {
            '"' + $_.Replace('"', '\"') + '"'
        }
        else {
            $_
        }
    }

    $process = Start-Process `
        -FilePath $dotnetPath `
        -ArgumentList $quotedArguments `
        -WindowStyle Hidden `
        -Wait `
        -PassThru

    if ($process.ExitCode -ne 0) {
        throw "$FailureMessage Exit code: $($process.ExitCode)."
    }
}

Invoke-DotNetProcess `
    -Arguments @(
        "publish",
        $applicationProject,
        "--configuration", "Release",
        "--runtime", "win-x64",
        "--self-contained", "true",
        "--output", $payloadPath,
        "-p:PublishSingleFile=true",
        "-p:IncludeNativeLibrariesForSelfExtract=true",
        "-p:PublishTrimmed=false",
        "-p:DebugType=None",
        "-p:DebugSymbols=false"
    ) `
    -FailureMessage "Mouse Binder publish failed."

Invoke-DotNetProcess `
    -Arguments @(
        "restore",
        $installerProject,
        "--disable-build-servers"
    ) `
    -FailureMessage "Installer dependency restore failed."

Invoke-DotNetProcess `
    -Arguments @(
        "build",
        $installerProject,
        "--configuration", "Release",
        "--no-restore",
        "--disable-build-servers",
        "-p:PublishDir=$payloadPath"
    ) `
    -FailureMessage "Installer build failed."

$installerBuildPath = Join-Path $projectRoot "installer\bin\x64\Release"
$builtInstaller = Get-ChildItem `
    -LiteralPath $installerBuildPath `
    -Filter "MouseBinder-Setup-1.0.1.msi" `
    -File `
    -Recurse |
    Sort-Object LastWriteTime -Descending |
    Select-Object -First 1

if ($null -eq $builtInstaller) {
    throw "Installer build completed without producing MouseBinder-Setup-1.0.1.msi."
}

New-Item -ItemType Directory -Path $installerOutputPath -Force | Out-Null
Copy-Item -LiteralPath $builtInstaller.FullName `
    -Destination (Join-Path $installerOutputPath "MouseBinder-Setup-1.0.1.msi") `
    -Force

$distributedMsi = Join-Path $installerOutputPath "MouseBinder-Setup-1.0.1.msi"

Invoke-DotNetProcess `
    -Arguments @(
        "restore",
        $bundleProject,
        "--disable-build-servers"
    ) `
    -FailureMessage "Setup dependency restore failed."

Invoke-DotNetProcess `
    -Arguments @(
        "build",
        $bundleProject,
        "--configuration", "Release",
        "--no-restore",
        "--disable-build-servers",
        "-p:MsiPath=$distributedMsi"
    ) `
    -FailureMessage "Setup executable build failed."

$bundleBuildPath = Join-Path $projectRoot "installer\bundle\bin\x64\Release"
$builtSetup = Get-ChildItem `
    -LiteralPath $bundleBuildPath `
    -Filter "MouseBinder-Setup-1.0.1.exe" `
    -File `
    -Recurse |
    Sort-Object LastWriteTime -Descending |
    Select-Object -First 1

if ($null -eq $builtSetup) {
    throw "Setup build completed without producing MouseBinder-Setup-1.0.1.exe."
}

Copy-Item -LiteralPath $builtSetup.FullName `
    -Destination (Join-Path $installerOutputPath "MouseBinder-Setup-1.0.1.exe") `
    -Force

Write-Host "Built setup at $installerOutputPath\MouseBinder-Setup-1.0.1.exe"
Write-Host "Built MSI at $installerOutputPath\MouseBinder-Setup-1.0.1.msi"
