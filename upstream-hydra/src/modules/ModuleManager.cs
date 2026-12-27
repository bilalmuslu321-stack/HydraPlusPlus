using HydraMenu.features;
using HydraMenu.modules.chat;
using HydraMenu.modules.esp;
using HydraMenu.modules.logging;
using HydraMenu.modules.sabotage;
using HydraMenu.modules.host;
using HydraMenu.modules.misc;
using HydraMenu.modules.protections;
using HydraMenu.modules.roles;
using HydraMenu.modules.self;
using HydraMenu.modules.spoofer;
using HydraMenu.modules.troll;
using HydraMenu.modules.visuals;
using System;
using System.Collections.Generic;
using System.Text.Json;
using UnityEngine;

namespace HydraMenu.modules
{
	internal class ModuleManager : MonoBehaviour
	{
		// Host
		public static AssignRoles assignRoles = new AssignRoles();
		public static BanMidGame banMidGame = new BanMidGame();
		public static BlockLowLevels blockLowLevels = new BlockLowLevels();
		public static DisableGameEnd disableGameEnd = new DisableGameEnd();
		public static DisableMeetings disableMeetings = new DisableMeetings();
		public static DisableSporeTriggers disableSporeTriggers = new DisableSporeTriggers();
		public static DisableVentClean disableVentClean = new DisableVentClean();
		public static DisableZipline disableZipline = new DisableZipline();
		public static ExtendLobbyTimer extendLobbyTimer = new ExtendLobbyTimer();
		public static FlipSkeld flipSkeld = new FlipSkeld();
		public static TempBanAll tempBanAll = new TempBanAll();
		public static VoteImmune voteImmune = new VoteImmune();

		// Misc
		public static AutoRejoinGame autoRejoinGame = new AutoRejoinGame();
		public static ChatLogger chatLogger = new ChatLogger();
		public static NPIShim npiShim = new NPIShim();
		public static Whisper whisper = new Whisper();

		// Protections
		public static AntiCrash antiCrash = new AntiCrash();
		public static AntiKick antiKick = new AntiKick();
		public static AntiOverload antiOverload = new AntiOverload();
		public static BlockServerTeleports blockServerTeleports = new BlockServerTeleports();
		public static BlockUnauthorizedUpdates blockUnauthorizedUpdates = new BlockUnauthorizedUpdates();
		public static BypassDisconnectPenalty bypassDisconnectPenalty = new BypassDisconnectPenalty();
		public static BypassShapeshiftRatelimits bypassShapeshiftRatelimits = new BypassShapeshiftRatelimits();
		public static ForceDTLS forceDtls = new ForceDTLS();

		// Roles
		public static FakeShapeshiftBubble fakeShapeshiftBubble = new FakeShapeshiftBubble();
		public static MoveInVents moveInVents = new MoveInVents();
		public static NoKillChecks noKillChecks = new NoKillChecks();
		public static NoPhantomAnimation noPhantomAnimation = new NoPhantomAnimation();
		public static NoSabotageCooldown noSabotageCooldown = new NoSabotageCooldown();
		public static NoShapeshiftAnimation noShapeshiftAnimation = new NoShapeshiftAnimation();
		public static UnlockSabotageButton unlockSabotageButton = new UnlockSabotageButton();
		public static VentAsCrewmate ventAsCrewmate = new VentAsCrewmate();

		// Self
		public static AlwaysShowTaskAnimations alwaysShowTaskAnimations = new AlwaysShowTaskAnimations();
		public static Immortality immortality = new Immortality();
		public static NoLadderCooldown noLadderCooldown = new NoLadderCooldown();
		public static NoZiplineCooldown noZiplineCooldown = new NoZiplineCooldown();
		public static SpeedModifier speedModifier = new SpeedModifier();
		public static UnlimitedMeetings unlimitedMeetings = new UnlimitedMeetings();
		public static UpdateStatsFreeplay updateStatsFreeplay = new UpdateStatsFreeplay();

		// Spoofer
		public static SpoofDevice spoofDevice = new SpoofDevice();
		public static SpoofLevel spoofLevel = new SpoofLevel();
		public static SpoofVersion spoofVersion = new SpoofVersion();

