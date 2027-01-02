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
# 网页只传递选择。独立客户端仍然使用自己的登录状态读取、开始任务。
$send=@{module='CleanHall';assignmentId=$task}
Request-TrainingApi POST learning/launch 401 $send | Out-Null
Request-TrainingApi POST learning/launch 403 $send $manager | Out-Null
Request-TrainingApi POST learning/launch 409 $send $otherTicket | Out-Null
Request-TrainingApi POST learning/launch 204 $send $ticket
$received=Request-TrainingApi GET learning/assignments 200 $null $ticket
if ($received.launch.assignmentId -ne $task -or $received.launch.module -ne 'CleanHall' -or
    !$received.modules.DeliveryCheck -or !$received.modules.DeliveryIncident -or $received.items[0].state -ne 'pending'){
    throw '网页实训选择、模块或进度异常'
}
if ((Request-TrainingApi GET learning/assignments 200 $null $otherTicket).launch){throw '网页实训未按账号隔离'}
Request-TrainingApi POST learning/launch 400 @{module='TheoryService';assignmentId=0} $ticket | Out-Null
Request-TrainingApi POST learning/launch 409 @{module='DeliveryIncident';assignmentId=$task} $ticket | Out-Null
foreach($mode in 'DeliveryCheck','DeliveryIncident'){
    Request-TrainingApi POST learning/launch 204 @{module=$mode;assignmentId=0} $ticket
    $selection=(Request-TrainingApi GET learning/assignments 200 $null $ticket).launch
    if($selection.module -ne $mode -or $selection.assignmentId -ne 0){throw '自主实训选择异常'}
}
Request-TrainingApi POST learning/launch 204 @{module='';assignmentId=0} $ticket
if((Request-TrainingApi GET learning/assignments 200 $null $ticket).launch){throw '网页选择未清除'}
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
$coach=@{attemptId=$first[0].id;note='请先清理桌面再拖地';due=(Get-Date).AddDays(9).ToString('yyyy-MM-dd')}
$reviewPath="training/assignments/$task/coach"
Request-TrainingApi POST $reviewPath 403 $coach $ticket | Out-Null
Request-TrainingApi POST $reviewPath 400 @{attemptId=$first[0].id;note='';due=$coach.due} $manager | Out-Null
Request-TrainingApi POST $reviewPath 409 @{attemptId=2147483647;note='模拟过期记录';due=$coach.due} $manager | Out-Null
Request-TrainingApi POST $reviewPath 204 $coach $manager
Request-TrainingApi POST $reviewPath 409 $coach $manager | Out-Null
$retryTask=(Request-TrainingApi GET learning/assignments 200 $null $ticket).items[0]
Request-TrainingApi GET learning/evaluation 401 | Out-Null
Request-TrainingApi GET learning/evaluation 403 $null $manager | Out-Null
$waiting=(Request-TrainingApi GET learning/evaluation 200 $null $ticket)
if ($waiting.progress.retry -ne 1 -or $waiting.progress.afterCoach -or $waiting.progress.pairs -or
    $waiting.profiles[0].skills[1].status -ne '需复习'){throw '待复训或未结算配对异常'}
$isolated=Request-TrainingApi GET "learning/evaluation?employee=$id" 200 $null $otherTicket
if ($isolated.profiles.Count -ne 1 -or $isolated.profiles[0].id -ne $secondId -or
    $isolated.progress.coached -or $isolated.progress.items[0].rounds){throw '员工岗位报告越权'}
if ($retryTask.feedback -ne $coach.note -or $retryTask.due -ne $coach.due -or $retryTask.state -ne 'failed'){throw '复训反馈或期限未同步'}
if ((Request-TrainingApi GET learning/assignments 200 $null $otherTicket).items[0].feedback){throw '其他员工可见反馈'}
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
Request-TrainingApi POST $reviewPath 409 $coach $manager | Out-Null
if ($archive.records[2].feedback -ne $coach.note -or $archive.records[1].feedback){throw '复训记录关联错误'}
if ($archive.assignments[0].state -ne 'passed' -or $archive.assignments[0].attempts -ne 2 -or
    $archive.records.Count -ne 3 -or $archive.records[0].assignmentId -ne 0 -or
    $archive.records[1].score -ne 100 -or $archive.records[2].errors -ne 5){throw '档案或复训状态异常'}
