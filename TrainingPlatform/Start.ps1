param([switch]$Sandbox, [switch]$ShowAdmin,
    [string]$MySqlBin = "$env:ProgramFiles\MySQL\MySQL Server 5.7\bin")
$ErrorActionPreference = 'Stop'
$folder = if ($Sandbox) {'PinggeTraining-Sandbox'} else {'PinggeTraining'}
$store = Join-Path $env:LOCALAPPDATA $folder
$secretPath = Join-Path $store 'credentials.xml'
$server = Join-Path $PSScriptRoot 'Server'
$dbExe = Join-Path $MySqlBin 'mysqld.exe'
$data = Join-Path $store 'mysql'
$init = Join-Path $store 'bootstrap.sql'
function New-LocalSecret {
    $bytes = New-Object byte[] 18
    $rng = [Security.Cryptography.RandomNumberGenerator]::Create()
    try {$rng.GetBytes($bytes)} finally {$rng.Dispose()}
    return [Convert]::ToBase64String($bytes)
}
function Get-LocalSecret($key) {
    return [Net.NetworkCredential]::new('', $credentials[$key]).Password
}
function Test-LocalPort($port) {
    $socket = [Net.Sockets.TcpClient]::new()
    try { $socket.Connect('127.0.0.1',$port); return $true }
    catch { return $false }
    finally { $socket.Dispose() }
}
if (Test-Path $secretPath) { $credentials = Import-Clixml $secretPath }
if ($ShowAdmin) {
    if (!$credentials) {throw '请先启动本地服务。'}
    Write-Host "管理员和员工演示账号 test    密码 123456"
    return
}
if (Test-LocalPort 5186) {throw '本机 5186 端口已在使用，请确认后台是否已运行。'}
if (!(Test-Path $dbExe)) {throw '请通过 -MySqlBin 指定 MySQL 5.7 的 bin 目录。'}
Push-Location (Join-Path $PSScriptRoot 'Admin')
try {
    $hash = (Get-FileHash package-lock.json).Hash
    if (!(Test-Path node_modules/.pingge) -or (Get-Content node_modules/.pingge) -ne $hash) {
        npm.cmd ci --no-fund --no-audit
        if ($LASTEXITCODE) {throw '网页依赖安装失败。'}
        Set-Content node_modules/.pingge $hash
    }
    npm.cmd run build
    if ($LASTEXITCODE) {throw '管理网页编译失败。'}
    dotnet build $server -c Release --nologo
    if ($LASTEXITCODE) {throw '服务端编译失败。'}
} finally { Pop-Location }

if (!$credentials) {
    if (Test-Path $data) {throw '数据目录已存在但缺少凭据，请检查备份。'}
    New-Item -ItemType Directory -Force $store | Out-Null
    $credentials = @{}
    foreach ($key in 'root','app','admin') {
        $credentials[$key] = ConvertTo-SecureString (New-LocalSecret) -AsPlainText -Force
    }
    Export-Clixml -Path $secretPath -InputObject $credentials
}
$dbArgs = @('--no-defaults','--protocol=tcp','--host=127.0.0.1','--port=3357','--user=root','--connect-timeout=2')
$startArgs = @('--no-defaults',('--basedir="{0}"' -f (Split-Path $MySqlBin)),('--datadir="{0}"' -f $data),
    ('--log-error="{0}\mysql.log"' -f $store),('--pid-file="{0}\mysql.pid"' -f $store),
    '--port=3357','--bind-address=127.0.0.1','--character-set-server=utf8mb4','--collation-server=utf8mb4_unicode_ci')
