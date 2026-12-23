using System;

namespace MMXOnline;

public enum VileMechMenuType {
	None = -1,
	All,
}

public class MechMenuWeapon : Weapon {
	public bool isMenuOpened;
	public const int weight = 16;
	public MechMenuWeapon(VileMechMenuType type) : base() {
		ammo = 0;
		index = (int)WeaponIds.MechMenuWeapon;
		weaponSlotIndex = 46;
		this.type = (int)type;
		drawAmmo = false;
		drawCooldown = false;

		if (type == VileMechMenuType.None) {
			displayName = "None";
			description = new string[] { "Do not equip Ride Armors." };
			killFeedIndex = 126;
		} else if (type == VileMechMenuType.All) {
			displayName = "All";
			description = new string[] { "Vile has all 4 Ride Armors available", "to call down on the battlefield." };
			killFeedIndex = 178;
			vileWeight = weight;
		}
		/*
		else if (type == VileMechMenuType.N)
		{
			displayName = "N";
			description = new string[] { "Vile can call down the", "Neutral Ride Armor." };
			killFeedIndex = 0;
		}
		else if (type == VileMechMenuType.K)
		{
			displayName = "K";
			description = new string[] { "Vile can call down the", "Kangaroo Ride Armor." };
			killFeedIndex = 0;
		}
		else if (type == VileMechMenuType.H)
		{
			displayName = "H";
			description = new string[] { "Vile can call down the", "Hawk Ride Armor." };
			killFeedIndex = 0;
		}
		else if (type == VileMechMenuType.F)
		{
			displayName = "F";
			description = new string[] { "Vile can call down the", "Frog Ride Armor." };
			killFeedIndex = 0;
		}
		*/
	}
}

public class MechPunchWeapon : Weapon {
	public static MechPunchWeapon netWeapon = new();

	public MechPunchWeapon() : base() {
		index = (int)WeaponIds.MechPunch;
		killFeedIndex = 18;
	}
}

public class MechKangarooPunchWeapon : Weapon {
	public static MechKangarooPunchWeapon netWeapon = new();

	public MechKangarooPunchWeapon() : base() {
		index = (int)WeaponIds.MechKangarooPunch;
		killFeedIndex = 49;
	}
}

public class MechGoliathPunchWeapon : Weapon {
	public static MechGoliathPunchWeapon netWeapon = new();

	public MechGoliathPunchWeapon() : base() {
		index = (int)WeaponIds.MechGoliathPunch;
		killFeedIndex = 57;
	}
}

public class MechDevilBearPunchWeapon : Weapon {
	public static MechDevilBearPunchWeapon netWeapon = new();

	public MechDevilBearPunchWeapon() : base() {
		index = (int)WeaponIds.MechDevilBearPunch;
		killFeedIndex = 176;
	}
}

public class MechStompWeapon : Weapon {
	public static MechStompWeapon netWeapon = new();

	public MechStompWeapon() : base() {
		index = (int)WeaponIds.MechStomp;
		killFeedIndex = 19;
	}
}

public class MechKangarooStompWeapon : Weapon {	
	public static MechStompWeapon netWeapon = new();

	public MechKangarooStompWeapon() : base() {
		index = (int)WeaponIds.MechKangarooStomp;
		killFeedIndex = 58;
	}
}

public class MechFrogStompWeapon : Weapon {
	public static MechFrogStompWeapon netWeapon = new();

	public MechFrogStompWeapon() : base() {
		index = (int)WeaponIds.MechFrogStomp;
		killFeedIndex = 51;
	}
}

public class MechFrogStompShockwave : Projectile {
	public MechFrogStompShockwave(Weapon weapon, Point pos, int xDir, Player player, ushort netProjId, bool rpc = false) :
		base(weapon, pos, xDir, 0, 0, player, "groundpound_explosion", 0, 1f, netProjId, player.ownedByLocalPlayer) {
		maxTime = 0.75f;
		projId = (int)ProjIds.MechFrogStompShockwave;
		yScale = 0.5f;
		destroyOnHit = false;
		shouldShieldBlock = false;
		shouldVortexSuck = false;

		if (rpc) {
			rpcCreate(pos, player, netProjId, xDir);
		}
	}

