<script setup>
import {computed,onMounted,ref,watch} from 'vue'
import {ElDialog,ElIcon} from 'element-plus'
import {Refresh,DataLine,DocumentChecked,User,Clock,InfoFilled} from '@element-plus/icons-vue'
import ScoreTrend from './ScoreTrend.vue'
import TrainingReport from './TrainingReport.vue'
import RetryStats from './RetryStats.vue'
import SkillCoverage from './SkillCoverage.vue'
import {ratio,needs} from './report.js'

const props=defineProps(['api','positions'])
const emit=defineEmits(['archive'])
const period=ref('30'),position=ref(''),employee=ref(0),disabled=ref(false)
const error=ref(''),busy=ref(false),report=ref(null),staff=ref([])
const kind=ref(''),query=ref(''),role=ref(''),rules=ref(false),profile=ref(null),problem=ref(null)
const rangeStart=ref(day(29)),rangeEnd=ref(day(0))
const summary=computed(()=>report.value?.summary)
const preview=ref(false)
const group=ref(null)
const follow=computed(()=>report.value.progress.items.filter(t=>t.retry&&!t.passed))
const owners=computed(()=>new Map(report.value.profiles.map(p=>[p.id,p])))
function showReport(value){
  preview.value=value
  window.scrollTo(0,0)
}
const selectable=computed(()=>staff.value.filter(p=>(disabled.value||p.enabled)&&(!position.value||p.position===position.value)))
const participants=computed(()=>report.value.profiles.filter(p=>
  (!role.value || (role.value==='overdue'?p.overdue>0:role.value==='missing'?p.composite==null:p.completed<p.assigned)) &&
  (p.name+' '+p.number).toLowerCase().includes(query.value.trim().toLowerCase())
))
const errors=computed(()=>report.value.errors.filter(e=>!kind.value||e.kind===kind.value))
const affected=computed(()=>report.value.profiles.filter(p=>problem.value?.employees.includes(p.id)))
const who=computed(()=>staff.value.find(p=>p.id===employee.value))
const duration=s=>s>=3600?Math.floor(s/3600)+' 小时 '+Math.floor(s%3600/60)+' 分':Math.floor(s/60)+' 分 '+s%60+' 秒'
const score=v=>v??'—'
const gap=p=>p.theory==null&&p.practice==null?'两项待补测':p.theory==null?'缺理论成绩':p.practice==null?'缺实操成绩':p.theory===p.practice?'两项持平':p.theory<p.practice?'理论较弱':'实操较弱'
const cards=computed(()=>{
  const s=summary.value
  return [
    {icon:DocumentChecked,title:'任务完成率',value:ratio(s.completed,s.assigned),hint:'已通过 '+s.completed+' / '+s.assigned+' 份',note:s.overdue?s.overdue+' 份逾期':''},
    {icon:User,title:'参与学习',value:s.participants+' 人',hint:'范围内共 '+s.staff+' 人 · 已结算 '+s.rounds+' 次'},
    {icon:Clock,title:'结算通过率',value:ratio(s.passed,s.rounds),hint:'通过 '+s.passed+' 次 · 未通过 '+(s.rounds-s.passed)+' 次'},
    {icon:DataLine,title:employee.value?'个人综合分':'综合均分',value:s.composite??'—',hint:s.assessed+' 人双项齐全 · '+(s.staff-s.assessed)+' 人待补测'}
  ]
})
function day(offset){
  const date=new Date()
  date.setDate(date.getDate()-offset)
  return [date.getFullYear(),String(date.getMonth()+1).padStart(2,'0'),String(date.getDate()).padStart(2,'0')].join('-')
}
let request=0
async function refresh(){
  const key=++request
  error.value=''
  report.value=null
  busy.value=true
  problem.value=profile.value=group.value=null
  try{
    const params=new URLSearchParams()
    if(period.value==='custom'){
      if(!rangeStart.value||!rangeEnd.value||rangeStart.value>rangeEnd.value)throw new Error('请填写完整日期，结束日期不能早于开始日期。')
      params.set('from',rangeStart.value)
      params.set('to',rangeEnd.value)
    }else if(period.value!=='all'){
      params.set('from',day(Number(period.value)-1))
      params.set('to',day(0))
    }
    if(position.value)params.set('position',position.value)
    if(disabled.value)params.set('includeDisabled','true')
    if(employee.value)params.set('employee',employee.value)
    const [data,people]=await Promise.all([props.api('training/analytics?'+params),props.api('employees')])
    if(key!==request)return
    staff.value=people
    if(employee.value&&!selectable.value.some(p=>p.id===employee.value)){
      preview.value=false
      employee.value=0
      return
    }
    report.value=data
  }catch(e){
    if(key===request){
      preview.value=false
      error.value=e instanceof TypeError||e.name==='TimeoutError'?'无法连接培训服务，请检查后台后刷新。':e.message
    }
  }finally{if(key===request)busy.value=false}
}
function focus(id){
  employee.value=id
  query.value=role.value=kind.value=''
  profile.value=problem.value=group.value=null
  window.scrollTo({top:0,behavior:'smooth'})
}
function reset(){
  period.value='30'
  disabled.value=false
  position.value=''
  focus(0)
}
watch([position,disabled],()=>{employee.value=0})
watch([period,rangeStart,rangeEnd,position,disabled,employee],()=>{
  query.value=role.value=kind.value=''
  refresh()
})
onMounted(refresh)
</script>

