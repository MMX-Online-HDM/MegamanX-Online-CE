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
    public Point? shootPosb => getFirstPOI("b");
    public Point? shootPosAnim => getFirstPOI("c");
	public Point? shootPosTrap => getFirstPOI("trap");
	public Point? shootPosAnimTrap => getFirstPOI("t");
    public Anim? goliathBusterAnim;
	public Anim? goliathTrapAnim;
    public bool busterOnce;
	public bool trapOnce;
	public bool canBuster;
	public bool canTrap;
	public float shootTrapTime;
	public Weapon trapWp;
	public Weapon busterWp;
	public bool healedOnEnter;
	public int shootIndex;
	public float xMultiplier;
	private bool onceFilled;

	public RArmorGoliath(
		Point pos, Player owner, bool isPlatform, ushort? netId,
		byte? neutralId = null, bool sendRpc = true, bool addToLevel = true
	) : base(
		pos, owner, isPlatform, netId, neutralId, sendRpc, addToLevel
	) {
		raNum = RaNumIds.Goliath;
		cActorId = CActorIds.RideArmorGoliath;
		busterWp = new Weapon() {
			maxAmmo = 28,
			ammo = 28,
			drawGrayOnLowAmmo = true,
			customGrayAmmo = 14,
			weaponBarIndex = 3,
			weaponBarBaseIndex = 56
		};
		trapWp =  new Weapon() {
			maxAmmo = 28,
			ammo = 28,
			drawGrayOnLowAmmo = true,
			customGrayAmmo = 8,
			weaponBarIndex = 18,
			weaponBarBaseIndex = 14
		};
		useDefaultHover = true;
		if (neutralId != null) {
			shieldMaxHealth = 32;
		}
        health = 1;
		shieldHealth = 1;
		fillHealthToMax();
		zIndex = ZIndex.Character - 100;
		if (sendRpc) {
			RPC.createActor.sendRpc(this, this.owner, null, getSerialExtra());
		}
		// Disable HP refill for neutral rides.
		if (neutralId != null) {
			onceFilled = true;
		}
        spriteFrameToSounds["ra_goliath_run/3"] = "ridewalk2X3";
		spriteFrameToSounds["ra_goliath_run/9"] = "ridewalkX3";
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

	public override string getSprite(string spriteName) => $"ra_goliath_{spriteName}";

	

	public override void preUpdate() {
		base.preUpdate();
		if (!ownedByLocalPlayer) {
			return;
		}
		destroyAnims();
		if (pilot == null) {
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

		if (busterWp.ammo < busterWp.maxAmmo) {
			busterWp.addAmmo(speedMul / 15);
		}
		if (trapWp.ammo < trapWp.maxAmmo) {
			trapWp.addAmmo(speedMul / 20);
		}
	}

	public override void update() {
		base.update();
		if (!ownedByLocalPlayer) {
			return;
		}

		if (pilot != null && neutralId == null) {
			if (health < maxHealth && !onceFilled) {
				invulnTime = 0.5f;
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
			busterWp.addAmmo(-14);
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
				if (shootTrapTime > 0 && shootTrapTime <= 40 &&
					shootTrapTime % 8 == 0 && trapWp.ammo >= 7
				) {
					xMultiplier = 1.00f + (0.45f * shootIndex);
					shootIndex = (int)(shootTrapTime / 8);
					new GoliathTrapProj(
						xMultiplier, goliathTrapAnim.getFirstPOIOrDefault("t", 0),
						xDir, this, player, player.getNextActorNetId(), true
					);
					trapWp.addAmmo(-7);
					playSound("fireNappalmMK2", forcePlay: true, sendRpc: true);
				}
			}
		} else if (goliathTrapAnim == null) {
			shootTrapTime = 0;
			shootIndex = 0;
			canTrap = false;
        }
    }

	public override void postUpdate() {
		base.postUpdate();
		if (!ownedByLocalPlayer) {
			return;
		}
		if (hoverExhaust != null) {
            hoverExhaust.setzIndex(ZIndex.Character - 1000);
        }
        if (goliathBusterAnim != null) {
			if (shootPosAnim != null) {
				goliathBusterAnim.visible = true;
				goliathBusterAnim.xDir = xDir;
				goliathBusterAnim.changePos(shootPosAnim.Value);
			} else {
				goliathBusterAnim.visible = false;
			}
		}
		if (goliathTrapAnim != null) {
			if (shootPosTrap != null) {
				goliathTrapAnim.visible = true;
				goliathTrapAnim.xDir = xDir;
				goliathTrapAnim.changePos(shootPosTrap.Value);
			} else {
				goliathTrapAnim.visible = false;
			}
		}
	}

	public override bool attackCtrl() {
		if (input.isPressed(Control.Shoot, player)) {
			if (input.isHeld(Control.Up, player) && shootPosTrap != null &&
				goliathTrapAnim == null && canTrap && trapWp.ammo >= 7
			) {
				goliathTrapAnim = new Anim(
					shootPosTrap.Value, "ra_goliath_trap_anim",
					xDir, player.getNextActorNetId(), true, true,
					host: this
				);
				return true;
			}
			if (state is not GoliathDash) {
				changeState(new RAAttack());
				return true;
			}
		}

		if (input.isPressed(Control.Special1, player)) {
			if (shootPosAnim != null && goliathBusterAnim == null &&
				canBuster && busterWp.ammo >= 14
			) {
				goliathBusterAnim = new Anim(
					shootPosAnim.Value, "ra_goliath_buster_anim",
					xDir, player.getNextActorNetId(), true, true,
					host: this
				);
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
	public override int renderAmmo(Point offset, HUDHealthPosition position) {
		HudDraw.renderAmmo(offset, position, trapWp);
		HudDraw.renderAmmo(offset.addxy(6, 0), position, busterWp);
		return 2;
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
			"ra_goliath_punch" => MeleeIds.Punch,
			"ra_goliath_punch_air" => MeleeIds.Punch,
			"ra_goliath_punch_dash2" => MeleeIds.Punch,
			"ra_goliath_punch_dash" => MeleeIds.Punch,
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

	public override Dictionary<int, Func<Projectile>> getGlobalProjs() {
		if (globalCollider != null && !shutdown && stompActive) {
			return new() {
				[(int)ProjIds.MechStomp] = RaStompModule.getStompProj(this, (int)MeleeIds.Stomp)
			};
		}
		return base.getGlobalProjs();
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
		useDashSpeed = true;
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
		bool isPunchDashSprite = brownBear.sprite.name.Contains("punch_dash");

		if ((stateFrames > 48 || !input.isHeld(Control.Dash, player)) && !isPunchDashSprite) {
			ride.changeToIdleOrFall(transitionSprite: "dash_stop");
			return;
		} 
		if ((stateFrames > 144 || !input.isHeld(Control.Dash, player)) && isPunchDashSprite) {
			ride.changeToIdleOrFall(transitionSprite: "punch_dash");
			return;
		}
		if (ride.canMove()) {
			ride.moveXY(ride.getDashSpeed() * ride.xDir, 0);
		}
		dustTime += ride.speedMul;
		if (dustTime > 6) {
			new Anim(
				ride.pos.addxy(ride.xDir * -15, 0), "dust", ride.xDir,
				player.getNextActorNetId(), true, sendRpc: true
			);
			dustTime = 0;
		}
		if (input.isPressed(Control.Shoot, player) && !isPunchDashSprite) {
			ride.changeSpriteFromName("punch_dash2", true);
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
		List<Point>? rect = collider?.shape.getRect().getPoints();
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
		collideSum += Global.gameSpeed;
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