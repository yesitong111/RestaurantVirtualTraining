export const ratio=(n,d)=>d?Number((n*100/d).toFixed(1))+'%':'—'
export const delta=n=>n==null?'—':(n>0?'+':'')+n
export const period=d=>d.from?d.from+' 至 '+d.to:'全部时间'
export const conclusion=t=>!t.rounds?'待结算':t.passed?(t.retry?'复训通过':'首次通过'):(t.coached?'指导后待通过':'待复训')
export const evidence=i=>i.passed==null?'待补测':(i.score==null?'未计分':i.score+' 分')+(i.passed?' · 通过':' · 未通过')
export const needs=p=>p.skills.flatMap(s=>s.items).filter(i=>i.passed!==true)
  .sort((a,b)=>Number(a.passed==null)-Number(b.passed==null))

export function coverage(profiles){
  const groups=new Map()
  for(const p of profiles)for(const s of p.skills){
    if(!groups.has(s.name))groups.set(s.name,{name:s.name,passed:0,review:[],missing:[]})
    const group=groups.get(s.name)
    if(s.status==='已通过')group.passed++
    else if(s.status==='需复习')group.review.push(p)
    else group.missing.push(p)
  }
  return Array.from(groups.values())
}

// 每行对应一名员工，或同一任务的一轮结算。没有结算的任务仍保留一行。
export function reportRows(data,positions,detail){
  const columns=['生成时间','统计周期','工号','姓名','岗位','账号状态']
  const identity=p=>[data.generated,period(data),p.number,p.name,positions[p.position],p.enabled?'启用':'停用']
  if(!detail)return [
    [...columns,'有效任务','完成任务','逾期','结算轮次','理论均分','实操均分','综合分','通过能力项','岗位能力项','能力评价','建议优先练习','模块最近计分','专项结算依据'],
    ...data.profiles.map(p=>[...identity(p),p.assigned,p.completed,p.overdue,p.rounds,p.theory,p.practice,p.composite,
      p.met,p.skills.length,p.skills.map(s=>s.name+' · '+s.status).join(' / '),needs(p)[0]?.name||'',
      p.scores.map(s=>s.name+' '+s.score+' 分 '+s.date).join(' / '),
      p.skills.flatMap(s=>s.items.map(i=>[i.name,evidence(i),i.date].filter(Boolean).join(' '))).join(' / ')])
  ]
  const people=new Map(data.profiles.map(p=>[p.id,p]))
  return [
    [...columns,'任务编号','任务','模块','当前截止日','任务结果','是否逾期','首考分','首次达标或最近分','分差','记录编号','轮次','结算时间','成绩','判定','错误次数','指导时间','复训意见','复训截止日'],
    ...data.progress.items.flatMap(t=>(t.rounds?t.history:[null]).map((r,index)=>[
      ...identity(people.get(t.owner)),t.id,t.title,t.module,t.due,conclusion(t),t.late?'是':'否',t.first,t.final,t.change,
      r?.id,r?index+1:null,r?.date,r?.score,r?(r.passed?'通过':'未通过'):'',r?.errors,r?.reviewed,r?.note,r?.reviewDue
    ]))
  ]
}

export function csv(rows){
  function cell(value){
    let text=String(value??'')
    if(typeof value==='string' && /^\s*[=+@\-＝＋＠－]/u.test(text))text="'"+text
    return '"'+text.replaceAll('"','""')+'"'
  }
  return '\uFEFF'+rows.map(row=>row.map(cell).join(',')).join('\r\n')
}
export function download(data,positions,detail){
  const url=URL.createObjectURL(new Blob([csv(reportRows(data,positions,detail))],{type:'text/csv;charset=utf-8'}))
  const link=document.createElement('a')
  link.href=url
  link.download=(detail?'任务复训明细':'员工岗位评价')+'_'+data.generated.replace(/\D/g,'')+'.csv'
  link.click()
  setTimeout(()=>URL.revokeObjectURL(url),30000)
}
