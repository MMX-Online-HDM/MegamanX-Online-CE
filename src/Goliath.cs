using System;
using System.Collections.Generic;
using System.Formats.Asn1;
using System.Linq;
using SFML.Graphics;

namespace MMXOnline;
public class Goliath : RideArmor2 {
	public MechGoliathPunchWeapon meleeWeapon = new();
	public MechGoliathStompWeapon stompWeapon = new();
    public MechBusterWeapon busterWeapon = new();
    public Point? shootPosb => getFirstPOIOrDefault("b", 0);
    public Point? shootPosAnim => getFirstPOIOrDefault("c", 0);
	public Point? shootPosTrap => getFirstPOIOrDefault("trap", 0);
	public Point? shootPosAnimTrap => getFirstPOIOrDefault("t", 0);
    public Anim? goliathBusterAnim;
	public Anim? goliathTrapAnim;
    public bool busterOnce;
	public bool trapOnce;
	public bool canBuster;
	public bool canTrap;
	public float shootTrapTime;
	public float busterAmmo;
	public float trapAmmo;
	public float busterAmmoMax = 32;
	public float trapAmmoMax = 40;
	public bool healedOnEnter;
	public int shootIndex;
	public float xMultiplier;
	public Goliath(
		Player owner, Point pos, ushort? netId, bool ownedByLocalPlayer, bool sendRpc = false
	) : base(
		 owner, pos, netId, ownedByLocalPlayer, true
	) {
		netOwner = owner;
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
		health = 1;
		goliathHealth = 1;

		vanillaLikeHover = true;
		busterAmmo = busterAmmoMax;
		trapAmmo = trapAmmoMax;
		fillHealthToMax();
        zIndex = ZIndex.Character - 100;
        invulnTime = 1;
		onceFilled = false;
		Global.level.addGameObject(this);

		spriteFrameToSounds["brownbear_run/3"] = "ridewalk2X3";
		spriteFrameToSounds["brownbear_run/9"] = "ridewalkX3";

		spriteToCollider["deact*"] = getLowCollider();
		spriteToCollider["warp_beam"] = null;
		altSoundId = AltSoundIds.X3;
		cActorId = CActorIds.RideArmor;
		if (sendRpc) {
			RPC.createActor.sendRpc(this, owner, owner.character, getSerialExtra());
		}
	}
	public override void update() {
		base.update();

		if (character != null) {
			if (health < maxHealth && !onceFilled) {
				if (musicSource == null) {
					addMusicSource("nothing", getCenterPos(), true);
					invulnTime = 0.5f;
				}
			}
			else if (!onceFilled) {
				destroyMusicSource();
				addMusicSource("fortressBoss_X3", getCenterPos(), true);
				onceFilled = true;
			} else if (onceFilled && musicSource == null) {
				addMusicSource("fortressBoss_X3", getCenterPos(), true);
			}
		} 
		else if (musicSource != null) {
			destroyMusicSource();
		}

        if (player == null) return;

        if (goliathBusterAnim != null && !busterOnce && goliathBusterAnim.frameIndex == 5)  {
            playSound("buster2X3", forcePlay: false, sendRpc: true);
			busterAmmo -= 16;
            busterOnce = true;
			new MechBusterProj2(busterWeapon, goliathBusterAnim.getFirstPOIOrDefault("b", 0), xDir, 0, player, player.getNextActorNetId(), rpc: true);
            new MechBusterProj(busterWeapon, goliathBusterAnim.getFirstPOIOrDefault("b", 0), xDir, player, player.getNextActorNetId(), rpc: true);
           	new MechBusterProj2(busterWeapon, goliathBusterAnim.getFirstPOIOrDefault("b", 0), xDir, 1, player, player.getNextActorNetId(), rpc: true);
        } else if (goliathBusterAnim == null) {
            busterOnce = false;
        }

		if (goliathTrapAnim != null && canTrap) {
			goliathTrapAnim.xDir = xDir;
			if (goliathTrapAnim.frameIndex == 5) {
				shootTrapTime += speedMul;
				if (shootTrapTime > 0 && shootTrapTime <= 40 && shootTrapTime % 8 == 0 && trapAmmo >= 8) {
					xMultiplier = 1.00f + (0.45f * shootIndex);
					shootIndex = (int)(shootTrapTime / 8);
					new GoliathTrapProj(
						xMultiplier, busterWeapon, goliathTrapAnim.getFirstPOIOrDefault("t", 0),
						xDir, player, player.getNextActorNetId(), true
					);
					trapAmmo -= 8;
					playSound("fireNappalmMK2", forcePlay: true, sendRpc: true);
				}
			}
		} else if (goliathTrapAnim == null) {
			shootTrapTime = 0;
			shootIndex = 0;
			canTrap = false;
        }
    }
	public override void preUpdate() {
		base.preUpdate();
		destroyAnims();
		if (character == null) {
			destroyAnimsNOW();
		}
		if (!sprite.name.Contains("attack") && !sprite.name.Contains("taunt")) {
			canBuster = true;
			canTrap = true;
		} else {
			canBuster = false;
			canTrap = false;
		}
		if (goliathBusterAnim != null && !canBuster) {
			destroyAnimsNOW();
		}
		if (goliathTrapAnim != null && !canTrap) {
			destroyAnimsNOW();
		}

		if (busterAmmo >= busterAmmoMax) {
			busterAmmo = busterAmmoMax;
		} else if (busterAmmo <= 0) {
			busterAmmo = 0;
		} else {
			busterAmmo += Global.spf;
		}
		if (trapAmmo >= trapAmmoMax) {
			trapAmmo = trapAmmoMax;
		} else if (trapAmmo <= 0) {
			trapAmmo = 0;
		} else {
			trapAmmo += Global.speedMul / 20;
		}
	}
	public override void postUpdate() {
		base.postUpdate();
		if (hoverExhaust != null) {
            hoverExhaust.setzIndex(ZIndex.Character - 1000);
        }
        if (goliathBusterAnim != null && shootPosAnim != null) {
			goliathBusterAnim.xDir = xDir;
            goliathBusterAnim.changePos(shootPosAnim.Value);
        }
		if (goliathTrapAnim != null && shootPosTrap != null) {
			goliathTrapAnim.xDir = xDir;
            goliathTrapAnim.changePos(shootPosTrap.Value);
        }
	}
	public override bool attackCtrl() {
	 	if (player == null) return false;

		if (shootPressed) {
			if (upHeld && shootPosTrap != null && goliathTrapAnim == null && canTrap && trapAmmo >= 8) {
				goliathTrapAnim = new Anim(shootPosTrap.Value, "brownbear_trap_anim", xDir, player.getNextActorNetId(), true, true);
				return true;
			}
			if (rideArmorState is not GoliathDash) {
				changeState(new RideAttack(), true);
				return true;
			}
		}

		if (specialPressed) {
			if (shootPosAnim != null && goliathBusterAnim == null  && canBuster && busterAmmo >= 16) {
				goliathBusterAnim = new Anim(shootPosAnim.Value, "brownbear_buster_anim", xDir, player.getNextActorNetId(), true, true);
				return true;
			}
		}

		return false;
	}
	public override void renderLifebar(Point offset, HUDHealthPosition position) {
		(string healthBaseSprite, int baseSpriteIndex) = ("hud_health_base_mech", 4);
		(string healthTopSprite, int baseTopIndex) = ("hud_health_top", 0);

		HudDraw.renderLifebar(
			offset, position, health > 0,
			(decimal)health, (decimal)maxHealth,
			(decimal)goliathHealth, 0,
			healthBaseSprite, baseSpriteIndex,
			healthTopSprite, baseTopIndex
		);
	}
	public override bool renderAmmo(Point offset, HUDHealthPosition position) {
		Point ammoPosition = GameMode.getHUDHealthPosition(position, false) + offset;
		GameMode.renderAmmo(
			ammoPosition.x + 7, ammoPosition.y,
			58, 60, trapAmmo, 7, trapAmmoMax, false,
			"hud_weapon_full", "hud_weapon_base",
			ammoDisplayScale: 1.85f
		);
		GameMode.renderAmmo(
			ammoPosition.x, ammoPosition.y,
			59, 35, busterAmmo, 15, busterAmmoMax, false,
			"hud_weapon_full", "hud_weapon_base",
			ammoDisplayScale: 1.5f
		);
		return true;
	}
	public override void fillHealthToMax() {
		base.fillHealthToMax();
		goliathHealAmount += (float)Math.Ceiling(goliathMaxHealth);
	}
	public override void putCharInRideArmor(Character chr) {
		base.putCharInRideArmor(chr);
		if (character != null && !healedOnEnter &&
		 	character?.ownedByLocalPlayer == true && 
			character?.linkedRideArmor2 == this
		) {
			healedOnEnter = true;
			character?.fillHealthToMax();
		}
	}
	public void destroyAnims() {
		if (goliathBusterAnim?.isAnimOver() == true) {
            goliathBusterAnim.destroySelf();
            goliathBusterAnim = null;
        }
		if (goliathTrapAnim?.isAnimOver() == true) {
            goliathTrapAnim.destroySelf();
            goliathTrapAnim = null;
        }
	}
	public void destroyAnimsNOW() {
		goliathBusterAnim?.destroySelf();
		goliathBusterAnim = null;
		goliathTrapAnim?.destroySelf();
		goliathTrapAnim = null;
		shootTrapTime = 0;
	}
	public override RideArmorState2 getDashState(string dashControl) => new GoliathDash(dashControl);
	public override string getSprite(string spriteName) {
		return "brownbear_" + spriteName;
	}
	public override string explosionPieceName(string spriteName) {
		return "brownbear_" + "pieces";
	}
	public override bool canAirDash() {
		return false;
	}
	public override Point hoverExhaustPos() {
		return new Point(pos.x - 18 * xDir, pos.y - 40);
	}
	public override int getHitboxMeleeId(Collider hitbox) {
		bool canDamage = vel.y > 150;
		if (sprite.name is "brownbear_fall" && canDamage) {
			return (int)MeleeIds.Stomp;
		}
		if (hitbox.name.Contains("stomp") && canDamage) {
			return (int)MeleeIds.Stomp;
		}
		return (int)(sprite.name switch {
			"brownbear_attack" => MeleeIds.Punch,
			"brownbear_attack_air" => MeleeIds.Punch,
			"brownbear_attack_dash2" => MeleeIds.Punch,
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
				4, Global.defFlinch, 30, addToLevel: addToLevel
			),
			(int)MeleeIds.Stomp => new GenericMeleeProj(
				stompWeapon, projPos, ProjIds.MechStomp, player,
				4, Global.defFlinch, 30, addToLevel: addToLevel
			),
			_ => null
		};
	}
	public enum MeleeIds {
		None = -1,
		Punch,
		Stomp
	}
    public override List<ShaderWrapper> getShaders() {
		List<ShaderWrapper> baseShaders = base.getShaders();
		List<ShaderWrapper> shaders = new();
		ShaderWrapper? palette = null;
		if (goliathBusterAnim != null) {
			if (Global.isOnFrameCycle(4)) {
                palette = player?.busterGoliath;
				goliathTrapAnim?.genericShader = player?.busterGoliath;
            } else {
				goliathTrapAnim?.genericShader = null;
			}
		} else {
			goliathTrapAnim?.genericShader = null;
		}
		if (palette != null) {
			shaders.Add(palette);
		}
		if (shaders.Count == 0) {
			return baseShaders;
		}
		shaders.AddRange(baseShaders);
		return shaders;
	}
}
public class GoliathState : RideArmorState2 {
	public Goliath brownBear = null!;
	public GoliathState(
		string sprite, string shootSprite = "", string attackSprite = "",
		string transitionSprite = "", string transShootSprite = ""
	) : base(
		sprite, shootSprite, attackSprite, transitionSprite, transShootSprite
	) {
	}
	public override void onEnter(RideArmorState2 oldState) {
		base.onEnter(oldState);
		brownBear = rideArmor as Goliath ?? throw new NullReferenceException();
	}
}
public class GoliathDash: GoliathState {
	public float dashTime;
	public float dustTime;
	public string initialDashButton;
	public int dashDir;
	public bool stop;
	public int initialDashDir;
	public GoliathDash(string initialDashButton) : base("dash") {
		attackCtrl = true;
		normalCtrl = true;
		this.initialDashButton = initialDashButton;
		enterSound = "ridedash";
	}

