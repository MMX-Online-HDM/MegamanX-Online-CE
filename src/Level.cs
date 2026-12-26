using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using SFML.Graphics;
using SFML.System;

namespace MMXOnline;

public partial class Level {
	#region dynamic lists
	// Any list that can grow over time should be put here for memory leak investigation
	public HashSet<GameObject> gameObjects = new HashSet<GameObject>();
	public Dictionary<ushort, Actor> actorsById = new();
	public Dictionary<ushort, Actor> destroyedActorsById = new();
	public List<Actor> mapSprites = new List<Actor>();

	public List<GameObject>[,] grid;
	public List<GameObject>[,] terrainGrid;
	public HashSet<(int x, int y)> populatedGrids = new();
	//public HashSet<(int x, int y)> populatedTerrainGrids = new();
	public Dictionary<int, Rect> gridsPopulatedByGo = new();
	public Dictionary<int, Rect> terrainGridsPopulatedByGo = new();
	public HashSet<int> collidedGObjs = new();

	// List of terrain objects. Used for fast collision.

	// These are returned by getListCounts()
	public HashSet<Effect> effects = new HashSet<Effect>();
	public Dictionary<string, List<float>> recentClipCount = new Dictionary<string, List<float>>();
	public List<LoopingSound> loopingSounds = new List<LoopingSound>();
	public List<MusicWrapper> musicSources = new List<MusicWrapper>();
	public List<BoundBlasterAltProj> boundBlasterAltProjs = new List<BoundBlasterAltProj>();
	public List<CrystalHunterCharged> chargedCrystalHunters = new List<CrystalHunterCharged>();
	public List<DarkHoldProj> darkHoldProjs = new List<DarkHoldProj>();
	public List<GravityWellProj> unchargedGravityWells = new List<GravityWellProj>();
	public List<BackloggedSpawns> backloggedSpawns = new List<BackloggedSpawns>();
	public List<DelayedAction> delayedActions = new List<DelayedAction>();
	public Dictionary<ushort, float> recentlyDestroyedNetActors = new Dictionary<ushort, float>();
	public List<BufferedDestroyActor> bufferedDestroyActors = new List<BufferedDestroyActor>();
	//public Dictionary<int, FailedSpawn> failedSpawns = new Dictionary<int, FailedSpawn>();

	public string getListCounts() {
		return effects.Count + "," + recentClipCount.Keys.Count + "," +
		loopingSounds.Count + "," + musicSources.Count + "," + boundBlasterAltProjs.Count + "," +
		chargedCrystalHunters.Count + "," + unchargedGravityWells.Count + "," + backloggedSpawns.Count + "," +
		delayedActions.Count + "," + recentlyDestroyedNetActors.Keys.Count + "," + bufferedDestroyActors.Count;
	}
	#endregion

	public List<SpawnPoint> spawnPoints = new List<SpawnPoint>();
	public List<SpawnPoint> raceStartSpawnPoints = new List<SpawnPoint>();
	public List<NoScroll> noScrolls = new List<NoScroll>();
	public List<CameraZone> camZone = new List<CameraZone>();
	public List<Rect> waterRects = new List<Rect>();
	public List<GravityZone> gravityZones = new();
	public List<NavMeshNode> navMeshNodes = new List<NavMeshNode>();
	public List<ItemSpawner> itemSpawners = new List<ItemSpawner>();
	public List<Gate> gates = new List<Gate>();
	public List<ActorSpawner> actorSpawners = new List<ActorSpawner>();
	public List<ActorSpawner> vehicleSpawners = new List<ActorSpawner>();
	public List<ActorSpawner> enemySpawners = new List<ActorSpawner>();
	public List<PickupSpawner> pickupSpawners = new List<PickupSpawner>();

	public Flag blueFlag;
	public Flag redFlag;
	public NavMeshNode redFlagNode;
	public NavMeshNode blueFlagNode;
	public ControlPoint hill;
	public List<ControlPoint> controlPoints = new List<ControlPoint>();
	public List<MovingPlatform> movingPlatforms = new List<MovingPlatform>();
	public VictoryPoint goal;
	public NavMeshNode goalNode;

	public float gravity;
	public bool camSetFirstTime;
	public long frameCount;
	public int nonSkippedframeCount;
	public float twoFrameCycle;
	public string debugString;
	public string debugString2;
	public float lerpCamTime = 0;
	public GameMode gameMode;
	public HUD hud;
	public LevelCamera camera;
	public float cellWidth;
	public LevelData levelData;
	public int mirrorX;
	public long autoIncActorZIndex = ZIndex.Actor;
	public long autoIncCharZIndex = ZIndex.Character;
	public Texture[,] backgroundSprites;
	public Texture[,] backwallSprites;
	public Texture[,] foregroundSprites;
	public const int gridSize = 48;
	public bool started = false;
	public bool joinedLate;
	public int width;
	public int height;
	public bool equalCharDistribution;
	public bool supportsRideChasers;
	public bool rideArmorFlight;
	public bool hasMovingPlatforms { get { return movingPlatforms.Count > 0; } }

	public float syncValue;
	public float? hostSyncValue;
	public byte crackedWallAutoIncId;
	public List<Action> debugDrawCalls = new List<Action>();

	public List<Parallax> parallaxes = new List<Parallax>();
	public List<Point> parallaxOffsets = new List<Point>();
	public List<Texture[,]> parallaxTextures = new List<Texture[,]>();
	public List<List<ParallaxSprite>> parallaxSprites = new List<List<ParallaxSprite>>();

	public float afkWarnTime = 60;
	public float afkKickTime = 90;

	public int startGoCount;
	public int startGridCount;
	public int startTGridCount;
	public int flaggerCount;

	public const ushort maxReservedNetId = firstNormalNetId - 1;
	public const ushort firstNormalNetId = 50;
	public const ushort maxReservedCharNetId = 50;
	public const ushort redFlagNetId = 10;
	public const ushort blueFlagNetId = 11;
	public const ushort redFlagPedNetId = 12;
	public const ushort blueFlagPedNetId = 13;
	public const ushort cp1NetId = 14;
	public const ushort cp2NetId = 15;

	public ShaderWrapper? backgroundShader;
	public Texture backgroundShaderImage;
	public ShaderWrapper? parallaxShader;
	public Texture parallaxShaderImage;
	public ShaderWrapper? altBackwallShader => backwallShader ?? backgroundShader;
	public ShaderWrapper? backwallShader;
	public Texture backwallShaderImage;
	public ShaderWrapper? altForegroundShader => foregroundShader ?? backgroundShader;
	public ShaderWrapper? foregroundShader;
	public Texture foregroundShaderImage;
	public float mapVersion;

	public List<Player> players = new List<Player>();
	public Player mainPlayer;
	public Player? otherPlayer {
		get {
			return players.FirstOrDefault(p => !p.isMainPlayer);
		}
	}
	private Player? _specPlayer;
	public Player? specPlayer {
		get { return _specPlayer; }
		set {
			if (_specPlayer == value) return;
			//Point? prevCamPos = _specPlayer?.character?.getCamCenterPos();
			_specPlayer = value;
			if (_specPlayer?.character != null) {
				// Every time a spectate target is set, snap to their char position first
				camera.changeCenter(_specPlayer.character.getCamCenterPos());
			}
		}
	}
	public Player camPlayer {
		get {
			if (mainPlayer.isSpectator || mainPlayer.altSpectator) {
				if (!players.Contains(specPlayer)) {
					// Player left match: immediately get next spectate target, and if none, return null
					specPlayer = getNextSpecPlayer(1);
					if (specPlayer == null) return mainPlayer;
					return specPlayer;
				}
				return specPlayer;
			}
			return mainPlayer;
		}
	}
	public Player? getNextSpecPlayer(int inc) {
		var otherPlayers = spectatablePlayers();
		if (otherPlayers.Count == 0) return null;

		int index = otherPlayers.IndexOf(specPlayer);
		if (index == -1) index = 0;

		index += inc;
		if (index < 0) index = otherPlayers.Count - 1;
		if (index >= otherPlayers.Count) index = 0;

		return otherPlayers[index];
	}

	public List<Player> spectatablePlayers() {
		return players.Where(
			p => p != mainPlayer && !p.isSpectator && p.elimAlive
		).OrderBy(p => p.name).ToList();
	}

	public List<Player> nonSpecPlayers() {
		return players.Where(p => !p.isSpectator).ToList();
	}

	bool unlockfollow;

	bool[] fastfollow = new bool[] { false, false };

	Point lastCamPos = new Point(0, 0);

	public bool isHost {
		get {
			if (Global.serverClient == null) return true;
			return Global.serverClient.isHost;
		}
	}

	public float time;

	public List<int> initSelWepIndices;
	public List<int> initAxlSelWepIndices;

	public PlayerCharData playerData;
	public List<PlayerCharData> cpuDatas;
	public List<BackloggedDamage> backloggedDamages = new();
	public float backloggedDamageTimer = 0;

	// Radar dimensions
	public float scaleW;
	public float scaleH;
	public float scaledW;
	public float scaledH;
	public int teamNum;

	// Random stage stuff.
	public int camNotSetFrames;
	int weatherSprites = 0;
	bool onceweather;
	public float blackJoinTime;
	int virusColorState = 0;
	float virusColorTime;
	Color virusColor1 = new Color(99, 20, 99, 128);
	Color virusColor2 = new Color(66, 20, 99, 128);

	//0 = light, 1 = fade to black, 2 = black, 3 = fade to light
	int powerplant2State = 0;   
	float powerplant2DarkTime = -1;

	// Netcode.
	public List<PendingRPC> pendingPreUpdateRpcs = new();
	public List<PendingRPC> pendingUpdateRpcs = new();
	public List<PendingRPC> pendingCollisionRpcs = new();

	public float killY {
		get {
			if (levelData.killY != null) {
				return (float)levelData.killY;
			}
			return height + 60;
		}
	}

	public Level(LevelData levelData, PlayerCharData playerData, ExtraCpuCharData extraCpuCharData, bool joinedLate) {
		this.levelData = levelData;
		gravity = Physics.Gravity;
		frameCount = 0;
		this.joinedLate = joinedLate;

		this.playerData = playerData;
		cpuDatas = extraCpuCharData?.cpuDatas;

		if (!string.IsNullOrEmpty(levelData.backgroundShader)) {
			backgroundShader = Helpers.cloneShaderSafe(levelData.backgroundShader);
		}
		if (!string.IsNullOrEmpty(levelData.backgroundShaderImage)) {
			backgroundShaderImage = Global.textures.GetValueOrDefault(levelData.backgroundShaderImage);
		}
		if (!string.IsNullOrEmpty(levelData.backwallShader)) {
			backwallShader = Helpers.cloneShaderSafe(levelData.backwallShader);
		}
		if (!string.IsNullOrEmpty(levelData.backwallShaderImage)) {
			backwallShaderImage = Global.textures.GetValueOrDefault(levelData.backwallShaderImage);
		}
		if (!string.IsNullOrEmpty(levelData.foregroundShader)) {
			foregroundShader = Helpers.cloneShaderSafe(levelData.foregroundShader);
		}
		if (!string.IsNullOrEmpty(levelData.foregroundShaderImage)) {
			foregroundShaderImage = Global.textures.GetValueOrDefault(levelData.foregroundShaderImage);
		}
		if (!string.IsNullOrEmpty(levelData.parallaxShader)) {
			parallaxShader = Helpers.cloneShaderSafe(levelData.parallaxShader);
		}
		if (!string.IsNullOrEmpty(levelData.parallaxShaderImage)) {
			parallaxShaderImage = Global.textures.GetValueOrDefault(levelData.parallaxShaderImage);
		}

		updateLevelShaders();
		hud = new HUD(this);
		camera = new LevelCamera(this);
	}

	public Server server;
	public int equalCharDistributer;
	public int equalCharDistributerRed;
	public int equalCharDistributerBlue;

	public void startLevel(Server server, bool joinedLate) {
		// Multi thread mode shenanigans.
		if (Program.isMultiThread) {
			// Load stuff on the main thread to prevent RenderTexture errors.
			Program.loadAction = () => {
				startLevelAction(server, joinedLate);
			};
			// Wait for load to end.
			while (Program.loadAction != null) {
				Thread.Sleep(10);
			}
		}
		// Single thread mode... just load.
		else {
			startLevelAction(server, joinedLate);
		}
	}

