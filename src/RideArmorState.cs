using System;
using System.Collections.Generic;
using System.Linq;
using SFML.Graphics;

namespace MMXOnline;

public class RideArmorState2 {
	public string sprite;
	public string defaultSprite;
	public string attackSprite;
	public string shootSprite;
	public string transitionSprite;
	public string transShootSprite;
	public string shootSpriteEx => (
		(transShootSprite != "" && inTransition()) ?
		transShootSprite :
		shootSprite
	);
	public Point? busterOffset;
	public RideArmor2 rideArmor = null!;
	public Character? character { get { return rideArmor?.character; } }
    public string landSprite = "";
	public string airSprite = "";
	public float stateTime;
	public float stateFrames;
	public string enterSound = "";
	public float framesJumpNotHeld = 0;
    public bool once;
	public bool useGravity = true;
    public bool? wasGrounded = null;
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
	public bool exitOnLanding;
	public bool exitOnAirborne;
	public bool useDashJumpSpeed;
	public bool forceAirborne;
	public SpecialStateIds specialId;

    // For grab states (I am grabber)
	public bool isGrabbing;
	// For grabbed states (I am the grabbed)
	public float grabTime = 4;

    public RideArmorState2(
		string sprite,
		string shootSprite = "",
		string attackSprite = "",
		string transitionSprite = "",
		string transShootSprite = "",
        string? carrySprite = null
	) {
		this.sprite = string.IsNullOrEmpty(transitionSprite) ? sprite : transitionSprite;
		this.transitionSprite = transitionSprite;
		this.transShootSprite = transShootSprite;
		defaultSprite = sprite;
		this.shootSprite = shootSprite;
		this.attackSprite = attackSprite;
		stateTime = 0;
	}
    public virtual void update() {
		stateTime += Global.spf;
		if (!rideArmor.ownedByLocalPlayer) {
			return;
		}
		if (inTransition()) {
			rideArmor.frameSpeed = 1;
			if (rideArmor.isAnimOver() && !Global.level.gameMode.isOver) {
				sprite = defaultSprite;
				if (rideArmor.shootAnimTime > 0 && shootSprite != "") {
					rideArmor.changeSpriteFromName(shootSprite, true);
				} else {
					rideArmor.changeSpriteFromName(sprite, true);
				}
			}
		}
	}
    public virtual void preUpdate() {
		wasGrounded = rideArmor.grounded;
	}
    public virtual void postUpdate() {
		airTrasition();
	}
    public void groundCodeWithMove() {
		if (player == null) return;
        if (player.input.isHeld(Control.Left, player) || player.input.isHeld(Control.Right, player)) {
            if (player.input.isHeld(Control.Left, player)) rideArmor?.character?.xDir = -1;
            if (player.input.isHeld(Control.Right, player)) rideArmor?.character?.xDir = 1;
            if (rideArmor?.canMove() == true) rideArmor.changeState(rideArmor.getRunState());
        }
	}
	public bool canUseShootAnim() {
		return !string.IsNullOrEmpty(shootSprite);
	}
	public bool canAttack() {
		return !string.IsNullOrEmpty(attackSprite) && rideArmor.character != null && !rideArmor.character.isInvulnerable(factorHyperMode: true);
	}
	public Player? player {
		get {
			Player? charPlayer = character?.player;
			if (charPlayer != null) {
				return charPlayer;
			} else if (rideArmor.ownedByMK5) {
				return rideArmor.netOwner;
			}
			return null;
		}
	}
    public virtual void onEnter(RideArmorState2 oldState) {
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
		if (this is not RideJump && (!oldState.canStopJump || oldState.stoppedJump)) {
			stoppedJump = true;
		}
	}
    public virtual void onExit(RideArmorState2? newState) {
		if (!useGravity) {
			rideArmor.useGravity = true;
		}
		// Stop the dash speed on transition to any frame except jump/fall (dash lingers in air) or dash itself
		if (newState is not RideDash &&
			newState is not RideJump &&
			newState is not RideFall &&
			newState is not RideJumpStart &&
			!(newState?.useDashJumpSpeed == true && (!rideArmor.grounded || rideArmor.vel.y < 0))
		) {
			rideArmor.isDashing = false;
		}
		rideArmor.onExitState(this, newState);
	}
    public virtual bool canExit(RideArmor2 rideArmor, RideArmorState2 newState) {
		return true;
	}
	public virtual bool canEnter(RideArmor2 rideArmor) {
		return true;
	}
	public bool inTransition() {
		return (
			!string.IsNullOrEmpty(transitionSprite) &&
			(sprite == transitionSprite || sprite == transShootSprite)
		);
	}
    public virtual void airTrasition() {
		if (airSprite != "" && !rideArmor.grounded && wasGrounded != false && sprite == landSprite) {
			sprite = airSprite;
			int oldFrameIndex = rideArmor.sprite.frameIndex;
			float oldFrameTime = rideArmor.sprite.frameTime;
			rideArmor.changeSpriteFromName(sprite, false);
			if (oldFrameIndex < rideArmor.sprite.totalFrameNum) {
				rideArmor.sprite.frameIndex = oldFrameIndex;
				rideArmor.sprite.frameTime = oldFrameTime;
			} else {
				rideArmor.sprite.frameIndex = rideArmor.sprite.totalFrameNum - 1;
				rideArmor.sprite.frameTime = rideArmor.sprite.getCurrentFrame().duration;
			}
		} else if (landSprite != "" && rideArmor.grounded && wasGrounded != true && sprite == airSprite) {
			rideArmor.playAltSound("land", sendRpc: true, altParams: "larmor");
			sprite = landSprite;
			int oldFrameIndex = rideArmor.sprite.frameIndex;
			float oldFrameTime = rideArmor.sprite.frameTime;
			rideArmor.changeSpriteFromName(sprite, false);
			if (oldFrameIndex < rideArmor.sprite.totalFrameNum) {
				rideArmor.sprite.frameIndex = oldFrameIndex;
				rideArmor.sprite.frameTime = oldFrameTime;
			} else {
				rideArmor.sprite.frameIndex = rideArmor.sprite.totalFrameNum - 1;
				rideArmor.sprite.frameTime = rideArmor.sprite.getCurrentFrame().duration;
			}
		}
	}
    public virtual void render(float x, float y) {
	}
}
public class RideDeactive : RideArmorState2 {
	public RideDeactive(string transitionSprite = "deactivating") : base("deactive", "", "", transitionSprite) {
        invincible = true;
		statusEffectImmune = true;
    }

