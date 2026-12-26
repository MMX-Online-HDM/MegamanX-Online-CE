using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using SFML.Graphics;

namespace MMXOnline;

public class MagnaCentipede : Maverick {
	public static Weapon getWeapon() { return new Weapon(WeaponIds.MagnaCGeneric, 147); }

	public const float constHeight = 50;
	public MagnaCMagnetMineParent? magnetMineParent;
	public bool noTail;
	public float teleportCooldown;
	public float aiAproachCooldown;

	public bool shootHeldLastFrame;
	public float shootHeldTime;

	public MagnaCentipede(
		Actor owner, Point pos, int xDir,
		ushort? netId, Player? altPlayer = null, bool sendRpc = false,
		MaverickState? overrideState = null, bool addToLevel = true
	) : base(
		owner, pos, xDir, netId, altPlayer, overrideState, addToLevel
	) {
		stateCooldowns = new() {
			{ typeof(MagnaCShootState), new(15, true) },
			{ typeof(MagnaCMagnetPullState), new(30, false, true) },
			//{ typeof(MagnaCDrainState), new(60, false, true) }
		};

		weapon = getWeapon();

		awardWeaponId = WeaponIds.MagnetMine;
		weakWeaponId = WeaponIds.SilkShot;
		weakMaverickWeaponId = WeaponIds.MorphMoth;

		cActorId = CActorIds.SigmaMagnaCentipede;
		if (sendRpc) {
			RPC.createActor.sendRpc(this, player, player.character, getSerialExtra());
		}

		usesAmmo = true;
		canHealAmmo = true;
		ammo = 16;
		maxAmmo = 16;
		grayAmmoLevel = 4;
		barIndexes = (59, 48);
		gameMavs = GameMavs.X2;
		height = 38;
	}

	[RpcCreateActor(CActorIds.SigmaMagnaCentipede)]
	public static Actor rpcInvoke(ActorRpcParameters arg) {
		return new MagnaCentipede(
			arg.owner, arg.pos, arg.xDir, arg.netId
		);
	}

	public override void preUpdate() {
		base.preUpdate();
		Helpers.decrementTime(ref teleportCooldown);
		Helpers.decrementFrames(ref aiAproachCooldown);
	}

	public override void update() {
		base.update();
		if (!ownedByLocalPlayer) return;
		subtractTargetDistance = 30;
		if (state is not MagnaCMagnetMineState) {
			magnetMineParent?.comeBack();
		}
		if (state is not MagnaCTeleportState && !reversedGravity) {
			rechargeAmmo(4);
		}
		if (reversedGravity) {
			drainAmmo(0.5f);
			if (ammo <= 0) {
				changeState(new MagnaCCeilingStartState());
				return;
			}
		}
		if (pos.y < 0 && reversedGravity && state is not MagnaCCeilingStartState) {
			changeState(new MagnaCCeilingStartState());
			return;
		}
		if (state.attackCtrl) {
			shootHeldLastFrame = input.isHeld(Control.Shoot, player);
			if (shootHeldLastFrame) {
				shootHeldTime += speedMul;
			} else {
				shootHeldTime = 0;
			}
		} else {
			shootHeldLastFrame = false;
			shootHeldTime = 0;
		}
	}

	public override bool normalCtrl() {
		if (!grounded && input.isPressed(Control.Special1, player)) {
			if (reversedGravity) {
				changeState(new MagnaCCeilingStartState());
				return true;
			}
			for (int i = 1; i <= 4; i++) {
				CollideData? collideData = Global.level.checkTerrainCollisionOnce(
					this, 0, -30 * i * yDirMod(), autoVel: true
				);
				if (collideData != null && collideData.gameObject is Wall wall &&
					!wall.isMoving && !wall.topWall && collideData.isCeilingHit()
				) {
					changeState(new MagnaCCeilingStartState());
					return true;
				}
			}
		}
		return base.normalCtrl();
	}

