using System;
namespace MMXOnline;
public class RArmorRabbit : RideArmor {
	public float chainTime;
	public MechPunchWeapon meleeWeapon = new();
	public MechStompWeapon stompWeapon = new();
	public MechChainWeapon chargeWeapon = new();
    public bool shootHeld => player?.input.isHeld(Control.Shoot, player) ?? false;
    public bool jumpHeld => player?.input.isHeld(Control.Jump, player) ?? false;
	public RArmorRabbit(
		Point pos, Player owner, bool isPlatform, ushort? netId,
		byte? neutralId = null, bool sendRpc = true, bool addToLevel = true
	) : base(
		pos, owner, isPlatform, netId, neutralId, sendRpc, addToLevel
	) {
		cActorId = CActorIds.RideArmorRabbit;
		flyLikeHawk = true;
        flyMaxTime = 100;
		spriteFrameToSounds["ra_rabbit_run/2"] = "ridewalk2X3";
		spriteFrameToSounds["ra_rabbit_run/6"] = "ridewalkX3";

		if (sendRpc) {
			RPC.createActor.sendRpc(this, this.owner, null, getSerialExtra());
		}
	}
    public override string getSprite(string spriteName) => $"ra_rabbit_{spriteName}";
	public override string explosionPieceName(string spriteName) {
		return "ra_rabbit_" + "pieces";
	}

	[RpcCreateActor(CActorIds.RideArmorRabbit)]
	public static Actor rpcInvoke(ActorRpcParameters arg) {
		return new RArmorRabbit(
			arg.pos, arg.player, arg.extraData[1] == 1,
			arg.netId, arg.extraData[0]
		);
	}

	[CreateLocalActor("ride_armor_r")]
	public static Actor localInvoke(ActorLocalParameters arg, bool sendRpc) {
		return new RArmorRabbit(
			arg.pos, arg.player, arg.extraData[0] == 1,
			arg.netId, arg.neutralId, sendRpc
		);
	}
	public override void update() {
		base.update();
		if (state.attackCtrl) {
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
        if (shootHeld && chainTime >= 30 && state.normalCtrl && grounded) {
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
				hoverExhaust = new Anim(pos, "ra_rabbit_fly_anim", xDir, player.getNextActorNetId(), false);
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
	public override int getHitboxMeleeId(Collider hitbox) {
		bool canDamage = vel.y > 150;
		if (hitbox.name.Contains("stomp") && canDamage) {
			return (int)MeleeIds.Stomp;
		}
		if (hitbox.name.Contains("charge")) {
			return (int)MeleeIds.Charge;
		}
		return (int)(sprite.name switch {
			"ra_rabbit_attack" => MeleeIds.Punch,
			"ra_rabbit_attack_air" => MeleeIds.Punch,
			"ra_rabbit_attack_dash" => MeleeIds.Punch,
			"ra_rabbit_attack_charge_forward" => MeleeIds.ChargeAttack2,
			"ra_rabbit_attack_charge_normal" => MeleeIds.ChargeAttack,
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

public class RabbitState : RideArmorState {
	public RArmorRabbit rabbit = null!;
	public RabbitState(
		string sprite, string transitionSprite = ""
	) : base(
		sprite, transitionSprite
	) {
	}
	public override void onEnter(RideArmorState oldState) {
		base.onEnter(oldState);
		rabbit = ride as RArmorRabbit ?? throw new NullReferenceException();
	}
}
public class RabbitChainState : RabbitState {
	public RabbitChainState() : base("charge") {
        exitOnAirborne = true;
    }
	public override void update() {
		base.update();
		rabbit.chainTime = 30;
		if (!rabbit.shootHeld) {
			rabbit.changeState(new RabbitChainAttack(), true);
			return;
		}

		if (player.dashPressed(out string dashControl)) {
			rabbit.changeState(new RabbitChainDash(dashControl), true);
		}
		
		int ixDir = player.input.getXDir(player);
		if (ixDir != 0) {
			rabbit.xDir = ixDir; 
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

	public override void onEnter(RideArmorState oldState) {
		base.onEnter(oldState);
		rabbit.isDashing = true;
		dashDir = rabbit.xDir;
		rabbit.vel.x = 0;
	}
	public override void update() {
		base.update();
		if (!rabbit.shootHeld) {
			rabbit.changeState(new RabbitChainAttackdash(), true);
			return;
		}

		dashTime += rabbit.speedMul;
		dustTime += rabbit.speedMul;

		int inputXDir = player.input.getXDir(player);
		bool dashHeld = player.input.isHeld(initialDashButton, player);
		float dashSpeed = rabbit.getDashSpeed();

		if (!dashHeld) {
			stop = true;
		}
		if (dashTime > 180 && !stop) {
			rabbit.isDashing = false;
			dashTime = 0;
			stop = true;
		}

		if (dashTime < 4 || stop) {
			if (inputXDir != 0 && inputXDir != dashDir && rabbit.canTurn()) {
				rabbit.xDir = inputXDir;
				dashDir = rabbit.xDir;
			}
		}

		if (!stop || dashHeld) {
			rabbit.moveXY(dashSpeed * dashDir, 0);
		}
		if (!stop && inputXDir != 0 && inputXDir != dashDir) {
			stop = true;
		}

		if ((stop && rabbit.isAnimOver()) || dashTime >= 180) {
			rabbit.changeState(new RabbitChainState(), true);
			rabbit.vel.x = 0;
			return;
		}

		if (!rabbit.grounded) {
			rabbit.changeToIdleOrFall();
			return;
		}
		// Dust effect.
		if (dustTime >= 6 && !rabbit.isUnderwater()) {
			dustTime = 0;
			new Anim(
				rabbit.getDashDustEffectPos(dashDir),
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
    public override void onEnter(RideArmorState oldState) {
		base.onEnter(oldState);
		dashDir = rabbit.xDir;
		rabbit.vel.x = 0;
	}
	public override void update() {
		base.update();
		float dashSpeed = rabbit.getDashSpeed() * 1.75f;
        if (rabbit.loopCount >= 5) {
			rabbit.changeToIdleOrFall("attack_end");
		}
        rabbit.moveXY(dashSpeed * dashDir, 0);
	}
	public override void onExit(RideArmorState? newState) {
		base.onExit(newState);
		rabbit.chainTime = 0;
		rabbit.isDashing = true;
	}
}

public class RabbitChainAttackdash : RabbitState {
    public int dashDir;
	public RabbitChainAttackdash() : base("attack_charge_forward") {
		canJump = true;
		useDashJumpSpeed = true;
	}
    public override void onEnter(RideArmorState oldState) {
		base.onEnter(oldState);
		dashDir = rabbit.xDir;
		rabbit.vel.x = 0;
	}
	public override void update() {
		base.update();
		float dashSpeed = rabbit.getDashSpeed() * 1.75f;
        if (rabbit.loopCount >= 5) {
			rabbit.changeToIdleOrFall("attack_end");
		}
        rabbit.moveXY(dashSpeed * dashDir, 0);
	}
	public override void onExit(RideArmorState? newState) {
		base.onExit(newState);
		rabbit.chainTime = 0;
		rabbit.isDashing = true;
	}
}