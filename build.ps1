# 用 Windows 自带的 .NET Framework csc 编译两个诊断工具，不需要 Visual Studio。
$ErrorActionPreference = 'Stop'

$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) {
    throw "找不到 csc.exe（需要 .NET Framework 4.x）：$csc"
}

$out = Join-Path $PSScriptRoot 'dist'
New-Item -ItemType Directory -Force -Path $out | Out-Null

$common = @('/nologo', '/target:exe', '/platform:anycpu', '/optimize+', '/r:System.dll')

Write-Host '[1/2] GpuStress.exe ...'
& $csc @common "/out:$out\GpuStress.exe" (Join-Path $PSScriptRoot 'GpuStress.cs')
if ($LASTEXITCODE -ne 0) { throw 'GpuStress.cs 编译失败' }

Write-Host '[2/2] VulkanStress.exe ...'
& $csc @common "/out:$out\VulkanStress.exe" (Join-Path $PSScriptRoot 'VulkanStress.cs')
if ($LASTEXITCODE -ne 0) { throw 'VulkanStress.cs 编译失败' }

Write-Host ''
Get-ChildItem $out -Filter *.exe | Select-Object Name, Length, LastWriteTime | Format-Table -AutoSize
