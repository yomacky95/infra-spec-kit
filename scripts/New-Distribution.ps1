#requires -Version 7.0
[CmdletBinding()]
param([string]$OutputDirectory = 'artifacts/candidates')
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$out = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputDirectory)
if (Test-Path -LiteralPath $out) { throw "Use a new output directory: $out" }

function Invoke-Sdk {
    & dotnet @args
    if ($LASTEXITCODE) { throw "dotnet $($args[0]) failed ($LASTEXITCODE)." }
}

function Read-PackageEntry($Zip, [string]$Name) {
    $reader = [IO.StreamReader]::new($Zip.GetEntry($Name).Open())
    try { $reader.ReadToEnd() } finally { $reader.Dispose() }
}

function Test-BundledPackages([string]$Name, [string]$DependencyJson) {
    $manifest = $DependencyJson | ConvertFrom-Json -AsHashtable
    $packages = @($manifest.libraries.Keys | Where-Object { $manifest.libraries[$_].type -eq 'package' })
    if (!$packages.Count) { throw "Missing package inventory in $Name." }
    foreach ($key in $packages) {
        if (!$productPackages.Contains($key)) {
            throw "Review $key in $Name. It is absent from the product inventory or the notices."
        }
    }
    Write-Host "$Name checked $($packages.Count) dependency versions against product notices."
}

