## TABBalance UI v1.3.5

图形化配置程序（独立 exe，不需要放进游戏目录）。

### 本次更新
- **双语界面**：中文 / English，跟随系统语言或手动切换
- 英文界面截图与英文使用说明（USER_GUIDE.txt / first-run-as-administrator.txt）
- 随包附带英文配置模板 TABBalance.en.cfg

### 主要功能
- 594 条规则可视化编辑：滑块按档位吸附（生命 10、造价 5），金色 = 与原版不同
- 4 套官方预设 + 自建预设；导入 / 导出 .cfg，导入前比对规则数
- 改完【写入游戏】直接写回游戏目录的 TABBalance.cfg
- 便携模式：exe 放进游戏根目录可直接读写同目录 cfg
- 【设置】→【安装 / 更新模组】写 dll 并注入启动项

### 安装
下载 `TabBalanceUI_v1.3.5.zip`，解压到任意位置，双击 `TabBalanceUI.exe`。
首次运行自动查找游戏目录；找不到就【设置】→【浏览…】指到游戏根目录。

源码在仓库的 `ui/` 目录。
