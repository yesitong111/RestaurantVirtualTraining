<script setup>
import {computed,onBeforeUnmount,onMounted,ref} from 'vue'
import {priorAttempt,comparePractice} from './practice.js'

const props=defineProps({api:Function,row:Object,records:Array,admin:Boolean,coach:Boolean})
defineEmits(['guide'])
const trace=ref(null),previous=ref(null),library=ref(null),onlyErrors=ref(false),error=ref('')
const film=ref(''),message=ref(''),start=ref(0),waiting=ref(false),selected=ref(0)
const prior=priorAttempt(props.records,props.row)
const comparison=computed(()=>trace.value&&comparePractice(previous.value,trace.value))
const entries=computed(()=>trace.value.events.map((e,i)=>({...e,n:i+1})).filter(e=>!onlyErrors.value||e.error))
const mistakes=computed(()=>trace.value.events.filter(e=>e.error))
const read=id=>props.api((props.admin?'training':'learning')+'/records/'+id+'/trace')
function stamp(ms){
  const s=Math.floor(ms/1000)
  return Math.floor(s/60)+':'+String(s%60).padStart(2,'0')
}
function lesson(e){return library.value?.lessons.find(x=>x.id===e.lesson)}
function published(e){return library.value?.items.find(x=>x.lesson===e.lesson&&x.published)}
let disposed=false
function stop(){
  if(film.value)URL.revokeObjectURL(film.value)
  film.value=message.value=''
  selected.value=0
}
async function watchStep(e){
  stop()
  selected.value=e.n
  waiting.value=true
  try{
    const item=published(e)
    const blob=await props.api('videos/'+item.id,'GET',undefined,true)
    if(disposed)return
    start.value=[0,item.second,item.third][e.chapter]||0
    film.value=URL.createObjectURL(blob)
  }catch{message.value='实拍暂不可用，请在 Unity 学习档案查看动画。'}
  finally{waiting.value=false}
}
async function load(){
  error.value=''
  try{trace.value=await read(props.row.id)}
  catch{error.value='暂时无法读取操作记录';return}
  if(prior)read(prior.id).then(value=>previous.value=value).catch(()=>{})
  if(trace.value.events.some(e=>e.lesson))props.api('videos').then(data=>library.value=data).catch(()=>{})
}
onMounted(load)
onBeforeUnmount(()=>{disposed=true;stop()})
</script>

<template>
<section class="practice">
  <p v-if="error">{{error}} <button @click="load">重试</button></p>
  <p v-else-if="!trace">正在读取操作记录…</p>
  <template v-else>
    <header><strong>操作回溯 · {{trace.mode}}</strong>
      <button v-if="mistakes.length" :aria-pressed="onlyErrors" @click="onlyErrors=!onlyErrors;stop()">{{onlyErrors?'查看全部':'只看失误'}} · {{onlyErrors?trace.events.length:mistakes.length}}</button>
    </header>
    <div class="points" v-if="trace.labels.length">
      <div v-for="(name,i) in trace.labels" :key="i">{{name}}<br><b>{{+trace.earned[i].toFixed(1)}}</b> / {{+trace.possible[i].toFixed(1)}}<progress :value="trace.earned[i]" :max="trace.possible[i]||1"/></div>
    </div>
    <p>{{trace.criteria}}</p>
    <p class="reason" v-if="trace.blocked">未达标项　{{trace.blocked}}</p>
    <aside v-if="comparison">
      <b>与上次同一任务对照</b>　失误 {{comparison.previous}} → {{comparison.current}} 次
      <div v-for="(f,i) in comparison.findings" :key="i">上次要求「{{f.name}}」 · {{f.status}}</div>
    </aside>
    <p v-else-if="previous">两次评分标准不同，分开查看各轮记录。</p>
    <p v-if="!trace.events.length">本轮没有已记录的操作。</p>
    <small v-if="trace.rule==='delivery-v1'">时间轴从进入实训开始，送餐成绩从出餐时开始计时。</small>
    <ol>
      <li v-for="e in entries" :key="e.n" :class="{miss:e.error}">
        <time>{{stamp(e.ms)}}<small>第 {{e.n}} 步</small></time>
        <div>
          <strong>{{e.text}}</strong>
          <template v-if="e.error">
            <div class="reason">{{e.resolvedBy?'第 '+e.resolvedBy+' 步已纠正':'尚未纠正'}}</div>
            <div>建议操作　{{e.expected}}</div>
            <button v-if="coach" @click="$emit('guide',e.expected)">加入复训指导</button>
          </template>
          <small v-if="lesson(e)">相关示范 · {{lesson(e).title}} / {{lesson(e).steps[e.chapter]}}</small>
          <button v-if="published(e)" :disabled="waiting" @click="watchStep(e)">查看门店实拍</button>
          <template v-if="selected===e.n">
            <p v-if="message">{{message}}</p>
            <video v-if="film" :src="film" controls playsinline @loadedmetadata="$event.target.currentTime=start" @error="message='视频无法解码，请在 Unity 查看相关示范。'"/>
          </template>
        </div>
      </li>
    </ol>
    <p v-if="!admin&&trace.events.some(e=>e.lesson)">在 Unity 中打开「我的学习 → 学习档案 → 操作回溯」，选择相关示范可从对应动画步骤复习。</p>
  </template>
</section>
</template>

<style scoped>
.practice{margin:20px 0;color:#203e35;border-block:1px solid #dae4dd;padding:16px 0;font-size:14px;line-height:1.65;overflow-wrap:anywhere}
header,.points,li{display:flex;gap:14px}
header{align-items:center;justify-content:space-between;font-size:16px}
.points,aside{margin-top:12px;background:#edf4ef;padding:12px 16px;border-radius:6px;flex-wrap:wrap}
.points div{flex:1;min-width:72px;color:#516b60;font-size:13px}
.points b{font-size:19px;color:#144c3e}
ol{padding:0;margin:10px 0;max-height:365px;overflow:auto}
li{list-style:none;padding:12px 8px;border-top:1px solid #e0e8e3;break-inside:avoid}
li div{min-width:0}
small,time,p{display:block;color:#516b60;font-size:13px}
time{font-variant-numeric:tabular-nums;flex:none;min-width:58px}
.miss{background:#fff7e9}
.reason{color:#904715;font-weight:600}
button{font-size:13px;background:transparent;border:1px solid #aecabf;color:#155346;padding:4px 10px;border-radius:5px;cursor:pointer;margin:4px 0}
button:hover,button[aria-pressed=true]{background:#e5f0ea}
video{width:100%;display:block}
@media print{ol{max-height:none;overflow:visible}button,video{display:none}}
</style>
