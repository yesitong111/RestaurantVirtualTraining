<script setup>
import {computed,ref} from 'vue'
import library from '../../../Assets/Resources/Procedure/Lessons.json'

const props=defineProps(['initial'])
defineEmits(['go','back'])
const {lessons}=library
const id=ref(lessons.find(l=>l.id===props.initial||l.module===props.initial)?.id||'Serve')
const lesson=computed(()=>lessons.find(l=>l.id===id.value))
const video=ref(null),step=ref(0),failed=ref(false)
function jump(index){
  video.value.currentTime=index*6
  video.value.play().catch(()=>{})
}
</script>
<template>
<div class="workspace">
  <div class="linehead row">
    <div><strong>{{lesson.group}}　 /　 标准演示</strong><h1>{{lesson.title}}</h1></div>
    <div class="row"><select aria-label="选择教学演示" v-model="id" @change="step=0;failed=false">
      <option v-for="l in lessons" :value="l.id" :key="l.id">{{l.title}}</option>
    </select><button v-if="lesson.film" @click="$emit('go','门店实拍',lesson.id)">门店实拍　↗</button></div>
  </div>
  <div class="theatre">
    <div class="screen">
      <video :key="id" ref="video" :src="'/demos/'+id+'.mp4'" controls playsinline preload="auto"
        @error="failed=true" @timeupdate="step=Math.min(2,Math.floor($event.target.currentTime/6))"/>
      <b>{{failed?'演示加载失败，请检查连接后重试':lesson.steps[step].voice}}</b>
    </div>
    <section>
      <h2>操作步骤</h2>
      <button v-for="(s,i) in lesson.steps" :key="s.label" :aria-pressed="step===i" @click="jump(i)">0{{i+1}}　{{s.label}}<small>00:{{String(i*6).padStart(2,'0')}}</small></button>
      <aside><strong>操作要点</strong><br>{{lesson.steps[step].tip}}</aside>
      <button class="primary" @click="$emit('go','三维实训',lesson.module)">进入练习　→</button>
    </section>
  </div>
  <div class="linehead row"><button @click="$emit('back')">←　返回</button><small>演示不计入考核成绩</small></div>
</div>
</template>
