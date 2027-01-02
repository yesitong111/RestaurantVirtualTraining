#requires -Version 7.0
# Run from the project root against Start.ps1 -Sandbox.
$ErrorActionPreference='Stop'
$out='Temp/AcceptanceTheory.tsv'
$group="理论教学"
. "$PSScriptRoot/Sandbox.ps1"
try{
    $catalog=Request-TrainingApi GET training/assignments 200 $null $manager
    foreach($bank in $catalog.courses){
        $idPaper=(Request-TrainingApi POST learning/theory 200 @{module=$bank.module;assignmentId=0} $ticket).id
        $path="learning/theory/$idPaper"
        $paper=Request-TrainingApi GET $path 200 $null $ticket
        foreach($step in $bank.steps){
            $before=$paper.stepCount
            $paper=Request-TrainingApi POST $path 200 @{action='advance';revision=$paper.revision} $ticket
            Check $bank.name $step.title "完成第 $($before+1) 步" "进度 $($paper.stepCount)/4" ($paper.stepCount -eq $before+1)
        }
        for($i=0;$i -lt $paper.questions.Count;$i++){
            $q=$paper.questions[$i]
            $key=$bank.questions|Where-Object prompt -eq $q.prompt
            $answer=[Array]::IndexOf($q.options,$key.options[$key.correct])
            $paper=Request-TrainingApi POST $path 200 @{action='answer';revision=$paper.revision;index=$i;choice=$answer} $ticket
        }
        $result=Request-TrainingApi POST $path 200 @{action='submit';revision=$paper.revision} $ticket
        Check $bank.name '满分交卷' '100 分并通过' "$($result.score) 分 $($result.state)" ($result.score -eq 100 -and $result.state -eq 'passed')
    }
} finally {
    $employee.enabled=$false
    $employee.password=''
    $employee.revision=1
    Request-TrainingApi PUT "employees/$id" 204 $employee $manager
    Request-TrainingApi POST logout 204 $null $manager
}
