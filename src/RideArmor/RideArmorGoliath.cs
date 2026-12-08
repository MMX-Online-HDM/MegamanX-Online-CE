using System;
using System.Collections.Generic;
using System.Formats.Asn1;
using System.Linq;
using SFML.Graphics;


namespace MMXOnline;
public class RArmorGoliath : RideArmor {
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
	public RArmorGoliath(
		Point pos, Player owner, bool isPlatform, ushort? netId,
		byte? neutralId = null, bool sendRpc = true, bool addToLevel = true
	) : base(
		pos, owner, isPlatform, netId, neutralId, sendRpc, addToLevel
	) {
		cActorId = CActorIds.RideArmorGoliath;
        spriteFrameToSounds["ra_goliath_run/3"] = "ridewalk2X3";
		spriteFrameToSounds["ra_goliath_run/9"] = "ridewalkX3";
		onceFilled = false;
        vanillaLikeHover = true;
		busterAmmo = busterAmmoMax;
		trapAmmo = trapAmmoMax;
        health = 1;
		shieldHealth = 1;
		fillHealthToMax();
		zIndex = ZIndex.Character - 100;
		if (sendRpc) {
			RPC.createActor.sendRpc(this, this.owner, null, getSerialExtra());
		}
	}
	public override string getSprite(string spriteName) => $"ra_goliath_{spriteName}";
	public override string explosionPieceName(string spriteName) {
		return "ra_goliath_" + "pieces";
	}

	[RpcCreateActor(CActorIds.RideArmorGoliath)]
	public static Actor rpcInvoke(ActorRpcParameters arg) {
		return new RArmorGoliath(
			arg.pos, arg.player, arg.extraData[1] == 1,
			arg.netId, arg.extraData[0]
		);
	}

