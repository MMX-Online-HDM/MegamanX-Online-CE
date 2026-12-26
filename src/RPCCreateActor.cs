using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Lidgren.Network;

namespace MMXOnline;

public enum CActorIds {
	Default,
	// HP
	LargeHealthPickup,
	SmallHealthPickup,
	// Ammo
	LargeAmmoPickup,
	SmallAmmoPickup,
	// Ride Armors.
	RideArmorEG01,
	RideArmorEG01Alt,
	RideArmorBlackBear,
	RideArmorBlackBearMK2,
	RideArmorRabbit,
	RideArmorChimera,
	RideArmorKangaroo,
	RideArmorHawk,
	RideArmorFrog,
	RideArmorGoliath,
	RideArmorMiniGoliath,
	RideArmorCyclops,
	RideArmorDevilBear,
	// Ride Chasers.
	RideChaserCheval,
	// Turrets.
	CrystalHunterCharged,
	RaySplasherTurret,
	// Wolf Sigma.
	WolfSigmaHead,
	WolfSigmaHand,
	// ViralSummons.
	ViralSigmaMechaniloidPlaceholder,
	ViralSigmaTank,
	ViralSigmaFish,
	ViralSigmaHopper,
	// Sigma puppets, X1.
	SigmaChillPenguin,
	SigmaSparkMandrill,
	SigmaArmoredArmadillo,
	SigmaLaunchOctopus,
	SigmaBoomerangKuwanger,
	SigmaStingChameleon,
	SigmaStormEagle,
	SigmaFlameMammoth,
	SigmaVelguarder,
	// Sigma puppets, X2.
	SigmaWireSponge,
	SigmaWheelGator,
	SigmaBubbleCrab,
	SigmaFlameStag,
	SigmaMorphMoth,
	SigmaMorphMothCocoon,
	SigmaMagnaCentipede,
	SigmaCrystalSnail,
	SigmaOverdriveOstrich,
	SigmaDarkZero,
	SigmaCrystalSnailShell,
	// Sigma puppets, X3.
	SigmaBlizzardBuffalo,
	SigmaToxicSeahorse,
	SigmaTunnelRhino,
	SigmaVoltCatfish,
	SigmaCrushCrawfish,
	SigmaNeonTiger,
	SigmaGravityBeetle,
	SigmaBlastHornet,
	SigmaDrDoppler,
	// Enemies.
	Met,
}

public partial class RPCCreateActor : RPC {
	public RPCCreateActor() {
		netDeliveryMethod = NetDeliveryMethod.ReliableOrdered; 
		isPreUpdate = true;
	}

	public override void invoke(params byte[] arguments) {
		// Data of the array.
		bool[] dataInf = Helpers.byteToBoolArray(arguments[0]);
		// Always present values.
		byte playerId = arguments[1];
		int cActorId = BitConverter.ToUInt16(arguments.AsSpan()[2..4]);
		float xPos = BitConverter.ToSingle(arguments.AsSpan()[4..8]);
		float yPos = BitConverter.ToSingle(arguments.AsSpan()[8..12]);
		ushort netIdByte = BitConverter.ToUInt16(arguments.AsSpan()[12..14]);
		// Angle and Dir
		int xDir = arguments[14] - 1;
		float byteAngle = 0;
		float angle = 0;
		// Optional arguments.
		int index = 15;
		if (dataInf[0]) {
			byteAngle = arguments[index];
			angle = byteAngle * 1.40625f;
			index++;
		}
		Actor? owner = null;
		if (dataInf[1]) {
			owner = Global.level.getActorByNetId(
				BitConverter.ToUInt16(arguments.AsSpan()[index..(index+2)]),
				true
			);
			index += 2;
		}
		// Extra arguments.
		byte[] extraData;
		if (dataInf[2] && arguments.Length >= index + 1) {
			extraData = arguments[index..];
		} else {
			extraData = [];
		}

		Player? player = Global.level.getPlayerById(playerId);
		if (player == null || player.ownedByLocalPlayer) { return; }
		if (Global.level.getActorByNetId(netIdByte) != null) { return; }
		if (Global.level.recentlyDestroyedNetActors.ContainsKey(netIdByte)) { return; }
		Point pos = new Point(xPos, yPos);

		if (functs.ContainsKey(cActorId)) {
			ActorRpcParameters args = new() {
				actorId = cActorId,
				pos = pos,
				xDir = xDir,
				player = player,
				netId = netIdByte,
				angle = 0,
				byteAngle = 0,
				extraData = extraData,
				owner = owner,
			};
			functs[cActorId](args);
			return;
		}
	}

