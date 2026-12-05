using System;
using System.Collections.Generic;
using SFML.Graphics;

namespace MMXOnline;

public class KaiserSigmaBaseState : CharState {
	public bool canShootBallistics;
	public bool showExhaust;
	public int exhaustMoveDir;
	public KaiserSigma kaiserSigma = null!;

	public KaiserSigmaBaseState(
		string sprite, string transitionSprite = ""
	) : base(
		sprite, transitionSprite: transitionSprite
	) {
	}

	public override void onEnter(CharState oldState) {
		base.onEnter(oldState);
		kaiserSigma = character as KaiserSigma ?? throw new NullReferenceException();
	}
}

public class KaiserSigmaIdleState : KaiserSigmaBaseState {
	public KaiserSigmaIdleState() : base("idle") {
		canShootBallistics = true;
		exitOnAirborne = true;
		normalCtrl = true;
		attackCtrl = true;
	}

	public override void update() {
		base.update();

		// Run.
		if (character.canMove() && player.input.getXDir(player) != 0) {
			character.changeState(new KaiserSigmaWalkState());
			return;
		} else if (player.input.isPressed(Control.Taunt, player)) {
			character.changeState(new KaiserSigmaTauntState());
			return;
		}
	}
}

public class KaiserSigmaWalkState : KaiserSigmaBaseState {
	public int lastSprFrame = -1;

	public KaiserSigmaWalkState() : base("run") {
		canShootBallistics = true;
		exitOnAirborne = true;
		normalCtrl = true;
		attackCtrl = true;
	}

	public override void update() {
		base.update();

		// Stomp!
		if (character.frameIndex == 4 && lastSprFrame != 4) {
			character.playSound("crashX3", sendRpc: true);
			character.shakeCamera(sendRpc: true);
		}
		if (character.frameIndex == 10 && lastSprFrame != 10) {
			character.playSound("crashX3", sendRpc: true);
			character.shakeCamera(sendRpc: true);
		}
		lastSprFrame = character.frameIndex;

		// Input.
		int inputDir = player.input.getXDir(player);
		if (inputDir != 0) {
			if (character.xDir != inputDir) {
				if (character.canTurn()) {
					character.xDir = inputDir;
					character.frameSpeed = 1;
				} else {
					character.frameSpeed = -1;
				}
			} else {
				character.frameSpeed = 1;
			}
			if (character.frameIndex is not 4 and not 10) {
				character.moveXY(character.getRunSpeed() * inputDir, 0);
			}
		} else {
			character.changeState(new KaiserSigmaIdleState(), true);
		}
	}
}

public class KaiserSigmaJumpState : KaiserSigmaBaseState {
	public KaiserSigmaJumpState() : base("jump") {
		canShootBallistics = true;
		exitOnLanding = true;
		canStopJump = true;
		normalCtrl = true;
		attackCtrl = true;
		airMove = true;
	}

	public override void update() {
		base.update();
		if (character.vel.y > 0) {
			character.changeState(character.getFallState());
		}
	}
}


public class KaiserSigmaFallState : KaiserSigmaBaseState {
	public KaiserSigmaFallState() : base("fall") {
		canShootBallistics = true;
		exitOnLanding = true;
		canStopJump = true;
		normalCtrl = true;
		attackCtrl = true;
		airMove = true;
	}
}

public class KaiserSigmaTauntState : KaiserSigmaBaseState {
	public KaiserSigmaTauntState() : base("taunt") {
		if (!Global.level.gameMode.isOver) {
			normalCtrl = false;
			attackCtrl = false;
			exitOnAirborne = false;
		}
	}

	public override void update() {
		base.update();

		if (normalCtrl && character.isAnimOver()) {
			kaiserSigma.changeToIdleOrFall();
		}
	}
}

public class KaiserSigmaHoverState : KaiserSigmaBaseState {
	public KaiserSigmaHoverState() : base("hover") {
		canShootBallistics = true;
		useGravity = false;
		normalCtrl = true;
		attackCtrl = true;
		showExhaust = true;
	}

