using System.Security.Permissions;
using BepInEx;
using BepInEx.Configuration;
using UnityEngine;
using RWCustom;

#pragma warning disable CS0618 // SecurityAction.RequestMinimum is obsolete. However, this does not apply to the mod, which still needs it. Suppress the warning indicating that it is obsolete.
[assembly: SecurityPermission(SecurityAction.RequestMinimum, SkipVerification = true)]
#pragma warning restore CS0618

namespace DomesticSlugcat
{
	[BepInPlugin(PLUGIN_GUID, PLUGIN_NAME, PLUGIN_VERSION)]
	public class DomesticSlugcatPlugin : BaseUnityPlugin
	{
		public const string PLUGIN_GUID = "caimao.DomesticSlugcat";
		public const string PLUGIN_NAME = "Domestic Slugcat";
		public const string PLUGIN_VERSION = "0.1.0";
		private ConfigEntry<KeyboardShortcut>? _changeCameraToPlayer1;
		private ConfigEntry<KeyboardShortcut>? _changeCameraToPlayer2;
		private ConfigEntry<KeyboardShortcut>? _changeCameraToPlayer3;
		private ConfigEntry<KeyboardShortcut>? _changeCameraToPlayer4;
		private DomesticSlugcatHandle _domesticSlugcatHandle;
		private DomesticSlugcatConfig _domesticSlugcatConfig;

		private void Awake()
		{
			_changeCameraToPlayer1 = Config.Bind(
                "General",
                "Cut to the player 1",
				new KeyboardShortcut(KeyCode.Alpha1),
                "切换到玩家1"
            );
			_changeCameraToPlayer2 = Config.Bind(
                "General",
                "Cut to the player 2",
				new KeyboardShortcut(KeyCode.Alpha2),
                "切换到玩家2"
            );
			_changeCameraToPlayer3 = Config.Bind(
                "General",
                "Cut to the player 3",
				new KeyboardShortcut(KeyCode.Alpha3),
                "切换到玩家3"
            );
			_changeCameraToPlayer4 = Config.Bind(
                "General",
                "Cut to the player 4",
				new KeyboardShortcut(KeyCode.Alpha4),
                "切换到玩家4"
            );
			_domesticSlugcatHandle = new DomesticSlugcatHandle();
			_domesticSlugcatConfig = new DomesticSlugcatConfig();
		}
		private void Update()
		{
			bool isInGame = Custom.rainWorld?.processManager?.currentMainLoop is RainWorldGame;
			
			if(!isInGame) return;

			var changeCameraToPlayer1 = _changeCameraToPlayer1?.Value;
			var changeCameraToPlayer2 = _changeCameraToPlayer2?.Value;
			var changeCameraToPlayer3 = _changeCameraToPlayer3?.Value;
			var changeCameraToPlayer4 = _changeCameraToPlayer4?.Value;

			if (changeCameraToPlayer1 != null && changeCameraToPlayer1.Value.IsDown() && _domesticSlugcatHandle._ac1 != null)
			{
				_domesticSlugcatHandle._ac1.world.game.cameras[0].ChangeCameraToPlayer(_domesticSlugcatHandle._ac1);
			}

			if (changeCameraToPlayer2 != null && changeCameraToPlayer2.Value.IsDown() && _domesticSlugcatHandle._ac2 != null)
			{
				_domesticSlugcatHandle._ac2.world.game.cameras[0].ChangeCameraToPlayer(_domesticSlugcatHandle._ac2);
			}

			if (changeCameraToPlayer3 != null && changeCameraToPlayer3.Value.IsDown() && _domesticSlugcatHandle._ac3 != null)
			{
				_domesticSlugcatHandle._ac3.world.game.cameras[0].ChangeCameraToPlayer(_domesticSlugcatHandle._ac3);
			}

			if (changeCameraToPlayer4 != null && changeCameraToPlayer4.Value.IsDown() && _domesticSlugcatHandle._ac4 != null)
			{
				_domesticSlugcatHandle._ac4.world.game.cameras[0].ChangeCameraToPlayer(_domesticSlugcatHandle._ac4);
			}

		}
		private void OnEnable()
		{
			On.RainWorld.OnModsInit += RainWorldOnOnModsInit;
		}
		private bool _isInit = false;
		private void RainWorldOnOnModsInit(On.RainWorld.orig_OnModsInit orig, RainWorld self)
		{
			orig(self);
			if (_isInit) return;

			try
			{
				_isInit = true;

				//Your hooks go here
				_domesticSlugcatHandle.DomesticSlugcatPatch();

				MachineConnector.SetRegisteredOI("caimao.DomesticSlugcat", _domesticSlugcatConfig);
			}
			catch (Exception ex)
			{
				Logger.LogError(ex);
			}
		}
	}
}
