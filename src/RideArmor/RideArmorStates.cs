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
	public Character? pilot => ride.character;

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
	public bool useDashJumpSpeed;
	public bool forceAirborne;
	public bool once;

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
		if (!newState.useDashJumpSpeed || ride.grounded && ride.vel.y >= 0) {
			ride.isDashing = false;
		}
		if (newState is not RADash &&
			newState is not RAJump &&
			newState is not RAFall &&
			newState is not RAJumpStart &&
			!(newState?.useDashJumpSpeed == true && (!ride.grounded || ride.vel.y < 0))
		) {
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
			ride.frameSpeed = 1;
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
	public RACalldown(Point pos, bool isNew) : base("idle") {
	}
}

public class RADeactive : RideArmorState {
	public RADeactive(string transitionSprite = "deactivating") : base("deactive", transitionSprite: transitionSprite) {
		immuneToAll = true;
    }

	public override void update() {
		base.update();
		ride.destroyHoverAnim();
	}

	public override void onEnter(RideArmorState oldState) {
		base.onEnter(oldState);
		if (ride.isAnimOver()) {
			ride.changeSpriteFromName("deactive", false);
		}
		if (ride.character != null) {
			ride.character.changeState(pilot?.getFallState() ?? new Fall(), true);
			ride.ejectPilot(pilot);
		}
	}

	public override void onExit(RideArmorState? newState) {
		base.onExit(newState);
		ride.manualShutdown = false;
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
				ride.changeState(new RAWalk());
			}
		}
	}
	public override void onEnter(RideArmorState oldState) {
		base.onEnter(oldState);
		ride.landingSmokeAnim();
	}
}

public class RAWalk : RideArmorState {
	public RAWalk(string transitionSprite = "") : base("run", transitionSprite: transitionSprite) {
		normalCtrl = true;
		attackCtrl = true;
		exitOnAirborne = true;
	}

	public override void update() {
		base.update();
		int ixDir = input.getXDir(player);
		if (ixDir == 0 || !ride.canMove()) {
			ride.changeState(new RAIdle());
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
		useGravity = true;
	}

	public override void update() {
		base.update();
		if (ride.isAnimOver()) {
			ride.changeState(new RAJump());
		}
		if (ride.isDashing) {
			ride.moveXY(ride.getDashSpeed() * ride.xDir, 0);
		}
	}
}

public class RAJump : RideArmorState {
	public RAJump() : base("jump") {
		normalCtrl = true;
		attackCtrl = true;
		airMove = true;
		useDashJumpSpeed = true;
		canStopJump = true;
		exitOnLanding = true;
	}
	public override void onEnter(RideArmorState oldState) {
		base.onEnter(oldState);
		ride.useGravity = true;
		ride.vel.y = -ride.getJumpPower();
	}

	public override void update() {
		base.update();
		if (ride.vel.y * ride.gravitySign() >= 0) {
			ride.changeState(new RAFall());
		}
	}
}

public class RAFall : RideArmorState {
	public RAFall() : base("fall") {
		normalCtrl = true;
		attackCtrl = true;
		airMove = true;
		useDashJumpSpeed = true;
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
	public float dustTime;

	public RADash(string dashInput) : base("dash") {
		this.dashInput = dashInput;
		normalCtrl = true;
		attackCtrl = true;
		exitOnAirborne = true;
		useDashJumpSpeed = true;
		enterSound = "ridedash";
	}

	public override void update() {
		base.update();
		if (stateFrames >= 36 || !input.isHeld(Control.Dash, player)) {
			ride.changeToIdleOrFall(transitionSprite: "dash_stop");
			return;
		}
		if (ride.canMove()) {
			ride.moveXY(ride.getDashSpeed() * ride.xDir, 0);
		}
		dustTime += ride.speedMul;
		if (dustTime > 6) {
			new Anim(
				ride.pos.addxy(ride.xDir * -15, -4), "dust", ride.xDir,
				player.getNextActorNetId(), true, sendRpc: true
			);
			dustTime = 0;
		}
		if (input.isPressed(Control.Shoot, player) && !ride.sprite.name.Contains("attack_dash")) {
			ride.changeSpriteFromName("attack_dash", false);
			
		}
		if (ride.sprite.name.Contains("attack_dash") && ride.isAnimOver()) {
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
public class RAAttack : RideArmorState {
	public RAAttack(string transitionSprite = "") : base("attack", transitionSprite: transitionSprite) {
		airSprite = "attack_air";
		airMove = true;
		useDashJumpSpeed = true;
		canJump = true;
		canStopJump = true;
	}
	public override void update() {
		base.update();
		if (!ride.grounded) {
			canJump = false;
			exitOnLanding = true;
			ride.changeSpriteFromName("attack_air", false);
		}
		if (ride.isAnimOver()) {
			ride.changeToIdleOrFall();
		}
	}
	public override void onEnter(RideArmorState oldState) {
		base.onEnter(oldState);
		if (!ride.grounded) {
			ride.changeSpriteFromName("attack_air", true);
			exitOnLanding = true;
			canJump = false;
		}
	}
}
public class RATaunt : RideArmorState {
	public RATaunt() : base("taunt") {
		attackCtrl = true;
		normalCtrl = true;
	}
}