	public void startLevelAction(Server server, bool joinedLate) {
		started = true;

		if (Global.isOffline) {
			SavedMatchSettings.mainOffline.saveToFile();
		} else {
			SavedMatchSettings.mainOnline.saveToFile();
		}

		InGameMainMenu.selectY = 0;
		UpgradeMenu.onUpgradeMenu = true;
		UpgradeArmorMenu.xGame = 1;
		//UpgradeArmorMenuEX.xGame = 1;

		Menu.exit();
		this.server = server;
		if (Global.quickStart && Global.quickStartFixedCam) server.fixedCamera = true;

		if (server.gameMode == GameMode.Deathmatch) {
			gameMode = new FFADeathMatch(this, server.playTo, server.timeLimit);
		} else if (server.gameMode == GameMode.TeamDeathmatch) {
			gameMode = new TeamDeathMatch(this, server.playTo, server.timeLimit);
		} else if (server.gameMode == GameMode.CTF) {
			gameMode = new CTF(this, server.playTo, server.timeLimit, server.altPlayTo);
		} else if (server.gameMode == GameMode.ControlPoint) {
			gameMode = new ControlPoints(this, server.timeLimit);
		} else if (server.gameMode == GameMode.Elimination) {
			gameMode = new Elimination(this, server.playTo, server.timeLimit);
		} else if (server.gameMode == GameMode.TeamElimination) {
			gameMode = new TeamElimination(this, server.playTo, server.timeLimit);
		} else if (server.gameMode == GameMode.KingOfTheHill) {
			gameMode = new KingOfTheHill(this, server.timeLimit);
		} else if (server.gameMode == GameMode.Race) {
			gameMode = new Race(this);
		} else if (server.gameMode == GameMode.ElimAlt) {
			gameMode = new ElimAlt(this, server.playTo, server.timeLimit);
		} else if (server.gameMode == GameMode.TeamElimAlt) {
			gameMode = new TeamElimAlt(this, server.playTo, server.timeLimit);
		}
		hud.gameMode =  gameMode;

		// Radar dimensions
		float maxDim = 50f;
		bool reallyWide = levelData.width > levelData.height * 3;
		// Really wide levels get more, like Gallery/Weather
		if (reallyWide) maxDim = 80;

		scaleW = maxDim / Math.Max(levelData.width, levelData.height);
		scaleH = scaleW;

		if (gameMode is Race) {
			if (levelData.height * scaleH < 2) {
				scaleH = 2f / levelData.height;
			}
		}

		scaledW = 42;
		scaledH = 26;

		Global.radarRenderTexture = new RenderTexture(
			((uint)Math.Ceiling(scaledW), (uint)Math.Ceiling(scaledH))
		);
		Global.radarRenderTextureB = new RenderTexture(
			((uint)Math.Ceiling(scaledW), (uint)Math.Ceiling(scaledH))
		);
		Global.radarRenderTextureC = new RenderTexture(
			((uint)Math.Ceiling(scaledW), (uint)Math.Ceiling(scaledH))
		);
		Global.input.lastUpdateTime = 0;

		foreach (var serverPlayer in server.players) {
			addPlayer(serverPlayer, joinedLate);
		}

		if (levelData.isTraining()) {
			AI.trainingBehavior = AITrainingBehavior.Idle;
		} else {
			AI.trainingBehavior = AITrainingBehavior.Default;
		}

		if (Global.anyQuickStart) {
			mainPlayer.readyTime = 10;
		}

		if (levelData.isMirrored) {
			mirrorX = levelData.mirrorX;
		}

		width = levelData.width;
		height = levelData.height;

		if (server.fixedCamera) {
			Global.viewSize = 2;
			Global.view.Size = new Vector2f(Global.viewScreenW, Global.viewScreenH);
			Global.screenRenderTexture = Global.screenRenderTextureL;
			Global.srtBuffer1 = Global.srtBuffer1L;
			Global.srtBuffer2 = Global.srtBuffer2L;
		} else {
			Global.viewSize = 1;
			Global.view.Size = new Vector2f(Global.viewScreenW, Global.viewScreenH);
			Global.screenRenderTexture = Global.screenRenderTextureS;
			Global.srtBuffer1 = Global.srtBuffer1S;
			Global.srtBuffer2 = Global.srtBuffer2S;
		}

		levelData.loadLevelImages();

		backgroundSprites = levelData.getBackgroundTextures();
		backwallSprites = levelData.getBackwallTextures();
		foregroundSprites = levelData.getForegroundTextures();

		parallaxes = server.fixedCamera ? levelData.getLargeCamParallaxes() : levelData.getParallaxes();
		for (int i = 0; i < parallaxes.Count; i++) {
			parallaxTextures.Add(levelData.getParallaxTextures(parallaxes[i].path));
			parallaxOffsets.Add(new Point());
			parallaxSprites.Add(new List<ParallaxSprite>());
		}

		// For instances disabled at startup.
		List<string> disabledInstances = [];

		setupGrid(gridSize);
		foreach (var instance in levelData.levelJson.instances) {
			var mirrorType = new {
				All = 0,
				DefaultOnly = 1,
				MirrorOnly = 2,
				KeepUnmirror = 3,
				KeepMirror = 4,
				KeepOG = 5
			};
			// 0 = both, 1 = non mirrored only, 2 = mirrored only
			if (levelData.isMirrored && (instance.mirrorEnabled == mirrorType.DefaultOnly)) {
				continue;
			}
			if (!levelData.isMirrored && (
				instance.mirrorEnabled == mirrorType.MirrorOnly ||
				instance.mirrorEnabled == mirrorType.KeepUnmirror ||
				instance.mirrorEnabled == mirrorType.KeepMirror
			)) {
				continue;
			}
			if (otherRestricted(instance)) {
				continue;
			}

			string instanceName = instance.name;
			string objectName = instance.objectName;
			objectName = objectName.ToLower();
			var points = new List<Point>();
			bool? nullableFlipX = instance.properties?.flipX;
			bool flipX = nullableFlipX ?? false;
			int xDir = flipX ? -1 : 1;
			bool flipY = instance.properties?.flipY ?? false;
			int yDir = flipY ? -1 : 1;
			if (instance.points != null) {
				foreach (var point in instance.points) {
					points.Add(new Point((float)point.x, (float)point.y).round());
				}
			}
			Point pos = new Point((float)(instance.pos?.x ?? 0), (float)(instance.pos?.y ?? 0)).round();

			if (objectName == "collision shape") {
				Wall wall = new Wall(instanceName, points);

				float moveX = instance.properties?.moveX ?? 0;
				float moveY = instance.properties?.moveY ?? 0;
				if (mapVersion == 0) {
					moveX /= 60;
					moveY /= 60;
				}
				wall.moveX = moveX;
				wall.moveY = moveY;

				if (instance.properties?.slippery != null && instance.properties.slippery == true) {
					wall.slippery = true;
				}

				if (instance.properties?.topWall != null && instance.properties.topWall == true) {
					wall.topWall = true;
				}

				bool isPitWall = false;
				if (instance.properties?.pitWall != null && instance.properties.pitWall == true) {
					isPitWall = true;
					wall.collider._shape.points[2] = (
						new Point(wall.collider._shape.points[2].x, height + 45).round()
					);
					wall.collider._shape.points[3] = (
						new Point(wall.collider._shape.points[3].x, height + 45).round()
					);
					Rect rect = wall.collider.shape.getRect();
					Rect newRect = new Rect(rect.x1, rect.y2, rect.x2, rect.y2 + 1000);
					Wall pitWall = new Wall(wall.name + "Pit", newRect.getPoints());
					pitWall.collider.isClimbable = false;
					addGameObject(pitWall);
				}

				if (instance.properties?.unclimbable != null && instance.properties.unclimbable == true) {
					wall.collider.isClimbable = false;
				} else {
					wall.collider.isClimbable = true;
				}

				if (instance.properties?.boundary == true && !isPitWall) {
					wall.collider.isClimbable = false;
					var rect = wall.collider.shape.getRect();
					var newRect = new Rect(rect.x1, rect.y1 - 1000, rect.x2, rect.y1);
					var unclimbableWall = new Wall(wall.name + "Unclimbable", newRect.getPoints());
					unclimbableWall.collider.isClimbable = false;
					addGameObject(unclimbableWall);
				}
				addGameObject(wall);
			} else if (objectName == "water zone") {
				Rect waterRect = new Rect(points[0], points[2]);
				waterRects.Add(waterRect);
			} else if (objectName == "gravity zone") {
				gravityZones.Add(new GravityZone(
					instanceName,
					new Rect(points[0], points[2]),
					(float?)instance.properties?.mul,
					(float?)instance.properties?.velX,
					(float?)instance.properties?.velY
				));
			} else if (objectName == "ladder") {
				Ladder ladder = new Ladder(instanceName, points);
				addGameObject(ladder);
			} else if (objectName == "backwall zone") {
				addGameObject(
					new BackwallZone(instanceName, points, (bool?)instance.properties.isExclusion ?? false)
				);
			} else if (objectName == "gate") {
				if (isRace()) {
					var gate = new Gate(instanceName, points);

					if (instance.properties?.unclimbable != null && instance.properties.unclimbable == true) {
						gate.collider.isClimbable = false;
					} else {
						gate.collider.isClimbable = true;
					}
					addGameObject(gate);
					gates.Add(gate);
				}
			} else if (objectName == "no scroll") {
				if (!server.fixedCamera) {
					var shape = new Shape(points);
					ScrollFreeDir dir = ScrollFreeDir.None;
					bool snap = false;
					if (instance.properties != null) {
						if (instance.properties.snap != null) snap = true;
						if ((string)instance.properties.freeDir == "up") dir = ScrollFreeDir.Up;
						if ((string)instance.properties.freeDir == "down") dir = ScrollFreeDir.Down;
						if ((string)instance.properties.freeDir == "left") dir = ScrollFreeDir.Left;
						if ((string)instance.properties.freeDir == "right") dir = ScrollFreeDir.Right;
					}
					noScrolls.Add(new NoScroll(instanceName, shape, dir, snap));
				}
			} else if (objectName == "kill zone") {
				bool killInvuln = instance.properties.killInvuln ?? false;
				float? damage = instance.properties.damage;
				bool flinch = instance.properties.flinch ?? false;
				float hitCooldown = instance.properties.hitCooldown ?? 1;
				if (mapVersion == 0) {
					hitCooldown *= 60;
				}

				var killZone = new KillZone(instanceName, points, killInvuln, damage, flinch, hitCooldown);
				addGameObject(killZone);
			} else if (instanceName.StartsWith("Sand Zone")) {
				SandZone sandZone = new SandZone(
					instanceName, points
				);
				addGameObject(sandZone);
			} else if (objectName == "move zone") {
				float moveX = (float?)instance.properties.moveX ?? 0;
				float moveY = (float?)instance.properties.moveY ?? 0;

				if (mapVersion == 0) {
					moveX /= 60;
					moveY /= 60;
				}
				var moveZone = new MoveZone(
					instanceName, points,
					moveX, moveY
				);
				addGameObject(moveZone);
			} else if (objectName == "jump zone") {
				float jumpTime = instance.properties.jumpTime ?? 1;
				string targetNode = instance.properties.targetNode as string ?? "";
				List<string> targetNodes = [];
				if (targetNode != "") {
					string[] tempNodes = targetNode.Split(",");
					foreach (string target in tempNodes) {
						string finalStr = target.Trim();
						if (finalStr.Length > 0) {
							targetNodes.Add(finalStr);
						}
					}
				}
				var jumpZone = new JumpZone(
					instanceName, points, targetNodes.ToArray(),
					Helpers.convertDynamicToDir(instance.properties.forceDir), jumpTime
				);
				addGameObject(jumpZone);
			} else if (objectName == "turn zone") {
				bool jumpAfterTurn = instance.properties.jumpAfterTurn ?? false;
				string turnDirStr = instance.properties.turnDir ?? "";
				int turnDir = turnDirStr == "right" ? 1 : -1;

				var turnZone = new TurnZone(instanceName, points, turnDir, jumpAfterTurn);
				addGameObject(turnZone);
			} else if (objectName == "brake Zone") {
				var brakeZone = new BrakeZone(instanceName, points);
				addGameObject(brakeZone);
			} else if (objectName == "spawn point") {
				var properties = instance.properties;
				var sp = new SpawnPoint(instanceName, pos, xDir, -1);
				if (properties?.raceStartSpawn == true) {
					if (isRace()) {
						spawnPoints.Add(sp);
						raceStartSpawnPoints.Add(sp);
					}
				} else {
					spawnPoints.Add(sp);
				}
			} else if (objectName == "red spawn") {
				var properties = instance.properties;
				float xOff = 0;
				if (levelData.name == "centralcomputer" && gameMode is ControlPoints) {
					xOff = -500;
				}

				int redSpawnXDir = -1;
				if (nullableFlipX != null) {
					redSpawnXDir = nullableFlipX.Value == true ? -1 : 1;
				}

				spawnPoints.Add(new SpawnPoint(
					instanceName, pos.addxy(xOff, 0), redSpawnXDir, GameMode.redAlliance)
				);
			} else if (objectName == "blue spawn") {
				var properties = instance.properties;
				spawnPoints.Add(new SpawnPoint(instanceName, pos, xDir, GameMode.blueAlliance));
			} else if (objectName == "red flag") {
				if (gameMode is CTF) {
					redFlag = new Flag(GameMode.redAlliance, pos, redFlagNetId, isHost);
				}
			} else if (objectName == "blue flag") {
				if (gameMode is CTF) {
					blueFlag = new Flag(GameMode.blueAlliance, pos, blueFlagNetId, isHost);
				}
			} else if (objectName == "control point") {
				if (gameMode is ControlPoints) {
					int num = (int)instance.properties.num;
					ushort netId;
					float offsetY = 0;
					if (num < 0) {
						continue;
					}
					if (num == 1) {
						netId = cp1NetId;
					} else {
						netId = cp2NetId;
					}
					int captureTime = instance.properties.captureTime != null ? (int)instance.properties.captureTime : 30;
					int awardTime = instance.properties.awardTime != null ? (int)instance.properties.awardTime : 0;
					controlPoints.Add(new ControlPoint(GameMode.redAlliance, pos, num, false, captureTime, awardTime, netId, isHost) { yOff = offsetY });
				} else if (gameMode is KingOfTheHill) {
					bool isHill = (bool?)instance.properties.hill ?? false;
					ushort netId;
					if (isHill) {
						netId = cp1NetId;
						int captureTime = 30;
						float offsetY = 0;
						hill = new ControlPoint(
							GameMode.neutralAlliance, pos, 1, true,
							captureTime, 0, netId, isHost
						) {
							yOff = offsetY
						};
					}
				}
			} else if (objectName == "node") {
				var node = new NavMeshNode(instanceName, pos, instance.properties);
				navMeshNodes.Add(node);
			} else if (objectName == "large health") {
				if (!pickupRestricted(instance)) {
					itemSpawners.Add(new ItemSpawner(pos, typeof(LargeHealthPickup), 0, 15, xDir));
				}
			} else if (objectName == "small health") {
				if (!pickupRestricted(instance)) {
					itemSpawners.Add(new ItemSpawner(pos, typeof(SmallHealthPickup), 0, 15, xDir));
				}
			} else if (objectName == "large ammo") {
				if (!pickupRestricted(instance)) {
					itemSpawners.Add(new ItemSpawner(pos, typeof(LargeAmmoPickup), 0, 15, xDir));
				}
			} else if (objectName == "small ammo") {
				if (!pickupRestricted(instance)) {
					itemSpawners.Add(new ItemSpawner(pos, typeof(SmallAmmoPickup), 0, 15, xDir));
				}
			} else if (objectName == "ride armor") {
				if (!pickupRestricted(instance) && !server.disableVehicles) {
					string raType = instance.properties?.raType ?? "n";
					bool isPlat = instance.properties?.isPlat ?? false;
					(string rideArmorType, int altRide) = raType.ToLower() switch {
						"n" => ("n", 0),
						"k" => ("k", 0),
						"h" => ("h", 0),
						"f" => ("f", 0),
						"g" => ("g", 1),
						"mg" => ("mg", 1),
						"d" => ("d", 0),
						"b" => ("b", 0),
						"b2" => ("b2", 1),
						"eg" => ("eg01", 1),
						"r" => ("rabbit", 0),
						_ => ("n", 0)
					};
					var spawner = new ActorSpawner(
						[$"ride_armor_{rideArmorType}", "ride_armor"],
						pos, xDir, -1, 60 * 60,
						[(byte)(isPlat ? 1 : 0), (byte)altRide, 0], true
					);
					vehicleSpawners.Add(spawner);
				}
			} else if (objectName == "ride chaser") {
				supportsRideChasers = true;
				bool isCheckpoint = instance.properties?.isCheckpoint ?? false;
				if (!pickupRestricted(instance) && !server.disableVehicles) {
					if (!isCheckpoint) {
						var rcSpawner = new ItemSpawner(pos, typeof(RideChaser), 0, 60, xDir);
						itemSpawners.Add(rcSpawner);
					} else {
						var rcSpawners = new List<ItemSpawner>();
						for (int i = 0; i < 12; i++) {
							var rcSpawner = new ItemSpawner(pos, typeof(RideChaser), 0, 60, xDir);
							rcSpawner.isStacked = true;
							rcSpawner.stackAssignedPlayerId = i;
							itemSpawners.Add(rcSpawner);
							rcSpawners.Add(rcSpawner);
						}
					}
				}
			} else if (objectName == "enemy spawner") {
				// Partse team number. Default to -1 if null.
				int teamNum = instance.properties.teamNum ?? -1;
				int? respawnTime = (int?)instance.properties.respawnTime;
				// Make the team be neutral if not on a team match.
				if (!gameMode.isTeamMode && teamNum >= 0) {
					teamNum = -1;
				}
				// Parse types, default to empty if null.
				string[] types = [""];
				if (instance.properties.type is string[] typeArr) {
					types = typeArr;
				}
				// Then initalize the spawner.
				enemySpawners.Add(new ActorSpawner(types, pos, xDir, teamNum, respawnTime));
			} else if (objectName == "pickup spawner") {
				// Parse ID, we default to that.
				string id = (string?)instance.properties.id ?? "";
				id = id.Trim();
				// Skip if ID is null.
				// Means it was not set up correctly.
				if (id == "") { continue; }
				// Parse types, default to empty if null.
				string[] types = [id];
				if (instance.properties.type is string[] typeArr) {
					types = [id, .. typeArr];
				}
				for (int i = 0; i < types.Length; i++) {
					types[i] = types[i].Trim().ToLowerInvariant();
				}
				// Load other stuff.
				int? respawnTime = (int?)instance.properties.respawnTime;
				// Then initalize the spawner.
				pickupSpawners.Add(new PickupSpawner(types, pos, xDir, respawnTime));
			}
			// One way platforms.
			else if (objectName == "one way") {
				// Parse direction.
				// If both are null we default to (-1, 0)
				int? xgDir = instance.properties?.xDir;
				int? ygDir = instance.properties?.yDir;
				if (xgDir == null && ygDir == null) {
					xgDir = 0;
					ygDir = -1;
				}
				// Otherwise we default it to 0.
				xgDir ??= 0;
				ygDir ??= 0;
				// Then we create a normal based on it.
				Point lockDir = new(Math.Sign(xgDir.Value), Math.Sign(ygDir.Value));
				// And initalize the object.
				OneWay oneWay = new OneWay(instanceName, points, lockDir);
				addGameObject(oneWay);
			}
			// Camera Zones.
			else if (objectName == "camera zone") {
				camZone.Add(new CameraZone(instanceName, points));
			}
			// Map sprites.
			else if (objectName.StartsWith("map sprite")) {
				bool enabledInLargeCam = instance.properties.enabledInLargeCam ?? true;
				int destructableFlag = instance.properties?.destructableFlag ?? 0;
				int repeatX = instance.properties.repeatX ?? 1;
				int repeatY = instance.properties.repeatY ?? 1;
				string spriteName = instance.properties.spriteName;
				string gibSpriteName = instance.properties.gibSpriteName;
				int repeatXPadding = instance.properties.repeatXPadding ?? 0;
				int repeatYPadding = instance.properties.repeatYPadding ?? 0;
				long zIndex = getZIndexFromProperty(instance.properties.zIndex, ZIndex.Background + 5);
				int? rawParallaxIndex = instance.properties.parallaxIndex;
				if (rawParallaxIndex != null) {
					zIndex = ZIndex.Parallax - 5;
				}
				int health = instance.properties.destructableHealth ?? 12;
				string destroyInstanceName = instance.properties.destroyInstanceName ?? "";
				string enableInstanceName = instance.properties.enableInstanceName ?? "";

				var spriteWidth = Global.sprites[spriteName].frames[0].rect.w();
				var spriteHeight = Global.sprites[spriteName].frames[0].rect.h();

				if (!enabledInLargeCam && server.fixedCamera) {
					// Do not add the map sprite if disabled in large cam.
				}
				// Add as parallax.
				else if (rawParallaxIndex != null) {
					if (Options.main.enableMapSprites) {
						int parallaxIndex = rawParallaxIndex.Value - 1;
						if (parallaxSprites.InRange(parallaxIndex)) {
							for (int i = 0; i < repeatY; i++) {
								for (int j = 0; j < repeatX; j++) {
									Point mapSpritePos = new Point
									(
										pos.x + (j * (xDir) * (repeatXPadding + spriteWidth)),
										pos.y + (i * (yDir) * (repeatYPadding + spriteHeight))
									);
									var parallaxSprite = new ParallaxSprite(spriteName, mapSpritePos, xDir, yDir);
									parallaxSprites[parallaxIndex].Add(parallaxSprite);
								}
							}
						}
					}
				}
				// Add as solid wall.
				else if (destructableFlag > 0) {
					// Parse default-disabled instaces.
					if (enableInstanceName != "") {
						disabledInstances.AddRange(enableInstanceName
							.Split(",")
							.Select(n => n.Trim().ToLowerInvariant())
							.Where(n => n != "")
						);
					}
					for (int i = 0; i < repeatY; i++) {
						for (int j = 0; j < repeatX; j++) {
							Point mapSpritePos = new Point
							(
								pos.x + (j * xDir * (repeatXPadding + spriteWidth)),
								pos.y + (i * yDir * (repeatYPadding + spriteHeight))
							);
							CrackedWall crackedWall = new CrackedWall(
								mapSpritePos, spriteName, gibSpriteName,
								xDir, yDir, destructableFlag, health,
								destroyInstanceName, enableInstanceName, true
							);
							crackedWall.name = instanceName;
							crackedWall.isGlass = instance.properties.isGlass ?? false;
							float? tempTime = (float?)instance.properties.glassTimer;
							if (crackedWall.isGlass && tempTime != null) {
								float tempTime2 = MathF.Ceiling(tempTime.Value * 60);
								if (tempTime > 1) {
									crackedWall.glassMaxTime = tempTime2;
								}
							}
							crackedWall.respawnTime = instance.properties.respawnTime ?? null;
							if (crackedWall.respawnTime != null) {
								crackedWall.respawnTime *= 60;
							}
							crackedWall.setzIndex(zIndex);

							float damageReduction =  instance.properties.damageReduction ?? 0;
							damageReduction = damageReduction / 100f;
							damageReduction = Helpers.clamp(damageReduction, 0, 1);
							crackedWall.damageReduction = damageReduction;
						}
					}
				}
				// Add as sprite.
				else if (Options.main.enableMapSprites) {
					for (int i = 0; i < repeatY; i++) {
						for (int j = 0; j < repeatX; j++) {
							Point mapSpritePos = new Point
							(
								pos.x + (j * xDir * (repeatXPadding + spriteWidth)),
								pos.y + (i * yDir * (repeatYPadding + spriteHeight))
							);
							var anim = new Actor(spriteName, mapSpritePos, null, true, true);
							anim.xDir = xDir;
							anim.yDir = yDir;
							anim.name = instanceName;
							anim.setzIndex(zIndex);
							mapSprites.Add(anim);
						}
					}
				}
			} else if (objectName.StartsWith("Jape Memorial")) {
				if (DateTime.UtcNow.Month == 6 && Math.Abs(DateTime.UtcNow.Day - 27) < 4) {
					var japeMemorial = new Anim(pos, "jape_memorial", 1, null, false);
					japeMemorial.zIndex = ZIndex.Background + 100;
				}
			} else if (objectName.StartsWith("goal")) {
				if (isRace()) {
					if (goal != null) {
						throw new Exception("Multiple goals not allowed in race mode.");
					}
					var actor = new VictoryPoint(pos);
					actor.name = instanceName;
					goal = actor;
					addGameObject(actor);
				}
			} else if (objectName.StartsWith("moving platform")) {
				string spriteName = instance.properties.spriteName ?? "";
				string idleSpriteName = instance.properties.idleSpriteName ?? "";
				string moveData = instance.properties.moveData ?? "";
				float timeOffset = instance.properties.timeOffset ?? 0;
				float moveSpeed = instance.properties.moveSpeed ?? 50;

				string nodeName = instance.properties.nodeName ?? "";
				string killZoneName = instance.properties.killZoneName ?? "";
				string crackedWallName = instance.properties.crackedWallName ?? "";

				bool flipXOnMoveLeft = instance.properties.flipXOnMoveLeft ?? false;
				bool flipYOnMoveUp = instance.properties.flipYOnMoveUp ?? false;

				long zIndex = getZIndexFromProperty(instance.properties.zIndex, ZIndex.Default);

				float? onewayX = instance.properties.onewayX ?? null;
				float? onewayY = instance.properties.onewayY ?? null;
				Point? oneway = null;
				if (onewayX != null && onewayX != 0 || onewayY != null && onewayY != 0) {
					oneway = new Point(
						Math.Sign(onewayX ?? 0),
						Math.Sign(onewayY ?? 0)
					);
				}
				var platform = new MovingPlatform(
					spriteName, idleSpriteName,
					pos, moveData, moveSpeed,
					timeOffset,
					nodeName, killZoneName, crackedWallName,
					zIndex, flipXOnMoveLeft, flipYOnMoveUp,
					oneway
				);
				movingPlatforms.Add(platform);
				addGameObject(platform);
			} else if (objectName.StartsWith("music source")) {
				string musicName = instance.properties.musicName ?? "";
				if (musicName != "") {
					if (!Global.musics.ContainsKey(musicName)) {
						throw new Exception(
							"Music Source with music name " + musicName + " not found.\n" +
							"If music is in custom map folder, format as CUSTOM_MAP_NAME:MUSIC_NAME"
						);
					} else {
						var actor = new Actor("empty", pos, null, true, false);
						actor.useGravity = false;
						actor.name = instanceName;
						actor.addMusicSource(musicName, pos, true);
						addGameObject(actor);
					}
				}
			} else {
				var actor = new Actor(
					instance.spriteName, pos, mainPlayer.getNextActorNetId(), isHost, false
				);
				actor.name = instanceName;
				addGameObject(actor);
			}
		}

		// Disable the selected instances at boot.
		/*
		foreach (string instance in disabledInstances) {
			GameObject? gobj = gameObjects.FirstOrDefault(
				go => go.name.ToLower() == instance
			);
			if (gobj != null) {
				if (gobj is Actor actor) {
					actor.disabled = true;
				} else if (gobj is Geometry geometry) {
					geometry.disabled = true;
				}
			}
			NoScroll? ns = noScrolls.FirstOrDefault(
				ns => ns.name.ToLower() == instance
			);
			if (ns != null) {
				ns.disabled = true;
			}
		}
		*/
		if (Global.isHost) {
			var neutralSpawns = spawnPoints.Where((spawnPoint) => {
				return spawnPoint.alliance == -1;
			}).ToList();

			var randomSpawn = neutralSpawns.GetRandomItem();
			int indexOf = spawnPoints.IndexOf(randomSpawn);
			if (indexOf == -1) indexOf = 0;
			gameMode.safeZoneSpawnIndex = (byte)indexOf;
		}

		controlPoints.Sort((cp1, cp2) => cp1.num - cp2.num);
		foreach (var navMeshNode in navMeshNodes) {
			navMeshNode.setNeighbors(navMeshNodes, gameObjects.ToList());
		}

		// Dynamically assign nodes based on their proximity
		if (controlPoints.Count > 0) {
			controlPoints[0].navMeshNode = navMeshNodes.OrderBy(node => node.pos.distanceTo(controlPoints[0].pos)).First();
		}
		if (controlPoints.Count > 1) {
			controlPoints[1].navMeshNode = navMeshNodes.OrderBy(node => node.pos.distanceTo(controlPoints[1].pos)).First();
		}
		if (hill != null) {
			hill.navMeshNode = navMeshNodes.OrderBy(node => node.pos.distanceTo(hill.pos)).First();
		}
		if (redFlag != null) {
			redFlagNode = navMeshNodes.OrderBy(node => node.pos.distanceTo(redFlag.pos)).First();
		}
		if (blueFlag != null) {
			blueFlagNode = navMeshNodes.OrderBy(node => node.pos.distanceTo(blueFlag.pos)).First();
		}
		if (goal != null && navMeshNodes.Count > 0) {
			goalNode = navMeshNodes.OrderBy(node => node.pos.distanceTo(goal.pos)).First();
		}

		if (navMeshNodes.Count == 0) {
			foreach (var spawnPoint in spawnPoints) {
				navMeshNodes.Add(new NavMeshNode("Node" + spawnPoint.name, spawnPoint.pos, null));
			}
		}

		twoFrameCycle = 0;

		if (Global.serverClient == null) {
			for (var i = 0; i < server.botCount; i++) {
				int charNum;

				int alliance;
				int id = mainPlayer.id + i + 1;
				if (!gameMode.isTeamMode) {
					alliance = id;
				} else {
					alliance = Server.getMatchInitAutobalanceTeam(players, teamNum);
				}
				int[] charList = {0, 1, 2, 4, 5, 6};
				if (equalCharDistribution) {
					if (!gameMode.isTeamMode) {
						charNum = charList[equalCharDistributer % charList.Length];
						equalCharDistributer++;
					} else {
						if (alliance == GameMode.redAlliance) {
							charNum = charList[equalCharDistributerRed % charList.Length];
							equalCharDistributerRed++;
						} else {
							charNum = charList[equalCharDistributerBlue % charList.Length];
							equalCharDistributerBlue++;
						}
					}
				} else {
					charNum = charList[Helpers.randomRange(0, charList.Length - 1)];
				}

				PlayerCharData playerData = null;

				// Overrides from 1v1 select character menu
				if (i < cpuDatas.Count) {
					if (!cpuDatas[i].isRandom) {
						charNum = cpuDatas[i].charNum;
					}
					if (gameMode.isTeamMode && cpuDatas[i].alliance >= 0) {
						alliance = cpuDatas[i].alliance;
					}
				}
				playerData = cpuDatas.InRange(i) ? cpuDatas[i] : null;

				if (Global.anyQuickStart) {
					charNum = Global.quickStartBotCharNum;
					Global.quickStartBotCharNum++;
					Global.quickStartBotCharNum = Global.quickStartBotCharNum % 5;
				}

				// CHANGECHARTOZERO, SWITCHCHARTOZERO
				if (Global.quickStartSameChar != null) {
					charNum = Global.quickStartSameChar.Value;
				}

				var cpu = new Player(
					"CPU" + (i + 1).ToString(), id, charNum,
					playerData, true, true, alliance, new Input(true), null
				);
				players.Add(cpu);
			}
		}

		string musicKey = levelData.getMusicKey(players);
		Global.changeMusic(musicKey);

		if (isHost) {
			Global.serverClient?.rpc(RPC.updateStarted);
		}

		if (joinedLate) {
			Global.serverClient?.rpc(
				RPC.joinLateRequest, Helpers.serialize(Global.serverClient.serverPlayer)
			);
		}

		startGoCount = gameObjects.Count;
		startGridCount = getGridCount();
		startTGridCount = getTGridCount();

		//var p = mainPlayer;
		//new Mechaniloid(new Point(128, 128), p, 1, new MechaniloidWeapon(p, MechaniloidType.Hopper), MechaniloidType.Hopper, p.getNextActorNetId(), true);
	}