	public override void onStart() {
		base.onStart();
		shakeCamera();
	}

	public override void update() {
		base.update();
		if (isAnimOver()) {
			destroySelf(disableRpc: true);
		}
	}
}

public class MechHawkStompWeapon : Weapon {
	public static MechHawkStompWeapon netWeapon = new();

	public MechHawkStompWeapon() : base() {
		index = (int)WeaponIds.MechHawkStomp;
		killFeedIndex = 59;
	}
}

public class MechGoliathStompWeapon : Weapon {
	public static MechGoliathStompWeapon netWeapon = new();

	public MechGoliathStompWeapon() : base() {
		index = (int)WeaponIds.MechGoliathStomp;
		killFeedIndex = 60;
	}
}

public class MechDevilBearStompWeapon : Weapon {
	public static MechDevilBearStompWeapon netWeapon = new();

	public MechDevilBearStompWeapon() : base() {
		index = (int)WeaponIds.MechDevilBearStomp;
		killFeedIndex = 177;
	}
}

public class MechChainChargeWeapon : Weapon {
	public static MechChainChargeWeapon netWeapon = new();

	public MechChainChargeWeapon() : base() {
		index = (int)WeaponIds.MechChainCharge;
		killFeedIndex = 49;
	}
}

public class MechChainWeapon : Weapon {
	public static MechChainWeapon netWeapon = new();

	public MechChainWeapon() : base() {
		index = (int)WeaponIds.MechChain;
		killFeedIndex = 49;
	}
}

public class MechMissileWeapon : Weapon {
	public static MechMissileWeapon netWeapon = new();

	public MechMissileWeapon() : base() {
		index = (int)WeaponIds.MechMissile;
		killFeedIndex = 50;
	}
}

public class RAHawkMissile : Projectile, IDamagable {
	public Character? target;
	public float smokeTime = 0;
	public bool isDown;
	public RAHawkMissile(
		Point pos, int xDir, Actor owner, bool isDown, ushort? netId,
		bool sendRpc = false, Player? altPlayer = null
	) : base(
		pos, xDir, owner, "ra_hawk_missile", netId, altPlayer
	) {
		weapon = MechMissileWeapon.netWeapon;
		vel.x = 400 * xDir;
		damager.damage = 2;
		projId = (int)ProjIds.RAHawkMissile;
		maxTime = 0.5f;
		fadeOnAutoDestroy = true;
		fadeSprite = "explosion";
		fadeSound = "explosionX3";
		reflectableFBurner = true;
		this.isDown = isDown;
		if (isDown) {
			angle = 90 * xDir;
			vel.x = 0;
			vel.y = 400;
		}
		if (sendRpc) {
			rpcCreate(pos, owner, ownerPlayer, netId, xDir, (byte)(isDown ? 1 : 0));
		}
	}

	[RPCCreateProj(ProjIds.RAHawkMissile)]
	public static Projectile rpcInvoke(ProjParameters args) {
		return new RAHawkMissile(
			args.pos, args.xDir, args.owner, args.extraData[0] == 1, args.netId, altPlayer: args.player
		);
	}

	public override void preUpdate() {
		base.preUpdate();
		updateProjectileCooldown();
	}

	public override void update() {
		base.update();

		smokeTime += Global.spf;
		if (smokeTime > 0.2) {
			smokeTime = 0;
			new Anim(pos, "torpedo_smoke", 1, null, true);
		}
	}

	public void applyDamage(float damage, Player? owner, Actor? actor, int? weaponIndex, int? projId) {
		if (damage > 0) {
			destroySelf();
		}
	}

	public bool canBeDamaged(int damagerAlliance, int? damagerPlayerId, int? projId) {
		return damager.owner.alliance != damagerAlliance;
	}
}