	public override void update() {
		base.update();
		rideArmor.destroyHoverAnim();
	}

	public override void onEnter(RideArmorState2 oldState) {
		base.onEnter(oldState);
		if (rideArmor.isAnimOver()) {
			rideArmor.changeSpriteFromName("deactive", false);
		}
		if (rideArmor.character != null) {
			rideArmor.character.changeState(character?.getFallState() ?? new Fall(), true);
			rideArmor.removeCharacter();
		}
	}

	public override void onExit(RideArmorState2? newState) {
		base.onExit(newState);
		rideArmor.manualDisabled = false;
	}
}
public class RideActivating: RideArmorState2 {
	public RideActivating() : base("activating") {
        invincible = true;
		statusEffectImmune = true;
    }

	public override void update() {
		base.update();
		if (rideArmor.isAnimOver()) {
			rideArmor.changeToIdleOrFall();
		}
	}
}
public class RideIdle : RideArmorState2 {
	public RideIdle(string transitionSprite = "") : base("idle", shootSprite: "attack", transitionSprite) {
		exitOnAirborne = true;
		attackCtrl = true;
		normalCtrl = true;
	}
	public override void update() {
		base.update();
		groundCodeWithMove();
	}
	public override void onEnter(RideArmorState2 oldState) {
		base.onEnter(oldState);
		rideArmor.dashedInAir = 0;
		rideArmor.landingSmokeAnim();

	}
}
public class RideRun : RideArmorState2 {
	public RideRun(string transitionSprite = "") : base("run", transitionSprite: transitionSprite) {
		exitOnAirborne = true;
		attackCtrl = true;
		normalCtrl = true;
	}

