using System;
using System.Collections.Generic;
using System.Linq;
using SFML.Graphics;

namespace MMXOnline;
public class Hawk : RideArmor2 {
	public MechHawkStompWeapon stompWeapon = new();
	public MechMissileWeapon missileWeapon = new();
	public float missileCount, missileCount2;
	public float shootCooldown, reload, reload2;
	public bool ignoreAttack;
	public Point? shootPosA => getFirstPOIOrDefault("a", 0);
	public Point? shootPosB => getFirstPOIOrDefault("b", 0);
	public Point? shootPosGrenadeA => getFirstPOIOrDefault("grenade1", 0);
	public Point? shootPosGrenadeB => getFirstPOIOrDefault("grenade2", 0);
	public int grenadesStocked;
	public Hawk(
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

		flyLikeHawk = true;
		grenadesStocked = 3;
		missileCount = 3;

		Global.level.addGameObject(this);

		spriteFrameToSounds["hawk_run/4"] = "ridewalk2X3";
		spriteFrameToSounds["hawk_run/9"] = "ridewalkX3";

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

		Helpers.decrementFrames(ref shootCooldown);

		if (rideArmorState is not HawkShoot and not HawkAirShootDown and not HawkDash) {
			ignoreAttack = false;
		}

		if (missileCount < 3) {
			reload += Global.speedMul;
			if (reload >= 60) {
				missileCount += Global.speedMul;
			}
		} else {
			missileCount = 3;
			reload = 0;
		}

		if (rideArmorState is not RideIdle && !ignoreAttack) {
 			shoot();
		}
	}
	public void shoot() {
		if (shootPressed && 
			shootCooldown <= 0 &&
			missileCount > 0 &&
			shootPosA != null &&
			shootPosB != null &&  
			player != null
		) {
			shootCooldown = 10;
			reload = 0;
			missileCount--;
			new MechMissileProj(missileWeapon, shootPosA.Value, xDir, false, player, player.getNextActorNetId(), rpc: true);
			new MechMissileProj(missileWeapon, shootPosB.Value, xDir, false, player, player.getNextActorNetId(), rpc: true);
			new Anim(shootPosA.Value, "dust", 1, player.getNextActorNetId(), true, true, true) { vel = new Point(0, -100) };
			new Anim(shootPosB.Value, "dust", 1, player.getNextActorNetId(), true, true, true) { vel = new Point(0, -100) };
			playSound("hawkShootX3", forcePlay: false, sendRpc: true);
		}
	}
	public override bool attackCtrl() {
		if (shootPressed && shootCooldown <= 0 && missileCount > 0) {
			if (grounded && rideArmorState is not HawkDash and not RideRun and not RideJumpStart) {
				changeState(new HawkShoot(), true);
				return true;
			} else if (!grounded) {
				if (downHeld) {
					changeState(new HawkAirShootDown(), true);
					return true;
				}
			}
		}
		if (grenadesStocked > 0 && !grounded && specialHeld) {
			changeState(new HawkAirShootGrenade(), true);
		}
		return false;
	}
	public override bool renderAmmo(Point offset, HUDHealthPosition position) {
		Point ammoPosition = GameMode.getHUDHealthPosition(position, false) + offset;
		GameMode.renderAmmo(
			ammoPosition.x + 7, ammoPosition.y,
			71, 60, missileCount * 4, 0, 12, false,
			"hud_weapon_full", "hud_weapon_base",
			ammoDisplayScale: 1
		);
		GameMode.renderAmmo(
			ammoPosition.x, ammoPosition.y,
			59, 47, flyMaxTime - flyTime, 0, flyMaxTime, false,
			"hud_weapon_full", "hud_weapon_base",
			ammoDisplayScale: 16
		);
		return true;
	}
	public override void hawkFlyingCode() {
		if (player == null) return;
		if (flyLikeHawk == false) return;
		if (character?.flag != null) return;

		if (grounded && flyTime > 0) {
			Helpers.decrementFrames(ref flyTime);
		}
		if (flyTime >= flyMaxTime) {
			hawkHovering = false;
			destroyHoverAnim();
			return;
		}
		if (hoverExhaust != null) {
			destroyHoverAnim();
		}
		if (rideArmorState is not RideFall) return;

		if (jumpHeld && pos.y > -5) {
			hawkHovering = true;
		} else {
			hawkHovering = false;
		}

		if (hawkHovering) {
			flyTime += Global.speedMul;
			vel.y = getHoverVelY(-106);
			if (hoverExhaust == null) {
				hoverExhaust = new Anim(pos, "hawk_fly_sprite", xDir, player.getNextActorNetId(), false);
				hoverExhaust.setzIndex(ZIndex.Character - 1);
			}
			if (hoverExhaust != null) {
				hoverExhaust.changePos(hoverExhaustPos());
				if (Global.isOnFrameCycle(4)) {
					hoverExhaust.visible = false;
				} else {
					hoverExhaust.visible = true;
				}
			}
		}
	}
	public override Point hoverExhaustPos() {
		return new Point(pos.x - 19 * xDir, pos.y - 32);
	}
	public override RideArmorState2 getDashState(string dashControl) => new HawkDash(dashControl);
	public override string getSprite(string spriteName) {
		return "hawk_" + spriteName;
	}
	public override string explosionPieceName(string spriteName) {
		return "hawk_" + "pieces";
	}
	public override bool canAirDash() {
		return false;
	}
	public override int getHitboxMeleeId(Collider hitbox) {
		if (player == null) return -1;
		bool canDamage = vel.y > 150;
		if (hitbox.name.Contains("stomp") && canDamage) {
			return (int)MeleeIds.Stomp;
		}
        return -1;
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
			_ => null
		};
	}
	public enum MeleeIds {
		None = -1,
		Stomp
	}
}