		// Troll
		public static AutoExposeImpostors autoExposeImpostors = new AutoExposeImpostors();
		public static AutoReportBodies autoReportBodies = new AutoReportBodies();
		public static Blackout blackout = new Blackout();
		public static CrashLobby crashLobby = new CrashLobby();
		public static DisableCameras disableCameras = new DisableCameras();
		public static DisableCloseDoors disableCloseDoors = new DisableCloseDoors();
		public static DisableSabotages disableSabotages = new DisableSabotages();
		public static DisableVents disableVents = new DisableVents();

		// Visual
		public static AccurateDisconnectReason accurateDisconnectReason = new AccurateDisconnectReason();
		public static AlwaysVisibleChat alwaysVisibleChat = new AlwaysVisibleChat();
		public static Fullbright fullbright = new Fullbright();
		public static NoSeekerAnimation noSeekerAnimation = new NoSeekerAnimation();
		public static RealtimeVotes realtimeVotes = new RealtimeVotes();
		public static ShowAnonymousVotes showAnonymousVotes = new ShowAnonymousVotes();
		public static ShowGhostMessages showGhostMessages = new ShowGhostMessages();
		public static ShowGhosts showGhosts = new ShowGhosts();
		public static ShowProtections showProtections = new ShowProtections();
		public static SkipShhhAnimation skipShhhAnimation = new SkipShhhAnimation();
		public static SpectatePlayer spectatePlayer = new SpectatePlayer();


		// Host (new)
		public static AntiBot antiBot = new AntiBot();
		public static NoOptionsLimits noOptionsLimits = new NoOptionsLimits();
		public static SkipMeeting skipMeeting = new SkipMeeting();

		// Misc (new)
		public static FreeCosmetics freeCosmetics = new FreeCosmetics();
		public static LobbyTimerEstimate lobbyTimerEstimate = new LobbyTimerEstimate();
		public static OpenDoorsOnUse openDoorsOnUse = new OpenDoorsOnUse();
		public static UnlockAchievements unlockAchievements = new UnlockAchievements();

		// Spoofer (new)
		public static SpoofAprilFoolsDate spoofAprilFoolsDate = new SpoofAprilFoolsDate();

		// Roles (new)
		public static EndlessBattery endlessBattery = new EndlessBattery();
		public static EndlessShapeshiftDuration endlessShapeshiftDuration = new EndlessShapeshiftDuration();
		public static EndlessTracking endlessTracking = new EndlessTracking();
		public static EndlessVentTime endlessVentTime = new EndlessVentTime();
		public static IgnoreImpostorTargets ignoreImpostorTargets = new IgnoreImpostorTargets();
		public static ImpostorTasks impostorTasks = new ImpostorTasks();
		public static InfiniteMessageRange infiniteMessageRange = new InfiniteMessageRange();
		public static InfiniteProtectRange infiniteProtectRange = new InfiniteProtectRange();
		public static InterrogateReach interrogateReach = new InterrogateReach();
		public static JudgeImmune judgeImmune = new JudgeImmune();
		public static JudgeNoTasks judgeNoTasks = new JudgeNoTasks();
		public static KillAnyone killAnyone = new KillAnyone();
		public static KillReach killReach = new KillReach();
		public static NoInterrogateCooldown noInterrogateCooldown = new NoInterrogateCooldown();
		public static NoProtectCooldown noProtectCooldown = new NoProtectCooldown();
		public static NoShapeshiftCooldown noShapeshiftCooldown = new NoShapeshiftCooldown();
		public static NoTrackingCooldown noTrackingCooldown = new NoTrackingCooldown();
		public static NoTrackingDelay noTrackingDelay = new NoTrackingDelay();
		public static NoVentCooldown noVentCooldown = new NoVentCooldown();
		public static NoVitalsCooldown noVitalsCooldown = new NoVitalsCooldown();
		public static PhantomVanish phantomVanish = new PhantomVanish();
		public static ShowTasksMenu showTasksMenu = new ShowTasksMenu();
		public static TrackReach trackReach = new TrackReach();