	public override void update() {
		base.update();

		if (player.input.isPressed(Control.Jump, player) || kaiserSigma.hoverWp.ammo <= 0) {
			character.changeState(new KaiserSigmaFallState(), true);
			return;
		}

		Point moveAmount = player.input.getInputDir(player).times(75); // 1.25
		moveAmount.y *= 0.5f;

		if (moveAmount.y < 0) {
			kaiserSigma.hoverWp.addAmmo(-2 * Global.speedMul, player);
		} else {
			kaiserSigma.hoverWp.addAmmo(-Global.speedMul, player);
		}
		if (kaiserSigma.hoverWp.ammo <= 0) {
			moveAmount.y = 0;
		}

		exhaustMoveDir = 0;
		if (!moveAmount.isZero()) {
			if (moveAmount.y > 0 && kaiserSigma.grounded) {
				kaiserSigma.changeToIdleOrFall();
				kaiserSigma.jumpCooldown = kaiserSigma.maxJumpCooldown;
				character.playSound("crashX3", sendRpc: true);
				character.shakeCamera(sendRpc: true);
				return;
			}
			character.move(new Point(moveAmount.x, moveAmount.y));
			if (moveAmount.x != 0) {
				exhaustMoveDir = Math.Sign(moveAmount.x);
				if (character.canTurn()) {
					character.xDir = exhaustMoveDir;
				}
			}
		}
	}

	public override void onEnter(CharState oldState) {
		base.onEnter(oldState);
		character.stopMoving();
	}
	public override void onExit(CharState? newState) {
		base.onExit(newState);
		kaiserSigma.hoverCooldown = 45;
	}
}

public class KaiserVirusState : CharState {
	public Anim? kaiserShell;
	public Anim? relocatedKaiserShell;
	public Anim? viralSigmaHeadReturn;

	public bool isLerpingBack;
	Point kaiserSigmaDestPos;
	public bool startAnimOver;
	public bool isRelocating;
	public int origXDir;

	public KaiserSigma kaiserSigma = null!;

	public KaiserVirusState() : base("virus") {
		useGravity = false;
	}

	public void lerpBack(Point destPos, bool isRelocating) {
		if (!isLerpingBack) {
			this.isRelocating = isRelocating;
			isLerpingBack = true;
			character.changeSpriteFromName("virus_return", true);
			kaiserSigmaDestPos = destPos;
			if (!isRelocating) {
				character.xDir = origXDir;
			}
		}
	}

	public override void update() {
		base.update();

		stateTime += Global.spf;
		character.stopMovingS();

		if (!startAnimOver) {
			character.xScale += Global.spf * 2.5f;
			character.yScale = character.xScale;
			if (character.xScale > 1) {
				startAnimOver = true;
				character.xScale = 1;
				character.yScale = 1;
			}
			return;
		}

		if (player.input.isPressed(Control.Dash, player)) {
			//lerpBack(kaiserShell.pos, false);
		}

		if (isLerpingBack) {
			if (viralSigmaHeadReturn == null) {
				viralSigmaHeadReturn = new Anim(
					character.pos, "kaisersigma_virus_return",
					character.xDir, player.getNextActorNetId(), false, sendRpc: true
				) {
					zIndex = character.zIndex
				};
				character.visible = false;
				character.changePos(kaiserSigmaDestPos);
				kaiserSigma.isVirus = false;
				character.changeSpriteFromName("idle", true);
			}

			// Note: Code to shrink is in Anim.cs
			if (isRelocating && relocatedKaiserShell == null) {
				relocatedKaiserShell = new Anim(
					kaiserSigmaDestPos, "kaisersigma_empty",
					character.xDir, player.getNextActorNetId(),
					false, sendRpc: true, fadeIn: true
				);
			}

			Point lerpDestPos = kaiserSigmaDestPos.addxy(12 * character.xDir, -94);
			viralSigmaHeadReturn.changePos(Point.lerp(viralSigmaHeadReturn.pos, lerpDestPos, Global.spf * 10));
			if (viralSigmaHeadReturn.pos.distanceTo(lerpDestPos) < 10 && viralSigmaHeadReturn.xScale == 0) {
				kaiserSigma.grounded = true;
				character.canBeGrounded = true;
				kaiserSigma.changeToIdleOrFall();

				character.destroyMusicSource();
				character.addMusicSource("kaiserSigma", character.getCenterPos(), true);
				RPC.actorToggle.sendRpc(character.netId, RPCActorToggleType.AddKaiserSigmaMusicSource);

				character.xScale = 1;
				character.yScale = 1;
			}
			return;
		}

		Point moveAmount = player.input.getInputDir(player).times(100);
		character.move(moveAmount);
		character.turnToInput(player.input, player);

		clampViralSigmaPos();

		bool canSpawnAtPos = KaiserSigma.canKaiserSpawn(kaiserSigma, out Point spawnPoint);
		if (player.input.isPressed(Control.Shoot, player) || player.input.isPressed(Control.Dash, player)) {
			if (canSpawnAtPos) {
				lerpBack(spawnPoint, true);
				return;
			}
		}

		if (!canSpawnAtPos) {
			Point redXPos = character.getCenterPos();
			DrawWrappers.DrawLine(
				redXPos.x - 10, redXPos.y - 10,
				redXPos.x + 10, redXPos.y + 10,
				Color.Red, 2, ZIndex.HUD
			);
			DrawWrappers.DrawLine(
				redXPos.x - 10, redXPos.y + 10,
				redXPos.x + 10, redXPos.y - 10,
				Color.Red, 2, ZIndex.HUD
			);
		}
	}

