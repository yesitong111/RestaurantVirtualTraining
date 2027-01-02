<script setup>
import PracticeReview from './PracticeReview.vue'
import {computed, onMounted, ref} from 'vue'
import {ElDialog, ElMessage, ElMessageBox} from 'element-plus'
import {Plus, Refresh} from '@element-plus/icons-vue'

const props=defineProps(['api','page','positions','archiveId'])
const emit=defineEmits(['archive'])
const archive=props.page==='学习档案'
const catalog=props.page==='课程与题库'
const courses=ref([]), courseIndex=ref(0)
const editing=ref(null)
const editError=ref('')
function editCourse(){
  const {module,revision,pass,questions}=course.value
  editing.value={module,revision,pass,questions:JSON.parse(JSON.stringify(questions))}
  editError.value=''
}
async function publishCourse(){
  if(busy.value)return
  busy.value=true
  editError.value=''
  try{
    const {module,revision,pass,questions}=editing.value
    const published=await props.api('training/courses/'+module,'PUT',{revision,pass,questions})
    courses.value[courseIndex.value]=published
    editing.value=null
    ElMessage.success('新版已发布，新开试卷将使用新版。')
  }catch(e){
    editError.value=e.message
  }finally{busy.value=false}
}
const course=computed(()=>courses.value[courseIndex.value])
const chosen=computed(()=>courses.value.find(c=>c.module===draft.value.module))
const states={pending:'待学习',started:'已开始',failed:'待复训',interrupted:'已中断',passed:'已通过',withdrawn:'已撤回'}
const busy=ref(false), error=ref(''), search=ref(''), status=ref(''), module=ref('')
const staff=ref([]), selected=ref(props.archiveId||0), tasks=ref([]), modules=ref({}), records=ref([])
const dialog=ref(false), draft=ref({}), job=ref(''), detail=ref(null)
const active=computed(()=>staff.value.filter(e=>e.enabled && (!job.value||e.position===job.value)))
const employee=computed(()=>staff.value.find(e=>e.id===selected.value))
const current=computed(()=>tasks.value.filter(t=>t.state!=='withdrawn'))
const passed=computed(()=>current.value.filter(t=>t.state==='passed').length)
const elapsed=computed(()=>records.value.reduce((sum,r)=>sum+r.seconds,0))
const list=computed(()=>(archive?records.value:tasks.value).filter(t=>
  (!module.value||t.module===module.value) &&
  (!status.value||t.state===status.value) &&
  [t.title,t.name,t.number,modules.value[t.module]].some(x=>x?.toLowerCase().includes(search.value.trim().toLowerCase()))
))
function duration(n){return Math.floor(n/60)+' 分 '+n%60+' 秒'}
function date(days=0){
  const d=new Date()
  d.setDate(d.getDate()+days)
  return [d.getFullYear(),String(d.getMonth()+1).padStart(2,'0'),String(d.getDate()).padStart(2,'0')].join('-')
}
async function execute(fn){
  if(busy.value)return
  busy.value=true
  error.value=''
  try { await fn() }
  catch(e) {error.value=e instanceof TypeError||e.name==='TimeoutError'?'无法连接培训服务，请稍后刷新。':e.message}
  finally {busy.value=false}
}
async function loadProfile(){
  tasks.value=[]
  records.value=[]
  if(!selected.value)return
  const data=await props.api('training/employees/'+selected.value)
  tasks.value=data.assignments
  records.value=data.records
}
async function refresh(){
  const [people,data]=await Promise.all([props.api('employees'),props.api('training/assignments')])
  staff.value=people
  modules.value=data.modules
  courses.value=data.courses
  if(archive){
    if(!employee.value)selected.value=people[0]?.id||0
    await loadProfile()
  }else tasks.value=data.items
}
function create(){
  job.value=''
  error.value=''
  draft.value={title:'',module:'',instructions:'',due:date(7),employees:[]}
  if(catalog){
    draft.value.module=course.value.module
    draft.value.title=course.value.name+' · 岗位理论考核'
  }
  dialog.value=true
}
const coachNote=ref(''), coachDue=ref('')
const canCoach=computed(()=>employee.value?.enabled && detail.value?.state==='failed' && !detail.value.feedback &&
  current.value.some(t=>t.id===detail.value.assignmentId && t.latestAttempt===detail.value.id && t.state==='failed'))
