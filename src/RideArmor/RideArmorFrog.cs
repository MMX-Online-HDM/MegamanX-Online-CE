using System;

namespace MMXOnline;

public class RArmorFrog : RideArmor {
	public float groundPoundCooldown;
	public float missileCooldown;
	public int consecutiveJump;
	public float consecutiveJumpTime;
	public bool isFrogRun;
	public MechFrogStompWeapon stompWeapon = new();
	public bool downHeld => player?.input.isHeld(Control.Down, player) ?? false;
	public bool jumpHeld => player?.input.isHeld(Control.Jump, player) ?? false;
	public bool dashHeld => player?.input.isHeld(Control.Dash, player) ?? false;
	public bool shootHeld => player?.input.isHeld(Control.Shoot, player) ?? false;
	public int ixDir => player?.input.getXDir(player) ?? 1;
	public RArmorFrog(
		Point pos, Player owner, bool isPlatform, ushort? netId,
		byte? neutralId = null, bool sendRpc = true, bool addToLevel = true
	) : base(
		pos, owner, isPlatform, netId, neutralId, sendRpc, addToLevel
	) {
		cActorId = CActorIds.RideArmorFrog;
		swimLikeFrog = true;

		spriteFrameToSounds["ra_frog_run/4"] = "ridewalk2X3";
		spriteFrameToSounds["ra_frog_run/9"] = "ridewalkX3";

		if (sendRpc) {
			RPC.createActor.sendRpc(this, this.owner, null, getSerialExtra());
		}
	}
	
