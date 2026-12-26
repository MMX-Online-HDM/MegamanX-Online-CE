using System;
using System.Collections.Generic;
using System.Linq;

namespace MMXOnline;

// Boring punchy generic ride.
// This is the first armor XOD had as rides were originally Vile only.
public class RArmorBlackbear : RideArmor {
	public RArmorBlackbear(
		Point pos, Player owner, bool isPlatform, ushort? netId,
		byte? neutralId = null, bool sendRpc = true, bool addToLevel = true
	) : base(
		pos, owner, isPlatform, netId, neutralId, sendRpc, addToLevel
	) {
		cActorId = CActorIds.RideArmorBlackBear;
		raNum = RaNumIds.BlackBear;
		useDefaultHover = true;

		if (sendRpc) {
			RPC.createActor.sendRpc(this, this.owner, null, getSerialExtra());
		}

		spriteFrameToSounds["ra_blackbear_run/2"] = "ridewalk";
		spriteFrameToSounds["ra_blackbear_run/6"] = "ridewalk2";
	}

	// Sprite.
	public override string getSprite(string spriteName) => $"ra_blackbear_{spriteName}";
	public override void onLanding() { base.onLanding(); landingSmokeAnim(); }

	// Literally punching and that's it.
	// (High skill gameplay)
	public override bool attackCtrl() {
		if (input.isPressed(Control.Shoot, player) && state is not RADash) {
			changeState(new RAAttack());
			return true;
		}
		return false;
	}

	// Hitboxes.
	public override int getHitboxMeleeId(Collider hitbox) {
		return (int)(sprite.name switch {
			"ra_blackbear_punch" => MeleeIds.Punch,
			"ra_blackbear_punch_air" => MeleeIds.Punch,
			"ra_blackbear_punch_dash" => MeleeIds.Punch,
			_ => MeleeIds.None
		});
	}

	public override Projectile? getMeleeProjById(int id, Point projPos, bool addToLevel = true) {
		return id switch {
			(int)MeleeIds.Punch => new GenericMeleeProj(
				MechPunchWeapon.netWeapon, projPos, ProjIds.MechPunch, player,
				3, Global.defFlinch, 30, addToLevel: addToLevel
			),
			(int)MeleeIds.Stomp => new GenericMeleeProj(
				MechStompWeapon.netWeapon, projPos, ProjIds.MechPunch, player,
				3, Global.defFlinch, 30, addToLevel: addToLevel
			),
			_ => null
		};
	}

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
		Stomp
	}

	// Netcode.
	[RpcCreateActor(CActorIds.RideArmorBlackBear)]
	public static Actor rpcInvoke(ActorRpcParameters arg) {
		return new RArmorBlackbear(
			arg.pos, arg.player, arg.extraData[1] == 1,
			arg.netId, arg.extraData[0]
		);
	}

	[CreateLocalActor("ride_armor_b")]
	public static Actor localInvoke(ActorLocalParameters arg, bool sendRpc) {
		return new RArmorBlackbear(
			arg.pos, arg.player, arg.extraData[0] == 1,
			arg.netId, arg.neutralId, sendRpc
		);
	}
}

// MK1 hyper ride. What Vile uses during his rematch in X1. 
// Same as regular BB, just now with the boss battle super-menancing charge punch.
// 32 HP, like most hyperrides. This exists because the MK1 hyper ride bug is now a feature.
public class RArmorBlackbearMK2 : RideArmor {
	public MechPunchWeapon meleeWeapon = new();
	public MechStompWeapon stompWeapon = new();
	public static ShaderWrapper? palette = Helpers.cloneGenericPaletteShader("paletteBaribal");
	public float chargeTime;

	public RArmorBlackbearMK2(
		Point pos, Player owner, bool isPlatform, ushort? netId,
		byte? neutralId = null, bool sendRpc = true, bool addToLevel = true
	) : base(
		pos, owner, isPlatform, netId, neutralId, sendRpc, addToLevel
	) {
		raNum = RaNumIds.BlackBearMK2;
		cActorId = CActorIds.RideArmorBlackBearMK2;
		shieldHealth = maxHealth;
		useDefaultHover = true;

		if (sendRpc) {
			RPC.createActor.sendRpc(this, this.owner, null, getSerialExtra());
		}

		spriteFrameToSounds["ra_blackbear_run/2"] = "ridewalk";
		spriteFrameToSounds["ra_blackbear_run/6"] = "ridewalk2";
	}

	public override string getSprite(string spriteName) => $"ra_blackbear_{spriteName}";
	public override void onLanding() { base.onLanding(); landingSmokeAnim(); }

	public override void update() {
		base.update();
		if (!ownedByLocalPlayer) { return; }

		if (input.isHeld(Control.Shoot, player)) {
			chargeTime += speedMul;
		} else {
			chargeTime = 0;
		}
	}