<template>
<TrainingReport v-if="preview && report" :data="report" :positions="positions" :personal="!!employee"
  :scope="(positions[position]||'全部岗位')+(disabled?' · 包含停用员工':' · 启用员工')"
  @back="showReport(false)" @archive="emit('archive',$event)"/>
<div v-else class="dashboard">
  <div class="topline">
    <div><h1>培训看板</h1><p>{{who ? who.number+' · '+who.name : (positions[position]||'全部岗位')}}<span v-if="report">　更新于 {{report.generated}}</span></p></div>
    <div class="buttons"><button @click="rules=true"><el-icon><InfoFilled/></el-icon>统计口径</button>
      <button :disabled="busy" @click="refresh"><el-icon><Refresh/></el-icon>刷新</button>
      <button class="primary" :disabled="!report" @click="showReport(true)"><el-icon><DocumentChecked/></el-icon>{{employee?'个人报告':'培训报告'}}与导出</button></div>
  </div>
  <div class="filters">
    <select aria-label="统计周期" v-model="period"><option value="7">近 7 天</option><option value="30">近 30 天</option><option value="90">近 90 天</option><option value="all">全部时间</option><option value="custom">自选日期</option></select>
    <template v-if="period==='custom'">
      <input aria-label="开始日期" type="date" v-model="rangeStart">至<input type="date" aria-label="结束日期" v-model="rangeEnd">
    </template>
    <select aria-label="岗位范围" v-model="position"><option value="">全部岗位</option><option v-for="(v,k) in positions" :value="k" :key="k">{{v}}</option></select>
    <select aria-label="员工范围" v-model="employee"><option :value="0">全部员工</option><option v-for="e in selectable" :key="e.id" :value="e.id">{{e.name}} · {{e.number}}{{e.enabled?'':'（停用）'}}</option></select>
    <label><input type="checkbox" v-model="disabled"> 包含停用员工</label>
    <button v-if="employee" @click="focus(0)">返回岗位概览</button>
    <button @click="reset">重置</button>
  </div>
  <p v-if="error" role="alert" class="error">{{error}}</p>
  <p v-else-if="busy" role="status" class="empty">正在汇总培训数据…</p>
  <template v-if="report">
    <div class="cards">
      <section v-for="c in cards" :key="c.title">
        <div class="stat-title">{{c.title}}<el-icon><component :is="c.icon"/></el-icon></div>
        <strong>{{c.value}}</strong><small>{{c.hint}} <span class="off" v-if="c.note"> · {{c.note}}</span></small>
      </section>
    </div>
    <div class="columns">
      <section class="panel">
        <div class="between"><h2>{{employee?'个人成绩趋势':'成绩趋势'}}</h2>
          <div class="legend"><span>理论</span><span>实操</span></div></div>
        <small>{{employee?'按计分轮次排列':'按有成绩的日期显示当日均分'}} · 共 {{summary.scored}} 次计分</small>
        <ScoreTrend v-if="summary.scored" :points="employee?report.timeline:report.daily" :individual="!!employee"/>
        <p v-else class="placeholder">暂无计分记录<br>完成理论考核或计分实操后显示趋势</p>
      </section>
      <section class="panel">
        <h2>{{employee?'个人':'岗位'}}任务完成率</h2><small>按下发日期筛选 · 已通过 / 有效任务</small>
        <div class="jobs">
          <div v-for="(v,k) in positions" :key="k" v-show="who ? who.position===k : !position||position===k">
            <template v-for="g in [report.byRole.find(p=>p.position===k)]" :key="k">
              <div class="between"><b>{{v}}</b><span>{{g?.completed??0}} / {{g?.assigned??0}}　<strong>{{ratio(g?.completed,g?.assigned)}}</strong></span></div>
              <div class="meter"><i :style="{width:g?.assigned?ratio(g.completed,g.assigned):'0'}"></i></div>
            </template>
          </div>
        </div>
        <small>累计结算用时 {{duration(summary.seconds)}}</small>
      </section>
    </div>
    <section class="panel">
      <div class="between"><h2>复训成效</h2><button @click="showReport(true)">查看逐轮记录 ›</button></div>
      <RetryStats :progress="report.progress"/>
      <small>按下发任务统计，包含跨期复训和自行重试。分差对比首考与首次达标成绩，未通过时取最近一次。</small>
      <div class="follow" v-if="follow.length">
        <button v-for="t in follow" :key="t.id" @click="emit('archive',t.owner)">
          <span>{{owners.get(t.owner).name}}　{{t.title}}</span>
          <span :class="{off:t.late}">{{t.due}} {{t.late?'逾期':'截止'}}　{{t.coached?'查看复训':'跟进指导'}} ›</span>
        </button>
      </div>
    </section>
    <section class="panel">
      <div class="between"><h2>高频错误</h2>
        <div class="tabs"><button v-for="(label,k) in {'':'全部',theory:'理论错题',practice:'实操失误'}" :key="k" :aria-pressed="kind===k" @click="kind=k">{{label}}</button></div>
      </div>
      <small>已归类 {{summary.classified}} / {{summary.errors}} 次错误 · 仅有次数的记录不推断原因</small>
      <div v-if="errors.length" class="ranking">
        <button v-for="(e,i) in errors" :key="e.name+e.text" @click="problem=e">
          <span class="rank">{{String(i+1).padStart(2,'0')}}</span>
          <span class="problem-name">{{e.text}}<small>{{e.name}} · {{e.employees.length}} 人</small></span>
          <span class="meter"><i :style="{width:ratio(e.count,errors[0].count)}"></i></span>
          <span>{{e.count}} 次 ›</span>
        </button>
      </div>
      <p v-else class="placeholder compact">没有可归类的错误明细</p>
    </section>
    <section class="panel">
      <div class="between"><h2>岗位能力分布</h2><small>按员工当前岗位统计 · 选择需跟进的专项查看名单</small></div>
      <SkillCoverage :profiles="report.profiles" interactive @select="group=$event"/>
    </section>
    <section class="roster">
      <div class="between panel-title"><h2>员工综合评价</h2>
        <div class="buttons"><input type="search" v-model="query" aria-label="查找员工" placeholder="姓名或工号">
          <select aria-label="筛选跟进项" v-model="role"><option value="">全部状态</option><option value="pending">任务未完成</option><option value="overdue">有逾期任务</option><option value="missing">成绩待补测</option></select></div></div>
      <div class="scroll"><table>
        <thead><tr><th>员工 / 岗位</th><th>已通过任务</th><th>理论</th><th>实操</th><th>综合分</th><th>岗位能力</th><th>查看</th></tr></thead>
        <tbody><tr v-for="p in participants" :key="p.id">
          <td><b>{{p.name}}</b>{{p.enabled?'':'（停用）'}}<small>{{p.number}} · {{positions[p.position]}}</small></td>
          <td>{{p.completed}} / {{p.assigned}}<small class="off" v-if="p.overdue">逾期 {{p.overdue}} 份</small></td>
          <td>{{score(p.theory)}}</td><td>{{score(p.practice)}}</td>
          <td><strong v-if="p.composite!=null">{{p.composite}}</strong><small v-else>待补测</small></td>
          <td>{{p.met}} / {{p.skills.length}} 项通过<small>{{needs(p)[0]?.name||gap(p)}}</small><small v-if="p.upcoming">待完成 · {{p.upcoming}}</small></td>
          <td><div class="links"><button @click="profile=p">明细</button><button @click="focus(p.id)">趋势</button><button @click="focus(p.id);showReport(true)">报告</button><button @click="emit('archive',p.id)">档案</button></div></td>
        </tr></tbody>
      </table></div>
      <p v-if="!participants.length" class="placeholder compact">此范围内没有符合条件的员工</p>
    </section>
    <el-dialog :model-value="!!group" :title="group?.name+' · 跟进名单'" width="min(560px,94vw)" @close="group=null">
      <template v-if="group">
        <div v-for="p in [...group.review,...group.missing]" :key="p.id" class="between line">
          <div>{{p.name}} · {{p.number}}<small>{{positions[p.position]}} · {{group.review.includes(p)?'需复习':'待补测'}}</small>
            <small>{{p.skills.find(s=>s.name===group.name).items.filter(i=>i.passed!==true).map(i=>i.name).join('、')}}</small></div>
          <button @click="focus(p.id);showReport(true)">个人报告 ›</button>
        </div>
      </template>
    </el-dialog>
    <el-dialog :model-value="!!profile" title="综合评价明细" width="min(540px,94vw)" @close="profile=null">
      <template v-if="profile"><b>{{profile.name}} · {{profile.number}}</b>
        <div class="between line" v-for="s in profile.skills" :key="s.name"><span>{{s.name}}<small>{{s.items.filter(i=>i.passed!==true).map(i=>i.name).join('、')}}</small></span><b>{{s.status}}</b></div>
        <p>{{gap(profile)}}。同一模块只取最近一次有分数的结算。</p>
        <p v-if="profile.upcoming">最早到期的未通过任务　{{profile.upcoming}} · {{profile.due}}</p>
        <div class="between line" v-for="s in profile.scores" :key="s.name"><span>{{s.name}}<small>{{s.date}}</small></span><b>{{s.score}} 分 · {{s.passed?'通过':'未通过'}}</b></div>
        <p v-if="profile.composite!=null">理论与实操各占 50%，综合分 {{profile.composite}} 分。</p>
        <div class="actions"><button @click="focus(profile.id)">成绩趋势</button><button class="primary" @click="emit('archive',profile.id)">查看学习档案</button></div></template>
    </el-dialog>
    <el-dialog :model-value="!!problem" title="错误涉及员工" width="min(510px,94vw)" @close="problem=null">
      <template v-if="problem"><b>{{problem.text}}</b><p>{{problem.name}} · {{problem.count}} 次</p>
        <div class="between line" v-for="p in affected" :key="p.id">{{p.name}} · {{p.number}}<button @click="emit('archive',p.id)">查看学习档案</button></div>
      </template>
    </el-dialog>
  </template>
  <el-dialog v-model="rules" title="统计口径" width="min(540px,94vw)">
    <p>按当前岗位统计，默认仅含启用员工。日期包含首尾两天。</p>
    <p>任务按下发日期筛选，显示截至当前的完成状态。撤回的任务不计入分母，至少通过一次才算完成。超过截止日仍未通过记为逾期。</p>
    <p>学习按结算日期筛选，包含指定任务和自主学习的所有已通过或未通过记录。中断和未交卷不计。趋势只显示有分数的记录。</p>
    <p>每人每个模块取最近一次计分，分别求理论和实操均分，各占 50%。认知浏览及未计分记录不计分。任一项缺失时标记待补测。综合均分只计算双项齐全的员工。</p>
    <p>综合分仅作培训参考，不改变原模块的通过条件。点“档案”查看该员工全部历史。</p>
    <p>岗位能力按专项最近一次结算判断，全部通过才算该项通过。复训按首次未通过的任务统计，指导后通过率以接受过指导的任务为分母，未再次结算也保留。仅有两轮可比较分数的任务进入分差计算。</p>
    <p>导出范围以顶部日期、岗位和员工为准。下方姓名搜索与错误类别只用于查找。</p>
  </el-dialog>