	public override void onEnter(RideArmorState2 oldState) {
		base.onEnter(oldState);
		rideArmor.isDashing = true;
		dashDir = rideArmor.xDir;
		rideArmor.vel.x = 0;
	}

	public override void update() {
		base.update();
		if (player == null) return;

		dashTime += rideArmor.speedMul;
		dustTime += rideArmor.speedMul;

		int inputXDir = player.input.getXDir(player);
		bool dashHeld = player.input.isHeld(initialDashButton, player);

		if (!dashHeld) {
			stop = true;
		}

		if (dashTime > 90 && !stop && !rideArmor.sprite.name.Contains("attack_dash")) {
			rideArmor.isDashing = false;
			dashTime = 0;
			stop = true;
		} else if (dashTime > 270 && !stop && rideArmor.sprite.name.Contains("attack_dash")) {
			rideArmor.isDashing = false;
			dashTime = 0;
			stop = true;
		} 


		if (dashTime < 4 || stop) {
			if (inputXDir != 0 && inputXDir != dashDir && rideArmor.canTurn()) {
				rideArmor.xDir = inputXDir;
				dashDir = rideArmor.xDir;
			}
		}

		if (!stop || dashHeld) {
			rideArmor.moveXY(rideArmor.getDashSpeed() * dashDir, 0);
		} else if (stop && inputXDir != 0) {
			rideArmor.vel.x = 0;
			rideArmor.changeState(rideArmor.getRunState("dash_stop"), true);
			return;
		}
		if (!stop && inputXDir != 0 && inputXDir != dashDir) {
			stop = true;
		}

		if ((stop && rideArmor.isAnimOver())) {
			rideArmor.changeToIdleOrFall(transitionSprite: "dash_stop");
			rideArmor.vel.x = 0;
			return;
		}
		
		if (rideArmor.shootPressed && !rideArmor.sprite.name.Contains("attack_dash2")) {
			rideArmor.changeSpriteFromName("attack_dash2", true);
		}

		if (!rideArmor.grounded) {
			rideArmor.dashedInAir++;
			rideArmor.changeToIdleOrFall();
			return;
		}
		// Dust effect.
		if (dustTime >= 6 && !rideArmor.isUnderwater()) {
			dustTime = 0;
			new Anim(
				rideArmor.getDashDustEffectPos(dashDir),
				"dust", dashDir, player.getNextActorNetId(), true,
				sendRpc: true
			);
		}
	}
}

