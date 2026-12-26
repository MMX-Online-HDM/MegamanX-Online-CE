using System;
using SFML.Graphics;

namespace MMXOnline;

public class VileState : CharState {
	public Vile vile = null!;

	public VileState(
		string sprite, string shootSprite = "", string attackSprite = "",
		string transitionSprite = "", string transShootSprite = ""
	) : base(
		sprite, shootSprite, attackSprite, transitionSprite, transShootSprite
	) {
	}
	
	public override void onEnter(CharState oldState) {
		vile = character as Vile ?? throw new NullReferenceException();
		base.onEnter(oldState);
	}
}

public class CallDownMech : VileState {
	public RideArmor rideArmor;
	public bool isNew;

	public CallDownMech(RideArmor rideArmor, bool isNew, string transitionSprite = "") : base("call_down_mech", "", "", transitionSprite) {
		this.rideArmor = rideArmor;
		this.isNew = isNew;
		superArmor = true;
	}

	public override void update() {
		base.update();
		if (rideArmor == null || rideArmor.destroyed || stateTime > 4) {
			character.changeToIdleOrFall();
			return;
		}

		if (rideArmor.state is not RACalldown) {
			if (vile.isVileMK5 != true && character.pos.distanceTo(rideArmor.pos) <= 8) {
				rideArmor.setPilot(character);
			} else {
				character.changeToIdleOrFall();
			}
		}
	}

	public override void onEnter(CharState oldState) {
		base.onEnter(oldState);
		rideArmor.changeState(new RACalldown(character.pos, isNew));
		rideArmor.xDir = character.xDir;
	}
}

public class VileRevive : VileState {
	public float radius = 200;
	public Anim? drDopplerAnim;
	public bool toPenta;
	public bool flagsSet;

	public VileRevive(bool toPenta) : base(toPenta ? "revive_to5" : "revive") {
		invincible = true;
		statusEffectImmune = true;
		this.toPenta = toPenta;
	}

	public override void update() {
		base.update();
		if (radius >= 0) {
			radius -= Global.spf * 150;
		}
		if (character.frameIndex < 2) {
			if (Global.flFrameCount % 4 < 2) {
				character.addRenderEffect(RenderEffectType.Flash);
			} else {
				character.removeRenderEffect(RenderEffectType.Flash);
			}
		} else {
			character.removeRenderEffect(RenderEffectType.Flash);
		}
		if ((character.frameIndex >= 7 || character.isAnimOver()) && !once) {
			character.playSound("ching");
			character.alive = true;
			character.health = 1;
			character.addHealth(character.maxHealth);
			once = true;
		}
		if (character.isAnimOver()) {
			setFlags();
			character.changeState(character.getFallState(), true);
		}
	}

	public void setFlags() {
		if (flagsSet) {
			return;
		}
		flagsSet = true;
		if (toPenta) {
			if (vile.isVileMK2) {
				vile.isExForm = true;
			} else {
				vile.isPuppeteer = true;
			}
			vile.vileForm = 2;
		}
		else {
			if (vile.isVileMK5) {
				vile.isExForm = true;
			}
			vile.vileForm = 1;
		}
		if (vile.isPuppeteer && vile.linkedRideArmor != null) {
			vile.linkedRideArmor.isPenta = true;
			vile.linkedRideArmor.heal(player, vile.linkedRideArmor.maxHealth, false);
		}
	}

	public override void onEnter(CharState oldState) {
		base.onEnter(oldState);
		//character.setzIndex(ZIndex.Foreground);
		character.clenaseAllDebuffs();
		character.alive = true;
		character.playSound("revive");
		character.addMusicSource("demo_X3", character.getCenterPos(), false, loop: false);
		if (!toPenta || vile.isVileMK2) {
			drDopplerAnim = new Anim(
				character.pos.addxy(30 * character.xDir, -15), "drdoppler", -character.xDir, null, false
			);
			drDopplerAnim.blink = true;
		} else {
			drDopplerAnim = new Anim(character.pos.addxy(30 * character.xDir, -15), "vilemk5_lumine", character.xDir, null, false);
			drDopplerAnim.blink = true;
		}
	}

	public override void onExit(CharState? newState) {
		base.onExit(newState);
		character.useGravity = true;
		setFlags();
		character.removeRenderEffect(RenderEffectType.Flash);
		Global.level.delayedActions.Add(new DelayedAction(() => { character.destroyMusicSource(); }, 0.75f));
		character.alive = true;
		drDopplerAnim?.destroySelf();
		if (character != null) {
			character.invulnTime = 0.5f;
			character.maxInvulnTime = character.invulnTime;
		}
	}

	public override void render(float x, float y) {
		base.render(x, y);
		if (!character.ownedByLocalPlayer) return;

		if (radius <= 0) return;
		Point pos = character.getCenterPos();
		DrawWrappers.DrawCircle(pos.x + x, pos.y + y, radius, false, Color.White, 5, character.zIndex + 1, true, Color.White);
	}
}

