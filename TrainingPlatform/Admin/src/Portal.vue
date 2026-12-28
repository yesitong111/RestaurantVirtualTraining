<script setup>
import {onMounted,ref} from 'vue'
import {ElIcon} from 'element-plus'
import {Reading,Monitor,DocumentChecked,Right,Refresh,User,DataLine,Tickets} from '@element-plus/icons-vue'

const props=defineProps(['api','user'])
defineEmits(['login','help','go'])
const paths=[
  [Reading,'岗位课堂','按步骤学习门店操作，完成理论测验。'],
  [Monitor,'三维实训','进入虚拟门店，练习前厅服务与后厨制作。'],
  [DocumentChecked,'学习档案','查看考核报告，复盘错误和改进建议。']
]
const tools=[[User,'员工管理','建档与岗位调整'],[Tickets,'培训任务','下发、撤回与跟进'],[Reading,'课程与题库','核对示范和答案'],[DataLine,'培训看板','分析成绩与薄弱项']]
const result=ref(null),busy=ref(false),error=ref('')
async function load(){
  busy.value=true
  error.value=''
  try{result.value=await props.api('training/analytics')}
  catch(e){error.value=e.message}
  finally{busy.value=false}
}
onMounted(()=>{if(props.user)load()})
</script>
<template>
<div v-if="!user" class="welcome">
  <div class="hero">
    <div class="eyebrow">杭州平哥餐饮　 /　 员工培训</div>
    <h1>餐饮岗位<br>虚拟仿真培训系统</h1>
    <p>从第一张小票到打烊清洁，在模拟门店里练习每一道工序。</p>
    <div class="row">
      <button class="warm" @click="$emit('login','employee')">员工学习入口 <el-icon><Right/></el-icon></button>
      <button class="glass" @click="$emit('login','admin')">管理工作台</button>
    </div>
  </div>
  <div class="row linehead"><h2>学习与考核</h2><button @click="$emit('help')">第一次使用？查看操作说明 ›</button></div>
  <div class="tiles">
    <button v-for="[icon,title,copy] in paths" :key="title" @click="$emit('login','employee',title)">
      <el-icon><component :is="icon"/></el-icon>
      <b>{{title}} <span>↗</span></b><small>{{copy}}</small>
    </button>
  </div>
  <p class="footnote">网页支持理论学习、考核和档案查询　 ·　 三维实训需配合 Windows 版 Unity 客户端</p>
</div>
<div v-else class="workspace">
  <div class="row linehead"><h1>管理工作台</h1><button :disabled="busy" @click="load"><el-icon><Refresh/></el-icon>刷新</button></div>
  <p v-if="error" class="error">{{error}}</p>
  <template v-if="result">
    <section class="lead">
      <div class="eyebrow">已启用员工　 /　 全部时间</div>
      <h2 v-if="!result.summary.staff">先为员工建立学习账号</h2>
      <h2 v-else>{{result.summary.staff}} 名员工 · {{result.summary.assigned-result.summary.completed}} 份任务未完成</h2>
      <p>已通过 {{result.summary.completed}} / {{result.summary.assigned}} 份任务　 ·　 逾期 {{result.summary.overdue}} 份</p>
      <button class="warm" @click="$emit('go',result.summary.staff?'培训任务':'员工管理')">{{result.summary.staff?'管理培训任务':'前往员工管理'}} →</button>
    </section>
    <div class="tiles four"><button v-for="[icon,title,copy] in tools" :key="title" @click="$emit('go',title)">
      <el-icon><component :is="icon"/></el-icon><b>{{title}} <span>↗</span></b><small>{{copy}}</small>
    </button></div>
    <div class="row linehead"><h2>待跟进员工</h2><button @click="$emit('go','培训看板')">查看全部统计 ›</button></div>
    <section class="listbox">
      <button class="entry" v-for="p in result.profiles.filter(p=>p.upcoming).sort((a,b)=>a.due.localeCompare(b.due)).slice(0,6)" :key="p.id" @click="$emit('go','学习档案',p.id)">
        <strong>{{p.name}} · {{p.number}}</strong><span>{{p.upcoming}}</span><small :class="{off:p.overdue}">{{p.due}} {{p.overdue?'已逾期':'截止'}}　查看档案 ›</small>
      </button>
      <p class="hintbox" v-if="result.summary.completed===result.summary.assigned">暂无未完成任务。下发任务后，这里会按截止日期列出待跟进员工。</p>
    </section>
  </template>
</div>
</template>
