<script setup>
import PracticeReview from './PracticeReview.vue'
import {computed,ref,onMounted,watch,onBeforeUnmount} from 'vue'
import {ElDialog,ElIcon} from 'element-plus'
import {Refresh,Reading,Monitor,DocumentChecked} from '@element-plus/icons-vue'
import Classroom from './Classroom.vue'
import hall from './hall.jpg'
import cook from './cook.jpg'
import bar from './bar.png'

const props=defineProps(['api','user','page','initial'])
const emit=defineEmits(['go','help'])
const states={pending:'待学习',started:'已开始',failed:'待复训',passed:'已通过',interrupted:'已中断',withdrawn:'已撤回'}
const tasks=ref([]),catalog=ref([]),modules=ref({}),records=ref([]),filter=ref(''),scope=ref('')
const error=ref(''),busy=ref(false),course=ref(null),detail=ref(null),delivery=ref(null),queued=ref(null)
const current=computed(()=>tasks.value.filter(t=>t.state!=='withdrawn'))
const due=computed(()=>current.value.filter(t=>t.state!=='passed').sort((a,b)=>a.due.localeCompare(b.due)))
const isRecord=computed(()=>props.page==='学习档案')
const rows=computed(()=>(isRecord.value?records.value:tasks.value).filter(t=>
  (!scope.value||t.state===scope.value)&&[t.title,title(t)].some(x=>x.includes(filter.value.trim()))))
const theory=t=>t.module.startsWith('Theory')
const title=t=>modules.value[t.module]||catalog.value.find(c=>c.module===t.module)?.name||t.module
const group=m=>['DeliveryCheck','DeliveryIncident','StationAssessment'].includes(m)?'岗位考核':
  ['CounterOrder','FrontService','CleanHall'].includes(m)?'前厅':
  ['ChickenStock','BrothPrep','NoodleServing','Dishwashing','CleanKitchen'].includes(m)?'后厨':'综合'
const notes={
  IngredientKnowledge:'认识食材、设备与工位',ChickenStock:'整鸡、香料与文火出汤',BrothPrep:'根据订单调配汤底与配菜',
  NoodleServing:'煮制、提篮与装碗',CounterOrder:'确认桌号、收款与双联出票',FrontService:'核对小票、送餐与收台',
  Dishwashing:'分渣、洗漂与餐具归位',CleanHall:'餐桌、吧台和通道清洁',CleanKitchen:'设备清洁与冲洗地面',
  CloseStore:'两区清洁与垃圾清运',FullWorkflow:'从开店备汤到餐具回收',StationAssessment:'完整流程，沿用订单评分规则',
  DeliveryCheck:'限时 120 秒，核单、配餐、送桌',DeliveryIncident:'限时 180 秒，识别错票并重新核单'}
const covers=import.meta.glob('../../../Assets/Resources/Studio/*.{jpg,png}',{eager:true,import:'default'})
const pictures=Object.fromEntries(Object.entries(covers).map(([key,img])=>[key.split('/').pop().split('.')[0],img]))
const demos={DeliveryCheck:'Serve',DeliveryIncident:'Serve',FrontService:'Serve',CounterOrder:'Order',Dishwashing:'Wash',ChickenStock:'Stock',NoodleServing:'Basket',CleanHall:'Wipe'}
const photo=m=>pictures[{DeliveryCheck:'Pass',FrontService:'Serve',DeliveryIncident:'Station',BrothPrep:'Cook',FullWorkflow:'Station',StationAssessment:'Station',CleanHall:'Hall',CleanKitchen:'Wash',CloseStore:'Hall'}[m]||demos[m]]||bar
const priority=['DeliveryCheck','CounterOrder','DeliveryIncident','ChickenStock','NoodleServing','Dishwashing']
const rank=m=>priority.includes(m)?priority.indexOf(m):priority.length
const working=computed(()=>Object.entries(modules.value).filter(([m,name])=>
  (!scope.value||group(m)===scope.value)&&[name,notes[m]].some(x=>x?.includes(filter.value.trim()))).sort(([a],[b])=>rank(a)-rank(b)))
