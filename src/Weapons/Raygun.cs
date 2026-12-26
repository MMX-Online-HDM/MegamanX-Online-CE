using System;
using System.Collections.Generic;
using SFML.Graphics;

namespace MMXOnline;

public class RayGun : AxlWeapon {
	public int laserChargeLevel;

	public RayGun(int altFire) : base(altFire) {
		sprite = "axl_arm_raygun";
		flashSprite = "axl_raygun_flash";
		chargedFlashSprite = "axl_raygun_flash";
		shootSounds = new string[] { "raygun", "raygun", "raygun", "splashLaser" };
		index = (int)WeaponIds.RayGun;
		weaponBarBaseIndex = 30;
		weaponBarIndex = 28;
		weaponSlotIndex = 34;
		killFeedIndex = 33;
		altFireCooldown = 6;
		fireRate = 6;
		rechargeAmmoCooldown = 120;
		altRechargeAmmoCooldown = 120;
		if (altFire == 1) {
			shootSounds[3] = "";
		}
	}

	public override float whiteAxlFireRateMod() {
		return 1.5f;
	}

	public override float whiteAxlAmmoMod() {
		return 1;
	}

	public override float getAmmoUsage(int chargeLevel) {
		if (chargeLevel == 0) {
			return 1f;
		} else {
			if (altFire == 1) {
				if (laserChargeLevel == 0) return 0.1f;
				else if (laserChargeLevel == 1) return 0.25f;
				else return 1f;
			} else {
				return 0.5f;
			}
		}
	}
	public override void axlShoot(Character character, int[] args) {
		if (altShotCooldown > 0) return;
		base.axlShoot(character, args);
	}
	public override void axlAltShoot(Character character, int[] args) {
		if (character is not Axl axl) return;
		if (shootCooldown > 0) return;
		base.axlAltShoot(character, args);
	}
	public override void axlGetAltProjectile(
		Weapon weapon, Point bulletPos, int xDir, Player player, float angle,
		IDamagable? target, Character? headshotTarget, Point cursorPos, int chargeLevel, ushort netId
	) {
		if (player.character is not Axl axl) return;
		Point bulletDir = Point.createFromAngle(angle);
		Projectile bullet;
		if (altFire == 0) {
			bullet = new SplashLaserProj(weapon, bulletPos, player, bulletDir, netId, sendRpc: true);
			bullet = new SplashLaserProj(weapon, bulletPos.add(bulletDir.times(22)), player, bulletDir, player.getNextActorNetId(), sendRpc: true);
			if (player.character != null) RPC.playSound.sendRpc(shootSounds[3], player.character.netId);
		} else {
			if (axl.rayGunAltProj == null) {
				axl.rayGunAltProj = new RayGunAltProj(weapon, bulletPos, cursorPos, 1, player, netId);
			}
			else if (axl.rayGunAltProj.netId != null) {
				netId = axl.rayGunAltProj.netId.Value;
			}
			bullet = axl.rayGunAltProj;
			laserChargeLevel = axl.rayGunAltProj.getChargeLevel();
		}
		if (player.ownedByLocalPlayer) {
			RPC.axlShoot.sendRpc(player.id, bullet.projId, netId, bulletPos, xDir, angle);
		}
	}

	public override void axlGetProjectile(
	    Weapon weapon, Point bulletPos, int xDir, Player player, float angle,
	 	IDamagable? target, Character? headshotTarget, Point cursorPos, int chargeLevel, ushort netId
	) {
		if (player.character is not Axl axl) return;
		Point bulletDir = Point.createFromAngle(angle);
		Projectile? bullet;
		fireRate = 6;
		altFireCooldown = 6;
		bullet = new RayGunProj(weapon, bulletPos, xDir, player, bulletDir, netId);
		if (player.ownedByLocalPlayer) {
			RPC.axlShoot.sendRpc(player.id, bullet.projId, netId, bulletPos, xDir, angle);
		}
	}
}

