using System;

namespace MMXOnline;

public class RideArmorState {
	// General stuff.
	public string sprite;
	public string defaultSprite;
	public string transitionSprite;
	public string landSprite = "";
	public string airSprite = "";
	public bool? wasGrounded = null;
	public float stateFrames;
	public string enterSound = "";
	public bool useGravity = true;
	public string shootSprite = "";
	public string transShootSprite = "";
	public string shootSpriteEx => (
		(transShootSprite != "" && inTransition()) ?
		transShootSprite :
		shootSprite
	);

	// Player data.
	public RideArmor ride = null!;
	public Input input => ride.input;
	public Player player => ride.player;
	public Character? pilot => ride.pilot;

	// Status effects.
	public bool invincible;
	public bool stunImmune;
	public bool superArmor;
	public bool pushImmune;
	public bool slowImmune;
	public bool statusEffectImmune;
	public bool isGrabbedState;
	public bool immuneToAll;
	public bool invulnerable;
	public bool immortal;

	// Control system.
	// This dictates if it can attack or land.
	public bool attackCtrl;
	public bool[] altCtrls = new bool[1];
	public bool normalCtrl;
	public bool airMove;
	public bool canJump;
	public bool canStopJump;
	public bool stoppedJump;
	public bool isJumpStart;
	public bool exitOnLanding;
	public bool exitOnAirborne;
	public bool useDashSpeed;
	public bool forceAirborne;

	public RideArmorState(
		string sprite,
		string shootSprite = "",
		string transitionSprite = ""
	) {
		this.sprite = string.IsNullOrEmpty(transitionSprite) ? sprite : transitionSprite;
		this.shootSprite = shootSprite;
		this.transitionSprite = transitionSprite;
		defaultSprite = sprite;
	}

	public virtual void onExit(RideArmorState? newState) {
		if (!useGravity) {
			ride.useGravity = true;
		}
		if (newState == null) {
			return;
		}
		if (!newState.useDashSpeed || ride.grounded && ride.vel.y >= 0) {
			ride.isDashing = false;
		}
	}

	public virtual void onEnter(RideArmorState oldState) {
		if (enterSound != "") {
			ride.playSound(enterSound, sendRpc: true);
		}
		if (!useGravity && ride.useGravity) {
			ride.useGravity = false;
			ride.stopMoving();
		}
		if (!ride.grounded && !isJumpStart && (!oldState.canStopJump || oldState.stoppedJump)) {
			stoppedJump = true;
		}
	}

	public virtual bool canEnter(RideArmor character, RideArmorState newState) => true;
	public virtual bool canExit(RideArmor character, RideArmorState newState) => true;
	public bool inTransition() => transitionSprite != "" && sprite == transitionSprite;
	public virtual void render(float x, float y) { }

	public virtual void preUpdate() {
		wasGrounded = ride.grounded;
	}

	public virtual void update() {
		if (!ride.ownedByLocalPlayer) {
			return;
		}
		if (inTransition()) {
			if (ride.isAnimOver() && !Global.level.gameMode.isOver) {
				sprite = defaultSprite;
				if (ride.shootAnimTime > 0 && shootSprite != "") {
					ride.changeSpriteFromName(shootSprite, true);
				} else {
					ride.changeSpriteFromName(sprite, true);
				}
			}
		}
	}

	public virtual void postUpdate() {
		airTrasition();
	}