	public override bool attackCtrl() {
		if (shootHeldTime >= 12 && magnetMineParent == null && !noTail) {
			shootHeldTime = 0;
			if (changeState(new MagnaCMagnetMineState())) return true;
		}
		if (shootHeldLastFrame && !input.isHeld(Control.Shoot, player)) {
			if (changeState(new MagnaCShootState())) return true;
		}
		if (grounded && input.isPressed(Control.Special1, player) && !noTail) {
			if (changeState(new MagnaCMagnetPullState())) return true;
		}
		if (input.isPressed(Control.Dash, player) && ammo >= 4 && teleportCooldown == 0) {
			deductAmmo(4);
			changeState(new MagnaCTeleportState());
			return true;
		}
		
		return base.attackCtrl();
	}

	public override float getRunSpeed() {
		return 200 * getRunDebuffs();
	}

	public override string getSprite(string spriteName) {
		if (noTail && Global.sprites.ContainsKey("magnac_notail_" + spriteName)) {
			return "magnac_notail_" + spriteName;
		}
		return "magnac_" + spriteName;
	}
	public override string getMaverickPrefix() => "magnac";

	public override MaverickState[] strikerStates() {
		return [
			new MagnaCShootState(),
			new MagnaCMagnetPullState(),
			new MagnaCMagnetMineState(true)
		];
	}

	public override MaverickState[] aiAttackStates() {
		float enemyDist = 300;
		if (target != null) {
			enemyDist = MathF.Abs(target.pos.x - pos.x);
		}
		bool canGrabTarget = (
			!noTail && target is Character chara && chara.canBeGrabbed()
		);
		if (enemyDist <= 40 && canGrabTarget && aiAproachCooldown <= 0) {
			return [new MagnaCMagnetPullState()];
		}
		else if (enemyDist >= 40) {
			if (Helpers.randomRange(0, 2) == 0) {
				return [
					new MagnaCMagnetMineState(true),
					new MagnaCTeleportState(),
					new MagnaCShootState(),
				];
			}
			return [
				new MagnaCMagnetMineState(true),
				new MagnaCTeleportState(),
				new MagnaCShootState(),
			];
		} 
		return [new MagnaCTeleportState()];
	}

	public override void onDestroy() {
		base.onDestroy();
		magnetMineParent?.destroySelf();
	}

	public void removeTail() {
		noTail = true;
		changeSpriteFromName(state.sprite, false);
		Anim.createGibEffect(
			"magnac_tail_gibs", getFirstPOIOrDefault(), player,
			gibPattern: GibPattern.SemiCircle, sendRpc: true
		);
	}

	public void setNoTail(bool val) {
		noTail = val;
		changeSpriteFromName(state.sprite, false);
	}

	
	// Melee IDs for attacks.
	public enum MeleeIds {
		None = -1,
		Drain,
	}

	// This can run on both owners and non-owners. So data used must be in sync.
	public override int getHitboxMeleeId(Collider hitbox) {
		return (int)(sprite.name switch {
			"magnac_drain" => MeleeIds.Drain,
			_ => MeleeIds.None
		});
	}

	// This can be called from a RPC, so make sure there is no character conditionals here.
	public override Projectile? getMeleeProjById(int id, Point pos, bool addToLevel = true) {
		return (MeleeIds)id switch {
			MeleeIds.Drain => new GenericMeleeProj(
				weapon, getFirstPOIOrDefault(), ProjIds.MagnaCTail, player,
				0, 0, 0, addToLevel: addToLevel
			),
			_ => null
		};
	}

	public override void onCollision(CollideData other) {
		base.onCollision(other);
		if (other.gameObject is Wall wall && wall.topWall && reversedGravity) {
			changeState(new MagnaCCeilingStartState());
		}
	}

	public void setTeleportCooldown() {
		teleportCooldown = 0.15f;
	}

	public override List<byte> getCustomActorNetData() {
		List<byte> customData = base.getCustomActorNetData();
		customData.Add((byte)(reversedGravity ? 1 : 0));

		return customData;
	}

	public override void updateCustomActorNetData(byte[] data) {
		base.updateCustomActorNetData(data);
		data = data[Maverick.CustomNetDataLength..];

		reversedGravity = (data[0] == 1);
	}
}

public class CentipedeMState : MaverickState {
	public MagnaCentipede centipede = null!;

	public CentipedeMState(
		string sprite, string transitionSprite = ""
	) : base(
		sprite, transitionSprite
	) {
	}

