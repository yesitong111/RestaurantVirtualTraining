<script setup>
import {computed, reactive, ref, onMounted, defineAsyncComponent} from 'vue'
import {ElDialog, ElMessage, ElMessageBox, ElIcon} from 'element-plus'
import {Bowl, Plus, Search, Refresh, SwitchButton, Setting, QuestionFilled} from '@element-plus/icons-vue'
import {mark} from './art'
import Demos from './Demos.vue'
const remember=ref(false),reveal=ref(false)
const usernameKey='pingge.employee'
import Learning from './Learning.vue'
import Portal from './Portal.vue'
import Study from './Study.vue'
import Guide from './Guide.vue'

const page = ref('首页')
const user=ref(null),signin=ref(false),panel=ref(''),destination=ref('首页')
const admin=computed(()=>user.value?.role==='admin')
const students=['首页','我的任务','岗位课堂','标准演示','门店实拍','三维实训','学习档案','岗位评价']
const Films=defineAsyncComponent(()=>import('./Films.vue'))
const Evaluation=defineAsyncComponent(()=>import('./Evaluation.vue'))
const Dashboard=defineAsyncComponent(()=>import('./Dashboard.vue'))
const archiveId=ref(0)
const pages = ['首页','员工管理','课程与题库','门店实拍','培训任务','学习档案','培训看板']
function navigate(next,id=0) {
  window.scrollTo(0,0)
  archiveId.value=id
  error.value = ''
  page.value = next
  if (next==='员工管理') execute(refresh)
}
const positions = {hall:'前厅', kitchen:'后厨', general:'综合岗位'}
const token = ref(sessionStorage.getItem('session') || '')
const auth = reactive({username:'', password:'', role:'employee'})
function showLogin(role,next='首页',id=0){
  archiveId.value=id
  destination.value=next
  reveal.value=false
  let saved=''
  try{saved=localStorage.getItem(usernameKey)||''}catch{}
  remember.value=role==='employee'&&!!saved
  Object.assign(auth,{role,username:role==='admin'?'admin':saved,password:''})
  error.value=''
  signin.value=true
}
const rows = ref([]), filter = ref(''), job = ref(''), state = ref('')
const busy = ref(false), dialog = ref(false), error = ref('')
const item = ref({})
const visible = computed(() => rows.value.filter(e =>
  (!job.value || job.value === e.position) &&
  (!state.value || String(+e.enabled) === state.value) &&
  [e.name, e.number, e.username].some(v => v.toLowerCase().includes(filter.value.trim().toLowerCase()))
))
function clear() {
  archiveId.value=0
  page.value = '首页'
  user.value=null
  panel.value=''
  error.value=''
  sessionStorage.removeItem('session')
  token.value = ''
  dialog.value = false
  auth.password = ''
  item.value = {}
  rows.value = []
  filter.value = job.value = state.value = ''
}
async function api(path, method='GET', payload, binary=false) {
  const session=token.value
  const file=payload instanceof File
  const res = await fetch('/api/' + path, {
    method, body:file?payload:JSON.stringify(payload),
    headers:{'Content-Type':file?'video/mp4':'application/json', Authorization:'Bearer '+token.value},
    signal:AbortSignal.timeout(file||binary?180000:8000)
  })
  const data = binary&&res.ok?await res.blob():await res.json().catch(() => null)
  if(session!==token.value)throw new Error('登录状态已变更')
  if (res.ok) return data
  if (res.status === 401 && path !== 'login') { clear();ElMessage.warning('会话已失效，请重新登录') }
  throw new Error(data?.message || ({401:'请重新登录',403:'需要管理员权限',429:'尝试过于频繁，请稍后重试'}[res.status] || '请求失败，请检查输入和本地服务。'))
}
async function execute(fn) {
  if (busy.value) return
  busy.value = true
  error.value = ''
  try { await fn() }
  catch (e) { error.value = e instanceof TypeError || e.name === 'TimeoutError' ? '无法连接培训服务，请检查本地后台。' : e.message }
  finally { busy.value = false }
}
async function refresh() {
  rows.value = await api('employees')
}
function login() {
  execute(async () => {
    const data = await api('login','POST',auth)
    if(auth.role==='employee'){
      try{
        if(remember.value)localStorage.setItem(usernameKey,auth.username)
        else localStorage.removeItem(usernameKey)
      }catch{ElMessage.info('浏览器未允许保存账号')}
    }
    token.value = data.token
    auth.password = ''
    sessionStorage.setItem('session',token.value)
    user.value=data
    signin.value=false
    navigate(destination.value,archiveId.value)
  })
}
function logout() {
  execute(async () => {try { await api('logout','POST') } finally { clear() }})
}
function edit(e) {
  error.value = ''
  item.value = e ? {...e,enabled:!!e.enabled,password:''}
    : {name:'',number:'',username:'',position:'hall',enabled:true,password:'',revision:0}
  dialog.value = true
}
async function save() {
  const e = item.value
  if (e.id && ((!e.enabled && rows.value.find(r=>r.id===e.id)?.enabled) || e.password)) {
    try { await ElMessageBox.confirm('将停用账号或重设密码，当前登录会话将失效。','确认修改',{confirmButtonText:'确认',cancelButtonText:'取消'}) }
    catch { return }
  }
  execute(async () => {
    await api(e.id ? 'employees/'+e.id : 'employees',e.id?'PUT':'POST',{...e,hired:e.hired||null})
    dialog.value = false
    e.password = ''
    filter.value = job.value = state.value = ''
    ElMessage.success(e.id?'已更新员工资料':'已创建员工，可在网页或 Unity 主菜单登录')
    await refresh()
  })
}
onMounted(()=>{if(token.value) execute(async()=>{user.value=await api('me')})})
</script>