	public override void onEnter(CharState oldState) {
		base.onEnter(oldState);
		if (oldState is not InRideArmor) {
			kaiserShell = new Anim(
				character.pos, "kaisersigma_empty_fadeout",
				character.xDir, player.getNextActorNetId(),
				false, sendRpc: true) { zIndex = character.zIndex - 10 }
			;
			character.changePos(character.pos.addxy(12 * character.xDir, -94));
			character.xScale = 0;
			character.yScale = 0;
		}
		origXDir = character.xDir;
	
		RPC.actorToggle.sendRpc(character.netId, RPCActorToggleType.AddKaiserViralSigmaMusicSource);
		character.destroyMusicSource();
		//character.addMusicSource("demo_X3", character.getCenterPos(), true, loop: false);
		character.stopMovingS();

		kaiserSigma = character as KaiserSigma ?? throw new NullReferenceException();
		if (kaiserSigma.beamState == 2) {
			kaiserSigma.beamState = 3;
		}
		kaiserSigma.isVirus = true;
		character.grounded = false;
		character.canBeGrounded = false;
	}

	public override void onExit(CharState? newState) {
		base.onExit(newState);
		character.visible = true;
		if (newState is Die && kaiserShell != null && !kaiserShell.destroyed) {
			Point effectPos = kaiserShell.pos.addxy(0, -55);
			ExplodeDieEffect ede = new(
				player, effectPos, effectPos, "empty",
				1, character.zIndex, false, 60, 3, false
			);
			Global.level.addEffect(ede);
			Anim anim = new Anim(
				kaiserShell.pos, kaiserShell.sprite.name, kaiserShell.xDir,
				player.getNextActorNetId(), false, sendRpc: true
			);
			anim.ttl = 3;
			anim.blink = true;
		}
		kaiserShell?.destroySelf();
		relocatedKaiserShell?.destroySelf();
		viralSigmaHeadReturn?.destroySelf();
	}
}

public class KaiserBeamWeapon : Weapon {
	public static KaiserBeamWeapon netWeapon = new();
	public KaiserBeamWeapon() : base() {
		weaponSlotIndex = 116;
		index = (int)WeaponIds.Sigma3KaiserBeam;
		killFeedIndex = 166;
	}
}

public class KaiserSigmaBeamProj : Projectile {
	public float beamAngle;
	public float beamWidth;
	const float beamLen = 150;
	const float maxBeamTime = 2;
	public bool isUp;

