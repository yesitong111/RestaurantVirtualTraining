#requires -Version 7.0
# 只在沙盒中运行。测试员工保留为停用，便于检查持久化结果。
$ErrorActionPreference = 'Stop'
$store = "$env:LOCALAPPDATA\PinggeTraining-Sandbox"
if (!(Test-Path "$store\mysql.pid")) { throw '请先运行 Start.ps1 -Sandbox' }
$secrets = Import-Clixml "$store\credentials.xml"
function Request-TrainingApi($method,$path,$status,$body=$null,$token='') {
    $headers = @{}
    if ($token) { $headers.Authorization = "Bearer $token" }
    $request = @{ Uri="http://127.0.0.1:5186/api/$path"; Method=$method; Headers=$headers
        SkipHttpErrorCheck=$true; NoProxy=$true; TimeoutSec=10 }
    if ($null -ne $body) {
        $request.ContentType = 'application/json; charset=utf-8'
        $request.Body = ConvertTo-Json $body
    }
    $response = Invoke-WebRequest @request
    if ($response.StatusCode -ne $status) { throw "$method $path 预期 $status，实际 $($response.StatusCode)" }
    Write-Host "$method $path $status OK"
    if ($response.Content) { return ConvertFrom-Json $response.Content }
}

$adminLogin = @{username='admin';role='admin';password=[Net.NetworkCredential]::new('',$secrets.admin).Password}
$manager = (Request-TrainingApi POST login 200 $adminLogin).token
$code = 'test-' + [guid]::NewGuid().ToString('N').Substring(0,10)
$employee = @{name='流程测试';username=$code;number=$code;password=[guid]::NewGuid().ToString()
    position='hall';enabled=$true;revision=0;role='admin'}
Request-TrainingApi GET employees 401 | Out-Null
$employee.position='unknown'
Request-TrainingApi POST employees 400 $employee $manager | Out-Null
$employee.position='hall'
$id = (Request-TrainingApi POST employees 201 $employee $manager).id
Request-TrainingApi POST employees 409 $employee $manager | Out-Null
$login = @{username=$code;password=$employee.password;role='admin'}
Request-TrainingApi POST login 401 $login | Out-Null
$login.role='employee'
$ticket = (Request-TrainingApi POST login 200 $login).token
$profile = Request-TrainingApi GET me 200 $null $ticket
if ($profile.name -ne '流程测试' -or $profile.role -ne 'employee') {throw '用户资料不符'}
Request-TrainingApi GET employees 403 $null $ticket | Out-Null
Request-TrainingApi POST employees 403 $employee $ticket | Out-Null
Request-TrainingApi PUT "employees/$id" 403 $employee $ticket | Out-Null
$list = Request-TrainingApi GET employees 200 $null $manager
$found = $list | Where-Object id -eq $id
if (!$found -or ($found.PSObject.Properties.Name -match 'password|hash')) { throw '员工列表异常' }
$employee.revision = $found.revision
$employee.password = [guid]::NewGuid().ToString()
$employee.position = 'general'
Request-TrainingApi PUT "employees/$id" 204 $employee $manager
Request-TrainingApi PUT "employees/$id" 409 $employee $manager | Out-Null
Request-TrainingApi GET me 401 $null $ticket | Out-Null
Request-TrainingApi POST login 401 $login | Out-Null
$login.password = $employee.password
$ticket = (Request-TrainingApi POST login 200 $login).token
$employee.enabled=$false
$employee.revision++
$employee.password=''
Request-TrainingApi PUT "employees/$id" 204 $employee $manager
Request-TrainingApi GET me 401 $null $ticket | Out-Null
Request-TrainingApi POST login 401 $login | Out-Null
Request-TrainingApi POST logout 204 $null $manager
Request-TrainingApi GET employees 401 $null $manager | Out-Null
