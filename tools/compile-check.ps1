# Compiles every script in the project against the installed Unity assemblies, without opening
# Unity and without a licence. Useful as a quick check after larger edits.
#
#   powershell -ExecutionPolicy Bypass -File tools/compile-check.ps1

$ErrorActionPreference = 'Stop'

$unityVersion = '6000.3.24f1'
$managed = "C:\Program Files\Unity\Hub\Editor\$unityVersion\Editor\Data\Managed\UnityEngine"
$nunit = "C:\Program Files\Unity\Hub\Editor\$unityVersion\Editor\Data\Resources\PackageManager\BuiltInPackages\com.unity.ext.nunit\net40\unity-custom\nunit.framework.dll"

if (-not (Test-Path $managed)) {
    Write-Host "Unity $unityVersion nicht gefunden unter $managed"
    exit 1
}

$project = Resolve-Path (Join-Path $PSScriptRoot '..')
$work = Join-Path $env:TEMP 'ww-compile-check'
New-Item -ItemType Directory -Force -Path $work | Out-Null

$references = foreach ($dll in Get-ChildItem -Path $managed -Filter 'UnityEngine*.dll') {
    "    <Reference Include=`"$($dll.BaseName)`"><HintPath>$($dll.FullName)</HintPath></Reference>"
}

$csproj = @"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>netstandard2.1</TargetFramework>
    <LangVersion>9</LangVersion>
    <Nullable>disable</Nullable>
    <EnableDefaultCompileItems>false</EnableDefaultCompileItems>
    <AssemblyName>ww-compile-check</AssemblyName>
    <DefineConstants>UNITY_EDITOR</DefineConstants>
  </PropertyGroup>
  <ItemGroup>
    <Compile Include="$project\Assets\_Project\**\*.cs" Exclude="$project\Assets\_Project\PlayTests\**\*.cs;$project\Assets\_Project\Editor\**\*.cs" />
  </ItemGroup>
  <ItemGroup>
    <PackageReference Include="Newtonsoft.Json" Version="13.0.3" />
    <Reference Include="nunit.framework"><HintPath>$nunit</HintPath></Reference>
$($references -join "`n")
  </ItemGroup>
</Project>
"@

Set-Content -Path (Join-Path $work 'ww-compile-check.csproj') -Value $csproj -Encoding utf8
dotnet build (Join-Path $work 'ww-compile-check.csproj') -v q --nologo
