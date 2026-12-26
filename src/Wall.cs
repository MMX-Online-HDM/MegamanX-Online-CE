using System;
using System.Collections.Generic;
using System.Linq;
using SFML.Graphics;

namespace MMXOnline;

public class Wall : Geometry {
	public bool isMoving;
	public Point deltaMove;
	public bool slippery;
	public bool isCracked;
	public bool topWall;
	public float moveX; // i.e. conveyer belts
	public float moveY;

	public Wall() : base("", new List<Point>()) {
	}

	public Wall(string name, List<Point> points) : base(name, points) {
		collider.isClimbable = true;
		collider.wallOnly = false;
	}
}

public class Gate : Wall {
	public Gate(string name, List<Point> points) : base(name, points) {

	}

	public override void render(float x, float y) {
		base.render(x, y);

		Rect wallRect = collider.shape.getRect();
		float x1 = wallRect.x1;
		float x2 = wallRect.x2;
		float y1 = wallRect.y1;
		float y2 = wallRect.y2;

		float xMod = (x2 - x1) % 5;
		if (xMod != 0) x2 += (5 - xMod);

		float yMod = (y2 - y1) % 5;
		if (yMod != 0) y2 += (5 - yMod);

		for (float i = x1; i <= x2; i += 5) {
			DrawWrappers.DrawLine(i, y1, i, y2, new Color(128, 128, 128), 1, ZIndex.Background);
		}

		for (float j = y1; j <= y2; j += 5) {
			if (j < 0 || j > Global.level.height) continue;
			DrawWrappers.DrawLine(x1, j, x2, j, new Color(128, 128, 128), 1, ZIndex.Background);
		}
	}
}

public class MovingPlatform : Wall {
	public Sprite sprite;
	public Sprite? idleSprite;
	public Point origin;
	public float moveSpeed;
	public float timeOffset;
	public List<Point> movePoints = new List<Point>();
	public List<float> moveWaitTimes = new List<float>();
	public float period;
	public string nodeName;
	public NavMeshNode node;
	public Point nodeOriginOffset;
	public string killZoneName;
	public KillZone killZone;
	public string crackedWallName;
	public CrackedWall linkedCrackedWall;
	public long zIndex;
	public bool flipXOnMoveLeft;
	public bool flipYOnMoveUp;
	public Point? onewayDir;
	int xDirToUse = 1;
	int yDirToUse = 1;

	public MovingPlatform(
		string spriteName, string idleSpriteName, Point origin,
		string moveData, float moveSpeed, float timeOffset,
		string nodeName, string killZoneName,
		string crackedWallName, long zIndex,
		bool flipXOnMoveLeft, bool flipYOnMoveUp,
		Point? oneWay = null
	) {
		name = "MovingPlatform";
		isMoving = true;

		sprite = new Sprite(spriteName);
		idleSprite = !string.IsNullOrEmpty(idleSpriteName) ? new Sprite(idleSpriteName) : null;

		Rect rect = sprite.hitboxes[0].shape.getRect();
		origin = origin.addxy(-rect.w() / 2f, -rect.h() / 2f);
		this.origin = origin;

		updateCollider(origin);

		this.moveSpeed = moveSpeed;
		this.timeOffset = timeOffset;
		this.nodeName = nodeName;
		this.killZoneName = killZoneName;
		this.crackedWallName = crackedWallName;
		this.zIndex = zIndex;
		this.flipXOnMoveLeft = flipXOnMoveLeft;
		this.flipYOnMoveUp = flipYOnMoveUp;
		this.onewayDir = oneWay;

		var lines = moveData.Split('\n');
		foreach (var line in lines) {
			var pieces = line.Split(',');
			if (pieces.Length == 3) {
				float x = float.Parse(pieces[0]);
				float y = float.Parse(pieces[1]);
				float t = float.Parse(pieces[2]);
				movePoints.Add(new Point(origin.x + x, origin.y + y));
				moveWaitTimes.Add(t);
			}
		}
		period = getPeriod();
	}