	public virtual void airTrasition() {
		if (airSprite != "" && !ride.grounded && wasGrounded != false && sprite == landSprite) {
			sprite = airSprite;
			int oldFrameIndex = ride.sprite.frameIndex;
			float oldFrameTime = ride.sprite.frameTime;
			ride.changeSpriteFromName(sprite, false);
			if (oldFrameIndex < ride.sprite.totalFrameNum) {
				ride.sprite.frameIndex = oldFrameIndex;
				ride.sprite.frameTime = oldFrameTime;
			} else {
				ride.sprite.frameIndex = ride.sprite.totalFrameNum - 1;
				ride.sprite.frameTime = ride.sprite.getCurrentFrame().duration;
			}
		} else if (landSprite != "" && ride.grounded && wasGrounded != true && sprite == airSprite) {
			ride.onLanding();
			sprite = landSprite;
			int oldFrameIndex = ride.sprite.frameIndex;
			float oldFrameTime = ride.sprite.frameTime;
			ride.changeSpriteFromName(sprite, false);
			if (oldFrameIndex < ride.sprite.totalFrameNum) {
				ride.sprite.frameIndex = oldFrameIndex;
				ride.sprite.frameTime = oldFrameTime;
			} else {
				ride.sprite.frameIndex = ride.sprite.totalFrameNum - 1;
				ride.sprite.frameTime = ride.sprite.getCurrentFrame().duration;
			}
		}
	}
}

public class RALimbo : RideArmorState {
	public RALimbo() : base("") { }
	// Fully nullify all base update functions.
	public override void preUpdate() { }
	public override void update() { }
	public override void postUpdate() { }
}

public class RACalldown : RideArmorState {
	public float warpHeight = 96;
	public float warpYPos = 0;
	public float warpSpeed = 8;
	public float origYPos;
	public Point startPos;
	public Point summonPos;
	public bool isNew;
	public int phase;

	public RACalldown(Point summonPos, bool isNew) : base("") {
		this.summonPos = summonPos;
		this.isNew = isNew;
		startPos = summonPos;
		enterSound = "warpIn";
		useGravity = false;
		immortal = true;
	}

	public override void update() {
		base.update();
		if (phase == 0) {
			if (warpYPos >= warpHeight) {
				warpYPos = warpHeight;
				ride.changePos(startPos.addxy(0, -warpHeight));
				phase = 1;
			} else {
				int dir = Global.flFrameCount % 2 == 0 ? 1 : -1;
				ride.changePos(startPos.addxy(0, warpYPos * dir));
				warpYPos += warpSpeed * ride.speedMul;
			}
		} else if (phase == 1) {
			if (warpYPos <= 0) {
				warpYPos = 0;
				ride.changePos(summonPos);
				if (ride.shutdown) {
					ride.changeState(new RADeactive(""));
				} else {
					ride.changeToIdleOrFall();
				}
			} else {
				int dir = Global.flFrameCount % 2 == 0 ? 1 : -1;
				ride.changePos(summonPos.addxy(0, warpYPos * dir));
				warpYPos -= warpSpeed * ride.speedMul;
			}
		}
	}

	public override void onEnter(RideArmorState oldState) {
		base.onEnter(oldState);
		ride.stopMovingS();
		ride.disabled = false;
		ride.visible = true;
		startPos = ride.pos;
		origYPos = ride.pos.y;
		if (ride.pilot != null && !ride.isPenta && (ride.pilot as Vile)?.isPuppeteer != true) {
			ride.pilot.changeState(ride.pilot.getFallState(), false);
			ride.pilot.changePos(ride.pos.addxy(0, -10));
			ride.ejectPilot();
			if (pilot?.charState is InRideArmor) {
				pilot.changeToIdleOrFall();
			}
		}
		if (isNew || oldState is RARecalledLimbo) {
			ride.changePos(summonPos.addxy(0, -warpHeight));
			phase = 1;
			warpYPos = warpHeight;
		}
	}
}

public class RAExitLevel : RideArmorState {
	public float warpHeight = 96;
	public float warpSpeed = 8;
	public float warpYPos;
	public float origYPos;
	public Point startPos;

	public RAExitLevel() : base("idle") {
		enterSound = "warpOut";
		useGravity = false;
		immortal = true;
	}

	public override void update() {
		base.update();
		if (warpYPos >= warpHeight) {
			warpYPos = warpHeight;
			ride.changeState(new RARecalledLimbo());
		} else {
			int dir = Global.flFrameCount % 2 == 0 ? 1 : -1;
			ride.changePos(startPos.addxy(0, warpYPos * dir));
			warpYPos += warpSpeed * ride.speedMul;
		}
	}