public class VileHover : VileState {
	public SoundWrapper? soundh;
	public Point flyVel;
	float flyVelAcc = 500;
	float flyVelMaxSpeed = 200;
	public float fallY;

	public VileHover(string transitionSprite = "") : base("hover", "hover_shoot", transitionSprite) {
		exitOnLanding = true;
		attackCtrl = true;
		normalCtrl = true;
		useDashJumpSpeed = true;
	}

	public override void update() {
		base.update();

		if (character.flag != null) {
			character.changeToIdleOrFall();
			return;
		}

		if (vile.vileHoverTime > vile.vileMaxHoverTime) {
			vile.vileHoverTime = vile.vileMaxHoverTime;
			character.changeToIdleOrFall();
			return;
		}

		if (character.charState is not VileHover) return;

		if (Global.level.checkTerrainCollisionOnce(character, 0, -character.gravitySign()) != null &&
			character.vel.y * character.gravitySign() < 0
		) {
			character.vel.y = 0;
		}

		Point move = getHoverMove();

		if (!character.sprite.name.EndsWith("cannon_air") || character.sprite.time > 0.1f) {
			if (MathF.Abs(move.x) > 75 && !character.isUnderwater()) {
				sprite = "hover_forward";
				shootSprite = "hover_forward_shoot";
				character.changeSpriteFromNameIfDifferent(
					vile.shootAnimTime > 0 ? shootSprite : sprite, false
				);
			} else {
				sprite = "hover";
				shootSprite = "hover_shoot";
				character.changeSpriteFromNameIfDifferent(
					vile.shootAnimTime > 0 ? shootSprite : sprite, false
				);
			}
		}

		if (move.magnitude > 0) {
			character.move(move);
		}

		if (character.isUnderwater()) {
			character.frameIndex = 0;
			character.frameSpeed = 0;
		}
		if (base.player.input.isHeld("jump", base.player) && !once) {
			once = true;
			soundh = character.playSound("vileHover", forcePlay: false, sendRpc: false);
		}
	}

	public Point getHoverMove() {
		bool isSoftLocked = character.isSoftLocked() || vile.puppeteerLocked;
		bool isJumpHeld = !isSoftLocked && player.input.isHeld(Control.Jump, player) && character.pos.y > -5;

		Point inputDir =  player.input.getInputDir(player);
		inputDir.y = isJumpHeld ? -1 : 0;
		if (inputDir.x != 0) { character.xDir = (int)inputDir.x; }
		if (isSoftLocked) {
			inputDir = Point.zero;
		}

		if (!isSoftLocked && (inputDir.y == 0 || character.gravityWellModifier > 1)) {		
			if (character.frameIndex >= character.sprite.loopStartFrame) {
				character.frameIndex = character.sprite.loopStartFrame;
				character.frameSpeed = 0;
			}
			character.addGravity(ref fallY);
		} else {
			character.frameSpeed = 1;
			fallY = Helpers.lerp(fallY, 0, Global.spf * 10);
			if (isSoftLocked) {
				vile.vileHoverTime += Global.spf / 2f;
			} else {
				vile.vileHoverTime += Global.spf;
			}
		}

		if (inputDir.isZero()) {
			flyVel = Point.lerp(flyVel, Point.zero, Global.spf * 5f);
		} else {
			float ang = flyVel.angleWith(inputDir);
			float modifier = Math.Clamp(ang / 90f, 1, 2);

			flyVel.inc(inputDir.times(Global.spf * flyVelAcc * modifier));
			if (flyVel.magnitude > flyVelMaxSpeed) {
				flyVel = flyVel.normalize().times(flyVelMaxSpeed);
			}
		}

		var hit = character.checkCollision(flyVel.x * Global.spf, flyVel.y * Global.spf);
		if (hit != null && !hit.isGroundHit()) {
			flyVel = flyVel.subtract(flyVel.project(hit.getNormalSafe()));
		}

		return flyVel.addxy(0, fallY);
	}

	public override void onEnter(CharState oldState) {
		base.onEnter(oldState);
		character.useGravity = false;
		if (vile.hasSpeedDevil) {
			flyVelMaxSpeed *= 1.1f;
			flyVelAcc *= 1.1f;
		}

		float flyVelX = 0;
		if (character.deltaPos.x != 0) {
			flyVelX = character.xDir * character.getDashOrRunSpeed() * 0.5f * 60;
		}

		float flyVelY = 0;
		if (character.vel.y < 0) {
			flyVelY = character.vel.y;
		}

		flyVel = new Point(flyVelX, flyVelY);
		if (flyVel.magnitude > flyVelMaxSpeed) flyVel = flyVel.normalize().times(flyVelMaxSpeed);

		if (character.vel.y > 0) {
			fallY = character.vel.y;
		}

		character.isDashing = false;
		character.stopMoving();
	}

	public override void onExit(CharState? newState) {
		base.onExit(newState);
		character.useGravity = true;
		character.sprite.restart();
		character.stopMoving();
		if (soundh != null && !soundh.deleted) {
			soundh.sound?.Stop();
			soundh = null;
		}
		RPC.stopSound.sendRpc("vileHover", character.netId);

	}
}
