using System;
using System.Collections.Generic;
using System.Linq;
using SFML.Graphics;

namespace MMXOnline;
public class Frog : RideArmor2 {
	public float groundPoundCooldown;
	public float missileCooldown;
	public int consecutiveJump;
	public float consecutiveJumpTime;
	public bool isFrogRun;
	public MechPunchWeapon meleeWeapon = new();
	public MechStompWeapon stompWeapon = new();
	public Frog(
		Player owner, Point pos, ushort? netId, bool ownedByLocalPlayer, bool sendRpc = false
	) : base(
		 owner, pos, netId, ownedByLocalPlayer, true
	) {
		netOwner = owner;
		health = setMaxHealth();
		hasStateMachine = true;
		cleanUpOnPlayerLeave = true;
		if (ownedByLocalPlayer) {
			setColorShaders();
		}
		visible = true;
		rideArmorState =  new RideNetLimbo();
		rideArmorState.rideArmor = this;
		changeState(new RideDeactive(transitionSprite: ""), true);

		slideOnIce = true;
		useFrameProjs = true;
		splashable = true;

		swimLikeFrog = true;

		Global.level.addGameObject(this);

		spriteFrameToSounds["frog_run/4"] = "ridewalk2X3";
		spriteFrameToSounds["frog_run/9"] = "ridewalkX3";

		spriteToCollider["deact*"] = getLowCollider();
		spriteToCollider["warp_beam"] = null;

		altSoundId = AltSoundIds.X3;
		cActorId = CActorIds.RideArmor;
		if (sendRpc) {
			RPC.createActor.sendRpc(this, owner, owner.character, getSerialExtra());
		}
	}
	public override void update() {
		base.update();
		Helpers.decrementFrames(ref groundPoundCooldown);
		Helpers.decrementFrames(ref missileCooldown);
		if (rideArmorState is not FrogRunJumpStart and not FrogRunJump and not FrogRunFall) {
			isFrogRun = false;
		}
		if (consecutiveJumpTime >= 120) {
			consecutiveJumpTime = 120;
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
				if (sprite.name == getSprite(rideArmorState.shootSpriteEx)) {
					changeSpriteFromName(rideArmorState.defaultSprite, false);
				}
			}
		}
	}
	public void setShootAnim() {
		if (rideArmorState is RideRun || sprite.name.Contains("dash") ||
		sprite.name.Contains("start") || sprite.name.Contains("swim") ||
		sprite.name.Contains("taunt")) return;

		string shootSprite = getSprite(rideArmorState.shootSpriteEx);
		if (!Global.sprites.ContainsKey(shootSprite)) {
			if (grounded) { shootSprite = getSprite("attack"); } else { shootSprite = getSprite("attack_air"); }
		}
		if (shootAnimTime == 0) {
			changeSprite(shootSprite, false);
		} else if (rideArmorState is RideIdle && !rideArmorState.inTransition()) {
			frameIndex = 0;
			frameTime = 0;
		}
	}
	public override bool attackCtrl() {
		if (player == null) return false;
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
			59, 47, 300 - swimTime, 0, 300, false,
			"hud_weapon_full", "hud_weapon_base",
			ammoDisplayScale: 16
		);
		return true;
	}
	public override RideArmorState2 getRunState(string transitionSprite = "") { return dashHeld && ixDir != 0  ? new FrogRunJumpStart() : new RideRun(""); }
	public override RideArmorState2 getJumpState() => new RideJumpFrogStart();
	public override RideArmorState2 getFallState() => isFrogRun ? new FrogRunFall() : new RideFallFrog();
	public override float getJumpPower() {
		float jumpPower = Physics.JumpSpeed;
		float modifier = 1;
		if (consecutiveJump == 1) modifier = 1.5f;
		if (consecutiveJump == 2) modifier = 1.75f;
		if (consecutiveJump >= 3) modifier = 2f;
		return jumpPower * modifier;
	}
    public override float getDashSpeed() {
        if (isUnderwater()) return 1.85f;
		return 1.25f;
	}
    public override float getRunSpeed() {
        if (isUnderwater()) return 1f;
		return 0.5f;
	}
	public override void swimLikeFrogCode() {
		if (player == null) return;
		if (character?.flag != null) return;
		if (swimLikeFrog == false) return;

		if (!isUnderwater()) {
			if (lastFrameWasUnderwater && jumpHeld) {
				vel.y = -425;
				if (dashHeld) {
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
			if (swimTime >= 300) {
				changeSpriteFromName("fall", true);
				isSwimming = false;
				return;
			}

            if (rideArmorState is not FrogRunFall and not RideFallFrog) return;

			if (jumpHeld) {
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
	public override string getSprite(string spriteName) {
		return "frog_" + spriteName;
	}
	public override string explosionPieceName(string spriteName) {
		return "frog_" + "pieces";
	}
	public override bool canAirDash() {
		return false;
	}
	public override int getHitboxMeleeId(Collider hitbox) {
		bool canDamage = vel.y > 150;
		if ((sprite.name is "frog_fall") && hitbox.name.Contains("stomp2") && canDamage) {
			return (int)MeleeIds.Stomp;
		}
		if ((sprite.name is "frog_groundpound") && hitbox.name.Contains("stomp2") && canDamage) {
			return (int)MeleeIds.Stomp2;
		}
		return (int)MeleeIds.None;
	}
	public override Projectile? getMeleeProjById(int id, Point projPos, bool addToLevel = true) {
		if (player == null) {
			return null;
		}
		return id switch {
			(int)MeleeIds.Stomp => new GenericMeleeProj(
				stompWeapon, projPos, ProjIds.MechStomp, player,
				3, Global.defFlinch, 30, addToLevel: addToLevel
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
public class FrogState : RideArmorState2 {
	public Frog frog = null!;
	public bool doGroundPound;
	public bool doMoveCode;

	public FrogState(
		string sprite, string shootSprite = "", string attackSprite = "",
		string transitionSprite = "", string transShootSprite = ""
	) : base(
		sprite, shootSprite, attackSprite, transitionSprite, transShootSprite
	) {
	}
	public override void update() {
		base.update();
		if (player == null) return;

		if (doGroundPound) {
			if (rideArmor.downHeld && rideArmor.dashHeld && frog.groundPoundCooldown <= 0) {
				frog.changeState(new FrogGroundPoundStart(), true);
			}
		}

		if (doMoveCode) {
			Point move = new Point(0, 0);
			float runSpeed;
			if (rideArmor.isDashing) {
				runSpeed = rideArmor.getDashSpeed();
			} else {
				runSpeed = rideArmor.getRunSpeed();
			}
			int ixDir = player.input.getXDir(player);
			if (ixDir != 0) {
				if (rideArmor.canTurn()) { rideArmor.xDir = ixDir; }
				if (rideArmor.canMove()) { move.x = runSpeed * ixDir; }
			}
			if (move.magnitude > 0) {
				rideArmor.movePoint(move);
			}
		}
	}
	public override void onEnter(RideArmorState2 oldState) {
		frog = rideArmor as Frog ?? throw new NullReferenceException();
		if (oldState == null) {
			return;
		}
		if (!string.IsNullOrEmpty(enterSound)) {
			rideArmor.playAltSound(enterSound, sendRpc: true, altParams: "");
		}
		if (!useGravity) {
			rideArmor.useGravity = false;
			rideArmor.stopMoving();
		}
		if (this is not RideJumpFrog && (!oldState.canStopJump || oldState.stoppedJump)) {
			stoppedJump = true;
		}
		
	}
	public override void onExit(RideArmorState2 newState) {
		
		if (!useGravity) {
			rideArmor.useGravity = true;
		}
		// Stop the dash speed on transition to any frame except jump/fall (dash lingers in air) or dash itself
		if (newState is not RideDash &&
			newState is not FrogRunJump &&
			newState is not FrogRunFall &&
			newState is not FrogRunJumpStart &&
			newState is not RideJumpFrogStart &&
			newState is not RideJumpFrog &&
			newState is not RideFallFrog &&
			!(newState.useDashJumpSpeed && (!rideArmor.grounded || rideArmor.vel.y < 0))
		) {
			rideArmor.isDashing = false;
		}
	}
}
public class FrogRunJumpStart : FrogState {
	public FrogRunJumpStart() : base("jump_start") {
		attackCtrl = true;
		normalCtrl = true;
		useGravity = true;
	}
	public override void onEnter(RideArmorState2 oldState) {
		base.onEnter(oldState);
		frog.isFrogRun = true;
		frog.isDashing = true;
	}
	public override void update() {
		base.update();
		rideArmor.sprite.frameSpeed = 2;
		if (rideArmor.isAnimOver()) {
			rideArmor.changeState(new FrogRunJump(), true);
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
	public override void onEnter(RideArmorState2 oldState) {
		base.onEnter(oldState);
		frog.isFrogRun = true;
		rideArmor.useGravity = true;
		rideArmor.vel.y = -rideArmor.getJumpPower();
		if (rideArmor.jumpHeld) {
			frog.consecutiveJump++;
			frog.consecutiveJumpTime += 70;
		}
	}
	public override void update() {
		base.update();
		if (rideArmor.vel.y > 0) {
			rideArmor.changeState(rideArmor.getFallState());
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
	public override void onEnter(RideArmorState2 oldState) {
		base.onEnter(oldState);
		frog.isFrogRun = true;
	}

	public override void onExit(RideArmorState2 newState) {
		base.onExit(newState);
		rideArmor.useGravity = true;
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
		if (rideArmor.dashHeld) {
			rideArmor.isDashing = true;
		}
		if (rideArmor.isAnimOver()) {
			rideArmor.changeState(new RideJumpFrog(), true);
		}
	}
	public override void onEnter(RideArmorState2 oldState) {
		base.onEnter(oldState);
	}
	public override void onExit(RideArmorState2 newState) {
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
		if (rideArmor.vel.y > 0) {
			rideArmor.changeState(rideArmor.getFallState());
			return;
		}
	}
	public override void onEnter(RideArmorState2 oldState) {
		base.onEnter(oldState);
		rideArmor.useGravity = true;
		rideArmor.vel.y = -rideArmor.getJumpPower();
		frog.consecutiveJump++;
		frog.consecutiveJumpTime += 70;
	}
	public override void onExit(RideArmorState2 newState) {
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

	public override void onEnter(RideArmorState2 oldState) {
		base.onEnter(oldState);
	}
	public override void onExit(RideArmorState2 newState) {
		base.onExit(newState);
	}
}
public class FrogGroundPoundStart : FrogState {
	public FrogGroundPoundStart() : base("groundpound_start") {
		
	}
	public override void update() {
		base.update();
		rideArmor.incPos(new Point(0, -200 * Global.spf));
		if (rideArmor.isAnimOver()) {
			rideArmor.changeState(new FrogGroundPound());
		}
	}
	public override void onEnter(RideArmorState2 oldState) {
		base.onEnter(oldState);
		rideArmor.stopMoving();
		rideArmor.useGravity = false;
		frog.groundPoundCooldown = 60;
	}
	public override void onExit(RideArmorState2 newState) {
		base.onExit(newState);
		rideArmor.useGravity = true;
	}
}
public class FrogGroundPound : FrogState {
	public FrogGroundPound() : base("groundpound") {

	}

	public override void update() {
		base.update();
		if (rideArmor.grounded) {
			rideArmor.changeState(new FrogGroundPoundLand(), true);
		}
	}
	public override void onEnter(RideArmorState2 oldState) {
		base.onEnter(oldState);
		rideArmor.vel = new Point(0, 400);
	}
}
public class FrogGroundPoundLand : FrogState {
	public FrogGroundPoundLand() : base("groundpound_land") {
		enterSound = "crash";
	}

	public override void update() {
		base.update();
		if (rideArmor.isAnimOver()) {
			rideArmor.changeToIdleOrFall();
		}
	}
	public override void onEnter(RideArmorState2 oldState) {
		base.onEnter(oldState);
		if (player == null) return;
		new MechFrogStompShockwave(new MechFrogStompWeapon(), rideArmor.pos.addxy(6 * rideArmor.xDir, 0), rideArmor.xDir, player, player.getNextActorNetId(), rpc: true);
		frog.consecutiveJump = 0;
		
	}
}