	public override void onEnter(RideArmorState oldState) {
		base.onEnter(oldState);
		ride.stopMovingS();
		origYPos = ride.pos.y;
		startPos = ride.pos;
		// Nuke every single conection the ride could have.
		ride.ejectPilot(null);
		ride.leavePlatform(null);
		ride.disableRemote(false);
	}
}

// Semi limbo state when ride is out of game.
public class RARecalledLimbo : RideArmorState {
	public RARecalledLimbo() : base("idle") {
		useGravity = false;
		immortal = true;
	}

	public override void onEnter(RideArmorState? newState) {
		base.onExit(newState);
		// Nuke every single conection the ride could have.
		ride.shutdown = true;
		ride.ejectPilot(null);
		ride.leavePlatform(null);
		ride.disableRemote(false);
		// Disable visiblity.
		ride.visible = false;
	}

	public override void onExit(RideArmorState? newState) {
		base.onExit(newState);
		ride.visible = true;
	}
}

public class RADeactive : RideArmorState {
	public RADeactive(
		string transitionSprite = "deactivating"
	) : base(
		"deactive", transitionSprite: transitionSprite
	) {
		immortal = true;
    }

	public override void update() {
		base.update();
		if (!ride.shutdown && !ride.manualShutdown) {
			ride.changeState(new RAActivating());
		}
	}
}

public class RAActivating : RideArmorState {
	public RAActivating() : base("activating") {
		normalCtrl = true;
		attackCtrl = true;
		airMove = true;
	}

	public override void update() {
		base.update();
		if (ride.isAnimOver()) {
			ride.changeToIdleOrFall();
		}
	}
}

public class RAIdle : RideArmorState {
	public RAIdle(string transitionSprite = "") : base("idle", transitionSprite: transitionSprite) {
		normalCtrl = true;
		attackCtrl = true;
		exitOnAirborne = true;
	}

	public override void update() {
		base.update();
		int ixDir = input.getXDir(player);
		if (ixDir != 0) {
			if (ride.canTurn()) {
				ride.xDir = ixDir;
			}
			if (ride.canMove()) {
				ride.changeState(ride.getWalkState());
			}
		}
	}
}

public class RAWalk : RideArmorState {
	public RAWalk() : base("run") {
		normalCtrl = true;
		attackCtrl = true;
		exitOnAirborne = true;
	}

	public override void update() {
		base.update();
		int ixDir = input.getXDir(player);
		if (ixDir == 0 || !ride.canMove()) {
			ride.changeState(ride.getIdleState());
			return;
		}
		if (ride.canTurn()) {
			ride.xDir = ixDir;
		}
		ride.moveXY(ride.getRunSpeed() * ixDir, 0);
	}
}

public class RAJumpStart : RideArmorState {
	public RAJumpStart() : base("jump_start") {
		attackCtrl = true;
		normalCtrl = true;
		useDashSpeed = true;
	}

	public override void update() {
		base.update();
		if (ride.isAnimOver()) {
			ride.changeState(ride.getJumpState());
		}
		if (ride.isDashing) {
			ride.moveXY(ride.getDashSpeed() * ride.xDir, 0);
		}
	}
}

public class RAJump : RideArmorState {
	public RAJump(string transitionSprite = "") : base("jump", transitionSprite: transitionSprite) {
		normalCtrl = true;
		attackCtrl = true;
		airMove = true;
		useDashSpeed = true;
		canStopJump = true;
		exitOnLanding = true;
	}
	
	public override void update() {
		base.update();
		if (ride.vel.y * ride.gravitySign() >= 0) {
			ride.changeState(ride.getFallState());
		}
	}
}

// Generic hover state for the default ride armors.
public class RAHover : RideArmorState {
	public float hoverVel = -60;
	public Anim? hoverExhaust = null;

	public RAHover() : base("jump") {
		normalCtrl = true;
		attackCtrl = true;
		airMove = true;
		canStopJump = true;
		exitOnLanding = true;
	}

