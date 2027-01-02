<script setup>
import {ref,watchEffect} from 'vue'
import {ElDialog} from 'element-plus'
defineProps(['user'])
const panel=defineModel()
const large=ref(localStorage.getItem('pg.large')==='1')
const motion=ref(localStorage.getItem('pg.motion')==='1')
watchEffect(()=>{
  document.documentElement.classList.toggle('large',large.value)
  document.documentElement.classList.toggle('still',motion.value)
  localStorage.setItem('pg.large',large.value?'1':'0')
  localStorage.setItem('pg.motion',motion.value?'1':'0')
})
</script>
<template>
<el-dialog :model-value="!!panel" :title="panel" width="min(640px,94vw)" @close="panel=''">
  <div v-if="panel==='系统设置'" class="guide">
    <p v-if="user">{{user.name}} · {{user.username}} · {{user.role==='admin'?'管理员':'员工'}}</p>
    <h3>显示与操作</h3>
    <label><input type="checkbox" v-model="large"> 放大网页界面</label>
    <label><input type="checkbox" v-model="motion"> 减少网页动效</label>
    <p>自动保存在这台设备的浏览器中。不会改变 Unity 训练和评分规则。</p>
    <div class="actions"><button @click="large=motion=false">恢复默认</button><button class="primary" @click="panel=''">完成</button></div>
  </div>
  <div v-else class="guide">
    <h3>01　进入学习中心</h3>
    <p>使用管理员提供的员工账号登录。按“我的任务”中的要求开始，优先处理临近截止日和待复训项目。从课堂或实训目录自主练习会单独记档。</p>
    <h3>02　完成课堂与测验</h3>
    <p>阅读情景，查看标准动作，再确认操作结果。完成示范后逐题选择，可以返回修改。交卷后查看分数和解析，重新考核会保留原成绩。</p>
    <h3>03　连接三维实训</h3>
    <p>在本机启动 Unity 训练程序，或在集成场景进入 Play。在 Unity 设置中填入网页的服务器地址，使用同一员工账号登录，在网页发送任务，然后在 Unity 主菜单点“我的学习 → 网页实训 → 开始训练”。每次发送保留 15 分钟，重新发送会替换上一次选择。</p>
    <div class="keys"><span><kbd>W A S D</kbd> 移动</span><span><kbd>鼠标</kbd> 环顾</span><span><kbd>E</kbd> 交互</span><span><kbd>H</kbd> 引导</span><span><kbd>Esc</kbd> 暂停</span></div>
    <p>对准高亮目标操作。两项送餐考核从餐品备好开始计时，对单面板内继续计时。超时自动结算，主动退出记为中断。</p>
    <h3>04　复盘与管理</h3>
    <p>实训结束后回网页刷新学习档案。未同步时保持客户端运行，恢复服务并用同一账号返回主菜单。管理员可在管理工作台创建员工、分配课程和考核，再从培训看板查看需复训的人员。</p>
    <p>在“培训任务”选择“复训跟进”，进入员工档案。打开最近一条未通过的指定任务明细，填写复训指导和期限。员工在原任务内重新练习，前后两次成绩分别保留。</p>
    <p>管理员在培训看板按日期、岗位和员工筛选，点“培训报告与导出”查看汇总，或在员工行点“报告”。员工从“岗位评价”查看本人全部时间的结果。可下载 CSV 或在打印窗口选择保存为 PDF。</p>
  </div>
</el-dialog>
</template>
