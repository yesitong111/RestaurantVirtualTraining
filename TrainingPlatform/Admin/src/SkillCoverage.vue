<script setup>
import {computed} from 'vue'
import {coverage} from './report.js'
const props=defineProps({profiles:Array,interactive:Boolean})
defineEmits(['select'])
const groups=computed(()=>coverage(props.profiles))
const width=(g,n)=>100*n/(g.passed+g.review.length+g.missing.length)+'%'
</script>
<template>
<div class="coverage" v-if="groups.length">
  <div class="columns">
    <span>岗位专项</span><span class="barspace"></span>
    <span>已通过</span><span>需复习</span><span>待补测</span>
  </div>
  <component v-for="g in groups" :key="g.name" :is="interactive && g.review.length+g.missing.length?'button':'div'"
    class="columns" @click="interactive && $emit('select',g)">
    <span>{{g.name}}{{interactive && g.review.length+g.missing.length?' ›':''}}</span>
    <span class="barspace" aria-hidden="true"><i :style="{width:width(g,g.passed)}"></i><i :style="{width:width(g,g.review.length)}"></i></span>
    <span>{{g.passed}} 人</span><span :class="{off:g.review.length}">{{g.review.length}} 人</span><span>{{g.missing.length}} 人</span>
  </component>
</div>
<p v-else>此范围暂无员工。</p>
</template>
<style scoped>
.coverage{margin:12px 0}
.columns{width:100%;display:grid;grid-template-columns:145px 1fr repeat(3,13%);align-items:center;color:#204c3f;padding:10px 4px;text-align:right;font-size:14px;border-top:1px solid #e8eee9;border-radius:0;font-weight:400}
.columns span:first-child{text-align:left;font-weight:600}
.columns:first-child{border:none;color:#587367;font-size:13px}
.barspace{height:8px;background:#e3eae5;display:flex;border-radius:6px;overflow:hidden}
i{background:#22755c}i+i{background:#bc6838}
@media screen and (max-width:670px){.barspace{display:none}.columns{grid-template-columns:1fr repeat(3,19%);font-size:13px}}
@media print{.coverage{break-inside:avoid}.columns,.columns:first-child{font-size:8pt;padding:3pt 0}}
</style>
