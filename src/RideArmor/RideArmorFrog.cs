using System;

namespace MMXOnline;

public class RArmorFrog : RideArmor {
	public RArmorFrog(
		Point pos, Player owner, bool isPlatform, ushort? netId,
		byte? neutralId = null, bool sendRpc = true, bool addToLevel = true
	) : base(
		pos, owner, isPlatform, netId, neutralId, sendRpc, addToLevel
	) {
		cActorId = CActorIds.RideArmorFrog;

		if (sendRpc) {
			RPC.createActor.sendRpc(this, this.owner, null, getSerialExtra());
		}
	}
	
	public override string getSprite(string spriteName) => $"frog_{spriteName}";

	[RpcCreateActor(CActorIds.RideArmorKangaroo)]
	public static Actor rpcInvoke(ActorRpcParameters arg) {
		return new RArmorFrog(
			arg.pos, arg.player, arg.extraData[1] == 1,
			arg.player.getNextActorNetId(), arg.extraData[0]
		);
	}

	[CreateLocalActor("ride_armor_f")]
	public static Actor localInvoke(ActorLocalParameters arg, bool sendRpc) {
		return new RArmorFrog(
			arg.pos, arg.player, arg.extraData[0] == 1,
			arg.player.getNextActorNetId(), arg.neutralId, sendRpc
		);
	}
}
