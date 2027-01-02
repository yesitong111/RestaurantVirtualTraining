#requires -Version 7.0
param([Parameter(Mandatory)][string]$Output)
$ErrorActionPreference = 'Stop'
$Output = [IO.Path]::GetFullPath($Output)
if (Test-Path -LiteralPath $Output) { throw '请指定一个新的发布目录。' }
$platform = Split-Path $PSScriptRoot
Push-Location "$platform/Admin"
try {
    npm ci --no-audit --no-fund
    if ($LASTEXITCODE) { throw '安装网页依赖失败' }
    npm run build
    if ($LASTEXITCODE) { throw '网页构建失败' }
} finally { Pop-Location }
dotnet publish "$platform/Server/Training.Api.csproj" -c Release -p:UseAppHost=false -o "$Output/app"
if ($LASTEXITCODE) { throw '发布失败' }
foreach ($file in 'Training.Api.dll','schema.sql','Lessons.json','wwwroot/index.html','wwwroot/demos/Serve.mp4') {
    if (!(Test-Path -LiteralPath "$Output/app/$file" -PathType Leaf)) { throw "缺少 $file" }
}
foreach ($file in 'install.sh','pingge.service','Caddyfile') {
    # Windows checkout may use CRLF. Bash and systemd need LF.
    $content = [IO.File]::ReadAllText("$PSScriptRoot/$file").Replace("`r`n","`n")
    [IO.File]::WriteAllText("$Output/$file",$content)
}
