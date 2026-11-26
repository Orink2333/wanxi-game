<?xml version='1.0' encoding='utf-8'?>
<map version="1.0.1">
  <node TEXT="晚熙 · 九幕玩法与制作脑图" ID="root">
    <node TEXT="第一幕 · 林晚独自生活" ID="act1" POSITION="right">
      <node TEXT="事件">
        <node TEXT="林晚在自己的画室整理一天的工作，建立独处时的生活节奏。" />
      </node>
      <node TEXT="情绪目标">
        <node TEXT="让玩家先认识她的习惯与创作欲，而不是把独居等同于失败。" />
      </node>
      <node TEXT="玩家操作">
        <node TEXT="点击观察物件，拖放三件工具到工作区，点亮台灯并留下第一张小画。" />
      </node>
      <node TEXT="完成条件">
        <node TEXT="三件物品归位且玩家主动收起画稿。" />
      </node>
      <node TEXT="美术">
        <node TEXT="画室远景、独处人物、画笔 / 颜料 / 笔筒、便签、灯光层" />
      </node>
      <node TEXT="存档">
        <node TEXT="habitObject；firstSketch" />
      </node>
      <node TEXT="三小节：观察房间 → 整理工作区 → 完成一笔">
        <node TEXT="A01-S01 · 晨光落在空画室">
          <node TEXT="操作：滚轮进入；点击台灯" />
          <node TEXT="完成条件：灯光回应，不因等待扣分" />
        </node>
        <node TEXT="A01-S02 · 林晚坐在画桌前">
          <node TEXT="操作：点击便签查看当天安排" />
          <node TEXT="完成条件：便签放大；关闭后可继续" />
        </node>
        <node TEXT="A01-S03 · 画具散在桌面">
          <node TEXT="操作：拖动笔、胶带和笔筒到轮廓位" />
          <node TEXT="完成条件：正确区域吸附；误放归位" />
        </node>
        <node TEXT="A01-S04 · 一张未完成的小画">
          <node TEXT="操作：拖动或逐次点击完成两笔" />
          <node TEXT="完成条件：每笔显现；提供一键完成替代" />
        </node>
        <node TEXT="A01-S05 · 林晚看向窗外">
          <node TEXT="操作：滚轮推进，物件保留原位置" />
          <node TEXT="完成条件：人物与窗景分层慢移" />
        </node>
        <node TEXT="A01-S06 · 收起画稿，听见敲门">
          <node TEXT="操作：点击收起；主动进入下一幕" />
          <node TEXT="完成条件：保存画稿与习惯，不做表现评分" />
        </node>
      </node>
    </node>
    <node TEXT="第二幕 · 相遇" ID="act2" POSITION="left">
      <node TEXT="事件">
        <node TEXT="林晚拆画材快递时，夏熙送来误投到隔壁的一盒画笔。两人在门口自我介绍、握手。" />
      </node>
      <node TEXT="情绪目标">
        <node TEXT="用递物和让出空间表现初次靠近，握手由明确的回应触发。" />
      </node>
      <node TEXT="玩家操作">
        <node TEXT="拆封三段胶带、掀箱盖、查看画笔、选择握手回应；拖拽都提供点击替代。" />
      </node>
      <node TEXT="完成条件">
        <node TEXT="画笔收妥且双方完成介绍。" />
      </node>
      <node TEXT="美术">
        <node TEXT="玄关远景、开箱道具、画笔盒、初见人物、交接与握手手部" />
      </node>
      <node TEXT="存档">
        <node TEXT="priorAffection；metXia" />
      </node>
      <node TEXT="三小节：打开快递 → 门口相遇 → 回应与收纳">
        <node TEXT="A02-S01 · 画材包裹放在桌边">
          <node TEXT="操作：点击包裹观察" />
          <node TEXT="完成条件：箱体轻抬，显示三段胶带提示" />
        </node>
        <node TEXT="A02-S02 · 近景拆胶带、开箱">
          <node TEXT="操作：拖过胶带或点三次；点箱盖" />
          <node TEXT="完成条件：三段完成后开箱，失误可重试" />
        </node>
        <node TEXT="A02-S03 · 门口出现夏熙">
          <node TEXT="操作：点击门铃回应；滚轮看门口" />
          <node TEXT="完成条件：切到双人站位，门框在中景" />
        </node>
        <node TEXT="A02-S04 · 夏熙递回一盒画笔">
          <node TEXT="操作：拖动木盒到林晚手边" />
          <node TEXT="完成条件：木盒吸附到手边；不考拖动速度" />
        </node>
        <node TEXT="A02-S05 · 第一次握手">
          <node TEXT="操作：点击回应后轻合两只手" />
          <node TEXT="完成条件：短暂停顿与微笑；随时可先收手" />
        </node>
        <node TEXT="A02-S06 · 收好画笔，留出一把椅子">
          <node TEXT="操作：选择邀请坐一会儿或礼貌道别" />
          <node TEXT="完成条件：两种回应均过幕；仅邀请记录明确好感前置" />
        </node>
      </node>
    </node>
    <node TEXT="第三幕 · 升温" ID="act3" POSITION="right">
      <node TEXT="事件">
        <node TEXT="一起进花店买花。玩家从八种花中挑选主花，与夏熙共同完成一束花。" />
      </node>
      <node TEXT="情绪目标">
        <node TEXT="花的选择改变表达方式和反应强弱，不决定关系输赢，不在本幕自动确认恋人关系。" />
      </node>
      <node TEXT="玩家操作">
        <node TEXT="滚轮看分镜；点击拿起、放回或确认主花；拖动与旋转花枝、切换包装并确认。" />
      </node>
      <node TEXT="完成条件">
        <node TEXT="主花已确认、花束编排已确认，读完离店与沙发结尾。" />
      </node>
      <node TEXT="美术">
        <node TEXT="现有花店分层、八种花枝、配材、包装纸、花束快照、选择界面" />
      </node>
      <node TEXT="存档">
        <node TEXT="flowerChoice；xiaFlower；arrangement；wrapOptions" />
      </node>
      <node TEXT="三小节：进店与试探 → 挑选与确认 → 编排与离店">
        <node TEXT="A03-S01 · 家中空花瓶引出买花">
          <node TEXT="操作：滚轮进入" />
          <node TEXT="完成条件：短暂停留后允许下一镜" />
        </node>
        <node TEXT="A03-S02 · 抵达花店门口">
          <node TEXT="操作：滚轮推进" />
          <node TEXT="完成条件：保持双人站位与前后景差速" />
        </node>
        <node TEXT="A03-S03 · 店员询问两人关系">
          <node TEXT="操作：点击查看关系图像气泡" />
          <node TEXT="完成条件：看完后可继续，不弹评分" />
        </node>
        <node TEXT="A03-S04 · 夏熙玩笑与林晚停顿">
          <node TEXT="操作：点击回应手形" />
          <node TEXT="完成条件：先出现停顿，再显露另一表情图" />
        </node>
        <node TEXT="A03-S05 · 两人分别浏览">
          <node TEXT="操作：滚轮推进" />
          <node TEXT="完成条件：夏熙选花已由前文标记锁定" />
        </node>
        <node TEXT="A03-S06 · 两排八种花">
          <node TEXT="操作：点击花枝查看；可多次放回" />
          <node TEXT="完成条件：同一时刻只拿起一种主花" />
        </node>
        <node TEXT="A03-S07 · 花在手中与含义联想">
          <node TEXT="操作：选择放回或明确确认" />
          <node TEXT="完成条件：确认前不得越过；放回不扣分" />
        </node>
        <node TEXT="A03-S08 · 共同编排和包装">
          <node TEXT="操作：拖动、旋转；添加或移除配材；点勾确认" />
          <node TEXT="完成条件：撤回与重置有效；实际花束数据保留" />
        </node>
        <node TEXT="A03-S09 · 结账包装完成">
          <node TEXT="操作：滚轮观察花束" />
          <node TEXT="完成条件：显示上一镜实际选择，不能换成默认花束" />
        </node>
        <node TEXT="A03-S10 · 离店并肩交谈">
          <node TEXT="操作：滚轮推进" />
          <node TEXT="完成条件：持花手与花束同层，背景慢移" />
        </node>
        <node TEXT="A03-S11 · 回家坐在沙发上">
          <node TEXT="操作：停留后点完成" />
          <node TEXT="完成条件：结束本幕，不增加旧版插瓶步骤" />
        </node>
      </node>
    </node>
    <node TEXT="第四幕 · 相恋" ID="act4" POSITION="left">
      <node TEXT="事件">
        <node TEXT="两人在黄昏天台交换一张画着空椅子的明信片，并明确表达愿意开始交往。" />
      </node>
      <node TEXT="情绪目标">
        <node TEXT="关系确认由双方明确表达完成；前三幕的物件选择只改变细节。" />
      </node>
      <node TEXT="玩家操作">
        <node TEXT="查看明信片，选择回应方式，主动靠近并确认一次牵手。" />
      </node>
      <node TEXT="完成条件">
        <node TEXT="双方表达清楚且玩家点击确认继续。" />
      </node>
      <node TEXT="美术">
        <node TEXT="黄昏屋顶、靠近人物、明信片、信封、照片、牵手手部" />
      </node>
      <node TEXT="存档">
        <node TEXT="relationship=dating；postcardVariant" />
      </node>
      <node TEXT="三小节：读懂邀请 → 表达回应 → 共同确认">
        <node TEXT="A04-S01 · 天台上的两张空位">
          <node TEXT="操作：滚轮进入" />
          <node TEXT="完成条件：暖光与远景先到，人物随后进入" />
        </node>
        <node TEXT="A04-S02 · 夏熙递出明信片">
          <node TEXT="操作：点击展开卡片" />
          <node TEXT="完成条件：镜头只放大卡片，不重排人物" />
        </node>
        <node TEXT="A04-S03 · 林晚留下自己的笔迹">
          <node TEXT="操作：选择画一个座位或递出相片" />
          <node TEXT="完成条件：两个表达变体均能清楚回应" />
        </node>
        <node TEXT="A04-S04 · 两人面对彼此停顿">
          <node TEXT="操作：点击主动回应" />
          <node TEXT="完成条件：出现双方肯定表情，保留呼吸停顿" />
        </node>
        <node TEXT="A04-S05 · 确认牵手">
          <node TEXT="操作：点击双方手掌靠近；可撤回重试" />
          <node TEXT="完成条件：主动确认后才记录交往状态" />
        </node>
        <node TEXT="A04-S06 · 把明信片夹进画本">
          <node TEXT="操作：拖动或点击收好" />
          <node TEXT="完成条件：镜头停在并肩的背影式构图" />
        </node>
      </node>
    </node>
    <node TEXT="第五幕 · 甜蜜日常" ID="act5" POSITION="right">
      <node TEXT="事件">
        <node TEXT="两人逐渐共享早餐、桌面与一周安排，也保留彼此的个人习惯。" />
      </node>
      <node TEXT="情绪目标">
        <node TEXT="共享空间不要求把个人物件全部让给对方。" />
      </node>
      <node TEXT="玩家操作">
        <node TEXT="摆放餐具、依次完成备餐动作，在日历上挑一个共同空闲时段。" />
      </node>
      <node TEXT="完成条件">
        <node TEXT="早餐摆好且共同活动被双方确认。" />
      </node>
      <node TEXT="美术">
        <node TEXT="共同厨房、日常人物、餐具、食物、茶杯、周计划卡" />
      </node>
      <node TEXT="存档">
        <node TEXT="sharedPlan；homeLayout" />
      </node>
      <node TEXT="三小节：一起准备 → 交换照顾 → 安排一周">
        <node TEXT="A05-S01 · 两人开始准备早餐">
          <node TEXT="操作：滚轮进入" />
          <node TEXT="完成条件：原来单人的物件旁出现第二只杯子" />
        </node>
        <node TEXT="A05-S02 · 各自摆放杯子和餐垫">
          <node TEXT="操作：拖到自己选的位置" />
          <node TEXT="完成条件：允许不对称摆放，保存布局" />
        </node>
        <node TEXT="A05-S03 · 一人备菜，一人照看锅">
          <node TEXT="操作：顺序点击或拖动物件" />
          <node TEXT="完成条件：动作依次接上，无计时扣分" />
        </node>
        <node TEXT="A05-S04 · 递给对方一杯热茶">
          <node TEXT="操作：点击递出并接受" />
          <node TEXT="完成条件：两套衣袖作为手部身份提示" />
        </node>
        <node TEXT="A05-S05 · 共同看一周日历">
          <node TEXT="操作：把一次散步放进双方空闲区" />
          <node TEXT="完成条件：个人创作时间仍保留" />
        </node>
        <node TEXT="A05-S06 · 桌面留下两人的痕迹">
          <node TEXT="操作：主动点完成" />
          <node TEXT="完成条件：共同生活布局与安排进入后文" />
        </node>
      </node>
    </node>
    <node TEXT="第六幕 · 矛盾" ID="act6" POSITION="left">
      <node TEXT="事件">
        <node TEXT="创作截稿与约好的见面撞在一起，双方开始发现彼此的节奏并不总能同步。" />
      </node>
      <node TEXT="情绪目标">
        <node TEXT="矛盾来自具体需求冲突，不把某一个人写成单方面的坏人。" />
      </node>
      <node TEXT="玩家操作">
        <node TEXT="排列日程卡，识别冲突，明确调整一个可移动安排，再查看未说出口的感受。" />
      </node>
      <node TEXT="完成条件">
        <node TEXT="玩家说明调整了什么，并主动确认本次沟通暂未解决全部感受。" />
      </node>
      <node TEXT="美术">
        <node TEXT="雨夜工作室、疲惫人物、两张日程卡、需求图标、凉茶" />
      </node>
      <node TEXT="存档">
        <node TEXT="scheduleChoice；unspokenNeed" />
      </node>
      <node TEXT="三小节：发现冲突 → 尝试调整 → 留下未解之处">
        <node TEXT="A06-S01 · 雨夜画桌与等待中的手机">
          <node TEXT="操作：点击查看两张日程卡" />
          <node TEXT="完成条件：任务和约会同时出现" />
        </node>
        <node TEXT="A06-S02 · 日历上两个固定时间重叠">
          <node TEXT="操作：拖动日程卡尝试安排" />
          <node TEXT="完成条件：冲突位置有温和边框，不显示失败" />
        </node>
        <node TEXT="A06-S03 · 无法同时答应两件事">
          <node TEXT="操作：查看哪些安排可移动" />
          <node TEXT="完成条件：固定事项锁定，可移动卡有手柄" />
        </node>
        <node TEXT="A06-S04 · 提出一个具体调整">
          <node TEXT="操作：选择推迟见面或缩短非必要事项" />
          <node TEXT="完成条件：两项都有代价，没有完美解" />
        </node>
        <node TEXT="A06-S05 · 消息发送后仍有停顿">
          <node TEXT="操作：点击查看双方需求图标" />
          <node TEXT="完成条件：需求被记录，不立即变成和解动画" />
        </node>
        <node TEXT="A06-S06 · 一杯茶逐渐凉了">
          <node TEXT="操作：主动继续" />
          <node TEXT="完成条件：音乐收去一层，带入下一幕" />
        </node>
      </node>
    </node>
    <node TEXT="第七幕 · 争吵" ID="act7" POSITION="right">
      <node TEXT="事件">
        <node TEXT="累积的误解在一次谈话中爆发，两人先停止争辩，再决定分开一段时间。" />
      </node>
      <node TEXT="情绪目标">
        <node TEXT="不以点击速度奖励伤害，不设置争赢对方的分数。" />
      </node>
      <node TEXT="玩家操作">
        <node TEXT="从倾听、说明需求、请求暂停三种行动中组织谈话；整理各自的物件。" />
      </node>
      <node TEXT="完成条件">
        <node TEXT="双方停止升级冲突，确认暂时分开与各自带走的物件。" />
      </node>
      <node TEXT="美术">
        <node TEXT="分离客厅、侧身人物、感受卡、画本、钥匙、收纳盒" />
      </node>
      <node TEXT="存档">
        <node TEXT="relationship=apart；boundaryNeed" />
      </node>
      <node TEXT="三小节：情绪升高 → 说清边界 → 暂时分开">
        <node TEXT="A07-S01 · 房间里两张椅子拉开距离">
          <node TEXT="操作：滚轮进入" />
          <node TEXT="完成条件：人物留出空间，画面不抖动闪烁" />
        </node>
        <node TEXT="A07-S02 · 双方尝试说明发生的事">
          <node TEXT="操作：点击查看各自感受卡" />
          <node TEXT="完成条件：不要求选一个被判定正确的人" />
        </node>
        <node TEXT="A07-S03 · 选择一次倾听或说明需求">
          <node TEXT="操作：选择图标后看完整反馈" />
          <node TEXT="完成条件：每个行动都完整播放，不能连点刷进度" />
        </node>
        <node TEXT="A07-S04 · 其中一人提出暂停">
          <node TEXT="操作：点击暂停谈话的明确回应" />
          <node TEXT="完成条件：情绪退下来后才进入整理阶段" />
        </node>
        <node TEXT="A07-S05 · 分开整理画本与钥匙">
          <node TEXT="操作：把各自物件放入对应盒子" />
          <node TEXT="完成条件：点选替代拖动；允许撤回检查" />
        </node>
        <node TEXT="A07-S06 · 门口最后一次停顿">
          <node TEXT="操作：点击确认暂时分开" />
          <node TEXT="完成条件：记录边界与状态，不播放胜负结算" />
        </node>
      </node>
    </node>
    <node TEXT="第八幕 · 独自成长" ID="act8" POSITION="left">
      <node TEXT="事件">
        <node TEXT="林晚重新整理创作节奏，完成自己的作品，并准备一次小型展览。" />
      </node>
      <node TEXT="情绪目标">
        <node TEXT="成长有独立目标，不以是否重新被喜欢来衡量。" />
      </node>
      <node TEXT="玩家操作">
        <node TEXT="恢复工作区，完成简短绘画步骤，从三幅作品中安排展陈，选择是否送出邀请。" />
      </node>
      <node TEXT="完成条件">
        <node TEXT="三幅作品布置好且林晚主动打开画室门。" />
      </node>
      <node TEXT="美术">
        <node TEXT="晨光画室、创作人物、三幅自作品、展位、邀请卡" />
      </node>
      <node TEXT="存档">
        <node TEXT="portfolioOrder；sentInvite；selfWorks" />
      </node>
      <node TEXT="三小节：重新开始 → 完成作品 → 走向展览">
        <node TEXT="A08-S01 · 熟悉的画桌重新见到日光">
          <node TEXT="操作：点击摆回常用工具" />
          <node TEXT="完成条件：呼应第一幕，但保留新的生活痕迹" />
        </node>
        <node TEXT="A08-S02 · 拿起第一张未完成的画">
          <node TEXT="操作：选择继续完成的部分" />
          <node TEXT="完成条件：不要求复制正确图案" />
        </node>
        <node TEXT="A08-S03 · 完成自己的三幅作品">
          <node TEXT="操作：点击或拖过画笔完成两笔" />
          <node TEXT="完成条件：可选择快速完成，不打分" />
        </node>
        <node TEXT="A08-S04 · 把作品放入三个展位">
          <node TEXT="操作：拖动或点选顺序" />
          <node TEXT="完成条件：三种位置均有效，保存真实顺序" />
        </node>
        <node TEXT="A08-S05 · 决定是否寄出邀请">
          <node TEXT="操作：明确选择寄出或保留" />
          <node TEXT="完成条件：两种选择都能完成成长主线" />
        </node>
        <node TEXT="A08-S06 · 林晚带着作品走出门">
          <node TEXT="操作：主动点继续" />
          <node TEXT="完成条件：若未寄邀请，后文通过公开展讯交代来访" />
        </node>
      </node>
    </node>
    <node TEXT="第九幕 · 重逢" ID="act9" POSITION="right">
      <node TEXT="事件">
        <node TEXT="夏熙来到林晚的小型展览，两人重新谈起彼此现在的生活，再决定往后的相处方式。" />
      </node>
      <node TEXT="情绪目标">
        <node TEXT="重逢是已确定的事件，是否重新交往由明确选择决定。" />
      </node>
      <node TEXT="玩家操作">
        <node TEXT="展示第八幕真实排好的作品，翻看旧物，选择继续了解或先做朋友。" />
      </node>
      <node TEXT="完成条件">
        <node TEXT="选定相处方向并主动合上留言册。" />
      </node>
      <node TEXT="美术">
        <node TEXT="画展空间、重逢人物、旧画笔盒、前幕作品、留言册" />
      </node>
      <node TEXT="存档">
        <node TEXT="endingChoice；relationship=reconnect或friends" />
      </node>
      <node TEXT="三小节：重新见面 → 回望与认识 → 选择以后">
        <node TEXT="A09-S01 · 画展入口的傍晚">
          <node TEXT="操作：滚轮进入" />
          <node TEXT="完成条件：展位使用第八幕真实作品和顺序" />
        </node>
        <node TEXT="A09-S02 · 夏熙出现在门口">
          <node TEXT="操作：点击回应来访" />
          <node TEXT="完成条件：依是否寄邀请改变一个图像细节" />
        </node>
        <node TEXT="A09-S03 · 两人谈起现在的生活">
          <node TEXT="操作：点击查看近况画格" />
          <node TEXT="完成条件：人物平等站立，保留短暂停顿" />
        </node>
        <node TEXT="A09-S04 · 旧画笔盒再次出现">
          <node TEXT="操作：点击打开并查看旧画稿" />
          <node TEXT="完成条件：呼应第二幕，物件不自动证明复合" />
        </node>
        <node TEXT="A09-S05 · 明确决定下一步">
          <node TEXT="操作：选择继续了解或先做朋友" />
          <node TEXT="完成条件：两条结尾同样完整，不设优劣评级" />
        </node>
        <node TEXT="A09-S06 · 共同在留言册留下痕迹">
          <node TEXT="操作：点击完成并合上本子" />
          <node TEXT="完成条件：保存结尾，可从章节选择重看" />
        </node>
      </node>
    </node>
  </node>
</map>