	public void changeCameraScale(float scale) {
		if (server.fixedCamera) {
			scale *= 2;
		}
		Global.viewSize = scale;
		Global.view.Size = new Vector2f(Global.viewScreenW, Global.viewScreenH);
	}

	private long getZIndexFromProperty(dynamic property, long defaultZIndex) {
		string zIndexString = property;
		long zIndex;
		if (zIndexString == "aboveForeground") zIndex = ZIndex.Foreground + 5;
		else if (zIndexString == "aboveInstances") zIndex = ZIndex.Default - 5;
		else if (zIndexString == "aboveBackground") zIndex = ZIndex.Background + 5;
		else if (zIndexString == "aboveBackwall") zIndex = ZIndex.Backwall + 5;
		else if (zIndexString == "aboveParallax") zIndex = ZIndex.Parallax + 5;
		else zIndex = defaultZIndex;
		return zIndex;
	}

	public void addEffect(Effect effect) {
		effects.Add(effect);
	}

	public float getTopScreenY(float charY) {
		float topScreenY = camera.fpY;
		if (server.fixedCamera) {
			float charYDistToTop = Helpers.clampMin0(charY - (camera.fpY + Global.screenH / 2));
			float incAmount = Math.Min(charYDistToTop, Global.screenH / 2);
			topScreenY += incAmount;
		}
		return topScreenY;
	}

