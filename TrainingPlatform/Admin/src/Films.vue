<script setup>
import {computed,onMounted,onUnmounted,ref} from 'vue'
import {ElMessage,ElMessageBox} from 'element-plus'

const props=defineProps({api:Function,admin:Boolean,initial:String})
const library=ref({lessons:[],items:[]}), course=ref(null), film=ref(null)
const source=ref(''), video=ref(null), picker=ref(null), busy=ref(''), error=ref('')
const title=ref(''), second=ref(0), third=ref(0), speed=ref(1), ready=ref(false)
const versions=computed(()=>library.value.items.filter(v=>v.lesson===course.value?.id))
const live=computed(()=>library.value.items.filter(v=>v.published))
const modified=computed(()=>film.value&&(title.value!==film.value.title || second.value!==film.value.second || third.value!==film.value.third))
let disposed=false
function release(){
  ready.value=false
  if(source.value) URL.revokeObjectURL(source.value)
  source.value=''
}
onUnmounted(()=>{disposed=true;release()})
async function run(message,fn){
  if(busy.value)return
  error.value=''
  busy.value=message
  try { await fn() }
  catch(e){error.value=e instanceof TypeError || e.name==='TimeoutError'?'视频服务暂时不可用，请刷新重试。':e.message}
  finally{busy.value=''}
}
function stamp(t){
  return Math.floor(t/60)+':'+String(Math.floor(t%60)).padStart(2,'0')
}
async function select(item){
  release()
  film.value=item
  if(!item)return
  title.value=item.title
  second.value=item.second
  third.value=item.third
  const data=await props.api('videos/'+item.id,'GET',undefined,true)
  if(!disposed)source.value=URL.createObjectURL(data)
}
async function load(id){
  library.value=await props.api('videos')
  const {lessons,items}=library.value
  const retained=lessons.filter(l=>l.film||items.some(v=>v.lesson===l.id))
  for(const item of items){
    if(!retained.some(l=>l.id===item.lesson))
      retained.push({id:item.lesson,title:'已停用课程',retired:true,steps:['片头','第二段','第三段']})
  }
  library.value.lessons=retained
  course.value=retained.find(l=>l.id===(course.value?.id||props.initial)) ||
    library.value.lessons.find(l=>live.value.some(v=>v.lesson===l.id)) || library.value.lessons[0]
  await select(versions.value.find(v=>v.id===id) || versions.value[0])
}
function change(lesson){
  run('正在读取视频…',async()=>{course.value=lesson;await select(versions.value[0])})
}
function picked(event){
  const file=event.target.files[0]
  event.target.value=''
  if(!file)return
  run('正在导入，请留在此页…',async()=>{
    if(!/\.mp4$/i.test(file.name)||!file.size||file.size>256*1024*1024)
      throw new Error('请选择不超过 256 MB 的 MP4 文件。')
    await props.api('videos/'+course.value.id+'?revision='+library.value.revision,'POST',file)
    await load()
    ElMessage.success('已保存草稿，请预览后发布。')
  })
}
async function update(action){
  const id=film.value.id
  const ask={delete:'将永久删除服务器上的这段视频，确定继续吗？',hide:'下架后员工不能再打开这段视频。',publish:'请确认画面和声音可以用于培训。发布后将替换本课程原有实拍，旧版仍可在版本列表中查看。'}
  if(ask[action]){
    try{await ElMessageBox.confirm(ask[action],film.value.title,{confirmButtonText:'确定',cancelButtonText:'取消'})}
    catch{return}
  }
  run('正在保存…',async()=>{
    await props.api('videos/'+id,'PUT',{revision:library.value.revision,action,title:title.value,
      second:Number(second.value),third:Number(third.value)})
    await load(id)
    ElMessage.success(({edit:'已保存',publish:'已发布',hide:'已下架',delete:'已删除'})[action])
  })
}
function jump(t){
  video.value.currentTime=t
  video.value.play().catch(()=>{error.value='请使用播放器内的播放按钮。'})
}
function loaded(){
  video.value.playbackRate=speed.value
  ready.value=true
}
function mark(n){
  const t=Math.round(video.value.currentTime*10)/10
  if(n===1)second.value=t
  else third.value=t
}
onMounted(()=>run('正在读取视频库…',()=>load()))
</script>

