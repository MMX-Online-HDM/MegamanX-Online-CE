using System;
using System.Collections.Generic;
using System.Linq;
using SFML.Graphics;

namespace MMXOnline;
public class Rabbit : RideArmor2 {
	public float chainTime;
	public MechPunchWeapon meleeWeapon = new();
	public MechStompWeapon stompWeapon = new();
	public MechChainWeapon chargeWeapon = new();
	public Rabbit(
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
        zIndex = ZIndex.Character - 100;
		Global.level.addGameObject(this);
        flyLikeHawk = true;
        flyMaxTime = 100;

		spriteFrameToSounds["rabbit_run/2"] = "ridewalk2X3";
		spriteFrameToSounds["rabbit_run/6"] = "ridewalkX3";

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
		if (rideArmorState.attackCtrl) {
			if (shootHeld) chainTime += Global.speedMul;
			else Helpers.decrementFrames(ref chainTime);
		}
		if (chainTime <= 0) {
			chainTime = 0;
		}
	}
	public override void postUpdate() {
		base.postUpdate();
	}
	public override bool attackCtrl() {
        if (shootHeld && chainTime >= 30 && rideArmorState.normalCtrl && grounded) {
            changeState(new RabbitChainState(), false);
        }
		return base.attackCtrl();
	}
	public override bool renderAmmo(Point offset, HUDHealthPosition position) {
		Point ammoPosition = GameMode.getHUDHealthPosition(position, false) + offset;
		float scale = 3;
		GameMode.renderAmmo(
			ammoPosition.x, ammoPosition.y,
			59, 47, flyMaxTime - flyTime, 0, flyMaxTime, false,
			"hud_weapon_full", "hud_weapon_base",
			ammoDisplayScale: 5
		);
		GameMode.renderAmmo(
			ammoPosition.x + 7, ammoPosition.y,
			59, 57, chainTime, 0, 30, false,
			"hud_weapon_full", "hud_weapon_base",
			ammoDisplayScale: scale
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
				hoverExhaust = new Anim(pos, "rabbit_fly_anim", xDir, player.getNextActorNetId(), false);
				hoverExhaust.setzIndex(ZIndex.Character - 1000);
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
		return new Point(pos.x - 24 * xDir, pos.y - 40);
	}
	public override string getSprite(string spriteName) {
		return "rabbit_" + spriteName;
	}
	public override string explosionPieceName(string spriteName) {
		return "rabbit_" + "pieces";
	}
	public override bool canAirDash() {
		return false;
	}
	public override int getHitboxMeleeId(Collider hitbox) {
		bool canDamage = vel.y > 150;
		if (hitbox.name.Contains("stomp") && canDamage) {
			return (int)MeleeIds.Stomp;
		}
		if (hitbox.name.Contains("charge")) {
			return (int)MeleeIds.Charge;
		}
		return (int)(sprite.name switch {
			"rabbit_attack" => MeleeIds.Punch,
			"rabbit_attack_air" => MeleeIds.Punch,
			"rabbit_attack_dash" => MeleeIds.Punch,
			"rabbit_attack_charge_forward" => MeleeIds.ChargeAttack2,
			"rabbit_attack_charge_normal" => MeleeIds.ChargeAttack,
			_ => MeleeIds.None
		});
	}
	public override Projectile? getMeleeProjById(int id, Point projPos, bool addToLevel = true) {
		if (player == null) {
			return null;
		}
		return id switch {
			(int)MeleeIds.Punch => new GenericMeleeProj(
				meleeWeapon, projPos, ProjIds.MechPunch, player,
				4, Global.defFlinch, 30, addToLevel: addToLevel
			),
			(int)MeleeIds.Stomp => new GenericMeleeProj(
				stompWeapon, projPos, ProjIds.MechStomp, player,
				3, Global.defFlinch, 30, addToLevel: addToLevel
			),
			(int)MeleeIds.Charge => new GenericMeleeProj(
				chargeWeapon, projPos, ProjIds.MechChain, player,
				1, Global.defFlinch, 7,  addToLevel: addToLevel
			),
			(int)MeleeIds.ChargeAttack => new GenericMeleeProj(
				chargeWeapon, projPos, ProjIds.MechChain, player,
				4, Global.defFlinch, 30,  addToLevel: addToLevel
			),
			(int)MeleeIds.ChargeAttack2 => new GenericMeleeProj(
				chargeWeapon, projPos, ProjIds.MechChain, player,
				5, Global.defFlinch, 30,  addToLevel: addToLevel
			),
			_ => null
		};
	}
	public enum MeleeIds {
		None = -1,
		Punch,
		Stomp,
		Charge,
		ChargeAttack,
		ChargeAttack2,
	}
}

public class RabbitState : RideArmorState2 {
	public Rabbit Rabbit = null!;
	public RabbitState(
		string sprite, string shootSprite = "", string attackSprite = "",
		string transitionSprite = "", string transShootSprite = ""
	) : base(
		sprite, shootSprite, attackSprite, transitionSprite, transShootSprite
	) {
	}
	public override void onEnter(RideArmorState2 oldState) {
		base.onEnter(oldState);
		Rabbit = rideArmor as Rabbit ?? throw new NullReferenceException();
	}
}
public class RabbitChainState : RabbitState {
	public RabbitChainState() : base("charge") {
        exitOnAirborne = true;
    }
	public override void update() {
		base.update();
	    if (player == null) return;
		Rabbit.chainTime = 30;

		if (!rideArmor.shootHeld) {
			rideArmor.changeState(new RabbitChainAttack(), true);
			return;
		}

		if (player.dashPressed(out string dashControl)) {
			rideArmor.changeState(new RabbitChainDash(dashControl), true);
		}
		
		int ixDir = player.input.getXDir(player);
		if (ixDir != 0) {
			rideArmor.xDir = ixDir; 
		}
    }
}
public class RabbitChainDash: RabbitState {
	public float dashTime;
	public float dustTime;
	public string initialDashButton;
	public int dashDir;
	public bool stop;
	public int initialDashDir;
	public RabbitChainDash(string initialDashButton) : base("charge") {
		this.initialDashButton = initialDashButton;
		enterSound = "ridedash";
		exitOnAirborne = true;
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

		if (!rideArmor.shootHeld) {
			rideArmor.changeState(new RabbitChainAttackdash(), true);
			return;
		}

		dashTime += rideArmor.speedMul;
		dustTime += rideArmor.speedMul;

		int inputXDir = player.input.getXDir(player);
		bool dashHeld = player.input.isHeld(initialDashButton, player);
		float dashSpeed = rideArmor.getDashSpeed();

		if (!dashHeld) {
			stop = true;
		}
		if (dashTime > 180 && !stop) {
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
			rideArmor.moveXY(dashSpeed * dashDir, 0);
		}
		if (!stop && inputXDir != 0 && inputXDir != dashDir) {
			stop = true;
		}

		if ((stop && rideArmor.isAnimOver()) || dashTime >= 180) {
			rideArmor.changeState(new RabbitChainState(), true);
			rideArmor.vel.x = 0;
			return;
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
public class RabbitChainAttack : RabbitState {
    public int dashDir;
	public RabbitChainAttack() : base("attack_charge_normal") {
		canJump = true;
		useDashJumpSpeed = true;
	}
    public override void onEnter(RideArmorState2 oldState) {
		base.onEnter(oldState);
		dashDir = rideArmor.xDir;
		rideArmor.vel.x = 0;
	}
	public override void update() {
		base.update();
		if (player == null) return;
		float dashSpeed = rideArmor.getDashSpeed() * 1.75f;
        if (rideArmor.loopCount >= 5) {
			rideArmor.changeToIdleOrFall("attack_end");
		}
        rideArmor.moveXY(dashSpeed * dashDir, 0);
	}
	public override void onExit(RideArmorState2? newState) {
		base.onExit(newState);
		Rabbit.chainTime = 0;
		rideArmor.isDashing = true;
	}
}

public class RabbitChainAttackdash : RabbitState {
    public int dashDir;
	public RabbitChainAttackdash() : base("attack_charge_forward") {
		canJump = true;
		useDashJumpSpeed = true;
	}
    public override void onEnter(RideArmorState2 oldState) {
		base.onEnter(oldState);
		dashDir = rideArmor.xDir;
		rideArmor.vel.x = 0;
	}
	public override void update() {
		base.update();
		if (player == null) return;
		float dashSpeed = rideArmor.getDashSpeed() * 1.75f;
        if (rideArmor.loopCount >= 5) {
			rideArmor.changeToIdleOrFall("attack_end");
		}
        rideArmor.moveXY(dashSpeed * dashDir, 0);
	}
	public override void onExit(RideArmorState2? newState) {
		base.onExit(newState);
		Rabbit.chainTime = 0;
		rideArmor.isDashing = true;
	}
}