	public override void onEnter(MaverickState oldState) {
		base.onEnter(oldState);
		centipede = maverick as MagnaCentipede ?? throw new NullReferenceException();
	}
}

public class MagnaCShurikenProj : Projectile {
	public float angleDist = 0;
	public float turnDir = -1;
	public float maxSpeed = 250;
	public MagnaCShurikenProj(
		Weapon weapon, Point pos, int xDir, Point velDir,
		Player player, ushort netProjId, bool sendRpc = false
	) : base(
		weapon, pos, xDir, 0, 2, player, "magnac_shuriken",
		0, 0, netProjId, player.ownedByLocalPlayer
	) {
		projId = (int)ProjIds.MagnaCShuriken;
		maxTime = 1f;
		vel = velDir.times(maxSpeed);
		angle = velDir.angle;

		if (sendRpc) {
			rpcCreate(pos, player, netProjId, xDir);
		}
		// ToDo: Make local.
		canBeLocal = false;
	}

	public override void update() {
		base.update();
		if (!ownedByLocalPlayer) return;

		if (time > 0.15f) {
			var angInc = (-xDir * turnDir) * Global.spf * 200;
			angle += angInc;
			angleDist += MathF.Abs(angInc);
			vel.x = Helpers.cosd(angle) * maxSpeed;
			vel.y = Helpers.sind(angle) * maxSpeed;
		}
	}
}

public class MagnaCShootState : MaverickState {
	bool shotOnce;
	public MagnaCShootState() : base("shuriken_throw") {
		airMove = true;
		canJump = true;
	}

	public override void update() {
		base.update();

		Point? shootPos = maverick.getFirstPOI(0);
		Point? shootPos2 = maverick.getFirstPOI(1);
		Point? shootPos3 = maverick.getFirstPOI(2);
		if (!shotOnce && shootPos != null && shootPos2 != null && shootPos3 != null) {
			shotOnce = true;
			maverick.playSound("magnacShoot", sendRpc: true);
			new MagnaCShurikenProj(
				maverick.weapon, shootPos.Value, maverick.xDir,
				new Point(0, -maverick.yDirMod()),
				player, player.getNextActorNetId(), sendRpc: true
			);
			new MagnaCShurikenProj(
				maverick.weapon, shootPos2.Value, maverick.xDir,
				new Point(maverick.xDir, -maverick.yDirMod()),
				player, player.getNextActorNetId(), sendRpc: true
			);
			new MagnaCShurikenProj(
				maverick.weapon, shootPos3.Value, maverick.xDir,
				new Point(maverick.xDir, 0),
				player, player.getNextActorNetId(), sendRpc: true
			);
		}

		if (maverick.isAnimOver()) {
			maverick.changeToIdleOrFall();
		}
	}
}

public class MagnaCMagnetMineProj : Projectile {
	public float spinAngle;
	public Point originalOffset;

	public MagnaCMagnetMineProj(
		Weapon weapon, Point pos, Point originalOffset,
		float spinAngle, Player player, ushort netProjId, bool rpc = false
	) : base(
		weapon, pos, 1, 0, 3, player, "magnac_tail_part",
		Global.defFlinch, 1f, netProjId, player.ownedByLocalPlayer
	) {
		projId = (int)ProjIds.MagnaCMagnetMine;
		setIndestructableProperties();
		this.spinAngle = spinAngle;
		this.originalOffset = originalOffset;
		zIndex = ZIndex.Background + 100 + (int)spinAngle;
		frameIndex = 5;

		if (rpc) {
			rpcCreate(pos, player, netProjId, xDir);
		}
		// ToDo: Make local.
		canBeLocal = false;
	}
}

public class MagnaCMagnetMineParent : Actor {
	public List<MagnaCMagnetMineProj> pieces = new List<MagnaCMagnetMineProj>();
	MagnaCentipede maverick;
	public float radius;
	public float targetRadius = 30;
	public bool isComingBack;
	public Point originOffset;
	float lerpProgress;
	public Actor? target;
	public float range = 60;
	public bool controlled;
	public float stabTime;
	public float stabInvert = 1;  //-1 to 1
	public float stabInvertTime;
	public bool isStabInverting;
	public float stabInvertDest;