if ((Request-TrainingApi GET learning/records 200 $null $otherTicket).items.Count -ne 0){throw '档案未隔离'}
Request-TrainingApi POST "training/assignments/$task/withdraw" 409 $null $manager | Out-Null
$otherTask=(Request-TrainingApi GET learning/assignments 200 $null $otherTicket).items[0].id
$partial=(Request-TrainingApi GET "training/analytics?employee=$id" 200 $null $manager).profiles[0]
if ($partial.practice -ne 100 -or $null -ne $partial.theory -or $null -ne $partial.composite){
    throw '单项缺分时不应推算综合成绩'
}
Request-TrainingApi POST learning/launch 204 @{module='CleanHall';assignmentId=$otherTask} $otherTicket
Request-TrainingApi POST "training/assignments/$otherTask/withdraw" 204 $null $manager
if((Request-TrainingApi GET learning/assignments 200 $null $otherTicket).launch){throw '已撤回任务仍可从网页接收'}
$attempt.assignmentId=$otherTask
Request-TrainingApi POST learning/attempts 409 $attempt $otherTicket | Out-Null
# 单独验证所有理论课程。只在 Smoke.ps1 已验证的沙盒内使用测试员工。
$catalog=Request-TrainingApi GET training/assignments 200 $null $manager
if ($catalog.courses.Count -ne 5){throw '课程数量异常'}
$issued=@{title='理论指定任务'; module='TheoryService'; employees=@($id,$secondId); due=$issue.due}
Request-TrainingApi POST training/assignments 200 $issued $manager | Out-Null
$assigned=((Request-TrainingApi GET learning/assignments 200 $null $ticket).items|Where-Object module -eq 'TheoryService').id
$begin=@{module='TheoryService';assignmentId=$assigned}
Request-TrainingApi POST learning/theory 409 $begin $otherTicket | Out-Null
Request-TrainingApi POST learning/theory 403 $begin $manager | Out-Null
$forged=@{module='TheoryService';assignmentId=$assigned;state='passed';score=100;key=[guid]::NewGuid().ToString('N')}
Request-TrainingApi POST learning/attempts 400 $forged $ticket | Out-Null
$otherId=((Request-TrainingApi GET learning/assignments 200 $null $otherTicket).items|Where-Object module -eq 'TheoryService').id
$cancelled=(Request-TrainingApi POST learning/theory 200 @{module='TheoryService';assignmentId=$otherId} $otherTicket).id
Request-TrainingApi POST "training/assignments/$otherId/withdraw" 204 $null $manager
Request-TrainingApi POST "learning/theory/$cancelled" 409 @{action='advance';revision=0} $otherTicket | Out-Null
if ((Request-TrainingApi GET learning/records 200 $null $otherTicket).items[0].state -ne 'interrupted'){throw '撤回后状态错误'}

# 首次指定任务 60 分，随后自主学习不代替指定任务通过，再以 80 分复训。
foreach ($round in 0..6) {
    $bank=$catalog.courses[($round -eq 6 ? 0 : $round%5)]
    $linked=$round -in 0,6
    $begin=@{module=$bank.module;assignmentId=($linked ? $assigned : 0)}
    $n=(Request-TrainingApi POST learning/theory 200 $begin $ticket).id
    $path="learning/theory/$n"
    Request-TrainingApi GET $path 404 $null $otherTicket | Out-Null
    $run=Request-TrainingApi GET $path 200 $null $ticket
    if ($run.questions.Count -ne 5 -or $run.steps.Count -ne 4 -or ($run.questions|Where-Object {$_.correct -ne -1 -or $_.why})){throw '试卷不完整或提前给出答案'}
    Request-TrainingApi POST $path 400 @{action='answer';revision=0;index=0;choice=0} $ticket | Out-Null
    foreach ($step in $run.steps){
        if ($step.path.Count -ne 3){throw '操作示意节点缺失'}
        $run=Request-TrainingApi POST $path 200 @{action='advance';revision=$run.revision} $ticket
    }
    Request-TrainingApi POST $path 409 @{action='advance';revision=0} $ticket | Out-Null
    Request-TrainingApi POST $path 400 @{action='submit';revision=$run.revision} $ticket | Out-Null
    Request-TrainingApi POST $path 400 @{action='answer';revision=$run.revision;index=0;choice=3} $ticket | Out-Null
    $wrong=switch ($round) {0 {2} 6 {1} default {0}}
    for ($i=0;$i -lt 5;$i++) {
        $q=$run.questions[$i]
        $standard=$bank.questions|Where-Object prompt -eq $q.prompt
        $answer=[Array]::IndexOf($q.options,$standard.options[$standard.correct])
        if($answer -lt 0){throw '题目与选项不一致'}
        if($i -lt $wrong){$answer=($answer+1)%3}
        $run=Request-TrainingApi POST $path 200 @{action='answer';revision=$run.revision;index=$i;choice=$answer} $ticket
        if ($i -eq 1) {
            if ((Request-TrainingApi POST learning/theory 200 $begin $ticket).id -ne $n){throw '续答重复建档'}
            $run=Request-TrainingApi GET $path 200 $null $ticket
            if ($run.answers[1] -ne $answer){throw '未保存选项'}
        }
    }
    $submit=@{action='submit';revision=$run.revision;score=0}
    $result=Request-TrainingApi POST $path 200 $submit $ticket
    $again=Request-TrainingApi POST $path 200 $submit $ticket
    if ($result.score -ne 100-20*$wrong -or $again.score -ne $result.score -or !$result.questions[0].why){throw '评分、解析或幂等错误'}
    Request-TrainingApi POST $path 409 @{action='answer';revision=$result.revision;index=0;choice=1} $ticket|Out-Null
    $t=(Request-TrainingApi GET learning/assignments 200 $null $ticket).items | Where-Object id -eq $assigned
    if ($t.state -ne ($round -eq 6 ? 'passed' : 'failed')){throw '自主学习与任务进度错误'}
}
$profile=Request-TrainingApi GET "training/employees/$id" 200 $null $manager
$grades=@($profile.records|Where-Object assignmentId -eq $assigned)
if($grades.Count -ne 2 -or $grades[0].score -ne 80 -or $grades[1].score -ne 60 -or $grades[1].details -notmatch '正解'){throw '理论学习档案错误'}