public class RayGunProj : Projectile {
	float len = 0;
	float lenDelay = 0;
	//float lastAngle;
	const float maxLen = 50;
	public RayGunProj(Weapon weapon, Point pos, int xDir, Player player, Point bulletDir, ushort netProjId) :
		base(weapon, pos, xDir, 400, 1, player, "axl_raygun_laser", 0, 0f, netProjId, player.ownedByLocalPlayer) {
		reflectable = true;
		if ((player?.character as Axl)?.isWhiteAxl() == true) {
			speed = 525;
			damager.hitCooldown = 0;
			maxTime *= 1.5f;
		}
		vel.x = bulletDir.x * speed;
		vel.y = bulletDir.y * speed;
		maxTime = 0.35f;
		projId = (int)ProjIds.RayGun;
		updateAngle();
		destroyOnHitWall = true;
	}

	public void updateAngle() {
		angle = vel.angle;
	}

	public override void update() {
		base.update();
		if (lenDelay > 0.01f) {
			len += Global.spf * 300;
			if (len > maxLen) len = maxLen;
		}
		lenDelay += Global.spf;
	}

	public void reflectSide() {
		vel.x *= -1;
		len = 0;
		lenDelay = 0;
		updateAngle();
	}

	public override void onReflect() {
		reflectSide();
		time = 0;
	}

	public override void onDeflect() {
		base.onDeflect();
		len = 0;
		lenDelay = 0;
		updateAngle();
	}

	public override void render(float x, float y) {
		var normVel = vel.normalize();
		var col1 = new Color(74, 78, 221);
		var col2 = new Color(61, 113, 255);
		var col3 = new Color(215, 244, 255);
		if (Global.level.gameMode.isTeamMode && damager.owner.alliance == GameMode.redAlliance) {
			col1 = new Color(221, 78, 74);
			col2 = new Color(255, 113, 61);
			col3 = new Color(255, 244, 215);
		}

		float xOff1 = -(normVel.x * len);
		float yOff1 = -(normVel.y * len);

		float sin = MathF.Sin(Global.time * 42.5f);

		if (!Options.main.lowQualityParticles()) {
			DrawWrappers.DrawLine(pos.x + xOff1, pos.y + yOff1, pos.x, pos.y, col1, 4 + sin, 0, true);
			DrawWrappers.DrawLine(pos.x + xOff1, pos.y + yOff1, pos.x, pos.y, col2, 2 + sin, 0, true);
			DrawWrappers.DrawLine(pos.x + xOff1, pos.y + yOff1, pos.x, pos.y, col3, 1 + sin, 0, true);
		} else {
			DrawWrappers.DrawLine(pos.x + xOff1, pos.y + yOff1, pos.x, pos.y, col3, 2 + sin, 0, true);
		}
	}
}

public class RayGunAltProj : Projectile {
	Player? player;
	const float range = 150;
	float soundCooldown;
	float chargeTime;
	float chargeDecreaseCooldown;
	Axl? axl;

	public RayGunAltProj(
		Weapon weapon, Point pos, Point cursorPos, int xDir, Player player, ushort netProjId
	) : base(
		weapon, pos, xDir, 0, 1, player, "axl_raygun_laser",
		0, 0.33f, netProjId, player.ownedByLocalPlayer
	) {
		projId = (int)ProjIds.RayGunChargeBeam;
		destroyOnHit = false;
		shouldShieldBlock = false;
		shouldVortexSuck = false;
		reflectable = true;
		this.player = player;
		netcodeOverride = NetcodeModel.FavorAttacker;
		angle = 0;
		axl = (player.character as Axl);

		if (axl != null) {
			if (axl.isWhiteAxl()) {
				damager.damage = 4;
				damager.hitCooldown = 8;
			}
		}
		if (!ownedByLocalPlayer && axl != null) {
			axl.nonOwnerAxlBulletPos = pos;
		}
		canBeLocal = false;
		isMelee = true;
		if (player?.character != null) {
			ownerActor = player.character;
		}
	}

	public int getChargeLevel() {
		if (!ownedByLocalPlayer) {
			return 1;
		}
		int level = 0;
		if (chargeTime >= 1.5f && chargeTime < 3f) {
			level = 1;
		} else if (chargeTime >= 3f) {
			level = 2;
		}
		if (axl?.isWhiteAxl() == true) {
			level += 1;
		}
		return level;
	}