	public MagnaCMagnetMineParent(
		Point pos, MagnaCentipede maverick, bool ownedByLocalPlayer
	) : base(
		"empty", pos, null, ownedByLocalPlayer, false
	) {
		this.maverick = maverick;
		useGravity = false;
		originOffset = pos.subtract(maverick.pos);
		xDir = maverick.xDir;

		netOwner = maverick.player;
		Point[] offsets = [
			new(10 * xDir, 10),
			new Point(5 * xDir, 5),
			new(0, 0),
			new(-5 * xDir, -5)
		];
		int i = 0;
		foreach (Point offset in offsets) {
			var mine = new MagnaCMagnetMineProj(
				maverick.weapon, pos + offset, offset, i * 90,
				netOwner, netOwner.getNextActorNetId(), rpc: true
			);
			mine.xDir = -xDir;
			pieces.Add(mine);
			i++;
		}
	}

	public void enableDamager(bool enable) {
		/*
		foreach (var piece in pieces) {
			piece.updateDamager(enable ? 4 : 0);
		}
		*/
	}

	public override void update() {
		base.update();
		if (!ownedByLocalPlayer) return;

		Helpers.decrementTime(ref stabTime);
		if (stabTime == 0) {
			stabTime = 1;
			stabInvertTime = Global.spf;
			if (target != null) {
				isStabInverting = true;
				stabInvertDest = stabInvert == 1 ? -1 : 1;
				enableDamager(true);
			}
		}

		if (isStabInverting) {
			if (stabInvertDest == 1) {
				stabInvert += Global.spf * 10;
				if (stabInvert >= 1) {
					stabInvert = 1;
					isStabInverting = false;
					enableDamager(false);
				}
			} else {
				stabInvert -= Global.spf * 10;
				if (stabInvert <= -1) {
					stabInvert = -1;
					isStabInverting = false;
					enableDamager(false);
				}
			}
		}

		foreach (MagnaCMagnetMineProj piece in pieces) {
			//piece.incPos(deltaPos);
			float radiusInvert = radius * stabInvert;
			float xOff = Helpers.cosd(piece.spinAngle) * radiusInvert;
			float yOff = Helpers.sind(piece.spinAngle) * radiusInvert;

			Point originalPos = pos.add(piece.originalOffset);
			Point targetPos = pos.addxy(xOff, yOff);

			piece.changePos(Point.lerp(originalPos, targetPos, lerpProgress));

			piece.spinAngle += Global.spf * 360;
		}

		if (!isComingBack && lerpProgress >= 1 && radius >= targetRadius && !controlled) {
			if (target != null) {
				if (target.destroyed) target = null;
				else if (target is Character chr && chr.player.isDead) target = null;
				else if (target.getCenterPos().distanceTo(maverick.getCenterPos()) > range) {
					target = null;
				}
			}

			if (target == null) {
				target = Global.level.getClosestTarget(
					maverick.getCenterPos(), maverick.player.alliance, false, aMaxDist: range
				);
			}

			if (target != null) {
				var targetPos = Point.lerp(pos, target.getCenterPos(), Global.spf * 10);
				changePos(targetPos);
			}
		}

		if (!isComingBack) {
			if (radius < targetRadius) {
				radius += Global.spf * targetRadius * 2;
				if (radius >= targetRadius) radius = targetRadius;
			}
			lerpProgress += Global.spf * 10;
			if (lerpProgress > 1) lerpProgress = 1;
		} else {
			if (radius > 0) {
				radius -= Global.spf * targetRadius * 2;
				if (radius <= 0) radius = 0;
			}
			lerpProgress -= Global.spf * 10;
			if (lerpProgress < 0) lerpProgress = 0;
		}
	}

	public void comeBack() {
		isComingBack = true;
		float speed = 500;
		Point destPos = maverick.pos.add(originOffset);
		moveToPos(destPos, speed);
		if (pos.distanceTo(destPos) < speed * Global.spf * 2 && lerpProgress < 0.25f) {
			maverick.playSound("magnacConnect", sendRpc: true);
			maverick.setNoTail(false);
			destroySelf();
		}
	}

	public override void onDestroy() {
		base.onDestroy();
		foreach (var piece in pieces) {
			piece.destroySelf();
		}
		maverick.magnetMineParent = null;
	}
}

