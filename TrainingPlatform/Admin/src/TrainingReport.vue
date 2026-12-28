<script setup>
import {computed} from 'vue'
import {ElIcon} from 'element-plus'
import {Download,Printer,ArrowLeft} from '@element-plus/icons-vue'
import RetryStats from './RetryStats.vue'
import SkillCoverage from './SkillCoverage.vue'
import {period,delta,needs,evidence,conclusion,download} from './report.js'

const props=defineProps({data:Object,positions:Object,scope:String,personal:Boolean,self:Boolean})
defineEmits(['back','archive'])
const people=computed(()=>new Map(props.data.profiles.map(p=>[p.id,p])))
const person=computed(()=>props.personal?props.data.profiles[0]:null)
const summary=computed(()=>props.data.summary)
const tasks=computed(()=>props.data.progress.items)
const title=computed(()=>person.value?person.value.name+' · 岗位能力报告':'培训分析报告')
function print(){
  const old=document.title
  try{document.title=title.value+' '+props.data.generated.slice(0,10);window.print()}
  finally{document.title=old}
}
</script>

<template>
<div class="report">
  <div class="row controls">
    <button @click="$emit('back')"><el-icon><ArrowLeft/></el-icon>{{self?'我的任务':'返回看板'}}</button>
    <button :disabled="!summary.staff" @click="download(data,positions,false)"><el-icon><Download/></el-icon>评价 CSV</button>
    <button :disabled="!tasks.length" @click="download(data,positions,true)"><el-icon><Download/></el-icon>任务明细 CSV</button>
    <button class="primary" @click="print"><el-icon><Printer/></el-icon>打印 / 保存 PDF</button>
  </div>
  <article>
    <div class="caption">杭州平哥餐饮　 /　 培训中心 <span>{{data.generated}} 生成</span></div>
    <h1>{{title}}</h1>
    <p>{{period(data)}}　·　{{person?person.number+'　'+positions[person.position]+(person.enabled?'':'（停用）'):scope}}</p>
    <div class="totals">
      <div>任务完成<b>{{summary.completed}} / {{summary.assigned}}</b></div>
      <div>{{person?'理论均分':'参训人数'}}<b>{{person?(person.theory??'—'):summary.participants}}</b></div>
      <div>{{person?'实操均分':'逾期任务'}}<b>{{person?(person.practice??'—'):summary.overdue}}</b></div>
      <div>{{person?'综合分':'综合均分'}}<b>{{summary.composite??'—'}}</b></div>
    </div>
    <h2>复训成效</h2>
    <RetryStats :progress="data.progress"/>
    <p>任务按下发日筛选，含跨期复训，撤回除外。首次未通过后在原任务通过计为复训通过，含自行重试。分差取首次通过分或最近未通过分减首考分，仅比较两轮都有分数的任务。</p>
    <h2>岗位能力评价 <span>{{person?person.met+' / '+person.skills.length+' 项通过':summary.staff+' 人 · '+summary.assessed+' 人有综合分'}}</span></h2>
    <p>按当前岗位和期内最近一次结算评价，包含自主学习。专项全部通过才算该项通过。未计分的通过记录保留判定。理论和实操分别取各模块最近计分的均值，各占 50%，缺项不计算综合分。</p>
    <template v-if="person">
      <div class="advice" v-if="needs(person).length">优先{{needs(person)[0].passed===false?'复习':'补测'}}　<b>{{needs(person)[0].name}}</b>　<span>如有指定任务，请从任务入口开始。</span></div>
      <div class="skill" v-for="s in person.skills" :key="s.name">
        <div><b>{{s.name}}</b><span :class="s.status==='已通过'?'on':'off'">{{s.status}}</span></div>
        <div><div class="pair" v-for="i in s.items" :key="i.module">
          <strong>{{i.name}}</strong><small>{{i.date||'尚无结算'}}</small><span :class="{off:i.passed===false}">{{evidence(i)}}</span>
        </div></div>
      </div>
      <p v-if="person.scores.length">综合分计分依据　{{person.scores.map(i=>i.name+' '+i.score+' 分').join('　/　')}}</p>
    </template>
    <div class="scroll" v-else-if="summary.staff">
      <SkillCoverage :profiles="data.profiles"/>
      <table>
        <thead><tr><th>员工 / 岗位</th><th>完成任务</th><th>理论 / 实操</th><th>综合</th><th>能力项</th><th>优先跟进</th></tr></thead>
        <tbody><tr v-for="p in data.profiles" :key="p.id">
          <td>{{p.name}}{{p.enabled?'':'（停用）'}}<small>{{p.number}} · {{positions[p.position]}}</small></td>
          <td>{{p.completed}} / {{p.assigned}}</td><td>{{p.theory??'—'}} / {{p.practice??'—'}}</td><td>{{p.composite??'—'}}</td>
          <td>{{p.met}} / {{p.skills.length}}</td><td>{{needs(p)[0]?.name||'已通过全部专项'}}</td>
        </tr></tbody>
      </table>
    </div>
    <p v-else>此范围没有员工。</p>
    <template v-if="data.errors.length">
      <h2>常见问题 <span>按出现次数列出前五项</span></h2>
      <div class="issue" v-for="e in data.errors.slice(0,5)" :key="e.name+e.text"><span>{{e.name}}　{{e.text}}</span><b>{{e.count}} 次</b></div>
    </template>
    <h2>任务与复训记录 <span>共 {{tasks.length}} 份 · 截至报告生成时</span></h2>
    <p v-if="!tasks.length">此范围没有有效任务。</p>
    <div class="task" v-for="t in tasks" :key="t.id">
      <div class="head">
        <b>{{t.title}}　<span :class="t.passed?'on':'off'">{{conclusion(t)}}</span></b>
        <span>{{t.late?'已逾期 · ':''}}{{t.due}} 截止</span>
      </div>
      <small>#{{t.id}}　{{people.get(t.owner).name}} · {{people.get(t.owner).number}}　 /　 {{t.module}}　<span v-if="t.change!=null">分差 {{delta(t.change)}}</span></small>
      <div class="round" v-for="(r,index) in t.history" :key="r.id">
        <div>第 {{index+1}} 轮　{{r.date}}　{{evidence(r)}}　错误 {{r.errors}} 次</div>
        <div class="note" v-if="r.note">复训指导　{{r.note}} <small>{{r.reviewed}} 下发 · {{r.reviewDue}} 截止</small></div>
      </div>
    </div>
    <footer>仅作培训反馈。通过后的练习保留在记录中，不改变任务完成状态。未结算和中断不计入轮次。</footer>
    <button v-if="person" class="primary" @click="$emit('archive',person.id)">查看学习档案</button>
  </article>
