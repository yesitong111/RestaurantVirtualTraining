<script setup>
import {ref,onMounted} from 'vue'
import TrainingReport from './TrainingReport.vue'
const props=defineProps(['api','positions'])
defineEmits(['go'])
const data=ref(null),error=ref('')
async function load(){
  error.value=''
  try{data.value=await props.api('learning/evaluation')}
  catch(e){error.value=e.message}
}
onMounted(load)
</script>
<template>
  <TrainingReport v-if="data" :data="data" :positions="positions" personal self
    @back="$emit('go','我的任务')" @archive="$emit('go','学习档案')"/>
  <div v-else-if="error" class="error row" role="alert">{{error}}<button @click="load">重新加载</button></div>
  <p v-else class="empty" role="status">正在读取岗位评价…</p>
</template>