public class MagnaCMagnetMineState : CentipedeMState {
	bool shotOnce;
	public SoundWrapper? sound;
	public bool isAiState;

	public MagnaCMagnetMineState(bool isAiState = false) : base("telekinesis") {
		this.isAiState = isAiState;
	}

	public override void update() {
		base.update();

		Point? shootPos = maverick.getFirstPOI();
		if (!shotOnce && shootPos != null) {
			shotOnce = true;
			centipede.magnetMineParent = new MagnaCMagnetMineParent(
				shootPos.Value.addxy(0, centipede.reversedGravity ? 20 : 0), centipede, true
			);
			sound = maverick.playSound("magnacMagnetMine", sendRpc: true);
		}

		if (!isAiState && centipede.magnetMineParent != null) {
			centipede.magnetMineParent.controlled = false;
			var inputDir = input.getInputDir(player);
			if (!inputDir.isZero()) {
				centipede.magnetMineParent.moveMaxDist(
					inputDir.times(200),
					centipede.getCenterPos(), 150
				);
				centipede.magnetMineParent.controlled = true;
			}
		}

		if (isAiState && centipede.target != null && centipede.magnetMineParent != null) {
			centipede.magnetMineParent.controlled = false;
			Point inputDir = maverick.target.getCenterPos() - centipede.magnetMineParent.pos;
			inputDir.x = MathF.Sign(inputDir.x);
			inputDir.y = MathF.Sign(inputDir.y);
			if (!inputDir.isZero()) {
				centipede.magnetMineParent.moveMaxDist(
					inputDir.times(200),
					centipede.getCenterPos(), 150
				);
				centipede.magnetMineParent.controlled = true;
			}
		}

		if (!isAiState && !input.isHeld(Control.Shoot, player) && stateTime > 0.25f) {
			maverick.changeToIdleOrFall();
			return;
		}

		if (stateTime > 4 || stateTime > 1.5f && isAiState) {
			maverick.changeToIdleOrFall();
			return;
		}
	}

	public override bool canEnter(Maverick maverick) {
		if (maverick is MagnaCentipede ms && ms.noTail) return false;
		return base.canEnter(maverick);
	}

	public override void onExit(MaverickState newState) {
		base.onExit(newState);
		if (sound != null && !sound.deleted) {
			sound.sound?.Stop();
		}
		RPC.stopSound.sendRpc("magnacMagnetMine", maverick.netId);
		if (centipede.magnetMineParent != null && !centipede.magnetMineParent.destroyed) {
			centipede.magnetMineParent.destroySelf();
		}
	}
}

public class MagnaCTeleportState : CentipedeMState {
	int state = 0;
	Actor? clone;
	bool inverted;
	public int aiPosOffset = Helpers.randomRange(-24, 48);
	public float altframes;
	public Collider? cloneCollider;
	public Collider? reverseCollider;

	public MagnaCTeleportState() : base("teleport_out") {
		enterSound = "magnacTeleportOut";
		useGravity = false;
		stopMoving = true;
		aiAttackCtrl = true;
	}