function inspect(row){
  coachNote.value=''
  coachDue.value=date(7)
  error.value=''
  detail.value=row
}
function addStep(step){
  const next=[coachNote.value.trim(),step].filter(Boolean).join('。')
  if(next.length>160){ElMessage.warning('请先精简复训指导，最多 160 字');return}
  coachNote.value=next
}
function coach(){
  const row=detail.value
  execute(async()=>{
    await props.api('training/assignments/'+row.assignmentId+'/coach','POST',{
      attemptId:row.id, note:coachNote.value.trim(), due:coachDue.value
    })
    detail.value=null
    ElMessage.success('复训意见已发送，原任务截止日期已更新')
    await loadProfile()
  })
}
function issue(){
  execute(async()=>{
    const res=await props.api('training/assignments','POST',draft.value)
    dialog.value=false
    search.value=status.value=module.value=''
    ElMessage.success('已下发给 '+res.count+' 名员工')
    await refresh()
  })
}
async function withdraw(t){
  try {await ElMessageBox.confirm('撤回 '+t.name+' 的「'+t.title+'」？已保存的记录会保留，未同步的结果将无法提交。','撤回任务',{confirmButtonText:'撤回',cancelButtonText:'取消'})}
  catch{return}
  execute(async()=>{await props.api('training/assignments/'+t.id+'/withdraw','POST');await refresh()})
}
onMounted(()=>execute(refresh))
</script>

