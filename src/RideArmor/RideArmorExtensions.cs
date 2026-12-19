using System;

namespace MMXOnline;

// Hawk hover code in a ways multiples RA can have it.
public class RaHawkFlyModule {
	public float flySpeed = -1.75f * 60;
	public float timeLeft;
	public float maxTime = 300;
	public bool jumpPressed;
	public bool hasFlew;

	public virtual void update(RideArmor ride) {
		// Disable if we have a flag or out of ammo.
		if (ride.grounded || !ride.state.normalCtrl ||
			ride.pilot?.flag != null || timeLeft <= 0 ||
			(!jumpPressed || !ride.input.isHeld(Control.Jump, ride.player)) &&
			!ride.input.isPressed(Control.Jump, ride.player)
		) {
			// Reload fly time.
			if (ride.grounded || !hasFlew) {
				hasFlew = false;
				jumpPressed = false;
				timeLeft = Math.Clamp(timeLeft + ride.speedMul, 0, maxTime);
			}
			ride.hoverExhaust?.destroySelf();
			ride.hoverExhaust = null;
			return;
		}
		// Save for later.
		jumpPressed = true;
		// Use fly if our speed is less than it.
		if (ride.pos.y > -5 && ride.vel.y > flySpeed) {
			timeLeft -= ride.speedMul;
			ride.vel.y = flySpeed;
			hasFlew = true;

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
	public float swimMaxTime = 56;
	public float swimVel = 2.5f * 60;
	public float waterExitJumpVel = 7 * 60;
	public float dashExitMultiplier = 1.5f;
	public float swimBounceCooldown = 3;
	public float swimTime;
	public float bounceSwimTime;
	public bool hasSwim;
	public bool jumpPressed;
	public bool isSwimming;
	public bool lastFrameWasUnderwater;

	public virtual void update(RideArmor ride) {
		// Timers.
		Helpers.decrementFrames(ref bounceSwimTime);
		if ((ride.grounded || !hasSwim) && swimTime < swimMaxTime) {
			hasSwim = false;
			swimTime += ride.speedMul * 0.25f;
			if (swimTime > swimMaxTime) { swimTime = swimMaxTime; }
		}
		// Activation checks.
		if (ride.grounded || ride.pilot?.flag != null ||
			(!jumpPressed || !ride.input.isHeld(Control.Jump, ride.player)) &&
			!ride.input.isPressed(Control.Jump, ride.player)
		) {
			jumpPressed = false;
			return;
		}
		jumpPressed = true;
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
		if (swimTime <= 0 || !ride.state.normalCtrl || ride.grounded) {
			isSwimming = false;
			return;
		}
		isSwimming = ride.input.isHeld(Control.Jump, ride.player);

		if (isSwimming && bounceSwimTime <= 0) {
			hasSwim = true;
			swimTime -= ride.speedMul;
			bounceSwimTime = ride.speedMul * swimBounceCooldown;
			ride.vel.y = -swimVel;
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
			ride.vel.y = -exitVel;
		}
	}
}

public static class RaStompModule {
	public static Func<Projectile> getStompProj(RideArmor ride, int stompId) {
		return () => {
			Projectile proj = ride.getMeleeProjById(stompId, ride.pos);
			proj.globalCollider = new Collider(
				new Rect(0f, 0f, 30, 8).getPoints(),
				false, ride, false, false,
				HitboxFlag.Hitbox, Point.zero
			);
			return proj;
		};
	}
}