	public override void update() {
		base.update();

		if (state != 0 || clone == null) {
			if (maverick.isAnimOver()) {
				maverick.changeToIdleOrFall();
			}
			altframes += maverick.speedMul;
			if (stateFrame >= 35) {
				invulnerable = false;
			}
			return;
		}
		if (stateFrame >= 15) {
			invulnerable = true;
		}
		Point dir = input.getInputDir(player);
		if (maverick.controlMode == MaverickModeId.Summoner &&
			maverick.target != null
		) {
			float enemyDist = MathF.Abs(maverick.target.pos.x - clone.pos.x);

			if ((centipede.aiAproachCooldown <= 0 || enemyDist <= 40) &&
				maverick.target is Character chara && chara.canBeGrabbed()
			) {
				if (maverick.target.pos.x > clone.pos.x + 20) {
					dir.x = 1;
				} else if (maverick.target.pos.x < clone.pos.x - 20) {
					dir.x = -1;
				} else {
					dir.x = 0;
				}
			} else if (enemyDist <= 120 - aiPosOffset) {
				if (maverick.target.pos.x >= clone.pos.x) {
					dir.x = -1;
				} else {
					dir.x = 1;
				}
			} else if (enemyDist >= 125 - aiPosOffset) {
				if (maverick.target.pos.x >= clone.pos.x) {
					dir.x = 1;
				} else {
					dir.x = -1;
				}
			} else {
				dir.x = 0;
			}
		}

		float moveAmount = dir.x * 200 * Global.spf;
		if (dir.x != 0) {
			clone.xDir = MathInt.Round(dir.x);
		}
		if (dir.y == -1 && !inverted) {
			List<CollideData> hits = Global.level.raycastAllSorted(
				tpCenter(clone), tpCenter(clone).addxy(0, -200), [typeof(Wall)]
			);
			CollideData? hit = hits.FirstOrDefault();
			if (hit != null && hit.gameObject is Wall wall && !wall.topWall) {
				clone.visible = true;
				inverted = true;
				clone.yScale = -1;
				clone.globalCollider = reverseCollider;
				clone.changePos(hit.getHitPointSafe().addxy(0, 48));
			}
		}
		if (dir.y == 1 && inverted) {
			var hits = Global.level.raycastAllSorted(
				tpCenter(clone), tpCenter(clone).addxy(0, 200), [typeof(Wall)]
			);
			var hit = hits.FirstOrDefault();
			if (hit != null && hit.gameObject is Wall wall && !wall.topWall) {
				clone.visible = true;
				inverted = false;
				clone.yScale = 1;
				clone.globalCollider = cloneCollider;
				clone.changePos(hit.getHitPointSafe());
			}
		}

		clone.move(new Point(moveAmount, 0), useDeltaTime: false);
		if (MathF.Abs(moveAmount) > 0) {
			clone.visible = true;
		}

		if (!canChangePos()) {
			if (inverted) {
				List<CollideData> hits = Global.level.raycastAllSorted(
					tpCenter(clone), tpCenter(clone).addxy(0, -200), [typeof(Wall)]
				);
				var hit = hits.FirstOrDefault();
				if (hit != null && hit.gameObject is Wall wall && !wall.topWall) {
					clone.changePos(hit.getHitPointSafe().addxy(0, 0));
				}
			} else {
				List<CollideData> hits = Global.level.raycastAllSorted(
					tpCenter(clone), tpCenter(clone).addxy(0, 200), [typeof(Wall)]
				);
				var hit = hits.FirstOrDefault();
				if (hit != null && hit.gameObject is Wall wall && !wall.topWall) {
					clone.changePos(hit.getHitPointSafe());
				}
			}
		}

		if (!canChangePos()) {
			var redXPos = tpCenter(clone);
			DrawWrappers.DrawLine(
				redXPos.x - 10, redXPos.y - 10, redXPos.x + 10, redXPos.y + 10, Color.Red, 2, ZIndex.HUD
			);
			DrawWrappers.DrawLine(
				redXPos.x - 10, redXPos.y + 10, redXPos.x + 10, redXPos.y - 10, Color.Red, 2, ZIndex.HUD
			);
		}

		if (maverick.isAnimOver()) {
			state = 1;
			clone.visible = false;
			maverick.changeSpriteFromName("teleport_in", true);
			if (canChangePos()) {
				if ((inverted && !maverick.reversedGravity) || (!inverted && maverick.reversedGravity)) {
					maverick.reverseGravity();
				}
				maverick.changePos(clone.pos);
				maverick.xDir = clone.xDir;
				if (clone.yScale == -1) {
					maverick.moveXY(0, -20, false);
				}
			}
			maverick.playSound("magnacTeleportIn", sendRpc: true);
		}
	}

	public Point tpCenter(Actor anchor) {
		return anchor.pos.addxy(0, -24);
	}

	public bool canChangePos() {
		float yDir = inverted ? -5 : 5;
		if (clone == null) {
			return false;
		}
		if (Global.level.checkTerrainCollisionOnce(clone, 0, yDir) == null) {
			return false;
		}
		List<CollideData> hits = Global.level.getTerrainTriggerList(
			clone, new Point(0, yDir), typeof(KillZone)
		);
		if (hits.Count > 0) {
			return false;
		}
		return true;
	}