	public CrackedWall? getCrackedWallById(byte crackedWallId) {
		foreach (GameObject go in gameObjects) {
			if (go is CrackedWall cw && cw.id == crackedWallId) {
				return cw;
			}
		}
		return null;
	}

	/*public void addFailedSpawn(int playerId, Point point, int xDir, ushort netId) {
		if (!failedSpawns.ContainsKey(playerId)) {
			failedSpawns[playerId] = new FailedSpawn(point, xDir, netId);
		} else {
			failedSpawns[playerId].time += Global.spf;
		}
	}*/

	public bool pickupRestricted(dynamic instance) {
		if (server?.customMatchSettings?.pickupItems == false) {
			return true;
		}
		return otherRestricted(instance);
	}
	public bool otherRestricted(dynamic instance) {
		if (instance.properties.nonDmOnly == true && (
			server.gameMode.Contains(GameMode.Deathmatch) ||
			server.gameMode.Contains(GameMode.Elimination) ||
			server.gameMode.Contains(GameMode.ElimAlt)
		)) {
			return true;
		}
		if (instance.properties.nonCpOnly == true &&
			server.gameMode.Contains(GameMode.ControlPoint)
		) {
			return true;
		}
		if (instance.properties.nonCtfOnly == true &&
			server.gameMode.Contains(GameMode.CTF)
		) {
			return true;
		}
		if (instance.properties.nonKothOnly == true &&
			server.gameMode.Contains(GameMode.KingOfTheHill)
		) {
			return true;
		}
		if (instance.properties.dmOnly == true &&
			!server.gameMode.Contains(GameMode.Deathmatch) &&
			!server.gameMode.Contains(GameMode.Elimination) &&
			!server.gameMode.Contains(GameMode.ElimAlt)
		) {
			return true;
		}
		return false;
	}

	public void joinedLateSyncPlayers(PlayerPB[] hostPlayers) {
		if (hostPlayers == null) {
			return;
		}
		foreach (PlayerPB hostPlayer in hostPlayers) {
			if (hostPlayer.serverPlayer.id == mainPlayer.id) continue;
			Player? player = players.Find(p => p.id == hostPlayer.serverPlayer.id);
			if (player == null) continue;
			if (player.ownedByLocalPlayer) continue;

			player.alliance = hostPlayer.alliance;
			player.newAlliance = hostPlayer.newAlliance;
			player.score = hostPlayer.serverPlayer.score;
			player.kills = hostPlayer.serverPlayer.kills;
			player.deaths = hostPlayer.serverPlayer.deaths;
			player.assists = hostPlayer.serverPlayer.assists;
			player.newCharNum = hostPlayer.newCharNum;
			player.charNum = hostPlayer.currentCharNum != -1 ? hostPlayer.currentCharNum : player.newCharNum;
			player.curMaxNetId = hostPlayer.curMaxNetId;
			player.warpedInOnce = hostPlayer.warpedIn;
			player.readyTime = hostPlayer.readyTime;
			player.readyTextOver = true;
			player.loadout = hostPlayer.loadoutData;

			if (hostPlayer.currentCharNum != -1 &&
				hostPlayer.charNetId != ushort.MaxValue &&
				player.character == null
			) {
				int targetCharNum = hostPlayer.currentCharNum;
				LoadoutData currentLoadout = player.loadout;
				if (hostPlayer.atransLoadout != null) {
					currentLoadout = hostPlayer.atransLoadout;
				}
				player.spawnCharAtPoint(
					targetCharNum, player.getCharSpawnData(targetCharNum, loadout: currentLoadout),
					new Point(hostPlayer.charXPos, hostPlayer.charYPos),
					hostPlayer.charXDir, hostPlayer.charNetId,
					sendRpc: false
				);
			}
		}
	}

	public void joinedLateSyncControlPoints(ControlPointResponseModel[] controlPointResponseModels) {
		if (controlPointResponseModels == null) return;

		foreach (var controlPointResponseModel in controlPointResponseModels) {
			ControlPoint? controlPoint = controlPoints.FirstOrDefault(
				c => c.num == controlPointResponseModel.num
			);
			if (controlPoint == null) {
				continue;
			}
			controlPoint.alliance = controlPointResponseModel.alliance;
			controlPoint.num = controlPointResponseModel.num;
			controlPoint.locked = controlPointResponseModel.locked;
			controlPoint.captured = controlPointResponseModel.captured;
			controlPoint.captureTime = controlPointResponseModel.captureTime;
		}
	}

	public void joinedLateSyncActors(ActorRpcResponse[] responses) {
		// Return if it's 0.
		if (responses.Length == 0) {
			return;
		}
		// First we order them by their netIDs.
		// Then we order the responses by reverse ownerIDs, so we create the owner first.
		responses = (responses
			.OrderBy(r => r.netId)
			.OrderBy(r => r.ownerId == ushort.MaxValue ? -1 : r.ownerId)
			.ToArray()
		);
		// Iterate over the whole list.
		foreach (ActorRpcResponse cresponse in responses) {
			// Copy to local to do modificaitons.
			ActorRpcResponse response = cresponse;
			// Ignore actors that already exist.
			if (getActorByNetId(response.netId) != null) {
				continue;
			}
			// Skip if the owner playeris not there anymore.
			// As would be no one to update them if they are localOnly.
			Player? player = getPlayerById(response.playerId);
			if (player == null) {
				continue;
			}
			// Set up vars.
			Point pos = new(response.posX, response.posY);
			Actor? owner = null;
			if (response.ownerId != ushort.MaxValue) {
				owner = getActorByNetId(response.ownerId);
			}
			// Because Protobuff just plain sucks.
			if (response.extraData == null) {
				response.extraData = [];
			}
			// When is projectile.
			if (response.isProj) {
				ProjParameters args = new() {
					projId = response.actorId,
					pos = pos,
					xDir = response.xDir,
					player = player,
					netId = response.netId,
					angle = Helpers.byteToDegree(response.byteAngle),
					byteAngle = response.byteAngle,
					extraData = response.extraData,
					owner = owner,
				};
				byte[] byteArgs = RPC.createProj.getSendBytes(args);
				RPC.createProj.invoke(byteArgs);
			}
			// When is not a projectile.
			else {
				ActorRpcParameters args = new() {
					actorId = response.actorId,
					pos = pos,
					xDir = response.xDir,
					player = player,
					netId = response.netId,
					angle = Helpers.byteToDegree(response.byteAngle),
					byteAngle = response.byteAngle,
					extraData = response.extraData,
					owner = owner,
				};
				byte[] byteArgs = RPC.createActor.getSendBytes(args);
				RPC.createActor.invoke(byteArgs);
			}
		}
	}

	public Actor? getActorByNetId(ushort netId, bool getDestroyed = false) {
		/*
		foreach (var go in gameObjects) {
			var actor = go as Actor;
			if (actor?.netId == netId) {
				return actor;
			}
		}
		return null;
		*/
		if (actorsById.ContainsKey(netId)) {
			return actorsById[netId];
		}
		if (getDestroyed && destroyedActorsById.ContainsKey(netId)) {
			return destroyedActorsById[netId];
		}
		return null;
	}

	public string getNetIdDump() {
		string dump = "";
		foreach (var go in gameObjects) {
			var actor = go as Actor;
			if (actor == null) continue;
			if (actor.netId == null) continue;
			dump += actor.name + ":" + actor.sprite?.name + ":" + actor.netId + "\n";
		}
		return dump;
	}

	public Player? getPlayerById(int? id) {
		if (id == byte.MaxValue) {
			return Player.stagePlayer;
		}
		return players.Find(p => p.id == id);
	}

	public Player getPlayerByIdSafe(int? id) {
		if (id == null || id == byte.MaxValue) {
			return Player.stagePlayer;
		}
		return players.Find(p => p.id == id) ?? Player.errorPlayer;
	}

	public Player? getPlayerByName(string name) {
		return players.Find(p => p.name == name);
	}