</div>
</template>

<style scoped>
.dashboard{padding:30px 0 56px;font-variant-numeric:tabular-nums}
.topline,.between,.stat-title,.filters,.buttons,.legend,.tabs,.links{display:flex;align-items:center}
.topline,.between,.stat-title{justify-content:space-between;gap:10px;flex-wrap:wrap}
.filters,.buttons{gap:10px;flex-wrap:wrap}
.topline p{font-size:13px}
.filters{margin:22px 0 18px}
.filters label{margin:0;font-weight:400;display:flex;align-items:center;gap:5px}
.filters select{max-width:265px}
.filters button:first-of-type{margin-left:auto}
label input{accent-color:var(--green)}
.buttons button{gap:6px}
.dashboard h2{font-size:18px;letter-spacing:.02em;margin:0}
.cards,.columns{display:grid;gap:16px;margin-bottom:16px}
.cards{grid-template-columns:repeat(4,minmax(0,1fr))}
.cards section,.panel{padding:20px 23px}
.stat-title{color:#597268;font-size:14px}
.stat-title i{font-size:19px;color:#50816e}
.cards strong{display:block;font-size:31px;line-height:1.4;margin:4px 0}
.cards section:first-child{background:#134d41;color:white}
.cards section:first-child :is(small,.stat-title,i){color:#d0e8dd}
.cards section:first-child .off{color:#ffce9b}
.columns{grid-template-columns:minmax(0,1.65fr) minmax(0,1fr)}
.panel{min-width:0;margin-bottom:16px}
.columns .panel{margin:0}
small{color:#60766d;display:block;font-size:13px;margin-top:4px;font-weight:400}
.legend{gap:16px;font-size:13px}
.legend span:before{content:'';display:inline-block;margin-right:6px;width:9px;height:9px;background:#176952;border-radius:50%}
.legend span+span:before{border-radius:1px;transform:rotate(45deg);background:#bf662f}
.jobs{display:grid;gap:22px;margin:25px 0}
.jobs b{font-size:14px;font-weight:500}
.jobs span{font-size:14px;color:#5c756a}
.jobs strong{display:inline-block;text-align:right;width:60px;color:#175747}
.meter{height:8px;background:#edf2ef;border-radius:6px;overflow:hidden;margin-top:9px}
.meter i{display:block;height:100%;background:#26735f;border-radius:6px}
.tabs{padding:4px;border-radius:9px;background:#f1f5f2}
.tabs button{padding:5px 12px;font-weight:500}
.tabs button[aria-pressed=true]{background:white;box-shadow:0 1px 5px #143f3620}
.ranking{margin-top:12px;max-height:355px;overflow:auto}
.ranking button{width:100%;display:grid;grid-template-columns:34px 1fr 26% 72px;gap:12px;align-items:center;padding:12px 4px;border-top:1px solid #edf1ee;border-radius:0;font-weight:500;text-align:right}
.rank{color:#9d5829;text-align:center}
.problem-name{text-align:left;overflow-wrap:anywhere}
.ranking .meter{margin:0}
.ranking .meter i{background:#cd8851}
.placeholder{text-align:center;padding:80px 10px;line-height:2}
.compact{padding:28px 10px}
.panel-title{padding:18px 23px}
.roster td,.roster th{padding:14px}
.links button{white-space:nowrap}
.follow{margin-top:12px;max-height:220px;overflow:auto}
.follow button{width:100%;justify-content:space-between;gap:6px;flex-wrap:wrap;padding:10px 0;text-align:left;border-top:1px solid #edf1ee;border-radius:0}
.follow span{overflow-wrap:anywhere}
.line{padding:10px 0;border-bottom:1px solid #e2e9e5}
@media(max-width:900px){.cards{grid-template-columns:repeat(2,1fr)}.columns{grid-template-columns:1fr}}
@media(max-width:570px){
  .cards,.columns{gap:9px}.panel,.cards section{padding:14px}
  .cards strong{font-size:24px}.filters select{max-width:92%}
  .ranking button{grid-template-columns:26px 1fr 52px;gap:7px}
  .ranking .meter{display:none}.topline .buttons{margin-top:8px}
  .buttons input{width:100%}
}
</style>
