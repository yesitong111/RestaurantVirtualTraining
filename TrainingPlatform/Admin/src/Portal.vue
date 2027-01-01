<script setup>
import {room,motif} from './art'
const illustration=room()
import {onMounted,ref} from 'vue'
import {ElIcon} from 'element-plus'
import {Reading,Monitor,DocumentChecked,Right,Refresh,User,DataLine,Tickets} from '@element-plus/icons-vue'

const props=defineProps(['api','user'])
defineEmits(['login','help','go','preview'])
const paths=[
  [Reading,'岗位课堂','按步骤学习门店操作，完成理论测验。'],
  [Monitor,'三维实训','进入虚拟门店，练习岗位操作。'],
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
<div v-if="!user" class="landing">
  <div class="intro">
    <div><strong>━━　杭州平哥餐饮企业</strong>
      <h1>米线门店<sup>实训</sup><br>虚拟仿真培训系统</h1>
      <p>从吧台接单到后厨出餐，按门店流程练习每一道工序。</p>
      <div class="row"><button class="primary" @click="$emit('login','employee')">员工登录　→</button>
        <button @click="$emit('preview')">▷　浏览教学演示</button></div>
    </div>
    <div v-html="illustration"/>
  </div>
  <div class="paths">
    <button v-for="([icon,title,copy],i) in paths" :key="title" @click="$emit('login','employee',title)">
      <i v-html="motif(i)"/><span><b>{{title}}</b><small>{{copy}}</small></span>↗
    </button>
  </div>
  <footer class="row"><span>三维实训需使用 Windows 版客户端</span><button @click="$emit('help')">第一次使用？查看培训指南　→</button></footer>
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