	public void sendRpc(Actor actor, Player player, Actor? owner, params byte[] extraData) {
		if (Global.serverClient == null || !actor.ownedByLocalPlayer) {
			return;
		}
		sendRpc(
			actor, actor.pos, actor.xDir, player, (int)actor.cActorId,
			actor.netId, owner, actor.byteAngle, extraData
		);
	}

	public void sendRpc(
		Actor actor, Point pos, int xDir, Player player, int cActorId, ushort? netId,
		Actor? owner = null, float? byteAngle = null, byte[]? extraData = null
	) {
		if (Global.serverClient == null) {
			return;
		}
		if (player == null) {
			throw new Exception(
				$"Attempt to create RPC of projectile type {actor.getActorTypeName()} without a owner player."
			);
		}
		if (netId == null) {
			throw new Exception(
				$"Attempt to create RPC of projectile type {actor.getActorTypeName()} with null ID"
			);
		}
		if (cActorId == (int)CActorIds.Default) {
			throw new Exception(
				$"Attempt to create RPC of projectile type {actor.getActorTypeName()} with default CID"
			);
		}

		sendRpc(getSendBytes(
			pos, xDir, player.id, cActorId, netId,
			owner, byteAngle, extraData
		));
	}

	public byte[] getSendBytes(ActorRpcParameters args) {
		return getSendBytes(
			args.pos, args.xDir, args.player.id, args.actorId, args.netId,
			args.owner, args.byteAngle, args.extraData
		);
	}

	public byte[] getSendBytes(
		Point pos, int xDir, int playerId, int cActorId, ushort? netId,
		Actor? owner = null, float? byteAngle = null, byte[]? extraData = null
	) {
		if (netId == null) {
			throw new Exception(
				$"Attempt to create RPC of projectile with null ID"
			);
		}
		byte[] cActorIdBytes = BitConverter.GetBytes((ushort)cActorId);
		byte[] xBytes = BitConverter.GetBytes(pos.x);
		byte[] yBytes = BitConverter.GetBytes(pos.y);
		byte[] netIdByte = BitConverter.GetBytes(netId.Value);
		// Create bools of data.
		byte dataInf = Helpers.boolArrayToByte([
			byteAngle != null && byteAngle != 0,
			owner?.netId != null,
			extraData != null && extraData.Length > 0,
		]);
		byte netDir = (byte)(Math.Sign(xDir) + 1);

		// Create byte list.
		List<byte> bytes = [
			dataInf, (byte)playerId,
			cActorIdBytes[0], cActorIdBytes[1],
			xBytes[0], xBytes[1], xBytes[2], xBytes[3],
			yBytes[0], yBytes[1], yBytes[2], yBytes[3],
			netIdByte[0], netIdByte[1],
			netDir
		];
		if (byteAngle != null && byteAngle != 0) {
			bytes.Add((byte)(Math.Round(byteAngle.Value) % 256));
		}
		if (owner?.netId != null) {
			bytes.AddRange(BitConverter.GetBytes(owner.netId.Value));
		}
		if (extraData != null && extraData.Length > 0) {
			bytes.AddRange(extraData);
		}
		return bytes.ToArray();
	}

	public void sendRpc(byte[] args) {
		Global.serverClient?.rpc(this, args);
	}
}