	public override string getSprite(string spriteName) => $"ra_frog_{spriteName}";
	public override string explosionPieceName(string spriteName) {
		return "ra_frog_" + "pieces";
	}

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
	public override void update() {
		base.update();
		Helpers.decrementFrames(ref groundPoundCooldown);
		Helpers.decrementFrames(ref missileCooldown);
		Fonts.drawText(FontType.Green, isFrogRun.ToString(), pos.x, pos.y + 20,Alignment.Center, isWorldPos: true, depth: ZIndex.HUD);
		Fonts.drawText(FontType.Green, vel.y.ToString(), pos.x, pos.y + 30,Alignment.Center, isWorldPos: true, depth: ZIndex.HUD);
		Fonts.drawText(FontType.Green, consecutiveJump.ToString(), pos.x, pos.y + 40,Alignment.Center, isWorldPos: true, depth: ZIndex.HUD);
		if (state is not FrogRunJumpStart and not FrogRunJump and not FrogRunFall) {
			isFrogRun = false;
		}
		if (consecutiveJumpTime >= 120) {
			consecutiveJumpTime = 120;
		}
		if (!jumpHeld && isFrogRun) {
			consecutiveJump = 0;
		}
		if (consecutiveJumpTime > 0) {
			Helpers.decrementFrames(ref consecutiveJumpTime);
			if (consecutiveJumpTime <= 0) {
				consecutiveJumpTime = 0;
				consecutiveJump = 0;
			}
		}
		if (shootAnimTime > 0) {
			shootAnimTime -= speedMul;
			if (shootAnimTime <= 0) {
				shootAnimTime = 0;
				if (sprite.name == getSprite(state.shootSpriteEx)) {
					changeSpriteFromName(state.defaultSprite, false);
				}
			}
		}
	}
	public void setShootAnim() {
		if (state is RAWalk || sprite.name.Contains("dash") ||
		sprite.name.Contains("start") || sprite.name.Contains("swim") ||
		sprite.name.Contains("taunt")) return;

		string shootSprite = getSprite(state.shootSpriteEx);
		if (!Global.sprites.ContainsKey(shootSprite)) {
			if (grounded) { shootSprite = getSprite("attack"); } else { shootSprite = getSprite("attack_air"); }
		}
		if (shootAnimTime == 0) {
			changeSprite(shootSprite, false);
		} else if (state is RAIdle && !state.inTransition()) {
			frameIndex = 0;
			frameTime = 0;
		}
	}
	public override bool attackCtrl() {
		if (shootHeld && missileCooldown <= 0) {
			new TorpedoProjMech(pos.addxy(0, -35), xDir, this, player, player.getNextActorNetId(), rpc: true);
			new TorpedoProjMech(pos.addxy(30 * xDir, -35), xDir, this, player, player.getNextActorNetId(), rpc: true);
			setShootAnim();
			shootAnimTime = 8;
			missileCooldown = 60;
			playSound("frogShootX3", forcePlay: false, sendRpc: true);
		}
		return false;
	}
	public override bool renderAmmo(Point offset, HUDHealthPosition position) {
		Point ammoPosition = GameMode.getHUDHealthPosition(position, false) + offset;
		GameMode.renderAmmo(
			ammoPosition.x, ammoPosition.y,
			59, 47, swimMaxTime - swimTime, 0, swimMaxTime, false,
			"hud_weapon_full", "hud_weapon_base",
			ammoDisplayScale: 16
		);	
		return true;
	}
	public override RideArmorState getRunState(string transitionSprite = "") { return dashHeld && ixDir != 0  ? new FrogRunJumpStart() : new RAWalk(""); }
	public override RideArmorState getJumpState() => new RideJumpFrogStart();
	public override RideArmorState getFallState() => isFrogRun ? new FrogRunFall() : new RideFallFrog();
	public override float getJumpPower() {
		float jumpPower = Physics.JumpSpeed;
		float modifier = 1;
		if (consecutiveJump == 1) modifier = 1.5f;
		if (consecutiveJump == 2) modifier = 1.75f;
		if (consecutiveJump == 3) modifier = 2f;
		if (consecutiveJump >= 4) modifier = 2.25f;
		return jumpPower * modifier;
	}
    public override float getDashSpeed() {
        if (isUnderwater()) return 3f;
		if (isFrogRun) return 2.85f;
		return 2f;
	}
    public override float getRunSpeed() {
        if (isUnderwater()) return 1.75f;
		return 1f;
	}
	public override void swimLikeFrogCode() {
		if (character?.flag != null) return;
		if (swimLikeFrog == false) return;

		if (!isUnderwater()) {
			if (lastFrameWasUnderwater && input.isHeld(Control.Jump, player)) {
				vel.y = -425;
				if (input.isHeld(Control.Dash, player)) {
					vel.y *= 1.5f;
				}
			}
		}
		lastFrameWasUnderwater = isUnderwater();
		
		Helpers.decrementFrames(ref bounceSwimTime);
		if (grounded && swimTime > 0) {
			Helpers.decrementFrames(ref swimTime);
		}
		
		if (isUnderwater()) {
			if (swimTime >= swimMaxTime) {
				changeSpriteFromName("fall", true);
				isSwimming = false;
				return;
			}

            if (state is not FrogRunFall and not RideFallFrog) return;

			if (input.isHeld(Control.Jump, player)) {
				isSwimming = true;
			} else {
				isSwimming = false;
			}

			if (isSwimming && bounceSwim) {
				bounceSwim = false;
				swimTime += 10;
				vel.y = getHoverVelY(-160);
				bounceSwimTime += 30;
			}
			if (isSwimming && bounceSwimTime <= 0) {
				bounceSwim = true;
			}
			if (isSwimming && bounceSwim) {
                changeSpriteFromName("swim", false);
			}
		}
	}
	public override int getHitboxMeleeId(Collider hitbox) {
		bool canDamage = vel.y > 150;
		if ((sprite.name is "ra_frog_fall") && hitbox.name.Contains("stomp2") && canDamage) {
			return (int)MeleeIds.Stomp;
		}
		if ((sprite.name is "ra_frog_groundpound") && hitbox.name.Contains("stomp2") && canDamage) {
			return (int)MeleeIds.Stomp2;
		}
		return (int)MeleeIds.None;
	}
	public override Projectile? getMeleeProjById(int id, Point projPos, bool addToLevel = true) {
		return id switch {
			(int)MeleeIds.Stomp => new GenericMeleeProj(
				stompWeapon, projPos, ProjIds.MechStomp, player,
				3, 0, 30, addToLevel: addToLevel
			),
			(int)MeleeIds.Stomp2 => new GenericMeleeProj(
				stompWeapon, projPos, ProjIds.MechFrogGroundPound, player,
				4, Global.defFlinch, 30, addToLevel: addToLevel
			),
			_ => null
		};
	}
	public enum MeleeIds {
		None = -1,
		Stomp,
		Stomp2
	}
}
public class FrogState : RideArmorState {
	public RArmorFrog frog = null!;
	public bool doGroundPound;
	public bool doMoveCode;

