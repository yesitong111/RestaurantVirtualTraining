export function priorAttempt(records,row){
  if(!row.assignmentId || !['passed','failed'].includes(row.state))return
  return records.filter(r=>r.id<row.id && r.assignmentId===row.assignmentId &&
    r.module===row.module && r.traced && ['passed','failed'].includes(r.state))
    .sort((a,b)=>b.id-a.id)[0]
}

export function comparePractice(before,after){
  if(!before || before.rule!==after.rule || before.criteria!==after.criteria ||
    JSON.stringify(before.possible)!==JSON.stringify(after.possible))return null
  const mistakes=trace=>trace.events.filter(e=>e.error)
  const steps=new Set(mistakes(before).map(e=>e.code))
  const findings=[...steps].map(code=>{
    const old=mistakes(before).find(e=>e.code===code)
    const seen=after.events.filter(e=>e.code===code)
    return {name:old.expected,status:seen.some(e=>e.error)?'再次失误':seen.length?'本次无误':'本次未覆盖'}
  })
  return {previous:mistakes(before).length,current:mistakes(after).length,findings}
}
