using System;
using System.Collections.Generic;
using System.Linq;
using SFML.Graphics;

namespace MMXOnline;
public class Kangaroo : RideArmor2 {
	public float chainTime;
	public MechKangarooPunchWeapon meleeWeapon = new();
	public MechKangarooStompWeapon stompWeapon = new();
	public MechChainWeapon chargeWeapon = new();
	public Kangaroo(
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

		Global.level.addGameObject(this);

		spriteFrameToSounds["kangaroo_run/4"] = "ridewalk2X3";
		spriteFrameToSounds["kangaroo_run/9"] = "ridewalkX3";
		spriteFrameToSounds["kangaroo_charge_run/5"] = "ridewalk2X3";
		spriteFrameToSounds["kangaroo_charge_run/0"] = "ridewalkX3";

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
	public override bool attackCtrl() {
        if (shootHeld && chainTime >= 30 && rideArmorState.normalCtrl && grounded) {
            changeState(new KangarooChainState(), false);
        }
		return base.attackCtrl();
	}
	public override bool renderAmmo(Point offset, HUDHealthPosition position) {
		Point ammoPosition = GameMode.getHUDHealthPosition(position, false) + offset;
		float scale = 3;
		GameMode.renderAmmo(
			ammoPosition.x, ammoPosition.y,
			59, 57, chainTime, 0, 30, false,
			"hud_weapon_full", "hud_weapon_base",
			ammoDisplayScale: scale
		);
		return true;
	}
	public override string getSprite(string spriteName) {
		return "kangaroo_" + spriteName;
	}
	public override string explosionPieceName(string spriteName) {
		return "kangaroo_" + "pieces";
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
			"kangaroo_attack" => MeleeIds.Punch,
			"kangaroo_attack_air" => MeleeIds.Punch,
			"kangaroo_attack_dash" => MeleeIds.Punch,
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
				4, Global.defFlinch, 30, addToLevel: addToLevel
			),
			(int)MeleeIds.Charge => new GenericMeleeProj(
				chargeWeapon, projPos, ProjIds.MechChain, player,
				1, Global.defFlinch, 7,  addToLevel: addToLevel
			),
			_ => null
		};
	}
	public enum MeleeIds {
		None = -1,
		Punch,
		Stomp,
		Charge,
	}
}

public class KangarooState : RideArmorState2 {
	public Kangaroo kangaroo = null!;
	public KangarooState(
		string sprite, string shootSprite = "", string attackSprite = "",
		string transitionSprite = "", string transShootSprite = ""
	) : base(
		sprite, shootSprite, attackSprite, transitionSprite, transShootSprite
	) {
	}
	public override void onEnter(RideArmorState2 oldState) {
		base.onEnter(oldState);
		kangaroo = rideArmor as Kangaroo ?? throw new NullReferenceException();
	}
}
public class KangarooChainState : KangarooState {
	public KangarooChainState() : base("charge") {
        exitOnAirborne = true;
    }
	public override void update() {
		base.update();
	    if (player == null) return;
		kangaroo.chainTime = 30;

		if (!rideArmor.shootHeld) {
			rideArmor.changeState(new KangarooChainAttack(), true);
			return;
		}

		if (player.dashPressed(out string dashControl)) {
			rideArmor.changeState(new KangarooChainDash(dashControl), true);
		}

		if (rideArmor.ixDir != 0) {
			rideArmor.changeState(new KangarooChainRun(), true);
		}
    }
}
public class KangarooChainDash: KangarooState {
	public float dashTime;
	public float dustTime;
	public string initialDashButton;
	public int dashDir;
	public bool stop;
	public int initialDashDir;
	public KangarooChainDash(string initialDashButton) : base("charge_dash") {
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
			rideArmor.changeState(new KangarooChainAttack(), true);
			return;
		}

		dashTime += rideArmor.speedMul;
		dustTime += rideArmor.speedMul;

