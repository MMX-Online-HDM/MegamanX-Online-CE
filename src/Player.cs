using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using ProtoBuf;
using static SFML.Window.Keyboard;

namespace MMXOnline;

public partial class Player {
	public static Player stagePlayer = new Player(
		"Stage", 255, -1,
		new PlayerCharData() { charNum = -1 },
		false, true, GameMode.stageAlliance,
		new Input(false),
		new ServerPlayer(
			"Stage", 255, false,
			-1, GameMode.stageAlliance, "NULL", null, 0
		)
	);
	public static Player errorPlayer = new Player(
		"Error", 255, -1,
		new PlayerCharData() { charNum = -1 },
		false, true, GameMode.neutralAlliance,
		new Input(false),
		new ServerPlayer(
			"Error", 255, false,
			-1, GameMode.neutralAlliance, "NULL", null, 0
		)
	);

	public SpawnPoint? firstSpawn;
	public Input input;
	public Character? character;
	public Character? lastCharacter;
	public IHudDrawable? lastHudChar;
	public bool ownedByLocalPlayer;
	public float hadoukenAmmo = 1920;
	public float shoryukenAmmo = 1920;
	public float fgMoveMaxAmmo = 1920;

	public RideArmor? lastLinkedRide;
	public Character? lastDamagedCharacter;
	public bool isDefenderFavoredNonOwner;
	public bool elimAlive => character?.alive == true;

	public bool isDefenderFavored {
		get {
			if (character != null && !character.ownedByLocalPlayer) {
				return isDefenderFavoredNonOwner;
			}
			if (Global.level?.server == null) {
				return false;
			}
			if (Global.serverClient == null) {
				return false;
			}
			if (Global.level.server.netcodeModel == NetcodeModel.FavorAttacker) {
				if (Global.serverClient?.isLagging() == true) {
					return true;
				}
				return (getPingOrStartPing() >= Global.level.server.netcodeModelPing);
			}
			return true;
		}
	}

	public string getDisplayPing() {
		int? pingOrStartPing = getPingOrStartPing();
		if (pingOrStartPing == null) return "?";
		return pingOrStartPing.Value.ToString();
	}
	public string getTeamDisplayPing() {
		int? pingOrStartPing = getPingOrStartPing();
		if (pingOrStartPing == null) {
			return "?";
		}
		if (pingOrStartPing > 999) return "+999";
		return MathInt.Floor(pingOrStartPing.Value).ToString();
	}

	public int? getPingOrStartPing() {
		if (ping == null) {
			return serverPlayer?.startPing;
		}
		return ping.Value;
	}

	public bool isDisguisedAxl => character?.isATrans == true;
	public List<Weapon> savedDNACoreWeapons = new List<Weapon>();
	public int axlBulletType;
	public List<bool> axlBulletTypeBought = new List<bool>() { true, false, false, false, false, false, false };
	public List<float> axlBulletTypeAmmo = new List<float>() { 0, 0, 0, 0, 0, 0, 0 };
	public List<float> axlBulletTypeLastAmmo = new List<float>() { 0, 0, 0, 0, 0, 0, 0 };
	public int lastDNACoreIndex = 4;
	public DNACore? lastDNACore;

	public float zoomRange {
		get {
			if (character is Axl axl && (axl.isWhiteAxl() || axl.hyperAxlStillZoomed)) return 100000;
			return Global.viewScreenW * 2.5f;
		}
	}
	public RaycastHitData? assassinHitPos;

	public bool canUpgradeXArmor() {
		return (realCharNum == 0);
	}

	public float adjustedZoomRange { get { return zoomRange - 40; } }

	public int getVileWeight(int? overrideLoadoutWeight = null) {
		if (overrideLoadoutWeight == null) {
			overrideLoadoutWeight = loadout.vileLoadout.getTotalWeight();
		}
		return overrideLoadoutWeight.Value;
	}

	public Point? lastDeathPos;
	public bool lastDeathWasVileMK2;
	public bool lastDeathWasVileV;
	public bool lastDeathWasSigmaHyper;
	public const int zeroHyperCost = 10;
	public const int zBusterZeroHyperCost = 8;
	public const int AxlHyperCost = 10;
	public const int reviveVileCost = 5;
	public const int reviveSigmaCost = 10;
	public const int reviveXCost = 10;
	public const int goldenArmorCost = 5;
	public const int ultimateArmorCost = 10;
	public bool lastDeathCanRevive;
	public int vileFormToRespawnAs;
	public bool hyperSigmaRespawn;
	public float trainingDpsTotalDamage;
	public float trainingDpsStartTime;
	public bool showTrainingDps { get { return isAI && Global.serverClient == null && Global.level.isTraining(); } }

	public bool aiTakeover;
	public MaverickAIBehavior currentMaverickCommand;

	public bool isX { get { return charNum == (int)CharIds.X; } }
	public bool isAxl { get { return charNum == (int)CharIds.Axl; } }
	public bool isSigma { get { return charNum == (int)CharIds.Sigma; } }

	public float health {
		get => (float)(character?.health ?? 0);
		set {
			if (character != null) {
				character.health = (decimal)value;
			}
		}
	}
	public float _maxHealth = 16;
	public float maxHealth {
		get {
			if (character != null) {
				_maxHealth = (float)character.maxHealth;
			}
			return _maxHealth;
		}
		set {
			if (character != null) {
				character.maxHealth = (decimal)value;
			}
			_maxHealth = value;
		}
	}

	public bool isDead {
		get {
			if (currentMaverick != null) {
				return false;
			}
			if (character == null) return true;
			if (ownedByLocalPlayer && character.charState is Die) return true;
			else if (!ownedByLocalPlayer) {
				return health <= 0;
			}
			return false;
		}
	}
	public const float armorHealth = 16;
	public float respawnTime;
	public bool lockWeapon;
	public string[] randomTip;
	public int aiArmorPath;
	public float teamHealAmount;
	public List<CopyShotDamageEvent> copyShotDamageEvents = new List<CopyShotDamageEvent>();

	public bool scanned;
	public bool tagged;

	public List<int> aiArmorUpgradeOrder;
	public int aiArmorUpgradeIndex;
	public bool isAI;   //DO NOT USE THIS for determining if a player is a bot to non hosts in online matches, use isBot below
						//A bot is a subset of an AI; an AI that's in an online match
	public bool isBot {
		get {
			if (serverPlayer == null) {
				return isAI;
			}
			return serverPlayer.isBot;
		}
	}

	public bool isLocalAI {
		get { return isAI && Global.serverClient == null; }
	}

	public int realCharNum {
		get {
			if (isAxl || isDisguisedAxl) return 3;
			return charNum;
		}
	}

	public bool warpedInOnce;
	public bool spawnedOnce;
	public bool spawnedOnceAlt;

	public bool isMuted;

	// Subtanks and heart tanks internal lists.
	public Dictionary<int, List<SubTank>> subTanksMap = [];
	private ProtectedIntMap<int> heartTanksMap = [];

	// Getter functions.
	public List<SubTank> subtanks {
		get { return subTanksMap[charNum]; }
		set { subTanksMap[charNum] = value; }
	}

	public int getHeartTanks(int charId) {
		if (Global.level.mainPlayer != this || Global.serverClient == null) {
			return heartTanksMap.quickVal(charId);
		}
		return heartTanksMap[charId];
	}

	public int heartTanks {
		get => getHeartTanks(charNum);
		set => heartTanksMap[charNum] = value;
	}

	// Currency
	public const int maxCharCurrencyId = 12;
	public static int curMul = Helpers.randomRange(2, 8);

	public ProtectedIntMap<int> charCurrency = [];
	public int currency {
		get {
			if (Global.level.mainPlayer != this || Global.serverClient == null) {
				return charCurrency.quickVal(charNum);
			}
			return charCurrency[charNum];
		}
		set {
			charCurrency[charNum] = value;
		}
	}

	public bool isSpectator {
		get {
			if (Global.serverClient == null) return isOfflineSpectator;
			return serverPlayer.isSpectator;
		}
		set {
			if (Global.serverClient == null) isOfflineSpectator = value;
			else serverPlayer.isSpectator = value;
		}
	}
	public bool altSpectator => (
		!elimAlive && !Global.level.gameMode.canRespawn() && character == null
	);
	private bool isOfflineSpectator;
	public bool is1v1Combatant;

	public void setSpectate(bool newSpectateValue) {
		if (Global.serverClient != null) {
			string msg = name + " now spectating.";
			if (newSpectateValue == false) msg = name + " stopped spectating.";
			Global.level.gameMode.chatMenu.addChatEntry(new ChatEntry(msg, "", null, true), sendRpc: true);
			RPC.makeSpectator.sendRpc(id, newSpectateValue);
		} else {
			isSpectator = newSpectateValue;
		}
	}

	public int selectedRAIndex = Global.quickStartMechNum ?? 0;
	public bool isSelectingRA() {
		if (character is Vile vile && vile.rideMenuWeapon.isMenuOpened) {
			return true;
		}
		return false;
	}

	public int selectedCommandIndex = 0;
	public bool isSelectingCommand() {
		if (weapon is MaverickWeapon mw && mw.isMenuOpened) {
			return true;
		}
		return false;
	}

	// Things needed to be synced to late joiners.
	// Note: these are not automatically applied,
	// you need to add code in Global.level.joinedLateSyncPlayers
	// and update PlayerSync class at top of this file
	public int score;
	public int kills;
	public int assists;
	public int deaths;
	public int getDeathScore() {
		if (Global.level.gameMode is Elimination ||
			Global.level.gameMode is TeamElimination
		) {
			return (Global.level.gameMode.playingTo - deaths);
		}
		return deaths;
	}
	public ushort curMaxNetId;
	public ushort curATransNetId;
	public float readyTime;
	public const float maxReadyTime = 1.75f;
	public bool readyTextOver = false;
	public ServerPlayer serverPlayer;
	public LoadoutData loadout;
	public bool loadoutSet;
	public LoadoutData previousLoadout;
	public LoadoutData? atransLoadout;

	public bool frozenCastlePurchased;
	public bool speedDevilPurchased;

	// Note: Every time you add an armor, add an "old" version and update DNA Core code appropriately
	public ushort armorFlag;
	public bool frozenCastle;
	public bool speedDevil;

	public Disguise? disguise;

	// Not sure what this is useful for,
	// seems like a pointless clone of alliance that needs to be kept in sync.
	public int newAlliance;

	// Things that ServerPlayer already has
	public string name;
	public int id;
	public int charNum;
	// Only set on spawn with data read from ServerPlayer alliance.
	// The ServerPlayer alliance changes earlier on team change/autobalance.
	public int alliance;

	public int newCharNum;
	public int? delayedNewCharNum;
	public int? ping;

	public void syncFromServerPlayer(ServerPlayer serverPlayer) {
		if (!this.serverPlayer.isHost && serverPlayer.isHost) {
			promoteToHost();
		}
		this.serverPlayer = serverPlayer;
		name = serverPlayer.name;
		ping = serverPlayer.ping;

		if (!Global.canControlKillscore) {
			score = serverPlayer.score;
			kills = serverPlayer.kills;
			deaths = serverPlayer.deaths;
			assists = serverPlayer.assists;
		}
		if (ownedByLocalPlayer && serverPlayer.autobalanceAlliance != null &&
			newAlliance != serverPlayer.autobalanceAlliance.Value
		) {
			Global.level.gameMode.chatMenu.addChatEntry(
				new ChatEntry(
					name + " was autobalanced to " +
					GameMode.getTeamName(serverPlayer.autobalanceAlliance.Value), "", null, true
				), true
			);
			forceKill();
			currency += 5 * Global.customSettings?.currencyGain ?? 1;
			Global.serverClient?.rpc(
				RPC.switchTeam,
				RPCSwitchTeam.getSendMessage(id, serverPlayer.autobalanceAlliance.Value)
			);
			newAlliance = serverPlayer.autobalanceAlliance.Value;
		}
	}

	// Shaders
	public ShaderWrapper xPaletteShader = Helpers.cloneGenericPaletteShader("paletteTexture");
	public ShaderWrapper xStingPaletteShader = Helpers.cloneGenericPaletteShader("cStingPalette");
	public ShaderWrapper invisibleShader = Helpers.cloneShaderSafe("invisible");
	public ShaderWrapper zeroPaletteShader = Helpers.cloneGenericPaletteShader("hyperZeroPalette");
	public ShaderWrapper blackBusterZeroPaletteShader = Helpers.cloneGenericPaletteShader("hyperBusterZeroPalette");
	public ShaderWrapper nightmareZeroShader = Helpers.cloneGenericPaletteShader("paletteViralZero");
	public ShaderWrapper zeroAzPaletteShader = Helpers.cloneGenericPaletteShader("paletteAwakenedZero");
	public ShaderWrapper axlPaletteShader = Helpers.cloneShaderSafe("hyperaxl");
	public ShaderWrapper viralSigmaShader = Helpers.cloneShaderSafe("viralsigma");
	public ShaderWrapper viralSigmaShader2 = Helpers.cloneShaderSafe("viralsigma");
	public ShaderWrapper sigmaShieldShader = Helpers.cloneGenericPaletteShader("paletteSigma3Shield");
	public ShaderWrapper acidShader = Helpers.cloneShaderSafe("acid");
	public ShaderWrapper oilShader = Helpers.cloneShaderSafe("oil");
	public ShaderWrapper igShader = Helpers.cloneShaderSafe("igIce");
	public ShaderWrapper mvIgShader = Helpers.cloneShaderSafe("igIce");
	public ShaderWrapper infectedShader = Helpers.cloneShaderSafe("infected");
	public ShaderWrapper mvInfectedShader = Helpers.cloneShaderSafe("infected");
	public ShaderWrapper frozenCastleShader = Helpers.cloneShaderSafe("frozenCastle");
	public ShaderWrapper possessedShader = Helpers.cloneShaderSafe("possessed");
	public ShaderWrapper vaccineShader = Helpers.cloneShaderSafe("vaccine");
	public static ShaderWrapper darkHoldShader = Helpers.cloneShaderSafe("darkhold");
	public ShaderWrapper speedDevilShader = Helpers.cloneShaderSafe("speedDevilTrail");

