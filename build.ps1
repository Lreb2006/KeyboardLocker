$ErrorActionPreference = "Stop"

$csc = Get-ChildItem "C:\Windows\Microsoft.NET\Framework64\v4*\csc.exe" -ErrorAction SilentlyContinue |
    Select-Object -Last 1 -ExpandProperty FullName

if (-not $csc) {
    throw "未找到 .NET Framework 4.x csc.exe 编译器。"
}

$outExe = Join-Path $PSScriptRoot "KeyboardLocker.exe"
$srcCs  = Join-Path $PSScriptRoot "Program.cs"

& $csc /nologo /target:winexe /optimize+ /codepage:65001 /utf8output `
    "/out:$outExe" `
    "$srcCs" `
    /r:System.Windows.Forms.dll `
    /r:System.Drawing.dll

if ($LASTEXITCODE -ne 0) {
    throw "编译失败，退出码：$LASTEXITCODE"
}

Write-Host "编译成功：$outExe" -ForegroundColor Green
