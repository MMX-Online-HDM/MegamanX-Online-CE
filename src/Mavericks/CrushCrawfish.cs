using System;
using System.Collections.Generic;
namespace MMXOnline;

public class CrushCrawfish : Maverick {
	public static Weapon getWeapon() { return new Weapon(WeaponIds.CrushCGeneric, 155); }
	public static Weapon getMeleeWeapon(Player player) {
		return new Weapon(WeaponIds.CrushCGeneric, 155, new Damager(player, 1, 0, 0));
	}
	public Weapon meleeWeapon;

	public CrushCrawfish(
		Actor owner, Point pos, int xDir,
		ushort? netId, Player? altPlayer = null, bool sendRpc = false,
		MaverickState? overrideState = null, bool addToLevel = true
	) : base(
		owner, pos, xDir, netId, altPlayer, overrideState, addToLevel
	) {
		stateCooldowns = new() {
			{ typeof(MShoot), new(45, true) },
			{ typeof(CrushCShootArmState), new(45, true) },
			{ typeof(CrushCDashState), new(30) }
		};

		weapon = getWeapon();
		meleeWeapon = getMeleeWeapon(player);

		awardWeaponId = WeaponIds.SpinningBlade;
		weakWeaponId = WeaponIds.TriadThunder;
		weakMaverickWeaponId = WeaponIds.VoltCatfish;

		cActorId = CActorIds.SigmaCrushCrawfish;
		if (sendRpc) {
			RPC.createActor.sendRpc(this, player, player.character, getSerialExtra());
		}

		gameMavs = GameMavs.X3;
		canSwim = true;
		height = 32;
		subtractTargetDistance = 50;
	}

	[RpcCreateActor(CActorIds.SigmaCrushCrawfish)]
	public static Actor rpcInvoke(ActorRpcParameters arg) {
		return new CrushCrawfish(
			arg.owner, arg.pos, arg.xDir, arg.netId
		);
	}

	//public override void update() {
	//	base.update();
	//}

	public override bool attackCtrl() {
		if (input.isPressed(Control.Shoot, player)) {
			changeState(new CrushCShootArmState());
			return true;
		}
		if (input.isPressed(Control.Special1, player)) {
			changeState(getShootState(false));
			return true;
		}
		if (input.isPressed(Control.Dash, player)) {
			if (input.isHeld(Control.Down, player)) {
				return changeState(new CrushCBackdashState());
			}
			return changeState(new CrushCDashState());
		}
		return base.attackCtrl();
	}

	public override string getMaverickPrefix() {
		return "crushc";
	}

	public override MaverickState[] strikerStates() {
		return [
			new CrushCShootArmState(),
			getShootState(true),
			new CrushCDashState(),
		];
	}

	public override MaverickState[] aiAttackStates() {
		float enemyDist = 300;
		if (target != null) {
			enemyDist = MathF.Abs(target.pos.x - pos.x);
		}
		List<MaverickState> aiStates = [
			getShootState(isAI: true),
			new CrushCDashState()
		];
		if (enemyDist <= 110) {
			aiStates.Add(new CrushCShootArmState());
		}
		return aiStates.ToArray();
	}

	public MaverickState getShootState(bool isAI) {
		var mshoot = new MShoot((Point pos, int xDir) => {
			new CrushCProj(
				pos, xDir, this, player,
				player.getNextActorNetId(), rpc: true
			);
		}, "crushcShoot");
		if (isAI) {
			mshoot.consecutiveData = new MaverickStateConsecutiveData(0, 2, 0.25f);
		}
		return mshoot;
	}

	// Melee IDs for attacks.
	public enum MeleeIds {
		None = -1,
		Grab,
	}

	// This can run on both owners and non-owners. So data used must be in sync.
	public override int getHitboxMeleeId(Collider hitbox) {
		return (int)(sprite.name switch {
			"crushc_grab" or "crushc_dash" => MeleeIds.Grab,
			_ => MeleeIds.None
		});
	}

