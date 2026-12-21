using System;
using System.Collections.Generic;
using System.Xml.Serialization;

namespace MMXOnline;

public class ArmoredArmadillo : Maverick {
	public ArmoredAProjWeapon projWeapon = new();
	public ArmoredAChargeReleaseWeapon chargeReleaseWeapon = new();
	public ArmoredARollWeapon rollWeapon = new();
	public const float rollTransJumpPower = 250;
	public bool armorless;
	public float absorbedDamage;
	public float[] shootCooldowns = [0, 0];
	public float shootMaxCooldown = 50;

	public ArmoredArmadillo(
		Actor owner, Point pos, int xDir,
		ushort? netId, Player? altPlayer = null, bool sendRpc = false,
		MaverickState? overrideState = null, bool addToLevel = true
	) : base(
		owner, pos, xDir, netId, altPlayer, overrideState, addToLevel
	) {
		/*stateCooldowns = new() {
			typeof(MShoot), new(36, true),
			//{ typeof(ArmoredARollEnterState), new(4 * 60)) }
		};*/

		spriteToCollider["armoreda_roll"] = getRollCollider();
		onArmorChange();

		weapon = new Weapon(WeaponIds.ArmoredAGeneric, 95);

		awardWeaponId = WeaponIds.RollingShield;
		weakWeaponId = WeaponIds.ElectricSpark;
		weakMaverickWeaponId = WeaponIds.SparkMandrill;

		cActorId = CActorIds.SigmaArmoredArmadillo;
		if (sendRpc) {
			RPC.createActor.sendRpc(this, player, player.character, getSerialExtra());
		}

		// Ammo.
		usesAmmo = true;
		canHealAmmo = true;
		ammo = 16;
		maxAmmo = 16;
		barIndexes = (56, 45);
		height = 34;
		subtractTargetDistance = 50;
	}

	[RpcCreateActor(CActorIds.SigmaArmoredArmadillo)]
	public static Actor rpcInvoke(ActorRpcParameters arg) {
		return new ArmoredArmadillo(
			arg.owner, arg.pos, arg.xDir, arg.netId
		);
	}

	public override void update() {
		base.update();
		// Change armor class if unarmored.
		armorClass = armorless ? ArmorClass.Light : ArmorClass.Medium;
		// Exit for nonlocal.
		if (!ownedByLocalPlayer) {
			return;
		}
		// Shoot cooldown.
		for (int i = 0; i < shootCooldowns.Length; i++) {
			Helpers.decrementFrames(ref shootCooldowns[i]);
		}
		// Ammo.
		if (state is ArmoredARollState) {
			drainAmmo(2);
		}  else if (state is ArmoredAGuardState) {
			rechargeAmmo(0.25f);
		} else if (state is not ArmoredAGuardChargeState) {
			rechargeAmmo(1);
		}
		// Armor stuff.
		if (ammo <= 0 && !armorless) {
			removeArmor(true);
		}
		grayAmmoLevel = armorless ? 8 : 0;
		aiGuard();
	}

	public override bool attackCtrl() {
		if (shootPressed() && canShoot()) {
			changeState(new ArmoredAShootState());
			return true;
		}
		if (armorless && ammo >= 8 && specialPressed() && input.isHeld(Control.Down, player)) {
			changeState(new ArmoredAArmorRestoreState());
			return true;
		}
		if (input.isHeld(Control.Special1, player) && state is not ArmoredAGuardState) {
			changeState(new ArmoredAGuardState());
			return true;
		}
		if (input.isPressed(Control.Dash, player)) {
			if (ammo >= 2) {
				deductAmmo(1);
				changeState(new ArmoredARollEnterState());
				return true;
			}
		}
		return base.attackCtrl();
	}

	
	public bool canShoot() {
		for (int i = 0; i < shootCooldowns.Length; i++) {
			if (shootCooldowns[i] <= 0) {
				return true;
			}
		}
		return false;
	}

	public void triggerShootCooldown() {
		for (int i = 0; i < shootCooldowns.Length; i++) {
			if (shootCooldowns[i] <= 0) {
				shootCooldowns[i] = shootMaxCooldown;
				return;
			}
		}
	}