	// Maverick shaders.
	// Duplicated mavericks are not a thing so this should not be a problem.
	public ShaderWrapper catfishChargeShader = Helpers.cloneGenericPaletteShader("paletteVoltCatfishCharge");
	public ShaderWrapper gatorArmorShader = Helpers.cloneShaderSafe("wheelgEaten");
	public ShaderWrapper spongeChargeShader = Helpers.cloneShaderSafe("wspongeCharge");

	// Projectile shaders.
	public ShaderWrapper timeSlowShader = Helpers.cloneShaderSafe("timeslow");
	public ShaderWrapper darkHoldScreenShader = Helpers.cloneShaderSafe("darkHoldScreen");
	// Charge Lv
	public static ShaderWrapper ZeroPinkC = Helpers.cloneGenericPaletteShader("zeroPinkCharge");
	public static ShaderWrapper ZeroGreenC = Helpers.cloneGenericPaletteShader("zeroGreenCharge");
	public static ShaderWrapper ZeroBlueC = Helpers.cloneGenericPaletteShader("zeroBlueCharge");
	public static ShaderWrapper XPinkC = Helpers.cloneGenericPaletteShader("xPinkCharge");
	public static ShaderWrapper XGreenC = Helpers.cloneGenericPaletteShader("xGreenCharge");
	public static ShaderWrapper XBlueC = Helpers.cloneGenericPaletteShader("xBlueCharge");
	public static ShaderWrapper XYellowC = Helpers.cloneGenericPaletteShader("xYellowCharge");
	public static ShaderWrapper XOrangeC = Helpers.cloneGenericPaletteShader("xOrangeCharge");
	public ShaderWrapper speedBurnerOrange = Helpers.cloneGenericPaletteShader("speedBurnerOrange");
	public ShaderWrapper speedBurnerGrey = Helpers.cloneGenericPaletteShader("speedBurnerGrey");
	public ShaderWrapper busterGoliath = Helpers.cloneGenericPaletteShader("busterGoliath");

	// Character specific data populated on RPC request
	//public ushort? charNetId;
	//public ushort? charRollingShieldNetId;
	//public float charXPos;
	//public float charYPos;
	//public int charXDir;
	public Dictionary<int, int> charNumToKills = new Dictionary<int, int>() { };

	public int hyperChargeSlot;
	public int xArmor1v1;
	public int? maverick1v1;
	public bool maverick1v1Spawned;

	public float possessedTime;
	public const float maxPossessedTime = 12;
	public Player possesser;

	public List<GrenadeProj> grenades = new List<GrenadeProj>();
	public List<ChillPIceStatueProj> iceStatues = new List<ChillPIceStatueProj>();
	public List<WSpongeSpike> seeds = new List<WSpongeSpike>();
	public List<Actor> mechaniloids = new List<Actor>();

	public ExplodeDieEffect? explodeDieEffect;
	public bool suicided;

	public bool[] headArmorsPurchased = new bool[] { false, false, false };
	public bool[] bodyArmorsPurchased = new bool[] { false, false, false };
	public bool[] armArmorsPurchased = new bool[] { false, false, false };
	public bool[] bootsArmorsPurchased = new bool[] { false, false, false };

	public float lastMashAmount;
	public int lastMashAmountSetFrame;

	// Netcode stuff.
	public long lastNetSendFrame;
	public long lastHostNetSendFrame;

	public bool is1v1MaverickX1() {
		return maverick1v1 <= 8;
	}

	public bool is1v1MaverickX2() {
		return maverick1v1 > 8 && maverick1v1 <= 17;
	}

	public bool is1v1MaverickX3() {
		return maverick1v1 > 17;
	}

	public bool is1v1MaverickFakeZero() {
		return maverick1v1 == 17;
	}

	public int getStartHeartTanks() {
		if (Global.level.isNon1v1Elimination() && Global.level.gameMode.playingTo < 3) {
			return 8;
		}
		if (Global.level.is1v1()) {
			return 8;
		}
		if (Global.level?.server?.customMatchSettings != null) {
			return Global.level.server.customMatchSettings.startHeartTanks;
		}

		return 0;
	}

	public int getStartHeartTanksForChar() {
		if (!Global.level.server.disableHtSt && Global.level?.server?.customMatchSettings == null && !Global.level.gameMode.isTeamMode) {
			int leaderKills = Global.level.getLeaderKills();
			if (leaderKills >= 32) return 8;
			if (leaderKills >= 28) return 7;
			if (leaderKills >= 24) return 6;
			if (leaderKills >= 20) return 5;
			if (leaderKills >= 16) return 4;
			if (leaderKills >= 12) return 3;
			if (leaderKills >= 8) return 2;
			if (leaderKills >= 4) return 1;
		}
		return 0;
	}

	public int getStartSubTanks() {
		if (Global.level?.server?.customMatchSettings != null) {
			return Global.level.server.customMatchSettings.startSubTanks;
		}
		return 0;
	}

	public int getStartSubTanksForChar() {
		if (!Global.level.server.disableHtSt &&
			Global.level.server?.customMatchSettings == null &&
			!Global.level.gameMode.isTeamMode
		) {
			int leaderKills = Global.level.getLeaderKills();
			if (leaderKills >= 32) return 4;
			if (leaderKills >= 24) return 3;
			if (leaderKills >= 16) return 2;
			if (leaderKills >= 8) return 1;
		}
		return 0;
	}

	public int getSameCharNum() {
		return -1;
	}

	public Player(
		string name, int id, int charNum, PlayerCharData playerData,
		bool isAI, bool ownedByLocalPlayer, int alliance, Input input, ServerPlayer serverPlayer
	) {
		this.name = name;
		this.id = id;
		curMaxNetId = getFirstAvailableNetId();
		curATransNetId = getStartNetId();
		this.alliance = alliance;
		newAlliance = alliance;
		this.isAI = isAI;

		// Iterate over each charID and populate.
		foreach (CharIds cid in Enum.GetValues(typeof(CharIds))) {
			int i = (int)cid;
			heartTanksMap[i] = 0;
			charCurrency[i] = 0;
			subTanksMap[i] = [];
		}

		if (getSameCharNum() != -1) {
			charNum = getSameCharNum();
		}
		if (charNum >= 210) {
			if (Global.level.is1v1()) {
				maverick1v1 = charNum - 210;
				charNum = (int)CharIds.Sigma;
			} else {
				charNum = (int)CharIds.Sigma;
				playerData.charNum = (int)CharIds.Sigma;
			}
		}

		this.charNum = charNum;
		newCharNum = charNum;
		this.input = input;
		this.ownedByLocalPlayer = ownedByLocalPlayer;

		xArmor1v1 = playerData?.armorSet ?? 1;
		if (Global.level.is1v1() && charNum == (int)CharIds.X) {
			legArmorNum = xArmor1v1;
			bodyArmorNum = xArmor1v1;
			helmetArmorNum = xArmor1v1;
			armArmorNum = xArmor1v1;
		}

		foreach (int key in charCurrency.Keys) {
			charCurrency[key] = getStartCurrency();
		}
		foreach (int key in heartTanksMap.Keys) {
			int htCount = getStartHeartTanksForChar();
			int altHtCount = getStartHeartTanks();
			if (altHtCount > htCount) {
				htCount = altHtCount;
			}
			heartTanksMap[key] = htCount;
		}
		foreach (int key in subTanksMap.Keys) {
			int stCount = key == charNum ? getStartSubTanksForChar() : getStartSubTanks();
			for (int i = 0; i < stCount; i++) {
				subTanksMap[key].Add(new SubTank());
			}
		}
		_maxHealth = getMaxHealth();

		aiArmorPath = new List<int>() { 1, 2, 3 }.GetRandomItem();
		aiArmorUpgradeOrder = new List<int>() { 0, 1, 2, 3 }.Shuffle();

		this.serverPlayer = serverPlayer;

		if (ownedByLocalPlayer && (!isAI || Global.level.isTraining())) {
			loadout = LoadoutData.createFromOptions(id);
			loadoutSet = true;
		} else {
			loadout = LoadoutData.createRandom(id);
			if (ownedByLocalPlayer) {
				loadoutSet = true;
			}
		}

		is1v1Combatant = !isSpectator;
	}

	public static int getHeartTankModifier() {
		return Global.level.server?.customMatchSettings?.heartTankHp ?? 1;
	}

	public float getMaverickMaxHp(MaverickModeId controlMode) {
		if (!Global.level.is1v1() && controlMode == MaverickModeId.TagTeam) {
			return MathF.Ceiling(
				(getModifiedHealth(20) + heartTanks * getHeartTankModifier()) * getHpMod()
			);
		}
		if (controlMode == MaverickModeId.Striker) {
			return MathF.Ceiling(getModifiedHealth(16) * getHpMod());
		}
		return MathF.Ceiling(getModifiedHealth(24) * getHpMod());
	}

	public bool hasAllItems() {
		return (
			(subtanks.Count >= UpgradeMenu.getMaxSubTanks() || subtanks.Count >= 1) &&
			(heartTanks >= UpgradeMenu.getMaxHeartTanks() || heartTanks >= 8)
		);
	}

	public static float getHpMod() {
		return Global.customSettings?.healthModifier ?? 1;
	}

	public static decimal getHpDMod() {
		return (decimal)getHpMod();
	}

	public static float getBaseHp() {
		return Global.customSettings?.baseHp ?? 16;
	}

	public static float getHealthModifier() {
		return Global.customSettings?.healthModifier ?? 1;
	}

	public static int getModifiedHealth(float health) {
		if (Global.customSettings != null) {
			float retHp = getBaseHp();
			float extraHP = health - 16;

			float hpMulitiplier = getBaseHp() / 16;
			retHp += MathF.Ceiling(extraHP * hpMulitiplier);

			if (retHp < 1) {
				retHp = 1;
			}
			return MathInt.Ceiling(retHp);
		}
		return MathInt.Ceiling(health);
	}

	public float getDamageModifier() {
		return 1;
	}

	public float getMaxHealth() {
		// 1v1 is the only mode without possible heart tanks/sub tanks
		if (Global.level.is1v1()) {
			return MathF.Ceiling(getModifiedHealth(28) * getHpMod());
		}
		int bonus = 0;
		if (isSigma) {
			bonus = 4;
		}
		return MathF.Ceiling(
			(getModifiedHealth(16 + bonus) + heartTanks * getHeartTankModifier()) * getHpMod()
		);
	}

	public void creditHealing(float healAmount) {
		teamHealAmount += healAmount;
		if (teamHealAmount >= 16) {
			teamHealAmount = 0;
			currency++;
		}
	}

	public void applyLoadoutChange() {
		loadout = LoadoutData.createFromOptions(id);
		if (Global.level.is1v1() && isSigma) {
			if (maverick1v1 != null) loadout.sigmaLoadout.commandMode = 3;
			else loadout.sigmaLoadout.commandMode = 2;
		}
		syncLoadout();
	}

	public void syncLoadout() {
		RPC.broadcastLoadout.sendRpc(this);
	}

	public int? teamAlliance {
		get {
			if (Global.level.gameMode.isTeamMode) {
				return alliance;
			}
			return null;
		}
	}

	public int getHudLifeSpriteIndex() {
		return charNum + (maverick1v1 ?? -1) + 1;
	}

	public const int netIdsPerPlayer = 2000;

	// The first net id this player could possibly own. This includes the "reserved" ones
	public ushort getStartNetId() {
		return (ushort)(Level.firstNormalNetId + (ushort)(id * netIdsPerPlayer));
	}

	public static int? getPlayerIdFromCharNetId(ushort charNetId) {
		int netIdInt = charNetId;
		int maxIdInt = Level.firstNormalNetId;
		int diff = (netIdInt - maxIdInt);
		if (diff < 0) {
			return null;
		}
		if (diff % netIdsPerPlayer != 0) {
			return null;
		}
		netIdInt -= maxIdInt;
		return netIdInt / netIdsPerPlayer;
	}

	// First available unreserved net id for general instantiation use of new objects
	public ushort getFirstAvailableNetId() {
		// +0 = Char
		// +1 = Ride armor (GM19 changed this is not a RA anymore)
		return (ushort)(getStartNetId() + 10);
	}

	public ushort getNextATransNetId() {
		// If a non-local call this we messed up bad.
		if (!ownedByLocalPlayer) {
			throw new Exception("Non-local player attemtped to move a character NetID");
		}
		if (curATransNetId < getStartNetId()) {
			curATransNetId = getStartNetId();
		}
		ushort retId = curATransNetId;
		curATransNetId++;
		if (curATransNetId >= getStartNetId() + 10) {
			curATransNetId = getStartNetId();
		}
		return retId;
	}