public class MechTorpedoWeapon : Weapon {
	public MechTorpedoWeapon() : base() {
		index = (int)WeaponIds.MechTorpedo;
		weaponBarBaseIndex = 52;
		weaponBarIndex = 52;
		killFeedIndex = 52;
	}
}

public class MechChainProj : Projectile {
	public MechChainProj(Weapon weapon, Point pos, int xDir, Player player, ushort netProjId, bool rpc = false) :
		base(weapon, pos, xDir, 0, 3, player, "ra_kangaroo_chain_proj", Global.defFlinch, 0.5f, netProjId, player.ownedByLocalPlayer) {
		projId = (int)ProjIds.MechChain;

		destroyOnHit = false;
		shouldShieldBlock = false;
		shouldVortexSuck = false;

		if (rpc) {
			rpcCreate(pos, player, netProjId, xDir);
		}
		canBeLocal = false;
	}
	public override void onHitDamagable(IDamagable damagable) {
		base.onHitDamagable(damagable);
	}
}

public class MechBusterWeapon : Weapon {
	public static MechBusterWeapon netWeapon = new();

	public MechBusterWeapon() : base() {
		index = (int)WeaponIds.MechBuster;
		weaponBarBaseIndex = 53;
		weaponBarIndex = 53;
		killFeedIndex = 53;
	}
}

public class MechBusterProj : Projectile {
	public MechBusterProj(Weapon weapon, Point pos, int xDir, Player player, ushort netProjId, bool rpc = false) :
		base(weapon, pos, xDir, 200, 4, player, "ra_minigoliath_proj", Global.defFlinch, 0.25f, netProjId, player.ownedByLocalPlayer) {
		projId = (int)ProjIds.MechBuster;
		maxTime = 0.75f;
		if (rpc) {
			rpcCreate(pos, owner, ownerPlayer, netId, xDir);
		}
	}
	public static Projectile rpcInvoke(ProjParameters args) {
		return new MechBusterProj(
			args.pos, args.xDir, args.owner,
			args.player, args.netId
		);
	}
}

public class MechBusterProj2 : Projectile {
	int type = 0;
	float startY;
	public MechBusterProj2(Weapon weapon, Point pos, int xDir, int type, Player player, ushort netProjId, bool rpc = false) :
		base(weapon, pos, xDir, 200, 4, player, "ra_minigoliath_proj2", Global.defFlinch, 0.25f, netProjId, player.ownedByLocalPlayer) {
		maxTime = 0.75f;
		projId = (int)ProjIds.MechBuster2;
		startY = pos.y;
		this.type = type;
		if (rpc) {
			rpcCreate(pos, owner, ownerPlayer, netId, xDir, (byte)type);
		}
		projId = (int)ProjIds.MechBuster;
	}
	public static Projectile rpcInvoke(ProjParameters args) {
		return new MechBusterProj2(
			args.pos, args.xDir, args.owner,
			args.player, args.extraData[0], args.netId
		);
	}

	public override void update() {
		base.update();
		float offsetY;
		if (type == 0) {
			offsetY = 25 * MathF.Sin(Global.time * 10);
		} else {
			offsetY = 25 * MathF.Sin(MathF.PI + Global.time * 10);
		}
		changePos(new Point(pos.x, startY + offsetY));
	}
}

public class TorpedoProjMech : Projectile, IDamagable {
	public Actor? target;
	public float smokeTime = 0;
	public float maxSpeed = 150;
	public bool homing = true;