if (!(Test-Path "$data\mysql")) {
    if (Test-LocalPort 3357) {throw '本机 3357 端口已占用。'}
    @"
ALTER USER 'root'@'localhost' IDENTIFIED BY '$(Get-LocalSecret 'root')';
CREATE DATABASE IF NOT EXISTS pingge CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
CREATE USER IF NOT EXISTS 'pingge_app'@'127.0.0.1' IDENTIFIED BY '$(Get-LocalSecret 'app')';
GRANT SELECT, INSERT, UPDATE, DELETE, CREATE, REFERENCES, ALTER, INDEX ON pingge.* TO 'pingge_app'@'127.0.0.1';
"@ | Set-Content -Encoding ASCII $init
    $setup = Start-Process -FilePath $dbExe -ArgumentList ($startArgs + '--initialize-insecure') -WindowStyle Hidden -Wait -PassThru
    if ($setup.ExitCode) {throw "初始化失败，请检查 $store\mysql.log"}
}
if (!(Test-LocalPort 3357)) {
    if (Test-Path $init) {$startArgs += ('--init-file="{0}"' -f $init)}
    $dbProcess = Start-Process -FilePath $dbExe -ArgumentList $startArgs -WindowStyle Hidden -PassThru
    for ($i=0; $i -lt 80 -and !(Test-LocalPort 3357); $i++) {
        if ($dbProcess.HasExited) {throw "数据库启动失败，请检查 $store\mysql.log"}
        Start-Sleep -Milliseconds 250
    }
}
if (!(Test-Path "$store\mysql.pid")) {throw '3357 端口被另一个实例占用。'}
$env:MYSQL_PWD = Get-LocalSecret 'root'
try {
    & (Join-Path $MySqlBin 'mysql.exe') @dbArgs --database=pingge --execute="SELECT 1" | Out-Null
    if ($LASTEXITCODE) {throw '独立数据库尚未就绪。'}
    # 旧库的应用账号没有改表权限。启动时由 root 补授权，并把登录账号唯一约束改成按角色区分。
    $migrate = @'
GRANT SELECT, INSERT, UPDATE, DELETE, CREATE, REFERENCES, ALTER, INDEX ON pingge.* TO 'pingge_app'@'127.0.0.1';
FLUSH PRIVILEGES;
SET @users_ready := (
  SELECT COUNT(*) FROM information_schema.tables
  WHERE table_schema='pingge' AND table_name='users'
);
SET @idx := IF(@users_ready=0, NULL, (
  SELECT INDEX_NAME FROM information_schema.statistics
  WHERE table_schema='pingge' AND table_name='users' AND column_name='username'
    AND non_unique=0 AND INDEX_NAME<>'uk_users_username_role'
  LIMIT 1
));
SET @sql := IF(@idx IS NULL, 'SELECT 1', CONCAT('ALTER TABLE pingge.users DROP INDEX `', @idx, '`'));
PREPARE stmt FROM @sql; EXECUTE stmt; DEALLOCATE PREPARE stmt;
SET @pair := IF(@users_ready=0, 1, (
  SELECT COUNT(*) FROM information_schema.statistics
  WHERE table_schema='pingge' AND table_name='users' AND index_name='uk_users_username_role'
));
SET @sql := IF(@pair>0, 'SELECT 1', 'ALTER TABLE pingge.users ADD UNIQUE KEY uk_users_username_role (username, role)');
PREPARE stmt FROM @sql; EXECUTE stmt; DEALLOCATE PREPARE stmt;
'@
    $migrate | & (Join-Path $MySqlBin 'mysql.exe') @dbArgs --database=pingge
    if ($LASTEXITCODE) {throw '演示账号数据迁移失败。'}
    if (Test-Path $init) {Remove-Item -LiteralPath $init}
} finally {Remove-Item Env:MYSQL_PWD}
Push-Location $server
try {
    $env:PINGGE_VIDEO_ROOT = Join-Path $store 'Videos'
    $env:PINGGE_DB = "Server=127.0.0.1;Port=3357;Database=pingge;User ID=pingge_app;Password=$(Get-LocalSecret 'app');SslMode=Disabled;Connection Timeout=4"
    $env:PINGGE_INITIAL = Get-LocalSecret 'admin'
    Write-Host '管理后台 http://127.0.0.1:5186/    演示账号 test / 123456。按 Ctrl+C 停止。'
    & "$server\bin\Release\net10.0\Training.Api.exe"
} finally {
    Pop-Location
    Remove-Item Env:PINGGE_DB,Env:PINGGE_INITIAL,Env:PINGGE_VIDEO_ROOT
    $env:MYSQL_PWD = Get-LocalSecret 'root'
    try { & (Join-Path $MySqlBin 'mysqladmin.exe') @dbArgs shutdown }
    finally { Remove-Item Env:MYSQL_PWD }
}