<template>
  <div class="heading">
    <div><h1>{{page}}</h1>
      <p v-if="catalog">{{courses.length}} 门岗位课 · 操作示范与情境单选题 · 交卷后自动判分</p>
      <p v-else-if="!archive">按人统计 · {{current.length}} 份有效任务，{{passed}} 份已通过，{{current.filter(t=>t.overdue).length}} 份已逾期</p>
      <p v-else>{{employee ? positions[employee.position]+' · '+(employee.enabled?'在用账号':'已停用') : '请先添加员工'}}</p>
    </div>
    <select v-if="archive" v-model="selected" aria-label="选择员工" :disabled="busy" @change="execute(loadProfile)">
      <option v-for="e in staff" :key="e.id" :value="e.id">{{e.number}} · {{e.name}}</option>
    </select>
    <button v-else class="primary" :disabled="busy||(catalog&&!course)" @click="create"><el-icon><Plus/></el-icon>{{catalog?'下发本课':'下发任务'}}</button>
  </div>
  <template v-if="catalog">
    <p class="error" v-if="error&&!dialog" role="alert">{{error}}</p>
    <div class="syllabus" v-if="course">
      <section class="index">
        <button v-for="(c,i) in courses" :key="c.module" :aria-pressed="courseIndex===i" @click="courseIndex=i">
          <span>0{{i+1}}</span>{{c.name}}
        </button>
      </section>
      <section class="lesson">
        <small>操作示范 {{course.steps.length}} 步　 /　单选 {{course.questions.length}} 题　 /　通过线 {{course.pass}} 分</small>
        <h2>{{course.name}}</h2><p>{{course.goal}}</p>
        <ol><li v-for="s in course.steps" :key="s.title"><b>{{s.title}}</b> · {{s.action}}<small class="on">{{s.path?.join(' → ')}}</small><small>{{s.effect}}</small></li></ol>
        <div class="actions">
          <small>第 {{course.revision}} 版</small>
          <button :disabled="busy" @click="editCourse">编辑题库</button>
        </div>
        <h3>考题与解析</h3>
        <details v-for="(q,i) in course.questions" :key="q.prompt">
          <summary>{{i+1}}. {{q.prompt}}</summary>
          <p v-for="(option,k) in q.options" :key="option" :class="{on:q.correct===k}">{{q.correct===k?'正确答案 · ':'备选 · '}}{{option}}</p>
          <p>{{q.why}}</p>
        </details>
      </section>
    </div>
  </template>
  <template v-else>
  <div class="stats" v-if="archive">
    <section>任务通过<b>{{passed}} / {{current.length}}</b></section>
    <section>学习次数<b>{{records.length}}</b></section>
    <section>累计用时<b>{{duration(elapsed)}}</b></section>
    <section>累计错误<b>{{records.reduce((s,r)=>s+r.errors,0)}} 次</b></section>
  </div>
  <section>
    <div class="tools">
      <input v-model="search" aria-label="查找记录" :placeholder="archive?'搜索标题或模块':'搜索工号、姓名或任务'">
      <select v-model="module" aria-label="筛选模块"><option value="">全部模块</option><option v-for="(v,k) in modules" :key="k" :value="k">{{v}}</option></select>
      <select v-model="status" aria-label="筛选进度"><option value="">全部进度</option>
        <template v-for="(v,k) in states" :key="k"><option v-if="!archive || !['pending','withdrawn'].includes(k)" :value="k">{{v}}</option></template>
      </select>
      <button :disabled="busy" @click="execute(refresh)"><el-icon><Refresh/></el-icon>刷新</button>
    </div>
    <p class="error" role="alert" v-if="error&&!dialog">{{error}}</p>
    <div class="scroll">
      <table v-if="!archive"><thead><tr><th>任务 / 模块</th><th>员工</th><th>截止日期</th><th>尝试次数</th><th>进度</th><th>操作</th></tr></thead>
        <tbody><tr v-for="t in list" :key="t.id">
          <td><b>{{t.title}}</b><small>{{modules[t.module]}} · #{{t.id}}</small><small v-if="t.instructions">{{t.instructions}}</small><small v-if="t.feedback">复训指导 · {{t.feedback}}</small></td>
          <td>{{t.name}}<small>{{t.number}}</small></td>
          <td>{{t.due}}<small v-if="t.overdue" class="off">已逾期</small></td><td>{{t.attempts}}</td>
          <td><span :class="['badge',t.state]">{{states[t.state]}}</span></td>
          <td><button @click="emit('archive',t.userId)">{{t.state==='failed'?'复训跟进':'查看档案'}}</button><button v-if="!['passed','withdrawn'].includes(t.state)" :disabled="busy" @click="withdraw(t)">撤回</button></td>
        </tr></tbody>
      </table>
      <table v-else><thead><tr><th>学习内容</th><th>开始时间</th><th>用时</th><th>错误</th><th>分数</th><th>结果</th><th>记录</th></tr></thead>
        <tbody><tr v-for="r in list" :key="r.id">
          <td><b>{{modules[r.module]}}</b><small>{{r.title}} {{r.assignmentId?'#'+r.assignmentId:''}}</small></td>
          <td>{{r.started}}</td><td>{{r.finished||r.seconds?duration(r.seconds):'—'}}</td><td>{{r.finished?r.errors:'—'}}</td><td>{{r.score>=0?r.score:'—'}}</td>
          <td><span :class="['badge',r.state]">{{states[r.state]}}</span></td>
          <td><button @click="inspect(r)">明细</button><small v-if="r.feedback">已指导</small><small v-else-if="r.state==='failed'&&current.some(t=>t.latestAttempt===r.id&&t.state==='failed')">可安排复训</small></td>
        </tr></tbody>
      </table>
    </div>
    <p v-if="!list.length" class="empty">{{busy?'正在读取…':archive?'没有符合条件的学习记录':'没有符合条件的任务'}}</p>
  </section>
  <p v-if="archive">学习次数包含自主学习、中断和复训。用时与错误按已回传结果累计，未计分的模块显示“—”。</p>
  </template>
  <el-dialog v-if="editing" :model-value="true" title="编辑课程题库" width="min(720px,94vw)"
    :show-close="!busy" :close-on-click-modal="false" :close-on-press-escape="!busy" @close="editing=null">
    <form class="questionEditor" @submit.prevent="publishCourse">
      <label>通过线
        <select v-model="editing.pass">
          <option v-for="score in [20,40,60,80,100]" :key="score" :value="score">{{score}} 分</option>
        </select>
      </label>
      <p>每题选一个正确答案。发布后仅新开试卷使用新版，已开卷和已交卷记录保留原版。</p>
      <fieldset v-for="(q,i) in editing.questions" :key="i">
        <legend>第 {{i+1}} 题</legend>
        <label>题目<input v-model.trim="q.prompt" required maxlength="60"></label>
        <label v-for="(_,k) in q.options" :key="k" class="answer">
          <input type="radio" v-model="q.correct" :value="k" :name="'answer'+i">
          {{'ABC'[k]}}<input v-model.trim="q.options[k]" :aria-label="'选项'+(k+1)" required maxlength="32">
        </label>
        <label>解析<input v-model.trim="q.why" required maxlength="90"></label>
      </fieldset>
      <p v-if="editError" class="error" role="alert">{{editError}}</p>
      <div class="actions">
        <button type="button" :disabled="busy" @click="editing=null">取消</button>
        <button class="primary" :disabled="busy">发布新版</button>
      </div>
    </form>
  </el-dialog>
  <el-dialog v-model="dialog" title="下发培训任务" width="min(560px,94vw)" :show-close="!busy" :close-on-click-modal="false" :close-on-press-escape="!busy">
    <form @submit.prevent="issue">
      <div class="fields">
        <label>训练模块<select v-model="draft.module" required><option value="" disabled>请选择模块</option><option v-for="(v,k) in modules" :key="k" :value="k">{{v}}</option></select></label>
        <label>截止日期<input type="date" :min="date()" max="9999-12-31" required v-model="draft.due"></label>
      </div>
      <p v-if="chosen">{{chosen.goal}} 示范 {{chosen.steps.length}} 步，单选 {{chosen.questions.length}} 题，{{chosen.pass}} 分通过。</p>
      <p v-else-if="['DeliveryCheck','DeliveryIncident'].includes(draft.module)">出餐后限时 {{draft.module==='DeliveryIncident'?180:120}} 秒，按时送达且达到 80 分通过。步骤 50 分，规范 35 分，时效 15 分。</p>
      <label>任务标题<input required maxlength="60" v-model.trim="draft.title" placeholder="例如 新员工首周接单练习"></label>
      <label>训练要求（选填）<input maxlength="200" v-model.trim="draft.instructions" placeholder="例如 核对桌号后再模拟收款"></label>
      <div class="recipients">
        <select v-model="job" aria-label="按岗位选人" @change="draft.employees=[]"><option value="">全部岗位</option><option v-for="(v,k) in positions" :key="k" :value="k">{{v}}</option></select>
        <button type="button" @click="draft.employees=active.map(e=>e.id)">全选</button>
        <button type="button" @click="draft.employees=[]">清空</button>
        <span>已选 {{draft.employees?.length}} 人</span>
      </div>
      <div class="people">
        <label v-for="e in active" :key="e.id"><input type="checkbox" :value="e.id" v-model="draft.employees"> {{e.name}} · {{e.number}} · {{positions[e.position]}}</label>
        <p v-if="!active.length">该范围没有已启用的员工</p>
      </div>
      <p class="error" v-if="error" role="alert">{{error}}</p>
      <div class="actions"><button type="button" :disabled="busy" @click="dialog=false;error=''">取消</button><button class="primary" :disabled="busy||!draft.employees?.length">确认下发</button></div>
    </form>
  </el-dialog>
  <el-dialog :model-value="!!detail" :show-close="!busy" :close-on-click-modal="false" :close-on-press-escape="!busy" @close="detail=null" title="学习记录明细" width="min(560px,94vw)">
    <template v-if="detail"><b>{{modules[detail.module]}} · {{states[detail.state]}}</b>
      <p>{{detail.title}} · {{detail.started}} 至 {{detail.finished||'未收到结算'}}</p>
      <h3>操作与结果</h3><pre>{{detail.summary||'暂无结算摘要'}}</pre>
      <PracticeReview v-if="detail.traced" :key="detail.id" :api="api" :row="detail" :records="records" admin :coach="canCoach" @guide="addStep"/>
      <template v-else>
      <h3>{{detail.module.startsWith('Theory')?'错题与解析':'错误步骤与提示'}}</h3><pre>{{detail.details||(detail.errors?'模块仅提供了错误次数':'暂无错误明细')}}</pre>
        <p v-if="!detail.module.startsWith('Theory') && detail.module!=='IngredientKnowledge'">本轮暂无逐步操作记录。</p>
      </template>
      <div class="coach" v-if="detail.feedback">
        <b>复训指导</b><p>{{detail.feedback}}</p><small>{{detail.reviewed}} 下发 · {{detail.reviewDue}} 截止</small>
      </div>
      <form class="coach" v-else-if="canCoach" @submit.prevent="coach">
        <b>安排复训 · {{employee.name}}</b>
        <p>沿用原任务，保留本次成绩。员工可在网页和 Unity 的任务详情查看指导。</p>
        <label>复训指导<input required maxlength="160" v-model="coachNote" placeholder="指出需要重做的步骤和注意事项"></label>
        <label>复训截止日期<input type="date" required :min="date()" v-model="coachDue"></label>
        <p v-if="error" class="error" role="alert">{{error}}</p>
        <div class="actions"><button class="primary" :disabled="busy||!coachNote.trim()">发送复训指导</button></div>
      </form>
    </template>
  </el-dialog>
