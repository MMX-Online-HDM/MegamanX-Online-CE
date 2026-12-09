using System;
using System.Collections.Generic;
using System.Linq;
using SFML.Graphics;

namespace MMXOnline;

// Hawk code code in a ways multiples RA can have it.
public class RaHawkFlyModule {
	public float flySpeed = -1.75f * 60;
	public float timeLeft;
	public float maxTime = 150;

	public virtual void update(RideArmor ride) {
		// Disable if we have a flag or out of ammo.
		if (ride.grounded || !ride.state.normalCtrl ||
			ride.pilot?.flag != null || timeLeft <= 0 ||
			!ride.input.isHeld(Control.Jump, ride.player)
		) {
			// Reload fly time.
			if (ride.grounded) {
				timeLeft = Math.Clamp(timeLeft + ride.speedMul * 2, 0, maxTime);
			}
			ride.hoverExhaust?.destroySelf();
			ride.hoverExhaust = null;
			return;
		}
		// Use fly if our speed is less than it.
		if (ride.pos.y > -5 && ride.vel.y > flySpeed) {
			timeLeft -= ride.speedMul;
			ride.vel.y = flySpeed;

			ride.hoverExhaust ??= new Anim(
				ride.hoverExhaustPos(), ride.hoverExhaustAnim(),
				ride.xDir, ride.player.getNextActorNetId(), false
			);
		}
		if (ride.hoverExhaust != null) {
			ride.hoverExhaust.setzIndex(ZIndex.Character - 100);
			ride.hoverExhaust.visible = Global.isOnFrameCycle(4);
			ride.hoverExhaust.changePos(ride.hoverExhaustPos());
		}
	}
}

// Frog swim code in a ways multiples RA can have it.
public class RaFrogSwimModule {
	public float swimMaxTime = 300f;
	public float swimVel = -2.5f * 60f;
	public float waterExitJumpVel = -7 * 69;
	public float dashExitMultiplier = 1.5f;
	public float swimBounceCooldown = 3;
	public float swimTime;
	public float bounceSwimTime;
	public bool isSwimming;
	public bool lastFrameWasUnderwater;

	public virtual void update(RideArmor ride) {
		// Timers.
		Helpers.decrementFrames(ref bounceSwimTime);
		if (ride.grounded && swimTime > 0) {
			Helpers.decrementFrames(ref swimTime);
		}
		// Activation checks.
		if (ride.pilot?.flag != null ||
			!ride.input.isHeld(Control.Jump, ride.player) ||
			ride.vel.y <= swimVel
		) {
			return;
		}
		// Main swim logic.
		bool isUnderwater = ride.isUnderwater();
		if (isUnderwater) {
			handleUnderwaterMovement(ride);
		} else {
			handleWaterExit(ride);
		}
		if (ride.sprite.name == ride.getSprite("fall") || ride.sprite.name == ride.getSprite("jump")) {
			ride.changeSpriteFromName("swim", false);
		}
		lastFrameWasUnderwater = isUnderwater;
	}
	
	// Regular swimming.
	private void handleUnderwaterMovement(RideArmor ride) {
		if (swimTime >= swimMaxTime || !ride.state.normalCtrl) {
			isSwimming = false;
			return;
		}
		isSwimming = ride.input.isHeld(Control.Jump, ride.player);

		if (isSwimming && bounceSwimTime <= 0) {
			swimTime += ride.speedMul;
			ride.vel.y = -swimVel;
			bounceSwimTime = ride.speedMul * swimBounceCooldown;
		}
	}

	// When the ride exits the water via swimming.
	private void handleWaterExit(RideArmor ride) {
		isSwimming = false;

		bool justExitedWater = lastFrameWasUnderwater;
		bool holdingJump = ride.input.isHeld(Control.Jump, ride.player);

		if (justExitedWater && holdingJump) {
			float exitVel = waterExitJumpVel;
			if (ride.input.isHeld(Control.Dash, ride.player)) {
				exitVel *= dashExitMultiplier;
			}
			ride.vel.y = exitVel;
		}
	}
}