	public void removeArmor(bool playAnim) {
		if (armorless) {
			return;
		}
		armorless = true;
		onArmorChange();
		if (playAnim) {
			Anim.createGibEffect("armoreda_armorpiece", getCenterPos(), player, sendRpc: true);
			playSound("explosion", sendRpc: true);
			changeState(new MHurt(-xDir, Global.defFlinch));
		}
	}

	public void restoreArmor() {
		if (!armorless) { return; }
		armorless = false;
		onArmorChange();
	}

	public void onArmorChange() {
		changeSpriteFromName(state.sprite, false);
		if (armorless) {
			//canStomp = false; 
			armorClass = ArmorClass.Light;
			spriteFrameToSounds["armoreda_run/5"] = "";
			spriteFrameToSounds["armoreda_run/9"] = "";
			if (sprite.animData.textureName == "armored_armadillo") {
				sprite.overrideTexture = Global.textures["armorless_armadillo"];
			}
		} else {
			//canStomp = true; // Has no hitbox, but the shake is source accuarate.
			armorClass = ArmorClass.Medium;
			spriteFrameToSounds["armoreda_run/5"] = "ridewalk";
			spriteFrameToSounds["armoreda_run/9"] = "ridewalk";
			if (sprite.overrideTexture == Global.textures["armorless_armadillo"]) {
				sprite.overrideTexture = null;
			}
		}
	}

	public override float getRunSpeed() {
		if (!armorless) {
			return base.getRunSpeed();
		}
		return 2 * 60 * getRunDebuffs() * getRunBuffs();
	}
	
	public override string getMaverickPrefix() => "armoreda";
	public override void changeSprite(string spriteName, bool resetFrame) {
		base.changeSprite(spriteName, resetFrame);
		if (armorless && sprite.animData.textureName == "armored_armadillo") {
			sprite.overrideTexture = Global.textures["armorless_armadillo"];;
		}
	}

	public Collider getRollCollider() {
		var rect = new Rect(0, 0, 32, 26);
		return new Collider(
			rect.getPoints(), false, this, false, false,
			HitboxFlag.Hurtbox, new Point(0, 0)
		);
	}

	public override MaverickState[] strikerStates() {
		return [
			getShootState(true),
			new ArmoredARollEnterState(),
			new ArmoredAGuardState()
		];
	}

	public override MaverickState[] aiAttackStates() {
		List<MaverickState> aiStates = [
			new ArmoredAShootState(),
			new ArmoredARollEnterState()
		];
		return aiStates.ToArray();
	}

	public override void aiUpdate() {
		base.aiUpdate();
		if (controlMode == MaverickModeId.Summoner && Helpers.randomRange(0, 10) == 1 &&
		 	!state.aiAttackCtrl && state.normalCtrl
		) {
			foreach (GameObject gameObject in getCloseActors(32, true, false, false)) {
				if (gameObject is Projectile proj &&
					proj.damager.owner.alliance != player.alliance &&
					!proj.isMelee
				) {
					changeState(new ArmoredAGuardState());
				}
			}
		}
	}

	private MaverickState getShootState(bool isAI) {
		if (!isAI) {
			return new ArmoredAShootState();
		}
		var shootState = new MShoot((Point pos, int xDir) => {
			new ArmoredAProj(pos, xDir, this, player.getNextActorNetId(), sendRpc: true);
		}, "energyBall");
		shootState.consecutiveData = new MaverickStateConsecutiveData(0, 2, 0.1f);//; 0.33f);
		return shootState;
	}

	public void aiGuard() {
		if (aiBehavior != MaverickAIBehavior.Control &&
			state.attackCtrl && collider != null
		) {
			bool shouldGuard = false;
			Rect rect = collider.shape.getRect();
			if (xDir == -1) {
				rect.x1 -= rect.w() * 3;
			} else {
				rect.x2 += rect.w() * 3;
			}
			var hits = Global.level.checkCollisionsShape(rect.getShape(), null);
			foreach (var hit in hits) {
				if (hit.gameObject is Projectile proj && proj.owner.alliance != player.alliance &&
					MathF.Sign(proj.deltaPos.x) != xDir
				) {
					shouldGuard = true;
					break;
				}
			}
			if (shouldGuard) {
				changeState(new ArmoredAGuardState());
			}
		}
	}