const scores=computed(()=>records.value.filter(r=>r.score>=0))
const sent=computed(()=>delivery.value&&queued.value?.module===delivery.value.module&&queued.value.assignmentId===(delivery.value.id||0))
function start(){
  if(props.page==='三维实训'&&props.initial)delivery.value={module:props.initial}
}
const result=t=>[t.score>=0?t.score+' 分':'未计分',Math.floor(t.seconds/60)+' 分 '+t.seconds%60+' 秒',t.errors+' 次错误'].join(' · ')
function pick(t){
  if(t.state==='withdrawn')return
  if(theory(t))course.value={module:t.module,task:t.id,feedback:t.feedback}
  else delivery.value=t
  window.scrollTo(0,0)
}
function inspect(r){
  if(theory(r)&&r.state!=='interrupted')course.value={record:r.id,feedback:r.feedback}
  else detail.value=r
  window.scrollTo(0,0)
}
async function load(){
  if(busy.value)return
  busy.value=true
  error.value=''
  try{
    const [a,r]=await Promise.all([props.api('learning/assignments'),props.api('learning/records')])
    tasks.value=a.items
    catalog.value=a.courses
    modules.value=a.modules
    queued.value=a.launch
    records.value=r.items
  }catch(e){error.value=e.message}
  finally{busy.value=false}
}
async function send(t){
  busy.value=true
  error.value=''
  const target={module:t?.module||'',assignmentId:t?.id||0}
  try{
    await props.api('learning/launch','POST',target)
    queued.value=t?target:null
    if(!t)delivery.value=null
    window.scrollTo(0,0)
  }catch(e){error.value=e.message;delivery.value=null}
  finally{busy.value=false}
}
function reset(){
  filter.value=scope.value=''
  course.value=detail.value=delivery.value=null
  load()
}
function refreshOnReturn(){if(!document.hidden&&!course.value&&!detail.value&&!delivery.value)load()}
watch(()=>props.page,reset)
onMounted(()=>{start();load();document.addEventListener('visibilitychange',refreshOnReturn)})
onBeforeUnmount(()=>document.removeEventListener('visibilitychange',refreshOnReturn))
function print(){window.print()}
</script>
<template>
<Classroom v-if="course" :user="user" :api="api" :target="course" @back="p=>{reset();if(p)emit('go',p)}"/>
<div v-else class="workspace">
  <div class="row linehead" v-if="!delivery"><div><h1>{{page==='首页'?'你好，'+user.name:page==='三维实训'?'培训中心':page}}</h1>
    <p v-if="page==='首页'">还有 {{due.length}} 项待办{{due.length?'，最近一项于 '+due[0].due+' 截止。':'。'}}</p></div>
    <button :disabled="busy" @click="load"><el-icon><Refresh/></el-icon>{{busy?'同步中':'刷新'}}</button></div>
  <p class="error" role="alert" v-if="error">{{error}}</p>
  <div v-if="queued&&!delivery" class="hintbox notice" role="status">
    <b>已发送 · {{title(queued)}}　{{queued.assignmentId?'指定任务':'自主实训'}}</b>
    <p>15 分钟内，在 Unity 用同一账号打开“我的学习 → 网页实训 → 开始训练”。完成后刷新学习档案。</p>
    <button :disabled="busy" @click="send(null)">清除选择</button>
  </div>
  <template v-if="delivery">
    <button @click="delivery=null">←　返回{{page==='首页'?'工作台':page}}</button>
    <h1>{{title(delivery)}}</h1>
    <section class="dispatch">
      <img :src="photo(delivery.module)" alt="实训内容预览">
      <div>
        <strong>{{sent?'已发送至 Unity':'发送到 Unity'}}</strong>
        <h2>{{sent?'在电脑上打开实训客户端':'确认实训内容'}}</h2>
        <p>{{delivery.title||'自主实训'}}　{{delivery.instructions}}</p>
        <p v-if="delivery.feedback" class="hintbox">复训指导 · {{delivery.feedback}}</p>
        <p>{{notes[delivery.module]}}</p>
        <aside>{{user.name}}　 /　 {{user.username}}<br>{{title(delivery)}}　 ·　 {{group(delivery.module)}}</aside>
        <p>请在 15 分钟内用同一账号登录客户端，选择“我的学习 → 网页实训”。新选择会替换上一次发送的项目。</p>
        <div class="row"><button class="primary" :disabled="busy" @click="send(delivery)">{{sent?'重新发送':'确认发送'}}　→</button>
        <button @click="emit('help')">启动指引</button>
        <button v-if="sent" :disabled="busy" @click="send(null)">清除选择</button></div>
      </div>
    </section>
    <button v-if="demos[delivery.module]" @click="emit('go','标准演示',demos[delivery.module])">查看相关演示　↗</button>
  </template>
  <div v-else-if="page==='首页'" class="deskGrid">
    <div>
      <section class="spot">
        <strong>━━　{{due.length?'下一项任务':'标准演示'}}</strong>
        <h2>{{due[0]?.title||'核单上餐'}}</h2>
        <span>{{due.length?title(due[0])+'　 ·　 '+due[0].due+(due[0].overdue?' 已逾期':' 截止'):'前厅服务　 /　 核对两联、平稳端取、报菜落碗'}}</span>
        <div class="row"><button @click="due.length?pick(due[0]):emit('go','标准演示')">{{due.length?'查看任务':'观看演示'}}　→</button>
        <button @click="emit('go','三维实训')">进入三维实训　↗</button></div>
      </section>
      <section>
        <div class="row linehead"><h2>待办任务　{{due.length}}</h2><button @click="emit('go','我的任务')">全部任务 ›</button></div>
        <button class="jobRow" v-for="t in due.slice(0,4)" :key="t.id" @click="pick(t)">
          <img :src="photo(t.module)" alt=""><div><b>{{t.title}}</b><small>{{title(t)}}　 ·　 {{t.due}} 截止</small><small v-if="t.feedback">复训指导 · {{t.feedback}}</small></div>
          <span :class="{off:t.overdue}">{{t.overdue?'已逾期':states[t.state]}}</span>查看任务　›
        </button>
        <p v-if="!due.length">暂无待办，可进入岗位课堂自主学习。</p>
      </section>
    </div>
    <div>
      <section><h2>任务进度</h2>
        <b class="amount">{{current.length-due.length}}</b> / {{current.length}} 项已完成
        <progress :value="current.length-due.length" :max="current.length||1"/>
        <div class="row linehead"><div>已计分记录均分<br><b class="amount">{{scores.length?Math.round(scores.reduce((n,r)=>n+r.score,0)/scores.length):'—'}}</b></div>
        <button @click="emit('go','岗位评价')">岗位评价　›</button></div>
      </section>
      <section>
        <div class="row linehead"><h2>最近记录</h2><button @click="emit('go','学习档案')">学习档案 ›</button></div>
        <button v-for="r in records.slice(0,3)" :key="r.id" @click="inspect(r)"><div>{{title(r)}}　{{states[r.state]}}<small>{{r.started}}　{{r.score>=0?r.score+' 分':''}}</small></div></button>
        <p v-if="!records.length">完成学习后可查看考核反馈。</p>
      </section>
    </div>
  </div>
  <template v-else-if="page==='岗位课堂'">
    <p>从这里开始属于自主学习。已下发的课程请从“我的任务”进入。</p>
    <div class="tiles">
      <button v-for="(c,i) in catalog" :key="c.module" @click="pick(c)">
        <img :src="[bar,cook,cook,hall,cook][i%5]" alt="">
        <b>{{c.name}} <span>↗</span></b><small>{{c.goal}}</small>
        <strong>{{c.steps}} 步示范　{{c.questions}} 道题　{{c.pass}} 分通过</strong>
      </button>
    </div>
  </template>
  <template v-else-if="page==='三维实训'">
    <p>这里发送自主实训。若要完成指定任务，请从“我的任务”进入。</p>
    <div class="row tools"><input v-model="filter" type="search" aria-label="搜索培训内容" placeholder="搜索培训内容"><button v-for="s in ['','前厅','后厨','综合','岗位考核']" :key="s" :aria-pressed="s===scope" @click="scope=s">{{s||'全部模块'}}</button><button @click="emit('help')">如何连接 Unity？</button></div>
    <p v-if="!working.length&&!busy">暂无符合条件的培训内容</p><div class="tiles modules"><button v-for="[m,name] in working" :key="m" @click="pick({module:m})"><img :src="photo(m)" alt=""><strong>{{group(m)}}</strong><b>{{name}} <span>↗</span></b><small>{{notes[m]}}</small></button></div>
  </template>
  <template v-else>
    <div class="row tools"><input type="search" aria-label="搜索标题或模块" v-model="filter" placeholder="搜索标题或模块">
      <select v-model="scope" aria-label="按状态筛选"><option value="">全部状态</option><option v-for="(label,key) in states" :key="key" :value="key">{{label}}</option></select></div>
    <section class="listbox">
      <div class="entry" v-for="t in rows" :key="t.id">
        <div><b>{{title(t)}}</b><small>{{t.title}} · {{isRecord?t.started:t.due+' 截止'}}</small></div>
        <div><strong :class="{off:t.overdue||t.state==='failed'}">{{states[t.state]}} {{t.overdue?' · 逾期':''}}</strong>
          <small>{{isRecord?result(t):t.instructions}}</small><small v-if="t.feedback">复训指导 · {{t.feedback}}</small></div>
        <button v-if="isRecord" @click="inspect(t)">{{theory(t)&&t.state==='started'?'继续学习':'查看报告'}} ›</button>
        <button v-else :disabled="t.state==='withdrawn'" @click="pick(t)">{{t.state==='passed'?'再次练习':theory(t)?'进入课堂':'打开实训'}} ›</button>
      </div>
      <p class="empty" v-if="!rows.length&&!busy">暂无符合条件的{{isRecord?'学习记录':'任务'}}</p>
    </section>
  </template>
  <el-dialog append-to-body destroy-on-close class="record-print" :model-value="!!detail" title="考核报告" width="min(1180px,94vw)" top="5vh" @close="detail=null">
    <div class="reportLayout" v-if="detail"><section><h3>{{user.name}} · {{title(detail)}}</h3>
      <p>{{detail.title}}　{{detail.started}}　{{states[detail.state]}}</p>
      <b class="amount">{{detail.score>=0?detail.score+" 分":"未计分"}}</b><pre>{{detail.summary||result(detail)}}</pre>
      <template v-if="detail.feedback"><h3>复训指导 · {{detail.reviewDue}} 截止</h3><pre>{{detail.feedback}}</pre></template>
      </section><div><PracticeReview v-if="detail.traced" :key="detail.id" :api="api" :row="detail" :records="records" />
      <template v-else>
      <h3>操作反馈</h3><pre>{{detail.details||(detail.errors?'该模块只记录了错误次数':'没有错误明细')}}</pre>
        <p v-if="!detail.module.startsWith('Theory') && detail.module!=='IngredientKnowledge'">本轮暂无逐步操作记录。</p>
      </template>
      </div><div class="actions"><button v-if="demos[detail.module]" @click="emit('go','标准演示',demos[detail.module])">复习相关演示</button><button @click="detail=null">关闭</button><button class="primary" @click="print">打印记录</button></div>
    </div>
  </el-dialog>
</div>
</template>