	bool once;
	Point? lastSyncPos;
	public void update(float globalSyncTime) {
		if (!once) {
			once = true;
			node = Global.level.navMeshNodes.FirstOrDefault(n => n.name == nodeName);
			if (node != null) {
				node.movingPlatform = this;
				nodeOriginOffset = node.pos.subtract(origin);
			}
			killZone = Global.level.gameObjects.FirstOrDefault(n => n.name == killZoneName) as KillZone;
		}

		if (idleSprite != null && deltaMove.isZero()) {
			idleSprite.update();
		} else {
			sprite.update();
		}

		Point syncPos;
		// First time we move, the last sync position should be before time offset is applied, so that time offset moving for kill zone works
		if (lastSyncPos == null) {
			syncPos = getSyncPos(globalSyncTime % period);
			lastSyncPos = syncPos;
		}

		globalSyncTime += timeOffset;
		syncPos = getSyncPos(globalSyncTime % period);
		Point deltaPos = syncPos.subtract(lastSyncPos.Value);

		changePos(syncPos);

		killZone?.move(deltaPos);
		linkedCrackedWall?.move(deltaPos);

		lastSyncPos = syncPos;

		if (node != null) {
			node.pos = syncPos.add(nodeOriginOffset);
		}
	}

	public void updateCollider(Point pos) {
		var points = new List<Point>();
		foreach (var point in sprite.hitboxes[0].shape.points) {
			points.Add(pos.add(point));
		}
		collider = new Collider(
			points, sprite.hitboxes[0].isTrigger, null,
			true, false, HitboxFlag.None, new Point(0, 0)
		);
	}

	public float getPeriod() {
		float period = 0;
		for (int i = 0; i < movePoints.Count; i++) {
			int nextI = i == movePoints.Count - 1 ? 0 : i + 1;
			var cur = movePoints[i];
			var dest = movePoints[nextI];
			float dist = cur.distanceTo(dest);
			float timeToReachDest = dist / moveSpeed;
			period += timeToReachDest + moveWaitTimes[i];
		}
		return period;
	}

	public Point getSyncPos(float syncTime) {
		for (int i = 0; i < movePoints.Count; i++) {
			syncTime -= moveWaitTimes[i];
			if (syncTime <= 0) {
				return movePoints[i];
			}

			int nextI = i == movePoints.Count - 1 ? 0 : i + 1;
			var cur = movePoints[i];
			var dest = movePoints[nextI];
			float dist = cur.distanceTo(dest);
			float timeToReachDest = dist / moveSpeed;
			float remainingSyncTime = syncTime;
			syncTime -= timeToReachDest;
			if (syncTime <= 0) {
				float progress = Helpers.clamp01(remainingSyncTime / timeToReachDest);
				return cur.add(cur.directionTo(dest).times(progress));
			}
		}

		return origin;
	}

	public void changePos(Point newOrigin) {
		var oldPos = collider.shape.points[0];
		Global.level.removeFromGrid(this);
		updateCollider(newOrigin);
		Global.level.addToGrid(this);
		var newPos = collider.shape.points[0];
		deltaMove = new Point(newPos.x - oldPos.x, newPos.y - oldPos.y);
	}

	public override void render(float x, float y) {
		base.render(x, y);
		Point pos = collider.shape.getRect().center();
		var currentFrame = sprite.getCurrentFrame();

		Sprite spriteToUse = sprite;
		if (idleSprite != null && deltaMove.isZero()) {
			spriteToUse = idleSprite;
		}
		if (flipXOnMoveLeft && deltaMove.x < 0) xDirToUse = -1;
		if (flipXOnMoveLeft && deltaMove.x > 0) xDirToUse = 1;
		if (flipYOnMoveUp && deltaMove.y < 0) yDirToUse = -1;
		if (flipYOnMoveUp && deltaMove.y > 0) yDirToUse = 1;

		spriteToUse.draw(spriteToUse.frameIndex, pos.x + currentFrame.offset.x, pos.y + currentFrame.offset.y, xDirToUse, yDirToUse, null, 1, 1, 1, zIndex);
	}
}

public class CrackedWall : Actor, IDamagable {
	public Wall wall;
	public float health;
	public float maxHealth;
	public string[] destroyInstanceNames;
	public string[] enableInstanceNames;
	public byte id;
	public bool destroySilently;
	public int flag;
	public string gibSprite;
	public bool isGlass;
	public float glassMaxTime = 90;
	public float glassCounter;
	public bool glassCrackOnFrame;
	public float? respawnTime;
	public float respawnTimer;
	public float damageReduction;
	public float respawnAlpha = 100;
	public Dictionary<string, float> damageCollisionCooldown = [];