		// Self (new)
		public static AutoCompleteTasks autoCompleteTasks = new AutoCompleteTasks();
		public static AutoEvadeTeleport autoEvadeTeleport = new AutoEvadeTeleport();
		public static CameraZoomOut cameraZoomOut = new CameraZoomOut();
		public static RandomizeOnStart randomizeCosmeticsOnStart = new RandomizeOnStart();
		public static KineticMotion kineticMotion = new KineticMotion();
		public static HostChaos hostChaos = new HostChaos();
		public static NonHostChaos nonHostChaos = new NonHostChaos();
		public static ColorSniper colorSniper = new ColorSniper();
		public static FpsUnlocker fpsUnlocker = new FpsUnlocker();
	public static MimicPlayer mimicPlayer = new MimicPlayer();
		public static FreeCam freeCam = new FreeCam();
		public static FreeMedbayScan freeMedbayScan = new FreeMedbayScan();
		public static HandAnimations handAnimations = new HandAnimations();
		public static InvertControls invertControls = new InvertControls();
		public static Invisibility invisibility = new Invisibility();
		public static MoonWalk moonWalk = new MoonWalk();
		public static NoClip noClip = new NoClip();
		public static SelfDisco selfDisco = new SelfDisco();
		public static TeleportToCursor teleportToCursor = new TeleportToCursor();

		// Troll (new)
		public static DoorSpam doorSpam = new DoorSpam();
		public static JailVent jailVent = new JailVent();
		public static KillAllCrew killAllCrew = new KillAllCrew();
		public static KillAllImps killAllImps = new KillAllImps();
		public static MushroomMixup mushroomMixup = new MushroomMixup();
		public static PlatformTroller platformTroller = new PlatformTroller();
		public static RoomLock roomLock = new RoomLock();
		public static ShapeshiftSpam shapeshiftSpam = new ShapeshiftSpam();
		public static TriggerAllSpores triggerAllSpores = new TriggerAllSpores();

		// Sabotage
		public static AutoFixCriticalSabotages autoFixCriticalSabotages = new AutoFixCriticalSabotages();
		public static AutoFixSabotages autoFixSabotages = new AutoFixSabotages();
		public static AutoMovingSwitches autoMovingSwitches = new AutoMovingSwitches();
		public static CustomSabotageTimer customSabotageTimer = new CustomSabotageTimer();
		public static UnfixableComms unfixableComms = new UnfixableComms();
		public static UnfixableLights unfixableLights = new UnfixableLights();
		public static VentRange ventRange = new VentRange();
		public static VoteDuringDiscussion voteDuringDiscussion = new VoteDuringDiscussion();

		// Chat
		public static ChatExtras chatExtras = new ChatExtras();
		public static RecordChat recordChat = new RecordChat();
		public static BypassUrlBlock bypassUrlBlock = new BypassUrlBlock();
		public static ChatDarkMode chatDarkMode = new ChatDarkMode();
		public static ChatSpam chatSpam = new ChatSpam();
		public static ChatTimestamps chatTimestamps = new ChatTimestamps();
		public static EnableChat enableChat = new EnableChat();
		public static LowerRateLimits lowerRateLimits = new LowerRateLimits();
		public static UnlockClipboard unlockClipboard = new UnlockClipboard();
		public static UnlockEosFeatures unlockEosFeatures = new UnlockEosFeatures();
		public static UnlockExtraCharacters unlockExtraCharacters = new UnlockExtraCharacters();