	public override void onEnter(MaverickState oldState) {
		base.onEnter(oldState);
		clone = new Actor("magnac_teleport_out", maverick.pos, null, true, false);
		Rect rect = new Rect(0, 0, maverick.width, 48);
		cloneCollider = new Collider(
			rect.getPoints(), false, clone, false, false, HitboxFlag.None, new Point(0, 0)
		);
		reverseCollider = new Collider(
			rect.getPoints(), false, clone, false, false, HitboxFlag.None, new Point(0, 0)
		);
		clone.globalCollider = cloneCollider;
		clone.frameSpeed = 0;
		clone.alpha = 0.5f;
		clone.xDir = maverick.xDir;
		clone.visible = false;
		clone.useGravity = false;
		if (maverick.reversedGravity) {
			inverted = true;
			clone.yScale = -1;
			clone.globalCollider = reverseCollider;
		}
	}

	public override void onExit(MaverickState newState) {
		base.onExit(newState);
		maverick.useGravity = true;
		centipede.teleportCooldown = 0.25f;
		clone?.destroySelf();
	}
}

public class MagnaCMagnetPullProj : Projectile {
	public float radius = 150;
	public MagnaCMagnetPullProj(
		Point pos, int xDir, Actor owner, Player player, ushort? netId, bool rpc = false
	) : base(
		pos, xDir, owner, "empty", netId, player
	) {
		damager.hitCooldown = 1;
		weapon = MagnaCentipede.getWeapon();
		projId = (int)ProjIds.MagnaCMagnetPull;
		setIndestructableProperties();

		if (rpc) {
			rpcCreate(pos, owner, ownerPlayer, netId, xDir);
		}
	}
	public static Projectile rpcInvoke(ProjParameters args) {
		return new MagnaCMagnetPullProj(
			args.pos, args.xDir, args.owner, args.player, args.netId
		);
	}

	public override void update() {
		base.update();
		foreach (GameObject go in getCloseActors(MathInt.Ceiling(radius + 50))) {
			var chr = go as Character;
			if (chr == null || !chr.ownedByLocalPlayer || chr.isPushImmune()) continue;
			var damagable = go as IDamagable;
			if (!damagable!.canBeDamaged(damager.owner.alliance, damager.owner.id, null)) continue;
			if (chr.pos.distanceTo(pos) > radius + 15) continue;
			if (!Global.level.noWallsInBetween(chr.getCenterPos(), pos)) continue;

			vel.y = -1;
			if (!chr.grounded) chr.vel.y = 0;
			chr.grounded = false;
			float mag = 250 * Helpers.clamp01(1 - (chr.getCenterPos().distanceTo(pos) / 150));
			Point velVector = chr.getCenterPos().directionToNorm(pos).times(mag);
			if (chr?.charState.pushResist == true) { velVector.y = 0; }
			if (chr.getCenterPos().distanceTo(pos) > mag * Global.spf * 2) {
				chr.move(velVector, true);
			} else {
				var chrCenterPosOffset = chr.getCenterPos().subtract(chr.pos);
				chr.changePos(pos.subtract(chrCenterPosOffset));
			}
		}
	}
}

public class MagnaCMagnetPullState : CentipedeMState {
	SoundWrapper? pullSound;
	public MagnaCMagnetPullProj? proj;
	public MagnaCMagnetPullState() : base("drain_start") {
		exitOnAirborne = true;
	}

	public override void update() {
		base.update();

		if (maverick.sprite.name.EndsWith("drain_start") && maverick.isAnimOver()) {
			maverick.changeSpriteFromName("drain", true);
		}
		Point? shootPos = maverick.getFirstPOI();
		if (!once && shootPos != null) {
			once = true;
			pullSound = maverick.playSound("magnacPull", sendRpc: true);
			proj = new MagnaCMagnetPullProj(
				shootPos.Value, maverick.xDir,
				centipede, player, player.getNextActorNetId(), rpc: true);
		}

		if (isAI) {
			if (stateTime > 1) {
				maverick.changeToIdleOrFall();
			}
		} else if (!input.isHeld(Control.Special1, player) && stateTime > 0.25f) {
			maverick.changeToIdleOrFall();
		}

		if (stateTime > 2) {
			maverick.changeToIdleOrFall();
		}
	}