	public void addPlayer(ServerPlayer serverPlayer, bool joinedLate) {
		bool isPlayerIdMainPlayer;

		if (Global.serverClient != null) isPlayerIdMainPlayer = (
			serverPlayer.id == Global.serverClient.serverPlayer.id
		);
		else isPlayerIdMainPlayer = (serverPlayer.id == 0);

		// Player already exists, do not re-add
		if (players.Any(p => p.id == serverPlayer.id)) {
			return;
		}

		Input input = isPlayerIdMainPlayer ? Global.input : new Input(false);

		bool ownedByLocalPlayer = serverPlayer.isBot ? Global.isHost : isPlayerIdMainPlayer;
		bool isBot = Global.isHost ? serverPlayer.isBot : false;

		var player = new Player(
			serverPlayer.name, serverPlayer.id,
			serverPlayer.spawnCharNum, playerData, isBot,
			ownedByLocalPlayer, serverPlayer.alliance, input, serverPlayer
		);
		if (joinedLate) {
			player.warpedInOnce = true;
			player.readyTime = 10;
		}
		players.Add(player);

		if (isPlayerIdMainPlayer) {
			mainPlayer = player;
			equalCharDistribution = Helpers.randomRange(0, 1) == 0 ? true : false;
			if (equalCharDistribution) {
				equalCharDistributer = mainPlayer.charNum + 1;
				equalCharDistributerRed = equalCharDistributer;
				equalCharDistributerBlue = equalCharDistributer;
			}
		}

		if (joinedLate && gameMode != null && player.ownedByLocalPlayer) {
			string joinMsg = serverPlayer.name + " joined";
			if (player.isBot) joinMsg = serverPlayer.name + " added to match.";
			gameMode.chatMenu.addChatEntry(new ChatEntry(joinMsg, null, null, true), sendRpc: true);
		}
	}

	public void removePlayer(Player player, int mode = -1) {
		if (!players.Contains(player)) return;

		string reason = mode switch {
			0 => " (Disconected)",
			1 => " (Bot removed)",
			2 => " (Sync)",
			_ => ""
		};

		string leaveMsg = $"{player.name} left match.{reason}";
		if (player.isBot) {
			leaveMsg = player.name + " removed from match.";
		}
		gameMode.chatMenu.addChatEntry(new ChatEntry(leaveMsg, null, null, true));
		player.destroy();
		players.Remove(player);
		var nsps = nonSpecPlayers();
		if (nsps.Count == 1 && is1v1()) {
			nsps[0].score = server.playTo;
		}
	}

	public bool isSendMessageFrame() {
		return (
			!Global.isSkippingFrames && (
				Global.tickRate <= 1 ||
				nonSkippedframeCount % Global.tickRate == 0
			)
		);
	}

	public bool isAfkWarn() {
		if (Global.isOffline ||
			server?.hidden == true ||
			Global.debug ||
			gameMode.isOver ||
			Global.isHost ||
			mainPlayer.isSpectator
		) {
			return false;
		}
		return time - Global.input.lastUpdateTime > afkWarnTime;
	}

	public string afkWarnTimeAmount() {
		float amount = afkKickTime - (time - Global.input.lastUpdateTime);
		return ((int)amount).ToString();
	}

	public bool isAfk() {
		if (Global.isOffline ||
			server?.hidden == true ||
			Global.debug ||
			gameMode.isOver ||
			Global.isHost ||
			mainPlayer.isSpectator

		) {
			return false;
		}
		return time - Global.input.lastUpdateTime > afkKickTime;
	}

	public void checkAfk() {
		if (isAfk()) {
			if (!mainPlayer.isSpectator) {
				Global.leaveMatchSignal = new LeaveMatchSignal(LeaveMatchScenario.Kicked, null, "Automatic AFK Kick");
			}
		}
	}

	public void setMainPlayerSpectate() {
		mainPlayer.setSpectate(!mainPlayer.isSpectator);
		mainPlayer.forceKill();
		specPlayer = getNextSpecPlayer(1);
	}

	public void updateLevelShaders() {
		if (backgroundShader != null) {
			backgroundShader.SetUniform("t", time);
			if (backgroundShaderImage != null) {
				backgroundShader.SetUniform("image", backgroundShaderImage);
				backgroundShader.SetUniform("imageW", (int)backgroundShaderImage.Size.X);
				backgroundShader.SetUniform("imageH", (int)backgroundShaderImage.Size.Y);
			}
		}
		if (backwallShader != null) {
			backwallShader.SetUniform("t", time);
			if (backwallShaderImage != null) {
				backwallShader.SetUniform("image", backwallShaderImage);
				backwallShader.SetUniform("imageW", (int)backwallShaderImage.Size.X);
				backwallShader.SetUniform("imageH", (int)backwallShaderImage.Size.Y);
			}
		}
		if (foregroundShader != null) {
			foregroundShader.SetUniform("t", time);
			if (foregroundShaderImage != null) {
				foregroundShader.SetUniform("image", foregroundShaderImage);
				foregroundShader.SetUniform("imageW", (int)foregroundShaderImage.Size.X);
				foregroundShader.SetUniform("imageH", (int)foregroundShaderImage.Size.Y);
			}
		}
		if (parallaxShader != null) {
			parallaxShader.SetUniform("t", time);
			if (parallaxShaderImage != null) {
				parallaxShader.SetUniform("image", parallaxShaderImage);
				parallaxShader.SetUniform("imageW", (int)parallaxShaderImage.Size.X);
				parallaxShader.SetUniform("imageH", (int)parallaxShaderImage.Size.Y);
			}
		}
	}

	public void update() {
		time += Global.spf;

		updateLevelShaders();
		checkAfk();

		Global.input.updateAimToggle(mainPlayer);
		Global.input.updateFrameToPressedControls(mainPlayer);

		syncValue += Global.spf;
		if (!Global.isHost && hostSyncValue != null) {
			syncValue = Helpers.lerp(syncValue, hostSyncValue.Value, Global.spf * 5f);
		}

		foreach (MovingPlatform platform in movingPlatforms) {
			platform.update(syncValue);
		}

		for (int i = 0; i < parallaxOffsets.Count; i++) {
			float speedX = parallaxes[i].scrollSpeedX;
			float speedY = parallaxes[i].scrollSpeedY;
			if (speedX != 0 || speedY != 0) {
				parallaxOffsets[i] = parallaxOffsets[i].add(new Point(Global.spf * speedX, Global.spf * speedY));

				Texture[,] parallaxTextures = levelData.getParallaxTextures(parallaxes[i].path);
				if (parallaxTextures == null) continue;

				Point size = Helpers.getTextureArraySize(parallaxTextures);

				if (MathF.Abs(parallaxOffsets[i].x) > size.x) {
					parallaxOffsets[i] = new Point(0, parallaxOffsets[i].y);
				}
				if (MathF.Abs(parallaxOffsets[i].y) > size.y) {
					parallaxOffsets[i] = new Point(parallaxOffsets[i].x, 0);
				}
			}
		}

		foreach (string key in recentClipCount.Keys.ToList()) {
			List<float> val = recentClipCount[key];
			for (var i = val.Count - 1; i >= 0; i--) {
				val[i] += Global.spf;
				if (val[i] >= 0.05) {
					val.RemoveAt(i);
				}
			}
			recentClipCount[key] = val;
		}

		for (int i = delayedActions.Count - 1; i >= 0; i--) {
			delayedActions[i].time -= Global.spf;
			if (delayedActions[i].time <= 0) {
				delayedActions[i].action.Invoke();
				delayedActions.RemoveAt(i);
			}
		}

		// Call net update before the frame starts.
		netUpdate();

		// Pre Update stuff.
		List<GameObject> gos = gameObjects.ToList();
		foreach (GameObject go in gos) {
			if (go.iDestroyed) {
				continue;
			}
			if (!isTimeSlowed(go, out float slowAmount)) {
				slowAmount = 1;
			}
			Global.speedMul = slowAmount * Global.gameSpeed;
			go.speedMul = slowAmount * Global.gameSpeed;
			go.preUpdate();
			if (go.hasStateMachine) { go.statePreUpdate(); }
			Global.speedMul = Global.gameSpeed;;
		}

		// Preupdate RPCs.
		foreach (PendingRPC pendingRpc in pendingPreUpdateRpcs) {
			pendingRpc.invoke();
		}
		pendingPreUpdateRpcs.Clear();

		foreach (Actor ms in mapSprites) {
			ms.sprite?.update();
		}

		foreach (var go in gos) {
			if (go.iDestroyed) {
				continue;
			}
			if (!isTimeSlowed(go, out float slowAmount)) {
				slowAmount = 1;
			}
			Global.speedMul = slowAmount * Global.gameSpeed;
			go.speedMul = slowAmount * Global.gameSpeed;
			go.update();
			if (go.hasStateMachine) { go.stateUpdate(); }
			go.physicsUpdate();
			if (gameMode.virusStarted > 0 && go is Actor actor &&
				actor.ownedByLocalPlayer && go is IDamagable damagable
			) {
				var szRect = gameMode.safeZoneRect;
				if (actor.collider != null) {
					var colRect = actor.collider.shape.getRect();
					var w4 = colRect.w() / 4;
					var h4 = colRect.h() / 4;
					colRect.x1 += w4;
					colRect.y1 += h4;
					colRect.x2 -= w4;
					colRect.y2 -= h4;
					if (!szRect.overlaps(colRect)) {
						if (!damagable.projectileCooldown.ContainsKey("sigmavirus")) {
							damagable.projectileCooldown["sigmavirus"] = 0;
						}
						if (damagable.projectileCooldown["sigmavirus"] <= 0) {
							actor.playSound("hit");
							actor.addRenderEffect(RenderEffectType.Hit, 3, 6);
							damagable.applyDamage(1, Player.stagePlayer, null, null, null);
							damagable.projectileCooldown["sigmavirus"] = 60;
						}
					}
				}
			}
			Global.speedMul = Global.gameSpeed;
		}

		// Normal update RPCs.
		foreach (PendingRPC pendingRpc in pendingUpdateRpcs) {
			pendingRpc.invoke();
		}
		pendingUpdateRpcs.Clear();

		// Collision shenanigans.
		collidedGObjs.Clear();
		(int x, int y)[] arrayGrid = populatedGrids.OrderBy(
			grid => grid.x + grid.y * 4096
		).ToArray();
		foreach ((int x, int y)gridData in arrayGrid) {
			// Initalize data.
			List<GameObject> currentGrid = new(grid[gridData.x, gridData.y]);
			// Give piority to some objects.
			currentGrid = currentGrid.OrderBy(gameObj => {
				// Terrain at very last.
				// This is used for optimization reasons.
				if (gameObj is Geometry or CrackedWall) {
					return 5;
				}
				// Other non-actor stuff.
				if (gameObj is not Actor actor) {
					return 4;
				}
				// High piorty stuff, like shields.
				if (actor.highPiority) {
					return 0;
				}
				// Low piority stuff.
				// Like Kaiser body.
				if (actor.lowPiority) {
					return 2;
				}
				// Random non-actor stuff.
				if (actor is IDamagable) {
					return 3;
				}
				// Default.
				return 1;
			}).ToList();
			// Get the terrain.
			List<GameObject>? currentTerrainGrid = null;
			if (terrainGrid[gridData.x, gridData.y].Count >= 1) {
				currentTerrainGrid = new List<GameObject>(terrainGrid[gridData.x, gridData.y]);
			}
			// Iterate trough populated grids.
			for (int i = 0; i < currentGrid.Count; i++) {
				// Skip terrain.
				// As terrain is last this just skips terrain coliding with eachother.
				if (currentGrid[i] is Geometry or CrackedWall) {
					break;
				}
				// Skip destroyed stuff.
				if (currentGrid[i].iDestroyed || currentGrid[i].iDisabled) {
					continue;
				}
				for (int j = i+1; j < currentGrid.Count; j++) {
					// Exit if we get destroyed.
					if (currentGrid[i].iDestroyed || currentGrid[i].iDisabled) {
						break;
					}
					// Get order independent hash.
					int hash = currentGrid[i].GetHashCode() ^ currentGrid[j].GetHashCode();
					// Skip checked objects.
					if (collidedGObjs.Contains(hash)) {
						continue;
					}
					// Add to hash as we check.
					collidedGObjs.Add(hash);
					// Skip destroyed stuff.
					if (currentGrid[j].iDestroyed || currentGrid[j].iDisabled) {
						continue;
					}
					// Do preliminary collision checks and skip if we do not instersect.
					if (!checkLossyCollision(currentGrid[i], currentGrid[j])) {
						continue;
					}
					(List<CollideData> iDatas, List<CollideData> jDatas) = getTriggerExact(
						currentGrid[i], currentGrid[j]
					);
					if (iDatas.Count > 0) {
						Global.speedMul = currentGrid[i].speedMul * Global.gameSpeed;
						iDatas = organizeTriggers(iDatas);
						foreach (CollideData collideDataI in iDatas) {
							currentGrid[i].registerCollision(collideDataI);
						}
						Global.speedMul = Global.gameSpeed;
					}
					if (jDatas.Count > 0) {
						Global.speedMul = currentGrid[j].speedMul * Global.gameSpeed;
						jDatas = organizeTriggers(jDatas);
						foreach (CollideData collideDataJ in jDatas) {
							currentGrid[j].registerCollision(collideDataJ);
						}
						Global.speedMul = Global.gameSpeed;
					}
				}
				// Continue if we get destroyed.
				if (currentTerrainGrid == null || currentGrid[i].iDestroyed || currentGrid[i].iDisabled) {
					continue;
				}
				foreach (GameObject wallObj in currentTerrainGrid) {
					// Get order independent hash.
					int hash = currentGrid[i].GetHashCode() ^ wallObj.GetHashCode();

					if (currentGrid[i] is not Actor actor || wallObj.iDestroyed || wallObj.iDisabled) {
						continue;
					}
					// Skip checked objects.
					if (collidedGObjs.Contains(hash)) {
						continue;
					}
					// Add to hash as we check.
					collidedGObjs.Add(hash);
					// Do preliminary collision checks and skip if we do not instersect.
					if (!checkLossyCollision(currentGrid[i], wallObj)) {
						continue;
					}
					(CollideData? iData, CollideData? jData) = getTriggerTerrain(
						actor, wallObj
					);
					if (iData != null) {
						Global.speedMul = currentGrid[i].speedMul * Global.gameSpeed;
						currentGrid[i].registerCollision(iData);
						Global.speedMul = Global.gameSpeed;
					}
					if (jData != null) {
						Global.speedMul = wallObj.speedMul;
						wallObj.registerCollision(jData);
						Global.speedMul = Global.gameSpeed;
					}
				}
			}
			Global.speedMul = Global.gameSpeed;
		}

		// Pending damage RPCs.
		// Excute before the other collsion RPCs as this is delayed already.
		for (int i = backloggedDamages.Count - 1; i >= 0; i--) {
			BackloggedDamage bd = backloggedDamages[i];
			// Search for actor;
			Actor? damagerActor = getActorByNetId(bd.netId, true);
			// Run if we find an actor.
			// Or run anyway if more than 20 frames.
			if (damagerActor != null || bd.time >= 20) {
				bd.damageAction(damagerActor, bd.meleeId);
				backloggedDamages.RemoveAt(i);
			}
			bd.time++;
		}

		// Collision RPCs.
		foreach (PendingRPC pendingRpc in pendingCollisionRpcs) {
			pendingRpc.invoke();
		}
		pendingCollisionRpcs.Clear();

		foreach (GameObject go in gos) {
			if (go.iDestroyed) {
				continue;
			}
			if (!isTimeSlowed(go, out float slowAmount)) {
				slowAmount = 1;
			}
			Global.speedMul = slowAmount * Global.gameSpeed;
			go.speedMul = slowAmount * Global.gameSpeed;
			go.postUpdate();
			if (go.hasStateMachine) { go.statePostUpdate(); }
			Global.speedMul = Global.gameSpeed;
			go.speedMul = Global.gameSpeed;
			go.netUpdate();
			go.speedMul = slowAmount * Global.gameSpeed;
		}

		// Camera update. 
		// Mostly after everithing but before render.
		camera.update();

		foreach (var effect in effects.ToList()) {
			effect.update();
		}

		foreach (var player in players.ToList()) {
			player.update();
		}

		foreach (ItemSpawner itemSpawner in itemSpawners) {
			itemSpawner.update();
		}
		foreach (ActorSpawner spawner in actorSpawners) {
			spawner.update();
		}
		foreach (ActorSpawner spawner in vehicleSpawners) {
			spawner.update();
		}
		foreach (ActorSpawner spawner in enemySpawners) {
			spawner.update();
		}
		foreach (PickupSpawner spawner in pickupSpawners) {
			spawner.update();
		}

		// This would mostly be reliable to sync based on time.
		frameCount++;

		// DO NOT use this thing for anything except "isSendMessageFrame()".
		// This is unreliable as hell and it will desync.
		if (!Global.isSkippingFrames) {
			nonSkippedframeCount++;
		}

		twoFrameCycle++;
		if (twoFrameCycle > 2) { twoFrameCycle = -2; }

		gameMode.update();
		//this.getTotalCountInGrid();
		updateMusicSources();

		// Send RPCs.
		if (Global.serverClient != null && isSendMessageFrame()) {
			Global.serverClient.flush();
		}

		foreach (var player in players.ToList()) {
			if (player.isAI && AI.trainingBehavior != AITrainingBehavior.Idle) {
				player.clearAiInput();
			}
			player.input.clearMashCount();
		}
	}