	// This can be called from a RPC, so make sure there is no character conditionals here.
	public override Projectile? getMeleeProjById(int id, Point pos, bool addToLevel = true) {
		return (MeleeIds)id switch {
			MeleeIds.Grab => new GenericMeleeProj(
				weapon, pos, ProjIds.CrushCGrab, player,
				0, 0, 0, addToLevel: addToLevel
			),
			_ => null
		};
	}

}

public class CrushCProj : Projectile {
	bool once;
	public CrushCProj(
		Point pos, int xDir, Actor owner, Player player, ushort? netId, bool rpc = false
	) : base(
		pos, xDir, owner, "crushc_proj", netId, player
	) {
		weapon = CrushCrawfish.getWeapon();
		damager.damage = 3;
		vel = new Point(200 * xDir, 0);
		projId = (int)ProjIds.CrushCProj;
		maxDistance = 150;
		maxTime = 10;

		if (rpc) {
			rpcCreate(pos, owner, ownerPlayer, netId, xDir);
		}
	}

	public static Projectile rpcInvoke(ProjParameters args) {
		return new CrushCProj(
			args.pos, args.xDir, args.owner, args.player, args.netId
		);
	}

	public override void onHitDamagable(IDamagable damagable) {
		base.onHitDamagable(damagable);
		if (damagable is Character chr && !chr.isSlowImmune()) {
			chr.vel = Point.lerp(chr.vel, Point.zero, Global.spf * 10);
			chr.slowdownTime = 0.25f;
		}
	}

	public override void onHitWall(CollideData other) {
		base.onHitWall(other);
		if (!once) {
			once = true;
			var normal = other?.hitData?.normal;
			if (normal != null) {
				if (normal.Value.x == 0) {
					normal = new Point(-1, 0);
				}
				normal = ((Point)normal).leftNormal();
			} else {
				normal = new Point(0, 1);
				return;
			}
			vel = normal.Value.times(speed);
			if (vel.y > 0) vel = vel.times(-1);
		}
	}
}

public class CrushCArmProj : Projectile {
	public int state = 0;
	float moveDistance2;
	float maxDistance2 = 100;
	public float Speed = 200;
	public int type = 0;
	CrushCrawfish cc;

	public CrushCArmProj(
		Point pos, int xDir, int type, CrushCrawfish cc,
		Actor owner, Player player, ushort? netId, bool rpc = false
	) : base(
		pos, xDir, owner,  getSprite(type), netId, player
	) {
		weapon = CrushCrawfish.getWeapon();
		damager.damage = 4;
		damager.flinch = Global.defFlinch;
		damager.hitCooldown = 60;
		projId = (int)ProjIds.CrushCArmProj;
		this.type = type;
		this.cc = cc;
		setIndestructableProperties();
		// GSU: AAAAAAAAA WHY YOU DON'T WORK
		canBeLocal = false;
		if (rpc) {
			byte[] ccbNetIdBytes = BitConverter.GetBytes(cc.netId ?? 0);
			rpcCreate(
				pos, owner, ownerPlayer, netId, xDir, [(byte)type, ccbNetIdBytes[0], ccbNetIdBytes[1]
			]);
		}
	}
	public static Projectile rpcInvoke(ProjParameters args) {
		ushort ScissorsShrimperId = BitConverter.ToUInt16(args.extraData, 0);
		CrushCrawfish? ScissorsShrimper = Global.level.getActorByNetId(ScissorsShrimperId) as CrushCrawfish;

		return new CrushCArmProj(
		args.pos, args.xDir, args.extraData[0], ScissorsShrimper!, args.owner, args.player, args.netId
		);
	}

	public static string getSprite(int type) {
		return type switch {
			_ => "crushc_proj_claw",
		};
	}