	public CrackedWall(
		Point pos, string crackedWallSprite, string gibSprite,
		int xDir, int yDir, int flag, int health,
		string destroyInstanceName, string enableInstanceName,
		bool ownedByLocalPlayer
	) : base(
		crackedWallSprite, pos, null, ownedByLocalPlayer, false
	) {
		this.health = health;
		maxHealth = health;
		isStatic = true;
		this.flag = flag;
		this.gibSprite = gibSprite;
		this.xDir = xDir;
		this.yDir = yDir;

		id = Global.level.crackedWallAutoIncId;
		if (Global.level.crackedWallAutoIncId == 255) {
			throw new Exception("Cannot have more than 255 cracked walls!");
		}
		Global.level.crackedWallAutoIncId++;

		useGravity = false;
		useActorGrid = true;

		if (collider == null) {
			throw new Exception("Cannot create cracked wall without collider");
		}

		List<Point> rect = collider.shape.getRect().getPoints();
		collider.flag = (int)HitboxFlag.Hurtbox;
		wall = new Wall("crackedwall", [
			rect[0].addxy(1, 1),
			rect[1].addxy(-1, 1),
			rect[2].addxy(-1, -1),
			rect[3].addxy(1, -1),
		]);

		wall.isCracked = true;
		Global.level.addGameObject(wall);
		Global.level.modifyObjectGridGroups(this, isActor: true, isTerrain: true);

		// Get a list of instances.
		List<string> tempDestroyInstanceNames = destroyInstanceName.Split(",").ToList();
		List<string> tempEnableInstanceNames = enableInstanceName.Split(",").ToList();
		// Remove full whitespace ones.
		for (int i = tempDestroyInstanceNames.Count - 1; i >= 0; i--) {
			tempDestroyInstanceNames[i] = tempDestroyInstanceNames[i].Trim();
			if (tempDestroyInstanceNames[i] == "") {
				tempDestroyInstanceNames.RemoveAt(i);
			}
		}
		for (int i = tempEnableInstanceNames.Count - 1; i >= 0; i--) {
			tempEnableInstanceNames[i] = tempEnableInstanceNames[i].Trim();
			if (tempEnableInstanceNames[i] == "") {
				tempEnableInstanceNames.RemoveAt(i);
			}
		}
		// Write list.
		destroyInstanceNames = tempDestroyInstanceNames.ToArray();
		enableInstanceNames = tempEnableInstanceNames.ToArray();
	}

	public override void preUpdate() {
		base.preUpdate();
		updateProjectileCooldown();
		if (respawnTimer > 0) {
			respawnTimer--;
			if (respawnTimer <= 0) {
				if (disabled) {
					respawnAlpha = 0;
					playSound("boomerkTeleport");
				}
				respawnTimer = 0;
				wall.disabled = false;
				disabled = false;
				visible = true;
				health = maxHealth;
				glassCounter = 0;
				enableLinkedActors();
			}
		}
		if (respawnAlpha < 100) {
			alpha = respawnAlpha / 100f;
			respawnAlpha += 10;
			if (respawnAlpha >= 100) {
				alpha = 1;
				respawnAlpha = 100;
			}
		}
	}

	public override void update() {
		base.update();

		if (isGlass && !disabled) {
			if (!glassCrackOnFrame) {
				glassCounter -= speedMul / 4;
				if (glassCounter < 0) { glassCounter = 0; }
			}
			else if (glassCounter >= glassMaxTime) {
				health = 0;
				wallDestroy();
				RPC.actorToggle.sendRpcDestroyCw(id);
			}
			glassCrackOnFrame = false;
		}
	}

	public void move(Point deltaPos) {
		if (deltaPos == Point.zero) {
			return;
		}
		Global.level.removeFromGrid(this);
		incPos(deltaPos);
		Global.level.addToGrid(this);

		Global.level.removeFromGrid(wall);
		if (collider != null) {
			List<Point> rect = collider.shape.getRect().getPoints();
			wall.collider._shape.points = [
				rect[0].addxy(1, 1),
				rect[1].addxy(-1, 1),
				rect[2].addxy(-1, -1),
				rect[3].addxy(1, -1),
			];
		}
		Global.level.addToGrid(wall);
	}