	public void netUpdate() {
		if (Global.serverClient == null) {
			return;
		}
		if (isSendMessageFrame()) {
			Global.serverClient.flush();
		}
		Global.serverClient.getMessages(out var messages, true);

		foreach (var message in messages) {
			if (message.StartsWith("hostdisconnect:")) {
				string reason = message.Split(':')[1];
				if (reason == "RecreateMS" && 
					Global.serverClient.serverId != null
				) {
					server.uniqueID = Global.serverClient.serverId.Value;
					Global.leaveMatchSignal = new LeaveMatchSignal(
						LeaveMatchScenario.RejoinMS, server, "", true
					);
				} else if (reason == "Recreate") {
					Global.leaveMatchSignal = new LeaveMatchSignal(
						LeaveMatchScenario.Rejoin, server
					);
				} else {
					Global.leaveMatchSignal = new LeaveMatchSignal(
						LeaveMatchScenario.ServerShutdown, null
					);
				}
			} else if (message.StartsWith("clientdisconnect:")) {
				var playerLeft = JsonConvert.DeserializeObject<ServerPlayer>(
					message.RemovePrefix("clientdisconnect:")
				);
				if (playerLeft != null) {
					var player = getPlayerById(playerLeft.id);
					if (player != null) {
						removePlayer(player, 0);
					}
				}
			}
		}

		for (int i = bufferedDestroyActors.Count - 1; i >= 0; i--) {
			var bufferedDestroyedActor = bufferedDestroyActors[i];
			bufferedDestroyedActor.time += Global.spf;
			var actor = getActorByNetId(bufferedDestroyedActor.netId);
			if (actor != null) {
				actor.destroySelf(
					bufferedDestroyedActor.destroySprite,
					bufferedDestroyedActor.destroySound, disableRpc: true
				);
				bufferedDestroyActors.RemoveAt(i);
			} else if (bufferedDestroyedActor.time > 5) {
				bufferedDestroyActors.RemoveAt(i);
			}
		}

		for (int i = backloggedSpawns.Count - 1; i >= 0; i--) {
			backloggedSpawns[i].time += Global.spf;
			if (backloggedSpawns[i].time >= 5 || backloggedSpawns[i].trySpawnPlayer()) {
				backloggedSpawns.RemoveAt(i);
			}
		}

		//var keysToRemove = new List<int>();
		/*foreach (var kvp in failedSpawns) {
			var player = getPlayerById(kvp.Key);
			if (player == null || player.character != null) {
				keysToRemove.Add(kvp.Key);
			} else if (kvp.Value.time >= 4f) {
				keysToRemove.Add(kvp.Key);
				if (player.character == null && player.loadoutSet) {
					player?.spawnCharAtPoint(
						player.newCharNum, player.getCharSpawnData(player.newCharNum),
						kvp.Value.spawnPos, kvp.Value.xDir, kvp.Value.netId, false
					);
				}
			}
		}
		foreach (var key in keysToRemove) {
			failedSpawns.Remove(key);
		}*/

		foreach (var key in recentlyDestroyedNetActors.Keys.ToList()) {
			recentlyDestroyedNetActors[key] += Global.spf;
			if (recentlyDestroyedNetActors[key] > 5) {
				recentlyDestroyedNetActors.Remove(key);
			}
		}
	}

	private void updateMusicSources() {
		Point listenerPos = new Point(camera.centerX, camera.centerY);
		if ((is1v1() || isTraining()) && mainPlayer.character != null) {
			listenerPos = mainPlayer.character.getCenterPos();
		}
		bool found = false;
		float foundVolume = 0;
		for (int i = musicSources.Count - 1; i >= 0; i--) {
			MusicWrapper musicWrapper = musicSources[i];
			musicWrapper.update();
			musicWrapper.updateMusicSource();
			if (found) {
				musicWrapper.volume = 0;
				continue;
			}
			musicWrapper.updateMusicSourceVolume(listenerPos);
			if (musicWrapper.volume > 0 && musicWrapper.isPlaying()) {
				found = true;
				foundVolume = musicWrapper.volume;
			}
		}
		if (found) {
			Global.music.volume = 100 - foundVolume;
		} else {
			Global.music.volume = 100;
			Global.music.updateVolume();
		}
	}

	public bool isTimeSlowed(GameObject go, out float slowAmount) {
		slowAmount = 0.75f;
		var actor = go as Actor;
		if (actor == null) return false;

		if (actor.timeStopTime > 15) {
			slowAmount = 0.125f;
			return true;
		}

		bool isSlown = false;

		if (actor is Projectile || actor is Character || actor is Anim || actor is RideArmor || actor is Maverick) {
			foreach (var cch in chargedCrystalHunters) {
				var chr = go as Character;
				if (chr != null && chr.player.alliance == cch.ownerPlayer.alliance) continue;
				if (chr != null && chr.isTimeImmune()) continue;

				var proj = go as Projectile;
				if (proj != null && proj.damager.owner.alliance == cch.ownerPlayer.alliance) {
					continue;
				}
				var mech = go as RideArmor;
				if (mech != null && mech.player != null && mech.player.alliance == cch.ownerPlayer.alliance) {
					continue;
				}
				var mvrk = actor as Maverick;
				if (mvrk != null && mvrk.player != null && mvrk.player.alliance == cch.ownerPlayer.alliance) {
					continue;
				}
				if (cch.pos.distanceTo(actor.getCenterPos()) < CrystalHunterCharged.radius) {
					if (cch.isSnails) {
						slowAmount = 0.5f;
					}
					if (actor is OverdriveOstrich oo && oo.ownedByLocalPlayer &&
						oo.state is not OverdriveOCrystalizedState && oo.crystalizeCooldown == 0
					) {
						oo.changeState(new OverdriveOCrystalizedState());
					}
					isSlown = true;
					break;
				}
			}
		}

		if (actor is Character chr2) {
			if (chr2.virusTime > 0) {
				if (!isSlown) {
					slowAmount = 1;
				}
				slowAmount *= 1 - (0.25f * (chr2.virusTime / 8));
				isSlown = true;
			}
		}

		return isSlown;
	}

	public void render() {
		if (mainPlayer == null) return;

		if (joinedLate && !mainPlayer.warpedInOnce && mainPlayer.character == null && blackJoinTime < 3) {
			blackJoinTime += Global.spf;
			return;
		}

		if (!camSetFirstTime) {
			camNotSetFrames++;
			if (camNotSetFrames > 10) {
				camSetFirstTime = true;
				Global.view.Center = new Vector2f(camera.centerX, camera.centerY);
				Global.window.SetView(Global.view);
			}

			return;
		}

		RenderTexture srt = Global.screenRenderTexture;
		srt.Clear(Global.level?.levelData?.bgColor ?? new Color(0, 0, 0, 0));
		srt.Display();

		if (levelData.name == "powerplant2") {
			drawPowerplant2();
		}
		if (levelData.name == "weathercontrol") {
			drawWeatherControlCenter();
		}


		if (gameMode.virusStarted > 0) {
			drawSigmaVirus();
		}

		foreach (var go in gameObjects) {
			if (go.iDestroyed) {
				if (go is Character chara) {
					DrawWrappers.DrawRect(
						chara.pos.x - 1, chara.pos.y - 2,
						chara.pos.x + 1, chara.pos.y,
						true, new Color(255, 0, 0, 64), 1,
						ZIndex.HUD, true, new Color(255, 0, 0, 125)
					);
				}
				continue;
			}
			go.render(0, 0);
		}
		foreach (var ms in mapSprites) {
			ms.render(0, 0);
		}
		foreach (var effect in effects) {
			effect.render(0, 0);
		}
		Dictionary<long, DrawLayer> drawObjCopy = new(DrawWrappers.walDrawObjects);
		DrawWrappers.walDrawObjects.Clear();

		if (Program.isMultiThread) {
			Program.renderAction = () => {
				renderResult(srt, drawObjCopy);
			};
		} else {
			renderResult(srt, drawObjCopy);
		}
	}

