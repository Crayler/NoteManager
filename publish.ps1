# 一键发布脚本：生成「框架依赖版」与「自包含单文件版」两种部署产物
# 用法：powershell -ExecutionPolicy Bypass -File .\publish.ps1
$ErrorActionPreference = 'Stop'

$root   = Split-Path -Parent $MyInvocation.MyCommand.Path
$dist   = Join-Path $root 'dist'
$fd     = Join-Path $dist 'framework-dependent'
$sc     = Join-Path $dist 'self-contained-win-x64'

Write-Host '==> [1/2] 发布框架依赖版（体积小，目标机需安装 .NET Desktop Runtime 10）'
dotnet publish $root -c Release -o $fd
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

Write-Host '==> [2/2] 发布自包含单文件版（单个 exe，免装运行时）'
dotnet publish $root -c Release -r win-x64 --self-contained true `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -o $sc
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

Write-Host ''
Write-Host "完成。产物目录：$dist"
Write-Host "  - 框架依赖版:    $fd\NoteManager.exe"
Write-Host "  - 自包含单文件版: $sc\NoteManager.exe"