	public FrogState(
		string sprite, string shootSprite = "",
		string transitionSprite = ""
	) : base(
		sprite, shootSprite, transitionSprite
	) {
	}
	public override void update() {
		base.update();
		if (doGroundPound) {
			if (frog.downHeld && frog.dashHeld && frog.groundPoundCooldown <= 0) {
				frog.changeState(new FrogGroundPoundStart(), true);
			}
		}

		if (doMoveCode) {
			int ixDir = input.getXDir(player);
			if (ixDir == 0 || !ride.canMove()) {
				ride.changeState(new RAIdle());
				return;
			}
			if (ride.canTurn()) {
				ride.xDir = ixDir;
			}
			ride.moveXY(ride.getDashOrRunSpeed() * ixDir, 0);
		}
	}
	public override void onEnter(RideArmorState oldState) {
		frog = ride as RArmorFrog ?? throw new NullReferenceException();
		if (oldState == null) {
			return;
		}
		if (!string.IsNullOrEmpty(enterSound)) {
			frog.playSound(enterSound, sendRpc: true);
		}
		if (!useGravity) {
			frog.useGravity = false;
			frog.stopMoving();
		}
		if (this is not RideJumpFrog && (!oldState.canStopJump || oldState.stoppedJump)) {
			stoppedJump = true;
		}
		
	}
	public override void onExit(RideArmorState? newState) {
		if (newState == null) {
			return;
		}
		if (!useGravity) {
			frog.useGravity = true;
		}
		// Stop the dash speed on transition to any frame except jump/fall (dash lingers in air) or dash itself
		if (newState is not RADash &&
			newState is not FrogRunJump &&
			newState is not FrogRunFall &&
			newState is not FrogRunJumpStart &&
			newState is not RideJumpFrogStart &&
			newState is not RideJumpFrog &&
			newState is not RideFallFrog &&
			!(newState.useDashJumpSpeed && (!frog.grounded || frog.vel.y < 0))
		) {
			frog.isDashing = false;
		}
	}
}
public class FrogRunJumpStart : FrogState {
	public FrogRunJumpStart() : base("jump_start") {
		attackCtrl = true;
		normalCtrl = true;
		useGravity = true;
		useDashJumpSpeed = true;
	}
	public override void onEnter(RideArmorState oldState) {
		base.onEnter(oldState);
		frog.isFrogRun = true;
		frog.isDashing = true;
	}
	public override void update() {
		base.update();
		frog.sprite.frameSpeed = 2;
		if (frog.isAnimOver()) {
			frog.changeState(new FrogRunJump(), true);
		}
	}
}
public class FrogRunJump : FrogState {
	public FrogRunJump() : base("jump") {
		exitOnLanding = true;
		useDashJumpSpeed = true;
		canStopJump = true;
		attackCtrl = true;
		normalCtrl = true;
		useGravity = true;
		enterSound = "ridejump";
		doGroundPound = true;
		doMoveCode = true;
	}
	public override void onEnter(RideArmorState oldState) {
		base.onEnter(oldState);
		frog.isFrogRun = true;
		frog.useGravity = true;
		frog.vel.y = -frog.getJumpPower();
		if (frog.jumpHeld) {
			frog.consecutiveJump++;
			frog.consecutiveJumpTime += 70;
		}
	}
	public override void update() {
		base.update();
		if (frog.vel.y > 0) {
			frog.changeState(frog.getFallState());
			return;
		}
	}
}
public class FrogRunFall : FrogState {
	public FrogRunFall() : base("fall") {
		exitOnLanding = true;
		useDashJumpSpeed = true;
		canStopJump = true;
		attackCtrl = true;
		normalCtrl = true;
		doGroundPound = true;
		doMoveCode = true;
	}
	public override void update() {
		base.update();
	}
	public override void onEnter(RideArmorState oldState) {
		base.onEnter(oldState);
		frog.isFrogRun = true;
	}