</template>

<style>
.coach{margin-top:18px;padding:18px;background:#eff5f1;overflow-wrap:anywhere}
.coach label{display:grid;gap:6px;margin:12px 0}
.coach input{width:100%;min-width:0}
.syllabus{display:grid;grid-template-columns:235px 1fr;gap:20px;align-items:start}
.syllabus .index{padding:12px}
.syllabus button{justify-content:start;text-align:left;width:100%;padding:14px 12px;gap:14px}
.syllabus span{font-weight:400;opacity:.7}
.syllabus button[aria-pressed=true]{background:var(--green);color:white}
.lesson{padding:28px 32px}
.lesson h2{margin:12px 0 0}
.lesson ol{background:#edf5f0;border-radius:12px;padding:16px 18px 16px 42px}
.lesson li{padding:6px 0}
.lesson details{border-top:1px solid #e0e9e4;padding:14px 0}
.lesson summary{cursor:pointer}
.lesson .on{font-weight:600}
@media(max-width:730px){.syllabus{grid-template-columns:1fr}nav{flex-wrap:wrap}}
nav,.stats,.recipients{display:flex;gap:12px}
nav{border-bottom:1px solid #d3dfd8;margin-top:22px}
nav button{padding:12px 18px;color:#5d7268;font-size:16px;border-radius:0}
nav button[aria-current]{color:var(--green);border-bottom:3px solid var(--green)}
nav+.heading{margin-top:32px;flex-wrap:wrap;gap:16px}
.heading select{max-width:100%}
.stats{margin-bottom:18px;flex-wrap:wrap}
.stats section{flex:1;min-width:115px;padding:18px 23px;color:#637a70;font-size:14px}
.stats b{display:block;color:var(--green);margin-top:6px;font-size:22px}
.tools>input{margin-right:auto}
small{display:block;color:#62776e;font-size:13px;white-space:pre-line}
.badge{display:inline-block;padding:4px 10px;border-radius:6px;color:#496460;background:#eef3f2;white-space:nowrap}
.badge.passed{color:#10624b;background:#e2f3eb}
.badge.failed,.badge.interrupted{color:#994619;background:#fff0df}
.recipients{align-items:center;flex-wrap:wrap;margin:20px 0 10px}
.people{border:1px solid #dbe4df;padding:8px 16px;border-radius:8px;max-height:140px;overflow:auto}
.people label{margin:0;padding:6px 0;overflow-wrap:anywhere}
pre{white-space:pre-wrap;overflow-wrap:anywhere;font:inherit;line-height:1.7;background:#f2f6f3;padding:12px}
.questionEditor{max-height:68vh;overflow:auto;padding:0 10px 6px}
.questionEditor fieldset{border:1px solid #d3dfd8;border-radius:8px;padding:12px;margin:14px 0}
.questionEditor label{display:flex;align-items:center;gap:10px;margin:8px 0}
.questionEditor input:not([type=radio]){flex:1;min-width:0}
.questionEditor input[type=radio]{width:18px;accent-color:var(--green)}
.questionEditor legend{font-weight:600;color:var(--green)}
</style>