public class hawkState : RideArmorState2 {
	public Hawk hawk = null!;
	public hawkState(
		string sprite, string shootSprite = "", string attackSprite = "",
		string transitionSprite = "", string transShootSprite = ""
	) : base(
		sprite, shootSprite, attackSprite, transitionSprite, transShootSprite
	) {
	}
	public override void onEnter(RideArmorState2 oldState) {
		base.onEnter(oldState);
		hawk = rideArmor as Hawk ?? throw new NullReferenceException();
	}
}
public class HawkShoot : hawkState {
	public HawkShoot() : base("attack") {
		exitOnAirborne = true;
		attackCtrl = true;
		normalCtrl = true;
	}
	public override void update() {
		base.update();
		if (!once) {
			hawk.shoot();
		}
		if (rideArmor.isAnimOver()) {
			rideArmor.changeToIdleOrFall();
		}
	}
	public override void onEnter(RideArmorState2 oldState) {
		base.onEnter(oldState);
		hawk.ignoreAttack = true;
	}
	public override void onExit(RideArmorState2 newState) {
		base.onExit(newState);
	}
}
public class HawkAirShootDown : hawkState {
	public HawkAirShootDown() : base("attack_air_down") {
		airMove = true;
		useDashJumpSpeed = true;
		exitOnLanding = true;
	}
	public override void update() {
		base.update();
		if (player == null) return;

		if (hawk.shootPosA != null && hawk.shootPosB != null && !once && rideArmor.sprite.frameIndex == 1) {
			once = true;
			hawk.shootCooldown = 10;
			hawk.reload = 0;
			hawk.missileCount--;
			new MechMissileProj(hawk.missileWeapon, hawk.shootPosA.Value, hawk.xDir, true, player, player.getNextActorNetId(), rpc: true);
			new MechMissileProj(hawk.missileWeapon, hawk.shootPosB.Value, hawk.xDir, true, player, player.getNextActorNetId(), rpc: true);
			new Anim(hawk.shootPosA.Value, "dust", 1, player.getNextActorNetId(), true, true, true) { vel = new Point(0, -100) };
			new Anim(hawk.shootPosB.Value, "dust", 1, player.getNextActorNetId(), true, true, true) { vel = new Point(0, -100) };
			hawk.playSound("hawkShootX3", forcePlay: false, sendRpc: true);
		}

		if (rideArmor.isAnimOver()) {
			rideArmor.changeToIdleOrFall();
		}

	}
	public override void onEnter(RideArmorState2 oldState) {
		base.onEnter(oldState);
		hawk.ignoreAttack = true;
	}
	public override void onExit(RideArmorState2 newState) {
		base.onExit(newState);
	}
}
public class HawkAirShootGrenade : hawkState {
	public HawkAirShootGrenade() : base("attack_air_down2") {
		airMove = true;
		useDashJumpSpeed = true;
		exitOnLanding = true;
	}
	public override void update() {
		base.update();
		if (player == null) return;

		if (rideArmor.isAnimOver()) {
			rideArmor.changeToIdleOrFall();
		}

	}
}
public class HawkDash: hawkState {
	public float dashTime;
	public float dustTime;
	public string initialDashButton;
	public int dashDir;
	public bool stop;
	public int initialDashDir;
	public HawkDash(string initialDashButton) : base("dash") {
		attackCtrl = true;
		normalCtrl = true;
		airMove = true;
		this.initialDashButton = initialDashButton;
		enterSound = "ridedashX3";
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
		
		if (rideArmor.sprite.name.Contains("attack_dash") && rideArmor.isAnimOver()) {
			rideArmor.changeSpriteFromName("dash", false);
		}

		if (rideArmor.shootPressed &&
		 	!rideArmor.sprite.name.Contains("attack_dash") &&
			hawk.shootCooldown <= 0 && 
			hawk.shootPosA != null && 
			hawk.shootPosB != null &&
			hawk.missileCount > 0
		) {
			rideArmor.changeSpriteFromName("attack_dash", true);
			hawk.reload = 0;
			hawk.shootCooldown = 10;
			hawk.missileCount--;
			new MechMissileProj(hawk.missileWeapon, hawk.shootPosA.Value, hawk.xDir, false, player, player.getNextActorNetId(), rpc: true);
			new MechMissileProj(hawk.missileWeapon, hawk.shootPosB.Value, hawk.xDir, false, player, player.getNextActorNetId(), rpc: true);
			new Anim(hawk.shootPosA.Value, "dust", 1, player.getNextActorNetId(), true, true, true) { vel = new Point(0, -100) };
			new Anim(hawk.shootPosB.Value, "dust", 1, player.getNextActorNetId(), true, true, true) { vel = new Point(0, -100) };
			hawk.playSound("hawkShootX3", forcePlay: false, sendRpc: true);	
		}

		if (!rideArmor.grounded) {
			rideArmor.dashedInAir++;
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
	public override void onEnter(RideArmorState2 oldState) {
		base.onEnter(oldState);
		hawk.ignoreAttack = true;
		rideArmor.isDashing = true;
		dashDir = rideArmor.xDir;
		rideArmor.vel.x = 0;
	}
	public override void onExit(RideArmorState2 newState) {
		base.onExit(newState);
	}
}