[CmdletBinding()]
param(
    [string] $Compiler,
    [string] $OutputDirectory = (Join-Path $PSScriptRoot '..\dist')
)
$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot '..\src\GridLauncher.csproj'
$version = ([xml](Get-Content -LiteralPath $project -Raw -Encoding UTF8)).Project.PropertyGroup.Version
if ($version -notmatch '^\d+(\.\d+){1,3}$') { throw "Invalid release version $version" }
$output = (New-Item -ItemType Directory -Path $OutputDirectory -Force).FullName
$buildName = 'GridLauncher-Build-' + [guid]::NewGuid().ToString('N')
$temp = [IO.Path]::GetFullPath([IO.Path]::GetTempPath())
$scratch = (New-Item -ItemType Directory -Path (Join-Path $temp $buildName)).FullName
try {
    if (!$Compiler) {
        # Use the standalone compiler without installing it on the build machine.
        $url = 'https://api.nuget.org/v3-flatcontainer/tools.innosetup/7.1.1/tools.innosetup.7.1.1.nupkg'
        $sha256 = '116CC1548C861F2F9BB9AEF9B3017ED834E49804B6435853A8B6BA2E8F76BA67'
        $package = Join-Path $scratch 'compiler.nupkg'
        Invoke-WebRequest -Uri $url -OutFile $package -UseBasicParsing
        if ((Get-FileHash -LiteralPath $package -Algorithm SHA256).Hash -ne $sha256) {
            throw 'Unexpected compiler package checksum'
        }
        Add-Type -AssemblyName System.IO.Compression.FileSystem
        [IO.Compression.ZipFile]::ExtractToDirectory($package, (Join-Path $scratch 'inno'))
        $Compiler = Join-Path $scratch 'inno\tools\ISCC.exe'
    }
    $Compiler = (Resolve-Path -LiteralPath $Compiler).Path
    $stage = Join-Path $scratch 'publish'
    # Keep native dependencies in the selected installation folder.
    dotnet publish $project --nologo -c Release -r win-x64 --self-contained true -o $stage `
        -p:IncludeNativeLibrariesForSelfExtract=false -p:EnableCompressionInSingleFile=false
    if ($LASTEXITCODE -ne 0) { throw 'dotnet publish failed' }
    & $Compiler -Q "--define=Payload=$stage" "--define=AppVersion=$version" "--output-dir=$output" (Join-Path $PSScriptRoot 'GridLauncher.iss')
    if ($LASTEXITCODE -ne 0) { throw 'Installer compilation failed' }
    Get-Item -LiteralPath (Join-Path $output "GridLauncher-Setup-v$version-x64.exe")
} finally {
    $resolved = (Resolve-Path -LiteralPath $scratch).Path
    if ($resolved -eq (Join-Path $temp $buildName) -and !((Get-Item -LiteralPath $resolved).Attributes -band [IO.FileAttributes]::ReparsePoint)) {
        Remove-Item -LiteralPath $resolved -Recurse -Force
    }
}
