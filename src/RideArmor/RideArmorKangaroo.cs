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
		raNum = RaNumIds.Kangaroo;
		cActorId = CActorIds.RideArmorKangaroo;
		useDefaultHover = true;

		if (sendRpc) {
			RPC.createActor.sendRpc(this, this.owner, null, getSerialExtra());
		}
        spriteFrameToSounds["ra_kangaroo_run/4"] = "ridewalk2X3";
		spriteFrameToSounds["ra_kangaroo_run/9"] = "ridewalkX3";
		spriteFrameToSounds["ra_kangaroo_charge_run/5"] = "ridewalk2X3";
		spriteFrameToSounds["ra_kangaroo_charge_run/0"] = "ridewalkX3";
	}
	public override string getSprite(string spriteName) => $"ra_kangaroo_{spriteName}";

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
		if (!ownedByLocalPlayer) { return; }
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
            changeState(new KangarooChainState());
        }
		if (input.isPressed(Control.Shoot, player) && state is not RADash) {
			changeState(new RAAttack());
			return true;
		}
		return base.attackCtrl();
	}

    public override float getRunSpeed() {
		if (xFlinchPushVel != 0) { return 0.3125f; }
		return 1f;
	}

	public override float getDashSpeed() {
		if (xFlinchPushVel != 0) { return 0.5f; }
		return 2.25f;
	}

	public override int getHitboxMeleeId(Collider hitbox) {
		if (hitbox.name.Contains("charge")) {
			return (int)MeleeIds.Charge;
		}
		return (int)(sprite.name switch {
			"ra_kangaroo_punch" => MeleeIds.Punch,
			"ra_kangaroo_punch_air" => MeleeIds.Punch,
			"ra_kangaroo_punch_dash" => MeleeIds.Punch,
			_ => MeleeIds.None
		});
	}

	public override Projectile? getMeleeProjById(int id, Point projPos, bool addToLevel = true) {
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

	// Stomp code.
	public override Dictionary<int, Func<Projectile>> getGlobalProjs() {
		if (globalCollider != null && !shutdown && stompActive) {
			return new() {
				[(int)ProjIds.MechStomp] = RaStompModule.getStompProj(this, (int)MeleeIds.Stomp)
			};
		}
		return base.getGlobalProjs();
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
		kangaroo.chainTime = 30;
		if (!kangaroo.input.isHeld(Control.Shoot, player)) {
			kangaroo.changeState(new KangarooChainAttack());
			return;
		}

		if (player.dashPressed(out string dashControl)) {
			kangaroo.changeState(new KangarooChainDash(dashControl));
		}
    }
}

public class KangarooChainDash: KangarooState {
	public float dashTime;
	public float dustTime = 20;
	public string initialDashButton;
	public int dashDir;
	public bool stop;
	public int initialDashDir;

	public KangarooChainDash(string initialDashButton) : base("charge_dash") {
		this.initialDashButton = initialDashButton;
		enterSound = "ridedash";
		exitOnAirborne = true;
		useDashSpeed = true;
	}

	public override void update() {
		base.update();
		if (!kangaroo.input.isHeld(Control.Shoot, player)) {
			kangaroo.changeState(new KangarooChainAttack());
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

		if (stop || dashTime >= 90) {
			kangaroo.changeState(new KangarooChainState());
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
				ride.pos.addxy(ride.xDir * -15, 0),
				"dust", dashDir, player.getNextActorNetId(), true,
				sendRpc: true
			);
		}
	}
	
	public override void onEnter(RideArmorState oldState) {
		base.onEnter(oldState);
		kangaroo.isDashing = true;
		dashDir = kangaroo.xDir;
		kangaroo.vel.x = 0;
	}
}

public class KangarooChainAttack : KangarooState {
	public MechChainProj? mcp;
	public Point? shootPos => kangaroo.getFirstPOIOrDefault("c", 0);
	public KangarooChainAttack() : base("chain") {
		
	}
	public override void update() {
		base.update();
		kangaroo.chainTime -= kangaroo.speedMul;

		if (shootPos == null || kangaroo.frameIndex == 15) {
			destroyProjectile();
		}

		if (kangaroo.frameIndex == 2 && mcp == null) {
			mcp = new MechChainProj(
				new MechChainWeapon(), shootPos ?? new Point (0,0),
				kangaroo.xDir, player, player.getNextActorNetId(), rpc: true
			);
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

