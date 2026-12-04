using UnityEngine;
using MoreSlugcats;
using RWCustom;
using System.Reflection;
using System.Runtime.Serialization;
using MonoMod.RuntimeDetour;

namespace DomesticSlugcat
{
    public class DomesticSlugcatHandle
    {
        public bool isInited = false;
        // 惬意合作的玩家位次是连续的，不会出现_ac4不空而_ac3为空的情况
        private static RainWorldGame? _game => Custom.rainWorld.processManager.currentMainLoop as RainWorldGame;
        private bool HasMod(string id) => ModManager.ActiveMods.Any(m => m.id == id && m.enabled);   // 或 ModManager.GetMod(id)?.enabled == true
        public AbstractCreature? _ac1 => _game != null && _game.Players.Count > 0 ? _game?.Players[0] : null;
        public AbstractCreature? _ac2 => _game != null && _game.Players.Count > 1 ? _game?.Players[1] : null;
        public AbstractCreature? _ac3 => _game != null && _game.Players.Count > 2 ? _game?.Players[2] : null;
        public AbstractCreature? _ac4 => _game != null && _game.Players.Count > 3 ? _game?.Players[3] : null;
        private CreatureTemplate _creatureTemplate1;
        private CreatureTemplate _creatureTemplate2;
        private CreatureTemplate _creatureTemplate3;
        private CreatureTemplate _creatureTemplate4;
        private bool _templateFixed = true;
        private bool _isWarpPoint = false;
        private bool _blockCameraSwitch = false;
        // 替身变量 用于绕过 Grabability (obj as Player).SlugCatClass == MoreSlugcatsEnums.SlugcatStatsName.Slugpup 检测
        // 不能更改 SlugCatClass 一，是因为这代表职业 二，是因为强行改为Slugpup会卡死游戏
        private DataPearl _dataPearl = (DataPearl)FormatterServices.GetUninitializedObject(typeof(DataPearl)); 
        // 当前是否处于官方的Standard过场动画中？
        private bool _isOfficalInCutsceneStandard = false;
        // 当前是否处于本模组的Standard过场动画(镜头修复)中？
        private bool _isMineInCutsceneStandard = false;
        private CreatureTemplate _origCreatureTemplate;
        // 雨眠计数器，避免猫崽回舱立即关门
        private int _shelterDoorCloseCounter = -1;
        private PlayerInputReflactionController _playerInputReflactionController = new PlayerInputReflactionController();
        public bool isAIApplyToPlayer1 = false;
        public int idPlayer1 = 0;
        public bool isAIApplyToPlayer2 = true;
        public int idPlayer2 = 1;
        public bool isAIApplyToPlayer3 = false;
        public int idPlayer3 = 2;
        public bool isAIApplyToPlayer4 = false;
        public int idPlayer4 = 3;
        public bool isJollyDifficultyLockedToEASYWhileSleep;
        public bool isControlAllowedDuringObservation;
        public bool isGameOverModeActived = false;
        private static readonly List<Func<World, WorldCoordinate, RainWorldGame, AbstractPhysicalObject>> FoodMake =
            new List<Func<World, WorldCoordinate, RainWorldGame, AbstractPhysicalObject>>
            {
                (w,p,g) => new AbstractConsumable(w, AbstractPhysicalObject.AbstractObjectType.SlimeMold,   null, p, g.GetNewID(), -1, -1, null),
                (w,p,g) => new DangleFruit.AbstractDangleFruit(w, null, p, g.GetNewID(), -1, -1, false, null),
                (w,p,g) => new AbstractCreature(w, StaticWorld.GetCreatureTemplate(CreatureTemplate.Type.Fly), null, p, g.GetNewID()),
                (w,p,g) => new WaterNut.AbstractWaterNut(w, null, p, g.GetNewID(), -1, -1, null, true),
                (w,p,g) => new AbstractConsumable(w, AbstractPhysicalObject.AbstractObjectType.JellyFish,  null, p, g.GetNewID(), -1, -1, null),
                (w,p,g) => new EggBugEgg.AbstractBugEgg(w, null, p, g.GetNewID(), UnityEngine.Random.value),
                (w,p,g) => new AbstractPhysicalObject(w, AbstractPhysicalObject.AbstractObjectType.SSOracleSwarmer, null, p, g.GetNewID()),
                (w,p,g) => new AbstractConsumable(w, DLCSharedEnums.AbstractObjectType.GlowWeed,       null, p, g.GetNewID(), -1, -1, null),
                (w,p,g) => new LillyPuck.AbstractLillyPuck(w, null, p, g.GetNewID(), 3, -1, -1, null),
                (w,p,g) => new AbstractConsumable(w, DLCSharedEnums.AbstractObjectType.DandelionPeach, null, p, g.GetNewID(), -1, -1, null),
                (w,p,g) => new AbstractConsumable(w, DLCSharedEnums.AbstractObjectType.GooieDuck,      null, p, g.GetNewID(), -1, -1, null),
            };