		int inputXDir = player.input.getXDir(player);
		bool dashHeld = player.input.isHeld(initialDashButton, player);
		float dashSpeed = rideArmor.getDashSpeed() / 2f;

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
			rideArmor.moveXY(dashSpeed * dashDir, 0);
		}
		if (!stop && inputXDir != 0 && inputXDir != dashDir) {
			stop = true;
		}

		if ((stop && rideArmor.isAnimOver()) || dashTime >= 90) {
			rideArmor.changeState(new KangarooChainState(), true);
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
public class KangarooChainRun : KangarooState {
	Anim? anim1, anim2;
	public KangarooChainRun(string transitionSprite = "") : base("charge_run", transitionSprite) {
		exitOnAirborne = true;
	}
	public override void postUpdate() {
		base.postUpdate();
		if (player == null) return;
		string projSprite = "kangaroo_charge_run_proj";
		if (anim1 == null && anim2 == null) {
			anim1 = new Anim(rideArmor.getFirstPOIOrDefault("a", 0), projSprite, rideArmor.xDir, player.getNextActorNetId(), false, sendRpc: true);
			anim2 = new Anim(rideArmor.getFirstPOIOrDefault("b", 0), projSprite, rideArmor.xDir, player.getNextActorNetId(), false, sendRpc: true);
		}
		if (anim1 != null && anim2 != null) {
			anim2.xDir = rideArmor.xDir;
			anim1.xDir = rideArmor.xDir;
			anim1.changePos(rideArmor.getFirstPOIOrDefault("a", 0));
			anim2.changePos(rideArmor.getFirstPOIOrDefault("b", 0));
		}
	}
	public override void update() {
		base.update();
		if (player == null) return;

		if (!rideArmor.shootHeld) {
			rideArmor.changeState(new KangarooChainAttack(), true);
			return;
		}

		Point move = new Point(0, 0);
		float runSpeed = rideArmor.getRunSpeed() / 2;
		if (rideArmor.ixDir != 0) {
			if (rideArmor.canTurn()) { rideArmor.xDir = rideArmor.ixDir; }
			if (rideArmor.canMove()) { move.x = runSpeed * rideArmor.ixDir; }
		}
		if (rideArmor.ixDir == 0) {
			destroyAnimations();
			rideArmor.changeState(new KangarooChainState(), true);
			return;
		}
		if (move.magnitude > 0) {
			if ((rideArmor.sprite.frameIndex != 0 && rideArmor.sprite.frameIndex != 5)) {
				rideArmor.movePoint(move);
			}
		}
		if (player.dashPressed(out string dashControl)) {
			destroyAnimations();
			rideArmor.changeState(new KangarooChainDash(dashControl), true);
			return;
		}
	}
	public void destroyAnimations() {
		anim1?.destroySelf();
		anim2?.destroySelf();
		anim1 = null;
		anim2 = null;
	}
	public override void onExit(RideArmorState2? newState) {
		base.onExit(newState);
		destroyAnimations();
	}
}
public class KangarooChainAttack : KangarooState {
	public MechChainProj? mcp;
	public Point? shootPos => rideArmor.getFirstPOIOrDefault("c", 0);
	public KangarooChainAttack() : base("chain") {
		
	}
	public override void update() {
		base.update();
		if (player == null) return;

		kangaroo.chainTime -= rideArmor.speedMul;

		if (shootPos == null || rideArmor.frameIndex == 15) {
			destroyProjectile();
		}

		if (rideArmor.frameIndex == 2 && mcp == null) {
			mcp = new MechChainProj(new MechChainWeapon(), shootPos ?? new Point (0,0), rideArmor.xDir, player, player.getNextActorNetId(), rpc: true);
		}

		if (mcp != null) {
			mcp.changePos(rideArmor.getFirstPOIOrDefault("c", 0));
		}

		if (rideArmor.isAnimOver()) {
			destroyProjectile();
			rideArmor.changeToIdleOrFall();
		}

	}
	public void destroyProjectile() {
		mcp?.destroySelf();
		mcp = null;
	}
	public override void onExit(RideArmorState2? newState) {
		base.onExit(newState);
		destroyProjectile();
		kangaroo.chainTime = 0;
	}
}