	// Melee IDs for attacks.
	public enum MeleeIds {
		None = -1,
		Block,
		Roll,
	}

	// This can run on both owners and non-owners. So data used must be in sync.
	public override int getHitboxMeleeId(Collider hitbox) {
		return (int)(sprite.name switch {
			//"armoreda_block" => MeleeIds.Block,
			"armoreda_roll" => MeleeIds.Roll,
			_ => MeleeIds.None
		});
	}

	// This can be called from a RPC, so make sure there is no character conditionals here.
	public override Projectile? getMeleeProjById(int id, Point pos, bool addToLevel = true) {
		return (MeleeIds)id switch {
			MeleeIds.Roll => new GenericMeleeProj(
				rollWeapon, pos, ProjIds.ArmoredARoll, player,
				3, Global.defFlinch, 45, addToLevel: addToLevel
			),
			_ => null
		};
	}
}

#region weapons
public class ArmoredAProjWeapon : Weapon {
	public static ArmoredAProjWeapon netWeapon = new();
	public ArmoredAProjWeapon() {
		index = (int)WeaponIds.ArmoredAProj;
		killFeedIndex = 95;
	}
}

public class ArmoredAChargeReleaseWeapon : Weapon {
	public static ArmoredAChargeReleaseWeapon netWeapon = new();
	public ArmoredAChargeReleaseWeapon() {
		index = (int)WeaponIds.ArmoredAChargeRelease;
		killFeedIndex = 95;
	}
}

public class ArmoredARollWeapon : Weapon {
	public static ArmoredARollWeapon netWeapon = new();
	public ArmoredARollWeapon() {
		index = (int)WeaponIds.ArmoredARoll;
		killFeedIndex = 95;
	}
}

#endregion

#region projectiles
public class ArmoredAProj : Projectile {
	public ArmoredAProj(
		Point pos, int xDir, Actor owner, ushort? netId,
		bool sendRpc = false, Player? altPlayer = null
	) :	base(
		pos, xDir, owner, "armoreda_proj", netId, altPlayer
	) {
		weapon = ArmoredAProjWeapon.netWeapon;
		damager.damage = 2;
		vel = new Point(200 * xDir, 0);
		projId = (int)ProjIds.ArmoredAProj;
		maxTime = 0.7f;
		fadeSprite = "armoreda_proj_fade";
		fadeOnAutoDestroy = true;

		if (sendRpc) {
			rpcCreate(pos, owner, ownerPlayer, netId, xDir);
		}
	}
	public static Projectile rpcInvoke(ProjParameters args) {
		return new ArmoredAProj(
			args.pos, args.xDir, args.owner, args.netId, altPlayer: args.player
		);
	}
}

public class ArmoredAChargeReleaseProj : Projectile {
	public ArmoredAChargeReleaseProj(
		Point pos, int xDir, float byteAngle, float damage, Actor owner, Player player, ushort? netId, bool rpc = false
	) : base(
		pos, xDir, owner, "armoreda_proj", netId, player
	) {
		weapon = ArmoredAChargeReleaseWeapon.netWeapon;
		damager.damage = damage;
		damager.hitCooldown = 30;
		damager.flinch = Global.defFlinch;
		destroyOnHit = false;
		fadeSprite = "shinbuster_lemon_fade";
		fadeOnAutoDestroy = true;

		vel = new Point(400 * xDir, 0);
		byteAngle = byteAngle % 256;
		vel.x = 400 * Helpers.cosb(byteAngle);
		vel.y = 400 * Helpers.sinb(byteAngle);
		this.byteAngle = byteAngle;
		projId = (int)ProjIds.ArmoredAChargeRelease;
		maxTime = 0.4f;
		if (rpc) {
			rpcCreateByteAngle(pos, owner, ownerPlayer, netId, byteAngle);
		}
	}
	public static Projectile rpcInvoke(ProjParameters args) {
		return new ArmoredAChargeReleaseProj(
			args.pos, args.xDir, args.byteAngle, 4, args.owner, args.player, args.netId
		);
	}
	
}
#endregion

