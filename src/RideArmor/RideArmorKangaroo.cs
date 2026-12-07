using System;
using System.Collections.Generic;
using System.Linq;

namespace MMXOnline;
public class RArmorKangaroo : RideArmor {
    public float chainTime;
	public MechKangarooPunchWeapon meleeWeapon = new();
	public MechKangarooStompWeapon stompWeapon = new();
	public MechChainWeapon chargeWeapon = new();
    public int ixDir => player?.input.getXDir(player) ?? 1;
	public RArmorKangaroo(
		Point pos, Player owner, bool isPlatform, ushort? netId,
		byte? neutralId = null, bool sendRpc = true, bool addToLevel = true
	) : base(
		pos, owner, isPlatform, netId, neutralId, sendRpc, addToLevel
	) {
		cActorId = CActorIds.RideArmorKangaroo;
        spriteFrameToSounds["kangaroo_run/4"] = "ridewalk2X3";
		spriteFrameToSounds["kangaroo_run/9"] = "ridewalkX3";
		spriteFrameToSounds["kangaroo_charge_run/5"] = "ridewalk2X3";
		spriteFrameToSounds["kangaroo_charge_run/0"] = "ridewalkX3";

		if (sendRpc) {
			RPC.createActor.sendRpc(this, this.owner, null, getSerialExtra());
		}
	}

	[RpcCreateActor(CActorIds.RideArmorKangaroo)]
	public static Actor rpcInvoke(ActorRpcParameters arg) {
		return new RArmorKangaroo(
			arg.pos, arg.player, arg.extraData[1] == 1,
			arg.netId, arg.extraData[0]
		);
	}

