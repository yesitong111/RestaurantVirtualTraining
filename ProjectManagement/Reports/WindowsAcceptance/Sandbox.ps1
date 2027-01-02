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
        $request.Body = ConvertTo-Json $body -Depth 10
    }
    $response = Invoke-WebRequest @request
    $script:lastStatus = [int]$response.StatusCode
    if ($response.StatusCode -ne $status) { throw "$method $path 预期 $status，实际 $($response.StatusCode)" }
    Write-Host "$method $path $status OK"
    if ($response.Content) { return ConvertFrom-Json $response.Content }
}

$adminLogin = @{username='admin';role='admin';password=[Net.NetworkCredential]::new('',$secrets.admin).Password}
$manager = (Request-TrainingApi POST login 200 $adminLogin).token
$code = 'test-' + [guid]::NewGuid().ToString('N').Substring(0,10)
$employee = @{name='流程测试';username=$code;number=$code;password=[guid]::NewGuid().ToString()
    position='hall';enabled=$true;revision=0;role='admin'}
$employee.role='employee'
$id=(Request-TrainingApi POST employees 201 $employee $manager).id
$ticket=(Request-TrainingApi POST login 200 $employee).token
[IO.File]::WriteAllText($out,'')
function Check($course,$case,$expected,$result,$pass){
    $verdict=if($pass){'PASS'}else{'FAIL'}
    Add-Content -Encoding utf8 $out "$group`t$course`t$case`t$expected`t$result`t$verdict"
    if(!$pass){throw $case}
}