#region states
public class ArmadilloMState : MaverickState {
	public ArmoredArmadillo dillo = null!;
	public ArmadilloMState(
		string sprite, string transitionSprite = ""
	) : base(
		sprite, transitionSprite
	) {
	}

	public override void onEnter(MaverickState oldState) {
		base.onEnter(oldState);
		dillo = maverick as ArmoredArmadillo ?? throw new NullReferenceException();

	}
}
public class ArmoredAShootState : ArmadilloMState {
	public bool shoot;

	public ArmoredAShootState() : base("shoot") {
		airMove = true;
		aiAttackCtrl = true;
		landSprite = "shoot";
		airSprite = "shoot_air";
	}

	public override void update() {
		base.update();

		Point? shootPos = maverick.getFirstPOI();
		if (!shoot && shootPos != null) {
			shoot = true;
			maverick.playSound("energyBall", sendRpc: true);
			dillo.triggerShootCooldown();
			new ArmoredAProj(
				shootPos.Value, maverick.xDir, maverick, player.getNextActorNetId(), sendRpc: true
			);
		}

		if (maverick.frameIndex >= 2 && maverick.frameTime >= 5) {
			attackCtrl = true;
			normalCtrl = true;
			aiAttackCtrl = true;
			if (maverick.grounded && input.getXDir(player) != 0) {
				maverick.changeState(new MRun());
				return;
			}
		}

		if (maverick.isAnimOver()) {
			maverick.changeToIdleOrFall();
			if (maverick.state is MFall) {
				maverick.frameIndex = 1;
			}
		}
	}

	public override void onEnter(MaverickState oldState) {
		base.onEnter(oldState);
	}

	public override void onExit(MaverickState newState) {
		base.onExit(newState);
	}
}


public class ArmoredAGuardState : ArmadilloMState {
	public ArmoredAGuardState() : base("block") {
		aiAttackCtrl = true;
		attackCtrl = true;
		canBeCanceled = false;
	}

	public override void update() {
		base.update();
		int ixDir = input.getXDir(player);
		if (ixDir != 0) {
			maverick.xDir = ixDir;
		}

		if (maverick.aiBehavior == MaverickAIBehavior.Control &&
			!input.isHeld(Control.Special1, player)
		) {
			maverick.changeToIdleOrFall();
			return;
		}
		if (isAI) {
			if (stateTime > 30f / 60f) {
				maverick.changeToIdleFallOrFly();
			}
		}
		if (maverick.ammo <= 0) {
			maverick.changeToIdleOrFall();
			return;
		}
	}

	public override void onEnter(MaverickState oldState) {
		base.onEnter(oldState);
		dillo.absorbedDamage = 0;
		maverick.frameIndex = 1;
	}
}

public class ArmoredAGuardChargeState : ArmadilloMState {
	float damage;
	public ArmoredAGuardChargeState(float damage) : base("charge") {
		this.damage = damage;
		aiAttackCtrl = true;
	}

	public override void onEnter(MaverickState oldState) {
		base.onEnter(oldState);
		maverick.playSound("4earmoredaCharge", sendRpc: true);
	}

	public override void update() {
		base.update();
		int ixDir = input.getXDir(player);
		if (ixDir != 0) {
			maverick.xDir = ixDir;
		}
		if (stateFrame >= 60) {
			maverick.changeState(new ArmoredAGuardReleaseState(
				MathF.Floor(dillo.absorbedDamage / 3)
			));
			maverick.deductAmmo(2);
			dillo.absorbedDamage = 0;
		}
	}
}

public class ArmoredAGuardReleaseState : ArmadilloMState {
	float damage;
	public ArmoredAGuardReleaseState(float damage) : base("release") {
		invincible = true;
		aiAttackCtrl = true;
		this.damage = damage;
	}