	// Usually, only the main player is allowed to get the next actor net id. 
	// The exception is if you call setNextActorNetId() first. The assert checks for that in debug.
	public ushort getNextActorNetId(bool allowNonMainPlayer = false) {
		// If a non-local call this we messed up bad.
		if (!ownedByLocalPlayer) {
			throw new Exception("Non-local player attemtped to move a proj NetID");
		}
		// Increase by 1 normall.
		int retId = curMaxNetId;
		curMaxNetId++;
		// Use this to avoid duplicates.
		if (ownedByLocalPlayer) {
			while (
				Global.level.actorsById.GetValueOrDefault(curMaxNetId) != null &&
				curMaxNetId <= getStartNetId() + netIdsPerPlayer
			) {
				// Overwrite if destroyed.
				if (Global.level.actorsById[curMaxNetId].destroyed) {
					break;
				}
				curMaxNetId++;
			}
		}
		if (curMaxNetId >= getStartNetId() + netIdsPerPlayer) {
			curMaxNetId = getFirstAvailableNetId();
		}
		return (ushort)retId;
	}

	public void setNextActorNetId(ushort curMaxNetId) {
		this.curMaxNetId = curMaxNetId;
	}

	public bool isCrouchHeld() {
		if (character == null) {
			return false;
		}
		if (character.rideArmorPlatform != null) {
			return true;
		}
		if (character is not Axl || Options.main.axlAimMode == 2) {
			return input.isHeld(Control.Down, this);
		}
		if (input.isHeld(Control.AxlCrouch, this)) {
			return true;
		}
		if (!Options.main.axlSeparateAimDownAndCrouch) {
			return input.isHeld(Control.Down, this);
		}
		if (Options.main.axlAimMode == 1) {
			return input.isHeld(Control.Down, this) && !input.isHeld(Control.AimAngleDown, this);
		} else {
			return input.isHeld(Control.Down, this) && !input.isHeld(Control.AimDown, this);
		}
	}

	public void update() {
		for (int i = copyShotDamageEvents.Count - 1; i >= 0; i--) {
			if (Global.time - copyShotDamageEvents[i].time > 2) {
				copyShotDamageEvents.RemoveAt(i);
			}
		}
		for (int i = grenades.Count - 1; i >= 0; i--) {
			if (grenades[i].destroyed || grenades[i] == null) {
				grenades.RemoveAt(i);
			}
		}
		readyTime += Global.spf;
		if (readyTime >= maxReadyTime) {
			readyTextOver = true;
		}
		if (Global.canControlKillscore &&
			Global.floorFrameCount % 240 == 0 &&
			lastHostNetSendFrame != Global.floorFrameCount
		) {
			lastHostNetSendFrame = Global.floorFrameCount;
			RPC.updatePlayer.sendRpc(this);
		}
		if (!ownedByLocalPlayer) {
			return;
		}
		if (Global.level.gameMode.isOver && aiTakeover) {
			aiTakeover = false;
			isAI = false;
			if (character != null) character.ai = null;
		}
		if (!Global.level.gameMode.isOver) {
			respawnTime -= Global.spf;
		}

		if (character == null && respawnTime <= 0 && eliminated()) {
			if (Global.serverClient != null && isMainPlayer) {
				RPC.makeSpectator.sendRpc(id, true);
			} else {
				isSpectator = true;
			}
			return;
		}
		vileFormToRespawnAs = 0;
		hyperSigmaRespawn = false;

		if (character is Vile vile) {
			if (isSelectingRA()) {
				int maxRAIndex = 4;
				if (input.isPressedMenu(Control.MenuLeft)) {
					selectedRAIndex--;
					if (selectedRAIndex < 0) selectedRAIndex = maxRAIndex;
				} else if (input.isPressedMenu(Control.MenuRight)) {
					selectedRAIndex++;
					if (selectedRAIndex > maxRAIndex) selectedRAIndex = 0;
				}
			}
			if (canReviveVile()) {
				if (input.isPressed(Control.Special1, this) || Global.shouldAiAutoRevive) {
					reviveVile(false);
				} else if (input.isPressed(Control.Special2, this) && !lastDeathWasVileMK2) {
					reviveVile(true);
				}
			}
		} else if (character is BaseSigma) {
			if (canReviveSigma(out var spawnPoint, 2) &&
				(input.isPressed(Control.Special2, this) ||
				Global.level.isHyper1v1() ||
				Global.shouldAiAutoRevive
			)
			) {
				reviveSigma(loadout.sigmaLoadout.sigmaForm, spawnPoint);
			}
		} else if (character is MegamanX) {
			if (canReviveX() && (input.isPressed(Control.Special2, this) || Global.shouldAiAutoRevive)) {
				reviveX();
			}
		}

		// Never spawn a character if it already exists
		if (character == null && ownedByLocalPlayer) {
			if (!warpedInOnce && firstSpawn == null) {
				firstSpawn = Global.level.getSpawnPoint(this, true);
				Global.level.camera.changeCenter(
					MathInt.Round(firstSpawn.pos.x),
					MathInt.Round(firstSpawn.getGroundY())
				);
			}
			if (shouldRespawn()) {
				ushort charNetId = getNextATransNetId();

				if (Global.level.gameMode.spawnOnAlly && warpedInOnce) {
					List<Player> spawnPoints = Global.level.players.FindAll(
						p => p.teamAlliance == teamAlliance && p.character?.alive == true
					);
					if (spawnPoints.Count != 0) {
						Character randomChar = spawnPoints[
							Helpers.randomRange(0, spawnPoints.Count - 1)
						].character!;
						Point warpInPos = Global.level.getGroundPosNoKillzone(
							randomChar.pos, Global.screenH
						) ?? randomChar.pos;
						spawnCharAtPoint(
							newCharNum, getCharSpawnData(newCharNum),
							warpInPos, randomChar.xDir, charNetId, true
						);
					} else {
						SpawnPoint spawnPoint = firstSpawn ?? Global.level.getSpawnPoint(this, false);
						firstSpawn = null;
						int spawnPointIndex = Global.level.spawnPoints.IndexOf(spawnPoint);
						spawnCharAtSpawnIndex(spawnPointIndex, charNetId, true);
					}
				} else {
					SpawnPoint spawnPoint = firstSpawn ?? Global.level.getSpawnPoint(this, false);
					firstSpawn = null;
					int spawnPointIndex = Global.level.spawnPoints.IndexOf(spawnPoint);
					spawnCharAtSpawnIndex(spawnPointIndex, charNetId, true);
				}
			}
		}

		updateWeapons();
	}

	public bool eliminated() {
		if (Global.level.gameMode is Elimination || Global.level.gameMode is TeamElimination) {
			if (!isSpectator && (deaths >= Global.level.gameMode.playingTo || (Global.level.isNon1v1Elimination() && serverPlayer?.joinedLate == true))) {
				return true;
			}
		}
		return false;
	}

	public bool shouldRespawn() {
		if (character != null ||
			!ownedByLocalPlayer || isSpectator ||
			eliminated() || !readyTextOver ||
			!Global.level.gameMode.canRespawn()
		) {
			return false;
		}
		if (!spawnedOnce) {
			spawnedOnce = true;
			return true;
		}
		if (Global.level.gameMode.forceRespawn()) { return true; }
		if (respawnTime > 0) {
			return false;
		}
		if (isAI) { return true; }
		if (Global.level.is1v1()) { return true; }


		if (!Menu.inMenu && input.isPressedMenu(Control.MenuConfirm)) {
			return true;
		}
		if (respawnTime < -10) {
			return true;
		}
		return false;
	}

	public void spawnCharAtSpawnIndex(int spawnPointIndex, ushort charNetId, bool sendRpc) {
		if (Global.level.spawnPoints == null || spawnPointIndex >= Global.level.spawnPoints.Count) {
			return;
		}

		var spawnPoint = Global.level.spawnPoints[spawnPointIndex];

		spawnCharAtPoint(
			newCharNum, getCharSpawnData(newCharNum),
			new Point(spawnPoint.pos.x, spawnPoint.getGroundY()), spawnPoint.xDir, charNetId, sendRpc
		);
	}

	public byte[] getCharSpawnData(int charNum, bool sendData = true, LoadoutData? loadout = null) {
		if (ownedByLocalPlayer && sendData && !isBot) {
			applyLoadoutChange();
			syncLoadout();
		}
		// Loadout null check.
		loadout ??= this.loadout;
		// Get data.
		if (charNum == (int)CharIds.X) {
			return [
				(byte)loadout.xLoadout.weapon1,
				(byte)loadout.xLoadout.weapon2,
				(byte)loadout.xLoadout.weapon3,
				(byte)loadout.xLoadout.melee
			];
		}
		if (charNum == (int)CharIds.Axl) {
			return [
				(byte)loadout.axlLoadout.weapon2,
				(byte)loadout.axlLoadout.weapon3,
				(byte)loadout.axlLoadout.hyperMode
			];
		}
		if (charNum == (int)CharIds.Sigma) {
			return [
				(byte)loadout.sigmaLoadout.sigmaForm,
				(byte)loadout.sigmaLoadout.maverick1,
				(byte)loadout.sigmaLoadout.maverick2,
				(byte)loadout.sigmaLoadout.commandMode
			];
		}
		return [];
	}

