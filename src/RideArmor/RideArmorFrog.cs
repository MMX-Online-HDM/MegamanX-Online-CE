using System;
using System.Collections.Generic;

namespace MMXOnline;

public class RArmorFrog : RideArmor {
	public float groundPoundCooldown;
	public float missileCooldown;
	public int consecutiveJump;
	public float consecutiveJumpTime;
	public RaFrogSwimModule swimModule = new();

	public RArmorFrog(
		Point pos, Player owner, bool isPlatform, ushort? netId,
		byte? neutralId = null, bool sendRpc = true, bool addToLevel = true
	) : base(
		pos, owner, isPlatform, netId, neutralId, sendRpc, addToLevel
	) {
		raNum = RaNumIds.Frog;
		cActorId = CActorIds.RideArmorFrog;
		maxHealth = 24;

		if (sendRpc) {
			RPC.createActor.sendRpc(this, this.owner, null, getSerialExtra());
		}
		spriteFrameToSounds["ra_frog_run/4"] = "ridewalk2X3";
		spriteFrameToSounds["ra_frog_run/9"] = "ridewalkX3";
	}

	public override string getSprite(string spriteName) => $"ra_frog_{spriteName}";
	public override bool canMove() => base.canMove();
	public override RideArmorState getIdleState(string tspr = "") => new RAFrogIdle(tspr);
	public override RideArmorState getWalkState() => new RAFrogIdle();
	public override RideArmorState getLandState() => new RAFrogLand();

	[RpcCreateActor(CActorIds.RideArmorFrog)]
	public static Actor rpcInvoke(ActorRpcParameters arg) {
		return new RArmorFrog(
			arg.pos, arg.player, arg.extraData[1] == 1,
			arg.netId, arg.extraData[0]
		);
	}

	[CreateLocalActor("ride_armor_f")]
	public static Actor localInvoke(ActorLocalParameters arg, bool sendRpc) {
		return new RArmorFrog(
			arg.pos, arg.player, arg.extraData[0] == 1,
			arg.netId, arg.neutralId, sendRpc
		);
	}

	public override void preUpdate() {
		base.preUpdate();
		if (!ownedByLocalPlayer) { return; }
		Helpers.decrementFrames(ref groundPoundCooldown);
		Helpers.decrementFrames(ref missileCooldown);
	}

	public override void update() {
		base.update();
		if (!ownedByLocalPlayer) { return; }
		swimModule.update(this);
		if (consecutiveJumpTime > 0 && grounded) {
			Helpers.decrementFrames(ref consecutiveJumpTime);
			if (consecutiveJumpTime <= 0) {
				consecutiveJumpTime = 0;
				consecutiveJump = 0;
			}
		}
	}

	public void addJump() {
		consecutiveJumpTime = 20;
		consecutiveJump++;
		if (consecutiveJump >= 3) {
			consecutiveJump = 0;
		}
	}

	
	public override bool normalCtrl() {
		if (grounded) {
			if (canJump() && input.isHeld(Control.Jump, player)) {
				vel.y = -getJumpSpeed();
				isDashing = (
					isDashing || player.input.isHeld(Control.Dash, player) ||
					player.dashPressed(out _) && canDash()
				);
				playSound(
					consecutiveJump switch {
						0 => "frogjumpX3",
						1 => "frogjump2X3",
						_ => "frogjump3X3"
					},
					sendRpc: true
				);
				changeState(getJumpState());
				addJump();
				return true;
			}
			if (input.isPressed(Control.Taunt, player)) {
				changeState(getTauntState());
				return true;
			}
		}
		return false;
	}

	public override bool attackCtrl() {
		bool shootPressed = input.isPressed(Control.Shoot, player);
		int iyDir =  input.getYDir(player);

		if (shootPressed && !grounded && iyDir == 1) {
			if (groundPoundCooldown <= 0) {
				changeState(new RAFrogGroundPoundStart());
				return true;
			}
			return false;
		}

		if (input.isPressed(Control.Shoot, player) && missileCooldown <= 0) {
			changeState(new RAFrogShoot());
			return true;
		}
		return false;
	}

	public void shoot() {
		new TorpedoProjMech(
			pos.addxy(0, -35), xDir, this, player.getNextActorNetId(), sendRpc: true
		);
		new TorpedoProjMech(
			pos.addxy(30 * xDir, -35), xDir, this, player.getNextActorNetId(), sendRpc: true
		);
		missileCooldown = 60;
		playSound("frogShootX3", forcePlay: false, sendRpc: true);
	}

	public override float getJumpSpeed() {
		// Scale here is based on square root.
		return Physics.JumpSpeed * consecutiveJump switch {
			0 => 1,
			1 => 1.5f, // 2 Times.
			2 => 1.7375f, // 3 Times.
			_ => 1,
		};
	}

    public override float getRunSpeed() {
		if (xFlinchPushVel != 0) { return 0.25f; }
        if (isUnderwater()) { return 2.5f; }
		return 2;
	}

    public override float getDashSpeed() {
		if (xFlinchPushVel != 0) { return 0.3125f; }
        if (isUnderwater()) { return 3.75f; }
		return 3;
	}

	public override Projectile? getMeleeProjById(int id, Point projPos, bool addToLevel = true) {
		return id switch {
			(int)MeleeIds.Stomp => new GenericMeleeProj(
				MechFrogStompWeapon.netWeapon, projPos, ProjIds.MechStomp, player,
				3, 0, 30, addToLevel: addToLevel
			),
			(int)MeleeIds.Stomp2 => new GenericMeleeProj(
				MechFrogStompWeapon.netWeapon, projPos, ProjIds.MechFrogGroundPound, player,
				4, Global.defFlinch, 30, addToLevel: addToLevel
			),
			_ => null
		};
	}