		// ESP
		public static AdvancedRoleCooldownEsp advancedRoleCooldownEsp = new AdvancedRoleCooldownEsp();
		public static BodyEsp bodyEsp = new BodyEsp();
		public static GaProtectCooldownEsp gaProtectCooldownEsp = new GaProtectCooldownEsp();
		public static KillCooldownEsp killCooldownEsp = new KillCooldownEsp();
		public static NameTagColors nameTagColors = new NameTagColors();
		public static BoxEsp boxEsp = new BoxEsp();
		public static PlayerRadar playerRadar = new PlayerRadar();
		public static ReplayRecorder replayRecorder = new ReplayRecorder();
		public static PlayerTracers playerTracers = new PlayerTracers();
		public static RevealVotes revealVotes = new RevealVotes();
		public static SchizoColors schizoColors = new SchizoColors();
		public static SeePlayerInfo seePlayerInfo = new SeePlayerInfo();
		public static SeeRoles seeRoles = new SeeRoles();
		public static SeeVanishedPhantom seeVanishedPhantom = new SeeVanishedPhantom();
		public static ShowClock showClock = new ShowClock();
		public static ExtraHud extraHud = new ExtraHud();
		public static ShowFps showFps = new ShowFps();
		public static ShowFriendCode showFriendCode = new ShowFriendCode();
		public static ShowPing showPing = new ShowPing();
		public static GhostRepair ghostRepair = new GhostRepair();
		public static CustomO2Code customO2Code = new CustomO2Code();
		public static TaskArrows taskArrows = new TaskArrows();
		public static TargetHud targetHud = new TargetHud();
		public static VentEsp ventEsp = new VentEsp();
		public static VisionRangeEsp visionRangeEsp = new VisionRangeEsp();

		// Logging
		public static LogDeaths logDeaths = new LogDeaths();
		public static LogDisconnects logDisconnects = new LogDisconnects();
		public static LogGameState logGameState = new LogGameState();
		public static LogGuardianProtect logGuardianProtect = new LogGuardianProtect();
		public static LogJoins logJoins = new LogJoins();
		public static LogMeetings logMeetings = new LogMeetings();
		public static LogSabotages logSabotages = new LogSabotages();
		public static LogShapeshifts logShapeshifts = new LogShapeshifts();
		public static LogTasks logTasks = new LogTasks();
		public static LogVents logVents = new LogVents();
		public static LogVotekicks logVotekicks = new LogVotekicks();
		public static LogVotes logVotes = new LogVotes();
		public readonly Module[] moduleList;

		public ModuleManager()
		{
			moduleList = [
				assignRoles,
				banMidGame,
				blockLowLevels,
				disableGameEnd,
				disableMeetings,
				disableSporeTriggers,
				disableVentClean,
				disableZipline,
				extendLobbyTimer,
				flipSkeld,
				tempBanAll,
				voteImmune,

				autoRejoinGame,
				chatLogger,
				// npiShim,
				whisper,

				antiCrash,
				antiKick,
				antiOverload,
				blockServerTeleports,
				blockUnauthorizedUpdates,
				bypassDisconnectPenalty,
				bypassShapeshiftRatelimits,
				forceDtls,

				fakeShapeshiftBubble,
				moveInVents,
				noKillChecks,
				noPhantomAnimation,
				noSabotageCooldown,
				noShapeshiftAnimation,
				unlockSabotageButton,
				ventAsCrewmate,

				alwaysShowTaskAnimations,
				immortality,
				noLadderCooldown,
				noZiplineCooldown,
				speedModifier,
				unlimitedMeetings,
				updateStatsFreeplay,

				spoofDevice,
				spoofLevel,
				spoofVersion,

				autoExposeImpostors,
				autoReportBodies,
				blackout,
				crashLobby,
				disableCameras,
				disableCloseDoors,
				disableSabotages,
				disableVents,

				accurateDisconnectReason,
				alwaysVisibleChat,
				fullbright,
				noSeekerAnimation,
				realtimeVotes,
				showAnonymousVotes,
				showGhostMessages,
				showGhosts,
				showProtections,
				skipShhhAnimation,
				spectatePlayer,

				// Host (new)
				antiBot,
				noOptionsLimits,
				skipMeeting,

				// Misc (new)
				freeCosmetics,
				lobbyTimerEstimate,
				openDoorsOnUse,
				unlockAchievements,

				// Spoofer (new)
				spoofAprilFoolsDate,

				// Roles (new)
				endlessBattery,
				endlessShapeshiftDuration,
				endlessTracking,
				endlessVentTime,
				ignoreImpostorTargets,
				impostorTasks,
				infiniteMessageRange,
				infiniteProtectRange,
				interrogateReach,
				judgeImmune,
				judgeNoTasks,
				killAnyone,
				killReach,
				noInterrogateCooldown,
				noProtectCooldown,
				noShapeshiftCooldown,
				noTrackingCooldown,
				noTrackingDelay,
				noVentCooldown,
				noVitalsCooldown,
				phantomVanish,
				showTasksMenu,
				trackReach,

				// Self (new)
				autoCompleteTasks,
				randomizeCosmeticsOnStart,
				kineticMotion,
				hostChaos,
				nonHostChaos,
				autoEvadeTeleport,
				cameraZoomOut,
				colorSniper,
				fpsUnlocker,
				mimicPlayer,
				freeCam,
				freeMedbayScan,
				handAnimations,
				invertControls,
				invisibility,
				moonWalk,
				noClip,
				selfDisco,
				teleportToCursor,

				// Troll (new)
				doorSpam,
				jailVent,
				killAllCrew,
				killAllImps,
				mushroomMixup,
				platformTroller,
				roomLock,
				shapeshiftSpam,
				triggerAllSpores,

				// Sabotage
				autoFixCriticalSabotages,
				autoFixSabotages,
				autoMovingSwitches,
				customSabotageTimer,
				unfixableComms,
				unfixableLights,
				ventRange,
				voteDuringDiscussion,

				// Chat
				chatExtras,
				recordChat,
				bypassUrlBlock,
				chatDarkMode,
				chatSpam,
				chatTimestamps,
				enableChat,
				lowerRateLimits,
				unlockClipboard,
				unlockEosFeatures,
				unlockExtraCharacters,

				// ESP
				advancedRoleCooldownEsp,
				bodyEsp,
				gaProtectCooldownEsp,
				killCooldownEsp,
				nameTagColors,
				boxEsp,
				playerRadar,
				replayRecorder,
				playerTracers,
				revealVotes,
				schizoColors,
				seePlayerInfo,
				seeRoles,
				seeVanishedPhantom,
				showClock,
				extraHud,
				showFps,
				showFriendCode,
				showPing,
				taskArrows,
				ghostRepair,
				customO2Code,
				targetHud,
				ventEsp,
				visionRangeEsp,

				// Logging
				logDeaths,
				logDisconnects,
				logGameState,
				logGuardianProtect,
				logJoins,
				logMeetings,
				logSabotages,
				logShapeshifts,
				logTasks,
				logVents,
				logVotekicks,
				logVotes,
			];
		}

