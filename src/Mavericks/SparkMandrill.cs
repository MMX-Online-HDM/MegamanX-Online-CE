using System;
using System.Collections.Generic;

namespace MMXOnline;

public class SparkMandrill : Maverick {
	public SparkMPunchWeapon punchWeapon = new();
	public SparkMSparkWeapon sparkWeapon = new();
	public SparkMStompWeapon stompWeapon = new();
	public static Weapon netWeapon = new Weapon(WeaponIds.SparkMGeneric, 94);

	public SparkMandrill(
		Actor owner, Point pos, int xDir,
		ushort? netId, Player? altPlayer = null, bool sendRpc = false,
		MaverickState? overrideState = null, bool addToLevel = true
	) : base(
		owner, pos, xDir, netId, altPlayer, overrideState, addToLevel
	) {
		stateCooldowns = new() {
			{ typeof(SparkMPunchState), new(30, true, true) },
			{ typeof(SparkMDashPunchState), new(45, false, true) },
		};
		spriteToCollider["dash_punch"] = getDashCollider();

		weapon = new Weapon(WeaponIds.SparkMGeneric, 94);

		awardWeaponId = WeaponIds.ElectricSpark;
		weakWeaponId = WeaponIds.ShotgunIce;
		weakMaverickWeaponId = WeaponIds.ChillPenguin;

		cActorId = CActorIds.SigmaSparkMandrill;
		if (sendRpc) {
			RPC.createActor.sendRpc(this, player, player.character, getSerialExtra());
		}

		usesAmmo = true;
		canHealAmmo = true;
		ammo = 10;
		maxAmmo = 10;
		ammoRoundDown = true;
		barIndexes = (55, 44);

		armorClass = ArmorClass.Heavy;
		canStomp = true;
		subtractTargetDistance = 70;
	}

	[RpcCreateActor(CActorIds.SigmaSparkMandrill)]
	public static Actor rpcInvoke(ActorRpcParameters arg) {
		return new SparkMandrill(
			arg.owner, arg.pos, arg.xDir, arg.netId
		);
	}

	public override void update() {
		base.update();
		rechargeAmmo(5);
	}

	public override bool attackCtrl() {
		if (input.isPressed(Control.Dash, player)) {
			if (changeState(new SparkMDashPunchState())) return true;
		}
		if (shootPressed()) {
			if (changeState(new SparkMPunchState())) return true;
		}
		if (specialPressed() && grounded) {
			if (ammo >= maxAmmo) {
				deductAmmo(maxAmmo);
				changeState(getShootState());
				return true;
			}
		}
		if (!grounded && input.isHeld(Control.Up, player)) {
			CollideData? hit = Global.level.checkTerrainCollisionOnce(this, 0, -28);
			if (vel.y < 0 && hit?.gameObject is Wall) {
				changeState(new SparkMClimbState(hit.getHitPointSafe()));
			}
		}
		return base.attackCtrl();
	}

	public override string getMaverickPrefix() {
		return "sparkm";
	}

	public MaverickState getShootState() {
		return new MShoot((Point pos, int xDir) => {
			shakeCamera(sendRpc: true);
			new TriadThunderProjCharged(pos, xDir, 1, this, player, player.getNextActorNetId(), rpc: true);
			new TriadThunderProjCharged(pos, -xDir, 1, this, player, player.getNextActorNetId(), rpc: true);
		}, "sparkmSparkX1");
	}

	public override MaverickState[] strikerStates() {
		return [
			getShootState(),
			new SparkMPunchState(),
			new SparkMDashPunchState()
		];
	}

	public override MaverickState[] aiAttackStates() {
		float enemyDist = 300;
		if (target != null) {
			enemyDist = MathF.Abs(target.pos.x - pos.x);
		}
		List<MaverickState> aiStates = [
			new SparkMDashPunchState(),
			getShootState(),
		];
		if (enemyDist <= 60) {
			aiStates.Add(new SparkMPunchState());
		}
		return aiStates.ToArray();
	}

	// Melee IDs for attacks.
	public enum MeleeIds {
		None = -1,
		Punch,
		DashPunch,
		Shoot,
		Fall,	
	}

	// This can run on both owners and non-owners. So data used must be in sync.
	public override int getHitboxMeleeId(Collider hitbox) {
		return (int)(sprite.name switch {
			"sparkm_punch" => MeleeIds.Punch,
			"sparkm_dash_punch" => MeleeIds.DashPunch,
			"sparkm_shoot" => MeleeIds.Shoot,
			"sparkm_fall" => MeleeIds.Fall,
			_ => MeleeIds.None
		});
	}

	// This can be called from a RPC, so make sure there is no character conditionals here.
	public override Projectile? getMeleeProjById(int id, Point pos, bool addToLevel = true) {
		return (MeleeIds)id switch {
			MeleeIds.Punch => new GenericMeleeProj(
				punchWeapon, pos, ProjIds.SparkMPunch, player,
				4, Global.defFlinch, 45, addToLevel: addToLevel
			),
			MeleeIds.DashPunch => new GenericMeleeProj(
				punchWeapon, pos, ProjIds.SparkMPunch, player,
				4, Global.defFlinch, 45, addToLevel: addToLevel
			),
			MeleeIds.Shoot => new GenericMeleeProj(
				sparkWeapon, pos, ProjIds.SparkMSpark, player,
				4, Global.defFlinch, addToLevel: addToLevel
			),
			MeleeIds.Fall => new GenericMeleeProj(
				stompWeapon, pos, ProjIds.SparkMStomp, player,
				2, Global.defFlinch, addToLevel: addToLevel
			),
			_ => null
		};
	}
	public override void updateProjFromHitbox(Projectile proj) {
		if (proj.projId == (int)ProjIds.SparkMStomp) {
			float damage = Helpers.clamp(MathF.Floor(deltaPos.y * 0.9f), 1, 4);
			proj.damager.damage = damage;
		}
	}

}