	public override bool trySetGrabVictim(Character grabbed) {
		maverick.changeState(new MagnaCDrainState(grabbed), true);
		return true;
	}

	public override bool canEnter(Maverick maverick) {
		if (centipede?.noTail == true) return false;
		return base.canEnter(maverick);
	}

	public override void onExit(MaverickState newState) {
		base.onExit(newState);
		proj?.destroySelf();
		if (pullSound != null && !pullSound.deleted) {
			pullSound.sound?.Stop();
		}
		RPC.stopSound.sendRpc("magnacPull", maverick.netId);
		centipede.aiAproachCooldown = 4 * 60;
	}
}

public class MagnaCDrainState : MaverickState {
	Character victim;
	float soundTime = 1;
	float leechTime = 0.5f;
	public bool victimWasGrabbedSpriteOnce;
	float timeWaiting;
	public MagnaCDrainState(Character grabbedChar) : base("drain") {
		this.victim = grabbedChar;
	}

	public override void update() {
		base.update();
		leechTime += Global.spf;

		if (victimWasGrabbedSpriteOnce && !victim.sprite.name.EndsWith("_grabbed")) {
			maverick.changeState(new MFall(), true);
			return;
		}

		if (victim.sprite.name.EndsWith("_grabbed") || victim.sprite.name.EndsWith("_die")) {
			victimWasGrabbedSpriteOnce = true;
		}
		if (!victimWasGrabbedSpriteOnce) {
			timeWaiting += Global.spf;
			if (timeWaiting > 1) {
				victimWasGrabbedSpriteOnce = true;
			}
			if (maverick.isDefenderFavored()) {
				if (leechTime > 0.5f) {
					leechTime = 0;
				}
				return;
			}
		}

		if (leechTime > 0.5f) {
			leechTime = 0;
			var damager = new Damager(player, 0, 0, 0);
			damager.applyDamage(victim, false, maverick.weapon, maverick, (int)ProjIds.MagnaCTail);
		}

		soundTime += Global.spf;
		if (soundTime > 1f) {
			soundTime = 0;
			maverick.playSound("magnacDrain", sendRpc: true);
		}

		if (stateTime > 2f) {
			maverick.changeToIdleOrFall();
		}
	}

	public override void onExit(MaverickState newState) {
		base.onExit(newState);
		victim?.releaseGrab(maverick);
	}
}

public class MagnaCDrainGrabbed : GenericGrabbedState {
	public const float maxGrabTime = 4;
	public MagnaCDrainGrabbed(MagnaCentipede grabber) : base(grabber, maxGrabTime, "_drain") {
		this.grabber = grabber;
		grabTime = maxGrabTime;
	}
}

public class MagnaCCeilingStartState : MaverickState {
	public MagnaCCeilingStartState() : base("gravity_shift") {
		aiAttackCtrl = true;
		exitOnLanding = true;
		airMove = true;
	}

	public override void update() {
		base.update();
		maverick.sprite.frameSpeed = 2;
	}

	public override void onEnter(MaverickState oldState) {
		base.onEnter(oldState);
		maverick.vel.y = 0;
		maverick.reverseGravity();
	}

	public override void onExit(MaverickState newState) {
		base.onExit(newState);
	}
}

public class MagnaCCeilingState : MaverickState {
	public MagnaCCeilingState() : base("drain") {
	}

	public override void update() {
		base.update();

		if (input.isPressed(Control.Jump, player)) {
			maverick.changeToIdleOrFall();
		}
	}
}

public class MagnaCentipedeWeapon : MaverickWeapon {
	public static MagnaCentipedeWeapon netWeapon = new();

	public MagnaCentipedeWeapon(Player? player = null, int controlMode = 0) : base(player, controlMode) {
		index = (int)WeaponIds.MagnaCentipede;
		weaponSlotIndex = 80;
		displayName = "Magna Centipede";
	}

	public override Maverick summonMV(
		Actor owner, Point pos, int xDir, ushort? netId,
		Player? altPlayer = null, bool sendRpc = false,
		MaverickState? overrideState = null, bool addToLevel = true,
		byte[]? extraArgs = null
	) {
		return new MagnaCentipede(
			owner, pos, xDir, netId, altPlayer, sendRpc, overrideState, addToLevel
		);
	}
}