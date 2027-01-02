# 远程部署准备与本机使用

## 本机

双击 TrainingPlatform/Start.cmd，浏览器打开 http://127.0.0.1:5186 。Unity 主菜单 → 设置 → 恢复本机 → 完成。原有员工、任务和视频目录沿用本机数据。服务器地址保存在本机 PlayerPrefs。切换前退出员工账号，等待提交结束。每个远程地址使用独立的待同步目录，重新登录原服务器的原账号可继续提交。

## 准备发布包

在仓库根目录通过 PowerShell 7 运行，需 Node.js 22.12 或更高版本和 .NET 10 SDK。先关闭本机后台，输出路径使用新的空闲目录。

```powershell
./TrainingPlatform/Deploy/publish.ps1 -Output G:/publish/pingge11
```

发布目录包含网页、九段标准演示、课程目录、建表脚本、跨平台 DLL 和部署配置。整目录传至服务器。账号和密码由服务器单独生成。

## 在专用 Linux 主机首次安装

1. 使用新主机，准备域名并将 DNS 指向主机。开放 TCP 80、443，保留管理用 SSH，数据库和 API 端口仅供本机使用。安装 ASP.NET Core 10 Runtime、MySQL、Caddy、curl 和 OpenSSL。使用 systemd 的 mysql 和 caddy 服务，确保 /usr/bin/dotnet 可运行，MySQL 允许 root 通过本地套接字建库。服务端与数据库使用上海时区，MySQL 设置 bind-address 为 127.0.0.1。
2. 安装脚本会替换默认 Caddyfile 并保留一份备份，仅用于独立新主机。在发布目录执行以下命令，把示例域名换成实际域名。

```bash
sudo bash install.sh training.example.com
curl -fsS https://training.example.com/api/health
```

3. 健康检查返回 status 为 ok 表示数据库可查询。Caddy 管理 HTTPS，转发至 127.0.0.1:5186。应用仅接受配置域名和 HTTPS 转发标记。管理员账号为 admin，初始密码保存在仅 root 可读的 /etc/pingge.env 的 PINGGE_INITIAL 中。通过私密终端读取，首次登录后创建演示员工。
4. 数据库 pingge 和 /var/lib/pingge/videos 需随主机持久保存。更新应用时先停止 pingge 服务，备份数据库和视频目录，替换 /opt/pingge 的应用文件并沿用原权限，再启动服务。安装中断时先检查 sudo journalctl -u pingge -u caddy，确认已创建的数据库和配置后再继续。
5. Unity 主菜单 → 设置 → 服务器地址，填网页首页的 HTTPS 地址，例如 https://training.example.com ，点保存地址和完成，再登录。地址只填域名，客户端自动追加 /api/。网页和 Unity 需使用同一服务上的账号。实拍视频在网页通过服务器管理，Unity 实拍仍使用本机视频库，跨设备实拍播放另行接入。

## 联调检查

在第二台电脑用管理员网页创建任务，员工在 Unity 登录、完成考核，再回网页核对成绩与操作记录。重启 pingge 后复查档案，网页发往 Unity 的临时选择需要重新发送。测试时只使用演示数据。当前阶段已验证本机沙盒、模拟代理转发标记和发布包，Linux 首次安装、证书申请及跨设备访问需在实际主机上验证。
