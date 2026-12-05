using System;
using System.Collections.Generic;
using System.Linq;
using SFML.Graphics;

namespace MMXOnline;
public class Chimera : RideArmor2 {
	public MechPunchWeapon meleeWeapon = new();
	public MechStompWeapon stompWeapon = new();
	public Chimera(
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

		spriteFrameToSounds["chimera_run/5"] = "ridewalk2X3";
		spriteFrameToSounds["chimera_run/10"] = "ridewalkX3";

		spriteToCollider["deact*"] = getLowCollider();
		spriteToCollider["warp_beam"] = null;

		altSoundId = AltSoundIds.X3;
		cActorId = CActorIds.RideArmor;
		if (sendRpc) {
			RPC.createActor.sendRpc(this, owner, owner.character, getSerialExtra());
		}
	}
	public override string getSprite(string spriteName) {
		return "chimera_" + spriteName;
	}
	public override string explosionPieceName(string spriteName) {
		return "chimera_" + "pieces";
	}
	public override bool canAirDash() {
		return false;
	}
	public override Point hoverExhaustPos() {
		return new Point(pos.x - 20 * xDir, pos.y - 20);
	}
	public override int getHitboxMeleeId(Collider hitbox) {
		bool canDamage = vel.y > 150;
		if (sprite.name is "chimera_fall" && canDamage) {
			return (int)MeleeIds.Stomp;
		}
		if (hitbox.name.Contains("stomp") && canDamage) {
			return (int)MeleeIds.Stomp;
		}
		return (int)(sprite.name switch {
			"chimera_attack" => MeleeIds.Punch,
			"chimera_attack_air" => MeleeIds.Punch,
			"chimera_attack_dash" => MeleeIds.Punch,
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
				stompWeapon, projPos, ProjIds.MechStomp, player,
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