# 统计只读权限、筛选和复训口径。只核对本轮新建的两名员工。
Request-TrainingApi GET training/analytics 401 | Out-Null
Request-TrainingApi GET training/analytics 403 $null $ticket | Out-Null
Request-TrainingApi GET 'training/analytics?position=unknown' 400 $null $manager | Out-Null
Request-TrainingApi GET 'training/analytics?from=2025-02-01&to=2025-01-01' 400 $null $manager | Out-Null
$url="training/analytics?employee=$id"
$report=Request-TrainingApi GET "$url&position=hall" 200 $null $manager
$s=$report.summary
$row=$report.profiles[0]
$progress=$report.progress
$mine=Request-TrainingApi GET learning/evaluation 200 $null $ticket
if ($progress.settled -ne 2 -or $progress.firstPass -ne 0 -or $progress.retry -ne 2 -or
    $progress.recovered -ne 2 -or $progress.coached -ne 1 -or $progress.afterCoach -ne 1 -or
    $progress.pairs -ne 2 -or $progress.change -ne 22.5 -or $mine.progress.change -ne $progress.change -or
    ($progress.items | Where-Object id -eq $task).history[0].note -ne $coach.note){
    throw '首考、复训指导或前后成绩异常'
}
if ($row.skills.Count -ne 2 -or $row.met -ne 1 -or $row.skills[0].status -ne '待补测' -or
    $row.skills[1].status -ne '已通过' -or $row.skills[0].items[0].score -ne 80 -or
    $mine.profiles[0].met -ne $row.met){throw '岗位能力评价与模块最新结果不一致'}
if ($s.staff -ne 1 -or $s.assigned -ne 2 -or $s.completed -ne 2 -or $s.rounds -ne 9 -or
    $s.passed -ne 7 -or $report.byRole[0].completed -ne 2 -or $report.timeline.Count -ne 9 -or
    $row.theory -ne 96 -or $row.practice -ne 100 -or $row.composite -ne 98 -or $s.composite -ne 98){
    throw '统计未正确处理复训、中断或综合评价'
}
if ($s.errors -ne 8 -or $s.classified -ne 4 -or
    ($report.errors | Where-Object kind -eq theory | Measure-Object count -Sum).Sum -ne 3){
    throw '错题统计或历史错误归类异常'
}
$empty=Request-TrainingApi GET "$url&to=2001-01-01" 200 $null $manager
$cancelledReport=Request-TrainingApi GET "training/analytics?employee=$secondId" 200 $null $manager
foreach ($result in $empty,$cancelledReport) {
    if ($result.progress.items.Count -or $null -ne $result.progress.change -or $result.profiles[0].met){
        throw '空范围或撤回任务影响复训、能力结果'
    }
    if ($result.summary.assigned -or $result.summary.rounds -or $null -ne $result.summary.composite){
        throw '日期或撤回任务过滤异常'
    }
}
$unscored=@{module='IngredientKnowledge';assignmentId=0;state='passed';score=-1;key=[guid]::NewGuid().ToString('N')}
Request-TrainingApi POST learning/attempts 204 $unscored $ticket
$s=(Request-TrainingApi GET $url 200 $null $manager).summary
if ($s.rounds -ne 10 -or $s.scored -ne 9 -or $s.composite -ne 98){throw '未计分学习影响了成绩'}

