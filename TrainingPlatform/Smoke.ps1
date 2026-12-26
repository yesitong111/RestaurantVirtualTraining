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
# 任务权限、原子下发、补交和复训。另建一名员工验证档案隔离。
$other = $employee.Clone()
$other.number=$other.username=$code+'-2'
$secondId=(Request-TrainingApi POST employees 201 $other $manager).id
$otherTicket=(Request-TrainingApi POST login 200 @{username=$other.username;password=$other.password;role='employee'}).token
$issue=@{title='测试培训';instructions='依序打扫';module='CleanHall';employees=@($id,$secondId);due=(Get-Date).AddDays(3).ToString('yyyy-MM-dd')}
Request-TrainingApi POST training/assignments 403 $issue $ticket | Out-Null
Request-TrainingApi GET "training/employees/$id" 403 $null $ticket | Out-Null
Request-TrainingApi GET learning/records 403 $null $manager | Out-Null
$issue.module='Unknown'
Request-TrainingApi POST training/assignments 400 $issue $manager | Out-Null
$issue.module='CleanHall'
$issue.employees=@($id,-1)
Request-TrainingApi POST training/assignments 400 $issue $manager | Out-Null
$issue.employees=@($id,$secondId,$id)
if ((Request-TrainingApi POST training/assignments 200 $issue $manager).count -ne 2){throw '下发人数异常'}
$mine=(Request-TrainingApi GET learning/assignments 200 $null $ticket).items
if ($mine.Count -ne 1 -or $mine[0].userId -ne $id -or $mine[0].state -ne 'pending'){throw '任务归属或状态错误'}
$task=$mine[0].id
$attempt=@{assignmentId=$task;module='CleanHall';state='started';key=[guid]::NewGuid().ToString('N');score=-1;errors=0;seconds=0}
Request-TrainingApi POST learning/attempts 409 $attempt $otherTicket | Out-Null
$attempt.module='CleanKitchen'
Request-TrainingApi POST learning/attempts 409 $attempt $ticket | Out-Null
$attempt.module='CleanHall'
Request-TrainingApi POST learning/attempts 204 $attempt $ticket
$attempt.state='failed'
$attempt.score=75
$attempt.errors=5
$attempt.seconds=42
$attempt.details='先取前厅抹布'
Request-TrainingApi POST learning/attempts 204 $attempt $ticket
$attempt.state='passed'
Request-TrainingApi POST learning/attempts 204 $attempt $ticket
$first=(Request-TrainingApi GET learning/records 200 $null $ticket).items
if ($first.Count -ne 1 -or $first[0].state -ne 'failed' -or $first[0].details -ne $attempt.details){throw '重复结算覆盖结果'}
$attempt.key=[guid]::NewGuid().ToString('N')
$attempt.score=100
$attempt.errors=0
$attempt.details=''
Request-TrainingApi POST learning/attempts 204 $attempt $ticket
$attempt.state='started'
Request-TrainingApi POST learning/attempts 204 $attempt $ticket
$attempt.key=[guid]::NewGuid().ToString('N')
$attempt.assignmentId=0
$attempt.state='interrupted'
Request-TrainingApi POST learning/attempts 204 $attempt $ticket
$archive=Request-TrainingApi GET "training/employees/$id" 200 $null $manager
if ($archive.assignments[0].state -ne 'passed' -or $archive.assignments[0].attempts -ne 2 -or
    $archive.records.Count -ne 3 -or $archive.records[0].assignmentId -ne 0 -or
    $archive.records[1].score -ne 100 -or $archive.records[2].errors -ne 5){throw '档案或复训状态异常'}
if ((Request-TrainingApi GET learning/records 200 $null $otherTicket).items.Count -ne 0){throw '档案未隔离'}
Request-TrainingApi POST "training/assignments/$task/withdraw" 409 $null $manager | Out-Null
$otherTask=(Request-TrainingApi GET learning/assignments 200 $null $otherTicket).items[0].id
Request-TrainingApi POST "training/assignments/$otherTask/withdraw" 204 $null $manager
$attempt.assignmentId=$otherTask
Request-TrainingApi POST learning/attempts 409 $attempt $otherTicket | Out-Null
$other.enabled=$false
$other.revision=1
Request-TrainingApi PUT "employees/$secondId" 204 $other $manager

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