public struct ActorRpcParameters {
	public int actorId;
	public Point pos;
	public int xDir;
	public Player player;
	public ushort netId;
	public byte[] extraData;
	public float angle;
	public float byteAngle;
	public Actor owner;
}

public struct ActorLocalParameters {
	public Point pos;
	public int xDir;
	public float byteAngle;
	public Player player;
	public ushort netId;
	public byte[] extraData;
	public Actor owner;
	public byte? neutralId;
}

// For creating stuff structures.
public delegate Actor ActorRpcCreate(ActorRpcParameters arg);

[AttributeUsage(AttributeTargets.Method)]
public class RpcCreateActorAttribute : Attribute {
	public CActorIds[] actorIds;

	public RpcCreateActorAttribute(params int[] actorIds) {
		this.actorIds = actorIds.Cast<CActorIds>().ToArray();
	}
	public RpcCreateActorAttribute(params CActorIds[] actorIds) {
		this.actorIds = actorIds;
	}

	public static void populateInvokeList(bool isFirstLoad = false) {
		// Local Invoke array.
		MethodInfo[] invokeFields = (
			// Get the current exe/dll data.
			Assembly.GetExecutingAssembly()
			// Get every single class inside the program.
			.GetTypes()
			// Select all public static stuff in the program.
			.SelectMany(type => type.GetMethods(BindingFlags.Public | BindingFlags.Static))
			// Select now those marked with [RpcCreateActor].
			.Where(f => f.IsDefined(typeof(RpcCreateActorAttribute), false))
			// Put all that thing in a array.
			.ToArray()
		);

		foreach (MethodInfo data in invokeFields) {
			// Get main attrib. Usually this should always exist.
			// We error check anyway in case something very off goes on.
			RpcCreateActorAttribute? attrib = data.GetCustomAttribute<RpcCreateActorAttribute>();
			if (attrib == null) {
				throw new Exception($"Error parsing CreateActor attrib on {data}");
			}
			// Get function.
			// This can be the wrong function so we check that.
			ActorRpcCreate? value = data.CreateDelegate<ActorRpcCreate>();
			if (value == null) {
				throw new Exception($"Error parsing CreateActor function on {attrib.actorIds[0]}");
			}
			// Iterate each projId.
			foreach (CActorIds actorId in attrib.actorIds) {
				// Int cast.
				int intId = (int)actorId;
				// Avoid duplicates.
				if (RPCCreateActor.functs.ContainsKey(intId) && isFirstLoad) {
					throw new Exception($"Error on CreateActor attrib, {actorId} already exists.");
				} else {
					RPCCreateActor.functs.Remove(intId);
				}
				// Add to main list.
				RPCCreateActor.functs.Add(intId, value);
			}
		}
	}
}


// Old stuff.
public enum NetActorCreateId {
	Default,
	RideArmor = 100,
	RaySplasherTurret,
	DWrapBigBubble,
	Rush,
	CopyVisionClone,
	ChillPenguin,
	SparkMandrill,
	ArmoredArmadillo,
	LaunchOctopus,
	BoomerangKuwanger,
	StingChameleon,
	StormEagle,
	FlameMammoth,
	Velguarder,
	WolfSigmaHead,
	WolfSigmaHand,
	// Other stuff.
	MechaniloidTank,
	MechaniloidFish,
	MechaniloidHopper,
	WireSponge,
	WheelGator,
	BubbleCrab,
	FlameStag,
	MorphMoth,
	MorphMothCocoon,
	MagnaCentipede,
	CrystalSnail,
	OverdriveOstrich,
	FakeZero,
	CrystalHunterCharged,
	CrystalSnailShell,
	BlizzardBuffalo,
	ToxicSeahorse,
	TunnelRhino,
	VoltCatfish,
	CrushCrawfish,
	NeonTiger,
	GravityBeetle,
	BlastHornet,
	DrDoppler,
	RideChaser,
}