# 已通过后再次练习未通过，不冲销任务，也不应虚构未计分实操的分数。
$repeat=@{module='CleanHall';assignmentId=$task;state='failed';score=-1;key=[guid]::NewGuid().ToString('N')}
Request-TrainingApi POST learning/attempts 204 $repeat $ticket
$current=Request-TrainingApi GET $url 200 $null $manager
$clean=$current.progress.items|Where-Object id -eq $task
if (!$clean.passed -or $clean.rounds -ne 3 -or $clean.final -ne 100 -or $clean.change -ne 25 -or
    $current.progress.recovered -ne 2 -or $current.profiles[0].skills[1].status -ne '需复习' -or
    $null -ne $current.profiles[0].skills[1].items[1].score -or $current.summary.composite -ne 98){
    throw '通过后练习覆盖任务或未计分结算覆盖分数'
}
$repeat.state='passed'
$repeat.key=[guid]::NewGuid().ToString('N')
Request-TrainingApi POST learning/attempts 204 $repeat $ticket
$now=Request-TrainingApi GET learning/evaluation 200 $null $ticket
if ($now.profiles[0].met -ne 1 -or $now.progress.pairs -ne 2 -or $now.progress.change -ne 22.5){
    throw '未计分通过或重复练习导致统计异常'
}

# 过程快照与结算原子写入，验证超时、非法纠正关联、篡改分数、重复结算与员工隔离。
$steps=@('exam.start','ticket','check','check','cutlery','spoon','pickup','deliver')
$trace=@{mode='岗位考核';rule='delivery-v1';criteria='120 秒';score=90;examMs=7000
    labels=@('步骤完整','操作规范','送餐时效');earned=@(50,25,15);possible=@(50,35,15)
    events=@(for($i=0;$i -lt $steps.Count;$i++){
        @{ms=$i*1000;code=$steps[$i];text='模拟操作';error=($i -eq 2);expected='';lesson='Serve';chapter=0;resolvedBy=0}
    })}
$trace.events[2].expected='核对票据'
$trace.events[2].resolvedBy=6
$trial=@{module='DeliveryCheck';assignmentId=0;state='passed';key=[guid]::NewGuid().ToString('N')
    score=90;errors=1;seconds=7;traces=@($trace)}
Request-TrainingApi POST learning/attempts 400 $trial $ticket |Out-Null
$trace.events[2].resolvedBy=4
$trace.earned[1]=35
Request-TrainingApi POST learning/attempts 400 $trial $ticket |Out-Null
$trace.earned[1]=25
Request-TrainingApi POST learning/attempts 204 $trial $ticket
$trace.events[2].text='不应覆盖'
Request-TrainingApi POST learning/attempts 204 $trial $ticket
$row=(Request-TrainingApi GET learning/records 200 $null $ticket).items[0]
if(!$row.traced -or $row.score -ne 90){throw '实操快照未关联'}
$path="records/$($row.id)/trace"
Request-TrainingApi GET "learning/$path" 404 $null $otherTicket |Out-Null
Request-TrainingApi GET "training/$path" 403 $null $ticket |Out-Null
foreach($pair in @(@('learning',$ticket),@('training',$manager))){
    $saved=Request-TrainingApi GET "$($pair[0])/$path" 200 $null $pair[1]
    if($saved.events.Count -ne 8 -or $saved.events[2].text -ne '模拟操作' -or
       $saved.events[2].resolvedBy -ne 4){throw '操作历史内容或重试异常'}
}
$trial.key=[guid]::NewGuid().ToString('N')
$trial.state='failed'
$trial.errors=0
$trial.seconds=120
$trial.score=$trace.score=14
$trace.earned=@(8,6,0)
$trace.events=$trace.events[0..1]
$trace.examMs=120000
Request-TrainingApi POST learning/attempts 204 $trial $ticket
$trial.key=[guid]::NewGuid().ToString('N')
$trial.module='Dishwashing'
$trial.score=-1
$trial.state='interrupted'
$trial.traces=@(@{mode='岗位练习';criteria='练习';rule='practice-v1';score=-1;labels=@();earned=@();possible=@()
    events=@(1..200|ForEach-Object {@{code='wash';text="清洗操作 $_";expected='';lesson='Wash';ms=$_}})})
