<script setup>
import {computed,onMounted,ref} from 'vue'
import {ElMessageBox} from 'element-plus'
const props=defineProps(['api','target','user'])
function print(){window.print()}
const emit=defineEmits(['back'])
const run=ref(null),busy=ref(false),error=ref(''),index=ref(0),step=ref(0),shown=ref(false)
const lesson=computed(()=>run.value.steps[step.value])
const graded=computed(()=>['passed','failed'].includes(run.value.state))
const answered=computed(()=>run.value.answers.filter(i=>i>=0).length)
const question=computed(()=>run.value.questions[index.value])
async function send(action='',choice){
  if(busy.value)return
  busy.value=true
  error.value=''
  try{
    const prev=run.value
    const t=props.target
    const base='learning/theory'
    let next
    if(action)next=await props.api(base+'/'+prev.id,'POST',{revision:prev.revision,action,index:index.value,choice})
    else {
      const id=t.record||(await props.api(base,'POST',{module:t.module,assignmentId:t.task||0})).id
      next=await props.api(base+'/'+id)
    }
    run.value=next
    if(!action||action==='advance'){
      step.value=next.stepCount
      shown.value=false
      index.value=Math.max(0,next.answers.indexOf(-1))
    }
  }catch(e){error.value=e.message+' 请返回列表再打开本课，以服务器保存的进度为准。'}
  finally{busy.value=false}
}
async function submit(){
  try{await ElMessageBox.confirm('交卷后本轮答案将锁定，成绩写入学习档案。','确认交卷',{confirmButtonText:'确认交卷',cancelButtonText:'继续检查'})}catch{return}
  await send('submit')
}
onMounted(()=>send())
</script>
<template>
<div class="workspace classroom">
  <div class="row linehead"><button :disabled="busy" @click="emit('back')">‹ 返回列表</button><span>{{target.task?'指定任务':target.record?'学习记录':'自主学习'}}</span></div>
  <p v-if="error" class="error" role="alert">{{error}}</p>
  <p v-if="!run&&busy">正在读取学习进度…</p>
  <template v-if="run">
    <h1>{{run.name}}</h1><p>{{run.goal}}</p>
    <p v-if="target.feedback" class="hintbox"><b>复训指导</b>　{{target.feedback}}</p>
    <template v-if="graded">
      <section class="lead theory-print"><div class="eyebrow">{{user.name}}　 /　 理论考核报告　 /　 通过线 {{run.pass}} 分</div>
        <h2>{{run.score}} 分 · {{run.state==='passed'?'已通过':'待复训'}}</h2>
        <p>共 {{run.questions.length}} 题，答错 {{run.questions.filter((q,i)=>q.correct!==run.answers[i]).length}} 题。下方可核对每道题的操作依据。</p>
        <div class="row"><button class="warm" @click="emit('back','学习档案')">查看学习档案 →</button>
        <button class="glass" @click="print">打印报告</button></div>
      </section>
      <section v-for="(q,i) in run.questions" class="block" :key="i">
        <b :class="run.answers[i]===q.correct?'on':'off'">{{i+1}}. {{q.prompt}}</b>
        <p>我的答案　{{q.options[run.answers[i]]}}</p><p>正确答案　{{q.options[q.correct]}}</p><p>{{q.why}}</p>
      </section>
    </template>
    <section v-else-if="step<run.steps.length" class="block">
      <div class="row linehead"><b>标准操作　{{step+1}} / {{run.steps.length}}</b><small>已确认 {{run.stepCount}} 步</small></div>
      <progress :value="run.stepCount" :max="run.steps.length"/>
      <h2>{{lesson.title}}</h2><p>{{lesson.scene}}</p>
      <div class="path"><span v-for="(item,i) in lesson.path" :key="i">{{i+1}}　{{item}}</span></div>
      <button v-if="!shown" class="primary" @click="shown=true">查看标准动作</button>
      <div v-else class="hintbox"><b>{{lesson.action}}</b><p>{{lesson.effect}}</p></div>
      <div class="actions"><button :disabled="busy||!step" @click="step--;shown=true">上一步</button>
        <button class="primary" :disabled="busy||!shown" @click="step<run.stepCount?step++:send('advance')">{{step+1===run.steps.length?'进入考核':'确认并继续'}}</button></div>
    </section>
    <section v-else class="block">
      <div class="row linehead"><b>单选题　{{index+1}} / {{run.questions.length}}</b><small>{{busy?'保存中…':'已保存 '+answered+' 题'}}</small></div>
      <progress :value="answered" :max="run.questions.length"/>
      <h2>{{question.prompt}}</h2>
      <button v-for="(opt,i) in question.options" class="choice" :key="i" :disabled="busy" :aria-pressed="run.answers[index]===i" @click="send('answer',i)">{{'ABC'[i]}}　{{opt}}</button>
      <div class="actions"><button :disabled="busy" @click="index?index--:(step=run.steps.length-1,shown=true)">{{index?'上一题':'回看示范'}}</button>
        <button v-if="index+1<run.questions.length" :disabled="busy||run.answers[index]<0" class="primary" @click="index++">下一题</button>
        <button v-else :disabled="busy||answered!==run.questions.length" class="primary" @click="submit">交卷</button></div>
    </section>
  </template>
</div>
</template>
