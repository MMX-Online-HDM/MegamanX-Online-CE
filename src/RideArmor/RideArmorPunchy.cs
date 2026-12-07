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
		
		if (sendRpc) {
			RPC.createActor.sendRpc(this, this.owner, null, getSerialExtra());
		}
		spriteFrameToSounds["ridearmor_run/2"] = "ridewalk";
		spriteFrameToSounds["ridearmor_run/6"] = "ridewalk2";
	}
	
	// TODO: Rename this to a proper name.
	public override string getSprite(string spriteName) => $"ridearmor_{spriteName}";
	public override int getHitboxMeleeId(Collider hitbox) {
		return (int)(sprite.name switch {
			"ridearmor_attack" => MeleeIds.Punch,
			"ridearmor_attack_air" => MeleeIds.Punch,
			"ridearmor_attack_dash" => MeleeIds.Punch,
			"ridearmor_fall" => MeleeIds.Stomp,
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
	public RArmorEG01(
		Point pos, Player owner, bool isPlatform, ushort? netId,
		byte? neutralId = null, bool sendRpc = true, bool addToLevel = true
	) : base(
		pos, owner, isPlatform, netId, neutralId, sendRpc, addToLevel
	) {
		cActorId = CActorIds.RideArmorEG01;

		if (sendRpc) {
			RPC.createActor.sendRpc(this, this.owner, null, getSerialExtra());
		}
	}

	public override string getSprite(string spriteName) => $"ridearmor_{spriteName}";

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

public class RArmorKangaroo : RideArmor {
	public RArmorKangaroo(
		Point pos, Player owner, bool isPlatform, ushort? netId,
		byte? neutralId = null, bool sendRpc = true, bool addToLevel = true
	) : base(
		pos, owner, isPlatform, netId, neutralId, sendRpc, addToLevel
	) {
		cActorId = CActorIds.RideArmorKangaroo;

		if (sendRpc) {
			RPC.createActor.sendRpc(this, this.owner, null, getSerialExtra());
		}
	}
	
	public override string getSprite(string spriteName) => $"kangaroo_{spriteName}";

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
}
