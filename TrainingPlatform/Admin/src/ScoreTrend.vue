<script setup>
import {onMounted,onBeforeUnmount,ref,watch} from 'vue'
import {init,use} from 'echarts/core'
import {LineChart} from 'echarts/charts'
import {GridComponent,TooltipComponent,AriaComponent,DataZoomComponent} from 'echarts/components'
import {SVGRenderer} from 'echarts/renderers'
use([LineChart,GridComponent,TooltipComponent,AriaComponent,DataZoomComponent,SVGRenderer])

const props=defineProps(['points','individual'])
const el=ref(null)
let chart,observer
function draw(){
  const data=props.points
  const zoom=data.length>20
  const label=i=>props.individual?'第 '+(i+1)+' 次':data[i]?.date.slice(5)
  const defs=[['theory','理论','#176952','circle'],['practice','实操','#bf662f','diamond']]
  chart.setOption({
    aria:{enabled:true},
    animation:!document.documentElement.classList.contains('still'),animationDuration:300,
    textStyle:{fontFamily:'Microsoft YaHei, sans-serif'},
    grid:{left:38,right:28,top:17,bottom:zoom?66:34},
    xAxis:{type:'category',data:data.map((_,i)=>i),axisTick:{show:false},axisLine:{show:false},
      axisLabel:{color:'#60766d',margin:16,formatter:value=>label(Number(value)),hideOverlap:true}},
    yAxis:{type:'value',min:0,max:100,interval:25,axisLabel:{color:'#60766d'},
      splitLine:{lineStyle:{color:'#e4ede8',type:'dashed'}}},
    dataZoom:zoom?[{type:'slider',bottom:0,height:19,startValue:data.length-20,endValue:data.length-1,
      showDetail:false,brushSelect:false,fillerColor:'#166f551c',borderColor:'#e0e9e4'}]:[],
    tooltip:{trigger:'axis',renderMode:'richText',confine:true,formatter:params=>{
      const row=data[params[0]?.dataIndex]
      if(!row)return ''
      if(props.individual)return [row.date,row.name,row.score+' 分 · '+(row.passed?'已通过':'待复训')].join('\n')
      return [row.date,...defs.filter(([key])=>row[key]!=null).map(([key,name])=>name+'  '+row[key]+' 分')].join('\n')
    }},
    series:defs.map(([key,name,color,symbol])=>({
      type:'line',name,symbol,symbolSize:symbol==='circle'?9:13,connectNulls:true,
      itemStyle:{color,borderColor:'#fff',borderWidth:1.5},lineStyle:{color,width:2.5},
      data:data.map(row=>props.individual?(row.kind===key?row.score:null):row[key])
    }))
  },true)
}
onMounted(()=>{
  chart=init(el.value,null,{renderer:'svg'})
  draw()
  observer=new ResizeObserver(()=>chart.resize())
  observer.observe(el.value)
})
watch(()=>[props.points,props.individual],draw)
onBeforeUnmount(()=>{observer?.disconnect();chart?.dispose()})
</script>
<template><div ref="el" class="trend"></div></template>
<style scoped>.trend{width:100%;height:226px;margin-top:12px}</style>
