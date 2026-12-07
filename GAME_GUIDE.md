# 军师八阵图：运行与关卡制作

## 运行

打开 `Assets/BootScene.unity`，点击 Play。首页显示当前关卡，可开始或继续布阵，也可进入每日推演或查看玩法说明。通过一关后点击“下一关”继续。
从 MainScene 直接点击 Play 也会先回到 BootScene，完成原 Core 框架和对象池初始化。

已实现核心矩形规则、教学、撤回/撤销、三级提示、暂停、重试、星级结算、逐关解锁与本地恢复。
所有军阵均为完整矩形：每阵一道将令，面积与数字相同，最后覆盖全部可用格。
所有棋盘格都需要覆盖。操练关仅使用基础规则；协同关还要求每支弓阵与任意步阵或枪阵共边，角接不算，一支护卫可保护多个弓阵。骑兵不能充当护卫。拒马、山石禁区和固定格的兵种、形状、面积限制仍不启用。
数字 1 支持单格军阵。拖出棋盘后松手只取消；多指输入只跟随发起框选的手指。
第 11、26、43、56 关和每日推演各有一道 `?` 将令。用棋盘总格数减去其余将令的格数即可推算。布对后显示格数，撤回后恢复问号。

战斗中棋盘下方保留提示和布阵反馈，暂停和撤销位于顶部。暂停菜单提供重开和设置。拖选时显示一整块半透明预览，布对后合成一张带兵种立绘的军阵卡片。长教学文字可以滚动。
窗口失焦会暂停，返回后点击继续。撤回、取消和教学步骤不扣错，撤销不返还已使用的容错和提示。
局部合法但会造成后续无解的军阵不会被扣错，可以撤回重排。

## 编辑关卡

打开菜单 **Tools → 军师八阵图 → 关卡编辑器**，快捷键 **Ctrl+Shift+L**。
也可以双击任意 LevelConfig 资源直接打开画板。

正式 120 关和自编关卡资源位于：

`Assets/_LikeShikaku/Content/Campaign/Levels/`

关卡顺序由同目录上一级的 `LevelDatabase.asset` 管理，列表顺序就是闯关顺序。
前六关为基础操作与矩形推理操练。第 7～14 关依次引入中军、两翼、纵深、环护、交错、雁行、合围、连营八种布局；第 15～20 关使用转向变阵和多弓阵接应。阵名描述布局意图，不要求唯一固定答案；求解器接受所有满足覆盖和护卫的划分。八种布局是游戏化设计，不代表历史阵法复原。

### 制作步骤

1. 新建关卡，保存到 Assets 内。新关卡会使用一个可解模板并生成新的唯一 ID。
2. 设置行列数（1～32），点击“应用尺寸”。顶部选择 10×10、12×12、16×16、20×20 或 32×32 后点“新建大关卡”，可创建独立可解模板。模板用于继续制作，不改写已有题库。缩小棋盘会移除范围外的配置，支持 Undo。
3. 将令笔刷：设置数字与兵种，点击或拖动格子放置。要隐藏格数，填好实际数字后勾选“显示为 ?”。
4. 选择笔刷读取将令数据到左侧；擦除笔刷清理格子。绘制支持 Ctrl+Z / Ctrl+Y。
5. 点击“检查配置与解的数量”，区分配置错误、无解、唯一解、多解或超出搜索预算。
6. 勾选“显示参考划分”检查一个可行解，保存资源。
7. 点击“从 BootScene 试玩本关”。这次只加载当前关卡，不消耗或覆盖正式玩家进度。
8. 完成后退出 Play，点击“加入正式关卡列表”。也可在 LevelDatabase Inspector 中调整顺序。

大棋盘画板支持横向、纵向滚动；通过“画板格子大小”调整缩放。运行时相机按棋盘尺寸和窗口比例适配。

坐标统一为左上角 `(0,0)`，position.x 为行，position.y 为列。
基础检查包括数字之和等于可用格数，但这不代表有解，制作后仍应运行求解检查。
兵种由矩形唯一的将令决定。关卡信息中的“阵法主题”用于说明和结算；“弓阵护卫”开关决定是否启用军阵间协同。自行绘制将令时须重新检查可解性。

### 教学

画板左侧展开“教学步骤”。每步配置文案、动作（部署、撤回、指定违规）、可选目标格及期望错误类型。
教学按操作语义推进，不依赖屏幕坐标。玩家已提前满足后续部署步骤时会跳过已完成内容。
合法完成整个棋盘会直接通关，不会被可选教学阻碍。