	// Only if 0 is returned, it can't damage it. Even if null, it still can
	public static float? canDamageCrackedWall(float damage, CrackedWall? cw, Actor? actor, int? projId) {
		if (cw == null || Damager.isArmorPiercing(projId)) {
			return null;
		}
		float finalDamage = (ProjIds?)projId switch {
			// Headbutt instadestroy.
			ProjIds.Headbutt when cw.flag == 1 => 120,
			// Regular damage.
			ProjIds.MechPunch
			or ProjIds.MechKangarooPunch
			or ProjIds.MechGoliathPunch
			or ProjIds.MechDevilBearPunch
			or ProjIds.MechStomp
			or ProjIds.MechChain
			or ProjIds.RAHawkMissile
			or ProjIds.Torpedo
			or ProjIds.TorpedoCharged
			or ProjIds.MechTorpedo
			or ProjIds.MagnetMine
			or ProjIds.GreenSpinnerSplash
			or ProjIds.GreenSpinner
			or ProjIds.BlastLauncherGrenadeProj
			or ProjIds.BlastLauncherGrenadeSplash
			or ProjIds.TornadoFang
			or ProjIds.TornadoFang2
			or ProjIds.TornadoFangCharged
			or ProjIds.TriadThunderQuake
			or ProjIds.VileMissile
			or ProjIds.PopcornDemon
			or ProjIds.PopcornDemonSplit
			or ProjIds.LaunchOMissle
			or ProjIds.LaunchOTorpedo
			or ProjIds.PZeroPunch or ProjIds.PZeroPunch2
			or ProjIds.PZeroYoudantotsu
			or ProjIds.ArmoredARoll
			or ProjIds.TunnelRTornadoFang
			or ProjIds.TunnelRTornadoFang2
			or ProjIds.TunnelRTornadoFangDiag
			or ProjIds.TunnelRDash
			or ProjIds.GBeetleStomp
			or ProjIds.BBuffaloStomp
			or ProjIds.SparkMStomp
			or ProjIds.MechFrogStompShockwave
			or ProjIds.Sigma3KaiserStomp
			or ProjIds.Sigma3KaiserBeam
			or ProjIds.Sigma3KaiserMissile
			=> damage,
			// 12 damage.
			ProjIds.GigaCrush
			or ProjIds.Rakuhouha
			or ProjIds.Rekkoha => 12,
			ProjIds.NecroBurst => 12,
			ProjIds.SparkMPunch => 12,
			ProjIds.TBreaker => 12,
			ProjIds.TBreakerProj => 12,
			// 3 damage.
			ProjIds.WheelGSpinWheel => 3,
			ProjIds.WheelGSpin => 3,
			// 1 Damage.
			ProjIds.SpinWheel => 1,
			// Default.
			_ => 0
		};
		if (finalDamage == 0 && cw.flag >= 3) {
			finalDamage = damage;
		}
		return finalDamage * (1 - cw.damageReduction);
	}

	public void applyDamage(float damage, Player? owner, Actor? actor, int? weaponIndex, int? projId) {
		if (!Global.isHost) {
			RPC.actorToggle.sendRpcDamageCw(id, (byte)(int)damage);
			return;
		}
		health -= damage;
		if (damage > 0) {
			resetTimer();
		}
		if (health <= 0) {
			health = 0;
			wallDestroy();
			disableLinkedActors();
			RPC.actorToggle.sendRpcDestroyCw(id);
		}
	}

	public void resetTimer() {
		if (isGlass) {
			respawnTimer = respawnTime ?? 60 * 10;
		}
		else if (respawnTime != null) {
			respawnTimer = respawnTime.Value;
		}
	}

	public void wallDestroy() {
		if (isGlass || respawnTime != null) {
			disabled = true;
			visible = false;
			wall.disabled = true;
			resetTimer();
		} else {
			destroySelf();
		}
		onDestroy();
	}

	public bool isPlayableDamagable() {
		return false;
	}

	public override void onCollision(CollideData other) {
		base.onCollision(other);
		if (!isGlass || collider == null) {
			return;
		}
		if (other.gameObject is IDamagable damagable && damagable.isPlayableDamagable() &&
			other.gameObject is Actor actor && actor.pos.y <= collider.shape.minY + 1
		) {
			glassCrackOnFrame = true;
			glassCounter += speedMul;
		}
	}