        public void Clear()
        {
            isInited = false;
            _isMineInCutsceneStandard = false;
        }
        public void InitDomesticSlugcat()
        {
            if(isInited || !GameplayReady()) return;

            DomesticSlugcatConfig domesticSlugcatConfig = DomesticSlugcatConfig.Instance;
            if(domesticSlugcatConfig != null)
            {
                isAIApplyToPlayer1 = domesticSlugcatConfig.isAIApplyToPlayer1.Value;
                isAIApplyToPlayer2 = domesticSlugcatConfig.isAIApplyToPlayer2.Value;
                isAIApplyToPlayer3 = domesticSlugcatConfig.isAIApplyToPlayer3.Value;
                isAIApplyToPlayer4 = domesticSlugcatConfig.isAIApplyToPlayer4.Value;
                idPlayer1 = domesticSlugcatConfig.idPlayer1.Value;
                idPlayer2 = domesticSlugcatConfig.idPlayer2.Value;
                idPlayer3 = domesticSlugcatConfig.idPlayer3.Value;
                idPlayer4 = domesticSlugcatConfig.idPlayer4.Value;
                isJollyDifficultyLockedToEASYWhileSleep = domesticSlugcatConfig.isJollyDifficultyLockedToEASYWhileSleep.Value;
                isControlAllowedDuringObservation = domesticSlugcatConfig.isControlAllowedDuringObservation.Value;
            }
            if (isAIApplyToPlayer1 && _ac1 != null)
                InitDomesticSlugcatByNumber(_ac1, idPlayer1);
            if (isAIApplyToPlayer2 && _ac2 != null)
                InitDomesticSlugcatByNumber(_ac2, idPlayer2);
            if (isAIApplyToPlayer3 && _ac3 != null)
                InitDomesticSlugcatByNumber(_ac3, idPlayer3);
            if (isAIApplyToPlayer4 && _ac4 != null)
                InitDomesticSlugcatByNumber(_ac4, idPlayer4);
            
            isInited = true;
        }
        private void InitDomesticSlugcatByNumber(AbstractCreature ac,int id)
        {
            Player? p = ac.realizedCreature as Player; // 从1开始
            if(ac == null || p == null || p.room == null || !p.room.readyForAI || p.room.aimap == null) return;

            if(_origCreatureTemplate == null) _origCreatureTemplate = ac.creatureTemplate;

            // var g = ac.Room?.world.game; // 访问game的一种方式
            // 1) 先换模板
            // creatureTemplate.AI 变 true AbstractCreature.cs:833 的抽象目的地/路径维护才会跑
            // Player.isNPC 变 true Player.cs:1957-1966 → 相机/HUD 的 NPC 分支对齐
            ac.creatureTemplate = StaticWorld.GetCreatureTemplate(MoreSlugcatsEnums.CreatureTemplateType.SlugNPC);

            // 2) 再换性格
            ac.ID = new EntityID(-1,id);
            ac.personality = new AbstractCreature.Personality(ac.ID);

            // 3) 再建 state —— 顺序反了 socialMemory 仍然是 null（CreatureState.cs:35）
            int onlyPlayerNumber = -1;
            if (!isAIApplyToPlayer1)
                onlyPlayerNumber = 0;
            else if (!isAIApplyToPlayer2)
                onlyPlayerNumber = 1;
            else if (!isAIApplyToPlayer3)
                onlyPlayerNumber = 2;
            else if (!isAIApplyToPlayer4)
                onlyPlayerNumber = 3;

            int playerNumber = p.playerState != null ? p.playerState.playerNumber : 0;

            var st = new PlayerNPCState(ac, playerNumber);      // PlayerNPCState : PlayerState（PlayerNPCState.cs:7/27） 这一行只继承ac
            st.isPup = p.playerState != null && p.playerState.isPup; // 继承体型
            st.slugcatCharacter = p.playerState != null ? p.playerState.slugcatCharacter : p.SlugCatClass; // 继承名字(惬意合作 这个名字也决定相关样式 不继承样式会出问题)
            st.foodInStomach = 1; // 初始饱食度
            
            SocialMemory.Relationship orInitiateRelationship = st.socialMemory.GetOrInitiateRelationship(p.room.game.Players[onlyPlayerNumber == -1 ? 0 : onlyPlayerNumber].ID); // 初始化与玩家的关系，返回的是引用
            orInitiateRelationship.InfluenceLike(1f); // 因子(影响权重)
            orInitiateRelationship.InfluenceTempLike(1f); // 因子(影响权重)
            orInitiateRelationship.like = 1f; // 超过0.5就是朋友 like > 0.5 && tempLike > 0.5
            orInitiateRelationship.tempLike = 1f; // 超过0.5就是朋友  like > 0.5 && tempLike > 0.5
            
            ac.state = st;

            // 4) 抽象层：用 pup 专用的 SlugNPCAbstractAI（自带 isTamed/跟随/回巢；普通 AbstractCreatureAI 缺这些）
            ac.abstractAI = new SlugNPCAbstractAI(ac.world, ac);

            // 5) 具体 AI（ctor 里会自己写 abstractAI.RealAI = this，SlugNPCAI.cs:442）
            ac.abstractAI.RealAI = new SlugNPCAI(ac, ac.world);

            // 6) 补 realizedRoom（PathFinder.cs:797 → Reset(): realizedRoom = room） 没有这个会崩
            ac.abstractAI.RealAI.NewRoom(p.room);        // PathFinder.cs:797 → Reset(): realizedRoom = room（:808）
            
        }
        private delegate List<AbstractCreature> orig_getter_RainWorldGamePlayersToProgressOrWin(RainWorldGame self);
        private Hook hook_getter_RainWorldGamePlayersToProgressOrWin;
        public void DomesticSlugcatPatch()
        {
            // 切换线程时自动重置，包括：开始游戏、退出游戏、雨眠、切换界面...
            On.ProcessManager.RequestMainProcessSwitch_ProcessID += new On.ProcessManager.hook_RequestMainProcessSwitch_ProcessID((orig, self, ID) =>
            {
                orig.Invoke(self, ID);
                Clear();
            });
            // 初始化猫崽
            On.RainWorldGame.Update += new On.RainWorldGame.hook_Update((orig, self) =>
            {
                orig.Invoke(self);
                InitDomesticSlugcat();
            });
            // 修复‘猫崽把玩家当物品抓’
            On.MoreSlugcats.SlugNPCAI.CanGrabItem += new On.MoreSlugcats.SlugNPCAI.hook_CanGrabItem(SlugNPCAICanGrabItemPatch);
            // 修复‘抓崽困难’
            On.Player.CanIPickThisUp += new On.Player.hook_CanIPickThisUp(PlayerCanIPickThisUpPatch);
            // 修复‘相机对猫崽无效’
            On.RoomCamera.ChangeCameraToPlayer += new On.RoomCamera.hook_ChangeCameraToPlayer(RoomCameraChangeCameraToPlayerPatch);
            // 修复补丁‘相机对猫崽无效’导致的‘猫崽相机无法切回’
            On.RoomCamera.EnterCutsceneMode += new On.RoomCamera.hook_EnterCutsceneMode(RoomCameraEnterCutsceneModePatch);
            On.RoomCamera.ExitCutsceneMode += new On.RoomCamera.hook_ExitCutsceneMode(RoomCameraExitCutsceneModePatch);
            // 修复补丁‘相机对猫崽无效’导致的‘猫崽相机无法切回’ 输入层修复，避免‘过场动画’镜头时屏蔽玩家切换相机(仅本模组的‘过场动画’)
            // 修复‘玩家死亡后没法切换相机’
            On.Player.JollyUpdate += new On.Player.hook_JollyUpdate(PlayerJollyUpdatePatch);
            // 修复‘猫崽不能雨眠’ 修复‘被叼走不进入失败界面’ 修复‘BUG猫被危险抓取后RealAI置为null，但又意外活下来导致RealAI永久为null’
            On.Player.Update += new On.Player.hook_Update(PlayerUpdatePatch);
            // 修复‘真玩家因dangerGraspTime满六十死亡一定会进入GameOver，而无论是否有BUG猫存活’
            On.RainWorldGame.GameOver += new On.RainWorldGame.hook_GameOver(RainWorldGameGameOverPatch);
            // 修复‘雨眠后出现复制猫崽’
            On.RegionState.AdaptRegionStateToWorld += new On.RegionState.hook_AdaptRegionStateToWorld(RegionStateAdaptRegionStateToWorldPatch);
            // 修复‘死亡图标复活不活’
            On.JollyCoop.JollyHUD.JollyMeter.PlayerIcon.Update += new On.JollyCoop.JollyHUD.JollyMeter.PlayerIcon.hook_Update(PlayerIconUpdatePatch);
            // 修复‘观察猫崽时相机箭头变锁’
            On.JollyCoop.JollyHUD.JollyMeter.Update += new On.JollyCoop.JollyHUD.JollyMeter.hook_Update(JollyMeterUpdatePatch);
            // 修复‘官方相机只能在自己和下一位之间轮换’
            On.Player.TriggerCameraSwitch += new On.Player.hook_TriggerCameraSwitch(PlayerTriggerCameraSwitchPatch);
            // 修复‘猫崽过管道后概率变身’
            On.AbstractCreature.Realize += new On.AbstractCreature.hook_Realize(AbstractCreatureRealizePatch);
            // 双保险：任何路径重建 我们的猫崽 都不会丢职业
            On.Player.GetInitialSlugcatClass += new On.Player.hook_GetInitialSlugcatClass(PlayerGetInitialSlugcatClassPatch);
            // 修复‘猫崽死亡不回家不能雨眠’ 雨眠时暂时无视惬意合作难度
            var getter_RainWorldGamePlayersToProgressOrWin = typeof(RainWorldGame).GetProperty("PlayersToProgressOrWin",BindingFlags.Instance | BindingFlags.Public).GetGetMethod();
            hook_getter_RainWorldGamePlayersToProgressOrWin = new Hook(getter_RainWorldGamePlayersToProgressOrWin,(orig_getter_RainWorldGamePlayersToProgressOrWin orig,RainWorldGame self) =>
            {
                var jollyDifficulty = Custom.rainWorld.options.jollyDifficulty;
                if(isJollyDifficultyLockedToEASYWhileSleep) Custom.rainWorld.options.jollyDifficulty = Options.JollyDifficulty.EASY;
                var result = orig.Invoke(self);
                Custom.rainWorld.options.jollyDifficulty = jollyDifficulty;
                return result;
            });
            // 修复‘死亡不切相机’
            On.AbstractCreature.Die += new On.AbstractCreature.hook_Die(AbstractCreatureDiePatch);
            // 修复‘死亡不进入失败界面’
            On.Player.Die += new On.Player.hook_Die(PlayerDiePatch);
            // 增加‘玩家输入映射’允许玩家控制猫崽 修复‘输入映射不能覆盖地图’
            On.Player.checkInput += new On.Player.hook_checkInput(PlayercheckInputPatch);
            // 修复‘过业力门后镜头失控(猫崽模板被还原成玩家)’
            On.RegionGate.Update += new On.RegionGate.hook_Update(RegionGateUpdatePatch);
            // 修复‘观望者传送卡死游戏’ ‘传送后蛞蝓猫无限浮空’
            On.OverWorld.WorldLoaded += new On.OverWorld.hook_WorldLoaded(OverWorldWorldLoadedPatch);
            On.Room.ReadyForAI += new On.Room.hook_ReadyForAI(RoomReadyForAIPatch);
            // 避险‘阻止本模组在雨甸联机模式下启用’
            On.ProcessManager.RequestMainProcessSwitch_ProcessID += (orig, self, ID) =>
            {
                if (HasMod("henpemaz_rainmeadow") && ID?.value == "MeadowLobbyCreateMenu")
                {
                    self.ShowDialog(new Menu.DialogNotify(
                        Custom.rainWorld.options.language == InGameTranslator.LanguageID.Chinese ? "惬意猫崽 暂不支持联机，请禁用后再尝试" : "Domestic Slugcat Online mode is not supported at the moment. Please disable it and try again",
                        self, null));                      // DialogNotify(string, ProcessManager, Action) — Menu/DialogNotify.cs:24
                    return;                                 // ★ 不调 orig ⇒ 不进入创建界面
                }
                orig(self, ID);
            };
        }
        private static bool SlugNPCAICanGrabItemPatch(On.MoreSlugcats.SlugNPCAI.orig_CanGrabItem orig, MoreSlugcats.SlugNPCAI self, PhysicalObject obj)
        {
            return orig.Invoke(self,obj) && !(obj is Player player); // 不抓玩家
        }
        private bool PlayerCanIPickThisUpPatch(On.Player.orig_CanIPickThisUp orig, Player self, PhysicalObject obj)
        {
            Player? targetPlayer = obj as Player;
            // 抓猫崽时执行（仅本模组猫崽）因为本模组猫崽SlugCatClass不是Slugpup，导致原函数这段代码不会执行，此为修复补丁
            if(targetPlayer != null && self != targetPlayer && !(self.abstractCreature?.abstractAI?.RealAI is SlugNPCAI) && IsMineSlugNPC(targetPlayer.abstractCreature))
            {
                if (self.slugOnBack != null && self.slugOnBack.slugcat == obj)
                {
                    return false;
                }
                if (self.onBack == targetPlayer || targetPlayer.onBack != null)
                {
                    return false;
                }
                for (int num3 = 0; num3 < self.grabbedBy.Count; num3++)
                {
                    if (obj == self.grabbedBy[0].grabber)
                    {
                        return false;
                    }
                }
                for (int num4 = 0; num4 < 2; num4++)
                {
                    if (self.grasps[num4] != null && self.grasps[num4].grabbed is Player && self.grasps[num4].grabbed != obj)
                    {
                        return self.CanPutSlugToBack;
                    }
                }
                // 如果以上条件不成立，那么其余逻辑和虚拟神经元完全相同（为什么不直接用猫崽？原因是猫崽无法通过函数首行的Grabability检测）
                // 这里的相同，同时包括前面相同(不会提前返回)和后面相同(完全等效)
                return orig.Invoke(self,_dataPearl);
            }
            return orig.Invoke(self,obj);
        }
        private void RoomCameraChangeCameraToPlayerPatch(On.RoomCamera.orig_ChangeCameraToPlayer orig, RoomCamera self, AbstractCreature cameraTarget)
        {
            if(cameraTarget.state.dead) return;
            
            if(cameraTarget.abstractAI?.RealAI is SlugNPCAI && IsMineSlugNPC(cameraTarget))
            {   
                _isMineInCutsceneStandard = true;
                self.EnterCutsceneMode(cameraTarget,RoomCamera.CameraCutsceneType.Standard);
            }
            else if(_isMineInCutsceneStandard)
            {
                self.ExitCutsceneMode();
            }
            orig.Invoke(self,cameraTarget);
        }
        private void RoomCameraEnterCutsceneModePatch(On.RoomCamera.orig_EnterCutsceneMode orig, RoomCamera self, AbstractCreature cutscenePlayer, RoomCamera.CameraCutsceneType type)
        {
            if(IsMineSlugNPC(cutscenePlayer))
            {
                orig.Invoke(self,cutscenePlayer,type);
                return;
            }
            
            _isOfficalInCutsceneStandard = type == RoomCamera.CameraCutsceneType.Standard;
            orig.Invoke(self,cutscenePlayer,type);
        }
        private void RoomCameraExitCutsceneModePatch(On.RoomCamera.orig_ExitCutsceneMode orig, RoomCamera self)
        {            
            // ExitCutsceneMode 后相机一定回归，因此必须全部置否，否则标记和真实状态会不一致
            _isMineInCutsceneStandard = false;
            _isOfficalInCutsceneStandard = false;
            orig.Invoke(self);
        }
        private void PlayerJollyUpdatePatch(On.Player.orig_JollyUpdate orig, Player self, bool eu)
        {
            orig.Invoke(self,eu);
            // 下列代码的正常运转与其他Patch高度耦合，能用就别乱动
            // 要点
            // 1. JollyUpdate 内部第一行会排除isNPC，但此hook中的代码不会
            // 2. 无论是否NPC，本函数检测到mp键时都无条件更改cameraSwitchDelay
            // 3. 当且只当玩家一阵亡时，执行TriggerCameraSwitch 但现在似乎有漏洞，如果TriggerCameraSwitch内部排除玩家一未阵亡的情况，还是会被TriggerCameraSwitch
            // 不要动checkinput的mp保留、不要动TriggerCameraSwitch的IsMineSlugNPC和_ac1排除、不要动下面的if，总之全不要动
            // 我也不知道这些东西到底是怎么工作的，但它可以避免一些意料之外的情况（比如，玩家三死后，玩家一按mp会切换两次镜头，这被TriggerCameraSwitch的IsMineSlugNPC和_ac1排除挡住了）
            
            int cameraSwitchDelay = (int)typeof(Player).GetField("cameraSwitchDelay",BindingFlags.NonPublic | BindingFlags.Instance).GetValue(self);
            
            if((_ac1 == null || _ac1.state.dead) && ModManager.CoopAvailable && self.isNPC && IsMineSlugNPC(self.abstractCreature) && _isMineInCutsceneStandard && !_isOfficalInCutsceneStandard && self.abstractCreature == self.abstractCreature.world.game.cameras[0].cutscenePlayer && cameraSwitchDelay >= 0)
            {
                typeof(Player).GetField("cameraSwitchDelay",BindingFlags.NonPublic | BindingFlags.Instance).SetValue(self,cameraSwitchDelay - 1);
                if(cameraSwitchDelay == 0)
                {
                    self.TriggerCameraSwitch();
			        typeof(Player).GetField("cameraSwitchDelay",BindingFlags.NonPublic | BindingFlags.Instance).SetValue(self,-1);
                }
            }

            // 原：!self.room.world.game.cameras[0].InCutscene
            // 现：(!self.room.world.game.cameras[0].InCutscene || (_isMineInCutsceneStandard && !_isOfficalInCutsceneStandard))
            // 仅在_isMineInCutsceneStandard为真并且_isOfficalInCutsceneStandard为假时豁免InCutscene非空的情况(即过场动画非空 相机补丁利用了过场动画)
            if (!self.input[0].mp && self.input[1].mp && cameraSwitchDelay == -1 && (!self.room.world.game.cameras[0].InCutscene || (_isMineInCutsceneStandard && !_isOfficalInCutsceneStandard)) && self.room.world.game.cameras[0].coopRippleDimensionPlayer == null)
            {
                int num = 0;
                
                // jollyButtonDown = false // 私有变量
                typeof(Player).GetField("jollyButtonDown",BindingFlags.NonPublic | BindingFlags.Instance).SetValue(self,false);

                for (int j = 2; j < self.input.Length && self.input[j].mp; j++)
                {
                    num++;
                }
                if (num <= self.CameraInputDelay)
                {
                    // cameraSwitchDelay = 5; // 私有变量
                    typeof(Player).GetField("cameraSwitchDelay",BindingFlags.NonPublic | BindingFlags.Instance).SetValue(self,5);
                }
            }
            if(_blockCameraSwitch)
                typeof(Player).GetField("cameraSwitchDelay",BindingFlags.NonPublic | BindingFlags.Instance).SetValue(self,-1);
        }
        private void PlayerUpdatePatch(On.Player.orig_Update orig, Player self, bool eu)
        {
            if (IsMineSlugNPC(self.abstractCreature))
            {
                // 我们的蛞蝓猫会因为 AI != null 而不执行下列代码，因此，手动修复
                int timeSinceInCorridorMode = (int)typeof(Player).GetField("timeSinceInCorridorMode",BindingFlags.NonPublic | BindingFlags.Instance).GetValue(self);
                if( self.room.abstractRoom.shelter      && 
                    self.room.game.IsStorySession       &&
                    !self.dead                          &&
                    !self.Sleeping                      &&
                    self.room.shelterDoor != null       &&
                    !self.room.shelterDoor.Broken       &&
                    Custom.ManhattanDistance(self.abstractCreature.pos.Tile, self.room.LocalCoordinateOfNode(0).Tile) > 6   &&
                    (!ModManager.MMF || timeSinceInCorridorMode > 10)                                                       &&
                    ShelterDoor.IsTileInsideShelterRange(self.room.abstractRoom, self.abstractCreature.pos.Tile)            &&
                    ModManager.CoopAvailable                                                                                &&
                    self.FoodInRoom(self.room, eatAndDestroy: false) >= self.slugcatStats.foodToHibernate)
                {
                        // self.ReadyForWinJolly = true; // 私有属性
                        if(_shelterDoorCloseCounter < 0)
                            _shelterDoorCloseCounter = 60;
                        
                        _shelterDoorCloseCounter--;
                        if(_shelterDoorCloseCounter == 0) 
                            typeof(Player).GetProperty("ReadyForWinJolly",BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).SetValue(self,true);
                        
                        if( _shelterDoorCloseCounter == 0   &&
                            _game != null                   &&
                            _game.cameras != null           &&
                            _game.cameras[0] != null        &&
                            _isMineInCutsceneStandard       &&
                            !_isOfficalInCutsceneStandard   &&
                            _game.cameras[0].cutscenePlayer == self.abstractCreature)
                        {
                            self.room.shelterDoor.Close();
                        }
                }
                else
                {
                    _shelterDoorCloseCounter = -1;
                    typeof(Player).GetProperty("ReadyForWinJolly",BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).SetValue(self,false);
                }

                if (self.dangerGraspTime == 60 && _game != null && (_game.AlivePlayers == null || _game.AlivePlayers.Count <= 1) && _isMineInCutsceneStandard && _game.cameras != null && _game.cameras[0].cutscenePlayer == self.abstractCreature)
                {
                    self.abstractCreature.abstractAI.RealAI = null;
                    self.room.game.GameOver(self.dangerGrasp);
                }
                
            }

            if (self.room != null) // 开发者模式Q的补充 GetKey似乎会吞掉按键，导致真开发者模式对应按键不执行，因此需要手动补充
            {
                RoomCamera roomCamera = self.abstractCreature.world.game.cameras[0];
                AbstractCreature realFollowAbstractCreature = _isMineInCutsceneStandard ? roomCamera.cutscenePlayer : roomCamera.followAbstractCreature;
                bool FLYEATBUTTON = (bool)typeof(Player).GetField("FLYEATBUTTON", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(self);

                if (Input.GetKey("q") && !FLYEATBUTTON && self.abstractCreature == realFollowAbstractCreature && !self.dead)
                {
                    if (self.room.game.devToolsActive)
                    {
                        // 仅限真玩家
                        if(!IsMineSlugNPC(self.abstractCreature))
                            self.AddFood(1);

                        if (isAIApplyToPlayer2 && _ac2 != null && _ac2.realizedCreature is Player p2)
                            p2.AddFood(1);
                        if (isAIApplyToPlayer3 && _ac3 != null && _ac3.realizedCreature is Player p3)
                            p3.AddFood(1);
                        if (isAIApplyToPlayer4 && _ac4 != null && _ac4.realizedCreature is Player p4)
                            p4.AddFood(1);
                    }
                    else if(self.FoodInStomach > 0)
                    {
                        self.SubtractFood(1);
                        AbstractCreature ac = self.abstractCreature;
                        AbstractPhysicalObject apo = FoodMake[UnityEngine.Random.Range(0, FoodMake.Count)](ac.world, ac.pos, ac.world.game);
                        self.room.abstractRoom.AddEntity(apo);
                        apo.RealizeInRoom();
                    }
                }
                typeof(Player).GetField("FLYEATBUTTON", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(self,Input.GetKey("q"));
            }

            // 如果GameOver过但此刻又不处于GameOver状态，则恢复AI
            if (_game != null
                && isGameOverModeActived
                && !_game.GameOverModeActive
                && self.abstractCreature?.abstractAI != null
                && IsMineSlugNPC(self.abstractCreature)
                && self.playerState != null && self.playerState.alive
                && self.abstractCreature.abstractAI.RealAI == null)
            {
                self.abstractCreature.abstractAI.RealAI = new SlugNPCAI(self.abstractCreature, self.abstractCreature.world);
                self.abstractCreature.abstractAI.RealAI.NewRoom(self.room);
            }
            
            isGameOverModeActived = _game != null ? _game.GameOverModeActive : isGameOverModeActived;
            
            orig.Invoke(self,eu);
        }
        private void RainWorldGameGameOverPatch(On.RainWorldGame.orig_GameOver orig, RainWorldGame self, Creature.Grasp dependentOnGrasp)
        {
            // 真玩家因dangerGraspTime死亡时会无条件GameOver
            if(_game != null) // 如果存在一个 dangerGraspTime < 60 并且活着的玩家 则取消
            {
                foreach (var ac in _game.AlivePlayers)
                {
                    Player? player = ac.realizedCreature as Player;
                    if(player != null && player.playerState.alive && player.dangerGraspTime < 60)
                        return;
                }
            }
            
            orig.Invoke(self, dependentOnGrasp);
        }
        private void RegionStateAdaptRegionStateToWorldPatch(On.RegionState.orig_AdaptRegionStateToWorld orig, RegionState self, int playerShelter, int activeGate)
        {
            // 换成源模板，这样 abstractCreature.creatureTemplate.TopAncestor().type == MoreSlugcatsEnums.CreatureTemplateType.SlugNPC 就不成立
            // 如此，我们的猫崽就不会当做NPC加入下循环的猫崽生成列表中
            if (isAIApplyToPlayer1 && _ac1 != null && _ac1.realizedCreature is Player p1)
                p1.abstractCreature.creatureTemplate = _origCreatureTemplate;
            if (isAIApplyToPlayer2 && _ac2 != null && _ac2.realizedCreature is Player p2)
                p2.abstractCreature.creatureTemplate = _origCreatureTemplate;
            if (isAIApplyToPlayer3 && _ac3 != null && _ac3.realizedCreature is Player p3)
                p3.abstractCreature.creatureTemplate = _origCreatureTemplate;
            if (isAIApplyToPlayer4 && _ac4 != null && _ac4.realizedCreature is Player p4)
                p4.abstractCreature.creatureTemplate = _origCreatureTemplate;
            orig.Invoke(self,playerShelter,activeGate);
        }
            
        private void PlayerIconUpdatePatch(On.JollyCoop.JollyHUD.JollyMeter.PlayerIcon.orig_Update orig, JollyCoop.JollyHUD.JollyMeter.PlayerIcon self)
        {
            orig.Invoke(self);
            // 修复图标不复活问题
            PlayerState playerState = (PlayerState)typeof(JollyCoop.JollyHUD.JollyMeter.PlayerIcon).GetProperty("playerState",BindingFlags.NonPublic | BindingFlags.Instance).GetValue(self);
            bool dead = (bool)typeof(JollyCoop.JollyHUD.JollyMeter.PlayerIcon).GetField("dead",BindingFlags.NonPublic | BindingFlags.Instance).GetValue(self);
            if (dead && !playerState.permaDead && !playerState.dead)
            {
                self.iconSprite.RemoveFromContainer();
                self.iconSprite = new FSprite("Kill_Slugcat");
                JollyCoop.JollyHUD.JollyMeter meter = (JollyCoop.JollyHUD.JollyMeter)typeof(JollyCoop.JollyHUD.JollyMeter.PlayerIcon).GetField("meter",BindingFlags.NonPublic | BindingFlags.Instance).GetValue(self);
                FContainer fContainer = (FContainer)typeof(JollyCoop.JollyHUD.JollyMeter).GetField("fContainer",BindingFlags.NonPublic | BindingFlags.Instance).GetValue(meter);
                fContainer.AddChild(self.iconSprite);
                typeof(JollyCoop.JollyHUD.JollyMeter.PlayerIcon).GetField("dead",BindingFlags.NonPublic | BindingFlags.Instance).SetValue(self,false);
            }
        }
        private void JollyMeterUpdatePatch(On.JollyCoop.JollyHUD.JollyMeter.orig_Update orig, JollyCoop.JollyHUD.JollyMeter self)
        {
            orig.Invoke(self);
            // 将锁图标重置为箭头图标
            if(_isMineInCutsceneStandard && !_isOfficalInCutsceneStandard)
            {
                FSprite cameraArrowSprite = (FSprite)typeof(JollyCoop.JollyHUD.JollyMeter).GetField("cameraArrowSprite",BindingFlags.NonPublic | BindingFlags.Instance).GetValue(self);
                cameraArrowSprite.element = Futile.atlasManager.GetElementWithName("Multiplayer_Arrow");
                typeof(JollyCoop.JollyHUD.JollyMeter).GetField("cutscene",BindingFlags.NonPublic | BindingFlags.Instance).SetValue(self, false);
            }
        }
        private void PlayerTriggerCameraSwitchPatch(On.Player.orig_TriggerCameraSwitch orig, Player self)
        {

            if(IsMineSlugNPC(self.abstractCreature) && _ac1 != null && _ac1.state.alive) return;

            RoomCamera roomCamera = self.abstractCreature.world.game.cameras[0];
            AbstractCreature realFollowAbstractCreature = _isMineInCutsceneStandard ? roomCamera.cutscenePlayer : roomCamera.followAbstractCreature;
            PlayerState? playerState = realFollowAbstractCreature.state as PlayerState;
            if(realFollowAbstractCreature != null && realFollowAbstractCreature.realizedCreature != null && playerState != null && Custom.rainWorld.options.cameraCycling)
            {
                int count = self.abstractCreature.world.game.session.Players.Count();
                int realFollowPlayerNumber = playerState.playerNumber;

                for(int i = 1;i < count;i++)
                {
                    AbstractCreature cameraTarget = self.abstractCreature.world.game.Players[(i + realFollowPlayerNumber) % count];
                    if(!cameraTarget.state.alive)
                        continue;
                    roomCamera.ChangeCameraToPlayer(cameraTarget);
                    return;
                }
            }
            orig.Invoke(self);
        }
        private void AbstractCreatureRealizePatch(On.AbstractCreature.orig_Realize orig, AbstractCreature self)
        {
            if (!IsMineSlugNPC(self))
            {
                orig.Invoke(self);
                return;
            }

            CreatureTemplate npc = self.creatureTemplate;
            CreatureTemplate original = _origCreatureTemplate != null ? _origCreatureTemplate : StaticWorld.GetCreatureTemplate("Slugcat");

            self.creatureTemplate = original;      // ← 关键：让 GetInitialSlugcatClass 走 jolly 分支
            orig.Invoke(self);

            self.creatureTemplate = npc;           // ← 换回来（AI/抽象寻路/模板判定）

            // InitiateAI() 在 Slugcat 模板下什么都没建，这里补上
            if (self.abstractAI != null && self.abstractAI.RealAI == null)
                self.abstractAI.RealAI = new SlugNPCAI(self, self.world);   // ctor 自己会写 abstractAI.RealAI（SlugNPCAI.cs:442）

            // state / ID / personality / abstractAI 一律不要动
        }
        private void PlayerGetInitialSlugcatClassPatch(On.Player.orig_GetInitialSlugcatClass orig, Player self)
        {
            orig.Invoke(self);
            if (!IsMineSlugNPC(self.abstractCreature)) return;
            var opts = Custom.rainWorld.options.jollyPlayerOptionsArray[self.playerState.playerNumber];
            self.SlugCatClass = opts.PlayerClass ?? self.abstractCreature.world.game.StoryCharacter;
        }
        private void AbstractCreatureDiePatch(On.AbstractCreature.orig_Die orig, AbstractCreature self)
        {
            orig.Invoke(self); // 必须前置，否则会换到自己
            if(_game != null && _game.cameras != null && _game.cameras[0] != null)
            {
                if(!_isMineInCutsceneStandard && !_isOfficalInCutsceneStandard && _game.cameras[0].followAbstractCreature == self)
                {
                    if(_game.AlivePlayers != null && _game.AlivePlayers.Count > 0 && _game.AlivePlayers[0] != null)
                    {
                        AbstractCreature alivePlayer = _game.AlivePlayers[0];
                        _game.cameras[0].ChangeCameraToPlayer(alivePlayer);
                    }
                }else if(_isMineInCutsceneStandard && !_isOfficalInCutsceneStandard && _game.cameras[0].cutscenePlayer == self && IsMineSlugNPC(self))
                {
                    if(_game.AlivePlayers != null && _game.AlivePlayers.Count > 0 && _game.AlivePlayers[0] != null)
                    {
                        AbstractCreature alivePlayer = _game.AlivePlayers[0];
                        _game.cameras[0].ChangeCameraToPlayer(alivePlayer);
                    }
                }
                

            }
        }
        private void PlayerDiePatch(On.Player.orig_Die orig, Player self)
        { 
            if(IsMineSlugNPC(self.abstractCreature) && _game != null && (_game.AlivePlayers == null || _game.AlivePlayers.Count <= 1) && _isMineInCutsceneStandard && _game.cameras != null && _game.cameras[0].cutscenePlayer == self.abstractCreature)
            {
                self.abstractCreature.abstractAI.RealAI = null;
            }

            orig.Invoke(self);
        }
        private void PlayercheckInputPatch(On.Player.orig_checkInput orig, Player self)
        {
            orig.Invoke(self);


            if (_isMineInCutsceneStandard && !self.isNPC && self.playerState.playerNumber == 0) // 仅保留真玩家一的mp空格输入，否则无法切换镜头 限制为玩家一，否则会穿透无辜玩家
            {
                bool mp = self.input[0].mp;
                self.input[0] = new Player.InputPackage(gamePad: false, Options.ControlSetup.Preset.None, 0, 0, jmp: false, thrw: false, pckp: false, mp: mp, crouchToggle: false);
                return;
            }

            if (_isMineInCutsceneStandard && IsMineSlugNPC(self.abstractCreature) && (_ac1 == null || _ac1 != null && _ac1.state.dead))
            {
                bool ReadyForWinJolly = (bool)typeof(Player).GetProperty("ReadyForWinJolly",BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).GetValue(self);

                // 如果真玩家不存活，那么ReadyForWinJolly为真，猫崽就不会乱动
                if(ReadyForWinJolly)
                {
                    
                    self.input[0] = new Player.InputPackage(gamePad: false, Options.ControlSetup.Preset.None, 0, 0, jmp: false, thrw: false, pckp: false, mp: false, crouchToggle: false);
                }
            }
            

            if(!_isMineInCutsceneStandard || !IsMineSlugNPC(self.abstractCreature) || !isControlAllowedDuringObservation || self.abstractCreature != self.abstractCreature.world.game.cameras[0].cutscenePlayer || _isWarpPoint) return;

            

            Player.InputPackage pkg = _playerInputReflactionController.GetInputByPlayer(self); // 获取对应猫的真输入
            if(pkg.x != 0 || pkg.y != 0 || pkg.jmp || pkg.thrw || pkg.pckp || pkg.mp || pkg.analogueDir != Vector2.zero)
                self.input[0] = pkg;
            
            // 修复观察猫崽时不能控制地图问题
            self.mapInput = self.input[0];
            
            bool jollyButtonDown = (bool)typeof(Player).GetField("jollyButtonDown",BindingFlags.NonPublic | BindingFlags.Instance).GetValue(self);

            if ((self.standStillOnMapButton && self.input[0].mp && (!ModManager.CoopAvailable || !jollyButtonDown)) || self.Sleeping)
            {
                self.input[0].x = 0;
                self.input[0].y = 0;
                self.input[0].analogueDir *= 0f;
                self.input[0].jmp = false;
                self.input[0].thrw = false;
                self.input[0].pckp = false;
                self.input[0].spec = false;
                self.Blink(5);
            }
            
        }
        private void RegionGateUpdatePatch(On.RegionGate.orig_Update orig, RegionGate self, bool eu)
        {
            if(self.startCounter > 59)
            {
                _templateFixed = false;
                _blockCameraSwitch = true;
                Room room = (Room)typeof(UpdatableAndDeletable).GetField("room", BindingFlags.Instance | BindingFlags.Public).GetValue(self);                
                foreach (var player in room.game.Players)
                {   
                    if(!IsMineSlugNPC(player)) continue;
                    if(_ac1 != null && player == _ac1)
                        _creatureTemplate1 = player.creatureTemplate;
                    if(_ac2 != null && player == _ac2)
                        _creatureTemplate2 = player.creatureTemplate;
                    if(_ac3 != null && player == _ac3)
                        _creatureTemplate3 = player.creatureTemplate;
                    if(_ac4 != null && player == _ac4)
                        _creatureTemplate4 = player.creatureTemplate;
                }
            }
            if(!_templateFixed) // 不考虑当前门状态，改完后立即 if(self.mode == RegionGate.Mode.Closed && !_templateFixed) 
            {
                bool executed = false;
                Room room = (Room)typeof(UpdatableAndDeletable).GetField("room", BindingFlags.Instance | BindingFlags.Public).GetValue(self);
                foreach (var player in room.game.Players)
                {
                    if(!IsMineSlugNPC(player)) continue;
                    if(_ac1 != null && player == _ac1 && player.creatureTemplate != _creatureTemplate1 && _creatureTemplate1 != null)
                    {
                        player.creatureTemplate = _creatureTemplate1;
                        executed = true;
                    }
                        
                    if(_ac2 != null && player == _ac2 && player.creatureTemplate != _creatureTemplate2 && _creatureTemplate2 != null)
                    {
                        player.creatureTemplate = _creatureTemplate2;
                        executed = true;
                    }
                        
                    if(_ac3 != null && player == _ac3 && player.creatureTemplate != _creatureTemplate3 && _creatureTemplate3 != null)
                    {
                        player.creatureTemplate = _creatureTemplate3;
                        executed = true;
                    }
                        
                    if(_ac4 != null && player == _ac4 && player.creatureTemplate != _creatureTemplate4 && _creatureTemplate4 != null)
                    {
                        player.creatureTemplate = _creatureTemplate4;
                        executed = true;
                    }
                }
                if (executed)
                {
                    _templateFixed = true;
                    _blockCameraSwitch = false;
                }
            }
            orig.Invoke(self,eu);
        }
        private void OverWorldWorldLoadedPatch(On.OverWorld.orig_WorldLoaded orig, OverWorld self, bool warpUsed)
        {
            _isWarpPoint = warpUsed;
            if(_isWarpPoint && _templateFixed)
            {
                _templateFixed = false;
                _blockCameraSwitch = true;
                if(_game != null && _game.Players != null)
                {
                    foreach (var player in _game.Players)
                    {   
                        if(!IsMineSlugNPC(player)) continue;
                        if(_ac1 != null && player == _ac1)
                            _creatureTemplate1 = player.creatureTemplate;
                        if(_ac2 != null && player == _ac2)
                            _creatureTemplate2 = player.creatureTemplate;
                        if(_ac3 != null && player == _ac3)
                            _creatureTemplate3 = player.creatureTemplate;
                        if(_ac4 != null && player == _ac4)
                            _creatureTemplate4 = player.creatureTemplate;
                        player.abstractAI.RealAI = null;
                    }
                    foreach (var player in _game.Players) // 传送时分离本模组猫崽和其它猫崽，避免传送后无限浮空
                    {
                        Player? p = player.realizedCreature as Player;
                        if (p != null && IsMineSlugNPC(p.slugOnBack.slugcat.abstractCreature))
                        {
                            p.slugOnBack.DropSlug();
                        }
                        if (p != null && IsMineSlugNPC(player))
                        {
                            p.slugOnBack.DropSlug();
                        }
                    }
                }
                
            }
            orig.Invoke(self, warpUsed);
        }
        private void RoomReadyForAIPatch(On.Room.orig_ReadyForAI orig, Room self)
        {
            orig.Invoke(self);
            if(_isWarpPoint && !_templateFixed && _game != null && _game.Players != null)
            {
                _isWarpPoint = false;
                _templateFixed = true;
                _blockCameraSwitch = false;
                foreach (var player in _game.Players)
                {
                    if(!IsMineSlugNPC(player) || player.abstractAI.RealAI != null) continue;
                    if(_ac1 != null && player == _ac1 && player.creatureTemplate != _creatureTemplate1 && _creatureTemplate1 != null)
                        player.creatureTemplate = _creatureTemplate1;
                    if(_ac2 != null && player == _ac2 && player.creatureTemplate != _creatureTemplate2 && _creatureTemplate2 != null)
                        player.creatureTemplate = _creatureTemplate2;
                    if(_ac3 != null && player == _ac3 && player.creatureTemplate != _creatureTemplate3 && _creatureTemplate3 != null)
                        player.creatureTemplate = _creatureTemplate3;
                    if(_ac4 != null && player == _ac4 && player.creatureTemplate != _creatureTemplate4 && _creatureTemplate4 != null)
                        player.creatureTemplate = _creatureTemplate4;
                    player.abstractAI.NewWorld(self.world);
                    player.abstractAI.RealAI = new SlugNPCAI(player, self.world);
                    player.abstractAI.RealAI.NewRoom(self);
                }
            }
        }
        internal static bool GameplayReady()
        {
            RainWorldGame? game;
            RoomCamera? cam;
            Room? room;
            RainWorld rw = Custom.rainWorld;
            if (rw == null) return false;
            ProcessManager pm = rw.processManager;
            if (pm == null) return false;
            // 0) 换场黑幕 / "Loading..." 已退完（ProcessManager.cs:209 / 774-785）
            if (pm.fadeToBlack > 0f) return false;
            // 1) 主循环就是游戏本体（排除主菜单、InitializationScreen、睡眠/死亡结算屏）
            if (!(pm.currentMainLoop is RainWorldGame g)) return false;
            game = g;
            // 2) 摄像机在，且 HUD 已建好（RoomCamera.cs:302；HUD 在 RoomCamera.Update:694-701 建）
            if (g.cameras == null || g.cameras.Length == 0) return false;
            cam = g.cameras[0];                      // Jolly 下请改成"跟随目标猫的那台"
            if (cam == null || cam.hud == null) return false;
            // 3) 不在换房间过程中（RoomCamera.cs:421  AboutToSwitchRoom => loadingRoom != null）
            if (cam.AboutToSwitchRoom) return false;
            // 4) 房间真加载完 + 允许玩家进入（Room.cs:529 / 531，由 Room.cs:2855/2970 置位）
            room = cam.room;
            if (room == null || !room.fullyLoaded || !room.ReadyForPlayer) return false;
            // 5) 镜头有跟随目标且已实体化（RoomCamera.cs:275 / 527）
            if (cam.followAbstractCreature == null || cam.followAbstractCreature.realizedCreature == null) return false;
            // 6) 不在过场里（RoomCamera.cs:435）
            if (cam.InCutscene) return false;
            return true;
        }
        public bool IsMineSlugNPC(AbstractCreature ac)
        {
            if (isAIApplyToPlayer1 && _ac1 == ac)
                return true;
            if (isAIApplyToPlayer2 && _ac2 == ac)
                return true;
            if (isAIApplyToPlayer3 && _ac3 == ac)
                return true;
            if (isAIApplyToPlayer4 && _ac4 == ac)
                return true;
            return false;
        }
        
    }
}