	public Character? spawnCharAtPoint(
		int spawnCharNum, byte[] extraData,
		Point pos, int xDir, ushort charNetId, bool sendRpc,
		bool isMainChar = true, bool forceSpawn = false,
		bool isWarpIn = true, bool addToLevel = true
	) {
		if (sendRpc) {
			RPC.spawnCharacter.sendRpc(spawnCharNum, extraData, pos, xDir, id, charNetId);
		}
		if (Global.level.gameMode.isTeamMode) {
			alliance = newAlliance;
		}

		// Skip if a is a main character and it already exists.
		// Or if we are creating a character with the same netId as the current one.
		if (!forceSpawn && isMainChar && character != null || charNetId == character?.netId) {
			return null;
		}
		// ONRESPAWN, SPAWN, RESPAWN, ON RESPAWN, ON SPAWN LOGIC, SPAWNLOGIC
		if (isMainChar) {
			charNum = (CharIds)spawnCharNum switch {
				CharIds.RagingChargeX => (int)CharIds.X,
				CharIds.WolfSigma => (int)CharIds.Sigma,
				CharIds.ViralSigma => (int)CharIds.Sigma,
				CharIds.KaiserSigma => (int)CharIds.Sigma,
				_ => spawnCharNum
			};
			if (isMainPlayer) {
				previousLoadout = loadout;
				applyLoadoutChange();
				hyperChargeSlot = Global.level.is1v1() ? 0 : Options.main.hyperChargeSlot;
				currentMaverickCommand = (
					Options.main.maverickStartFollow ? MaverickAIBehavior.Follow : MaverickAIBehavior.Defend
				);
			} else if (ownedByLocalPlayer && isBot && Global.level.isTraining()) {
				previousLoadout = loadout;
				applyLoadoutChange();
				hyperChargeSlot = Global.level.is1v1() ? 0 : Options.main.hyperChargeSlot;
				currentMaverickCommand = (
					Options.main.maverickStartFollow ? MaverickAIBehavior.Follow : MaverickAIBehavior.Defend
				);
			}
			newCharNum = spawnCharNum;
			charNum = spawnCharNum;
			spawnedOnce = true;
			spawnedOnceAlt = true;
		}
		assassinHitPos = null;

		if (ownedByLocalPlayer) {
			lastDamagedCharacter = null;
		}
		Character newChar;
		bool isNonMain = !isMainChar;
		int htCount = getHeartTanks(spawnCharNum);
		// X.
		if (spawnCharNum == (int)CharIds.X) {
			XLoadout xLoadout = new() {
				weapon1 = extraData[0],
				weapon2 = extraData[1],
				weapon3 = extraData[2],
				melee = extraData[3]
			};

			if (isMainChar) {
				loadout.xLoadout = xLoadout;
			}
			newChar = new MegamanX(
				this, pos.x, pos.y, xDir,
				false, charNetId, ownedByLocalPlayer,
				loadout: xLoadout, isWarpIn: isWarpIn,
				heartTanks: htCount, isATrans: isNonMain
			);
		}
		// Saber Zero.
		else if (spawnCharNum == (int)CharIds.Zero) {
			newChar = new Zero(
				this, pos.x, pos.y, xDir,
				false, charNetId, ownedByLocalPlayer,
				isWarpIn: isWarpIn, heartTanks: htCount,
				isATrans: isNonMain
			);
		}
		// Vile.
		else if (spawnCharNum == (int)CharIds.Vile) {
			bool mk2VileOverride = Global.level.isHyperMatch();

			newChar = new Vile(
				this, pos.x, pos.y, xDir, false, charNetId,
				ownedByLocalPlayer, mk2VileOverride: mk2VileOverride,
				isWarpIn: isWarpIn, heartTanks: htCount,
				isATrans: isNonMain
			);
		}
		// GM19 Axl.
		else if (spawnCharNum == (int)CharIds.Axl) {
			AxlLoadout axlLoadout = loadout.axlLoadout?.clone() ?? new();
			axlLoadout.weapon2 = extraData[0];
			axlLoadout.weapon3 = extraData[1];
			axlLoadout.hyperMode = extraData[2];

			if (isMainChar) {
				loadout.axlLoadout = axlLoadout;
			}
			newChar = new Axl(
				this, pos.x, pos.y, xDir,
				false, charNetId, ownedByLocalPlayer,
				isWarpIn: isWarpIn, loadout: axlLoadout,
				heartTanks: htCount, isATrans: isNonMain
			);
		}
		// Sigma.
		else if (spawnCharNum == (int)CharIds.Sigma) {
			SigmaLoadout sigmaLoadout = loadout.sigmaLoadout?.clone() ?? new();
			int sigmaForm = extraData[0];
			sigmaLoadout.sigmaForm = extraData[0];
			sigmaLoadout.maverick1 = extraData[1];
			sigmaLoadout.maverick2 = extraData[2];
			sigmaLoadout.commandMode = extraData[3];

			if (isMainChar) {
				loadout.sigmaLoadout = sigmaLoadout;
			}

			if (sigmaForm == 2) {
				newChar = new Doppma(
					this, pos.x, pos.y, xDir,
					false, charNetId, ownedByLocalPlayer,
					isWarpIn: isWarpIn, loadout: sigmaLoadout,
					heartTanks: htCount, isATrans: isNonMain
				);
			} else if (sigmaForm == 1) {
				newChar = new NeoSigma(
					this, pos.x, pos.y, xDir,
					false, charNetId, ownedByLocalPlayer,
					isWarpIn: isWarpIn, loadout: sigmaLoadout,
					heartTanks: htCount, isATrans: isNonMain
				);
			} else {
				newChar = new CmdSigma(
					this, pos.x, pos.y, xDir,
					false, charNetId, ownedByLocalPlayer,
					isWarpIn: isWarpIn, loadout: sigmaLoadout,
					heartTanks: htCount, isATrans: isNonMain
				);
			}
		}
		// Buster Zero.
		else if (spawnCharNum == (int)CharIds.BusterZero) {
			newChar = new BusterZero(
				this, pos.x, pos.y, xDir,
				false, charNetId, ownedByLocalPlayer,
				isWarpIn: isWarpIn,
				heartTanks: htCount, isATrans: isNonMain
			);
		}
		// Punchy Zero.
		else if (spawnCharNum == (int)CharIds.PunchyZero) {
			newChar = new PunchyZero(
				this, pos.x, pos.y, xDir,
				false, charNetId, ownedByLocalPlayer,
				isWarpIn: isWarpIn, heartTanks: htCount,
				isATrans: isNonMain
			);
		}
		// Kaiser Sigma (Hypermode)
		else if (spawnCharNum == (int)CharIds.KaiserSigma) {
			newChar = new KaiserSigma(
				this, pos.x, pos.y, xDir,
				false, charNetId, ownedByLocalPlayer,
				isRevive: true, isWarpIn: isWarpIn, heartTanks: htCount,
				isATrans: isNonMain
			);
		}
		// Wolf Sigma (Hypermode)
		else if (spawnCharNum == (int)CharIds.WolfSigma) {
			newChar = new WolfSigma(
				this, pos.x, pos.y, xDir,
				false, charNetId, ownedByLocalPlayer,
				isRevive: true, isWarpIn: isWarpIn, heartTanks: htCount,
				isATrans: isNonMain
			);
		}
		// Raging Charge X.
		else if (spawnCharNum == (int)CharIds.RagingChargeX) {
			newChar = new RagingChargeX(
				this, pos.x, pos.y, xDir,
				false, charNetId, ownedByLocalPlayer,
				isWarpIn: isWarpIn, heartTanks: htCount,
				isATrans: isNonMain
			);
		}
		// Error out if invalid id.
		else {
			throw new Exception("Error: Non-valid char ID: " + spawnCharNum);
		}
		// Do this once char has spawned and is not null.
		if (isMainChar) {
			configureWeapons(newChar);
			character = newChar;
			lastCharacter = newChar;
			lastHudChar = newChar;
			if (!ownedByLocalPlayer) {
				warpedInOnce = true;
			}
			character.linkedRideArmor = lastLinkedRide;
		}
		// Hyper mode overrides (POST)
		if (Global.level.isHyperMatch() && ownedByLocalPlayer) {
			if (newChar is MegamanX mmx) {
				mmx.hasUltimateArmor = true;
				if (!weapons.Any(w => w is HyperNovaStrike)) {
					weapons.Add(new HyperNovaStrike());
				}
			}
			if (newChar is Zero zero) {
				if (loadout.zeroLoadout.hyperMode == 0) {
					zero.isBlack = true;
				} else if (loadout.zeroLoadout.hyperMode == 1) {
					zero.awakenedPhase = 1;
				} else {
					zero.isViral = true;
				}
			}
			if (newChar is Axl axl) {
				if (loadout.axlLoadout?.hyperMode != 0) {
					axl.stingChargeTime = 8;
					axl.hyperAxlUsed = true;
					currency = 9999; // GSU: wat | Gacel: Really WTF.
				} else {
					axl.whiteAxlTime = 100000;
					axl.hyperAxlUsed = true;
					var db = new DoubleBullet();
					weapons[0] = db;
				}
			}
			if (newChar is PunchyZero pzero) {
				if (pzero.loadout.hyperMode == 0) {
					pzero.isBlack = true;
				} else if (pzero.loadout.hyperMode == 1) {
					pzero.awakenedPhase = 1;
				} else {
					pzero.isViral = true;
				}
			}
			if (newChar is BusterZero bzero) {
				bzero.isBlackZero = true;
			}
		}
		if (isAI) {
			newChar.addAI();
		}
		if (newChar.rideArmor != null) {
			newChar.rideArmor.xDir = xDir;
		}
		if (isMainChar && ownedByLocalPlayer) {
			if (isMainPlayer && isCamPlayer) {
				Global.level.camera.changeCenter(newChar.getCamCenterPos());
				//console.log(Global.level.camX + "," + Global.level.camY);
			}
			warpedInOnce = true;
		}
		return newChar;
	}

	public void startPossess(Player possesser, bool sendRpc = false) {
		possessedTime = maxPossessedTime;
		this.possesser = possesser;
		if (sendRpc) {
			RPC.possess.sendRpc(possesser.id, id, false);
		}
	}

	public void possesseeUpdate() {
		if (Global.isOnFrameCycle(60) && character != null) {
			character.damageHistory.Add(
				new DamageEvent(possesser, 136, (int)ProjIds.Sigma2ViralPossess, true, Global.time)
			);
		}

		float myMashValue = mashValue();
		possessedTime -= myMashValue;
		if (possessedTime < 0) {
			possessedTime = 0;
			RPC.possess.sendRpc(0, id, true);
		}
	}

	public void possesserUpdate() {
		if (character == null || character.destroyed) return;

		// Held section
		input.possessedControlHeld[Control.Left] = Global.input.isHeld(Control.Left, Global.level.mainPlayer);
		input.possessedControlHeld[Control.Right] = Global.input.isHeld(Control.Right, Global.level.mainPlayer);
		input.possessedControlHeld[Control.Up] = Global.input.isHeld(Control.Up, Global.level.mainPlayer);
		input.possessedControlHeld[Control.Down] = Global.input.isHeld(Control.Down, Global.level.mainPlayer);
		input.possessedControlHeld[Control.Jump] = Global.input.isHeld(Control.Jump, Global.level.mainPlayer);
		input.possessedControlHeld[Control.Dash] = Global.input.isHeld(Control.Dash, Global.level.mainPlayer);
		input.possessedControlHeld[Control.Shoot] = Global.input.isHeld(Control.Shoot, Global.level.mainPlayer);
		input.possessedControlHeld[Control.Special1] = Global.input.isHeld(Control.Special1, Global.level.mainPlayer);
		input.possessedControlHeld[Control.Taunt] = Global.input.isHeld(Control.Taunt, Global.level.mainPlayer);

		byte inputHeldByte = Helpers.boolArrayToByte(new bool[] {
				input.possessedControlHeld[Control.Left],
				input.possessedControlHeld[Control.Right],
				input.possessedControlHeld[Control.Up],
				input.possessedControlHeld[Control.Down],
				input.possessedControlHeld[Control.Jump],
				input.possessedControlHeld[Control.Dash],
				input.possessedControlHeld[Control.Shoot],
				input.possessedControlHeld[Control.Special1],
				//input.possessedControlHeld[Control.Taunt],
				//false,
		});

		// Pressed section
		input.possessedControlPressed[Control.Left] = Global.input.isPressed(Control.Left, Global.level.mainPlayer);
		input.possessedControlPressed[Control.Right] = Global.input.isPressed(Control.Right, Global.level.mainPlayer);
		input.possessedControlPressed[Control.Up] = Global.input.isPressed(Control.Up, Global.level.mainPlayer);
		input.possessedControlPressed[Control.Down] = Global.input.isPressed(Control.Down, Global.level.mainPlayer);
		input.possessedControlPressed[Control.Jump] = Global.input.isPressed(Control.Jump, Global.level.mainPlayer);
		input.possessedControlPressed[Control.Dash] = Global.input.isPressed(Control.Dash, Global.level.mainPlayer);
		input.possessedControlPressed[Control.Taunt] = Global.input.isPressed(Control.Taunt, Global.level.mainPlayer);
		input.possessedControlPressed[Control.Taunt] = Global.input.isPressed(Control.Taunt, Global.level.mainPlayer);
		input.possessedControlPressed[Control.Shoot] = Global.input.isPressed(Control.Shoot, Global.level.mainPlayer);
		input.possessedControlPressed[Control.Special1] = Global.input.isPressed(Control.Special1, Global.level.mainPlayer);

		byte inputPressedByte = Helpers.boolArrayToByte(new bool[] {
				input.possessedControlPressed[Control.Left],
				input.possessedControlPressed[Control.Right],
				input.possessedControlPressed[Control.Up],
				input.possessedControlPressed[Control.Down],
				input.possessedControlPressed[Control.Jump],
				input.possessedControlPressed[Control.Dash],
				input.possessedControlPressed[Control.Shoot],
				input.possessedControlPressed[Control.Special1],
				//input.possessedControlPressed[Control.Taunt],
				//false,
		});

		RPC.syncPossessInput.sendRpc(id, inputHeldByte, inputPressedByte);
	}

	public void unpossess(bool sendRpc = false) {
		possessedTime = 0;
		possesser = null;
		input.possessedControlHeld.Clear();
		input.possessedControlPressed.Clear();
		if (sendRpc) {
			RPC.possess.sendRpc(0, id, true);
		}
	}

	public bool isPossessed() {
		return possessedTime > 0;
	}

	public bool canBePossessed() {
		if (character == null || character.destroyed) return false;
		if (character.isStatusImmune()) return false;
		if (character.flag != null) return false;
		if (possessedTime > 0) return false;
		return true;
	}