Request-TrainingApi POST learning/attempts 204 $trial $ticket
$row=(Request-TrainingApi GET learning/records 200 $null $ticket).items[0]
if((Request-TrainingApi GET "learning/records/$($row.id)/trace" 200 $null $ticket).events.Count -ne 200){
    throw '长记录丢失步骤'
}

$station=@{mode='岗位考核';criteria='满 60 分，须完成订单';rule='station-v1';score=75;rawScore=75;threshold=60
    blocked='调料与订单不符';labels=@('流程完整','订单正确','操作顺序','失误控制','完成时效')
    earned=@(40,0,15,10,10);possible=@(40,25,15,10,10);events=@()}
$trial.traces=@($station)
$trial.key=[guid]::NewGuid().ToString('N')
$trial.module='StationAssessment'
$trial.score=75
$trial.state='passed'
Request-TrainingApi POST learning/attempts 400 $trial $ticket |Out-Null
$trial.state='failed'
Request-TrainingApi POST learning/attempts 204 $trial $ticket

$other.enabled=$false
$other.revision=1
# 校验在学试卷隔离，测试结束后恢复原设置。
$course=$catalog.courses | Where-Object module -eq 'TheoryClose'
$coursePath='training/courses/'+$course.module
$questions=ConvertFrom-Json (ConvertTo-Json $course.questions -Depth 8)
$questions[0].prompt='打烊时先检查哪项设备状态？'
$testCourse=@{revision=$course.revision;pass=100;questions=$questions}
Request-TrainingApi PUT $coursePath 403 $testCourse $ticket | Out-Null
$bad=$testCourse.Clone()
$bad.pass=99
Request-TrainingApi PUT $coursePath 400 $bad $manager | Out-Null
$oldPaper=(Request-TrainingApi POST learning/theory 200 @{module=$course.module;assignmentId=0} $otherTicket).id
$published=Request-TrainingApi PUT $coursePath 200 $testCourse $manager
try {
    Request-TrainingApi PUT $coursePath 409 $testCourse $manager | Out-Null
    $old=Request-TrainingApi GET "learning/theory/$oldPaper" 200 $null $otherTicket
    if($old.pass -ne $course.pass){throw '在学试卷被改写'}
    $visible=(Request-TrainingApi GET learning/assignments 200 $null $ticket).courses | Where-Object module -eq $course.module
    if($visible.pass -ne 100 -or $visible.questions -ne 5){throw '学生课程版本未更新'}
    $probe=@{title='课程版本验证';module=$course.module;employees=@($secondId);due=$issue.due}
    Request-TrainingApi POST training/assignments 200 $probe $manager | Out-Null
    $probeId=((Request-TrainingApi GET learning/assignments 200 $null $otherTicket).items|Where-Object module -eq $course.module).id
    $newPaper=(Request-TrainingApi POST learning/theory 200 @{module=$course.module;assignmentId=$probeId} $otherTicket).id
    $new=Request-TrainingApi GET "learning/theory/$newPaper" 200 $null $otherTicket
    if($new.pass -ne 100 -or $questions[0].prompt -notin $new.questions.prompt -or
       $questions[0].prompt -in $old.questions.prompt){throw '新旧试卷未隔离'}
} finally {
    $testCourse.revision=$published.revision
    $testCourse.pass=$course.pass
    $testCourse.questions=$course.questions
    Request-TrainingApi PUT $coursePath 200 $testCourse $manager | Out-Null
}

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
if ((Request-TrainingApi GET $url 200 $null $manager).summary.staff){throw '默认统计包含停用员工'}
$past=Request-TrainingApi GET "$url&includeDisabled=true&position=general" 200 $null $manager
if ($past.profiles[0].skills.Count -ne 5 -or $past.progress.coached -ne 1){throw '综合岗位缺少复训记录或能力项'}
if ($past.summary.staff -ne 1 -or $past.summary.completed -ne 2){throw '岗位变更后历史统计异常'}
Request-TrainingApi POST logout 204 $null $manager
Request-TrainingApi GET employees 401 $null $manager | Out-Null