	public override void onDestroy() {
		base.onDestroy();
		if (destroyed) {
			wall.destroySelf();

			foreach (string instanceName in destroyInstanceNames) {
				string linkTarget = instanceName.ToLowerInvariant();
				if (instanceName.StartsWith("No Scroll")) {
					Global.level.noScrolls.RemoveAll(ns => ns.name.ToLowerInvariant() == linkTarget);
				} else {
					var toRemove = Global.level.gameObjects.FirstOrDefault(
						go => go.name.ToLowerInvariant() == linkTarget
					);
					if (toRemove != null) {
						Global.level.removeGameObject(toRemove);
					}
				}
			}
		}

		if (destroySilently) {
			return;
		}
		// Animation section
		foreach (var poi in sprite.animData.frames[0].POIs) {
			new Anim(pos.addxy(poi.x, poi.y), "explosion", 1, null, true);
		}
		if (!isGlass) {
			playSound("hurt");
		} else {
			playSound("freezebreak2");
		}
		if (!string.IsNullOrEmpty(gibSprite)) {
			Point centerPos = pos.add(
				Point.average(sprite.animData.frames[0].POIs)
			);
			Anim.createGibEffect(
				gibSprite, centerPos, Global.level.mainPlayer,
				gibPattern: GibPattern.Random, randVelStart: 200, randVelEnd: 300,
				pieceOverdive: 8
			);
		}
	}

	public void disableLinkedActors() {
		foreach (string instanceName in destroyInstanceNames) {
			string linkTarget = instanceName.ToLowerInvariant();
			if (linkTarget.StartsWith("no scroll")) {
				NoScroll? noScroll = Global.level.noScrolls.FirstOrDefault(
					ns => ns.name.ToLowerInvariant() == linkTarget
				);
				noScroll?.disabled = true;
			}
			bool isDestroy = !isGlass && respawnTime == null;

			var tartgetFunct = (GameObject go) => go.name.ToLowerInvariant().Trim() == linkTarget;
			GameObject? toRemove = Global.level.gameObjects.FirstOrDefault(tartgetFunct);
			toRemove ??= Global.level.mapSprites.FirstOrDefault(tartgetFunct);
			if (toRemove is Actor rActor) {
				if (!isDestroy) {
					rActor.disabled = true;
					rActor.visible = false;
				} else {
					rActor.destroySelf();
				}
			}
			if (toRemove is Geometry rGeomery) {
				if (!isDestroy) {
					rGeomery.disabled = true;
				} else {
					rGeomery.destroySelf();
				}
			}
		}
	}

	public void enableLinkedActors() {
		foreach (string instanceName in destroyInstanceNames) {
			string linkTarget = instanceName.ToLowerInvariant().Trim();
			if (instanceName.StartsWith("No Scroll")) {
				NoScroll? noScroll = Global.level.noScrolls.FirstOrDefault(
					ns => ns.name == instanceName
				);
				noScroll?.disabled = false;
				return;
			}
			var tartgetFunct = (GameObject go) => go.name.ToLowerInvariant().Trim() == linkTarget;
			GameObject? toRemove = Global.level.gameObjects.FirstOrDefault(tartgetFunct);
			toRemove ??= Global.level.mapSprites.FirstOrDefault(tartgetFunct);
			if (toRemove is Actor rActor) {
				rActor.disabled = false;
				rActor.visible = true;
			}
			if (toRemove is Geometry rGeomery) {
				rGeomery.disabled = false;
			}
		}
	}

	public override void render(float x, float y) {
		if (isGlass && glassCounter > 0 && glassCrackOnFrame) {
			x += Helpers.randomRange(-1, 1);
			y += Helpers.randomRange(-1, 1);
		}
		base.render(x, y);
	}

	public bool canBeDamaged(int damagerAlliance, int? damagerPlayerId, int? projId) => true;
	public bool isInvincible(Player attacker, int? projId) => false;
	public bool canBeHealed(int healerAlliance) => false;
	public void heal(Player healer, float healAmount, bool drawHealText = true) { }
}

public class Ladder : Geometry {
	public Ladder(string name, List<Point> points) : base(name, points) {
		collider.isTrigger = true;
	}
}