	public Character startAtransNet(Character? oldChar, RPCAxlDisguiseJson data) {
		if (oldChar == null) {
			throw new Exception("Error, A-Trans activated on null character.");
		}
		disguise = new Disguise(data.targetName);
		charNum = data.charNum;

		// If somehow even after all the safeguards fail we use the default loadout.
		data.loadout ??= new();
		// Set up A-Trans loadout.
		atransLoadout = data.loadout;
		LoadoutData atLoadout = atransLoadout;

		// Change character.
		Character? retChar;

		// X.
		if (data.charNum == (int)CharIds.X) {
			if (charNum == (int)CharIds.X) {
				atLoadout.xLoadout.weapon1 = data.extraData[0];
				atLoadout.xLoadout.weapon2 = data.extraData[1];
				atLoadout.xLoadout.weapon3 = data.extraData[2];
				atLoadout.xLoadout.melee = data.extraData[3];
			}
			retChar = new MegamanX(
				this, oldChar.pos.x, oldChar.pos.y, oldChar.xDir,
				true, data.dnaNetId, false, isWarpIn: false,
				loadout: atLoadout.xLoadout.clone(),
				heartTanks: oldChar.heartTanks, isATrans: true
			) {
				hasUltimateArmor = data.extraData[2] == 1
			};
		}
		// Saber Zero.
		else if (data.charNum == (int)CharIds.Zero) {
			retChar = new Zero(
				this, oldChar.pos.x, oldChar.pos.y, oldChar.xDir,
				true, data.dnaNetId, false, isWarpIn: false,
				loadout: atLoadout.zeroLoadout.clone()
			);
		}
		// Vile.
		else if (data.charNum == (int)CharIds.Vile) {
			retChar = new Vile(
				this, oldChar.pos.x, oldChar.pos.y, oldChar.xDir,
				true, data.dnaNetId, false, isWarpIn: false,
				mk2VileOverride: data.extraData[0] == 1, mk5VileOverride: data.extraData[0] == 2,
				loadout: atLoadout.vileLoadout.clone(),
				heartTanks: oldChar.heartTanks, isATrans: true
			);
		}
		// Axl.
		else if (data.charNum == (int)CharIds.Axl) {
			AxlLoadout axlLoadout = new() {
				weapon2 = data.extraData[0],
				weapon3 = data.extraData[1],
				hyperMode = data.extraData[2],
			};
			retChar = new Axl(
				this, oldChar.pos.x, oldChar.pos.y, oldChar.xDir,
				true, data.dnaNetId, false, isWarpIn: false,
				loadout: axlLoadout,
				heartTanks: oldChar.heartTanks, isATrans: true
			);
		}
		// Sigma.
		else if (data.charNum == (int)CharIds.Sigma) {
			SigmaLoadout sigmaLoadout = new() {
				sigmaForm = data.extraData[0],
				maverick1 = data.extraData[1],
				maverick2 = data.extraData[2],
				commandMode = data.extraData[3]
			};
			if (data.extraData[0] == 2) {
				retChar = new Doppma(
					this, oldChar.pos.x, oldChar.pos.y, oldChar.xDir,
					true, data.dnaNetId, false, isWarpIn: false,
					loadout: sigmaLoadout,
					heartTanks: oldChar.heartTanks, isATrans: true
				);
			} else if (data.extraData[0] == 1) {
				retChar = new NeoSigma(
					this, oldChar.pos.x, oldChar.pos.y, oldChar.xDir,
					true, data.dnaNetId, false, isWarpIn: false,
					loadout: sigmaLoadout,
					heartTanks: oldChar.heartTanks, isATrans: true
				);
			} else {
				retChar = new CmdSigma(
					this, oldChar.pos.x, oldChar.pos.y, oldChar.xDir,
					true, data.dnaNetId, false, isWarpIn: false,
					loadout: sigmaLoadout,
					heartTanks: oldChar.heartTanks, isATrans: true
				);
			}
		}
		// Buster Zero.
		else if (data.charNum == (int)CharIds.BusterZero) {
			retChar = new BusterZero(
				this, oldChar.pos.x, oldChar.pos.y, oldChar.xDir,
				true, data.dnaNetId, false, isWarpIn: false,
				heartTanks: oldChar.heartTanks, isATrans: true
			);
		}
		// Punchy Zero.
		else if (data.charNum == (int)CharIds.PunchyZero) {
			retChar = new PunchyZero(
				this, oldChar.pos.x, oldChar.pos.y, oldChar.xDir,
				true, data.dnaNetId, oldChar.ownedByLocalPlayer, isWarpIn: false,
				loadout: atLoadout.pzeroLoadout.clone(),
				heartTanks: oldChar.heartTanks, isATrans: true
			);
		}
		// Kaiser Sigma.
		else if (data.charNum == (int)CharIds.KaiserSigma) {
			retChar = new KaiserSigma(
				this, oldChar.pos.x, oldChar.pos.y, oldChar.xDir,
				true, data.dnaNetId, false, isWarpIn: false,
				heartTanks: oldChar.heartTanks, isATrans: true
			);
		}
		// Wolf Sigma.
		else if (data.charNum == (int)CharIds.WolfSigma) {
			retChar = new WolfSigma(
				this, oldChar.pos.x, oldChar.pos.y, oldChar.xDir,
				true, data.dnaNetId, false, isWarpIn: false,
				heartTanks: oldChar.heartTanks, isATrans: true
			);
		}
		// Raging Charge X
		else if (data.charNum == (int)CharIds.RagingChargeX) {
			retChar = new RagingChargeX(
				this, oldChar.pos.x, oldChar.pos.y, oldChar.xDir,
				true, data.dnaNetId, false, isWarpIn: false,
				heartTanks: oldChar.heartTanks, isATrans: true
			);
		} else {
			throw new Exception("Error: Non-valid char ID: " + data.charNum);
		}

		// Status effects.
		retChar.burnTime = oldChar.burnTime;
		retChar.acidTime = oldChar.acidTime;
		retChar.oilTime = oldChar.oilTime;
		retChar.igFreezeProgress = oldChar.igFreezeProgress;
		retChar.virusTime = oldChar.virusTime;

		// Hit cooldowns.
		retChar.projectileCooldown = oldChar.projectileCooldown;
		retChar.flinchCooldown = oldChar.flinchCooldown;

		// Change character.
		oldChar.cleanupBeforeTransform();
		Global.level.removeGameObject(oldChar);
		return retChar;
	}

	public void startAtransMain(DNACore dnaCore, ushort dnaNetId) {
		if (character == null) {
			return;
		}
		character = startAtrans(character, dnaCore, dnaNetId);
		atransLoadout = dnaCore.loadout;
		disguise = new Disguise(dnaCore.name);
	}

	[return: NotNullIfNotNull(nameof(oldChar))]
	public Character? startAtrans(Character? oldChar, DNACore dnaCore, ushort dnaNetId) {
		// Return null if we sent a dead char.
		if (oldChar == null) {
			return null;
		}
		// Flag to enable vanilla A-Trans behaviour.
		bool oldATrans = Global.level.server?.customMatchSettings?.oldATrans == true;

		// Reload weapons at transform if not used before.
		if ((!dnaCore.usedOnce || oldATrans) && weapons != null) {
			foreach (var weapon in weapons) {
				if (!weapon.isCmWeapon()) {
					weapon.ammo = weapon.maxAmmo;
				}
			}
		}

		// Old A-Trans could not copy Raging Charge or Sigma hypermodes.
		if (oldATrans) {
			if (dnaCore.charNum == (int)CharIds.RagingChargeX) {
				dnaCore.charNum = (int)CharIds.X;
			} else if (dnaCore.charNum == (int)CharIds.KaiserSigma) {
				dnaCore.charNum = (int)CharIds.Sigma;
			} else if (dnaCore.charNum == (int)CharIds.WolfSigma) {
				dnaCore.charNum = (int)CharIds.Sigma;
			}
		}

		// Transform.
		int spawnCharNum = dnaCore.charNum;

		// Vile
		bool isVileMK2 = false;
		bool isVileMK5 = false;
		if (spawnCharNum == (int)CharIds.Vile) {
			isVileMK2 = dnaCore.hyperMode == DNACoreHyperMode.VileMK2;
			isVileMK5 = dnaCore.hyperMode == DNACoreHyperMode.VileMK5;
		}
		// Axl transfers hypermode.
		if (spawnCharNum == (int)CharIds.Axl && oldChar is Axl ownAxl) {
			dnaCore.loadout.axlLoadout.hyperMode = ownAxl.loadout.hyperMode;
		}
		// If somehow the DNA core loadout is null we copy current one.
		dnaCore.loadout ??= loadout.clone(id);

		// Send data if local.
		if (ownedByLocalPlayer) {
			byte[] extraData = getCharSpawnData(dnaCore.charNum, false, dnaCore.loadout);
			if (dnaCore.charNum == (int)CharIds.Vile) {
				extraData = new byte[1];
				if (isVileMK2) {
					extraData[0] = 1;
				}
				if (isVileMK5) {
					extraData[0] = 2;
				}
			}
			string json = JsonConvert.SerializeObject(
				new RPCAxlDisguiseJson(
					0, false, id, dnaCore.name, dnaCore.charNum,
					dnaCore.loadout, dnaNetId, extraData
				)
			);
			Global.serverClient?.rpc(RPC.axlDisguise, json);
		}

		// Set up backup loadout for netcode.
		LoadoutData atLoadout = dnaCore.loadout;

		// Spawn character.
		Character? retChar = null;
		// X
		if (spawnCharNum == (int)CharIds.X) {
			retChar = new MegamanX(
				this, oldChar.pos.x, oldChar.pos.y, oldChar.xDir,
				true, dnaNetId, ownedByLocalPlayer, isWarpIn: false,
				loadout: atLoadout.xLoadout.clone(),
				heartTanks: oldChar.heartTanks, isATrans: true
			);
		} else if (spawnCharNum == (int)CharIds.Zero) {
			retChar = new Zero(
				this, oldChar.pos.x, oldChar.pos.y, oldChar.xDir,
				true, dnaNetId, ownedByLocalPlayer, isWarpIn: false,
				loadout: atLoadout.zeroLoadout.clone(),
				heartTanks: oldChar.heartTanks, isATrans: true
			);
		} else if (spawnCharNum == (int)CharIds.Vile) {
			retChar = new Vile(
				this, oldChar.pos.x, oldChar.pos.y, oldChar.xDir,
				true, dnaNetId, ownedByLocalPlayer, isWarpIn: false,
				mk2VileOverride: isVileMK2, mk5VileOverride: isVileMK5,
				loadout: atLoadout.vileLoadout.clone(),
				heartTanks: oldChar.heartTanks, isATrans: true
			) {
				hasFrozenCastle = dnaCore.frozenCastle,
				hasSpeedDevil = dnaCore.speedDevil
			};
		} else if (spawnCharNum == (int)CharIds.Axl) {
			retChar = new Axl(
				this, oldChar.pos.x, oldChar.pos.y, oldChar.xDir,
				true, dnaNetId, ownedByLocalPlayer, isWarpIn: false,
				loadout: atLoadout.axlLoadout.clone(),
				heartTanks: oldChar.heartTanks, isATrans: true
			);
		} else if (spawnCharNum == (int)CharIds.Sigma) {
			if (dnaCore.loadout.sigmaLoadout.sigmaForm == 2) {
				retChar = new Doppma(
					this, oldChar.pos.x, oldChar.pos.y, oldChar.xDir,
					true, dnaNetId, ownedByLocalPlayer, isWarpIn: false,
					loadout: atLoadout.sigmaLoadout.clone(),
					heartTanks: oldChar.heartTanks, isATrans: true
				);
			} else if (dnaCore.loadout.sigmaLoadout.sigmaForm == 1) {
				retChar = new NeoSigma(
					this, oldChar.pos.x, oldChar.pos.y, oldChar.xDir,
					true, dnaNetId, ownedByLocalPlayer, isWarpIn: false,
					loadout: atLoadout.sigmaLoadout.clone(),
					heartTanks: oldChar.heartTanks, isATrans: true
				);
			} else {
				retChar = new CmdSigma(
					this, oldChar.pos.x, oldChar.pos.y, oldChar.xDir,
					true, dnaNetId, ownedByLocalPlayer, isWarpIn: false,
					loadout: atLoadout.sigmaLoadout.clone(),
					heartTanks: oldChar.heartTanks, isATrans: true
				);
			}
		} else if (spawnCharNum == (int)CharIds.BusterZero) {
			retChar = new BusterZero(
				this, oldChar.pos.x, oldChar.pos.y, oldChar.xDir,
				true, dnaNetId, ownedByLocalPlayer, isWarpIn: false,
				heartTanks: oldChar.heartTanks, isATrans: true
			);
		} else if (spawnCharNum == (int)CharIds.PunchyZero) {
			retChar = new PunchyZero(
				this, oldChar.pos.x, oldChar.pos.y, oldChar.xDir,
				true, dnaNetId, ownedByLocalPlayer, isWarpIn: false,
				loadout: atLoadout.pzeroLoadout.clone(),
				heartTanks: oldChar.heartTanks, isATrans: true
			);
		} else if (spawnCharNum == (int)CharIds.KaiserSigma) {
			retChar = new KaiserSigma(
				this, oldChar.pos.x, oldChar.pos.y, oldChar.xDir,
				true, dnaNetId, ownedByLocalPlayer,
				isRevive: false, isWarpIn: false,
				heartTanks: oldChar.heartTanks, isATrans: true
			);
		} else if (spawnCharNum == (int)CharIds.WolfSigma) {
			retChar = new WolfSigma(
				this, oldChar.pos.x, oldChar.pos.y, oldChar.xDir,
				true, dnaNetId, ownedByLocalPlayer,
				isRevive: false, isWarpIn: false,
				heartTanks: oldChar.heartTanks, isATrans: true
			);
		} else if (spawnCharNum == (int)CharIds.RagingChargeX) {
			retChar = new RagingChargeX(
				this, oldChar.pos.x, oldChar.pos.y, oldChar.xDir,
				true, dnaNetId, ownedByLocalPlayer, isWarpIn: false,
				heartTanks: oldChar.heartTanks, isATrans: true
			);
		} else {
			throw new Exception("Error: Non-valid char ID: " + spawnCharNum);
		}
		if (retChar is Vile vile) {
			if (isVileMK5) {
				vile.vileForm = 2;
				vile.isPuppeteer = true;
			}
			else if (isVileMK2) {
				vile.vileForm = 1;
			}
		}
		retChar.addTransformAnim();
		retChar.linkedDna = dnaCore;

		if (spawnCharNum == (int)CharIds.Zero) {
			retChar.weapons.Add(new ZSaber());
		}
		if (spawnCharNum == (int)CharIds.BusterZero) {
			retChar.weapons.Add(new ZeroBuster());
		}
		if (spawnCharNum == (int)CharIds.PunchyZero) {
			retChar.weapons.Add(new PunchyZeroMeleeWeapon());
		}
		if (spawnCharNum == (int)CharIds.KaiserSigma) {
			retChar.weapons.Add(new SigmaMenuWeapon());
		}
		if (spawnCharNum == (int)CharIds.WolfSigma) {
			retChar.weapons.Add(new SigmaMenuWeapon());
		}
		if (spawnCharNum == (int)CharIds.Vile) {
			retChar.weapons.Add((retChar as Vile)?.energy ?? new VileAmmoWeapon());
		}
		// Assassination.
		if (oldATrans || (retChar is Axl && oldChar is Axl)) {
			retChar.weapons.Add(new AssassinBulletChar());
		}
		// Local player stuff.
		else if (ownedByLocalPlayer) {
			List<Weapon> mvWeapons = [];

			foreach (Weapon weapon in oldChar.weapons) {
				// Skip if is not a summoned maverick weapon.
				if (weapon is not MaverickWeapon { summonedOnce: true }) {
					continue;
				}
				// Check if weapons exist.
				int index = retChar.weapons.FindIndex(item => item.GetType() == weapon.GetType());
				// Add if not currently used.
				if (index == -1) {
					retChar.weapons.Add(weapon);
				}
				// Replace if similar weapon exists.
				else {
					retChar.weapons[index] = weapon;
				}
			}
		}
		// Finally add the de-transform weapon.
		retChar.weapons.Add(new UndisguiseWeapon());

		if (isAI) {
			retChar.addAI();
		}

		retChar.xDir = oldChar.xDir;
		//retChar.heal(maxHealth);

		// Speed and state.
		if (retChar.charId != CharIds.KaiserSigma) {
			retChar.grounded = oldChar.grounded;
			retChar.atransStateChange(oldChar);
			retChar.vel = oldChar.vel;
			retChar.slideVel = oldChar.slideVel;
			retChar.xFlinchPushVel = oldChar.xFlinchPushVel;
			retChar.xIceVel = oldChar.xIceVel;
		}
		oldChar.changeState(new ATransTransition());

		retChar.health = oldChar.health;
		retChar.maxHealth = oldChar.maxHealth;
		retChar.healAmount = oldChar.healAmount;

		// Status effects.
		retChar.burnTime = oldChar.burnTime;
		retChar.acidTime = oldChar.acidTime;
		retChar.oilTime = oldChar.oilTime;
		retChar.igFreezeProgress = oldChar.igFreezeProgress;
		retChar.virusTime = oldChar.virusTime;

		// Hit cooldowns.
		retChar.projectileCooldown = oldChar.projectileCooldown;
		retChar.flinchCooldown = oldChar.flinchCooldown;

		if (weapon != null && oldATrans) {
			weapon.triggerCooldown(2);
		}
		if (retChar is MegamanX mmx) {
			if (dnaCore.hyperMode == DNACoreHyperMode.UltimateArmor) {
				mmx.hasUltimateArmor = true;
				//retChar.weapons.Add(new HyperNovaStrike());
			}
		}
		if (retChar is Zero zero) {
			zero.gigaAttack.ammo = dnaCore.altCharAmmo;
			if (dnaCore.hyperMode == DNACoreHyperMode.BlackZero) {
				zero.isBlack = true;
				zero.hyperMode = 0;
			} else if (dnaCore.hyperMode == DNACoreHyperMode.AwakenedZero) {
				zero.awakenedPhase = 1;
				zero.hyperMode = 1;
			} else if (dnaCore.hyperMode == DNACoreHyperMode.NightmareZero) {
				zero.isViral = true;
				zero.hyperMode = 2;
			}
		} else if (retChar is PunchyZero pzero) {
			pzero.gigaAttack.ammo = dnaCore.altCharAmmo;
			if (dnaCore.hyperMode == DNACoreHyperMode.BlackZero) {
				pzero.isBlack = true;
				pzero.hyperMode = 0;
			} else if (dnaCore.hyperMode == DNACoreHyperMode.AwakenedZero) {
				pzero.awakenedPhase = 1;
				pzero.hyperMode = 1;
			} else if (dnaCore.hyperMode == DNACoreHyperMode.NightmareZero) {
				pzero.isViral = true;
				pzero.hyperMode = 2;
			}
		} else if (retChar is BusterZero bzero) {
			if (dnaCore.hyperMode == DNACoreHyperMode.BlackZero) {
				bzero.isBlackZero = true;
			}
		} else if (retChar is Axl axl) {
			if (dnaCore.hyperMode == DNACoreHyperMode.WhiteAxl) {
				axl.whiteAxlTime = axl.maxHyperAxlTime;
			}
		} else if (retChar is CmdSigma sigma) {
			sigma.ballWeapon.ammo = dnaCore.altCharAmmo;
		} else if (retChar is NeoSigma neoSigma) {
			neoSigma.gigaAttack.ammo = dnaCore.altCharAmmo;
		} else if (retChar is RagingChargeX rcx) {
			rcx.ragingBuster.ammo = dnaCore.altCharAmmo;
		}
		if (oldATrans) {
			dnaCore.ultimateArmor = false;
			dnaCore.hyperMode = DNACoreHyperMode.None;
		}
		dnaCore.usedOnce = true;

		// If multiple layers of A-Trans, use the root char.
		if (oldChar.linkedATransChar != null) {
			retChar.linkedATransChar = oldChar.linkedATransChar;
			oldChar.destroySelf();
		}
		// Otherwise, use the current one.
		else {
			retChar.linkedATransChar = oldChar;
		}
		oldChar.cleanupBeforeTransform();
		Global.level.removeGameObject(oldChar);

		return retChar;
	}

