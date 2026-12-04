using BepInEx.Logging;
using Menu.Remix.MixedUI;
using Menu.Remix.MixedUI.ValueTypes;
using UnityEngine;
using RWCustom;
using System.Globalization;
using System.Text.RegularExpressions;


namespace DomesticSlugcat
{
    public class DomesticSlugcatConfig : OptionInterface
    {
        public static DomesticSlugcatConfig? Instance { get; private set; }
        private readonly ManualLogSource Logger;

        public DomesticSlugcatConfig()
        {
            var boolRange = new ConfigAcceptableRange<bool>(false,true);
            isAIApplyToPlayer1 = this.config.Bind<bool>("isAIApplyToPlayer1",false,boolRange);
            isAIApplyToPlayer2 = this.config.Bind<bool>("isAIApplyToPlayer2",true,boolRange);
            isAIApplyToPlayer3 = this.config.Bind<bool>("isAIApplyToPlayer3",false,boolRange);
            isAIApplyToPlayer4 = this.config.Bind<bool>("isAIApplyToPlayer4",false,boolRange);

            var idPlayerRange = new ConfigAcceptableRange<int>(0,9999);
            idPlayer1 = this.config.Bind<int>("idPlayer1", 0, idPlayerRange);
            idPlayer2 = this.config.Bind<int>("idPlayer2", 1, idPlayerRange);
            idPlayer3 = this.config.Bind<int>("idPlayer3", 2, idPlayerRange);
            idPlayer4 = this.config.Bind<int>("idPlayer4", 3, idPlayerRange);

            isJollyDifficultyLockedToEASYWhileSleep = this.config.Bind<bool>("isJollyDifficultyLockedToEASYWhileSleep", true, boolRange);
            isControlAllowedDuringObservation = this.config.Bind<bool>("isControlAllowedDuringObservation", true, boolRange);
            
            Instance = this;
        }
        public readonly Configurable<bool> isAIApplyToPlayer1;
        public readonly Configurable<int> idPlayer1;
        public readonly Configurable<bool> isAIApplyToPlayer2;
        public readonly Configurable<int> idPlayer2;
        public readonly Configurable<bool> isAIApplyToPlayer3;
        public readonly Configurable<int> idPlayer3;
        public readonly Configurable<bool> isAIApplyToPlayer4;
        public readonly Configurable<int> idPlayer4;
        
        public readonly Configurable<bool> isJollyDifficultyLockedToEASYWhileSleep;
        public readonly Configurable<bool> isControlAllowedDuringObservation;
        private bool isChinese => Custom.rainWorld.options.language == InGameTranslator.LanguageID.Chinese;



        private UIelement[] UIArrPlayerOptions;
        
        // Initialize 是真实的函数，它会被游戏调用 OnDestory、Awake、Update则不存在，因为它不是MonoBehaviour
        public override void Initialize()
        {
            OpTab opTab = new OpTab(this, isChinese ? "通用设置" : "Options");
            this.Tabs = new[]
            {
                opTab
            };
            OpCheckBox opCheckBox2 = new OpCheckBox(isAIApplyToPlayer2, new Vector2(55f, 465f));
            OpCheckBox opCheckBox3 = new OpCheckBox(isAIApplyToPlayer3, new Vector2(255f, 465f));
            OpCheckBox opCheckBox4 = new OpCheckBox(isAIApplyToPlayer4, new Vector2(455f, 465f));

            OpTextBox opTextBox2 = new OpTextBox(idPlayer2, new Vector2( 55f, 430f), 46f);
            opTextBox2.OnValueChanged += (ui, nv, ov) => {string s = idPlayer2.Value.ToString(CultureInfo.InvariantCulture);if (!Regex.IsMatch(ui.value, @"^[0-9]{1,4}$")) ui.value = s;};
            opTextBox2.maxLength = 4;
            OpTextBox opTextBox3 = new OpTextBox(idPlayer3, new Vector2( 255f, 430f), 46f);
            opTextBox3.OnValueChanged += (ui, nv, ov) => {string s = idPlayer3.Value.ToString(CultureInfo.InvariantCulture);if (!Regex.IsMatch(ui.value, @"^[0-9]{1,4}$")) ui.value = s;};
            opTextBox3.maxLength = 4;
            OpTextBox opTextBox4 = new OpTextBox(idPlayer4, new Vector2( 455f, 430f), 46f);
            opTextBox4.OnValueChanged += (ui, nv, ov) => {string s = idPlayer4.Value.ToString(CultureInfo.InvariantCulture);if (!Regex.IsMatch(ui.value, @"^[0-9]{1,4}$")) ui.value = s;};
            opTextBox4.maxLength = 4;

            UIArrPlayerOptions = new UIelement[]
            {
                new OpLabel( 35f, 550f, isChinese ? "通用设置" : "Options", bigText: true),
                new OpLabel( 55f, 500f, isChinese ? "玩家 2" : "Player2", false),
                new OpLabel(255f, 500f, isChinese ? "玩家 3" : "Player3", false),
                new OpLabel(455f, 500f, isChinese ? "玩家 4" : "Player4", false),
                opCheckBox2,
                opCheckBox3,
                opCheckBox4,
                new OpLabel(95f, 468f, "AI", false),
                new OpLabel(295f, 468f, "AI", false),
                new OpLabel(495f, 468f, "AI", false),
                opTextBox2,
                opTextBox3,
                opTextBox4,
                new OpLabel(115f, 433f, "ID", false),
                new OpLabel(315f, 433f, "ID", false),
                new OpLabel(515f, 433f, "ID", false),
                new OpCheckBox(isJollyDifficultyLockedToEASYWhileSleep, new Vector2( 55f, 395f)),
                new OpLabel(95f, 398f, isChinese ? "雨眠时临时无视惬意合作难度(雨眠后立即还原)" : "Temporarily ignore the difficulty of cooperative play during Rain Naps", false),
                new OpCheckBox(isControlAllowedDuringObservation, new Vector2( 55f, 360f)),
                new OpLabel(95f, 363f, isChinese ? "允许观察时控制猫崽(在猫崽输入流中嵌入你的输入)" : "Allow controlling them while observing the SlugNPC", false),
            };
            opTab.AddItems(UIArrPlayerOptions);
        }
    }
}