	public KaiserSigmaBeamProj(
		Point pos, int xDir, bool isUp, Actor owner, ushort? netId,
		bool sendRpc = false, Player? altPlayer = null
	) : base(
		pos, xDir, owner, "empty", netId, altPlayer
	) {
		weapon = KaiserBeamWeapon.netWeapon;
		damager.damage = 1;
		damager.hitCooldown = 15;
		damager.flinch = Global.miniFlinch;
		projId = (int)ProjIds.Sigma3KaiserBeam;
		setIndestructableProperties();
		this.isUp = isUp;

		if (xDir == 1 && !isUp) beamAngle = 45;
		if (xDir == -1 && !isUp) beamAngle = 135;
		if (xDir == -1 && isUp) beamAngle = 225;
		if (xDir == 1 && isUp) beamAngle = 315;

		if (sendRpc) {
			rpcCreate(pos, owner, ownerPlayer, netId, xDir, (byte)(isUp ? 1 : 0));
		}
	}
	public static Projectile rpcInvoke(ProjParameters args) {
		return new KaiserSigmaBeamProj(
			args.pos, args.xDir, args.extraData[0] == 1, args.owner, args.netId, altPlayer: args.player
		);
	}

	public override void update() {
		base.update();

		if (globalCollider == null) {
			globalCollider = new Collider(getPoints(), true, null, false, false, 0, new Point(0, 0));
		} else {
			changeGlobalCollider(getPoints());
		}

		if (ownerActor != null) {
			moveXY(ownerActor.deltaPos.x, ownerActor.deltaPos.y);
			if (ownerActor.xDir != xDir) {
				xDir = ownerActor.xDir;
				if (xDir == 1 && !isUp) beamAngle = 45;
				if (xDir == -1 && !isUp) beamAngle = 135;
				if (xDir == -1 && isUp) beamAngle = 225;
				if (xDir == 1 && isUp) beamAngle = 315;
			}
			string poiName = isUp ? "laserU" :"laserD";
			Point? shootPos = ownerActor.getFirstPOI(poiName);
		
			if (shootPos != null) {
				changePos(shootPos.Value);
			}
		}

		if (time < 1) {
			beamWidth += Global.spf * 20;
		} else if (time >= 1 && time < 1 + maxBeamTime) {
			beamWidth = 20;
			if (owner.input.isPressed(Control.Shoot, owner)) {
				time = 1 + maxBeamTime;
			}
		} else if (time >= 1 + maxBeamTime && time < 2 + maxBeamTime) {
			beamWidth -= Global.spf * 20;
		} else if (time >= 2 + maxBeamTime) {
			destroySelf();
		}
	}

	public List<Point> getPoints() {
		float ang1 = beamAngle - beamWidth;
		float ang2 = beamAngle + beamWidth;
		Point pos1 = new Point(beamLen * Helpers.cosd(ang1), beamLen * Helpers.sind(ang1));
		Point pos2 = new Point(beamLen * Helpers.cosd(ang2), beamLen * Helpers.sind(ang2));

		List<Point> points = new List<Point> {
			pos,
			pos.add(pos1),
			pos.add(pos2),
		};
		return points;
	}

	public override void render(float x, float y) {
		base.render(x, y);
		Color color = new Color(132, 132, 231);
		DrawWrappers.DrawPolygon(getPoints(), color, true, ZIndex.Character);
	}
}

public class KaiserMissileWeapon : Weapon {
	public static KaiserMissileWeapon netWeapon = new();
	public KaiserMissileWeapon() : base() {
		weaponSlotIndex = 114;
		index = (int)WeaponIds.Sigma3KaiserMissile;
		killFeedIndex = 164;
	}
}

public class KaiserSigmaMissileProj : Projectile {
	public Actor? target;
	public float smokeTime = 0;
	public float maxSpeed = 150;
	public float health = 2;
	public KaiserSigmaMissileProj(
		Point pos, int xDir, Actor owner, Player player, ushort? netId, bool rpc = false
	) : base(
		pos, xDir, owner, "kaisersigma_missile", netId, player
	) {
		weapon = KaiserMissileWeapon.netWeapon;
		damager.damage = 2;
		damager.flinch = Global.defFlinch;
		projId = (int)ProjIds.Sigma3KaiserMissile;
		maxTime = 2f;
		fadeOnAutoDestroy = true;
		reflectableFBurner = true;
		netcodeOverride = NetcodeModel.FavorDefender;

		fadeSprite = "explosion";
		fadeSound = "explosion";
		angle = 270;

		if (rpc) {
			rpcCreate(pos, owner, ownerPlayer, netId, xDir);
		}
	}
	public static Projectile rpcInvoke(ProjParameters args) {
		return new KaiserSigmaMissileProj(
			args.pos, args.xDir, args.owner, args.player, args.netId
		);
	}
	public void reflect(float reflectAngle) {
		angle = reflectAngle;
		target = null;
	}

