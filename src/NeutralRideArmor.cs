using System;
using System.Collections.Generic;
using System.Linq;
using SFML.Graphics;

namespace MMXOnline;
public class NeutralRideArmor : RideArmor2 {
	public MechPunchWeapon meleeWeapon = new();
	public MechStompWeapon stompWeapon = new();
	public NeutralRideArmor(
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

		vanillaLikeHover = true;

		Global.level.addGameObject(this);

		spriteFrameToSounds["enutralra_run/2"] = "ridewalk";
		spriteFrameToSounds["neutralra_run/6"] = "ridewalk2";

		spriteToCollider["deact*"] = getLowCollider();
		spriteToCollider["warp_beam"] = null;

		chargeEffect = new ChargeEffect();
		cActorId = CActorIds.RideArmor;
		if (sendRpc) {
			RPC.createActor.sendRpc(this, owner, owner.character, getSerialExtra());
		}
	}
	public override string getSprite(string spriteName) {
		return "neutralra_" + spriteName;
	}
	public override int getHitboxMeleeId(Collider hitbox) {
		return (int)(sprite.name switch {
			"neutralra_attack" => MeleeIds.Punch,
			"neutralra_attack_air" => MeleeIds.Punch,
			"neutralra_attack_dash" => MeleeIds.Punch,
			"neutralra_fall" => MeleeIds.Stomp,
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


}