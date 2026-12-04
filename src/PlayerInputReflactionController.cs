using System.Reflection;
using RWCustom;
namespace DomesticSlugcat
{
    public class PlayerInputReflactionController : Player.PlayerController
    {
        private RainWorldGame? _game => Custom.rainWorld.processManager.currentMainLoop as RainWorldGame;
        private Player? _player;

        /// <summary>
        /// 返回对应玩家的真输入
        /// </summary>
        /// <param name="player"></param>
        /// <returns>Player.InputPackage</returns>
        public Player.InputPackage GetInputByPlayer(Player player)
        {
            _player = player != null ? player : _game?.AlivePlayers[0].realizedCreature as Player;
            return GetInput();
        }
        /// <summary>
        /// 重载函数，是继承Player.PlayerController的必要函数
        /// </summary>
        /// <returns>Player.InputPackage</returns>
        public override Player.InputPackage GetInput()
        {
            var rwInputType = typeof(Player).Assembly.GetType("RWInput");
            var playerInput = rwInputType?.GetMethod(
            "PlayerInput",
            BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
            binder: null,
            types: new[] { typeof(int) },        // ★ 消除歧义
            modifiers: null);
            var nullInput = new Player.InputPackage(gamePad: false, Options.ControlSetup.Preset.None, 0, 0, jmp: false, thrw: false, pckp: false, mp: false, crouchToggle: false);
            if(_player != null && playerInput != null)
                return (Player.InputPackage)playerInput.Invoke(null, [_player.playerState.playerNumber]);
            else
                return nullInput;
        }
    }
}