	[CreateLocalActor("ride_armor_g")]
	public static Actor localInvoke(ActorLocalParameters arg, bool sendRpc) {
		return new RArmorGoliath(
			arg.pos, arg.player, arg.extraData[0] == 1,
			arg.netId, arg.neutralId, sendRpc
		);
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
						xMultiplier, goliathTrapAnim.getFirstPOIOrDefault("t", 0),
						xDir, this, player, player.getNextActorNetId(), true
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
		if (input.isPressed(Control.Shoot, player)) {
			if (input.isHeld(Control.Up, player) && shootPosTrap != null && goliathTrapAnim == null && canTrap && trapAmmo >= 8) {
				goliathTrapAnim = new Anim(shootPosTrap.Value, "ra_goliath_trap_anim", xDir, player.getNextActorNetId(), true, true);
				return true;
			}
			if (state is not GoliathDash) {
				changeState(new RAAttack(), true);
				return true;
			}
		}

		if (input.isPressed(Control.Special1, player)) {
			if (shootPosAnim != null && goliathBusterAnim == null  && canBuster && busterAmmo >= 16) {
				goliathBusterAnim = new Anim(shootPosAnim.Value, "ra_goliath_buster_anim", xDir, player.getNextActorNetId(), true, true);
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
			(decimal)shieldHealth, 0,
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
		shieldHealAmount += (float)Math.Ceiling(shieldMaxHealth);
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
	public override RideArmorState getDashState(string dashControl) => new GoliathDash(dashControl);
	public override Point hoverExhaustPos() {
		return new Point(pos.x - 18 * xDir, pos.y - 40);
	}
	public override int getHitboxMeleeId(Collider hitbox) {
		bool canDamage = vel.y > 150;
		if (sprite.name is "ra_goliath_fall" && canDamage) {
			return (int)MeleeIds.Stomp;
		}
		if (hitbox.name.Contains("stomp") && canDamage) {
			return (int)MeleeIds.Stomp;
		}
		return (int)(sprite.name switch {
			"ra_goliath_attack" => MeleeIds.Punch,
			"ra_goliath_attack_air" => MeleeIds.Punch,
			"ra_goliath_attack_dash2" => MeleeIds.Punch,
			_ => MeleeIds.None
		});
	}
	public override Projectile? getMeleeProjById(int id, Point projPos, bool addToLevel = true) {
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
public class GoliathState : RideArmorState {
	public RArmorGoliath brownBear = null!;
	public GoliathState(
		string sprite, string transitionSprite = ""
	) : base(sprite, transitionSprite) {
    
    }
	public override void onEnter(RideArmorState oldState) {
		base.onEnter(oldState);
		brownBear = ride as RArmorGoliath ?? throw new NullReferenceException();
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
		useDashJumpSpeed = true;
		this.initialDashButton = initialDashButton;
		enterSound = "ridedash";
	}

	public override void onEnter(RideArmorState oldState) {
		base.onEnter(oldState);
		brownBear.isDashing = true;
		dashDir = brownBear.xDir;
		brownBear.vel.x = 0;
	}

	public override void update() {
		base.update();
		dashTime += brownBear.speedMul;
		dustTime += brownBear.speedMul;

		int inputXDir = player.input.getXDir(player);
		bool dashHeld = player.input.isHeld(initialDashButton, player);

		if (!dashHeld) {
			stop = true;
		}

		if (dashTime > 48 && !stop && !brownBear.sprite.name.Contains("attack_dash")) {
			brownBear.isDashing = false;
			dashTime = 0;
			stop = true;
		} else if (dashTime > 144 && !stop && brownBear.sprite.name.Contains("attack_dash")) {
			brownBear.isDashing = false;
			dashTime = 0;
			stop = true;
		} 


		if (dashTime < 4 || stop) {
			if (inputXDir != 0 && inputXDir != dashDir && brownBear.canTurn()) {
				brownBear.xDir = inputXDir;
				dashDir = brownBear.xDir;
			}
		}

		if (!stop || dashHeld) {
			brownBear.moveXY(brownBear.getDashSpeed() * dashDir, 0);
		} else if (stop && inputXDir != 0) {
			brownBear.vel.x = 0;
			brownBear.changeState(brownBear.getRunState("dash_stop"), true);
			return;
		}
		if (!stop && inputXDir != 0 && inputXDir != dashDir) {
			stop = true;
		}

		if ((stop && brownBear.isAnimOver())) {
			brownBear.changeToIdleOrFall(transitionSprite: "dash_stop");
			brownBear.vel.x = 0;
			return;
		}
		
		if (brownBear.input.isPressed(Control.Shoot, player) && !brownBear.sprite.name.Contains("attack_dash2")) {
			brownBear.changeSpriteFromName("attack_dash2", true);
		}

		if (!brownBear.grounded) {
			brownBear.changeToIdleOrFall();
			return;
		}
		// Dust effect.
		if (dustTime >= 6 && !brownBear.isUnderwater()) {
			dustTime = 0;
			new Anim(
				brownBear.getDashDustEffectPos(dashDir),
				"dust", dashDir, player.getNextActorNetId(), true,
				sendRpc: true
			);
		}
	}
}

public class GoliathTrapProj : Projectile {
	public float xMultiplier;
	public GoliathTrapProj(
		float xMultiplier, Point pos, int xDir, Actor owner, Player player, ushort? netId, bool rpc = false
		) :
		base(pos, xDir, owner, "ra_goliath_trap_proj", netId, player
		) {
		weapon = MechBusterWeapon.netWeapon;
		damager.damage = 2;
		damager.hitCooldown = 0;
		damager.flinch = Global.defFlinch;
		this.xMultiplier = xMultiplier;
		projId = (int)ProjIds.GoliathTrap1;
		vel = new Point(200 * xDir * xMultiplier, -400);
		destroyOnHitWall = true;
		useGravity = true;
		if (rpc) {
			byte[] extraArgs = [(byte)xMultiplier];
			rpcCreate(pos, owner, ownerPlayer, netId, xDir, extraArgs);
		}
	}
	public static Projectile rpcInvoke(ProjParameters args) {
		return new GoliathTrapProj(
			args.extraData[0], args.pos, args.xDir, args.owner, args.player, args.netId
		);
	}
	public void whenDestroy() {
		if (!ownedByLocalPlayer) return;
		new GoliathTrapProj2(pos, xDir, this, ownerPlayer, ownerPlayer.getNextActorNetId(), true);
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
	public GoliathTrapProj2(
		Point pos, int xDir, Actor owner, Player player, ushort? netId, bool rpc = false) :
		base(pos, xDir, owner, "ra_goliath_trap_proj2", netId, player
		) {
		projId = (int)ProjIds.GoliathTrap2;
		maxTime = 5f;
		damager.damage = 0;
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
			rpcCreate(pos, owner, ownerPlayer, netId, xDir);
		}
	}
	public static Projectile rpcInvoke(ProjParameters args) {
		return new GoliathTrapProj2(
			args.pos, args.xDir, args.owner, args.player, args.netId
		);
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