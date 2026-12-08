using System;
using System.Collections.Generic;
using System.Linq;

namespace MMXOnline;

// Esnentially all "punchy" ride armor.
// As a good chunk of them are really clone-like.
public class RArmorBlackbear : RideArmor {
	public MechPunchWeapon meleeWeapon = new();
	public MechStompWeapon stompWeapon = new();
	public RArmorBlackbear(
		Point pos, Player owner, bool isPlatform, ushort? netId,
		byte? neutralId = null, bool sendRpc = true, bool addToLevel = true
	) : base(
		pos, owner, isPlatform, netId, neutralId, sendRpc, addToLevel
	) {
		cActorId = CActorIds.RideArmorBlackBear;
		vanillaLikeHover = true;
		
		if (sendRpc) {
			RPC.createActor.sendRpc(this, this.owner, null, getSerialExtra());
		}
		spriteFrameToSounds["ra_blackbear_run/2"] = "ridewalk";
		spriteFrameToSounds["ra_blackbear_run/6"] = "ridewalk2";
	}
	
	// TODO: Rename this to a proper name.
	public override string getSprite(string spriteName) => $"ra_blackbear_{spriteName}";
	public override string explosionPieceName(string spriteName) {
		return "ra_blackbear_" + "pieces";
	}
	public override int getHitboxMeleeId(Collider hitbox) {
		bool canDamage = vel.y > 150;
		if (hitbox.name.Contains("stomp") && canDamage) {
			return (int)MeleeIds.Stomp;
		}
		return (int)(sprite.name switch {
			"ra_blackbear_attack" => MeleeIds.Punch,
			"ra_blackbear_attack_air" => MeleeIds.Punch,
			"ra_blackbear_attack_dash" => MeleeIds.Punch,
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

	// Netcode.
	[RpcCreateActor(CActorIds.RideArmorBlackBear)]
	public static Actor rpcInvoke(ActorRpcParameters arg) {
		return new RArmorBlackbear(
			arg.pos, arg.player, arg.extraData[1] == 1,
			arg.netId, arg.extraData[0]
		);
	}

	// Both black bear and the default.
	[CreateLocalActor("ride_armor_b", "ride_armor")]
	public static Actor localInvoke(ActorLocalParameters arg, bool sendRpc) {
		return new RArmorBlackbear(
			arg.pos, arg.player, arg.extraData[0] == 1,
			arg.netId, arg.neutralId, sendRpc
		);
	}
}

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
		spriteFrameToSounds["ra_eg01_run/2"] = "ridewalk";
		spriteFrameToSounds["ra_eg01_run/6"] = "ridewalk2";
		if (sendRpc) {
			RPC.createActor.sendRpc(this, this.owner, null, getSerialExtra());
		}
	}

	public override string getSprite(string spriteName) => $"ra_eg01_{spriteName}";
	public override string explosionPieceName(string spriteName) {
		return "ra_eg01_" + "pieces";
	}
	public override int getHitboxMeleeId(Collider hitbox) {
		bool canDamage = vel.y > 150;
		if (hitbox.name.Contains("stomp") && canDamage) {
			return (int)MeleeIds.Stomp;
		}
		return (int)(sprite.name switch {
			"ra_eg01_attack" => MeleeIds.Punch,
			"ra_eg01_attack_air" => MeleeIds.Punch,
			"ra_eg01_attack_dash" => MeleeIds.Punch,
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

public class RArmorChimera : RideArmor {
	public MechPunchWeapon meleeWeapon = new();
	public MechStompWeapon stompWeapon = new();
	public RArmorChimera(
		Point pos, Player owner, bool isPlatform, ushort? netId,
		byte? neutralId = null, bool sendRpc = true, bool addToLevel = true
	) : base(
		pos, owner, isPlatform, netId, neutralId, sendRpc, addToLevel
	) {
		cActorId = CActorIds.RideArmorChimera;
		spriteFrameToSounds["ra_chimera_run/2"] = "ridewalk";
		spriteFrameToSounds["ra_chimera_run/6"] = "ridewalk2";
		if (sendRpc) {
			RPC.createActor.sendRpc(this, this.owner, null, getSerialExtra());
		}
	}

	public override string getSprite(string spriteName) => $"ra_chimera_{spriteName}";
	public override string explosionPieceName(string spriteName) {
		return "ra_chimera_" + "pieces";
	}
	public override int getHitboxMeleeId(Collider hitbox) {
		bool canDamage = vel.y > 150;
		if (hitbox.name.Contains("stomp") && canDamage) {
			return (int)MeleeIds.Stomp;
		}
		return (int)(sprite.name switch {
			"ra_chimera_attack" => MeleeIds.Punch,
			"ra_chimera_attack_air" => MeleeIds.Punch,
			"ra_chimera_attack_dash" => MeleeIds.Punch,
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

	[RpcCreateActor(CActorIds.RideArmorChimera)]
	public static Actor rpcInvoke(ActorRpcParameters arg) {
		return new RArmorChimera(
			arg.pos, arg.player, arg.extraData[1] == 1,
			arg.netId, arg.extraData[0]
		);
	}

	[CreateLocalActor("ride_armor_c")]
	public static Actor localInvoke(ActorLocalParameters arg, bool sendRpc) {
		return new RArmorChimera(
			arg.pos, arg.player, arg.extraData[0] == 1,
			arg.netId, arg.neutralId, sendRpc
		);
	}
}