	public override void onExit(RideArmorState? newState) {
		base.onExit(newState);
		frog.useGravity = true;
	}
}
public class RideJumpFrogStart : FrogState {
	public RideJumpFrogStart() : base("jump_start") {
		attackCtrl = true;
		normalCtrl = true;
		useGravity = true;
		useDashJumpSpeed = true;
	}

	public override void update() {
		base.update();
		if (frog.dashHeld) {
			frog.isDashing = true;
		}
		if (frog.isAnimOver()) {
			frog.changeState(new RideJumpFrog(), true);
		}
	}
	public override void onEnter(RideArmorState oldState) {
		base.onEnter(oldState);
	}
	public override void onExit(RideArmorState? newState) {
		base.onExit(newState);
	}
}
public class RideJumpFrog : FrogState {
	public RideJumpFrog() : base("jump") {
		exitOnLanding = true;
		useDashJumpSpeed = true;
		airMove = true;
		canStopJump = true;
		attackCtrl = true;
		normalCtrl = true;
		enterSound = "ridejump";
		doGroundPound = true;
	}
	public override void update() {
		base.update();
		if (frog.vel.y > 0) {
			frog.changeState(frog.getFallState());
			return;
		}
	}
	public override void onEnter(RideArmorState oldState) {
		base.onEnter(oldState);
		frog.useGravity = true;
		frog.vel.y = -frog.getJumpPower();
		frog.consecutiveJump++;
		frog.consecutiveJumpTime += 70;
	}
	public override void onExit(RideArmorState? newState) {
		base.onExit(newState);
	}
}
public class RideFallFrog : FrogState {
	public RideFallFrog() : base("fall") {
		exitOnLanding = true;
		useDashJumpSpeed = true;
		airMove = true;
		canStopJump = true;
		attackCtrl = true;
		normalCtrl = true;
		doGroundPound = true;
	}

	public override void onEnter(RideArmorState oldState) {
		base.onEnter(oldState);
	}
	public override void onExit(RideArmorState? newState) {
		base.onExit(newState);
	}
}
public class FrogGroundPoundStart : FrogState {
	public FrogGroundPoundStart() : base("groundpound_start") {
		
	}
	public override void update() {
		base.update();
		frog.incPos(new Point(0, -200 * Global.spf));
		if (frog.isAnimOver()) {
			frog.changeState(new FrogGroundPound());
		}
	}
	public override void onEnter(RideArmorState oldState) {
		base.onEnter(oldState);
		frog.stopMoving();
		frog.useGravity = false;
		frog.groundPoundCooldown = 60;
	}
	public override void onExit(RideArmorState? newState) {
		base.onExit(newState);
		frog.useGravity = true;
	}
}
public class FrogGroundPound : FrogState {
	public FrogGroundPound() : base("groundpound") {

	}

	public override void update() {
		base.update();
		if (frog.grounded) {
			frog.changeState(new FrogGroundPoundLand(), true);
		}
	}
	public override void onEnter(RideArmorState oldState) {
		base.onEnter(oldState);
		frog.vel = new Point(0, 400);
	}
}
public class FrogGroundPoundLand : FrogState {
	public FrogGroundPoundLand() : base("groundpound_land") {
		enterSound = "crash";
	}

	public override void update() {
		base.update();
		if (frog.isAnimOver()) {
			frog.changeToIdleOrFall();
		}
	}
	public override void onEnter(RideArmorState oldState) {
		base.onEnter(oldState);
		new MechFrogStompShockwave(new MechFrogStompWeapon(), frog.pos.addxy(6 * frog.xDir, 0), frog.xDir, player, player.getNextActorNetId(), rpc: true);
		frog.consecutiveJump = 0;
		
	}
}