#region weapons
public class SparkMSparkWeapon : Weapon {
	public SparkMSparkWeapon() {
		index = (int)WeaponIds.SparkMSpark;
		killFeedIndex = 94;
	}
}

public class SparkMStompWeapon : Weapon {
	public SparkMStompWeapon() {
		index = (int)WeaponIds.SparkMStomp;
		killFeedIndex = 94;
	}
}

public class SparkMPunchWeapon : Weapon {
	public SparkMPunchWeapon() {
		index = (int)WeaponIds.SparkMPunch;
		killFeedIndex = 94;
	}
}
#endregion

#region states
public class SparkMPunchState : MaverickState {
	public float dustTime;
	public bool soundPlayed;

	public SparkMPunchState() : base("punch") {
	}

	public override void update() {
		base.update();

		if (maverick.frameIndex >= 1 && !soundPlayed) {
			maverick.playSound("punch2", sendRpc: true);
			soundPlayed = true;
		}

		if (maverick.isAnimOver()) {
			maverick.changeToIdleOrFall();
		}
	}
}

public class SparkMDashPunchState : MaverickState {
	public float dustTime;
	public SparkMDashPunchState() : base("dash_punch") {
		enterSound = "dash";
	}

	public override void update() {
		base.update();

		var move = new Point(250 * maverick.xDir, 0);

		var hitWall = Global.level.checkTerrainCollisionOnce(maverick, move.x * Global.spf * 2, -5);
		if (hitWall?.isSideWallHit() == true) {
			maverick.playSound("crash", sendRpc: true);
			maverick.shakeCamera(sendRpc: true);
			maverick.changeToIdleOrFall();
			return;
		}

		maverick.move(move);

		if (stateTime > 0.6) {
			maverick.changeToIdleOrFall();
			return;
		}

		dustTime += Global.spf;
		if (dustTime > 0.1) {
			dustTime = 0;
			if (maverick.grounded) {
				new Anim(
					maverick.pos.addxy(0, -4),
					"dust", maverick.xDir, player.getNextActorNetId(),
					true, sendRpc: true
				);
			}
		}
	}
}

public class SparkMClimbState : MaverickState {
	Point hitPoint;
	float climbSpeed = 100;
	public SparkMClimbState(Point hitPoint) : base("climb") {
		this.hitPoint = hitPoint;
		attackCtrl = true;
		aiAttackCtrl = true;
		canBeCanceled = false;
	}

	public override void update() {
		base.update();

		if (input.isPressed(Control.Jump, player) || input.isPressed(Control.Down, player)) {
			maverick.changeState(new MFall());
			return;
		}

		bool leftHeld = input.isHeld(Control.Left, player);
		bool rightHeld = input.isHeld(Control.Right, player);

		Point moveAmount = new Point();
		if (leftHeld) {
			maverick.xDir = -1;
			moveAmount.x = -climbSpeed * Global.spf;
		} else if (rightHeld) {
			maverick.xDir = 1;
			moveAmount.x = climbSpeed * Global.spf;
		}

		if (moveAmount.x != 0) {
			maverick.move(moveAmount, useDeltaTime: false);

			// Get amount to snap up to ceiling
			Point origin = maverick.pos.addxy(0, 0);
			Point dest = origin.addxy(0, -maverick.height - 5);
			var ceiling = Global.level.raycast(origin, dest, new List<Type> { typeof(Wall) });
			if (ceiling?.gameObject is Wall wall && !wall.topWall) {
				float newY = ceiling.getHitPointSafe().y + maverick.height;
				if (MathF.Abs(newY - maverick.pos.y) > 1) {
					maverick.changePos(new Point(maverick.pos.x, newY));
				}
			} else {
				maverick.changeState(new MFall());
				return;
			}

			maverick.frameSpeed = 1;
		} else {
			maverick.frameSpeed = 0;
			maverick.frameIndex = 0;
		}
	}

	public override void onEnter(MaverickState oldState) {
		base.onEnter(oldState);
		maverick.useGravity = false;
		maverick.stopMovingS();
		maverick.changePos(new Point(maverick.pos.x, hitPoint.y + maverick.height));
	}

	public override void onExit(MaverickState newState) {
		base.onExit(newState);
		maverick.useGravity = true;
	}
}

public class SparkMFrozenState : MaverickState {
	public SparkMFrozenState() : base("freeze") {
		aiAttackCtrl = true;
		canBeCanceled = false;
	}

	public override void update() {
		base.update();

		if (maverick.frameIndex >= 1 && !once) {
			once = true;
			maverick.breakFreeze(player, maverick.getCenterPos(), sendRpc: true);
		}

		if (maverick.isAnimOver()) {
			maverick.changeToIdleOrFall();
		}
	}

	public override void onEnter(MaverickState oldState) {
		base.onEnter(oldState);
		maverick.stopMoving();
	}
}
#endregion

public class SparkMandrillWeapon : MaverickWeapon {
	public static SparkMandrillWeapon netWeapon = new();

	public SparkMandrillWeapon(Player? player = null, int controlMode = 0) : base(player, controlMode) {
		index = (int)WeaponIds.SparkMandrill;
		weaponSlotIndex = 67;
		displayName = "Spark Mandrill";
	}
	
	public override Maverick summonMV(
		Actor owner, Point pos, int xDir, ushort? netId,
		Player? altPlayer = null, bool sendRpc = false,
		MaverickState? overrideState = null, bool addToLevel = true,
		byte[]? extraArgs = null
	) {
		return new SparkMandrill(
			owner, pos, xDir, netId, altPlayer, sendRpc, overrideState, addToLevel
		);
	}
}