## 美术与字体

继续使用原 Block Prefab、MapRoot、Camera、CellLayer 和 Core.PoolManager。
BattleSettings 资源已配置提供的四兵种、阵旗、地形、孔明立绘和校场背景副本。
源素材目录不变；新素材位于 `Assets/_LikeShikaku/Art/KingdomFormation/`。

界面与棋盘共用 `Content/Campaign/StaticGameFont.asset`，通过静态 TMP 字形图集显示。原始 `NewFont.ttf` 留作编辑器烘焙源。新增正式关卡文案或修改 Prefab 文字后，运行 `Tools → 军师八阵图 → 重新烘焙静态字体`，再重建 Addressables。
数字和规则标记高于士兵。改变地块图片不会改变规则。

默认兵种颜色：步兵蓝、枪兵绿、弓兵橙、骑兵紫。将令文字、旗帜、已部署阵地底色和边框共享兵种配色；军阵内士兵使用轻微染色，保留原图细节。预览、错误和提示保留专用反馈颜色。可在 BattleSettings 的“兵种配色”中调整四种颜色，编辑器同步使用该配置。兵种文字和图标继续保留。
缺失资源时可执行“检查并补齐游戏资源”。该工具只补缺失引用和首次题库，不覆盖已编辑关卡。

## 脚本结构与风格

- MainGameInstance：原启动入口和玩家基础数据；不依赖未完成的 TT SDK。
- MainSceneGameMode：题库、关卡切换和生命周期，仍由原 World.Tick 驱动。
- BattleManager：组织输入、Model、Simulation、表现、存档和通知。
- ShikakuModel：唯一对局状态，包含布局、容错、历史、教学、暂停和胜负。
- ShikakuSimulation：原按下/拖动/松手流程，不承担显示。
- ShikakuRules：实际提交、恢复和求解共用同一套判定。
- ShikakuSolver：候选矩形与精确覆盖搜索，能区分无解和搜索未完成。
- ShikakuController / Cell：沿用对象池格子与世界坐标表现。
- BattleHUD：首页、说明、暂停、战斗操作和结算。
- LevelConfig / LevelDatabase：可编辑关卡和正式顺序。
- Editor：画板、资源补齐、校验和构建菜单。

新增私有字段采用 m_，枚举采用 E_，四空格缩进、独立大括号、中文职责注释，保持与现有工程一致。
根目录 .editorconfig 保留这些约定。没有更换原 Core 框架或修改原组件 GUID。

## 存档

抖音宿主通过 `TT.LoadSaving<UserData>("LikeShikaku")` 和 `TT.Save(nowUserData, "LikeShikaku")` 读写存档。UserData 同时保存金币、侧栏领奖记录、闯关和每日进度。Unity 编辑器与普通环境使用本地 PlayerPrefs。已有旧进度可从原存档键迁移。
旧独立演示存档只作为首次兼容读取；规则指纹已升级并包含阵法主题与护卫开关，规则变更后不恢复旧局面，保留已有通关与星级记录。
编辑器单关试玩和自动场景检查使用临时内存进度，不写正式存档。
当前是本地存档，不包含广告、付费、云同步或排行榜。

## 验证与构建

菜单“运行场景冒烟检查”会检查画板绘制/撤销/保存，并从 BootScene 进入后逐关完成题库。
需要先退出 Play 并保存场景。结果写到 `Temp/ShikakuValidation.json`，运行截图位于 Temp。
检查完成后会退出 Play 并恢复原场景，不会覆盖正式进度。

离线规则回归：

~~~powershell
dotnet run --project Tools/GameVerification/CoreRegression.csproj --configuration Release
~~~

Unity API 编译检查：

~~~powershell
dotnet build Tools/GameVerification/UnityIntegrationCompile.csproj --configuration Release
dotnet build Tools/GameVerification/UnityIntegrationCompile.csproj --configuration Release -p:PlayerCheck=true
~~~

工具使用本机 .NET 10 和 Unity 2022.3.62f3 程序集，无额外 NuGet 依赖。
切换机器后调整项目中的 UnityProjectRoot / UnityEditorRoot。

实际发布可执行“构建当前平台游玩版”，工具会先构建原框架所需的 Addressables 内容，再构建玩家程序。
目标平台必须在 Unity Hub 安装对应模块。WebGL 构建结果需要通过 HTTP 服务打开。
发布验证结果以 Docs/ReleaseAudit.json、Docs/LocalBuild.json 和本轮验证说明为准；本地 Unity 构建不等同于抖音转换包或真机认证。

