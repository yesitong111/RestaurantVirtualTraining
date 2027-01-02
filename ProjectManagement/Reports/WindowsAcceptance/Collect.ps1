#requires -Version 7.0
$ErrorActionPreference='Stop'
$log=Get-Content Temp/AcceptanceCleaning.txt
if($log[-1] -ne 'END' -or ($log -match 'FAIL|MISS') -or ($log -match '^PASS ').Count -ne 3){throw '清洁流程未通过'}
$core=@()
$extra=@()
foreach($name in 'Theory','Demo','Cleaning','Assessment'){
    $rows=Import-Csv "Temp/Acceptance$name.tsv" -Delimiter "`t" -Header 模块,场景,操作,预期,实测,结论
    if($rows.Count -ne @{Theory=25;Demo=36;Cleaning=15;Assessment=9}[$name]){throw "$name 条数异常"}
    foreach($row in $rows){
        if($row.结论 -ne 'PASS' -or !$row.实测){throw $row.操作}
        if($name -eq 'Demo' -and $row.操作 -like '章节跳转*' -and ($row.场景 -ne 'Place' -or $row.操作 -eq '章节跳转 1')){
            $extra+=$row
        }else{$core+=$row}
    }
}
if($core.Count -ne 60 -or $extra.Count -ne 25){throw '数量异常'}
$i=0
$report=foreach($row in ($core+$extra)){
    $i++
    $code=if($i -le 60){'F{0:D3}' -f $i}else{'X{0:D3}' -f ($i-60)}
    $row|Select-Object @{n='编号';e={$code}},*
}
$report|Export-Csv "$PSScriptRoot/Functional.csv" -Encoding utf8BOM -NoTypeInformation
Copy-Item Temp/AcceptanceCleaning.txt "$PSScriptRoot/Cleaning.txt"
$report|Group-Object 模块|Select-Object Name,Count