	[CreateLocalActor("ride_armor_k")]
	public static Actor localInvoke(ActorLocalParameters arg, bool sendRpc) {
		return new RArmorKangaroo(
			arg.pos, arg.player, arg.extraData[0] == 1,
			arg.netId, arg.neutralId, sendRpc
		);
	}
    public override void update() {
		base.update();
		if (state.attackCtrl) {
			if (input.isHeld(Control.Shoot, player)) chainTime += Global.speedMul;
			else Helpers.decrementFrames(ref chainTime);
		}
		if (chainTime <= 0) {
			chainTime = 0;
		}
	}
	public override bool attackCtrl() {
        if (input.isHeld(Control.Shoot, player) && chainTime >= 30 && state.normalCtrl && grounded) {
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
	public override string getSprite(string spriteName) => $"kangaroo_{spriteName}";
	public override string explosionPieceName(string spriteName) {
		return "kangaroo_" + "pieces";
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

public class KangarooState : RideArmorState {
	public RArmorKangaroo kangaroo = null!;
	public KangarooState(
		string sprite, string shootSprite = "",
		string transitionSprite = ""
	) : base(
		sprite, shootSprite, transitionSprite
	) {
	}
	public override void onEnter(RideArmorState oldState) {
		base.onEnter(oldState);
		kangaroo = ride as RArmorKangaroo ?? throw new NullReferenceException();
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

		if (!kangaroo.input.isHeld(Control.Shoot, player)) {
			kangaroo.changeState(new KangarooChainAttack(), true);
			return;
		}

		if (player.dashPressed(out string dashControl)) {
			kangaroo.changeState(new KangarooChainDash(dashControl), true);
		}

		if (kangaroo.ixDir != 0) {
			kangaroo.changeState(new KangarooChainRun(), true);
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

	public override void onEnter(RideArmorState oldState) {
		base.onEnter(oldState);
		kangaroo.isDashing = true;
		dashDir = kangaroo.xDir;
		kangaroo.vel.x = 0;
	}
	public override void update() {
		base.update();
		if (player == null) return;

		if (!kangaroo.input.isHeld(Control.Shoot, player)) {
			kangaroo.changeState(new KangarooChainAttack(), true);
			return;
		}

		dashTime += kangaroo.speedMul;
		dustTime += kangaroo.speedMul;

		int inputXDir = player.input.getXDir(player);
		bool dashHeld = player.input.isHeld(initialDashButton, player);
		float dashSpeed = kangaroo.getDashSpeed() / 2f;

		if (!dashHeld) {
			stop = true;
		}
		if (dashTime > 90 && !stop) {
			kangaroo.isDashing = false;
			dashTime = 0;
			stop = true;
		}

		if (dashTime < 4 || stop) {
			if (inputXDir != 0 && inputXDir != dashDir && kangaroo.canTurn()) {
				kangaroo.xDir = inputXDir;
				dashDir = kangaroo.xDir;
			}
		}

		if (!stop || dashHeld) {
			kangaroo.moveXY(dashSpeed * dashDir, 0);
		}
		if (!stop && inputXDir != 0 && inputXDir != dashDir) {
			stop = true;
		}

		if ((stop && kangaroo.isAnimOver()) || dashTime >= 90) {
			kangaroo.changeState(new KangarooChainState(), true);
			kangaroo.vel.x = 0;
			return;
		}

		if (!kangaroo.grounded) {
			kangaroo.changeToIdleOrFall();
			return;
		}
		// Dust effect.
		if (dustTime >= 6 && !kangaroo.isUnderwater()) {
			dustTime = 0;
			new Anim(
				ride.getDashDustEffectPos(dashDir),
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
			anim1 = new Anim(kangaroo.getFirstPOIOrDefault("a", 0), projSprite, kangaroo.xDir, player.getNextActorNetId(), false, sendRpc: true);
			anim2 = new Anim(kangaroo.getFirstPOIOrDefault("b", 0), projSprite, kangaroo.xDir, player.getNextActorNetId(), false, sendRpc: true);
		}
		if (anim1 != null && anim2 != null) {
			anim2.xDir = kangaroo.xDir;
			anim1.xDir = kangaroo.xDir;
			anim1.changePos(kangaroo.getFirstPOIOrDefault("a", 0));
			anim2.changePos(kangaroo.getFirstPOIOrDefault("b", 0));
		}
	}
	public override void update() {
		base.update();
		if (player == null) return;

		if (!kangaroo.input.isHeld(Control.Shoot, player)) {
			kangaroo.changeState(new KangarooChainAttack(), true);
			return;
		}

		Point move = new Point(0, 0);
		float runSpeed = kangaroo.getRunSpeed() / 2;
		if (kangaroo.ixDir != 0) {
			if (kangaroo.canTurn()) { kangaroo.xDir = kangaroo.ixDir; }
			if (kangaroo.canMove()) { move.x = runSpeed * kangaroo.ixDir; }
		}
		if (kangaroo.ixDir == 0) {
			destroyAnimations();
			kangaroo.changeState(new KangarooChainState(), true);
			return;
		}
		if (move.magnitude > 0) {
			if ((kangaroo.sprite.frameIndex != 0 && kangaroo.sprite.frameIndex != 5)) {
				kangaroo.movePoint(move);
			}
		}
		if (player.dashPressed(out string dashControl)) {
			destroyAnimations();
			kangaroo.changeState(new KangarooChainDash(dashControl), true);
			return;
		}
	}
	public void destroyAnimations() {
		anim1?.destroySelf();
		anim2?.destroySelf();
		anim1 = null;
		anim2 = null;
	}
	public override void onExit(RideArmorState? newState) {
		base.onExit(newState);
		destroyAnimations();
	}
}
public class KangarooChainAttack : KangarooState {
	public MechChainProj? mcp;
	public Point? shootPos => kangaroo.getFirstPOIOrDefault("c", 0);
	public KangarooChainAttack() : base("chain") {
		
	}
	public override void update() {
		base.update();
		if (player == null) return;

		kangaroo.chainTime -= kangaroo.speedMul;

		if (shootPos == null || kangaroo.frameIndex == 15) {
			destroyProjectile();
		}

		if (kangaroo.frameIndex == 2 && mcp == null) {
			mcp = new MechChainProj(new MechChainWeapon(), shootPos ?? new Point (0,0), kangaroo.xDir, player, player.getNextActorNetId(), rpc: true);
		}

		if (mcp != null) {
			mcp.changePos(kangaroo.getFirstPOIOrDefault("c", 0));
		}

		if (kangaroo.isAnimOver()) {
			destroyProjectile();
			kangaroo.changeToIdleOrFall();
		}

	}
	public void destroyProjectile() {
		mcp?.destroySelf();
		mcp = null;
	}
	public override void onExit(RideArmorState? newState) {
		base.onExit(newState);
		destroyProjectile();
		kangaroo.chainTime = 0;
	}
}