public class OneWay : Geometry {
	public Point lockDir;

	public OneWay(string name, List<Point> points, Point lockDir) : base(name, points) {
		collider.isTrigger = true;
		this.lockDir = lockDir;
	}
}

public class KillZone : Geometry {
	public bool killInvuln;
	public float damage;
	public bool flinch;
	public float hitCooldown;
	public KillZone(string name, List<Point> points, bool killInvuln, float? damage, bool flinch, float hitCooldown) : base(name, points) {
		this.killInvuln = killInvuln;
		this.damage = damage ?? Damager.envKillDamage;
		this.flinch = flinch;
		this.hitCooldown = hitCooldown;
		collider.isTrigger = true;
	}

	public void applyDamage(IDamagable damagable) {
		if (!damagable.actor().ownedByLocalPlayer) {
			return;
		}
		if (damagable.projectileCooldown.ContainsKey("killzone") &&
			damagable.projectileCooldown["killzone"] > 0) {
			return;
		}
		if (damagable.canBeDamaged(-1, null, null) && !damagable.isInvincible(null, null)) {
			damagable.projectileCooldown["killzone"] = hitCooldown;
			damagable.applyDamage(damage, null, null, null, null);
			if (damagable is Character chr) {
				chr.playSound(flinch ? "hurt" : "hit", sendRpc: true);
				chr.addRenderEffect(RenderEffectType.Hit, 3, 6);
				if (flinch && chr.ownedByLocalPlayer) {
					chr.changeState(new Hurt(-chr.xDir, flinch ? Global.defFlinch : 0));
				}
			} else {
				damagable.actor().playSound("hit", sendRpc: true);
				damagable.actor().addRenderEffect(RenderEffectType.Hit, 3, 6);
			}
		}
	}

	public void move(Point deltaPos) {
		if (deltaPos == Point.zero) {
			return;
		}
		Global.level.removeFromGrid(this);
		for (int i = 0; i < collider._shape.points.Count; i++) {
			Point point = collider._shape.points[i];
			collider._shape.points[i] = point.add(deltaPos);
		}
		Global.level.addToGrid(this);
	}
}

public class MoveZone : Geometry {
	public Point moveVel;
	public MoveZone(string name, List<Point> points, float moveVelX, float moveVelY) : base(name, points) {
		moveVel = new Point(moveVelX, moveVelY);
		collider.isTrigger = true;
	}
}

public class SandZone : Geometry {
	public SandZone(string name, List<Point> points) : base(name, points) {
		collider.isTrigger = true;
	}
}

public class JumpZone : Geometry {
	public string[] targetNodes;
	public int forceDir;
	public float jumpTime;
	public JumpZone(
		string name, List<Point> points, string[] targetNodes, int forceDir, float jumpTime
	) : base(
		name, points
	) {
		collider.isTrigger = true;
		this.targetNodes = targetNodes;
		this.forceDir = forceDir;
		this.jumpTime = jumpTime;
	}
}

public class TurnZone : Geometry {
	public int xDir;
	public bool jumpAfterTurn;
	public TurnZone(string name, List<Point> points, int xDir, bool jumpAfterTurn) : base(name, points) {
		collider.isTrigger = true;
		this.xDir = xDir;
		this.jumpAfterTurn = jumpAfterTurn;
	}
}

public class BrakeZone : Geometry {
	public BrakeZone(string name, List<Point> points) : base(name, points) {
		collider.isTrigger = true;
	}
}

public class BackwallZone : Geometry {
	public bool isExclusion;
	public BackwallZone(string name, List<Point> points, bool isExclusion) : base(name, points) {
		collider.isTrigger = true;
		this.isExclusion = isExclusion;
	}
}

public struct GravityZone {
	public string name;
	public Rect rect;
	public float? mul;
	public float? velX;
	public float? velY;

	public GravityZone(string name, Rect rect, float? mul, float? velX, float? velY) {
		this.name = name;
		this.rect = rect;
		this.mul = mul;
		this.velY = velX;
		this.velX = velY;
	}
}

public class FreezemanZone : Geometry {
	public bool isExclusion;
	public FreezemanZone(string name, List<Point> points) : base(name, points) {
		collider.isTrigger = true;
	}
}