	// If you change this method change revertToAxlDeath() too
	public void revertAtransMain(RPCAxlDisguiseJson? backupData = null) {
		if (character == null) {
			return;
		}
		character = revertAtrans(
			character,
			character.linkedATransChar,
			backupData
		);
		atransLoadout = null;
		disguise = null;
	}

	[return: NotNullIfNotNull(nameof(oldChar))]
	public Character? revertAtrans(
		Character? oldChar, Character? newChar,
		RPCAxlDisguiseJson? backupData = null
	) {
		if (oldChar?.netId == null) {
			throw new Exception("Cannot use ATrans on objects without netID");
		}
		// Flag to enable vanilla A-Trans behaviour.
		bool oldATrans = Global.level.server?.customMatchSettings?.oldATrans == true;

		if (ownedByLocalPlayer) {
			if (newChar?.netId == null) {
				throw new Exception("Error: Null newChar.netId on atrans tranform.");
			}
			string json = JsonConvert.SerializeObject(
				new RPCAxlDisguiseJson(
					1, newChar.isATrans, id, "", (int)newChar.charId,
					loadout, newChar.netId.Value
				)
			);
			Global.serverClient?.rpc(RPC.axlDisguise, json);

			if (oldChar.linkedDna != null) {
				if (oldChar is Zero zero) {
					oldChar.linkedDna.altCharAmmo = zero.gigaAttack.ammo;
				} else if (oldChar is PunchyZero pzero) {
					oldChar.linkedDna.altCharAmmo = pzero.gigaAttack.ammo;
				} else if (oldChar is CmdSigma sigma) {
					oldChar.linkedDna.altCharAmmo = sigma.ballWeapon.ammo;
				} else if (oldChar is NeoSigma neoSigma) {
					oldChar.linkedDna.altCharAmmo = neoSigma.gigaAttack.ammo;
				} else if (oldChar is RagingChargeX rcx) {
					oldChar.linkedDna.altCharAmmo = rcx.ragingBuster.ammo;
				}
			}
		}
		// For if joined late and not locally owned.
		if (!ownedByLocalPlayer && newChar == null) {
			if (backupData == null) {
				throw new Exception("Error: Missing backup data on Axl trasform RPC.");
			}
			newChar = spawnCharAtPoint(
				backupData.charNum, getCharSpawnData(backupData.charNum, false, backupData.loadout),
				oldChar.pos, oldChar.xDir, backupData.dnaNetId, sendRpc: false, forceSpawn: true
			);
			if (newChar == null) {
				throw new Exception("Error: Null spawnChar on ATrans tranform.");
			}
		} else if (newChar == null) {
			throw new Exception("Error: Null newChar on ATrans tranform.");
		} else {
			Global.level.addGameObject(newChar);
		}
		newChar.pos = oldChar.pos;
		newChar.xDir = oldChar.xDir;

		if (ownedByLocalPlayer) {
			newChar.weaponSlot = 0;
			lastDNACore = null;
			lastDNACoreIndex = 4;

			if (!oldATrans) {
				newChar.weapons.AddRange(oldChar.weapons.Where(
					(Weapon w) => w is MaverickWeapon { summonedOnce: true } && !newChar.weapons.Contains(w)
				));
			}

			// Speed
			newChar.vel = oldChar.vel;
			newChar.slideVel = oldChar.slideVel;
			newChar.xFlinchPushVel = oldChar.xFlinchPushVel;
			newChar.xIceVel = oldChar.xIceVel;

			// Status effects.
			newChar.burnTime = oldChar.burnTime;
			newChar.acidTime = oldChar.acidTime;
			newChar.oilTime = oldChar.oilTime;
			newChar.igFreezeProgress = oldChar.igFreezeProgress;
			newChar.virusTime = oldChar.virusTime;

			// Hit cooldowns.
			newChar.projectileCooldown = oldChar.projectileCooldown;
			newChar.flinchCooldown = oldChar.flinchCooldown;

			// Etc.
			newChar.undisguiseTime = 6;
			newChar.assassinTime = oldChar.assassinTime;

			// State data.
			if (newChar.charState is ATransTransition atState) {
				atState.allowChange = true;
			}
			newChar.grounded = oldChar.grounded;
			newChar.atransStateChange(oldChar);
			oldChar.changeState(new ATransTransition());
		}

		// HP Data.
		newChar.heartTanks = oldChar.heartTanks;
		newChar.maxHealth = newChar.getMaxHealth();
		newChar.health = Math.Min(oldChar.health, oldChar.maxHealth);

		oldChar.destroySelf();
		newChar.addTransformAnim();
		return newChar;
	}

	// If you change this method change revertToAxl() too
	public void revertAtransDeath() {
		disguise = null;
		atransLoadout = null;
		if (character == null) {
			return;
		}
		if (character?.netId == null) {
			throw new Exception("Cannot use ATrans on objects without netID");
		}
		if (ownedByLocalPlayer) {
			string json = JsonConvert.SerializeObject(
				new RPCAxlDisguiseJson(
					2, true, id, "", ushort.MaxValue,
					loadout, character.netId.Value
				)
			);
			Global.serverClient?.rpc(RPC.axlDisguise, json);

			if (character is Zero zero) {
				lastDNACore.altCharAmmo = zero.gigaAttack.ammo;
			} else if (character is PunchyZero pzero) {
				lastDNACore.altCharAmmo = pzero.gigaAttack.ammo;
			} else if (character is CmdSigma sigma) {
				lastDNACore.altCharAmmo = sigma.ballWeapon.ammo;
			} else if (character is NeoSigma neoSigma) {
				lastDNACore.altCharAmmo = neoSigma.gigaAttack.ammo;
			}

			character.health = 0;
			configureWeapons(character);
			character.weaponSlot = 0;
			lastDNACore = null;
			lastDNACoreIndex = 4;
		}
		character.addTransformAnim();
	}

	public bool isMainPlayer {
		get { return Global.level.mainPlayer == this; }
	}

	public bool isCamPlayer {
		get { return this == Global.level.camPlayer; }
	}

	public bool hasArmor() {
		return bodyArmorNum > 0 || legArmorNum > 0 || armArmorNum > 0 || helmetArmorNum > 0;
	}

	public bool hasArmor(int version) {
		return bodyArmorNum == version || legArmorNum == version || armArmorNum == version || helmetArmorNum == version;
	}

	public bool hasAllArmor() {
		return bodyArmorNum > 0 && legArmorNum > 0 && armArmorNum > 0 && helmetArmorNum > 0;
	}

	public bool hasAllX3Armor() {
		return bodyArmorNum >= 3 && legArmorNum >= 3 && armArmorNum >= 3 && helmetArmorNum >= 3;
	}

	public void destroy() {
		character?.destroySelf();
		character = null;
		removeOwnedActors();
	}

	public void removeOwnedActors() {
		foreach (GameObject go in Global.level.gameObjects) {
			if (go is Actor actor && actor.netOwner == this && (
				actor.cleanUpOnPlayerLeave ||
				!actor.canBeLocal && actor.cleanUpOnNoResponse
			)) {
				actor.destroySelf();
			}
		}
	}

	// Cleanup any buffered destroyed actors on player leave to prevent bugs.
	public void cleanupDeletedActors() {
		ushort[] actorKeys = Global.level.destroyedActorsById.Keys.ToArray();
		foreach (ushort key in actorKeys) {
			if (Global.level.getPlayerById(key) == this) {
				Global.level.destroyedActorsById.Remove(key);
			}
		}
	}

	public int tankMechaniloidCount() {
		return mechaniloids.Count(m => m is Mechaniloid ml && ml.type == MechaniloidType.Tank);
	}

	public int hopperMechaniloidCount() {
		return mechaniloids.Count(m => m is Mechaniloid ml && ml.type == MechaniloidType.Hopper);
	}

	public int birdMechaniloidCount() {
		return mechaniloids.Count(m => m is BirdMechaniloidProj);
	}

	public int fishMechaniloidCount() {
		return mechaniloids.Count(m => m is Mechaniloid ml && ml.type == MechaniloidType.Fish);
	}

	public bool canControl {
		get {
			if (Global.level.gameMode.isOver) {
				return false;
			}
			if (!isAI && Menu.inChat) {
				return false;
			}
			if (!isAI && Menu.inMenu) {
				return false;
			}
			if (character != null && currentMaverick == null) {
				InRideArmor? inRideArmor = character.charState as InRideArmor;
				if (inRideArmor != null &&
					(inRideArmor.frozenTime > 0 || inRideArmor.stunTime > 0 || inRideArmor.crystalizeTime > 0)
				) {
					return false;
				}
				if (character.charState is GenericStun) {
					return false;
				}
				if (character.charState is SniperAimAxl) {
					return false;
				}
			}
			if (character is BaseSigma sigma && sigma.tagTeamSwapProgress > 0) {
				return false;
			}
			if (isPossessed()) {
				return false;
			}
			/*
			if (character?.charState?.isGrabbedState == true) {
				return false;
			}
			*/
			return true;
		}
	}

