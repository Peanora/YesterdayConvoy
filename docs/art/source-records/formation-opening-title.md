# 《昨日圆车》开场标题来源

2026-11-28，用户确认接入项目外生成预览。运行纹理逐字节保留确认稿，分辨率为 1672 × 941，SHA-256 为 3AC9B1F2777CDD35B720C4FFD7C513A66C1C5A78D869D0D93499595E7C738BE3。[开场底图](../../../Assets/Art/UI/Title/Resources/UI/Title/formation-opening.png)

字形和暖金亮边以用户提供的「昨日圆车」缩略图为直接参考。先前也对照《明日方舟》国服登录实录 01:08 的粗竖、斜细横和尖收笔。接入图为生成素材，未打包参考缩略图、原版字标、角色画面或原客户端资产。[国服登录实录 01:08](https://www.bilibili.com/video/BV1Tu4y1Z7K2/?t=68)

## 2026-11-28 深蓝难度选择与属性加点

用户选择了深蓝科技稿。界面按照 16:9 确认稿接入，借鉴《卫戍协议：规程》难度选择的棋盘展示、锁档和递减列表，以及《货币战争》难度列表的连续纵向滚动、蓝色选中条与投资卡的图标分组。本作使用同源石谷、自己的五项训练、三条守军读数和现有存档。 [《卫戍协议：规程》00:46–00:54](https://www.bilibili.com/video/BV1VfWH61E6B/?t=46) · [《货币战争》00:38–00:49](https://www.bilibili.com/video/BV1ta1uBHEyn/?t=38) · [投资卡 00:33–00:43](https://www.bilibili.com/video/BV1NYS3BPEZ7/?p=18&t=33)

- 开始页棋盘底图来自《昨日圆车》同源石谷独立 Player 开场画面第 060 帧，保留原地形的来源和权利状态。初版 `a025d841` 使用确认稿的 647×250 无控件裁片，SHA-256 为 `085a50834b170a6bc51cac0012eadc77da3d0ebd6f493d25c8db3635b831bf7b`。 [同源石谷来源](formation-canyon.md)
- 火力、体魄、防护、救护、复归图标使用项目素材库的 crossed-swords、heart-inside、checked-shield、health-normal、stopwatch。作者为 Lorc 和 sbed，来源 Game-icons.net，采用 CC BY 3.0。已缩放、排入透明图集并在界面着色。 [运行图集](../../../Assets/Art/UI/Title/Resources/UI/Title/formation-start-icons.png) · [图标署名与链接](../CREDITS.md)

## 2026-11-28 加宽难度轮盘

按最新确认稿调整左右占比，重取同一棋盘展示在 1120×630 看稿中的内部区域 `[43,604) × [146,396)`。现役贴图为 561×250，SHA-256 为 `94f7ad4afb8f062cfa129cbf4009172f7ee6cf36b89a5f9f51fcac5d98f6fba2`。加宽档位栏、上下渐隐和行缩放由 Unity 绘制，滚动参照上节两处实录，具体快甩惯性按确认稿实现。 [运行贴图](../../../Assets/Art/UI/Title/Resources/UI/Title/formation-start-board.png)

## 2026-11-28 难度轮盘音效

用户试听后选择 A「机械卡点」。运行 WAV 与项目外确认稿 `2026-11-28_难度轮盘音效-v1/A-mechanical.wav` 逐字节一致，48 kHz 单声道 16 位 PCM，38 毫秒，SHA-256 为 `35B1933F8A3E3F4D3673C15378B9BBC33F461B5D1C27910789F6BDE1A1DA9235`。由滤波噪声、振荡器与包络合成，未采样第三方录音。Unity 保留原采样率和 PCM，以二维音效播放。 [运行 WAV](../../../Assets/Audio/SFX/Resources/formation-difficulty-tick.wav)