<template>
  <header v-if="!signin" class="mast"><div class="wrap">
    <button class="brand" :disabled="busy" @click="navigate('首页')"><i v-html="mark"/>平哥餐饮<span v-if="!user">员工培训平台</span></button>
    <nav v-if="user"><button v-for="p in (admin?pages:students)" :key="p" :disabled="busy" :aria-current="page===p?'page':null" @click="navigate(p)">{{p==='首页'?'工作台':p==='三维实训'?'培训中心':p}}</button></nav>
    <button @click="panel='操作说明'"><el-icon><QuestionFilled/></el-icon>操作说明</button>
    <button @click="panel='系统设置'"><el-icon><Setting/></el-icon>设置</button>
    <template v-if="user">
      <span class="identity">{{admin?'管理员':positions[user.position]}} · {{user.name}}</span>
      <button :disabled="busy" @click="logout"><el-icon><SwitchButton/></el-icon>退出登录</button>
    </template>
    <button v-else class="manager" :disabled="busy" @click="showLogin('admin')">管理工作台</button>
  </div></header>
  <Guide v-model="panel" :user="user"/>
  <div v-if="signin" class="authScreen" @keydown.esc="!busy&&(signin=false,auth.password='')">
    <div class="hallArt"><div><i v-html="mark"/>平哥餐饮　 |　员工培训平台</div><b><small>━━　前厅服务</small>从这一桌开始，<br>熟悉门店的服务流程。</b></div>
    <form @submit.prevent="login">
      <button class="goBack" type="button" :disabled="busy" @click="signin=false;auth.password='';error=''">←　返回首页</button>
      <h1>欢迎登录</h1><p>{{auth.role==='admin'?'管理培训任务与员工档案':'登录后查看培训任务与学习档案'}}</p>
      <div class="split"><button type="button" v-for="(label,role) in {employee:'员工登录',admin:'管理员登录'}" :key="role" :disabled="busy" :aria-pressed="role===auth.role" @click="showLogin(role,role==='admin'?'首页':destination)">{{label}}</button></div>
      <label>登录账号<input v-model.trim="auth.username" required autocomplete="username" placeholder="请输入登录账号"></label>
      <label>登录密码<input :type="reveal?'text':'password'" v-model="auth.password" required autocomplete="current-password" placeholder="请输入密码"></label>
      <div class="row"><label v-if="auth.role==='employee'"><input type="checkbox" v-model="remember"> 记住账号</label><button type="button" @click="reveal=!reveal">{{reveal?'隐藏':'显示'}}密码</button>
      <button type="button" @click="ElMessage.info(auth.role==='employee'?'请联系培训管理员重置密码。':'请联系培训服务维护人员。')">忘记密码？</button></div>
      <p v-if="error" class="error" role="alert">{{error}}</p>
      <button class="primary submit" :disabled="busy">{{busy?'正在登录…':'登 录　→'}}</button>
      <p>{{auth.role==='admin'?'请使用本机培训管理员账号。':'首次登录请使用管理员分配的账号'}}</p>
    </form>
  </div>
  <main v-else-if="!user">
    <Demos v-if="page==='标准演示'" @go="(p,id)=>p==='首页'?navigate(p):showLogin('employee',p,id)" @back="navigate('首页')"/>
    <template v-else>
    <p v-if="token&&busy" class="empty">正在恢复登录…</p>
    <template v-else>
      <p v-if="token&&error" role="alert" class="error">{{error}} <button @click="clear">返回登录</button></p>
      <Portal @preview="navigate('标准演示')" @login="showLogin" @help="panel='操作说明'"/>
    </template>
  </template></main>
  <main v-else>
    <Demos v-if="!admin&&page==='标准演示'" :initial="archiveId" @back="navigate('三维实训')" @go="navigate"/>
    <Films :initial="archiveId||undefined" v-else-if="page==='门店实拍'" :api="api" :admin="admin"/>
    <Evaluation v-else-if="!admin && page==='岗位评价'" :api="api" :positions="positions" @go="navigate"/>
    <Study :initial="archiveId" v-else-if="!admin" :api="api" :user="user" :page="page" @go="navigate" @help="panel='操作说明'"/>
    <Portal v-else-if="page==='首页'" :api="api" :user="user" @go="navigate"/>
    <Dashboard v-else-if="page==='培训看板'" :api="api" :positions="positions" @archive="navigate('学习档案',$event)"/>
    <Learning v-else-if="page!=='员工管理'" :key="page" :page="page" :api="api" :positions="positions" :archive-id="archiveId" @archive="navigate('学习档案',$event)"/>
    <template v-else>
    <div class="heading"><div><h1>员工管理</h1><p>共 {{rows.length}} 名员工，其中 {{rows.filter(r=>r.enabled).length}} 名已启用</p></div>
      <button class="primary" :disabled="busy" @click="edit()"><el-icon><Plus/></el-icon>新增员工</button>
    </div>
    <section>
      <div class="tools">
        <div class="search"><el-icon><Search/></el-icon><input v-model="filter" aria-label="搜索员工" placeholder="搜索姓名、工号或账号"></div>
        <select v-model="job" aria-label="筛选岗位"><option value="">全部岗位</option><option v-for="(v,k) in positions" :key="k" :value="k">{{v}}</option></select>
        <select v-model="state" aria-label="筛选状态"><option value="">全部状态</option><option value="1">已启用</option><option value="0">已停用</option></select>
        <button :disabled="busy" @click="execute(refresh)"><el-icon><Refresh/></el-icon>刷新</button>
      </div>
      <p v-if="error && !dialog" class="error" role="alert">{{error}}</p>
      <div class="scroll"><table><thead><tr><th>工号</th><th>姓名</th><th>登录账号</th><th>岗位</th><th>入职日期</th><th>账号状态</th><th>操作</th></tr></thead>
        <tbody><tr v-for="e in visible" :key="e.id">
          <td>{{e.number}}</td><td><b>{{e.name}}</b></td><td>{{e.username}}</td><td>{{positions[e.position]}}</td><td>{{e.hired||'未登记'}}</td>
          <td :class="e.enabled?'on':'off'">{{e.enabled?'已启用':'已停用'}}</td>
          <td><button :disabled="busy" @click="edit(e)">编辑</button></td>
        </tr></tbody>
      </table></div>
      <p v-if="!visible.length" class="empty">{{busy?'正在读取…':rows.length?'没有符合条件的员工':'尚无员工，点击“新增员工”创建第一个培训账号。'}}</p>
    </section>
    </template>
  </main>
  <el-dialog v-model="dialog" :title="item.id?'编辑员工':'新增员工'" width="min(520px,94vw)" :close-on-click-modal="false" :show-close="!busy" :close-on-press-escape="!busy" @closed="item.password=''">
    <form @submit.prevent="save">
      <div class="fields">
        <label>员工工号<input v-model.trim="item.number" required pattern="[A-Za-z0-9_\-]{1,24}" title="1 至 24 位字母、数字、下划线或连字符" placeholder="例如 FT001"></label>
        <label>姓名<input v-model.trim="item.name" required maxlength="40"></label>
        <label>岗位<select v-model="item.position"><option v-for="(v,k) in positions" :key="k" :value="k">{{v}}</option></select></label>
        <label>入职日期（选填）<input type="date" min="1000-01-01" max="9999-12-31" v-model="item.hired"></label>
      </div>
      <label>登录账号<input v-model.trim="item.username" required pattern="[A-Za-z0-9_.\-]{3,32}" placeholder="3 至 32 位字母、数字、点、下划线或连字符" autocomplete="off"></label>
      <label>{{item.id?'重置密码（留空保留原密码）':'初始密码'}}<input type="password" v-model="item.password" :required="!item.id" minlength="8" maxlength="64" placeholder="8 至 64 个字符" autocomplete="new-password"></label>
      <label><input type="checkbox" v-model="item.enabled"> 启用员工登录</label>
      <p v-if="item.id">保存后，该员工需要重新登录。</p>
      <p v-if="error" class="error" role="alert">{{error}}</p>
      <div class="actions"><button type="button" @click="dialog=false" :disabled="busy">取消</button><button class="primary" :disabled="busy">{{item.id?'保存修改':'创建员工'}}</button></div>
    </form>
  </el-dialog>
</template>