	public override void preUpdate() {
		base.preUpdate();
		updateProjectileCooldown();
	}

	public override void update() {
		base.update();

		if (ownedByLocalPlayer) {
			if (target != null) {
				if (!Global.level.gameObjects.Contains(target)) {
					target = null;
				}
			}

			if (target != null) {
				if (time < 3f) {
					Point dTo = pos.directionTo(target.getCenterPos()).normalize();
					float destAngle = MathF.Atan2(dTo.y, dTo.x) * 180 / MathF.PI;
					destAngle = Helpers.to360(destAngle);
					angle = Helpers.lerpAngle(angle, destAngle, Global.spf * 3);
				}
			}
			if (time >= 0.1 && target == null) {
				target = Global.level.getClosestTarget(
					pos, damager.owner.alliance, false, aMaxDist: 224
				);
			}

			if (angleSet) {
				forceNetUpdateNextFrame = true;
				vel.x = Helpers.cosd(angle) * maxSpeed;
				vel.y = Helpers.sind(angle) * maxSpeed;
			}

		}

		smokeTime += Global.spf;
		if (smokeTime > 0.2) {
			smokeTime = 0;
			new Anim(pos, "torpedo_smoke", 1, null, true);
		}
	}

	public void applyDamage(Player owner, int? weaponIndex, float damage, int? projId) {
		health -= damage;
		if (health <= 0) {
			destroySelf();
		}
	}
	public bool canBeDamaged(int damagerAlliance, int? damagerPlayerId, int? projId) {
		return damager.owner.alliance != damagerAlliance;
	}
}

public class KaiserMineWeapon : Weapon {
	public static KaiserMineWeapon netWeapon = new();
	public KaiserMineWeapon() : base() {
		weaponSlotIndex = 115;
		index = (int)WeaponIds.Sigma3KaiserMine;
		killFeedIndex = 165;
	}
}

public class KaiserSigmaMineProj : Projectile, IDamagable {
	bool firstHit;
	float hitWallCooldown;
	float health = 3;
	int type;
	bool startWall;
	public KaiserSigmaMineProj(
		Point pos, int xDir, int type, Actor owner, ushort? netId,
		bool sendRpc = false, Player? altPlayer = null
	) : base(
		pos, xDir, owner, "kaisersigma_mine", netId, altPlayer
	) {
		weapon = KaiserMineWeapon.netWeapon;
		damager.damage = 4;
		damager.hitCooldown = 15;
		damager.flinch = Global.defFlinch;
		vel = new Point(100 * xDir, 0);
		projId = (int)ProjIds.Sigma3KaiserMine;
		maxTime = 4f;
		this.type = type;
		fadeOnAutoDestroy = true;
		fadeSprite = "explosion";
		fadeSound = "explosionX3";
		netcodeOverride = NetcodeModel.FavorDefender;
		if (type == 1) {
			vel = new Point(100 * xDir, 100);
		}

		if (sendRpc) {
			rpcCreate(pos, owner, ownerPlayer, netId, xDir, (byte)type);
		}
	}
	public static Projectile rpcInvoke(ProjParameters args) {
		return new KaiserSigmaMineProj(
			args.pos, args.xDir, args.extraData[0], args.owner, args.netId, altPlayer: args.player
		);
	}

	public override void onStart() {
		base.onStart();
		if (Global.level.checkCollisionShape(collider?.shape, null) != null) {
			startWall = true;
		}
	}

	public override void preUpdate() {
		base.preUpdate();
		updateProjectileCooldown();
	}