	public override void update() {
		if (player == null) return;
		base.update();
		Point move = new Point(0, 0);
		float runSpeed = rideArmor.getRunSpeed();
		int ixDir = player.input.getXDir(player);
		if (ixDir != 0) {
			if (rideArmor.canTurn()) { rideArmor.xDir = ixDir; }
			if (rideArmor.canMove()) { move.x = runSpeed * ixDir; }
		}
		if (move.magnitude > 0) {
			rideArmor.movePoint(move);
		} else {
			rideArmor.changeToIdleOrFall();
		}
	}
}
public class RideDash: RideArmorState2 {
	public float dashTime;
	public float dustTime;
	public string initialDashButton;
	public int dashDir;
	public bool stop;
	public int initialDashDir;
	public RideDash(string initialDashButton) : base("dash") {
		attackCtrl = true;
		normalCtrl = true;
		this.initialDashButton = initialDashButton;
		enterSound = "ridedash";
	}

	public override void onEnter(RideArmorState2 oldState) {
		base.onEnter(oldState);
		rideArmor.isDashing = true;
		dashDir = rideArmor.xDir;
		rideArmor.vel.x = 0;
	}

	public override void update() {
		base.update();
		if (player == null) return;

		dashTime += rideArmor.speedMul;
		dustTime += rideArmor.speedMul;

		int inputXDir = player.input.getXDir(player);
		bool dashHeld = player.input.isHeld(initialDashButton, player);

		if (!dashHeld) {
			stop = true;
		}
		if (dashTime > 90 && !stop) {
			rideArmor.isDashing = false;
			dashTime = 0;
			stop = true;
		}

		if (dashTime < 4 || stop) {
			if (inputXDir != 0 && inputXDir != dashDir && rideArmor.canTurn()) {
				rideArmor.xDir = inputXDir;
				dashDir = rideArmor.xDir;
			}
		}

		if (!stop || dashHeld) {
			rideArmor.moveXY(rideArmor.getDashSpeed() * dashDir, 0);
		} else if (stop && inputXDir != 0) {
			rideArmor.vel.x = 0;
			rideArmor.changeState(rideArmor.getRunState(), true);
			return;
		}
		if (!stop && inputXDir != 0 && inputXDir != dashDir) {
			stop = true;
		}

		if ((stop && rideArmor.isAnimOver()) || dashTime >= 90) {
			rideArmor.changeToIdleOrFall(transitionSprite: "dash_stop");
			rideArmor.vel.x = 0;
			return;
		}
		
		if (rideArmor.shootPressed && !rideArmor.sprite.name.Contains("attack_dash")) {
			rideArmor.changeSpriteFromName("attack_dash", false);
			
		}
		if (rideArmor.sprite.name.Contains("attack_dash") && rideArmor.isAnimOver()) {
			rideArmor.changeSpriteFromName("dash", false);
		}
		if (!rideArmor.grounded) {
			rideArmor.dashedInAir++;
			rideArmor.changeToIdleOrFall();
			return;
		}
		// Dust effect.
		if (dustTime >= 6 && !rideArmor.isUnderwater()) {
			dustTime = 0;
			new Anim(
				rideArmor.getDashDustEffectPos(dashDir),
				"dust", dashDir, player.getNextActorNetId(), true,
				sendRpc: true
			);
		}
	}
}
public class RideAirDash: RideArmorState2 {
	public float dashTime;
	public string initialDashButton;
	public int dashDir;
	public bool stop;
	public int initialDashDir;
	public RideAirDash(string initialDashButton) : base("dash") {
		attackCtrl = true;
		normalCtrl = true;
		useGravity = false;
		this.initialDashButton = initialDashButton;
		enterSound = "dash";
	}