public class GoliathTrapProj : Projectile {
	public float xMultiplier;
	public GoliathTrapProj(float xMultiplier, Weapon weapon, Point pos, int xDir, Player player, ushort netProjId, bool rpc = false) :
		base(weapon, pos, xDir, 200, 2, player, "brownbear_trap_proj", Global.defFlinch, 0, netProjId, player.ownedByLocalPlayer) {
		this.xMultiplier = xMultiplier;
		projId = (int)ProjIds.GoliathTrap1;
		vel = new Point(200 * xDir * xMultiplier, -400);
		destroyOnHitWall = true;
		useGravity = true;
		if (rpc) {
			rpcCreate(pos, player, netProjId, xDir);
		}
	}
	public void whenDestroy() {
		if (!ownedByLocalPlayer) return;
		new GoliathTrapProj2(weapon, pos, xDir, owner, owner.getNextActorNetId(), true);
		base.onDestroy();
	}
	public override void update() {
		base.update();	
		if (time >= 50f/60f) {
			whenDestroy();
			destroySelf();
		}
	}
	public override void onCollision(CollideData other) {
		base.onCollision(other);
		if (!ownedByLocalPlayer) return;
		if (other.gameObject is Wall) {
			new Anim(pos, "explosion", 1, owner.getNextActorNetId(), true, true);
			playSound("explosionX3", true, true);
			destroySelf();
		}
	}
}
public class GoliathTrapProj2 : Projectile, IDamagable {
	public Wall wall;
	public float health = 4;
	public float collideSum;
	public GoliathTrapProj2(Weapon weapon, Point pos, int xDir, Player player, ushort netProjId, bool rpc = false) :
		base(weapon, pos, xDir, 200, 0, player, "brownbear_trap_proj2", 0, 3, netProjId, player.ownedByLocalPlayer) {
		projId = (int)ProjIds.GoliathTrap2;
		maxTime = 5f;
		vel = new Point(0, 0);
		useGravity = false;
		fadeOnAutoDestroy = true;
		isSolidWall = true;
		fadeSprite = "explosion";
		fadeSound = "explosionX3";
		collider?.isClimbable = true;
        collider?.wallOnly = false;
        isStatic = true;
		var rect = collider?.shape.getRect().getPoints();
        wall = new Wall("Collision Shape", new List<Point>()
        	{
                rect[0].add(new Point(0, 0)),
                rect[1].add(new Point(0, 0)),
                rect[2].add(new Point(0, 30)),
                rect[3].add(new Point(0, 30)),
        	}
		);
        Global.level.addGameObject(wall);
		if (rpc) {
			rpcCreate(pos, player, netProjId, xDir);
		}
	}
	public override void preUpdate() {
		base.preUpdate();
		updateProjectileCooldown();
		updateHitboxes();
		move();
	}
	public void move() {
		if (collideSum >= 20) {
			return;
		}
		collideSum += Global.speedMul - 1;
		Global.level.removeFromGrid(wall);
		if (collider != null) {
			List<Point> rect = collider.shape.getRect().getPoints();
			wall.collider._shape.points = [
 				rect[0].add(new Point(0, 0)),
                rect[1].add(new Point(0, 0)),
                rect[2].add(new Point(0, collideSum)),
                rect[3].add(new Point(0, collideSum)),
			];
		}
		Global.level.addToGrid(wall);
	}
	public void applyDamage(float damage, Player? owner, Actor? actor, int? weaponIndex, int? projId) {
		health -= damage;
		if (health <= 0) {
			destroySelf();
		}
	}
	public bool canBeDamaged(int damagerAlliance, int? damagerPlayerId, int? projId) {
		return true;
	}
	public override void onDestroy() {
        base.onDestroy();
        if (wall != null) Global.level.removeGameObject(wall);
    }
	public override void onCollision(CollideData other) {
		base.onCollision(other);
		if (other.gameObject is GoliathTrapProj) {
			destroySelf();
		}
	}

}