	public void awardCurrency() {
		// Cannot gain scrap or ST.
		if (Global.level.is1v1()) {
			return;
		}
		// First we fill ST.
		if (Global.level?.server?.customMatchSettings != null) {
			fillSubtank(Global.level.server.customMatchSettings.subtankGain);
		} else {
			if (character is Zero or PunchyZero or Vile) fillSubtank(2);
            if (character is Axl or BusterZero) fillSubtank(3);
            if (character is MegamanX or BaseSigma) fillSubtank(4);
		}
		if (character is Zero zero && zero.isViral) {
			zero.freeBusterShots++;
			return;
		}
		if (character is PunchyZero pzero && pzero.isViral) {
			pzero.freeBusterShots++;
			return;
		}
		// Check for stuff that cannot gain scraps.
		if (axlBulletType == (int)AxlBulletWeaponType.AncientGun && character is Axl) {
			return;
		}
		if (character is RagingChargeX or KaiserSigma or ViralSigma or WolfSigma) {
			return;
		}
		if (character is MegamanX mmx && mmx.hasUltimateArmor) {
			return;
		}
		if (Global.level?.server?.customMatchSettings != null) {
			currency += Global.level.server.customMatchSettings.currencyGain;
		} else {
			currency++;
		}
	}

	public int getStartCurrency() {
		if (Global.level.levelData.isTraining() || Global.anyQuickStart) {
			return 999;
		}
		if (Global.level?.server?.customMatchSettings != null) {
			return Global.level.server.customMatchSettings.startCurrency;

		}
		return 3;
	}

	public virtual void onKillEffects(
		bool isAssist, Player? enemy,
		Actor? damager, Character? enemyChar
	) {
	}

	public int getRespawnTime() {
		if (Global.level.isTraining() || Global.level.isRace()) {
			return 2;
		}
		if (Global.level.gameMode is TeamElimAlt or ElimAlt) {
			return 6;
		}
		if (Global.level?.server?.customMatchSettings != null) {
			return Global.level.server.customMatchSettings.respawnTime;
		}
		if (Global.level?.gameMode is ControlPoints && alliance == GameMode.redAlliance) {
			return 7;
		}
		if (Global.level?.gameMode is KingOfTheHill) {
			return 7;
		}
		if (Global.level.gameMode is FFADeathMatch) {
			return 5;
		}
		return 5;
	}

	public bool canReviveVile() {
		if (Global.level.isElimination() ||
			!lastDeathCanRevive ||
			newCharNum != (int)CharIds.Vile ||
			currency < reviveVileCost ||
			character?.isATrans == true ||
			character?.charState is not Die ||
			character is not Vile vile ||
			vile.isExForm ||
			vile.deadCooldown > 0
		) {
			return false;
		}

		return true;
	}

	public bool canReviveSigma(out Point spawnPoint, int sigmaHypermode) {
		spawnPoint = Point.zero;
		if (character?.charState is not Die) {
			return false;
		}
		spawnPoint = character.pos;
		if (Global.level.isHyper1v1() &&
			!lastDeathWasSigmaHyper &&
			character is BaseSigma { isATrans: false } &&
			newCharNum == (int)CharIds.Sigma
		) {
			return true;
		}
		if (character == null ||
			!lastDeathCanRevive ||
			character is not BaseSigma { isATrans: false } ||
			newCharNum != (int)CharIds.Sigma ||
			currency < reviveSigmaCost ||
			lastDeathWasSigmaHyper
		) {
			return false;
		}
		if (character.isATrans) {
			return false;
		}

		if (sigmaHypermode == 0) {
			Point deathPos = character.pos;

			// Get ground snapping pos
			var rect = new Rect(deathPos.addxy(-7, 0), deathPos.addxy(7, 112));
			var hits = Global.level.checkCollisionsShape(rect.getShape(), null);
			Point? closestHitPoint = Helpers.getClosestHitPoint(hits, deathPos, typeof(Wall));
			if (closestHitPoint != null) {
				deathPos = new Point(deathPos.x, closestHitPoint.Value.y);
			}

			// Check if ample space to revive in
			int w = 10;
			int h = 120;
			rect = new Rect(
				new Point(deathPos.x - w / 2, deathPos.y - h),
				new Point(deathPos.x + w / 2, deathPos.y - 25)
			);
			hits = Global.level.checkCollisionsShape(rect.getShape(), null);
			if (hits.Any(h => h.gameObject is Wall)) {
				return false;
			}

			if (deathPos.x - 100 < 0 || deathPos.x + 100 > Global.level.width) {
				return false;
			}
			foreach (var player in Global.level.players) {
				if (player.character is WolfSigma &&
					player.character.pos.distanceTo(deathPos) < Global.screenW
				) {
					return false;
				}
			}
		} else if (sigmaHypermode == 2) {
			return character != null && KaiserSigma.canKaiserSpawn(character, out spawnPoint);
		}
		return true;
	}

	public bool canReviveX() {
		return (
			character is MegamanX mmx &&
			!mmx.isATrans &&
			!mmx.hasAnyArmor &&
			mmx.charState is Die &&
			lastDeathCanRevive &&
			newCharNum == 0 &&
			currency >= reviveXCost
		);
	}

	public void reviveVile(bool toMK5) {
		currency -= reviveVileCost;
		if (character is not Vile vile) {
			return;
		}
		if (toMK5 && vile.vileForm != 2) {
			vileFormToRespawnAs = 2;
		} else if (vile.vileForm == 0) {
			vileFormToRespawnAs = 1;
		} else if (vile.vileForm == 1) {
			vileFormToRespawnAs = 2;
		} else if (vile.vileForm == 2) {
			vileFormToRespawnAs = 1;
		}

		respawnTime = 0;
		vile.alreadySummonedNewMech = false;
		character.visible = true;
		if (explodeDieEffect != null) {
			explodeDieEffect.destroySelf();
			explodeDieEffect = null;
		}
		vile.rideMenuWeapon = new MechMenuWeapon(VileMechMenuType.All);
		character.changeState(new VileRevive(vileFormToRespawnAs == 2), true);
		RPC.playerToggle.sendRpc(id, vileFormToRespawnAs == 2 ? RPCToggleType.ReviveVileTo5 : RPCToggleType.ReviveVileTo2);
	}

	public void reviveVileNonOwner(bool toMK5) {
		if (character is not Vile vile) {
			return;
		}
		if (toMK5) {
			vile.vileForm = 2;
			vile.isPuppeteer = true;
		} else {
			vile.vileForm = 1;
		}
	}

	public void reviveSigma(int form, Point spawnPoint) {
		currency -= reviveSigmaCost;
		hyperSigmaRespawn = true;
		respawnTime = 2;
		if (character is not BaseSigma sigma) {
			return;
		}
		explodeDieEnd();
		if (character?.destroyed == false) {
			destroyCharacter(true);
		}
		ushort newNetId = getNextATransNetId();

		/*if (form == 0) {
			WolfSigma wolfSigma = new WolfSigma(
				this, spawnPoint.x, spawnPoint.y, sigma.xDir, true,
				newNetId, true
			);
			character = wolfSigma;
		} else*/ if (form == 1) {
			ViralSigma viralSigma = new ViralSigma(
				this, spawnPoint.x, spawnPoint.y - 16, sigma.xDir, true,
				newNetId, true
			);
			character = viralSigma;
		} else {
			KaiserSigma kaiserSigma = new KaiserSigma(
				this, spawnPoint.x, spawnPoint.y, sigma.xDir, true,
				newNetId, true
			);
			character = kaiserSigma;
		}
		lastCharacter = character;
		lastHudChar = character;
		RPC.reviveSigma.sendRpc(form, spawnPoint, id, newNetId);
	}

	public void reviveSigmaNonOwner(int form, Point spawnPoint, ushort sigmaNetId) {
		/*if (form == 0) {
			WolfSigma WolfSigma = new WolfSigma(
				this, spawnPoint.x, spawnPoint.y, character?.xDir ?? 1, true,
				sigmaNetId, false
			);
			character = WolfSigma;
			character.changeSprite("sigma_wolf_head", true);
		}
		else*/ if (form == 1) {
			ViralSigma ViralSigma = new ViralSigma(
				this, spawnPoint.x, spawnPoint.y - 16, character?.xDir ?? 1, true,
				sigmaNetId, false
			);
			character = ViralSigma;
			character.changeSprite("viralsigma_enter", true);
		} else {
			KaiserSigma kaiserSigma = new KaiserSigma(
				this, spawnPoint.x, spawnPoint.y, character?.xDir ?? 1, true,
				sigmaNetId, false
			);
			character = kaiserSigma;
			character.changeSprite("kaisersigma_enter", true);
		}
	}

	public void reviveX() {
		if (character == null || !ownedByLocalPlayer) {
			return;
		}
		currency -= reviveXCost;
		respawnTime = 0;
		// Save old char to variable and nuke him.
		Character oldChar = character;
		destroyCharacter(oldChar, true);
		// Spawn RCX in the old position in the same frame.
		character = spawnCharAtPoint(
			(int)CharIds.RagingChargeX, [],
			oldChar.pos, oldChar.xDir,
			getNextATransNetId(), sendRpc: true,
			forceSpawn: true
		) ?? throw new Exception("Error spawning RCX.");
		// Set the inital state.
		character.health = 0;
		character.changeState(new XRevive(), true);
	}

	public void explodeDieStart() {
		if (character == null) {
			return;
		}
		explodeDieEffect = ExplodeDieEffect.createFromActor(
			this, character, 20, 1.5f, false, doExplosion: false
		);
		Global.level.addEffect(explodeDieEffect);
	}

	public void explodeDieEnd() {
		if (explodeDieEffect?.destroyed == false) {
			explodeDieEffect.destroySelf();
		}
		explodeDieEffect = null;
	}

	public void destroyCharacter(bool sendRpc = false) {
		if (character == null) {
			return;
		}
		character.destroySelf();
		onCharacterDeath();
		if (sendRpc) {
			RPC.destroyCharacter.sendRpc(this, character);
		}
		character = null;
	}

	public void destroyCharacter(Character? targetChar, bool sendRpc = false) {
		if (targetChar == null) {
			return;
		}
		targetChar.destroySelf();
		if (sendRpc) {
			RPC.destroyCharacter.sendRpc(this, targetChar);
		}
		if (character == targetChar) {
			onCharacterDeath();
			character = null;
		}
	}

	public bool destroyCharacter(ushort netId) {
		if (character?.netId != netId) {
			return false;
		}
		character.destroySelf();
		onCharacterDeath();
		character = null;

		return true;
	}

	// Must be called on any character death
	public void onCharacterDeath() {
		delayedNewCharNum = null;
		suicided = false;
		unpossess();
		if (!ownedByLocalPlayer) {
			return;
		}
		if (delayedNewCharNum != null &&
			Global.level.mainPlayer.charNum != delayedNewCharNum.Value
		) {
			Global.level.mainPlayer.newCharNum = delayedNewCharNum.Value;
			Global.serverClient?.rpc(
				RPC.switchCharacter, (byte)Global.level.mainPlayer.id, (byte)delayedNewCharNum.Value
			);
		}
		if (character == null) {
			return;
		}
		foreach (Weapon weapon in character.weapons) {
			if (weapon is MaverickWeapon mw && mw.maverick != null) {
				mw.maverick.changeState(new MExit(mw.maverick.pos, true), true);
			}
		}
	}

	public void maverick1v1Kill() {
		character?.applyDamage(Damager.forceKillDamage, null, null, null, null);
		character?.destroySelf();
		character = null;
		respawnTime = getRespawnTime() * (suicided ? 2 : 1);
		suicided = false;
		randomTip = Tips.getRandomTip(charNum);
		maverick1v1Spawned = false;
	}

	public void forceKill() {
		if (maverick1v1 != null && Global.level.is1v1()) {
			currentMaverick?.applyDamage(Damager.forceKillDamage, this, character, null, null);
			character?.applyDamage(Damager.forceKillDamage, this, character, null, null);
			return;
		}
		if (currentMaverick != null && currentMaverick.controlMode == MaverickModeId.TagTeam) {
			Point newPos = currentMaverick.pos;
			currentMaverick.changeState(new MExit(currentMaverick.pos, false));
			character?.changeState(new Idle());
			character?.visible = true;
			character?.changePos(newPos);
		}
		character?.applyDamage(Damager.forceKillDamage, this, character, null, null);

		foreach (Maverick maverick in mavericks) {
			if (maverick.state is not MExit && !maverick.destroyed) {
				maverick.changeState(new MExit(maverick.pos, false));
			}
		}
	}

	public bool isGridModeEnabled() {
		if (isAxl || isDisguisedAxl) {
			if (character is not Axl and not MegamanX) {
				return false;
			}
			if (Options.main.useMouseAim) return false;
			if (Global.level.is1v1()) return Options.main.gridModeAxl > 0;
			return Options.main.gridModeAxl > 1;
		} else if (isX) {
			if (Global.level.is1v1()) return Options.main.gridModeX > 0;
			return Options.main.gridModeX > 1;
		}
		return false;
	}