	public override void update() {
		base.update();
		Helpers.decrementTime(ref hitWallCooldown);
		if (startWall) {
			if (Global.level.checkCollisionShape(collider?.shape, null) == null) {
				startWall = false;
			}
		}
	}

	public override void onHitWall(CollideData other) {
		base.onHitWall(other);
		if (!ownedByLocalPlayer) return;
		if (hitWallCooldown > 0) return;
		if (startWall) return;

		bool didHit = false;
		if (!firstHit && type == 0) {
			firstHit = true;
			vel.x *= -1;
			vel.y = -100;
			vel = vel.normalize().times(100);
			didHit = true;
		} else if (other.isSideWallHit()) {
			vel.x *= -1;
			vel = vel.normalize().times(100);
			didHit = true;
		} else if (other.isCeilingHit() || other.isGroundHit()) {
			vel.y *= -1;
			vel = vel.normalize().times(100);
			didHit = true;
		}
		if (didHit) {
			playSound("gbeetleProjBounce", sendRpc: true);
			hitWallCooldown = 0.1f;
		}
	}

	public void applyDamage(float damage, Player? owner, Actor? actor, int? weaponIndex, int? projId) {
		health -= damage;
		if (health <= 0) {
			destroySelf();
		}
	}
	public bool canBeDamaged(int damagerAlliance, int? damagerPlayerId, int? projId) {
		return damager.owner.alliance != damagerAlliance;
	}
}

public class KaiserStompWeapon : Weapon {
	public KaiserStompWeapon(Player player) : base() {
		index = (int)WeaponIds.Sigma3KaiserStomp;
		killFeedIndex = 163;
		damager = new Damager(player, 12, Global.defFlinch, 1);
	}
}

public class KaiserSigmaRevive : CharState {
	int state = 0;
	public ExplodeDieEffect? explodeDieEffect;
	public Point spawnPoint;
	public KaiserSigmaRevive(ExplodeDieEffect? explodeDieEffect) : base("enter") {
		this.explodeDieEffect = explodeDieEffect;
	}

	float alphaTime;
	public override void update() {
		base.update();

		if (state == 0) {
			if (explodeDieEffect == null || explodeDieEffect.destroyed) {
				state = 1;
				character.addMusicSource("kaiserSigma", character.pos, true);
				RPC.actorToggle.sendRpc(character.netId, RPCActorToggleType.AddKaiserSigmaMusicSource);
				character.visible = true;
				character.changePos(spawnPoint);
			}
		} else if (state == 1) {
			alphaTime += Global.spf;
			if (alphaTime >= 0.2) character.alpha = 0.2f;
			if (alphaTime >= 0.4) character.alpha = 0.4f;
			if (alphaTime >= 0.6) character.alpha = 0.6f;
			if (alphaTime >= 0.8) character.alpha = 0.8f;
			if (alphaTime >= 1) character.alpha = 1f;
			if (character.alpha >= 1) {
				character.alpha = 1;
				character.frameSpeed = 1;
				state = 2;
			}
		} else if (state == 2) {
			if (Global.debug && player.input.isPressed(Control.Special1, player)) {
				character.frameIndex = character.sprite.totalFrameNum - 1;
			}

			if (character.isAnimOver()) {
				state = 3;
			}
		} else if (state == 3) {
			if (stateTime > 0.5f) {
				character.health = 1;
				character.addHealth(character.maxHealth);
				state = 4;
			}
		} else if (state == 4) {
			if (Global.debug && player.input.isPressed(Control.Special1, player)) {
				character.health = character.maxHealth;
			}

			if (character.health >= character.maxHealth) {
				character.invulnTime = 0.5f;
				character.useGravity = true;
				character.stopMovingS();
				character.changeState(new KaiserSigmaIdleState(), true);
			}
		}
	}

	public override void onEnter(CharState oldState) {
		base.onEnter(oldState);
		spawnPoint = character.pos;
		character.syncScale = true;
		character.frameIndex = 0;
		character.frameSpeed = 0;
		//character.immuneToKnockback = true;
		character.alpha = 0;
		KaiserSigma kaiserSigma = (character as KaiserSigma)!;
	}
}