	public override void update() {
		base.update();
		if (!ownedByLocalPlayer) {
			return;
		}
		if (axl?.currentWeapon is not RayGun) {
			destroySelf();
			return;
		} 
		if (axl == null || axl.destroyed == true) {
			destroySelf();
			return;
		}
		Helpers.decrementTime(ref soundCooldown);
		if (soundCooldown == 0) {
			string laserSound = "laser";
			soundCooldown = 0.217f;
			int chargeLevel = getChargeLevel();
			if (chargeLevel == 1) {
				laserSound = "laser2";
				soundCooldown = 0.18f;
			} else if (chargeLevel >= 2) {
				laserSound = "laser3";
				soundCooldown = 0.14f;
			}

			axl?.playSound(laserSound);
		}

		if (!ownedByLocalPlayer) { return; }
		if (axl == null) { return; }

		Point bulletPos = axl.getAxlBulletPos();
		Point destPos = axl.getAxlHitscanPoint(range);
		List<CollideData> hits = Global.level.raycastAll(
			bulletPos, destPos, [typeof(Actor), typeof(Wall)], isChargeBeam: true
		);
		CollideData? closestHit = null;
		float bestDist = float.MaxValue;
		foreach (CollideData hit in hits) {
			if (hit.hitData.hitPoint == null) {
				continue;
			}
			if (hit.gameObject is IDamagable damagable) {
				if (damagable.canBeDamaged(owner.alliance, player?.id, null)) {
					float dist = bulletPos.distanceTo(hit.hitData.hitPoint.Value);
					if (dist < bestDist) {
						bestDist = dist;
						closestHit = hit;
					}
				}
			}
			if (hit.gameObject is Wall) {
				float dist = bulletPos.distanceTo(hit.hitData.hitPoint.Value);
				if (dist < bestDist) {
					bestDist = dist;
					closestHit = hit;
				}
			}
		}

		Helpers.decrementFrames(ref chargeDecreaseCooldown);
		bool chargeIncrease = false;
		if (closestHit != null) {
			destPos = closestHit.hitData?.hitPoint ?? destPos;
			if (closestHit.gameObject is Actor actor && actor.globalCollider != null) {
				int dir = MathF.Sign(bulletPos.x - destPos.x);
				if (dir == 0) { dir = xDir; }
				Rect rect = actor.globalCollider.shape.getRect();
				if (dir == 1) {
					destPos.x = rect.x2;
				} else {
					destPos.x = rect.x1;
				}
			}
			if (closestHit.gameObject is IDamagable) {
				chargeIncrease = true;
				chargeTime += Global.spf;
				chargeDecreaseCooldown = 15;
			}
		}

		if (chargeTime > 0 && !chargeIncrease && chargeDecreaseCooldown == 0) {
			MathF.Ceiling(chargeTime--);
			if (chargeTime <= 0) { chargeTime = 0; }
			chargeDecreaseCooldown = 2;
		}

		if (getChargeLevel() <= 0) {
			damager.damage = 1;
			damager.hitCooldown = 20;
			angle = 0;
		} else if (getChargeLevel() == 1) {
			damager.damage = 2;
			damager.hitCooldown = 16;
			angle = 90;
		} else {
			damager.damage = 4;
			damager.hitCooldown = 8;
			angle = 180;
		}

		int newDir = Math.Sign(destPos.x - bulletPos.x);
		if (newDir != 0) {
			reflectDir = newDir;
		}
		changePos(destPos);

		if (Global.level.isSendMessageFrame() && player != null) {
			RPC.syncAxlBulletPos.sendRpc(player.id, bulletPos);
		}
	}

	public override void render(float x, float y) {
		if (axl == null) {
			return;
		}
		var normVel = vel.normalize();
		var col1 = new Color(74, 78, 221);
		var col2 = new Color(61, 113, 255);
		var col3 = new Color(215, 244, 255);
		if (Global.level.gameMode.isTeamMode && damager.owner.alliance == GameMode.redAlliance) {
			col1 = new Color(221, 78, 74);
			col2 = new Color(255, 113, 61);
			col3 = new Color(255, 244, 215);
		}
		float sin = MathF.Sin(Global.time * 30);
		Point origin;
		if (ownedByLocalPlayer) {
			origin = axl.getAxlBulletPos();
		} else {
			origin = axl.nonOwnerAxlBulletPos;
		}
		int chargeFactor = 0;
		if (getChargeLevel() == 1) chargeFactor = 1;
		else if (getChargeLevel() >= 2) chargeFactor = 2;

		if (!Options.main.lowQualityParticles()) {
			DrawWrappers.DrawLine(origin.x, origin.y, pos.x, pos.y, col1, 3 + sin + chargeFactor, 0, true);
			DrawWrappers.DrawLine(origin.x, origin.y, pos.x, pos.y, col2, 2 + sin + chargeFactor, 0, true);
			DrawWrappers.DrawLine(origin.x, origin.y, pos.x, pos.y, col3, 1 + sin + chargeFactor, 0, true);
		} else {
			DrawWrappers.DrawLine(origin.x, origin.y, pos.x, pos.y, col3, 2 + sin + chargeFactor, 0, true);
		}

		renderHitboxes();
		if (Global.showAIDebug) {
			renderDebugData();
		}
	}