## 后续扩展

难度优先通过数字因数组合、将令位置和矩形之间的相互牵制设计。护卫关系为整盘协同目标，不预设哪一支护卫保护哪一支弓阵。约束会减少合法解，是否更有趣或更难仍需试玩验证。
协同只在完整解和通关时检查。中间可缺少护卫；全盘覆盖但缺护卫时保持可编辑，不扣错。求解器及三级提示只使用最终满足协同的解。存档可以恢复待调整的完整棋盘。青色连线只显示已经成立的护卫关系。
正式内容制作可以继续增加章节、关卡和新的美术与音效反馈；大棋盘的提示搜索可改为分帧或后台快照任务。
平台登录、广告和云存档应接在服务层，不应放进 Model 的规则判定中。


## 本轮完整游玩内容（2026-11-01）

正式题库包含原有 60 关与新增的第 61～120 关。新增关卡采用独立的 `campaign-61`～`campaign-120` ID，分为六章，最大棋盘为 11×12。旧进度可继续。原有 `training-21.asset`（10×10 自编阵图）可从关卡编辑器打开和试玩。

章节每十关一页：初入校场、八阵入门、变阵演武、山河推演、诸军相援、军师会试。额外内容显示为自编阵图。新增关卡包含基础矩形推演、弓阵护卫和三次容错会试；不会恢复已移除的禁区、拒马与特殊格规则。关卡通过可解性检查，多解也可合法通关；难度仍建议结合玩家试玩持续调整。

每日推演从首页进入，以本机日期生成 7×7 棋盘。它使用 UserData 中独立的每日进度字段，支持重试、恢复与结算；返回主界面会恢复闯关局面。跨日开启会生成新题，已经打开的旧题可以继续完成。没有联网奖励、排行榜或服务器日期依赖。

反馈包含部队部署弹跳、旗帜轻摆、部署飞散粒子、成阵金色粒子、错误格轻震、进度条过渡、按钮按压、菜单淡入与星级逐颗揭晓。粒子最多 72 条并复用，不创建碰撞体。声音包含点击、部署、撤军、错误、提示、成功、失败七类音效及一段循环音乐，由 `Tools/GameContent/GenerateAudio.py` 合成，没有引入第三方音频。首页和暂停界面可分别开关音乐、音效，或开启减少动画。

`GameAudio` 只在第一次交互后启动音乐，切后台停止音效并暂停音乐。正式 Player 不在后台继续运行。重试增加确认，Escape 可关闭浮层或暂停。主菜单遮罩覆盖整屏，内容依安全区布局，长说明支持滚动。

## 本体发布检查与平台接入

`Tools → 军师八阵图 → 发布前检查（不含平台SDK）` 检查正式列表、重复 ID、配置、可解性、整盘通关、四兵种素材、中文字体、八个声音资源和启动场景顺序，生成 `Docs/ReleaseAudit.json`。普通 BuildPipeline 构建也会执行该检查，问题关卡不会静默进入构建。

`Tools → 军师八阵图 → 构建本地验证包（不含平台SDK）` 在 `Builds/LocalReview/<当前平台>/` 生成普通 Unity 验证包，先构建 Addressables，再构建 Player，输出 `Docs/LocalBuild.json`。WebGL 结果必须通过 HTTP 服务访问，不是抖音小游戏包。

按照你的要求，这次不安装或调用抖音 SDK，不配置 AppID，也不上传和提审。你接 SDK 时可使用以下边界：

- 生命周期：让平台隐藏/显示回调调用 `BattleManager.OpenMenu()` 并暂停/恢复音频；恢复后由玩家继续布阵。
- 云进度：在 `ShikakuProgressStore` 外围同步本地进度，沿用关卡 ID、版本和规则指纹，避免直接改 Model。
- 广告或分享：接在界面和服务层。三级提示现在可以直接使用，不包含“看完广告”占位承诺。
- 音频：可通过 `GameAudio` 接平台音频恢复；设置统一由 `GamePreferences` 管理。
- 提交平台前：仍需完成你所用 SDK 的转换与构建、手机触屏/切后台测试、冷启动与包体/内存性能测试，以及平台账号和提审配置。

## 内容制作和后续拓展