	public override void onEnter(RideArmorState2 oldState) {
		base.onEnter(oldState);
		rideArmor.isDashing = true;
		rideArmor.dashedInAir++;
		rideArmor.useGravity = false;
		dashDir = rideArmor.xDir;
	}
	public override void onExit(RideArmorState2 newState) {
		base.onExit(newState);
		rideArmor.useGravity = true;
	}

	public override void update() {
		base.update();
		if (player == null) return;

		bool dashHeld = player.input.isHeld(initialDashButton, player);
		dashTime += rideArmor.speedMul;

		int inputXDir = player.input.getXDir(player);

		if (!dashHeld) {
			stop = true;
		}
		if (dashTime > 90 && !stop) {
			rideArmor.isDashing = false;
			dashTime = 0;
			stop = true;
		}

		if (dashTime < 4 || stop) {
			if (inputXDir != 0 && inputXDir != dashDir && rideArmor.canTurn()) {
				rideArmor.xDir = inputXDir;
				dashDir = rideArmor.xDir;
			}
		}

		if (!stop || dashHeld) {
			rideArmor.moveXY(rideArmor.getDashSpeed() * dashDir, 0);
		} else if (stop && inputXDir != 0) {
			rideArmor.changeToIdleOrFall(transitionSprite: "dash_stop");
			return;
		}
		if (!stop && inputXDir != 0 && inputXDir != dashDir) {
			stop = true;
		}
		if (stop && rideArmor.isAnimOver()) {
			rideArmor.changeToIdleOrFall(transitionSprite: "dash_stop");
			return;
		}
		if (rideArmor.shootPressed && !rideArmor.sprite.name.Contains("attack_dash")) {
			rideArmor.changeSpriteFromName("attack_dash", false);
			
		}
		if (rideArmor.sprite.name.Contains("attack_dash") && rideArmor.isAnimOver()) {
			rideArmor.changeSpriteFromName("dash", false);
		}
	}
}
public class RideJumpStart : RideArmorState2 {
	public RideJumpStart() : base("jump_start") {
		attackCtrl = true;
		normalCtrl = true;
		useGravity = true;
	}

	public override void update() {
		base.update();
		if (rideArmor.isAnimOver()) {
			rideArmor.changeState(new RideJump(), true);
		}
		if (rideArmor.isDashing) {
			rideArmor.moveXY(rideArmor.getDashSpeed() * rideArmor.xDir, 0);
		}
	}
}
public class RideJump : RideArmorState2 {
	public RideJump() : base("jump") {
		exitOnLanding = true;
		useDashJumpSpeed = true;
		airMove = true;
		canStopJump = true;
		attackCtrl = true;
		normalCtrl = true;
		useGravity = true;
		enterSound = "ridejump";
	}
	public override void onEnter(RideArmorState2 oldState) {
		base.onEnter(oldState);
		rideArmor.useGravity = true;
		rideArmor.vel.y = -rideArmor.getJumpPower();
	}
	public override void update() {
		base.update();
		if (rideArmor.vel.y > 0) {
			rideArmor.changeState(rideArmor.getFallState());
			return;
		}
	}
}
public class RideFall : RideArmorState2 {
	public RideFall() : base("fall") {
		exitOnLanding = true;
		useDashJumpSpeed = true;
		airMove = true;
		canStopJump = false;
		attackCtrl = true;
		normalCtrl = true;
	}

	public override void onExit(RideArmorState2 newState) {
		base.onExit(newState);
		rideArmor.useGravity = true;
	}
}
public class RideTaunt : RideArmorState2 {
	public RideTaunt() : base("taunt") {
		attackCtrl = true;
		normalCtrl = true;
	}
}
public class RideCalldown : RideArmorState2 {
	const float warpHeight = 150;
	float origYPos;
	int phase = 0;
	Point summonPos;
	bool isNew;
	public RideCalldown(Point summonPos, bool isNew) : base("vile_warp_beam2") {
		this.summonPos = summonPos;
		this.isNew = isNew;
		enterSound = "warpIn";
	}