	public override void update() {
		base.update();
		// Exit if falling.
		if (!input.isHeld(Control.Jump, player)) {
			ride.changeState(ride.getFallState());
			return;
		}
		// Exit if out of hover.
		ride.genericHoverTime -= ride.speedMul;
		if (ride.genericHoverTime <= 0) {
			ride.genericHoverTime = 0;
			ride.changeState(ride.getFallState());
			return;
		}
		// Apply hover if under it.
		if (ride.vel.y > hoverVel) {
			ride.vel.y = hoverVel;
		}
		if (hoverExhaust != null) {
			hoverExhaust.changePos(ride.hoverExhaustPos());
			hoverExhaust.xDir = ride.xDir;
			hoverExhaust.visible = Global.isOnFrameCycle(4);
		}
	}

	public override void onEnter(RideArmorState oldState) {
		base.onEnter(oldState);
		hoverExhaust = new Anim(
			ride.hoverExhaustPos(), ride.hoverExhaustAnim(),
			ride.xDir, player.getNextActorNetId(), false
		);
		hoverExhaust.setzIndex(ride.zIndex - 2);
	}

	public override void onExit(RideArmorState? newState) {
		base.onExit(newState);
		hoverExhaust?.destroySelf();
	}
}


public class RAFall : RideArmorState {
	public RAFall() : base("fall") {
		normalCtrl = true;
		attackCtrl = true;
		airMove = true;
		useDashSpeed = true;
		exitOnLanding = true;
	}
}

public class RALand : RideArmorState {
	public RALand() : base("land") {
		normalCtrl = true;
		attackCtrl = true;
		exitOnAirborne = true;
	}

	public override void update() {
		base.update();
		int ixDir = input.getXDir(player);
		if (ixDir != 0) {
			if (ride.canTurn()) {
				ride.xDir = ixDir;
			}
			if (ride.canMove()) {
				ride.moveXY(ride.getRunSpeed() * ixDir, 0);
			}
		}
		if (ride.isAnimOver()) {
			ride.changeToIdleOrFall();
		}
	}
}

public class RADash : RideArmorState {
	public string dashInput;
	public float dustTime = 20;

	public RADash(string dashInput) : base("dash") {
		this.dashInput = dashInput;
		normalCtrl = true;
		attackCtrl = true;
		exitOnAirborne = true;
		useDashSpeed = true;
		enterSound = "ridedash";
	}

	public override void update() {
		base.update();
		if (stateFrames >= 48 || !input.isHeld(Control.Dash, player)) {
			ride.changeToIdleOrFall(transitionSprite: "dash_stop");
			return;
		}
		if (ride.canMove()) {
			ride.moveXY(ride.getDashSpeed() * ride.xDir, 0);
		}
		dustTime += ride.speedMul;
		if (dustTime > 6) {
			new Anim(
				ride.pos.addxy(ride.xDir * -15, 0), "dust", ride.xDir,
				player.getNextActorNetId(), true, sendRpc: true
			);
			dustTime = 0;
		}
		if (input.isPressed(Control.Shoot, player) && !ride.sprite.name.Contains("punch_dash")) {
			ride.changeSpriteFromName("punch_dash", false);
		}
		if (ride.sprite.name.Contains("punch_dash") && ride.isAnimOver()) {
			ride.changeSpriteFromName("dash", false);
		}
	}

	public override void onEnter(RideArmorState oldState) {
		base.onEnter(oldState);
		ride.isDashing = true;

		int ixDir = input.getXDir(player);
		if (ixDir != 0 && ride.canTurn()) {
			ride.xDir = ixDir;
		}
	}
}

// Generic punch.
public class RAAttack : RideArmorState {
	public RAAttack(string transitionSprite = "") : base("punch", transitionSprite: transitionSprite) {
		landSprite = "punch";
		airSprite = "punch_air";
		airMove = true;
		useDashSpeed = true;
		canJump = true;
		canStopJump = true;
	}

	public override void update() {
		base.update();

		if (ride.isAnimOver()) {
			ride.changeToIdleOrFall();
		}
	}
}

public class RATaunt : RideArmorState {
	public RATaunt() : base("taunt") {
		attackCtrl = true;
		normalCtrl = true;
	}
}
