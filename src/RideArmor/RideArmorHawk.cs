using System;

namespace MMXOnline;

public class RArmorHawk : RideArmor {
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
	public bool shootPressed => player?.input.isPressed(Control.Shoot, player) ?? false;
	public bool downHeld => player?.input.isHeld(Control.Down, player) ?? false;
	public bool specialHeld => player?.input.isHeld(Control.Special1, player) ?? false;
	public bool jumpHeld => player?.input.isHeld(Control.Jump, player) ?? false;
	public RArmorHawk(
		Point pos, Player owner, bool isPlatform, ushort? netId,
		byte? neutralId = null, bool sendRpc = true, bool addToLevel = true
	) : base(
		pos, owner, isPlatform, netId, neutralId, sendRpc, addToLevel
	) {
		cActorId = CActorIds.RideArmorHawk;
		flyLikeHawk = true;
		grenadesStocked = 3;
		missileCount = 3;
		flyMaxTime = 300;
		spriteFrameToSounds["hawk_run/4"] = "ridewalk2X3";
		spriteFrameToSounds["hawk_run/9"] = "ridewalkX3";

		if (sendRpc) {
			RPC.createActor.sendRpc(this, this.owner, null, getSerialExtra());
		}
	}

	public override string getSprite(string spriteName) => $"hawk_{spriteName}";
	public override string explosionPieceName(string spriteName) {
		return "hawk_" + "pieces";
	}

	[RpcCreateActor(CActorIds.RideArmorHawk)]
	public static Actor rpcInvoke(ActorRpcParameters arg) {
		return new RArmorHawk(
			arg.pos, arg.player, arg.extraData[1] == 1,
			arg.netId, arg.extraData[0]
		);
	}

	[CreateLocalActor("ride_armor_h")]
	public static Actor localInvoke(ActorLocalParameters arg, bool sendRpc) {
		return new RArmorHawk(
			arg.pos, arg.player, arg.extraData[0] == 1,
			arg.netId, arg.neutralId, sendRpc
		);
	}
	public override void update() {
		base.update();

		Helpers.decrementFrames(ref shootCooldown);

		if (state is not HawkShoot and not HawkAirShootDown and not HawkDash) {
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

		if (state is not RAIdle && !ignoreAttack) {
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
			if (grounded && state is not HawkDash and not RAWalk and not RAJumpStart) {
				changeState(new HawkShoot());
				return true;
			} else if (!grounded) {
				if (downHeld) {
					changeState(new HawkAirShootDown());
					return true;
				}
			}
		}
		if (grenadesStocked > 0 && !grounded && specialHeld) {
			changeState(new HawkAirShootGrenade());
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
		if (state is not RAFall) return;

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
	public override RideArmorState getDashState(string dashControl) => new HawkDash(dashControl);
	public override int getHitboxMeleeId(Collider hitbox) {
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

public class HawkState : RideArmorState {
	public RArmorHawk hawk = null!;
	public HawkState(
		string sprite, string shootSprite = "",
		string transitionSprite = ""
	) : base(
		sprite, shootSprite, transitionSprite
	) {
	}
	public override void onEnter(RideArmorState oldState) {
		base.onEnter(oldState);
		hawk = ride as RArmorHawk ?? throw new NullReferenceException();
	}
}
public class HawkShoot : HawkState {
	public bool once;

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
		if (hawk.isAnimOver()) {
			hawk.changeToIdleOrFall();
		}
	}
	public override void onEnter(RideArmorState oldState) {
		base.onEnter(oldState);
		hawk.ignoreAttack = true;
	}
}
public class HawkAirShootDown : HawkState {
	public bool once;

	public HawkAirShootDown() : base("attack_air_down") {
		airMove = true;
		canUseDashSpeed = true;
		exitOnLanding = true;
	}

	public override void update() {
		base.update();
		if (player == null) return;

		if (hawk.shootPosA != null && hawk.shootPosB != null && !once && hawk.sprite.frameIndex == 1) {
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

		if (hawk.isAnimOver()) {
			hawk.changeToIdleOrFall();
		}

	}
	public override void onEnter(RideArmorState oldState) {
		base.onEnter(oldState);
		hawk.ignoreAttack = true;
	}
}
public class HawkAirShootGrenade : HawkState {
	public HawkAirShootGrenade() : base("attack_air_down2") {
		airMove = true;
		canUseDashSpeed = true;
		exitOnLanding = true;
	}
	public override void update() {
		base.update();
		if (hawk.isAnimOver()) {
			hawk.changeToIdleOrFall();
		}
	}
}
public class HawkDash: HawkState {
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

		dashTime += hawk.speedMul;
		dustTime += hawk.speedMul;

		int inputXDir = player.input.getXDir(player);
		bool dashHeld = player.input.isHeld(initialDashButton, player);

		if (!dashHeld) {
			stop = true;
		}
		if (dashTime > 90 && !stop) {
			hawk.isDashing = false;
			dashTime = 0;
			stop = true;
		}

		if (dashTime < 4 || stop) {
			if (inputXDir != 0 && inputXDir != dashDir && hawk.canTurn()) {
				hawk.xDir = inputXDir;
				dashDir = hawk.xDir;
			}
		}

		if (!stop || dashHeld) {
			hawk.moveXY(hawk.getDashSpeed() * dashDir, 0);
		} else if (stop && inputXDir != 0) {
			hawk.vel.x = 0;
			hawk.changeState(hawk.getWalkState());
			return;
		}
		if (!stop && inputXDir != 0 && inputXDir != dashDir) {
			stop = true;
		}

		if ((stop && hawk.isAnimOver()) || dashTime >= 90) {
			hawk.changeToIdleOrFall(transitionSprite: "dash_stop");
			hawk.vel.x = 0;
			return;
		}
		
		if (hawk.sprite.name.Contains("attack_dash") && hawk.isAnimOver()) {
			hawk.changeSpriteFromName("dash", false);
		}

		if (hawk.shootPressed &&
		 	!hawk.sprite.name.Contains("attack_dash") &&
			hawk.shootCooldown <= 0 && 
			hawk.shootPosA != null && 
			hawk.shootPosB != null &&
			hawk.missileCount > 0
		) {
			hawk.changeSpriteFromName("attack_dash", true);
			hawk.reload = 0;
			hawk.shootCooldown = 10;
			hawk.missileCount--;
			new MechMissileProj(hawk.missileWeapon, hawk.shootPosA.Value, hawk.xDir, false, player, player.getNextActorNetId(), rpc: true);
			new MechMissileProj(hawk.missileWeapon, hawk.shootPosB.Value, hawk.xDir, false, player, player.getNextActorNetId(), rpc: true);
			new Anim(hawk.shootPosA.Value, "dust", 1, player.getNextActorNetId(), true, true, true) { vel = new Point(0, -100) };
			new Anim(hawk.shootPosB.Value, "dust", 1, player.getNextActorNetId(), true, true, true) { vel = new Point(0, -100) };
			hawk.playSound("hawkShootX3", forcePlay: false, sendRpc: true);	
		}
		// Dust effect.
		if (dustTime >= 6 && !hawk.isUnderwater()) {
			dustTime = 0;
			new Anim(
				ride.pos.addxy(ride.xDir * -15, -4),
				"dust", dashDir, player.getNextActorNetId(), true,
				sendRpc: true
			);
		}
		
	}
	public override void onEnter(RideArmorState oldState) {
		base.onEnter(oldState);
		hawk.ignoreAttack = true;
		hawk.isDashing = true;
		dashDir = hawk.xDir;
		hawk.vel.x = 0;
	}
}