	public override Dictionary<int, Func<Projectile>> getGlobalProjs() {
		if (globalCollider != null && !shutdown && stompActive) {
			return new() {
				[(int)ProjIds.MechStomp] = RaStompModule.getStompProj(this, (int)MeleeIds.Stomp)
			};
		}
		return base.getGlobalProjs();
	}

	public enum MeleeIds {
		None = -1,
		Stomp,
		Stomp2
	}

	public override int renderAmmo(Point offset, HUDHealthPosition position) {
		if (!ownedByLocalPlayer || !isUnderwater()) {
			return 0;
		}
		Point ammoPosition = GameMode.getHUDHealthPosition(position, false) + offset;
		GameMode.renderAmmo(
			ammoPosition.x, ammoPosition.y,
			59, 47, swimModule.swimTime, 0, swimModule.swimMaxTime, false,
			"hud_weapon_full", "hud_weapon_base",
			ammoDisplayScale: 2
		);	
		return 1;
	}
}

public class RideArmorFrogState : RideArmorState {
	public RArmorFrog frog = null!;

	public RideArmorFrogState(
		string sprite, string shootSprite = "",
		string transitionSprite = ""
	) : base(
		sprite, shootSprite, transitionSprite
	) {
	}

	public override void onEnter(RideArmorState oldState) {
		base.onEnter(oldState);
		frog = ride as RArmorFrog ?? throw new NullReferenceException();		
	}
}

// Unlike regular rides.
// Frog cannot walk during landing.
public class RAFrogLand : RideArmorState {
	public RAFrogLand() : base("land") {
		attackCtrl = true;
		exitOnAirborne = true;
	}

	public override void update() {
		base.update();
		// Can turn but not move.
		int ixDir = input.getXDir(player);
		if (ixDir != 0) {
			if (ride.canTurn()) {
				ride.xDir = ixDir;
			}
		}
		if (ride.isAnimOver()) {
			ride.changeToIdleOrFall();
		}
	}
}

public class RAFrogIdle : RideArmorState {
	public RAFrogIdle(string transitionSprite = "") : base("idle", transitionSprite: transitionSprite) {
		normalCtrl = true;
		attackCtrl = true;
		exitOnAirborne = true;
	}

	public override void update() {
		base.update();
		int ixDir = input.getXDir(player);
		// Walking makes you jump.
		if (ixDir != 0) {
			if (ride.canTurn()) {
				ride.xDir = ixDir;
			}
			if (ride.canMove()) {
				ride.changeState(new RAFrogWalkJump());
			}
		}
	}
}

public class RAFrogShoot : RideArmorFrogState {
	public bool shot;

	public RAFrogShoot() : base("shoot") {
		landSprite = "shoot";
		airSprite = "shoot_air";
		airMove = true;
		normalCtrl = true;
		attackCtrl = true;
		useDashSpeed = true;
	}

	public override void update() {
		base.update();
		if (ride.frameIndex >= 1 && !shot) {
			shot = true;
			frog.shoot();
		}
		if (ride.isAnimOver()) {
			ride.changeToIdleOrFall();
		}
	}
}

public class RAFrogWalkJump : RideArmorFrogState {
	public RAFrogWalkJump() : base("jump") {
		useDashSpeed = true;
		airMove = true;
		attackCtrl = true;
		normalCtrl = true;
		enterSound = "frogjumpX3";
	}

	public override void update() {
		base.update();
		if (frog.vel.y >= 0) {
			frog.changeState(frog.getFallState());
			return;
		}
	}

	public override void onEnter(RideArmorState oldState) {
		base.onEnter(oldState);
		frog.consecutiveJump = 0;
		if (input.isHeld(Control.Dash, player)) {
			frog.isDashing = true;
			frog.vel.y = -frog.getJumpSpeed() * 0.5f;
		} else {
			frog.vel.y = -frog.getJumpSpeed();
		}
	}
}

public class RAFrogGroundPoundStart : RideArmorFrogState {
	public RAFrogGroundPoundStart() : base("groundpound_start") {
		useGravity = false;
	}

	public override void update() {
		base.update();
		frog.moveXY(0, -3);
		if (frog.isAnimOver()) {
			frog.changeState(new RAFrogGroundPound());
		}
	}
	public override void onEnter(RideArmorState oldState) {
		base.onEnter(oldState);
		frog.stopMoving();
		frog.groundPoundCooldown = 60;
	}
}

public class RAFrogGroundPound : RideArmorFrogState {
	public RAFrogGroundPound() : base("groundpound") {
	}

	public override void update() {
		base.update();
		if (frog.grounded) {
			frog.changeState(new RAFrogGroundPoundLand());
		}
	}
	public override void onEnter(RideArmorState oldState) {
		base.onEnter(oldState);
		frog.vel = new Point(0, 400);
	}
}

public class RAFrogGroundPoundLand : RideArmorFrogState {
	public RAFrogGroundPoundLand() : base("groundpound_land") {
		enterSound = "crash";
		exitOnAirborne= true;
	}

	public override void update() {
		base.update();
		if (frog.isAnimOver()) {
			frog.changeToIdleOrFall();
		}
	}
	public override void onEnter(RideArmorState oldState) {
		base.onEnter(oldState);
		new MechFrogStompShockwave(
			MechFrogStompWeapon.netWeapon, frog.pos.addxy(6 * frog.xDir, 0),
			frog.xDir, player, player.getNextActorNetId(), rpc: true
		);
		frog.consecutiveJump = 0;
		
	}
}