正式题库已经烘焙为 LevelConfig，玩家进入闯关不会重新生成题库。开发者仍可双击资源进入原画板，修改、求解、Undo、试玩和保存。`ShikakuCampaign.Content.cs` 是新增内容和每日题构造来源，不应在每帧调用。新增教学分别放在第 21、31、51 关承接新章节。

后续可以用关卡完成率和平均重试数调整排列；增加精编的章节压轴题、章节地图插画、兵种逐帧动画或主题音乐；需要在线每日赛时，再以服务器日期与题目版本替换本机日期。建议把平台数据与规则层继续分开。


本地 WebGL 查看命令（先完成构建）：

~~~powershell
python Tools/GameContent/ServeReview.py
~~~

随后打开 `http://127.0.0.1:8765`。服务只监听本机，支持 Unity 输出的 Brotli/Gzip 文件；按 Ctrl+C 停止服务。该工具不会上传工程。

不限错关卡仍会记录教学结束后的实际提交失误，用于星级结算；没有失败上限。教学中的尝试、预览、取消和撤回不计失误。旧进度与旧存档继续兼容。


普通 WebGL 使用 `Assets/WebGLTemplates/KingdomFormation/index.html`：桌面居中竖屏、窄屏自动适应、无页面滚动条，包含加载进度和失败重试。Canvas 根据实际尺寸渲染，像素比上限 2；保留网页安全区。它服务于普通 WebGL 验证，你接入抖音转换工具时可使用相应平台模板。

本地验证菜单会临时使用 Gzip 缩短压缩等待，构建结束恢复项目原有压缩设置；正式“构建当前平台游玩版”沿用项目配置。实际构建结果和尺寸见 `Docs/LocalBuild.json`。

## UI Prefab 与 Addressables

战斗界面由 BattleScreenID 注册，BattleScreen 绑定对局数据，UIManager 将其打开在 Window 层。双击 Content/MainScene/BattlePart/Prefabs/BattleHUD.prefab，在 Prefab Mode 展开 SafeArea 和 Home、Pause、Result、Help、Settings、Confirm 子节点。编辑时可临时启用要查看的页面，完成后将弹层恢复为默认关闭。可调整布局、图片、字体、颜色、固定文案、按钮外观和页面动画组件。脚本按页面内的节点名称查找要绑定的组件，移动节点时请保留绑定节点名称与组件类型。战斗背景由 BattleSettings 的 Battle Backdrop Sprite 指定，渲染在棋盘后方。

题库位于 Content/Campaign。MainScene 组的 Shikaku/LevelDatabase 引用关卡，关卡作为其依赖一起打包。Audio 组管理 Shikaku/Audio/ 下的各音频地址。棋盘字体由 BattleSettings 引用。修改题库后按原构建流程重建 Addressables 内容。

## 加载页与侧栏轮播

加载页底部的 `HealthTitle`、`HealthAdvice` 和 `Copyright` 是预制体中的 TMP 文本。健康游戏忠告已填写，著作权人和认证号可直接编辑 `Copyright` 的 Text Input。修改后重新烘焙静态字体并重建 Addressables。

`Content/MainScene/BattlePart/Prefabs/UILoading.prefab` 使用原 UIManager 的 Loading 层并缓存，切换场景时保留显示。MainGameInstance 打开和关闭加载页，MainSceneGameMode 按题库、音频、界面和对局初始化阶段报告进度。百分比表示初始化阶段完成情况，不是下载字节进度。布局、背景、孔明立绘、标题、提示和进度条均在预制体编辑。Unity 运行环境尚未启动前的平台首屏由抖音加载配置负责。

`UISideBar.prefab` 的 `Parchment/Viewport/Content/Guide` 挂载 GuideImagePlay。`m_pages` 为四个轮播页面的 CanvasGroup，`m_captions` 为对应说明，`m_interval` 为每页停留秒数，`m_fadeDuration` 为过渡秒数。默认自动循环，也可点击图片切换，暂停游戏时仍会播放，每次打开重置到第一页。减少动态效果开启时直接切换页面。前两步采用参考工程的操作截图，后两步采用可编辑 UI 展示本游戏的侧栏入口示意。可直接修改 Step1–Step4 的子节点，或替换成自己的抖音真机截图。平台最终入口样式以真机为准。

这两个预制体随现有 MainScene/Prefabs Addressables 目录打包，图片通过预制体依赖收集，不使用 Resources。修改后重建 Addressables。新增中文文案后执行 `Tools/军师八阵图/重新烘焙静态字体`。`补齐加载界面与侧栏轮播` 菜单只补齐缺失资源，保留已有页面的编辑。
