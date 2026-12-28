import test from 'node:test'
import assert from 'node:assert/strict'
import {csv,reportRows,needs,coverage,ratio,delta,evidence} from '../src/report.js'

const p={id:1,position:'hall',name:'员工',number:'F-01',enabled:true,scores:[],skills:[
  {name:'清洁',status:'待补测',items:[{name:'理论',passed:null}]},
  {name:'核单',status:'需复习',items:[{name:'实操',passed:false,score:0}]}
]}
const data={profiles:[p],progress:{items:[
  {owner:1,rounds:0,title:'等待'},
  {owner:1,rounds:2,title:'复训',retry:true,passed:true,history:[
    {score:0,passed:false,note:'核对桌号'},{score:null,passed:true}]}
]}}

test('按人计入所属专项，先复习未通过的项目',()=>{
  assert.equal(needs(p)[0].name,'实操')
  const groups=coverage([p,{skills:[{name:'核单',status:'已通过'}]}])
  assert.equal(groups[0].missing.length,1)
  assert.equal(groups[1].review[0],p)
  assert.equal(groups[1].passed,1)
})
test('区分零分、未计分、无分母与负分差',()=>{
  assert.equal(ratio(0,2),'0%')
  assert.equal(ratio(0,0),'—')
  assert.equal(delta(-5),'-5')
  assert.equal(delta(0),'0')
  assert.equal(evidence({score:null,passed:true}),'未计分 · 通过')
  assert.equal(evidence({score:0,passed:false}),'0 分 · 未通过')
})
test('待办保留一行，复训每轮独立，指导只归属当轮',()=>{
  const [keys,...values]=reportRows(data,{hall:'前厅'},true)
  assert.equal(values.length,3)
  assert(values.every(r=>r.length===keys.length))
  assert.deepEqual(values.map(r=>r[keys.indexOf('复训意见')]),[undefined,'核对桌号',undefined])
  const [header,row]=reportRows(data,{hall:'前厅'},false)
  assert.equal(header.length,row.length)
  assert.match(row.at(-1),/实操 0 分 · 未通过/)
})
test('CSV 保留中文和换行，转义引号和公式前缀，不改变负数',()=>{
  assert.equal(csv([['包含,"引号"\n',' =1','@值','+1','-1',-1]]),
    '\uFEFF"包含,""引号""\n","\' =1","\'@值","\'+1","\'-1","-1"')
})
