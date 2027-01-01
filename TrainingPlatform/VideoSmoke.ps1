#requires -Version 7.0
# Run against Start.ps1 -Sandbox with a disposable H.264 MP4 longer than 4 seconds.
param([Parameter(Mandatory)][string]$Sample)
$ErrorActionPreference='Stop'
$store=Join-Path $env:LOCALAPPDATA 'PinggeTraining-Sandbox'
if (!(Test-Path "$store/mysql.pid") -or !(Test-Path $Sample -PathType Leaf)) {throw '需要沙盒服务和测试片。'}
function Invoke-VideoTest($method,$path,$expected,$token='',$payload=$null,$file='',$range='') {
    $headers=@{}
    if($token){$headers.Authorization="Bearer $token"}
    if($range){$headers.Range=$range}
    $argsMap=@{Uri="http://127.0.0.1:5186/api/$path";Method=$method;Headers=$headers;NoProxy=$true;SkipHttpErrorCheck=$true}
    if($file){$argsMap.InFile=$file;$argsMap.ContentType='video/mp4'}
    elseif($payload){$argsMap.Body=ConvertTo-Json $payload;$argsMap.ContentType='application/json; charset=utf-8'}
    Write-Host "$method $path"
    $response=Invoke-WebRequest @argsMap
    if($response.StatusCode -ne $expected){throw "$path 预期 $expected，实得 $($response.StatusCode)"}
    if($range -and $response.RawContentLength -ne 16){throw '视频分段响应长度错误'}
    if($response.Content -and !$range){return ConvertFrom-Json $response.Content}
}
$secrets=Import-Clixml "$store/credentials.xml"
$admin=(Invoke-VideoTest POST login 200 '' @{role='admin';username='admin';password=[Net.NetworkCredential]::new('',$secrets.admin).Password}).token
function Get-Library {Invoke-VideoTest GET videos 200 $admin}
$initial=Get-Library
$course=$initial.lessons | Where-Object {$_.film -and $_.id -notin $initial.items.lesson} |Select-Object -First 1
if(!$course){throw '需要一个没有视频的沙盒课程'}
$lesson=$course.id
$code='film-'+[guid]::NewGuid().ToString('N').Substring(0,10)
$person=@{name='视频测试';username=$code;number=$code;password=[guid]::NewGuid().ToString();position='hall';enabled=$true;revision=0}
$uid=(Invoke-VideoTest POST employees 201 $admin $person).id
$ids=@()
try {
    $staff=(Invoke-VideoTest POST login 200 '' @{role='employee';username=$code;password=$person.password}).token
    $revision=(Get-Library).revision
    $url="videos/$($lesson)?revision=$revision"
    Invoke-VideoTest GET videos 401 |Out-Null
    Invoke-VideoTest POST $url 403 $staff $null "$PSScriptRoot/Start.cmd" |Out-Null
    Invoke-VideoTest POST $url 400 $admin $null "$PSScriptRoot/Start.cmd" |Out-Null
    Invoke-VideoTest POST "videos/bad?revision=$revision" 400 $admin $null "$PSScriptRoot/Start.cmd" |Out-Null
    if(@($initial.lessons|Where-Object film).Count -ne 3 -or 'Welcome' -in $initial.lessons.id){throw '实拍目录异常'}
    foreach($excluded in 'Welcome','Serve'){
        Invoke-VideoTest POST "videos/$($excluded)?revision=$revision" 400 $admin $null $Sample |Out-Null
    }
    for($i=0;$i -lt 2;$i++){
        $revision=(Get-Library).revision
        Invoke-VideoTest POST "videos/$($lesson)?revision=$revision" 204 $admin $null $Sample
        $lib=Get-Library
        $id=$lib.items[0].id
        $ids+=$id
        Invoke-VideoTest GET "videos/$id" 404 $staff |Out-Null
        Invoke-VideoTest PUT "videos/$id" 409 $admin @{revision=$revision;action='publish'} |Out-Null
        Invoke-VideoTest PUT "videos/$id" 403 $staff @{revision=$lib.revision;action='publish'} |Out-Null
        $edit=@{revision=$lib.revision;action='edit';second=3;third=2;title='分段测试'}
        Invoke-VideoTest PUT "videos/$id" 400 $admin $edit |Out-Null
        $edit.second=1
        Invoke-VideoTest PUT "videos/$id" 204 $admin $edit
        Invoke-VideoTest PUT "videos/$id" 204 $admin @{revision=(Get-Library).revision;action='publish'}
        $visible=@((Invoke-VideoTest GET videos 200 $staff).items|Where-Object lesson -eq $lesson)
        if($visible.Count -ne 1 -or $visible[0].id -ne $id -or $visible[0].third -ne 2){throw '发布状态或分段错误'}
        Invoke-VideoTest GET "videos/$id" 206 $staff $null '' 'bytes=0-15'
        Invoke-VideoTest PUT "videos/$id" 400 $admin @{revision=(Get-Library).revision;action='delete'}|Out-Null
    }
    Invoke-VideoTest GET "videos/$($ids[0])" 404 $staff |Out-Null
    Invoke-VideoTest PUT "videos/$id" 204 $admin @{revision=(Get-Library).revision;action='hide'}
    Invoke-VideoTest GET "videos/$id" 404 $staff |Out-Null
} finally {
    $person.revision=1
    $person.enabled=$false
    $person.password=''
    Invoke-VideoTest PUT "employees/$uid" 204 $admin $person
    foreach($id in $ids){
        $record=(Get-Library).items|Where-Object id -eq $id
        if($record.published){Invoke-VideoTest PUT "videos/$id" 204 $admin @{revision=(Get-Library).revision;action='hide'}}
        Invoke-VideoTest PUT "videos/$id" 204 $admin @{revision=(Get-Library).revision;action='delete'}
        Invoke-VideoTest GET "videos/$id" 404 $admin |Out-Null
    }
    Invoke-VideoTest POST logout 204 $admin
}
'PASS admin/employee, invalid upload, version conflict, markers, publish, range, replacement, withdrawal and deletion'