Push-Location $root
try {
    # Resolve distribution-specific dependencies against the reviewed product set, excluding test tools.
    $notices = Get-Content -LiteralPath 'THIRD-PARTY-NOTICES.md' -Raw
    $productPackages = [Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
    foreach ($line in Get-Content -LiteralPath 'docs/dependencies.md') {
        if ($line -match '^\| \[([^\]]+)\]\([^)]+\) \| ([^ ]+) \| 製品 \|') {
            $id = $Matches[1]
            $packageVersion = $Matches[2]
            if ($notices.Contains("| $id | $packageVersion |")) {
                [void]$productPackages.Add("$id/$packageVersion")
            }
        }
    }
    $project = 'src/InfraSpecKit.Cli'
    $sdk = Invoke-Sdk --version
    if ($sdk -notlike '10.*') { throw 'Use the .NET 10 SDK.' }
    $version = Invoke-Sdk msbuild $project '-getProperty:Version' -nologo
    $commit = git rev-parse HEAD
    if ($LASTEXITCODE) { throw 'Cannot identify source revision.' }
    $work = Join-Path $root "artifacts/build-$([guid]::NewGuid().ToString('N'))"
    $build = Join-Path $work 'sdk'
    $stage = New-Item -ItemType Directory -Path (Join-Path $work 'candidates')
    $docs = @('packaging/README.md', 'LICENSE', 'THIRD-PARTY-NOTICES.md')
    if (!(Select-String -LiteralPath $docs[0] -SimpleMatch "infraspeckit@$version" -Quiet)) {
        throw 'Update the installation examples in packaging/README.md.'
    }
    $common = @($project, '-c', 'Release', '--artifacts-path', $build, '-p:DebugType=None',
        '-p:ContinuousIntegrationBuild=true', '-v', 'quiet')
    Invoke-Sdk pack @common -o $stage.FullName
    $tool = Join-Path $stage.FullName "infraspeckit.$version.nupkg"
    $zip = [IO.Compression.ZipFile]::OpenRead($tool)
    try {
        Test-BundledPackages 'Tool' (Read-PackageEntry $zip 'tools/net10.0/any/infraspeckit.deps.json')
        $metadata = ([xml](Read-PackageEntry $zip 'infraspeckit.nuspec')).package.metadata
        $settings = ([xml](Read-PackageEntry $zip 'tools/net10.0/any/DotnetToolSettings.xml')).DotNetCliTool
        if ($metadata.id -cne 'infraspeckit' -or $metadata.version -cne $version -or
            $metadata.repository.commit -ne $commit -or $metadata.license.'#text' -ne 'MIT' -or
            $metadata.readme -cne 'README.md' -or $metadata.packageTypes.packageType.name -ne 'DotnetTool' -or
            $settings.Commands.Command.Name -cne 'infraspeckit' -or
            $settings.Commands.Command.EntryPoint -cne 'infraspeckit.dll' -or
            ($zip.Entries.FullName -match '\.(pdb|user)$')) { throw 'Unexpected .NET Tool metadata or contents.' }
        foreach ($doc in $docs) {
            $name = Split-Path $doc -Leaf
            if ((Read-PackageEntry $zip $name) -cne (Get-Content -Raw -LiteralPath $doc)) { throw "Invalid $name in tool." }
        }
    } finally { $zip.Dispose() }

    $runtimes = [ordered]@{}
    foreach ($rid in 'win-x64','win-arm64','linux-x64','linux-arm64','osx-x64','osx-arm64') {
        $dir = Join-Path $work $rid
        Invoke-Sdk publish @common -r $rid --self-contained true '-p:PublishSingleFile=true' -o $dir
        $exe = if ($rid.StartsWith('win-')) { 'infraspeckit.exe' } else { 'infraspeckit' }
        $files = @(Get-ChildItem -LiteralPath $dir -Force)
        if ($files.Count -ne 1 -or $files[0].Name -cne $exe) { throw "Expected one executable for $rid." }

        # Read the actual bundled version, not the SDK version or the newest cached package.
        Test-BundledPackages $rid (Get-Content -Raw "$build/bin/InfraSpecKit.Cli/release_$rid/infraspeckit.deps.json")
        $config = Get-Content -Raw "$build/bin/InfraSpecKit.Cli/release_$rid/infraspeckit.runtimeconfig.json" | ConvertFrom-Json
        $framework = $config.runtimeOptions.includedFrameworks
        if (@($framework).Count -ne 1 -or $framework.name -ne 'Microsoft.NETCore.App' -or
            $framework.version -notlike '10.0.*') { throw "Unexpected runtime for $rid." }
        $runtime = $framework.version
        $assets = Get-Content -Raw "$build/obj/InfraSpecKit.Cli/project.assets.json" | ConvertFrom-Json -AsHashtable
        $package = "microsoft.netcore.app.runtime.$rid"
        $paths = foreach ($folder in $assets.packageFolders.Keys) {
            $path = Join-Path $folder $package $runtime
            if (Test-Path -LiteralPath "$path/$package.nuspec") { $path }
        }
        if (!$paths) { throw "Runtime pack not found for $rid." }
        $pack = @($paths)[0]
        $spec = ([xml](Get-Content -LiteralPath "$pack/$package.nuspec" -Raw)).package.metadata
        if ($spec.license.'#text' -ne 'MIT' -or $spec.version -ne $runtime -or $spec.id -ne $package) {
            throw "Review runtime metadata and license for $rid."
        }
        foreach ($doc in $docs) { Copy-Item -LiteralPath $doc -Destination $dir }
        foreach ($file in 'LICENSE','THIRD-PARTY-NOTICES') {
            $source = "$pack/$file.TXT"
            if ((Get-Item -LiteralPath $source).Length -eq 0) { throw "Missing $file for $rid." }
            Copy-Item -LiteralPath $source -Destination "$dir/DOTNET-$file.txt"
        }
        $runtimes[$rid] = $runtime
        [IO.Compression.ZipFile]::CreateFromDirectory($dir, "$stage/infraspeckit-$version-$rid.zip")
        Write-Host "$rid bundled .NET $runtime"
    }
    [ordered]@{ version = $version; commit = $commit; sdk = $sdk; runtimes = $runtimes } |
        ConvertTo-Json | Set-Content -LiteralPath "$stage/manifest.json" -Encoding utf8NoBOM
    $hashes = foreach ($file in Get-ChildItem -LiteralPath $stage.FullName -File | Sort-Object Name) {
        $hash = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
        "$hash  $($file.Name)"
    }
    [IO.Directory]::CreateDirectory($out) | Out-Null
    Copy-Item -Path "$stage/*" -Destination $out
    [IO.File]::WriteAllText("$out/SHA256SUMS", ($hashes -join "`n") + "`n")
    Write-Host "Candidates for $version ($commit) in $out"
} finally { Pop-Location }
