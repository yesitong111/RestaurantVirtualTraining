import {test} from 'node:test'
import assert from 'node:assert/strict'
import {priorAttempt,comparePractice} from '../src/practice.js'

test('只比较同一任务同一模块之前最后一轮已结算且有明细的成绩',()=>{
  const row={id:8,assignmentId:5,module:'DeliveryCheck',state:'passed',traced:1}
  const records=[{...row,id:1},{...row,id:4},{...row,id:7,state:'interrupted'},
    {...row,id:6,assignmentId:4},{...row,id:7,module:'Dishwashing'},{...row,id:7,traced:0},row]
  assert.equal(priorAttempt(records,row).id,4)
  assert.equal(priorAttempt(records,{...row,assignmentId:0}),undefined)
  assert.equal(priorAttempt(records,{...row,state:'interrupted'}),undefined)
})

test('重复失误保留次数，已纠正仍记失误，未覆盖的操作不能算掌握',()=>{
  const miss=code=>({code,error:true,expected:code})
  const old={rule:'v1',criteria:'80',possible:[50,35,15],events:[miss('ticket'),miss('ticket'),miss('check'),miss('deliver')]}
  const now={...old,events:[miss('ticket'),{code:'ticket'},{code:'check'}]}
  const diff=comparePractice(old,now)
  assert.deepEqual([diff.previous,diff.current],[4,1])
  assert.deepEqual(diff.findings.map(f=>f.status),['再次失误','本次无误','本次未覆盖'])
  assert.equal(comparePractice(old,{...now,rule:'v2'}),null)
  assert.equal(comparePractice(old,{...now,criteria:'90'}),null)
  assert.equal(comparePractice(old,{...now,possible:[100]}),null)
})