	public override void update() {
		base.update();
		if (!ownedByLocalPlayer) return;

		if (state == 0) {
			if (type == 0) {
				move(new Point(4 * 60 * xDir, 0));
			}
			if (type == 1) {
				move(new Point(200 * xDir, -145));
				byteAngle = -32 * xDir;
			}
			if (type == 2) {
				move(new Point(0, -4 * 60));
				byteAngle = -64 * xDir;
			}
			moveDistance2 += 4 * speedMul;
			if (moveDistance2 > maxDistance2 || (cc.input.isPressed(Control.Shoot, cc.player) && time > 0.25f)) {
				state = 1;
			}
		} else if (state == 1) {
			if (cc == null) {
				if (type == 0) move(new Point(-200 * xDir, 0));
				if (type == 1) move(new Point(-200 * xDir, 145));
				if (type == 2) move(new Point(0, 200));
			} else {
				Point newVel = (cc.getFirstPOIOrDefault() - pos).normalize() * 4 * 60;
				move(newVel);
				if (sprite.name != "crushc_proj_claw") {
					changeSprite("crushc_proj_claw", true);
				}
				float newAngle = newVel.byteAngle;
				if (xDir == 1) {
					newAngle += 128;
				}
				byteAngle = Helpers.lerpBAngle(byteAngle, newAngle, speedMul * 2);
			}

			moveDistance2 += 4 * speedMul;
			if (moveDistance2 >= maxDistance2 * 3 || pos.distanceTo(cc.getFirstPOIOrDefault()) <= 4) {
				state = 2;
				destroySelf();
			}
		}
	}

	public override void onHitWall(CollideData other) {
		base.onHitWall(other);
		if (!ownedByLocalPlayer) return;

		state = 1;
	}
}
public class CrawfishMState : MaverickState {
	public CrushCrawfish scissorsShrimper = null!;

	public CrawfishMState(
		string sprite, string transitionSprite = ""
	) : base(
		sprite, transitionSprite
	) {
	}

	public override void onEnter(MaverickState oldState) {
		base.onEnter(oldState);
		scissorsShrimper = maverick as CrushCrawfish ?? throw new NullReferenceException();
	}
}
public class CrushCShootArmState : CrawfishMState {
	CrushCArmProj? proj;
	public CrushCShootArmState() : base("attack_claw") {
		superArmor = true;
		airMove = true;
		airTurn = false;
		canJump = true;
	}

	public override void update() {
		base.update();
		bool upHeld = input.isHeld(Control.Up, player);
		bool LeftOrRightHeld = input.isHeld(Control.Right, player) || 
							   input.isHeld(Control.Left, player);
		Point? shootPos = maverick.getFirstPOI();
		if (!once && shootPos != null) {
			once = true;
			maverick.playSound("crushcClaw", sendRpc: true);
			if (LeftOrRightHeld && upHeld) {
				ArmProj(1);
			} else if (upHeld) {
				ArmProj(2);
			} else {
				ArmProj(0);
			}
		}

		if (proj != null && proj.destroyed) {
			maverick.changeToIdleOrFall();
		}
	}
	public void ArmProj(int type) {
		Point? shootPos = maverick.getFirstPOI();
		if (shootPos != null) {
			proj = new CrushCArmProj(
				shootPos.Value, maverick.xDir, type, scissorsShrimper,
				scissorsShrimper, player, player.getNextActorNetId(), rpc: true
			);
		}
	}

	public override void onExit(MaverickState newState) {
		base.onExit(newState);
		proj?.destroySelf();
	}
}

public class CrushCDashState : CrawfishMState {
	float dustTime;
	float ftdWaitTime;
	public CrushCDashState() : base("dash", "dash_start") {
		enterSound = "dashX3";
	}

	public override void update() {
		base.update();
		if (inTransition()) return;

		if (ftdWaitTime > 0) {
			tryChangeToIdleOrFall();
			return;
		}

		Helpers.decrementTime(ref dustTime);
		if (dustTime == 0) {
			new Anim(maverick.pos.addxy(-maverick.xDir * 10, 0), "dust", maverick.xDir, null, true);
			dustTime = 0.075f;
		}

		if (!player.ownedByLocalPlayer) return;

		var move = new Point(3.5f * 60 * maverick.xDir, 0);

		var hitGround = Global.level.checkTerrainCollisionOnce(maverick, move.x * Global.spf * 5, 20);
		if (hitGround == null) {
			tryChangeToIdleOrFall();
			return;
		}

		maverick.move(move);

		if (isHoldStateOver(0.25f, 1f, 0.75f, Control.Dash)) {
			tryChangeToIdleOrFall();
			return;
		}
	}

