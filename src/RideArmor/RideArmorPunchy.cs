using System;
using System.Collections.Generic;
using System.Linq;

namespace MMXOnline;

// Esnentially all "punchy" ride armor.
// As a good chunk of them are really clone-like.
public class RArmorEG01 : RideArmor {
	public MechPunchWeapon meleeWeapon = new();
	public MechStompWeapon stompWeapon = new();
	public RArmorEG01(
		Point pos, Player owner, bool isPlatform, ushort? netId,
		byte? neutralId = null, bool sendRpc = true, bool addToLevel = true
	) : base(
		pos, owner, isPlatform, netId, neutralId, sendRpc, addToLevel
	) {
		cActorId = CActorIds.RideArmorEG01;
		useDefaultHover = true;

		if (sendRpc) {
			RPC.createActor.sendRpc(this, this.owner, null, getSerialExtra());
		}
		spriteFrameToSounds["ra_eg01_run/2"] = "ridewalk";
		spriteFrameToSounds["ra_eg01_run/6"] = "ridewalk2";
	}

	public override string getSprite(string spriteName) => $"ra_eg01_{spriteName}";
	public override void onLanding() { base.onLanding(); landingSmokeAnim(); }

	public override bool attackCtrl() {
		if (input.isPressed(Control.Shoot, player) && state is not RADash) {
			changeState(new RAAttack());
			return true;
		}
		return base.attackCtrl();
	}

