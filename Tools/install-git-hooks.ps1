<#
    把 Tools/git-hooks 下的钩子安装到 .git/hooks。
    .git/hooks 不在版本控制内，克隆/换机后需重新运行本脚本。
    用法： powershell -ExecutionPolicy Bypass -File Tools\install-git-hooks.ps1
#>
param(
    [string]$ProjectPath = "E:\SweetDiner\My project (2)"
)
$ErrorActionPreference = "Stop"

$src = Join-Path $ProjectPath "Tools\git-hooks"
$dst = Join-Path $ProjectPath ".git\hooks"

if (-not (Test-Path $dst)) {
    Write-Host "[错误] 未找到 .git\hooks，当前目录不是 git 仓库？" -ForegroundColor Red
    exit 1
}

Get-ChildItem $src -File | ForEach-Object {
    Copy-Item $_.FullName (Join-Path $dst $_.Name) -Force
    Write-Host "已安装钩子: $($_.Name)"
}
Write-Host "完成。"
