<#
    运行 EditMode 冒烟测试（Unity batch 模式），生成 NUnit 结果 XML 与可读报告。
    手动用法：  powershell -ExecutionPolicy Bypass -File Tools\run-editmode-tests.ps1
    退出码：0 = 全部通过 / 跳过；非 0 = 有失败或 Unity 异常。
#>
param(
    [string]$ProjectPath = "E:\SweetDiner\My project (2)",
    [string]$Unity       = "E:\Unity\editor\Editor\Unity.exe"
)

$ErrorActionPreference = "Stop"

$resultsDir = Join-Path $ProjectPath "TestResults"
New-Item -ItemType Directory -Force -Path $resultsDir | Out-Null

$stamp      = Get-Date -Format "yyyyMMdd-HHmmss"
$resultsXml = Join-Path $resultsDir "editmode-$stamp.xml"
$logFile    = Join-Path $resultsDir "editmode-$stamp.log"
$latestXml  = Join-Path $resultsDir "latest.xml"
$latestLog  = Join-Path $resultsDir "latest.log"

# 编辑器开着会锁工程，batch 模式拿不到锁 —— 直接跳过，不报错。
$lock = Join-Path $ProjectPath "Temp\UnityLockfile"
if ((Test-Path $lock) -and (Get-Process Unity -ErrorAction SilentlyContinue)) {
    Write-Host "[跳过] 检测到 Unity 编辑器正在运行（工程被锁定），本次不跑测试。" -ForegroundColor Yellow
    exit 0
}

if (-not (Test-Path $Unity)) {
    Write-Host "[错误] 找不到 Unity 编辑器：$Unity" -ForegroundColor Red
    exit 1
}

Write-Host "[运行] EditMode 测试 ... (Unity 启动约 1-2 分钟)"
& $Unity -runTests -batchmode -nographics `
    -projectPath  $ProjectPath `
    -testPlatform EditMode `
    -testResults  $resultsXml `
    -logFile      $logFile
$code = $LASTEXITCODE

if (Test-Path $resultsXml) { Copy-Item $resultsXml $latestXml -Force }
if (Test-Path $logFile)    { Copy-Item $logFile    $latestLog -Force }

Write-Host ""
Write-Host "================ EditMode 测试报告 ================"
if (Test-Path $resultsXml) {
    [xml]$r = Get-Content $resultsXml
    $run = $r.'test-run'
    Write-Host ("总计 {0} | 通过 {1} | 失败 {2} | 跳过 {3} | 用时 {4}s" -f `
        $run.total, $run.passed, $run.failed, $run.skipped, $run.duration)

    if ([int]$run.failed -gt 0) {
        Write-Host "---- 失败用例 ----" -ForegroundColor Red
        foreach ($tc in $r.SelectNodes("//test-case[@result='Failed']")) {
            Write-Host (" X " + $tc.fullname) -ForegroundColor Red
            $msg = $tc.failure.message.InnerText
            if ($msg) { Write-Host ("   " + $msg.Trim()) }
        }
    } else {
        Write-Host "全部通过 ✓" -ForegroundColor Green
    }
    Write-Host "结果: $resultsXml"
} else {
    Write-Host "[警告] 未生成结果 XML，多半是编译失败或 Unity 异常。请看日志：" -ForegroundColor Yellow
    Write-Host "       $logFile"
}
Write-Host "==================================================="

exit $code
