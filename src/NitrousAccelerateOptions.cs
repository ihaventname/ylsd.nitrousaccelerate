using BepInEx;
using Menu.Remix.MixedUI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

//配置菜单


namespace NitrousAccelerate
{
    enum AccelerateSound { Sound1, Sound2 , Sound3, None}
    enum Effect { 方形粒子, 烟雾}
    internal class NitrousAccelerateOptions : OptionInterface
    {
        public static NitrousAccelerateOptions Instence;

        public readonly Configurable<int> accelerateForce;
        public readonly Configurable<Color> accelerateColor;
        public readonly Configurable<bool> isConsumeFood;
        public readonly Configurable<float> rockChance;
        public readonly Configurable<Surprise> surpriseClass;
        public readonly Configurable<AccelerateSound> accelerateSound;
        public readonly Configurable<float> volume;
        
        public readonly Configurable<Effect> effect;
        public readonly Configurable<bool> isRainbow;

        #region 拉屎功能：吃屎眩晕时长配置
        public readonly Configurable<int> poopStun;
        #endregion

        public NitrousAccelerateOptions(BaseUnityPlugin plugin)
        {
            Instence = this;

            accelerateForce = config.Bind("AccelerateForce", defaultValue: 15,new ConfigAcceptableRange<int>(0,30));
            accelerateColor = config.Bind("AccelerateColor", defaultValue: Color.green);
            isConsumeFood = config.Bind("IsConsumeFood", defaultValue: false);
            rockChance = config.Bind("RockChance", defaultValue: 0.5f, new ConfigAcceptableRange<float>(0, 1f));
            surpriseClass = config.Bind("SurpriseClass", defaultValue: Surprise.石头);
            accelerateSound = config.Bind("AccelerateSound",defaultValue: AccelerateSound.Sound1);
            volume = config.Bind("AccelerateVolume", defaultValue: 1.0f, new ConfigAcceptableRange<float>(0f, 1f));

            effect = config.Bind("effect", defaultValue: Effect.方形粒子);
            isRainbow = config.Bind("isRainbow", defaultValue:false);

            #region 拉屎功能：吃屎眩晕时长配置
            // 单位是帧，40 帧 = 1 秒，默认 120 帧 = 3 秒
            poopStun = config.Bind("PoopStun", defaultValue: 120, new ConfigAcceptableRange<int>(0, 400));
            #endregion
        }

        public override void Initialize()
        {
            base.Initialize();

            OpTab mainTab = new OpTab(this, "基本");
            OpTab effectTap = new OpTab(this, "特效");
            Tabs = new OpTab[] { mainTab ,effectTap };

            // 雨世界的 UI 坐标系：左下角是 (0,0)，右上角大概是 (600, 600)
            // 每行：标签在上（中文(English)），控件在下。
            // 枚举下拉框是向下展开的（约 5 候选 + 输入框 ≈ 150 单位高），
            // 所以右列只放两个下拉框，并且都留出下方的空带；
            // 眩晕时长和消耗饱食度挪到左列，夹在音效音量与喷气颜色之间。
            UIelement[] uiElements = new UIelement[]
            {
                // 标题
                new OpLabel(new Vector2(10f, 570f), new Vector2(560f, 30f), "氮气加速设置(Nitrous Accelerate)", bigText: true),

                // 左列 1：喷气力度
                new OpLabel(10f, 525f, "喷气力度(Boost Force)"),
                new OpSlider(accelerateForce, new Vector2(10f, 488f), 300),

                // 右列 1：惊喜种类（下方整条空带给展开的下拉框）
                new OpLabel(340f, 525f, "惊喜种类(Surprise Type)"),
                new OpResourceSelector(surpriseClass, new Vector2(340f, 488f), 200),

                // 左列 2：惊喜概率
                new OpLabel(10f, 445f, "惊喜概率(Surprise Chance)"),
                new OpFloatSlider(rockChance, new Vector2(10f, 408f), 300, 2),

                // 左列 3：音效音量
                new OpLabel(10f, 365f, "音效音量(Volume)"),
                new OpFloatSlider(volume, new Vector2(10f, 328f), 300, 2),

                #region 拉屎功能：吃屎眩晕时长（从特效页移过来，夹在音量与颜色之间）
                new OpLabel(10f, 303f, "吃屎眩晕(Stun Duration)"),
                new OpSlider(poopStun, new Vector2(10f, 266f), 300),
                #endregion

                // 左列 4：喷气消耗饱食度
                new OpCheckBox(isConsumeFood, 10f, 226f),
                new OpLabel(45f, 227f, "喷气消耗饱食度(Food Cost)"),

                // 左列 5：喷气颜色
                new OpLabel(10f, 200f, "喷气颜色(Boost Color)"),
                new OpColorPicker(accelerateColor, new Vector2(10f, 50f)),

                // 右列 2：喷气音效（同样是下拉框，下方到面板底部全部留空）
                new OpLabel(340f, 300f, "喷气音效(Boost Sound)"),
                new OpResourceSelector(accelerateSound, new Vector2(340f, 263f), 200),
            };

            UIelement[] effElements = new UIelement[]
            {
                new OpLabel(new Vector2(10f, 570f), new Vector2(560f, 30f), "喷气效果(Jet Effect)", bigText: true),

                new OpLabel(10f, 505f, "特效种类(Effect Type)"),
                new OpResourceSelector(effect, new Vector2(10f, 468f), 240),

                new OpCheckBox(isRainbow, 10f, 410f),
                new OpLabel(45f, 411f, "彩虹屁(Rainbow)"),
            };

            mainTab.AddItems(uiElements);
            effectTap.AddItems(effElements);
        }
    }
}