	public Point[] gridModePoints() {
		if (weapons.Count < 2) return null;
		if (weapons.Count == 2) return new Point[] { new Point(0, 0), new Point(-1, 0) };
		if (weapons.Count == 3) return new Point[] { new Point(0, 0), new Point(-1, 0), new Point(1, 0) };
		if (weapons.Count == 4) return new Point[] { new Point(0, 0), new Point(-1, 0), new Point(1, 0), new Point(0, -1) };
		if (weapons.Count == 5) return new Point[] { new Point(0, 0), new Point(-1, 0), new Point(1, 0), new Point(0, -1), new Point(0, 1) };
		if (weapons.Count == 6) return new Point[] { new Point(0, 0), new Point(-1, 0), new Point(1, 0), new Point(0, -1), new Point(0, 1), new Point(-1, -1) };
		if (weapons.Count == 7) return new Point[] { new Point(0, 0), new Point(-1, 0), new Point(1, 0), new Point(0, -1), new Point(0, 1), new Point(-1, -1), new Point(1, -1) };
		if (weapons.Count == 8) return new Point[] { new Point(0, 0), new Point(-1, 0), new Point(1, 0), new Point(0, -1), new Point(0, 1), new Point(-1, -1), new Point(1, -1), new Point(-1, 1) };
		if (weapons.Count == 9) return new Point[] { new Point(0, 0), new Point(-1, -1), new Point(0, -1), new Point(1, -1), new Point(-1, 0), new Point(1, 0), new Point(-1, 1), new Point(0, 1), new Point(1, 1) };
		if (weapons.Count >= 10) return new Point[] { new Point(0, 0), new Point(-1, -1), new Point(0, -1), new Point(1, -1), new Point(-1, 0), new Point(1, 0), new Point(-1, 1), new Point(0, 1), new Point(1, 1), new Point(2, 1) };
		return null;
	}

	// 0000 0000 0000 0000 [boots][body][helmet][arm]
	// 0000 = none, 0001 = x1, 0010 = x2, 0011 = x3, 1111 = chip
	public static int getArmorNum(int armorFlag, int armorIndex, bool isChipCheck) {
		List<string> bits = Convert.ToString(armorFlag, 2).Select(s => s.ToString()).ToList();
		while (bits.Count < 16) {
			bits.Insert(0, "0");
		}

		string bitStr = "";
		if (armorIndex == 0) bitStr = bits[0] + bits[1] + bits[2] + bits[3];
		if (armorIndex == 1) bitStr = bits[4] + bits[5] + bits[6] + bits[7];
		if (armorIndex == 2) bitStr = bits[8] + bits[9] + bits[10] + bits[11];
		if (armorIndex == 3) bitStr = bits[12] + bits[13] + bits[14] + bits[15];

		int retVal = Convert.ToInt32(bitStr, 2);
		if (retVal > 3 && !isChipCheck) retVal = 3;
		return retVal;
	}

	public void setArmorNum(int armorIndex, int val) {
		List<string> bits = Convert.ToString(armorFlag, 2).Select(s => s.ToString()).ToList();
		while (bits.Count < 16) {
			bits.Insert(0, "0");
		}

		List<string> valBits = Convert.ToString(val, 2).Select(s => s.ToString()).ToList();
		while (valBits.Count < 4) {
			valBits.Insert(0, "0");
		}

		int i = armorIndex * 4;
		bits[i] = valBits[0];
		bits[i + 1] = valBits[1];
		bits[i + 2] = valBits[2];
		bits[i + 3] = valBits[3];

		armorFlag = Convert.ToUInt16(string.Join("", bits), 2);
	}

	public int legArmorNum {
		get { return getArmorNum(armorFlag, 0, false); }
		set { setArmorNum(0, value); }
	}
	public int bodyArmorNum {
		get { return getArmorNum(armorFlag, 1, false); }
		set { setArmorNum(1, value); }
	}
	public int helmetArmorNum {
		get { return getArmorNum(armorFlag, 2, false); }
		set { setArmorNum(2, value); }
	}
	public int armArmorNum {
		get { return getArmorNum(armorFlag, 3, false); }
		set { setArmorNum(3, value); }
	}

	public bool hasHelmetArmor(ArmorId armorId) { return helmetArmorNum == (int)armorId; }
	public bool hasArmArmor(ArmorId armorId) { return armArmorNum == (int)armorId; }
	public bool hasBootsArmor(int xGame) { return legArmorNum == xGame; }
	public bool hasBodyArmor(int xGame) { return bodyArmorNum == xGame; }
	public bool hasHelmetArmor(int xGame) { return helmetArmorNum == xGame; }
	public bool hasArmArmor(int xGame) { return armArmorNum == xGame; }

	public bool isHeadArmorPurchased(int xGame) { return headArmorsPurchased[xGame - 1]; }
	public bool isBodyArmorPurchased(int xGame) { return bodyArmorsPurchased[xGame - 1]; }
	public bool isArmArmorPurchased(int xGame) { return armArmorsPurchased[xGame - 1]; }
	public bool isBootsArmorPurchased(int xGame) { return bootsArmorsPurchased[xGame - 1]; }

	public void setHeadArmorPurchased(int xGame) { headArmorsPurchased[xGame - 1] = true; }
	public void setBodyArmorPurchased(int xGame) { bodyArmorsPurchased[xGame - 1] = true; }
	public void setArmArmorPurchased(int xGame) { armArmorsPurchased[xGame - 1] = true; }
	public void setBootsArmorPurchased(int xGame) { bootsArmorsPurchased[xGame - 1] = true; }

	public bool hasAllArmorsPurchased() {
		for (int i = 0; i < 3; i++) {
			if (!headArmorsPurchased[i]) return false;
			if (!bodyArmorsPurchased[i]) return false;
			if (!armArmorsPurchased[i]) return false;
			if (!bootsArmorsPurchased[i]) return false;
		}
		return true;
	}

	public bool hasAnyArmorPurchased() {
		for (int i = 0; i < 3; i++) {
			if (headArmorsPurchased[i]) return true;
			if (bodyArmorsPurchased[i]) return true;
			if (armArmorsPurchased[i]) return true;
			if (bootsArmorsPurchased[i]) return true;
		}
		return false;
	}

	public bool hasAnyArmor() {
		return legArmorNum > 0 || armArmorNum > 0 || bodyArmorNum > 0 || helmetArmorNum > 0;
	}

	public void press(string inputMapping) {
		string keyboard = "keyboard";
		int? control = Control.controllerNameToMapping[keyboard].GetValueOrDefault(inputMapping);
		if (control == null) return;
		Key key = (Key)control;
		input.keyPressed[key] = !input.keyHeld.GetValueOrDefault(key);
		input.keyHeld[key] = true;
		if (input.keyHeldAI[key] == null) {
			input.keyHeldAI[key] = 0;
		}
	}

	public void hold(string inputMapping, int frames) {
		string keyboard = "keyboard";
		int? control = Control.controllerNameToMapping[keyboard].GetValueOrDefault(inputMapping);
		if (control == null) return;
		Key key = (Key)control;
		input.keyPressed[key] = !input.keyHeld.GetValueOrDefault(key);
		input.keyHeld[key] = true;
		input.keyHeldAI[key] = frames;
	}

	public void presshold(string inputMapping, int frames) {
		string keyboard = "keyboard";
		int? control = Control.controllerNameToMapping[keyboard].GetValueOrDefault(inputMapping);
		if (control == null) return;
		Key key = (Key)control;
		input.keyPressed[key] = true;
		input.keyHeld[key] = true;
		input.keyHeldAI[key] = frames;
	}

	public void release(string inputMapping) {
		string keyboard = "keyboard";
		int? control = Control.controllerNameToMapping[keyboard].GetValueOrDefault(inputMapping);
		if (control == null) return;
		Key key = (Key)control;
		input.keyHeld[key] = false;
		input.keyPressed[key] = false;
		input.keyHeldAI[key] = 0;
	}

	public void clearAiInput() {
		Key[] keyList = input.keyHeldAI.Keys.ToArray();
		foreach (Key key in keyList) {
			if (input.keyHeldAI[key] is null or <= 0) {
				input.keyHeld[key] = false;
				input.keyPressed[key] = false;
				input.keyHeldAI[key] = null;
			} else {
				input.keyHeldAI[key] -= Global.gameSpeed;
				input.keyPressed[key] = false;
			}
		}
	}

	public bool dashPressed(out string dashControl) {
		dashControl = "";
		if (input.isPressed(Control.Dash, this)) {
			dashControl = Control.Dash;
			return true;
		} else if (!Options.main.disableDoubleDash) {
			if (input.isPressed(Control.Left, this) && input.checkDoubleTap(Control.Left)) {
				dashControl = Control.Left;
				return true;
			} else if (input.isPressed(Control.Right, this) && input.checkDoubleTap(Control.Right)) {
				dashControl = Control.Right;
				return true;
			}
		}
		return false;
	}

	public void promoteToHost() {
		if (this == Global.level.mainPlayer) {
			Global.serverClient.isHost = true;
			if (Global.level?.gameMode != null) {
				Global.level.gameMode.chatMenu.addChatEntry(new ChatEntry("You were promoted to host.", null, null, true));
			}
			if (Global.level?.redFlag != null) {
				Global.level.redFlag.takeOwnership();
				Global.level.redFlag.pedestal?.takeOwnership();
			}
			if (Global.level?.blueFlag != null) {
				Global.level.blueFlag.takeOwnership();
				Global.level.blueFlag.pedestal?.takeOwnership();
			}
			foreach (var cp in Global.level.controlPoints) {
				cp.takeOwnership();
			}
			Global.level?.hill?.takeOwnership();

			foreach (var player in Global.level.players) {
				if (player.serverPlayer.isBot) {
					player.ownedByLocalPlayer = true;
					player.isAI = true;
					player.character?.addAI();
					player.character?.takeOwnership();
				}
			}
		} else {
			Global.level.gameMode.chatMenu.addChatEntry(new ChatEntry(name + " promoted to host.", null, null, true));
		}
	}

	public void addKill() {
		if (Global.serverClient != null && !Global.canControlKillscore) {
			return;
		}
		kills++;
	}

	public void addAssist() {
		if (Global.serverClient != null && !Global.canControlKillscore) {
			return;
		}
		assists++;
	}

	public void addDeath() {
		if (Global.serverClient != null && !Global.canControlKillscore) {
			return;
		}
		deaths++;
	}

	public float mashValue() {
		int mashCount = input.mashCount;
		if (isAI && character?.ai != null) {
			if (character.ai.mashType == 1) {
				mashCount = Helpers.randomRange(0, 6) == 0 ? 1 : 0;
			} else if (character.ai.mashType == 2) {
				mashCount = Helpers.randomRange(0, 3) == 0 ? 1 : 0;
			}
		}

		float healthPercent = 0.3333f + ((health / maxHealth) * 0.6666f);
		float mashAmount = (healthPercent * mashCount * 0.25f);

		if (Global.floorFrameCount - lastMashAmountSetFrame > 10) {
			lastMashAmount = 0;
		}

		float prevLastMashAmount = lastMashAmount;
		lastMashAmount += mashAmount;
		if (mashAmount > 0 && prevLastMashAmount == 0) {
			lastMashAmountSetFrame = Global.floorFrameCount;
		}

		return (Global.spf + mashAmount);
	}

	public bool isAlivePuppeteer() {
		return (
			!isAI &&
			character is BaseSigma {
				loadout.commandMode: (int)MaverickModeId.Puppeteer,
				alive: true
			}
		);
	}

	public bool hasSubtankCapacity() {
		var subtanks = this.subtanks;
		for (int i = 0; i < subtanks.Count; i++) {
			if (subtanks[i].health < SubTank.maxHealth) {
				return true;
			}
		}
		return false;
	}

	public bool canUseSubtank(SubTank subtank) {
		if (isDead) return false;
		if (character == null) return false;
		if (character.healAmount > 0) return false;
		if (!character.alive || character.health >= character.maxHealth) return false;
		if (subtank.health <= 0) return false;
		if (character.charState is WarpOut) return false;
		if (character.charState.invincible) return false;
		if (character is MegamanX { stingActiveTime: >0 }) return false;
		// TODO: Add Wolf Check here.
		//if (character.isHyperSigmaBS.getValue()) return false;

		return true;
	}

	public void fillSubtank(float amount) {
		if (character?.healAmount > 0) return;
		var subtanks = this.subtanks;
		for (int i = 0; i < subtanks.Count; i++) {
			if (subtanks[i].health < SubTank.maxHealth) {
				subtanks[i].health += amount;
				if (subtanks[i].health >= SubTank.maxHealth) {
					subtanks[i].health = SubTank.maxHealth;
					if (isMainPlayer && character != null)  {
						character.playAltSound("subtankFull", altParams: "harmor");
					}
				} else {
					if (isMainPlayer && character != null) {
						character.playAltSound("subtankFill", altParams: "harmor");
					}
				}
				break;
			}
		}
	}

	public bool isUsingSubTank() {
		return character?.usedSubtank != null;
	}

	public void delaySubtank() {
		if (isMainPlayer) {
			UpgradeMenu.subtankDelay = UpgradeMenu.maxSubtankDelay;
		}
	}

	public int getSpawnIndex(int spawnPointCount) {
		var nonSpecPlayers = Global.level.nonSpecPlayers();
		nonSpecPlayers = nonSpecPlayers.OrderBy(p => p.id).ToList();
		int index = nonSpecPlayers.IndexOf(this) % spawnPointCount;
		if (index < 0) {
			index = 0;
		}
		return index;
	}

	public IHudDrawable? getHudTarget() {
		if (lastHudChar == null) {
			return null;
		}
		if (lastHudChar is Character chara &&
			chara.currentMaverick != null &&
			chara.currentMaverick.controlMode == MaverickModeId.TagTeam
		) {
			return chara.currentMaverick;
		}
		return lastHudChar;
	}
}

[ProtoContract]
public class Disguise {
	[ProtoMember(1)]
	public string targetName { get; set; }

	public Disguise() { }

	public Disguise(string name) {
		targetName = name;
	}
}