	public override void onEnter(MaverickState oldState) {
		base.onEnter(oldState);
		maverick.playSound("armoredaRelease", sendRpc: true);
	}

	public override void update() {
		base.update();

		if (!once && maverick.frameIndex >= 2) {
			once = true;
			for (int i = 256; i >= 0; i -= 32) {
				new ArmoredAChargeReleaseProj(
					maverick.getCenterPos(), 1, i, damage,
					dillo, player, player.getNextActorNetId(), rpc: true);
			}
		}	

		if (maverick.isAnimOver()) {
			maverick.changeToIdleOrFall();
		}
	}
}

public class ArmoredAZappedState : ArmadilloMState {
	Point pushDir;
	public ArmoredAZappedState() : base("zapped") {
		canEnterSelf = false;
		aiAttackCtrl = true;
		canBeCanceled = false;
	}

	public override void update() {
		base.update();

		if (stateTime < 0.33f) {
			maverick.move(pushDir);
		}

		if (stateTime > 1f) {
			//(maverick as ArmoredArmadillo).removeArmor(true);
			maverick.changeToIdleOrFall();
		}
	}

	public override void onEnter(MaverickState oldState) {
		base.onEnter(oldState);
		maverick.playSound("armoredaZap", sendRpc: true);
		pushDir = new Point(-maverick.xDir * 75, 0);
		maverick.vel.y = -100;
	}

	public override void onExit(MaverickState newState) {
		base.onExit(newState);
		/*if (maverick is ArmoredArmadillo aa && !aa.noArmor) {
			aa.removeArmor(true);
		}*/
	}
}

public class ArmoredARollEnterState : ArmadilloMState {
	public ArmoredARollEnterState() : base("roll_enter") {
		airMove = true;
	}

	public override void onEnter(MaverickState oldState) {
		base.onEnter(oldState);
		maverick.vel.y = -ArmoredArmadillo.rollTransJumpPower;
		maverick.frameSpeed = 0;
	}

	public override void update() {
		base.update();

		if (maverick.vel.y > 0) {
			maverick.frameSpeed = 1;
		}
		if (maverick.grounded && stateFrame >= 2 || maverick.isAnimOver()) {
			maverick.changeState(new ArmoredARollState());
		}
	}
}

public class ArmoredARollState : ArmadilloMState {
	public Point rollDir;
	public int bounceCount;
	public float rollDirTime;
	public float jumpHeldTime;
	public float rollSpeed = 4 * 60;
	public float jumpPower = 4.25f * 60;

	public ArmoredARollState() : base("roll") {
		aiAttackCtrl = true;
	}

	public override void update() {
		base.update();

		if (input.isPressed(Control.Dash, player)) {
			maverick.changeState(new ArmoredARollExitState());
			return;
		}

		if (input.isPressed(Control.Jump, player) && maverick.grounded) {
			jumpHeldTime = Global.spf;
			maverick.vel.y = -jumpPower;
		}

		if (jumpHeldTime > 0) {
			if (!input.isHeld(Control.Jump, player)) {
				jumpHeldTime = 0;
			} else {
				jumpHeldTime += Global.spf;
				maverick.vel.y =  -jumpPower;
				if (jumpHeldTime > 0.25f) {
					jumpHeldTime = 0;
				}
			}
		}

		Point moveAmount = rollDir.times(rollSpeed * Global.spf);
		float moveY = moveAmount.y + (maverick.vel.y * Global.spf);
		CollideData? hit = Global.level.checkTerrainCollisionOnce(maverick, moveAmount.x, moveY - 2, autoVel: true);
		Point? newRollDir = null;
		bool stopBouncing = false;
		if (hit != null) {
			Point normal = hit.getNormalSafe();

			var ceilingHit = Global.level.checkTerrainCollisionOnce(maverick, 0, moveY, autoVel: true);
			if (ceilingHit != null) {
				normal = new Point(0, 1);
			}

			if (!normal.isAngled()) {
				// Sideways wall
				if (normal.x != 0) {
					maverick.xDir *= -1;
					newRollDir = new Point(maverick.xDir, 0).normalize();
					// maverick.vel.y = 0;
					if (input.isHeld(Control.Jump, player) && maverick.vel.y <= 0) {
						jumpHeldTime = Global.spf;
						maverick.vel.y = -jumpPower;
					}
				} else {
					newRollDir = new Point(maverick.xDir, 0).normalize();
					// Bottom wall
					if (normal.y < 0 && bounceCount > 8) {
						stopBouncing = true;
					}
					// Top wall
					if (normal.y > 0) {
						jumpHeldTime = 0;
						maverick.vel.y = 0;
					}
				}
			}
		}

		if (newRollDir != null) {
			bounceCount++;
			rollDirTime = 0;
			rollDir = newRollDir.Value;
			maverick.playSound("armoredaCrash", sendRpc: true);
			maverick.shakeCamera(sendRpc: true);
		} else {
			maverick.move(moveAmount, false);
			rollDirTime += Global.spf;
		}

		if (stopBouncing || 
			maverick.ammo <= 0 ||
			maverick.controlMode is MaverickModeId.Summoner or MaverickModeId.Striker &&
			stateTime > 0.8f
		) {
			maverick.changeState(new ArmoredARollExitState());
		}
	}