	public void renderResult(RenderTexture srt, Dictionary<long, DrawLayer> walDrawObjects) {
		for (int i = 0; i < parallaxes.Count; i++) {
			Parallax parallax = parallaxes[i];
			var parallaxTextures = levelData.getParallaxTextures(parallaxes[i].path);
			if (parallaxTextures == null) continue;

			Point parallaxOffset = parallaxOffsets[i];

			float px = parallax.startX + (parallax.speedX * camera.fpX);
			float py = parallax.startY + (parallax.speedY * camera.fpY);

			DrawWrappers.DrawMapTiles(
				parallaxTextures, parallaxOffset.x + px, parallaxOffset.y + py, srt, parallaxShader
			);
			Point size = Helpers.getTextureArraySize(parallaxTextures);

			int signX = MathF.Sign(parallax.scrollSpeedX);
			int signY = MathF.Sign(parallax.scrollSpeedY);

			if (parallax.scrollSpeedX != 0) {
				DrawWrappers.DrawMapTiles(
					parallaxTextures, parallaxOffset.x + px - (size.x * signX),
					parallaxOffset.y + py, srt, parallaxShader
				);
			}

			if (parallax.scrollSpeedY != 0) {
				DrawWrappers.DrawMapTiles(
					parallaxTextures, parallaxOffset.x + px,
					parallaxOffset.y + py - (size.y * signY), srt, parallaxShader
				);
				DrawWrappers.DrawMapTiles(
					parallaxTextures, parallaxOffset.x + px - (size.x * signX),
					parallaxOffset.y + py - (size.y * signY), srt, parallaxShader
				);
			}

			foreach (ParallaxSprite parallaxSprite in parallaxSprites[i]) {
				float ppx = (parallax.speedX * camera.fpX);
				float ppy = (parallax.speedY * camera.fpY);
				parallaxSprite.render(ppx, ppy);
			}
		}
		List<long> keys = walDrawObjects.Keys.ToList();
		keys.Sort();

		drawKeyRange(keys, long.MinValue, ZIndex.Backwall, srt, walDrawObjects);

		// If a backwall wasn't set, the background becomes the backwall.
		if (backwallSprites != null) {
			DrawWrappers.DrawMapTiles(backwallSprites, 0, 0, srt, altBackwallShader);
		} else {
			DrawWrappers.DrawMapTiles(backgroundSprites, 0, 0, srt, backgroundShader);
		}

		drawKeyRange(keys, ZIndex.Backwall, ZIndex.Background, srt, walDrawObjects);

		// If a backwall wasn't set, the background becomes the backwall.
		if (backwallSprites != null) {
			DrawWrappers.DrawMapTiles(backgroundSprites, 0, 0, srt, backgroundShader);
		}

		drawKeyRange(keys, ZIndex.Background, ZIndex.Foreground, srt, walDrawObjects);

		DrawWrappers.DrawMapTiles(foregroundSprites, 0, 0, srt, altForegroundShader);

		drawKeyRange(keys, ZIndex.Foreground, long.MaxValue, srt, walDrawObjects);

		// Draw the screen render texture with any post processing applied
		if (srt != null) {
			var screenSprite = new SFML.Graphics.Sprite(srt.Texture);
			screenSprite.Position = new Vector2f(camera.fpX, camera.fpY);

			var ppShaders = new List<ShaderWrapper>();
			foreach (var cch in chargedCrystalHunters) {
				if (cch.timeSlowShader != null) {
					ppShaders.Add(cch.timeSlowShader);
				}
			}
			foreach (var dhp in darkHoldProjs) {
				if (dhp.screenShader != null) {
					ppShaders.Add(dhp.screenShader);
				}
			}

			Global.window.SetView(Global.view);

			if (ppShaders.Count == 1) {
				Global.window.Draw(screenSprite, new RenderStates(ppShaders[0].getShader()));
			} else if (ppShaders.Count > 1) {
				RenderTexture prevRT = Global.srtBuffer2;
				RenderTexture currentRT = Global.srtBuffer1;
				RenderStates renderStates;

				for (int i = 0; i < ppShaders.Count; i++) {
					prevRT = i % 2 == 1 ? Global.srtBuffer1 : Global.srtBuffer2;
					currentRT = i % 2 == 0 ? Global.srtBuffer1 : Global.srtBuffer2;

					var bufferSprite = i == 0 ? new SFML.Graphics.Sprite(srt.Texture) : new SFML.Graphics.Sprite(prevRT.Texture);

					currentRT.Clear(new Color(0, 0, 0, 0));
					currentRT.Display();
					renderStates = new RenderStates(ppShaders[i].getShader());
					currentRT.Draw(bufferSprite, renderStates);
				}

				var sprite2 = new SFML.Graphics.Sprite(currentRT.Texture);
				sprite2.Position = new Vector2f(camera.fpX, camera.fpY);

				Global.window.Draw(sprite2);
			} else {
				Global.window.Draw(screenSprite);
			}

			screenSprite.Dispose();
		}

		foreach (var deferredAction in DrawWrappers.deferredTextDraws) {
			deferredAction.Invoke();
		}
		DrawWrappers.deferredTextDraws.Clear();

		// At this point all drawing should be HUD/menu elements only
		hud.render();

		if (mainPlayer.readyTime > 0) {
			if (mainPlayer.readyTime < 0.4) {
				int frameIndex = (int)Math.Round((mainPlayer.readyTime / 0.4) * 13);
				Global.sprites["ready"].drawToHUD(frameIndex, (Global.screenW / 2) - 21, Global.screenH / 2);
			} else if (mainPlayer.readyTime < 1.75) {
				if ((int)Math.Round(mainPlayer.readyTime * 7.5) % 2 == 0) {
					Global.sprites["ready"].drawToHUD(9, (Global.screenW / 2) - 21, Global.screenH / 2);
				}
			}
		}
		drawDebug();

		Menu.render();

		if (Options.main.showFPS && started) {
			int vfps = MathInt.Round(Global.currentFPS);
			int fps = MathInt.Round(Global.logicFPS);
			float yPos = 200;
			Fonts.drawText(
				FontType.BlueMenu, "VFPS:" + vfps.ToString(), Global.screenW - 5, yPos - 10,
				Alignment.Right
			);
			Fonts.drawText(
				FontType.BlueMenu, "FPS:" + fps.ToString(), Global.screenW - 5, yPos,
				Alignment.Right
			);
		}
		backloggedDamageTimer--;
		if (backloggedDamages.Where(bd => (bd.time >= 2)).Count() > 0) {
			backloggedDamageTimer = 120;
		}
		if (backloggedDamageTimer > 0) {
			Fonts.drawText(
				FontType.BlueMenu,
				"BDMG:" + backloggedDamages.Count.ToString(),
				Global.screenW - 5, 200 - 30,
				Alignment.Right
			);
		}
		

		DevConsole.drawConsole();
		Program.renderHudTexture();
	}

	public void drawKeyRange(
	List<long> keys, long minVal, long maxVal, RenderTexture srt,
	Dictionary<long, DrawLayer> walDrawObjects
	) {
		foreach (long key in keys) {
			if (key >= minVal && key < maxVal) {
				var drawLayer = walDrawObjects[key];
				if (srt != null) {
					srt.Draw(drawLayer);
				} else {
					Global.window.Draw(drawLayer);
				}
			}
		}

	}

	private void drawSigmaVirus() {
		var rect = gameMode.safeZoneRect;

		if (virusColorState == 0) {
			virusColorTime += Global.spf;
			if (virusColorTime >= 1) {
				virusColorState = 1;
			}
		} else if (virusColorState == 1) {
			virusColorTime -= Global.spf;
			if (virusColorTime <= 0) {
				virusColorState = 0;
			}
		}

		//virusColorTime = (MathF.Sin(Global.time * 2) * 0.5f) + 0.5f;

		Color color = new Color(
			(byte)Helpers.lerp(virusColor1.R, virusColor2.R, virusColorTime),
			(byte)Helpers.lerp(virusColor1.G, virusColor2.G, virusColorTime),
			(byte)Helpers.lerp(virusColor1.B, virusColor2.B, virusColorTime),
			128
		);

		DrawWrappers.DrawRect(0, 0, rect.x1, height, true, color, 1, ZIndex.HUD, isWorldPos: true);
		DrawWrappers.DrawRect(rect.x2, 0, width, height, true, color, 1, ZIndex.HUD, isWorldPos: true);
		DrawWrappers.DrawRect(rect.x1, 0, rect.x2, rect.y1, true, color, 1, ZIndex.HUD, isWorldPos: true);
		DrawWrappers.DrawRect(rect.x1, rect.y2, rect.x2, height, true, color, 1, ZIndex.HUD, isWorldPos: true);
	}

	public void drawDebug() {
		/*if (Program.debugLogs.Count > 0) {
			float maxNum = MathInt.Ceiling(18 / Global.getDebugFontScale());
			int currentOff = MathInt.Floor((Global.screenH - 10) / Global.getDebugFontScale());
			int j = 0;
			for (int i = Program.debugLogs.Count - 1; i >= 0 && j <= maxNum; i--) {
				currentOff -= Fonts.drawDebug(Program.debugLogs[i], currentOff);
				j++;
			}

			if (Program.debugLogs.Count > 50) {
				Program.debugLogs.RemoveRange(0, Program.debugLogs.Count - 50);
			}
		}*/
		if (Global.showGridHitboxes) {
			int gridItemCount = 0;
			int offset = 0;
			int startGridX = MathInt.Floor(camera.fpX / cellWidth);
			int endGridX = MathInt.Ceiling((camera.fpX + Global.screenW) / cellWidth);
			int startGridY = MathInt.Floor(camera.fpY / cellWidth);
			int endGridY = MathInt.Ceiling((camera.fpY + Global.screenH) / cellWidth);

			bool drawPos = (cellWidth >= 32);
			int firstRowSize = 10;
			string separator = "-";
			if (cellWidth < 48) {
				separator = "\n";
				firstRowSize = 20;
			}

			startGridX = MathInt.Clamp(startGridX, 0, grid.GetLength(0));
			endGridX = MathInt.Clamp(endGridX, 0, grid.GetLength(0));
			startGridY = MathInt.Clamp(startGridY, 0, grid.GetLength(1));
			endGridY = MathInt.Clamp(endGridY, 0, grid.GetLength(1));

			for (int y = startGridY; y < endGridY; y++) {
				for (int x = startGridX; x < endGridX; x++) {
					if (grid[x, y].Count > 0) {
						gridItemCount += grid[x, y].Count;
						DrawWrappers.DrawRect(
							x * cellWidth,
							y * cellWidth,
							cellWidth + (x * cellWidth) - 1,
							cellWidth + (y * cellWidth) - 1,
							true, new Color(200, 255, 200, 64), 1,
							ZIndex.HUD - 15, true, new Color(128, 255, 128, 128)
						);
						if (cellWidth >= 32) {
							Fonts.drawText(
								FontType.Purple,
								x.ToString() + separator + y.ToString(),
								(x * cellWidth) + 1,
								(y * cellWidth) + 1,
								isWorldPos: true,
								depth: ZIndex.HUD - 10,
								alpha: 192
							);
							offset += firstRowSize;
						}
						Fonts.drawText(
							FontType.DarkPurple,
							grid[x, y].Count.ToString(),
							(x * cellWidth),
							offset + (y * cellWidth) + 1,
							isWorldPos: true,
							depth: ZIndex.HUD - 10,
							alpha: 192
						);
						offset = 0;
					}
				}
			}
			Global.debugString2 = "Grid item count: " + gridItemCount.ToString();
		} else if (Global.showTerrainGridHitboxes) {
			int gridItemCount = 0;
			int offset = 0;
			int startGridX = MathInt.Floor(camera.fpX / cellWidth);
			int endGridX = MathInt.Ceiling((camera.fpX + Global.screenW) / cellWidth);
			int startGridY = MathInt.Floor(camera.fpY / cellWidth);
			int endGridY = MathInt.Ceiling((camera.fpY + Global.screenH) / cellWidth);

			bool drawPos = (cellWidth >= 32);
			int firstRowSize = 10;
			string separator = "-";
			if (cellWidth < 48) {
				separator = "\n";
				firstRowSize = 20;
			}

			startGridX = MathInt.Clamp(startGridX, 0, grid.GetLength(0));
			endGridX = MathInt.Clamp(endGridX, 0, grid.GetLength(0));
			startGridY = MathInt.Clamp(startGridY, 0, grid.GetLength(1));
			endGridY = MathInt.Clamp(endGridY, 0, grid.GetLength(1));

			for (int y = startGridY; y < endGridY; y++) {
				for (int x = startGridX; x < endGridX; x++) {
					if (terrainGrid[x, y].Count > 0) {
						gridItemCount += terrainGrid[x, y].Count;
						DrawWrappers.DrawRect(
							x * cellWidth,
							y * cellWidth,
							cellWidth + (x * cellWidth) - 1,
							cellWidth + (y * cellWidth) - 1,
							true, new Color(200, 255, 200, 64), 1,
							ZIndex.HUD - 15, true, new Color(128, 255, 128, 128)
						);
						if (cellWidth >= 32) {
							Fonts.drawText(
								FontType.Purple,
								x.ToString() + separator + y.ToString(),
								(x * cellWidth) + 1,
								(y * cellWidth) + 1,
								isWorldPos: true,
								depth: ZIndex.HUD - 10,
								alpha: 192
							);
							offset += firstRowSize;
						}
						Fonts.drawText(
							FontType.DarkPurple,
							terrainGrid[x, y].Count.ToString(),
							(x * cellWidth),
							offset + (y * cellWidth) + 1,
							isWorldPos: true,
							depth: ZIndex.HUD - 10,
							alpha: 192
						);
						offset = 0;
					}
				}
			}
			Global.debugString2 = "Grid item count: " + gridItemCount.ToString();
		}
	
		if (Global.showAIDebug) {
			foreach (NavMeshNode navMeshNode in navMeshNodes) {
				DrawWrappers.DrawRect(
					navMeshNode.pos.x - 7, navMeshNode.pos.y - 15, 
					navMeshNode.pos.x + 7, navMeshNode.pos.y + 15,
					true, new Color(0, 255, 0, 64), 1, ZIndex.HUD + 100,
					true, new Color(0, 255, 0, 128)
				);
				Fonts.drawText(
					FontType.WhiteMini, navMeshNode.name, navMeshNode.pos.x, navMeshNode.pos.y - 20,
					Alignment.Center, true, depth: ZIndex.HUD, alpha: 128, color: Color.Green
				);
				//Helpers.drawTextStd(navMeshNode.name, textPosX, textPosY, Alignment.Center, fontSize: 24);
			}
		}

		if (Global.showHitboxes && Global.debug) {
			var visitedNodes = new HashSet<WallPathNode>();
			foreach (var wallPathNode in levelData.wallPathNodes) {
				if (visitedNodes.Contains(wallPathNode)) continue;
				visitedNodes.Add(wallPathNode);
				DrawWrappers.DrawLine(wallPathNode.point.x, wallPathNode.point.y, wallPathNode.next.point.x, wallPathNode.next.point.y, Color.Red, 1, ZIndex.HUD + 500);
			}
		}
	}

