<script setup>
import {ratio,delta} from './report.js'
defineProps(['progress'])
</script>
<template>
  <div class="retry">
    <div>首次通过率<b>{{ratio(progress.firstPass,progress.settled)}}</b>首次通过 {{progress.firstPass}} / 已结算 {{progress.settled}} 份</div>
    <div>复训通过率<b>{{ratio(progress.recovered,progress.retry)}}</b>已通过 {{progress.recovered}} / 首次未通过 {{progress.retry}} 份</div>
    <div>指导后通过率<b>{{ratio(progress.afterCoach,progress.coached)}}</b>已通过 {{progress.afterCoach}} / 已指导 {{progress.coached}} 份</div>
    <div>复训平均分差<b>{{delta(progress.change)}}</b>可比较 {{progress.pairs}} 份 · 单位为分</div>
  </div>
</template>
<style scoped>
.retry{display:grid;grid-template-columns:repeat(4,1fr);gap:12px;margin:16px 0 10px;font-size:13px;color:#596e66}
.retry div{padding-left:16px;border-left:2px solid #c2d9ce}
.retry div:last-child{border-color:#cf9057}
.retry b{display:block;font-size:24px;color:var(--green);font-variant-numeric:tabular-nums}
@media screen and (max-width:850px){.retry{grid-template-columns:1fr 1fr}.retry div{padding-left:8px}}
@media print{.retry{break-inside:avoid;font-size:8pt;margin:7pt 0}.retry div{padding-left:6pt}.retry b{font-size:13pt}}
</style>