	public override bool attackCtrl() {
		if (chargeTime > 30) {
			changeState(new RABaribalCharge());
			return true;
		}
		if (input.isPressed(Control.Shoot, player) && state is not RADash) {
			changeState(new RAAttack());
			return true;
		}
		return false;
	}

	public override int getHitboxMeleeId(Collider hitbox) {
		return (int)(sprite.name switch {
			"ra_blackbear_punch" => MeleeIds.Punch,
			"ra_blackbear_punch_air" => MeleeIds.Punch,
			"ra_blackbear_punch_dash" => MeleeIds.Punch,
			"ra_blackbear_chargepunch" => MeleeIds.Punch,
			_ => MeleeIds.None
		});
	}
	public override Projectile? getMeleeProjById(int id, Point projPos, bool addToLevel = true) {
		return id switch {
			(int)MeleeIds.Punch => new GenericMeleeProj(
				meleeWeapon, projPos, ProjIds.MechPunch, player,
				3, Global.defFlinch, 30, addToLevel: addToLevel
			),
			(int)MeleeIds.Stomp => new GenericMeleeProj(
				stompWeapon, projPos, ProjIds.MechPunch, player,
				3, Global.defFlinch, 30, addToLevel: addToLevel
			),
			_ => null
		};
	}

	public enum MeleeIds {
		None = -1,
		Punch,
		Stomp
	}

	// Render.
	public override List<ShaderWrapper> getShaders() {
		var shaders = base.getShaders() ?? new List<ShaderWrapper>();
		if (palette != null) {
			palette.SetUniform("palette", 1);
			shaders.Add(palette);
		}
		return shaders;
	}

	// Netcode.
	[RpcCreateActor(CActorIds.RideArmorBlackBearMK2)]
	public static Actor rpcInvoke(ActorRpcParameters arg) {
		return new RArmorBlackbearMK2(
			arg.pos, arg.player, arg.extraData[1] == 1,
			arg.netId, arg.extraData[0]
		);
	}

	[CreateLocalActor("ride_armor_b2")]
	public static Actor localInvoke(ActorLocalParameters arg, bool sendRpc) {
		return new RArmorBlackbearMK2(
			arg.pos, arg.player, arg.extraData[0] == 1,
			arg.netId, arg.neutralId, sendRpc
		);
	}
}

public class RABaribalMK2State : RideArmorState {
	public RArmorBlackbearMK2 baribal = null!;

	public RABaribalMK2State(
		string sprite, string shootSprite = "",
		string transitionSprite = ""
	) : base(
		sprite, shootSprite, transitionSprite
	) {
	}

	public override void onEnter(RideArmorState oldState) {
		baribal = ride as RArmorBlackbearMK2 ?? throw new NullReferenceException();
		base.onEnter(oldState);
	}
}

public class RABaribalCharge : RABaribalMK2State {
	public RABaribalCharge() : base("charge") {
		normalCtrl = true;
	}

	public override void update() {
		base.update();
		if (baribal.chargeTime == 0) {
			ride.changeToIdleOrFall();
			return;
		}
		if (baribal.chargeTime >= 60) {
			ride.changeState(new RABaribalChargePunch());
		}
	}

	public override void onExit(RideArmorState? newState) {
		base.onExit(newState);
		baribal.chargeTime = 0;
	}
}

public class RABaribalChargePunch : RABaribalMK2State {
	public float dustTime;

	public RABaribalChargePunch() : base("chargepunch") {
		canJump = true;
		canStopJump = true;
		landSprite = "chargepunch";
		airSprite = "chargepunch_air";
		enterSound = "ridedash";
	}

	public override void update() {
		base.update();
		baribal.chargeTime = 0;
		if (stateFrames >= 96) {
			ride.changeState(new RABaribalChargeEnd());
			return;
		}
		if (ride.canMove()) {
			ride.moveXY(3 * ride.xDir, 0);
		}
		dustTime += ride.speedMul;
		if (dustTime > 6) {
			if (ride.canMove()) {
				new Anim(
					ride.pos.addxy(ride.xDir * -15, 0), "dust", ride.xDir,
					player.getNextActorNetId(), true, sendRpc: true
				);
			}
			dustTime = 0;
		}
		if (Global.level.checkTerrainCollisionOnce(ride, ride.xDir * 2, -2) != null) {
			ride.playSound("crash", sendRpc: true);
			ride.shakeCamera(sendRpc: true);
			ride.changeState(new RABaribalChargeEnd());
		}
	}
}

public class RABaribalChargeEnd : RABaribalMK2State {
	public bool once;

	public RABaribalChargeEnd() : base("chargepunch_end") {
	}

	public override void update() {
		if (!once) {
			once = true;
			ride.stopMoving();
		} 
		base.update();
		baribal.chargeTime = 0;
		if (ride.isAnimOver() || ride.frameIndex == ride.sprite.totalFrameNum - 1) {
			ride.changeToIdleOrFall();
		}
	}
}
