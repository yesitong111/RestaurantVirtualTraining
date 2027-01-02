#requires -Version 7.0
# Run from the project root against Start.ps1 -Sandbox.
$ErrorActionPreference='Stop'
$out='Temp/AcceptanceAssessment.tsv'
$group="考核评估"
. "$PSScriptRoot/Sandbox.ps1"
try{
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
Check '核单送餐' '错误纠正关联' 'HTTP 400' "HTTP $lastStatus" ($lastStatus -eq 400)
$trace.events[2].resolvedBy=4
$trace.earned[1]=35
Request-TrainingApi POST learning/attempts 400 $trial $ticket |Out-Null
Check '核单送餐' '分项与总分不一致' 'HTTP 400' "HTTP $lastStatus" ($lastStatus -eq 400)
$trace.earned[1]=25
Request-TrainingApi POST learning/attempts 204 $trial $ticket
Check '核单送餐' '有效实操结算' 'HTTP 204' "HTTP $lastStatus" ($lastStatus -eq 204)
$trace.events[2].text='不应覆盖'
Request-TrainingApi POST learning/attempts 204 $trial $ticket
Check '核单送餐' '重复提交' 'HTTP 204' "HTTP $lastStatus" ($lastStatus -eq 204)
$row=(Request-TrainingApi GET learning/records 200 $null $ticket).items[0]
if(!$row.traced -or $row.score -ne 90){throw '实操快照未关联'}
Check 核单送餐 过程与成绩关联 "90 分含过程" "$($row.score) 分 traced=$($row.traced)" ($row.traced -and $row.score -eq 90)
$path="records/$($row.id)/trace"
Request-TrainingApi GET "training/$path" 403 $null $ticket |Out-Null
Check '核单送餐' '员工读取管理记录' 'HTTP 403' "HTTP $lastStatus" ($lastStatus -eq 403)
foreach($pair in @(@('learning',$ticket),@('training',$manager))){
    $saved=Request-TrainingApi GET "$($pair[0])/$path" 200 $null $pair[1]
    if($saved.events.Count -ne 8 -or $saved.events[2].text -ne '模拟操作' -or
       $saved.events[2].resolvedBy -ne 4){throw '操作历史内容或重试异常'}
Check 核单送餐 "$($pair[0]) 读取原始过程" "8 个事件且纠正指向第 4 步" "$($saved.events.Count) 个事件，纠正 $($saved.events[2].resolvedBy)" ($saved.events[2].resolvedBy -eq 4)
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
Check '核单送餐' '超时结算' 'HTTP 204' "HTTP $lastStatus" ($lastStatus -eq 204)
} finally {
    $employee.enabled=$false
    $employee.password=''
    $employee.revision=1
    Request-TrainingApi PUT "employees/$id" 204 $employee $manager
    Request-TrainingApi POST logout 204 $null $manager
}