	public TorpedoProjMech(
		Point pos, int xDir, Actor owner, ushort? netId, float? angle = null,
		Player? altPlayer = null, bool sendRpc = false
	) : base(
		pos, xDir, owner, "ra_frog_torpedo", netId, altPlayer	
	) {
		weapon = RideArmor.netWeapon;
		damager.damage = 2;
		vel = new Point(1 * xDir, 0);
		fadeSprite = "explosion";
		fadeSound = "explosion";
		maxTime = 2f;
		projId = (int)ProjIds.MechTorpedo;
		fadeOnAutoDestroy = true;
		reflectableFBurner = true;
		customAngleRendering = true;
		this.angle = this.xDir == -1 ? 180 : 0;
		if (angle != null) {
			this.angle = angle.Value + (this.xDir == -1 ? 180 : 0);
		}
		if (sendRpc) {
			rpcCreate(pos, owner, ownerPlayer, netId, xDir);
		}
		canBeLocal = false;
	}

	public static Projectile rpcInvoke(ProjParameters args) {
		return new TorpedoProjMech(
			args.pos, args.xDir, args.owner, args.netId, altPlayer: args.player
		);
	}

	public void checkLandFrogTorpedo() {
		if (!isUnderwater()) {
			useGravity = true;
			maxTime = 1f;
			homing = false;
		} else {
			useGravity = true;
			homing = true;
		}
	}

	public void reflect(float reflectAngle) {
		angle = reflectAngle;
		target = null;
	}

	public override void preUpdate() {
		base.preUpdate();
		updateProjectileCooldown();
	}

	public override void update() {
		base.update();
		checkLandFrogTorpedo();
		if (ownedByLocalPlayer && homing) {
			if (target != null) {
				if (!Global.level.hasGameObject(target)) {
					target = null;
				}
			}
			if (target != null) {
				if (time < 3f) {
					var dTo = pos.directionTo(target.getCenterPos()).normalize();
					var destAngle = MathF.Atan2(dTo.y, dTo.x) * 180 / MathF.PI;
					destAngle = Helpers.to360(destAngle);
					angle = Helpers.lerpAngle(angle, destAngle, Global.spf * 3);
				}
			}
			if (time >= 0.15) {
				target = Global.level.getClosestTarget(
					pos, damager.owner.alliance, true, aMaxDist: 224
				);
			} else if (time < 0.15) {
				//this.vel.x += this.xDir * Global.spf * 300;
			}
			vel.x = Helpers.cosd(angle) * maxSpeed;
			vel.y = Helpers.sind(angle) * maxSpeed;
		}
		smokeTime += Global.spf;
		if (smokeTime > 0.2) {
			smokeTime = 0;
			if (homing) new Anim(pos, "torpedo_smoke", 1, null, true);
		}
	}
	public override void renderFromAngle(float x, float y) {
		var angle = this.angle;
		var xDir = 1;
		var yDir = 1;
		var frameIndex = 0;
		float normAngle = 0;
		if (angle < 90) {
			xDir = 1;
			yDir = -1;
			normAngle = angle;
		}
		if (angle >= 90 && angle < 180) {
			xDir = -1;
			yDir = -1;
			normAngle = 180 - angle;
		} else if (angle >= 180 && angle < 270) {
			xDir = -1;
			yDir = 1;
			normAngle = angle - 180;
		} else if (angle >= 270 && angle < 360) {
			xDir = 1;
			yDir = 1;
			normAngle = 360 - angle;
		}

		if (normAngle < 18) frameIndex = 0;
		else if (normAngle >= 18 && normAngle < 36) frameIndex = 1;
		else if (normAngle >= 36 && normAngle < 54) frameIndex = 2;
		else if (normAngle >= 54 && normAngle < 72) frameIndex = 3;
		else if (normAngle >= 72 && normAngle < 90) frameIndex = 4;

		sprite.draw(frameIndex, pos.x + x, pos.y + y, xDir, yDir, getRenderEffectSet(), 1, 1, 1, zIndex, actor: this);
	}
	public void applyDamage(float damage, Player? owner, Actor? actor, int? weaponIndex, int? projId) {
		if (damage > 0) {
			destroySelf();
		}
	}
	public bool canBeDamaged(int damagerAlliance, int? damagerPlayerId, int? projId) {
		return damager.owner.alliance != damagerAlliance;
	}
}