	public override void reflect(Player player, bool sendRpc = false) {
		if (reflectCount > 0) {
			return;
		}
		// Send RPC.
		if (netId != null && sendRpc) {
			RPC.reflect.sendRpc(player.id, netId.Value);
		}
		reflectDamage(player, true);
	}

	public override void deflect(Player player, bool sendRpc = false) {
		if (reflectCount > 0) {
			return;
		}
		onDeflect();
		if (netId != null && sendRpc) {
			RPC.deflect.sendRpc(player.id, netId.Value);
		}
		reflectDamage(player, false);
	}

	// Nuke axl.
	public void reflectDamage(Player player, bool isReflect) {
		destroySelf();
		if (!ownedByLocalPlayer || axl == null ||
			!axl.canBeDamaged(player.alliance, player.id, projId)
		) {
			return;
		}
		float damage = damager.damage;
		if (isReflect) {
			damage *= 2;
		}
		damage -= Helpers.clampMin(damage - 1, 0);
		if (damage > 0) {
			axl.applyDamage(damage, player, this, weapon.index, projId);
		}
		int flinch = getChargeLevel() switch {
			0 => Global.halfFlinch,
			1 => Global.defFlinch,
			_ => Global.superFlinch,
		};
		axl.setHurt(-axl.xDir, flinch, false);
		axl.playSound("plasmaGun", sendRpc: true);
		new Anim(
			axl.getAxlBulletPos(), "splashlaser_fade", -axl.xDir,
			player.getNextActorNetId(), true, sendRpc: true
		);
	}
}

public class SplashLaserProj : Projectile {
	public float maxSpeed = 400;
	public SplashLaserProj(
		Weapon weapon, Point pos, Player player, Point bulletDir, ushort netProjId, bool sendRpc = false
	) : base(
		weapon, pos, 1, 400, 1, player, "splashlaser_proj", 0, 0.3f, netProjId, player.ownedByLocalPlayer
	) {
		fadeSprite = "splashlaser_fade";
		projId = (int)ProjIds.SplashLaser;
		maxTime = 0.4f;
		useGravity = false;
		gravityModifier = 0.5f;
		vel.x = bulletDir.x * speed;
		vel.y = bulletDir.y * speed;
		destroyOnHit = true;
		shouldShieldBlock = true;
		updateAngle();
		if (sendRpc) {
			rpcCreateByteAngle(pos, player, netProjId, bulletDir.byteAngle);
		}
		destroyOnHitWall = true;
	}

	public void updateAngle() {
		angle = vel.angle;
	}
	
	public override void onStart() {
		base.onStart();
		if (!ownedByLocalPlayer) return;
		Character? chr = owner.character;
		if (chr is Axl axl) {
			Point bombCenter = pos;
			Point dirTo = bombCenter.directionTo(axl.getCenterPos());
			if (axl.grounded) {
				chr.pushEffect(new Point(0.025f, 0) * dirTo);
			}
		}
	}


	public override void update() {
		base.update();
		if (!ownedByLocalPlayer) return;
		Character? chr = owner.character;
		if (chr is Axl axl) {
			if (time <= 6f/60f) {
				Point bombCenter = pos;
				Point dirTo = bombCenter.directionTo(axl.getCenterPos());
				if (!axl.grounded) {
					chr.moveXY(dirTo.x * 0.01f, dirTo.y * 0.01f);
				}
			}
		}
		updateAngle();
	}

	public override void onCollision(CollideData other) {
		base.onCollision(other);
		if (other.gameObject is Character chr) {
			chr.burnTime = 0;
		}
		if (other.gameObject is Maverick mav) {
			mav.burnTime = 0;
		}
	}
}

