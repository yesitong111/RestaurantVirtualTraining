# 实拍教学接入与复测

[打印拍摄单](Filming.pdf) · [修改拍摄单](Filming.html) · [导入和管理操作](../../../TrainingPlatform/README.md#门店实拍教学)

2027-01-01 更新 · 本轮只安排三条实拍，详见上方一页拍摄单。以下记录为初版验证历史。

本批次扩展原播放器和本机管理工作台，不变更 Blender 模型、动画、Unity 场景、员工数据表或评分规则。课程目录直接读取项目 [Lessons.json](../../../Assets/Resources/Procedure/Lessons.json)，视频按课程标识关联。未导入真实拍摄资料。测试画面为 FFmpeg 生成的图案和测试音，与课程内容无关。脚本、页面和拍摄建议由 AI 辅助编写。

## 2026-12-29 联调记录（UTC+8）

1. 18:27 前后，在沙盒执行 Start.ps1 -Sandbox，Vue 生产构建、.NET 10 Release 编译和原有 Smoke.ps1 通过。Node 的四项报表测试通过。Vite 提示既有看板分包大于 500 kB，实拍界面按需载入。
2. 18:29 起，通过 Edge 实测选择课程、导入、命名和在播放器取 3 秒、7 秒两个步骤。确认网页能发布、定位至第三步、切换 1.5 倍速。18:36 再次跑通员工查看、空课提示、管理员下架和删除。两次运行均使用独立沙盒账号，测试片已清除。
3. 18:34，VideoSmoke.ps1 验证未登录和非管理员权限、错误文件、非法课程、版本冲突、步骤越界顺序、只展示已发布版本、分段读取、发布替换、下架和删除。使用沙盒的单独测试课程，未修改正式数据库。
4. Unity 6000.4.9f1 的 KitchenFullWorkflow_IntegrationPrototype 播放模式下，早期视频解码出现首帧停滞和音频缓冲溢出。关闭自动跳帧后，18:33 至 18:35 复测了原有 Verify.cs、TaskCheck.cs 和实拍交互。最终控制台当前错误数为 0。测试用 H.264 样片出现过 Windows 解码提示。未打包独立客户端，未验证实际手机文件。

## 实测读数

- 测试视频长 12 秒，640 × 360，30 帧/秒，含一条原声。开始后读到第 24 帧，动画旁白停止。0.5 倍从 3 秒章节播放，暂停时两次读取均为第 115 帧。2 倍播放至第 359 帧，进度条到 12 秒并提示再次观看。回放、0.75 倍、1 倍和 1.5 倍均见帧推进。
- 从暂停中的动画切到实拍，再切回，进度仍为 7.45 秒。拖动实拍到 5.25 秒，解码画面在第 157 帧。无实拍的课程继续播放动画。点击进入练习到 FrontService，返回主菜单后预览相机销毁。
- 原演示 10 组动画、50 条语音、30 个步骤跳转和 10 次器具交互通过。模拟多页任务打开备汤演示后回到原任务，未创建考核尝试。

## 复测

仅在沙盒运行以下命令。可先使用 FFmpeg 在临时目录生成测试样片，不将视频提交到仓库。

~~~powershell
$sample = Join-Path $env:TEMP 'training-test.mp4'
ffmpeg -f lavfi -i "testsrc2=duration=12:size=640x360:rate=30" -f lavfi -i "sine=frequency=300:duration=12" -c:v libx264 -profile:v baseline -pix_fmt yuv420p -c:a aac $sample
# 第一窗口保持沙盒运行
pwsh -File TrainingPlatform/Start.ps1 -Sandbox
# 第二窗口设定相同的 $sample 路径
pwsh -File TrainingPlatform/VideoSmoke.ps1 -Sample $sample
~~~

用沙盒管理员导入样片并发布，另用员工账号查看。Unity 测试进程的 PINGGE_VIDEO_ROOT 指向沙盒的 Videos 目录，正式使用不需要设置。按上述读数复测并恢复环境变量。最后下架、删除样片，停止沙盒。

服务端检查 MP4 结构、视频编码标识、片长与大小，完整解码由浏览器和 Unity 完成。建议正式拍摄前先用同一部手机导出一小段，在两端确认画面、方向、原声与章节。