	public void tryChangeToIdleOrFall() {
		if (player.isDefenderFavored) {
			ftdWaitTime += Global.spf;
			if (ftdWaitTime < 0.25f) return;
		}
		maverick.changeToIdleOrFall();
	}

	public override bool trySetGrabVictim(Character grabbed) {
		maverick.changeState(new CrushCGrabState(grabbed));
		return true;
	}
}


public class CrushCBackdashState : CrawfishMState {
	public bool jumped;

	public CrushCBackdashState() : base("backdash") {
	}

	public override void update() {
		base.update();
		if (!jumped) {
			if (maverick.frameIndex <= 1) {
				return;
			}
			maverick.playSound("jumpX3", sendRpc: true);
			jumped = true;
			maverick.vel.y = -2 * 60;
		}
		maverick.moveXY(-4 * maverick.xDir, 0);

		if (maverick.grounded && maverick.vel.y >= 0) {
			maverick.changeToIdleOrFall();
		}
	}
}

public class CrushCGrabState : CrawfishMState {
	Character victim;
	float hurtTime;
	public bool victimWasGrabbedSpriteOnce;
	float timeWaiting;
	public CrushCGrabState(Character grabbedChar) : base("grab_attack") {
		victim = grabbedChar;
	}
	public override void update() {
		base.update();
		if (!victimWasGrabbedSpriteOnce) {
			maverick.frameSpeed = 0;
		} else {
			maverick.frameSpeed = 1;
			if (maverick.frameIndex > 0) {
				Helpers.decrementTime(ref hurtTime);
				if (hurtTime == 0) {
					hurtTime = 0.16666f;
					scissorsShrimper.meleeWeapon.applyDamage(victim, false, maverick, (int)ProjIds.CrushCGrabAttack);
				}
			}
		}

		if (victimWasGrabbedSpriteOnce && !victim.sprite.name.EndsWith("_grabbed")) {
			maverick.changeToIdleOrFall();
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
		}

		if (stateTime > CrushCGrabbed.maxGrabTime) {
			maverick.changeToIdleOrFall();
		}
	}

	public override void onExit(MaverickState newState) {
		base.onExit(newState);
		victim?.releaseGrab(maverick);
	}
}

public class CrushCGrabbed : GenericGrabbedState {
	public const float maxGrabTime = 4;
	public CrushCGrabbed(CrushCrawfish grabber) : base(grabber, maxGrabTime, "grab_attack", maxNotGrabbedTime: 1f) {
	}
}

public class VoltCatfishWeapon : MaverickWeapon {
	public static VoltCatfishWeapon netWeapon = new();

	public VoltCatfishWeapon(Player? player = null, int controlMode = 0) : base(player, controlMode) {
		index = (int)WeaponIds.VoltCatfish;
		weaponSlotIndex = 87;
		displayName = "Volt Catfish";
	}

	public override Maverick summonMV(
		Actor owner, Point pos, int xDir, ushort? netId,
		Player? altPlayer = null, bool sendRpc = false,
		MaverickState? overrideState = null, bool addToLevel = true,
		byte[]? extraArgs = null
	) {
		return new VoltCatfish(
			owner, pos, xDir, netId, altPlayer, sendRpc, overrideState, addToLevel
		);
	}
}

public class CrushCrawfishWeapon : MaverickWeapon {
	public static CrushCrawfishWeapon netWeapon = new();

	public CrushCrawfishWeapon(Player? player = null, int controlMode = 0) : base(player, controlMode) {
		index = (int)WeaponIds.CrushCrawfish;
		weaponSlotIndex = 88;
		displayName = "Crush Crawfish";
	}

	public override Maverick summonMV(
		Actor owner, Point pos, int xDir, ushort? netId,
		Player? altPlayer = null, bool sendRpc = false,
		MaverickState? overrideState = null, bool addToLevel = true,
		byte[]? extraArgs = null
	) {
		return new CrushCrawfish(
			owner, pos, xDir, netId, altPlayer, sendRpc, overrideState, addToLevel
		);
	}
}