	public override void update() {
		base.update();
		if (phase == 0) {
			rideArmor.incPos(new Point(0, -Global.spf * 450));
			if (rideArmor.pos.y < origYPos - warpHeight) {
				rideArmor.changePos(summonPos.addxy(0, -warpHeight));
				phase = 1;
			}
		} else if (phase == 1) {
			rideArmor.incPos(new Point(0, Global.spf * 450));
			if (rideArmor.pos.y >= summonPos.y) {
				if (!rideArmor.ownedByMK5) {
					rideArmor.changeState(new RideDeactive(), true);
				} else {
					rideArmor.changeState(new RideIdle(), true);
				}
			}
		}
	}

	public override void onEnter(RideArmorState2 oldState) {
		base.onEnter(oldState);
		rideArmor.vel = Point.zero;
		rideArmor.xIceVel = 0;
		rideArmor.xPushVel = 0;
		rideArmor.xFlinchPushVel = 0;
		rideArmor.useGravity = false;
		origYPos = rideArmor.pos.y;
		if (rideArmor.character != null && !rideArmor.ownedByMK5 && (rideArmor.character as Vile)?.isVileMK5 != true) {
			rideArmor.character.changeState(rideArmor.character.getFallState(), false);
			rideArmor.character.changePos(rideArmor.pos.addxy(0, -10));
			rideArmor.removeCharacter();
		}
		if (isNew) {
			rideArmor.changePos(summonPos.addxy(0, -warpHeight));
			phase = 1;
		}
	}

	public override void onExit(RideArmorState2 newState) {
		base.onExit(newState);
		rideArmor.useGravity = true;
	}
}
public class RideDropIn : RideArmorState2 {
	public bool warpSoundPlayed;
	public Point spawnPos;
	public float yVel;
	public RideDropIn() : base("idle") {
	}

	public override void update() {
		if (character != null) {
			if (!Global.level.mainPlayer.readyTextOver) {
				character.visible = false;
				rideArmor.visible = false;
				rideArmor.frameSpeed = 0;
				return;
			} else {
				character.visible = true;
				rideArmor.visible = true;
				rideArmor.frameSpeed = 1;
			}
		}
		yVel += Global.speedMul * rideArmor.getGravity();
		float yInc = Global.spf * yVel;
		rideArmor.incPos(new Point(0, yInc));
		if (rideArmor.pos.y >= spawnPos.y) {
			rideArmor.shakeCamera(sendRpc: true);
			rideArmor.changePos(new Point(rideArmor.pos.x, spawnPos.y));
			rideArmor.changeState(new RideIdle(rideArmor.sprite.ToString() + "land"), true);
		}
	}

	public override void onEnter(RideArmorState2 oldState) {
		base.onEnter(oldState);
		rideArmor.useGravity = false;
		spawnPos = rideArmor.pos;
		yVel = 0;
		rideArmor.incPos(new Point(0, -150));
	}

	public override void onExit(RideArmorState2 newState) {
		base.onExit(newState);
		if (character != null && player != null) {
			character.invulnTime = player.warpedInOnce ? 2 : 0;
			player.warpedInOnce = true;
		}
		rideArmor.useGravity = true;
		rideArmor.visible = true;
	}
}
public class RideAttack : RideArmorState2 {
	public RideAttack(string transitionSprite = "") : base("attack", transitionSprite) {
		airSprite = "attack_air";
		airMove = true;
		useDashJumpSpeed = true;
		canJump = true;
		canStopJump = true;
	}
	public override void update() {
		base.update();
		if (!rideArmor.grounded) {
			canJump = false;
			exitOnLanding = true;
			rideArmor.changeSpriteFromName("attack_air", false);
		}
		if (rideArmor.isAnimOver()) {
			rideArmor.changeToIdleOrFall();
		}
	}
	public override void onEnter(RideArmorState2 oldState) {
		base.onEnter(oldState);
		if (!rideArmor.grounded) {
			rideArmor.changeSpriteFromName("attack_air", true);
			exitOnLanding = true;
			canJump = false;
			rideArmor.dashedInAir++;
		}
	}
}
public class RideNetLimbo : RideArmorState2 {
	public RideNetLimbo() : base("not_a_real_sprite") {

	}
}