		// Return a dictionary of each module with its name, and another dictionary with names and values of each property
		public Dictionary<string, Dictionary<string, JsonElement>> GetConfigData()
		{
			Dictionary<string, Dictionary<string, JsonElement>> moduleConfig = new Dictionary<string, Dictionary<string, JsonElement>>();

			foreach(Module module in moduleList)
			{
				moduleConfig.Add(module.name, module.GetConfigData());
			}

			return moduleConfig;
		}

		public void LoadConfigData(Dictionary<string, Dictionary<string, JsonElement>> moduleConfig)
		{
			foreach((string moduleName, Dictionary<string, JsonElement> configData) in moduleConfig)
			{
				int moduleIndex = Array.FindIndex(moduleList, r => r.name == moduleName);
				if(moduleIndex == -1)
				{
					Hydra.Log.LogWarning($"Config has entry for module {moduleName} when there is no such module");
					continue;
				}

				Module module = moduleList[moduleIndex];
				module.LoadConfigData(configData);
			}
		}

		// No idea where else to put this
		public void Update()
		{
			// Per-frame ticks for enabled modules that asked for one
			foreach(Module module in moduleList)
			{
				if(module.Enabled && module is IUpdatableFeature updatable)
				{
					updatable.OnUpdate();
				}
			}

			// If PlayerControl::Data isn't null, then we know the player has fully loaded into the game
			if(PlayerControl.LocalPlayer == null || PlayerControl.LocalPlayer.Data == null) return;

			if(unlockSabotageButton.SabotageAsCrewmate) HudManager.Instance.SabotageButton.gameObject.SetActive(true);
			if(ventAsCrewmate.Enabled) HudManager.Instance.ImpostorVentButton.gameObject.SetActive(true);
		}

		public void OnDestroy()
		{
			foreach(Module module in moduleList)
			{
				module.Enabled = false;
			}
		}
	}
}