	private void drawPowerplant2() {
		byte alpha = 0;
		byte alpha2 = 0;
		if (powerplant2State == 0) {
			powerplant2DarkTime += Global.spf * 0.5f;
			if (powerplant2DarkTime >= 1) {
				powerplant2State = 1;
				powerplant2DarkTime = 0;
			}
		} else if (powerplant2State == 1) {
			alpha = (byte)(powerplant2DarkTime * 200);
			alpha2 = (byte)(powerplant2DarkTime * 150);
			powerplant2DarkTime += Global.spf * 2;
			if (powerplant2DarkTime >= 1) {
				powerplant2State = 2;
				powerplant2DarkTime = -3;
			}
		} else if (powerplant2State == 2) {
			alpha = 200;
			alpha2 = 150;
			powerplant2DarkTime += Global.spf * 0.5f;
			if (powerplant2DarkTime >= 1) {
				powerplant2State = 3;
				powerplant2DarkTime = 0;
			}
		} else if (powerplant2State == 3) {
			alpha = (byte)((1 - powerplant2DarkTime) * 200);
			alpha = (byte)((1 - powerplant2DarkTime) * 150);
			powerplant2DarkTime += Global.spf * 2;
			if (powerplant2DarkTime >= 1) {
				powerplant2State = 0;
				powerplant2DarkTime = 0;
			}
		}
		DrawWrappers.DrawRect(0, 0, width, height, true,
		new Color(0, 0, 0, alpha2), 1, ZIndex.AboveFont, isWorldPos: true);

		DrawWrappers.DrawRect(0, 0, width, height, true, new Color(0, 0, 0, alpha), 1,
		mainPlayer?.character?.zIndex ?? ZIndex.HUD, isWorldPos: true);
	}
	public void drawWeatherControlCenter() {
		powerplant2DarkTime += Global.speedMul;
		if (powerplant2State > 5) {
			powerplant2State = 0;
		}
		if (powerplant2DarkTime > 1180) {
			powerplant2State++;
			powerplant2DarkTime = 0;
		}
		if (powerplant2State == 0) {
			setWeatherControlCenter(0);
			weatherSprites = 0;
		}
		if (powerplant2State == 2) {
			setWeatherControlCenter(1);
			weatherSprites = 1;
		}
		if (powerplant2State == 4) {
			setWeatherControlCenter(2);
			weatherSprites = 2;
		}

		if (Global.level.mainPlayer != null && Global.level.mainPlayer.character != null) {
			Fonts.drawText(
				FontType.Red, powerplant2State.ToString(),
				Global.level.mainPlayer.character.pos.y, Global.level.mainPlayer.character.pos.y,
				Alignment.Center, true, depth: ZIndex.AboveFont
			);
			Fonts.drawText(
				FontType.Red, powerplant2DarkTime.ToString(),
				Global.level.mainPlayer.character.pos.y + 50, Global.level.mainPlayer.character.pos.y,
				Alignment.Center, true, depth: ZIndex.AboveFont
			);
		}
	}
	public void setWeatherControlCenter(int Mode) {
		parallaxShader?.SetUniform("controlMode", Mode);
		backgroundShader?.SetUniform("controlMode", Mode);
		backwallShader?.SetUniform("controlMode", Mode);
		foregroundShader?.SetUniform("controlMode", Mode);
		powerplant2State++;
		powerplant2DarkTime = 0;
	}

	public bool ignoreNoScrolls() {
		return mainPlayer.weapon is WolfSigmaHandWeapon || (mainPlayer.character as Axl)?.isAnyZoom() == true;
	}

	public HashSet<byte> getCrackedWallBytes() {
		var retBytes = new HashSet<byte>();
		foreach (var go in gameObjects) {
			if (go is CrackedWall cw) {
				retBytes.Add(cw.id);
			}
		}
		return retBytes;
	}

	public void syncCrackedWalls(HashSet<byte> crackedWallBytes) {
		foreach (var go in gameObjects.ToList()) {
			if (go is CrackedWall cw && !crackedWallBytes.Contains(cw.id)) {
				cw.destroySilently = true;
				cw.destroySelf();
			}
		}
	}

	public NavMeshNode? getClosestNodeInSight(Point pos) {
		NavMeshNode minNode = null;
		float minDist = float.MaxValue;
		foreach (var node in navMeshNodes) {
			if (noWallsInBetween(pos, node.pos)) {
				var dist = pos.distanceTo(node.pos);
				if (dist < minDist) {
					minDist = dist;
					minNode = node;
				}
			}
		}
		if (minNode != null) return minNode;
		minDist = float.MaxValue;
		foreach (var node in navMeshNodes) {
			var dist = pos.distanceTo(node.pos);
			if (dist < minDist) {
				minDist = dist;
				minNode = node;
			}
		}

		return minNode;
	}

	public NavMeshNode getRandomNode() {
		return navMeshNodes.GetRandomItem();
	}

	public SpawnPoint getClosestSpawnPoint(Point pos) {
		return spawnPoints.OrderBy(
			s => s.pos.distanceTo(pos)
		).FirstOrDefault() ?? throw new Exception("No spawn points found");
	}

	public SpawnPoint getSpawnPoint(Player player, bool isFirstTime) {
		if (Global.overrideSpawnPoint != null) {
			var sp = spawnPoints.FirstOrDefault(s => s.name == Global.overrideSpawnPoint);
			if (sp != null) return sp;
		}

		if (isRace()) {
			if (player.lastDeathPos != null) {
				var pos = player.lastDeathPos.Value;
				var orderedSpawnPoints = spawnPoints.OrderBy(s => s.pos.distanceTo(pos)).ToList();
				var retval = orderedSpawnPoints.FirstOrDefault(s => s.pos.x <= pos.x);
				if (retval == null) {
					retval = orderedSpawnPoints.FirstOrDefault() ??
						throw new Exception("No spawn points found");
				}
				return retval;
			} else {
				return raceStartSpawnPoints[player.getSpawnIndex(raceStartSpawnPoints.Count)];
			}
		}

		if (gameMode.virusStarted > 0) {
			return spawnPoints[gameMode.safeZoneSpawnIndex];
		}

		if (is1v1()) {
			return spawnPoints[player.getSpawnIndex(spawnPoints.Count)];
		}

		if (Global.quickStart && Global.quickStartSpawn != null) {
			return spawnPoints[Global.quickStartSpawn.Value];
		}
		SpawnPoint[] availableSpawns;
		if (!gameMode.useTeamSpawns || player.newAlliance < 0 || player.newAlliance > 1) {
			availableSpawns = spawnPoints.Where(
				(spawnPoint) => {
					return (
						spawnPoint.alliance == -1
					);
				}
			).ToArray();
		} else {
			availableSpawns = spawnPoints.Where(
				(spawnPoint) => {
					return (
						spawnPoint.alliance == player.newAlliance
					);
				}
			).ToArray();
		}

		if (isFirstTime) {
			return availableSpawns[player.getSpawnIndex(availableSpawns.Length)];
		}

		SpawnPoint[] unoccupied = availableSpawns.Where((spawnPoint) => {
			return !spawnPoint.occupied();
		}).ToArray();
		if (unoccupied.Length > 0) {
			unoccupied.GetRandomItem();
		}

		return availableSpawns.GetRandomItem();
	}

	public SpawnPoint getFirstSpawnPoint(Player player) {
		if (Global.overrideSpawnPoint != null) {
			var sp = spawnPoints.FirstOrDefault(s => s.name == Global.overrideSpawnPoint);
			if (sp != null) return sp;
		}
		if (isRace()) {
			return raceStartSpawnPoints[player.getSpawnIndex(raceStartSpawnPoints.Count)];
		}
		if (is1v1()) {
			return spawnPoints[player.getSpawnIndex(spawnPoints.Count)];
		}
		if (Global.quickStart && Global.quickStartSpawn != null) {
			return spawnPoints[Global.quickStartSpawn.Value];
		}
		SpawnPoint[] availableSpawns;
		if (!gameMode.useTeamSpawns || player.newAlliance < 0 || player.newAlliance > 1) {
			availableSpawns = spawnPoints.Where(
				(spawnPoint) => {
					return (
						spawnPoint.alliance == -1
					);
				}
			).ToArray();
		} else {
			availableSpawns = spawnPoints.Where(
				(spawnPoint) => {
					return (
						spawnPoint.alliance == player.newAlliance
					);
				}
			).ToArray();
		}
		return availableSpawns[player.getSpawnIndex(availableSpawns.Length)];
	}

	public bool isRace() {
		return gameMode is Race;
	}

	public ControlPoint? getCurrentControlPoint() {
		foreach (var controlPoint in controlPoints) {
			if (!controlPoint.locked && !controlPoint.captured) return controlPoint;
		}
		return null;
	}

	public bool is1v1() {
		return levelData.is1v1();
	}

	public bool isHyper1v1() {
		return is1v1() && server?.customMatchSettings?.hyperModeMatch == true;
	}

	public bool isHyperMatch() {
		return server?.customMatchSettings?.hyperModeMatch == true;
	}

	public bool isTraining() {
		return levelData.isTraining();
	}

	public bool isElimination() {
		return gameMode is Elimination || gameMode is TeamElimination;
	}

	public bool isNon1v1Elimination() {
		return isElimination() && !is1v1();
	}

	public Point getSoundListenerOrigin() {
		Point originPoint = new Point(camera.centerX, camera.centerY);

		Character? mainChar = mainPlayer?.character;
		Maverick? mainMaverick = mainPlayer?.currentMaverick;
		if (mainChar != null && mainChar.isSoundCentered()) {
			originPoint = mainChar.pos;
		} else if (mainMaverick != null) {
			originPoint = mainMaverick.pos;
		} else if (
			mainChar == null && mainPlayer != null &&
			mainPlayer.lastDeathPos != null &&
			!mainPlayer.isSpectator &&
			!mainPlayer.altSpectator
		) {
			originPoint = mainPlayer.lastDeathPos.Value;
		}

		return originPoint;
	}

	public void destroy() {
		for (int i = loopingSounds.Count - 1; i >= 0; i--) {
			loopingSounds[i].destroy();
		}

		for (int i = musicSources.Count - 1; i >= 0; i--) {
			musicSources[i].destroy();
		}

		levelData.unloadLevelImages();
		Global.level = null;
		Global.serverClient = null;

		Global.viewSize = 1;
		Global.view.Size = new Vector2f(Global.viewScreenW, Global.viewScreenH);

		Global.radarRenderTexture.Dispose();
		Global.radarRenderTexture = null;

		Global.showHitboxes = false;

		foreach (var musicWrapper in musicSources) {
			musicWrapper.destroy();
		}

		//GC.Collect();
		//GC.WaitForPendingFinalizers();
	}

	public string getFlagDataDump() {
		string dump = "NET ID DUMP\n\n";
		foreach (var go in gameObjects) {
			var actor = go as Actor;
			if (actor == null) continue;
			if (actor.netId == null) continue;
			dump += actor.name + ":" + actor.sprite?.name + ":" + actor.netId + "\n";
		}
		dump += "\nFLAG DATA DUMP\n\n";
		dump += "Red Flag:\n";
		if (redFlag != null) {
			dump += "NetId: " + redFlag.netId + "\n";
			dump += "Owned By Local Player: " + redFlag.ownedByLocalPlayer + "\n";
			dump += "Position: " + redFlag.pos.ToString() + "\n";
			dump += "Carrier: " + redFlag.linkedChar?.player?.name + "\n";
			if (redFlag.destroyed) dump += "DESTROYED\n";
		}
		dump += "\nBlue Flag:\n";
		if (blueFlag != null) {
			dump += "NetId: " + blueFlag.netId + "\n"; ;
			dump += "Owned By Local Player: " + blueFlag.ownedByLocalPlayer + "\n"; ;
			dump += "Position: " + blueFlag.pos.ToString() + "\n"; ;
			dump += "Carrier: " + blueFlag.linkedChar?.player?.name + "\n";
			if (blueFlag.destroyed) dump += "DESTROYED\n";
		}

		return dump;
	}

	public void resetFlags() {
		if (!Global.isHost) return;

		if (redFlag == null || blueFlag == null) {
			Logger.logException(new Exception("Host tried to reset flag but they were null"), false);
			gameMode.chatMenu.addChatEntry(new ChatEntry("Could not reset flags. Error: flags null", "", null, true), sendRpc: true);
			return;
		}
		if (redFlag.destroyed || blueFlag.destroyed) {
			Logger.logException(new Exception("Host tried to reset flag but they were destroyed"), false);
			gameMode.chatMenu.addChatEntry(new ChatEntry("Flags were reset. Error: flags destroyed", "", null, true), sendRpc: true);
			return;
		}
		if (!gameObjects.Contains(redFlag) || !gameObjects.Contains(blueFlag)) {
			Logger.logException(new Exception("Host tried to reset flag but they were not in gameobject set"), false);
			gameMode.chatMenu.addChatEntry(new ChatEntry("Flags were reset. Error: flags missing", "", null, true), sendRpc: true);
			return;
		}

		if (!redFlag.ownedByLocalPlayer) {
			redFlag.takeOwnership();
			redFlag.pedestal?.takeOwnership();
		}
		if (!blueFlag.ownedByLocalPlayer) {
			blueFlag.takeOwnership();
			blueFlag.pedestal?.takeOwnership();
		}

		redFlag.returnFlag();
		blueFlag.returnFlag();

		redFlag.pickupCooldown = 1;
		blueFlag.pickupCooldown = 1;

		gameMode.chatMenu.addChatEntry(new ChatEntry("Flags were reset.", "", null, true), sendRpc: true);
	}

	public int getLeaderKills() {
		var players = Global.level?.server?.players;
		if (players == null || players.Count == 0) return 0;
		return players.Max(p => p.kills);
	}

	public void clearOldActors() {
		Dictionary<ushort, Actor> destroyedActorsByIdClone = new(destroyedActorsById);
		foreach ((ushort netId, Actor actor) in destroyedActorsByIdClone) {
			long framesDestroyed = Global.floorFrameCount - actor.destroyedOnFrame;
			if (framesDestroyed >= 240) {
				destroyedActorsById.Remove(netId);
			}
		}
	}
}

public class DelayedAction {
	public Action action;
	public float time;
	public DelayedAction(Action action, float time) {
		this.action = action;
		this.time = time;
	}
}