<template>
  <div class="heading"><div><h1>门店实拍</h1>
    <p>重点操作实拍 · 已发布 {{library.lessons.filter(l=>l.film&&live.some(v=>v.lesson===l.id)).length}} / {{library.lessons.filter(l=>l.film).length}} 课 · {{admin?'每课展示一个版本，导入后先预览再发布。':'看清工作细节，再到 Unity 练习。观看不计分。'}}</p>
  </div><button :disabled="!!busy" @click="run('正在刷新…',()=>load(film?.id))">刷新列表</button></div>
  <p v-if="error" role="alert" class="error">{{error}}</p>
  <section class="film-layout" v-if="course">
    <aside>
      <template v-for="group in [...new Set(library.lessons.map(l=>l.film?l.group:'历史存档'))]" :key="group">
        <h3>{{group}}</h3>
        <button v-for="l in library.lessons.filter(x=>(x.film?x.group:'历史存档')===group)" :key="l.id"
          :disabled="!!busy" :aria-pressed="course.id===l.id" @click="change(l)">
          {{l.title}}<small>{{live.some(v=>v.lesson===l.id)?'已发布':library.items.some(v=>v.lesson===l.id)?'草稿':'待拍'}}</small>
        </button>
      </template>
    </aside>
    <article>
      <div class="line"><h2>{{course.title}}</h2>
        <template v-if="admin&&course.film">
          <input hidden type="file" ref="picker" accept=".mp4,video/mp4" @change="picked">
          <button class="primary" :disabled="!!busy" @click="picker.click()">导入视频</button>
        </template>
      </div>
      <p v-if="admin&&course.film">横屏 16:9 · MP4（H.264，AAC 或无声）· 单个文件不超过 256 MB</p>
      <p v-if="busy" role="status">{{busy}}</p>
      <div v-if="admin && versions.length" class="line versions">
        <select aria-label="切换版本" :disabled="!!busy" :value="film?.id" @change="run('正在打开…',()=>select(versions.find(v=>v.id===$event.target.value)))">
          <option v-for="v in versions" :key="v.id" :value="v.id">{{v.published?'已发布':'草稿'}} · {{v.title}} · {{new Date(v.added).toLocaleString()}}</option>
        </select>
        <small v-if="film">{{stamp(film.seconds)}} · {{(film.bytes/1048576).toFixed(1)}} MB</small>
      </div>
      <div v-if="!film" class="empty reel">
        <strong>{{admin?'等待导入门店视频':'这节课暂未发布实拍'}}</strong>
        <p>{{admin?'先选左侧课程，再选择本机文件。':'可以先在 Unity「标准操作演示」中观看这节课的动画。'}}</p>
        <ol><li v-for="s in course.steps" :key="s">{{s}}</li></ol>
      </div>
      <template v-else>
        <h3 v-if="!admin">{{film.title}}</h3>
        <video v-if="source" :key="source" :src="source" controls playsinline ref="video"
          @loadeddata="loaded" @error="ready=false;error='视频无法解码，请检查文件或重新导出 H.264 MP4。'"/>
        <div class="line controls">
          <template v-if="film.second>0">
            <button v-for="(t,i) in [0,film.second,film.third]" :key="i" :disabled="!ready" @click="jump(t)">{{stamp(t)}} {{course.steps[i]}}</button>
          </template>
          <button v-else :disabled="!ready" @click="jump(0)">从头播放</button>
          <select aria-label="播放速度" v-model.number="speed" :disabled="!ready" @change="video.playbackRate=speed">
            <option v-for="n in [0.5,0.75,1,1.5,2]" :value="n" :key="n">{{n}}×</option>
          </select>
        </div>
        <form v-if="admin" @submit.prevent="update('edit')">
          <label>视频名称<input required maxlength="32" v-model.trim="title" :disabled="!!busy"></label>
          <p>第一步「{{course.steps[0]}}」从片头开始。暂停在下一步起点，点击“取当前时间”标记。两项都填 0 可整段播放。</p>
          <div class="fields">
            <div><label for="film-second">{{course.steps[1]}}（秒）</label><button type="button" :disabled="!ready||!!busy" @click="mark(1)">取当前时间</button>
              <input id="film-second" type="number" min="0" step="0.1" required v-model.number="second" :disabled="!!busy"></div>
            <div><label for="film-third">{{course.steps[2]}}（秒）</label><button type="button" :disabled="!ready||!!busy" @click="mark(2)">取当前时间</button>
              <input id="film-third" type="number" min="0" step="0.1" required v-model.number="third" :disabled="!!busy"></div>
          </div>
          <div class="actions">
            <button v-if="!film.published" class="off" type="button" :disabled="!!busy" @click="update('delete')">删除草稿</button>
            <button :disabled="!!busy||!modified">保存修改</button>
            <button v-if="film.published" type="button" :disabled="!!busy" @click="update('hide')">下架</button>
            <button v-else-if="!course.retired" class="primary" type="button" :disabled="!!busy||!ready||modified" @click="update('publish')">发布到本课</button>
          </div>
        </form>
      </template>
    </article>
  </section>
</template>

<style scoped>
.film-layout{display:grid;grid-template-columns:242px minmax(0,1fr);overflow:hidden;margin:18px 0 60px}
aside{background:#f7faf7;border-right:1px solid #dee5e0;padding:8px 14px 22px}
aside h3{font-size:14px;color:#61776d;margin:20px 12px 6px}
aside button{width:100%;justify-content:space-between;padding:11px 12px}
aside small{font-weight:400;color:inherit;opacity:.9}
aside button[aria-pressed=true]{background:#135645;color:white}
article{padding:24px 32px;min-width:0}
.line{display:flex;align-items:center;justify-content:space-between;flex-wrap:wrap;gap:10px}
.line h2{margin:0;font-size:22px}
.versions{margin-top:18px}
.versions select{max-width:100%;flex:1}
video{width:100%;max-height:54vh;aspect-ratio:16/9;background:#12241e;border-radius:8px;margin-top:14px;display:block}
.controls{margin:12px 0;justify-content:flex-start}
.controls select{margin-left:auto}
.controls button{background:#e9f3ee}
form{border-top:1px solid #dee5e0}
form p{font-size:14px}
.fields label{display:inline-block}
.fields button{display:inline;padding:2px 4px;text-decoration:underline}
.fields input{width:100%;margin-top:6px}
.actions .off{margin-right:auto}
.reel{margin-top:24px;background:#f4f7f4;border-radius:8px}
.reel ol{display:flex;flex-wrap:wrap;justify-content:center;gap:34px;margin:24px 0 0;padding-left:20px}
@media(max-width:760px){.film-layout{display:block}aside{display:flex;overflow:auto}aside h3{display:none}aside button{white-space:nowrap;width:auto}article{padding:18px}.reel ol{gap:20px}.reel{padding:36px 14px}}
</style>