	public override void onEnter(MaverickState oldState) {
		base.onEnter(oldState);
		rollDir = new Point(maverick.xDir, 0);
		if (dillo.armorless) {
			rollSpeed = 5 * 60;
			jumpPower = 4.75f * 60;
		}
	}

	public override void onExit(MaverickState newState) {
		base.onExit(newState);
	}
}

public class ArmoredARollExitState : ArmadilloMState {
	public ArmoredARollExitState() : base("roll_exit") {
		aiAttackCtrl = true;
		airMove = true;
	}

	public override void onEnter(MaverickState oldState) {
		base.onEnter(oldState);
		maverick.vel.y = -ArmoredArmadillo.rollTransJumpPower;
		maverick.frameSpeed = 0;
	}

	public override void onExit(MaverickState newState) {
		base.onExit(newState);
	}

	public override void update() {
		base.update();

		if (maverick.vel.y > 0) {
			maverick.frameSpeed = 1;
		}
		if (maverick.grounded) {
			maverick.changeToIdleOrFall();
		}
	}
}


public class ArmoredAArmorRestoreState : ArmadilloMState {
	public bool restored;
	public bool effectPlayed;

	public ArmoredAArmorRestoreState() : base("taunt") {
		invincible = true;
	}

	public override void update() {
		base.update();

		if (stateFrame >= 2 && !effectPlayed) {
			effectPlayed = true;
			new Anim(
				maverick.pos.addxy(0, -16), "rolling_shield_charge_flash",
				maverick.xDir, player.getNextActorNetId(), true, sendRpc: true
			);
		}

		if (maverick.frameIndex >= 3 && !restored) {
			restored = true;
			dillo.playSound("ching", sendRpc: true);
			dillo.addRenderEffect(RenderEffectType.ChargeBlue, 0, 3);
			dillo.restoreArmor();
		}
		if (maverick.isAnimOver()) {
			maverick.changeToIdleOrFall();
		}
	}

	public override void onExit(MaverickState newState) {
		base.onExit(newState);
	}
}
#endregion

public class ArmoredArmadilloWeapon : MaverickWeapon {
	public static ArmoredArmadilloWeapon netWeapon = new();

	public ArmoredArmadilloWeapon(Player? player = null, int controlMode = 0) : base(player, controlMode) {
		index = (int)WeaponIds.ArmoredArmadillo;
		weaponSlotIndex = 68;
		displayName = "Armored Armadillo";
	}
	
	public override Maverick summonMV(
		Actor owner, Point pos, int xDir, ushort? netId,
		Player? altPlayer = null, bool sendRpc = false,
		MaverickState? overrideState = null, bool addToLevel = true,
		byte[]? extraArgs = null
	) {
		return new ArmoredArmadillo(
			owner, pos, xDir, netId, altPlayer, sendRpc, overrideState, addToLevel
		);
	}
}