	public override int getHitboxMeleeId(Collider hitbox) {
		return (int)(sprite.name switch {
			"ra_eg01_punch" => MeleeIds.Punch,
			"ra_eg01_punch_air" => MeleeIds.Punch,
			"ra_eg01_punch_dash" => MeleeIds.Punch,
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

	[RpcCreateActor(CActorIds.RideArmorEG01)]
	public static Actor rpcInvoke(ActorRpcParameters arg) {
		return new RArmorEG01(
			arg.pos, arg.player, arg.extraData[1] == 1,
			arg.netId, arg.extraData[0]
		);
	}

	[CreateLocalActor("ride_armor_eg01")]
	public static Actor localInvoke(ActorLocalParameters arg, bool sendRpc) {
		return new RArmorEG01(
			arg.pos, arg.player, arg.extraData[0] == 1,
			arg.netId, arg.neutralId, sendRpc
		);
	}
}

// Default ride.
public class RArmorChimera : RideArmor {
	public MechPunchWeapon meleeWeapon = new();
	public MechStompWeapon stompWeapon = new();
	public RArmorChimera(
		Point pos, Player owner, bool isPlatform, ushort? netId,
		byte? neutralId = null, bool sendRpc = true, bool addToLevel = true
	) : base(
		pos, owner, isPlatform, netId, neutralId, sendRpc, addToLevel
	) {
		raNum = RaNumIds.Chimera;
		cActorId = CActorIds.RideArmorChimera;
		useDefaultHover = true;

		if (sendRpc) {
			RPC.createActor.sendRpc(this, this.owner, null, getSerialExtra());
		}
		spriteFrameToSounds["ra_chimera_run/2"] = "ridewalk";
		spriteFrameToSounds["ra_chimera_run/6"] = "ridewalk2";
	}

	public override string getSprite(string spriteName) => $"ra_chimera_{spriteName}";

	public override bool attackCtrl() {
		if (input.isPressed(Control.Shoot, player) && state is not RADash) {
			changeState(new RAAttack());
			return true;
		}
		return base.attackCtrl();
	}

	public override int getHitboxMeleeId(Collider hitbox) {
		return (int)(sprite.name switch {
			"ra_chimera_punch" => MeleeIds.Punch,
			"ra_chimera_punch_air" => MeleeIds.Punch,
			"ra_chimera_punch_dash" => MeleeIds.Punch,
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

	[RpcCreateActor(CActorIds.RideArmorChimera)]
	public static Actor rpcInvoke(ActorRpcParameters arg) {
		return new RArmorChimera(
			arg.pos, arg.player, arg.extraData[1] == 1,
			arg.netId, arg.extraData[0]
		);
	}

	[CreateLocalActor("ride_armor_n", "ride_armor")]
	public static Actor localInvoke(ActorLocalParameters arg, bool sendRpc) {
		return new RArmorChimera(
			arg.pos, arg.player, arg.extraData[0] == 1,
			arg.netId, arg.neutralId, sendRpc
		);
	}
}

// Vile V hyper-ride.
// Really nothing special aside the fact is immortal when summoned by Vile V.
public class RArmorDevilBear : RideArmor {
	public Character? brickWallLink;
	public bool brickWallMode;

	public RArmorDevilBear(
		Point pos, Player owner, bool isPlatform, ushort? netId,
		byte? neutralId = null, bool sendRpc = true, bool addToLevel = true
	) : base(
		pos, owner, isPlatform, netId, neutralId, sendRpc, addToLevel
	) {
		raNum = RaNumIds.DevilBear;
		cActorId = CActorIds.RideArmorDevilBear;
		useDefaultHover = true;
		shieldHealth = 32;

		if (sendRpc) {
			RPC.createActor.sendRpc(this, this.owner, null, getSerialExtra());
		}
		spriteFrameToSounds["ra_devilbear_run/2"] = "ridewalk";
		spriteFrameToSounds["ra_devilbear_run/6"] = "ridewalk2";
	}

	public override void update() {
		base.update();
		if (!ownedByLocalPlayer) { return; }
		if (brickWallMode || brickWallLink != null) {
			if (!brickWallMode || brickWallLink?.destroyed != false) {
				brickWallLink = null;
				brickWallMode = false;
			}
		}
	}

	// Sprite.
	public override string getSprite(string spriteName) => $"ra_devilbear_{spriteName}";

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
			"ra_devilbear_punch" => MeleeIds.Punch,
			"ra_devilbear_punch_air" => MeleeIds.Punch,
			"ra_devilbear_punch_dash" => MeleeIds.Punch,
			_ => MeleeIds.None
		});
	}

	public override Projectile? getMeleeProjById(int id, Point projPos, bool addToLevel = true) {
		return id switch {
			(int)MeleeIds.Punch => new GenericMeleeProj(
				MechDevilBearPunchWeapon.netWeapon, projPos, ProjIds.MechPunch, player,
				3, Global.defFlinch, addToLevel: addToLevel
			),
			(int)MeleeIds.Stomp => new GenericMeleeProj(
				MechDevilBearStompWeapon.netWeapon, projPos, ProjIds.MechPunch, player,
				3, Global.defFlinch, addToLevel: addToLevel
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
	[RpcCreateActor(CActorIds.RideArmorDevilBear)]
	public static Actor rpcInvoke(ActorRpcParameters arg) {
		return new RArmorDevilBear(
			arg.pos, arg.player, arg.extraData[1] == 1,
			arg.netId, arg.extraData[0]
		);
	}

	[CreateLocalActor("ride_armor_db")]
	public static Actor localInvoke(ActorLocalParameters arg, bool sendRpc) {
		return new RArmorDevilBear(
			arg.pos, arg.player, arg.extraData[0] == 1,
			arg.netId, arg.neutralId, sendRpc
		);
	}
}


// Mini Goliath.
// Esentially the Vanilla XOD Goliath.
public class RArmorMiniGoliath : RideArmor {
	public float maxShootCooldown = 60;
	public float shootCooldown;

	public RArmorMiniGoliath(
		Point pos, Player owner, bool isPlatform, ushort? netId,
		byte? neutralId = null, bool sendRpc = true, bool addToLevel = true
	) : base(
		pos, owner, isPlatform, netId, neutralId, sendRpc, addToLevel
	) {
		cActorId = CActorIds.RideArmorMiniGoliath;
		useDefaultHover = true;

		if (sendRpc) {
			RPC.createActor.sendRpc(this, this.owner, null, getSerialExtra());
		}
		spriteFrameToSounds["ra_minigoliath_run/2"] = "ridewalk";
		spriteFrameToSounds["ra_minigoliath_run/6"] = "ridewalk2";
	}

	public override string getSprite(string spriteName) => $"ra_minigoliath_{spriteName}";

	public override void preUpdate() {
		base.preUpdate();
		if (!ownedByLocalPlayer) { return; }
		Helpers.decrementFrames(ref shootCooldown);
	}

	public override bool attackCtrl() {
		if (input.isPressed(Control.Shoot, player) && state is not RADash) {
			changeState(new RAAttack());
			return true;
		}
		if (shootCooldown <= 0 && input.isPressed(Control.WeaponRight, player)) {
			shootCooldown = maxShootCooldown;
			changeState(new RAMiniGoliathShoot());
			return true;
		}
		return base.attackCtrl();
	}

	public override int getHitboxMeleeId(Collider hitbox) {
		return (int)(sprite.name switch {
			"ra_minigoliath_punch" => MeleeIds.Punch,
			"ra_minigoliath_punch_air" => MeleeIds.Punch,
			"ra_minigoliath_punch_dash" => MeleeIds.Punch,
			_ => MeleeIds.None
		});
	}

	public override Projectile? getMeleeProjById(int id, Point projPos, bool addToLevel = true) {
		return id switch {
			(int)MeleeIds.Punch => new GenericMeleeProj(
				MechPunchWeapon.netWeapon, projPos, ProjIds.MechPunch, player,
				4, Global.defFlinch, addToLevel: addToLevel
			),
			(int)MeleeIds.Stomp => new GenericMeleeProj(
				MechStompWeapon.netWeapon, projPos, ProjIds.MechPunch, player,
				3, Global.defFlinch, addToLevel: addToLevel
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

	[RpcCreateActor(CActorIds.RideArmorMiniGoliath)]
	public static Actor rpcInvoke(ActorRpcParameters arg) {
		return new RArmorMiniGoliath(
			arg.pos, arg.player, arg.extraData[1] == 1,
			arg.netId, arg.extraData[0]
		);
	}

	[CreateLocalActor("ride_armor_mg")]
	public static Actor localInvoke(ActorLocalParameters arg, bool sendRpc) {
		return new RArmorMiniGoliath(
			arg.pos, arg.player, arg.extraData[0] == 1,
			arg.netId, arg.neutralId, sendRpc
		);
	}
}

public class RAMiniGoliathShoot : RideArmorState {
	public bool didShoot;

	public RAMiniGoliathShoot() : base("shoot") {
		landSprite = "shoot";
		airSprite = "jump_shoot";
		canJump = true;
		airMove = true;
		useDashSpeed = true;
	}

	public override void update() {
		base.update();
		Point? shootPoi = ride.getFirstPOI("s");
		if (!didShoot && (shootPoi != null || ride.frameIndex == 4)) {
			shootPoi ??= ride.getCenterPos();
			didShoot = true;
			ride.playSound("buster4", sendRpc: true);
			new MechBusterProj(
				MechBusterWeapon.netWeapon, shootPoi.Value, ride.xDir, player,
				player.getNextActorNetId(), rpc: true
			);
		}
		if (ride.isAnimOver()) {
			ride.changeToIdleOrFall();
		}
	}
}