</div>
</template>

<style scoped>
.report{max-width:990px;margin:24px auto 60px;font-size:14px;font-variant-numeric:tabular-nums;overflow-wrap:anywhere}
.controls{justify-content:flex-end;gap:8px;margin-bottom:18px}
.controls button:first-child{margin-right:auto}
article{padding:clamp(18px,4vw,54px);background:white;border:1px solid #dce5df;border-top:5px solid var(--green)}
.caption,.head,h2,.issue{display:flex;align-items:baseline;justify-content:space-between;gap:6px;flex-wrap:wrap}
.caption{color:var(--green);font-weight:600;margin-bottom:22px}
small,h2 span,.caption span,.head>span,p,footer{font-size:13px;color:#576f65;font-weight:400;line-height:1.75}
small{display:block}
.totals{display:grid;grid-template-columns:repeat(4,1fr);background:#eef5ef;margin-top:22px;padding:18px 0;gap:12px}
.totals div{padding-left:20px}
.totals b{font-size:25px;display:block;color:var(--green)}
h2{margin:27px 0 9px;padding-bottom:8px;border-bottom:1px solid #b9cdc3;font-size:19px}
.advice{padding:12px 16px;background:#fbf3e8;color:#834918;margin:15px 0}
.skill{display:grid;grid-template-columns:26% 1fr;padding:16px 0;border-bottom:1px solid #dae5dd}
.skill b{display:block;margin-bottom:4px}
.pair{display:grid;grid-template-columns:1fr 1fr auto;align-items:center;gap:4px;padding:4px 0}
.pair strong{font-weight:500}
.pair span{min-width:110px;text-align:right}
.scroll{margin:12px 0}
th,td{padding:10px}
.task,.issue{border-bottom:1px solid #e4ebe6;padding:12px 0}
.issue{flex-wrap:nowrap}.issue b{white-space:nowrap}
.round{margin:8px 0 0;padding-left:12px;border-left:2px solid #c2d7cc}
.note{color:#885121;margin-top:5px}
footer{padding:20px 0}
@media screen and (max-width:720px){
  h1{font-size:22px;text-wrap:balance}
  .totals{grid-template-columns:1fr 1fr}.skill{grid-template-columns:1fr}
  .skill b{display:inline;margin-right:10px}.pair{grid-template-columns:1fr auto}
  .pair small{grid-row:2}.pair span{grid-column:2;grid-row:1/3}
}
@media print{
  :global(body:has(.report) .mast),:global(body:has(.report) nav),.controls,article button{display:none!important}
  :global(body:has(.report)),:global(body:has(.report) main){width:100%;background:white}
  .report{margin:0;font-size:9pt;print-color-adjust:exact}
  article{padding:0;border:0}
  .caption{margin-bottom:9pt}h1{font-size:17pt}h2{font-size:12pt;margin:13pt 0 5pt;padding-bottom:3pt}
  small,h2 span,.caption span,.head>span,p,footer,table{font-size:8pt;line-height:1.5}
  .totals{margin-top:8pt;padding:5pt 0}.totals b{font-size:13pt}
  .task,.issue,.skill,.advice{padding:5pt 0}.pair{padding:1pt 0}
  .scroll{overflow:visible}table{min-width:0;table-layout:fixed}th,td{padding:4pt}
  .skill,.round,.issue,tr,.totals,.task{break-inside:avoid}
  h1,h2,.head,.task>small{break-after:avoid}
}
</style>
