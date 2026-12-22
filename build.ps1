<#
    一键构建：产出 publish\VisitAPI.Editor.exe

    单文件、framework-dependent（不打包运行时）——装了 SPT 的人本来就有 .NET 10 + ASP.NET Core（服务端要）；
    编辑器还要 .NET 10 Desktop 运行时 x64，SPT 不带，要另装（README / 测试说明里写）。
    不出 PDB（-p:DebugType=none）：exe 里不留本机的源码 / PDB 路径。
    11-06 起 exe 自己开窗口（WinForms + WebView2），所以目标框架是 net10.0-windows，输出目录跟着变。

    ⚠️ 发布输出**只有 publish\ 一个**。以前还有个 dist\，两个目录并存的结果是
       "跑通了"和"装到位了"分家：测试全绿而发出去的还是上一版的 exe。

    ⚠️ 输出目录**每次先删干净**再 publish。不删的话 publish 失败了旧 exe 还躺在那儿，
       冒烟照样全绿，而你发出去的是个过期的东西（踩过）。
#>
[CmdletBinding()]
param(
    [string]$Configuration = 'Release'
)

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$proj = Join-Path $root 'src\VisitAPI.Server\VisitAPI.Server.csproj'
$dist = Join-Path $root 'publish'

# tests\next-run.ps1 带 -Only 只编几页时会在 wwwroot 放一个 .partial 记号，整包编回来才删（12w A-1）。记号还在 = 有 next-run
# 正在跑（它也在动 wwwroot、编同一个工程），或者上次被打断 / 收尾编包失败、wwwroot 里是半个包：先停下，什么都不动（publish\ 也不删）
$partial = Join-Path $root 'src\VisitAPI.Server\wwwroot\.partial'
if (Test-Path -LiteralPath $partial) {
    throw ("wwwroot 里有 .partial 记号（$partial）：tests\next-run.ps1 只编了几页，还没编回整包。`n" +
           "要么它正在跑（等它跑完再来），要么上次被打断了 / 收尾编包失败了。确认没有 next-run 在跑之后：" +
           "在 src\VisitAPI.Web 里 npm run build 编回整包，删掉这个记号，再重跑 build.ps1。`n" +
           "记号里写着：" + ((Get-Content -LiteralPath $partial -Encoding UTF8) -join ' '))
}

if (Test-Path $dist) { Remove-Item $dist -Recurse -Force }

# 新界面（src\VisitAPI.Web，Svelte）先编译进 wwwroot，exe 才会把它嵌进去。
# 开发工具第一次要 npm ci 装一次（版本锁在 package-lock.json）；之后只跑 build。
$web = Join-Path $root 'src\VisitAPI.Web'
Write-Host "编译新界面 ..." -ForegroundColor Cyan
Push-Location $web
try {
    if (-not (Test-Path 'node_modules')) { npm ci --no-audit --no-fund; if ($LASTEXITCODE -ne 0) { throw "npm ci 失败" } }
    npm run build; if ($LASTEXITCODE -ne 0) { throw "新界面编译失败" }
} finally { Pop-Location }

Write-Host "构建 $Configuration ..." -ForegroundColor Cyan
dotnet publish $proj -c $Configuration -p:DebugType=none --nologo
if ($LASTEXITCODE -ne 0) { throw "构建失败" }

$out = Join-Path $root "src\VisitAPI.Server\bin\$Configuration\net10.0-windows\win-x64\publish\VisitAPI.Editor.exe"
if (-not (Test-Path $out)) { throw "没找到产物: $out" }

# 发布物就该**只有一个 exe**：publish\ 上面已经整个删掉，这里新建、只拷 exe 进去。设置 / 日志 / 备份 12-10 起在
# %LOCALAPPDATA%\VisitAPI Editor\<exe 所在文件夹分层>\（AppFolder.cs），不在 exe 旁边了，本来也不会跟着走。
New-Item -ItemType Directory -Path $dist | Out-Null
Copy-Item $out (Join-Path $dist 'VisitAPI.Editor.exe') -Force

$exe = Get-Item (Join-Path $dist 'VisitAPI.Editor.exe')
Write-Host ("完成: {0}  ({1:N0} KB)" -f $exe.FullName, ($exe.Length / 1KB)) -ForegroundColor Green
Write-Host "把它放进 EFT 根目录，双击即可。" -ForegroundColor DarkGray
