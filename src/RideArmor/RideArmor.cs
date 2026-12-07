using System;
using System.Collections.Generic;

namespace MMXOnline;

// Base ride armor.
// As an abstract class cannot be created directly.
public abstract class RideArmor : Actor, IDamagable, IHudDrawable {
	// Owner and data.
	public Player owner;
	public Character? character;
	public Player player => character?.player ?? owner;
	public RideArmorState state;
	public Input nullInput = new(false);
	public Input input => player?.input ?? nullInput;

	// Etc.
	public int raNum = 0;
	public int menuIcon = 37;
	public static Weapon netWeapon = new Weapon(WeaponIds.MechGenericWeapon, 0);
	public float? selfDestructTime = null;

	// HP stuff.
	public float health;
	public float maxHealth;
	public float healAmount;
	public float healTime;
	public bool playHealSound;
	public bool alive;
	public int alliance;

	// Mode flags.
	public bool ownedByMK5;
	public bool neutralClaimed;
	public byte? neutralId;

	// Movements
	public bool isDashing;
	public bool shutdown = true;
	public bool manualShutdown;

	// Etc.
	public float enterCooldown;

	public RideArmor(
		Point pos, Player owner, bool isPlatform, ushort? netId,
		byte? neutralId = null, bool sendRpc = true, bool addToLevel = true
	) : base(
		"ridearmor_idle", pos, netId, owner.ownedByLocalPlayer, !addToLevel
	) {
		// Object flags.
		hasStateMachine = true;
		syncOnLateJoin = true;
		splashable = true;
		cleanUpOnPlayerLeave = true;
		gravityWellable = true;

		// Base stuff.
		this.owner = owner;
		netOwner = owner;
		if (neutralId != 255) {
			this.neutralId = neutralId;
		}
		ownedByMK5 = isPlatform;
		state = new RALimbo();
		state.ride = this;
		if (ownedByLocalPlayer) {
			changeState(new RADeactive());
		}
		maxHealth = 32;
		health = maxHealth;

		// This is ass.
		// TODO: find a way to add pattern matching.
		spriteFrameToSounds["ridearmor_run/2"] = "ridewalk";
		spriteFrameToSounds["ridearmor_run/6"] = "ridewalk2";
		spriteFrameToSounds["goliath_run/2"] = "ridewalkX3";
		spriteFrameToSounds["goliath_run/6"] = "ridewalk2X3";
		spriteFrameToSounds["hawk_run/4"] = "ridewalkX3";
		spriteFrameToSounds["hawk_run/9"] = "ridewalk2X3";
		spriteFrameToSounds["kangaroo_run/4"] = "ridewalkX3";
		spriteFrameToSounds["kangaroo_run/9"] = "ridewalk2X3";
		spriteFrameToSounds["neutralra_run/2"] = "ridewalk";
		spriteFrameToSounds["neutralra_run/6"] = "ridewalk2";
		spriteFrameToSounds["devilbear_run/2"] = "ridewalk";
		spriteFrameToSounds["devilbear_run/7"] = "ridewalk2";
	}

	public static RideArmor createFromType(
		int type, Point pos, Player owner, bool isPlatform, ushort? netId,
		byte? neutralId = null, bool sendRpc = true, bool addToLevel = true
	) {
		return type switch {
			1 => new RArmorKangaroo(
				pos, owner, isPlatform,
				netId, neutralId, sendRpc, addToLevel
			),
			2 => new RArmorHawk(
				pos, owner, isPlatform,
				netId, neutralId, sendRpc, addToLevel
			),
			3 => new RArmorFrog(
				pos, owner, isPlatform,
				netId, neutralId, sendRpc, addToLevel
			),
			_ => new RArmorBlackbear(
				pos, owner, isPlatform,
				netId, neutralId, sendRpc, addToLevel
			)
		};
	}

	public override byte[] getSerialExtra() {
		return [
			neutralId ?? 255,
			(byte)(isPlatform ? 1 : 0)
		];
	}

	// Update.
	public override void preUpdate() {
		base.preUpdate();
		Helpers.decrementFrames(ref enterCooldown);
	}
	public override void update() {
		base.update();
		if (!ownedByLocalPlayer) { return; }
		if (!shutdown) {
			updateCtrl();
		}
	}
	public override void postUpdate() {
		base.postUpdate();
		if (!ownedByLocalPlayer) { return; }
		// Stop dash on ground.
		if (grounded && !state.useDashJumpSpeed) {
			isDashing = false;
		}
	}

	public virtual bool updateCtrl() {
		if (!ownedByLocalPlayer) {
			return false;
		}
		if (state.exitOnLanding && grounded) {
			changeState(new RALand());
			onLanding();
			return true;
		}
		if (state.exitOnAirborne && !grounded) {
			changeState(new RAFall());
			return true;
		}
		if (state.canStopJump &&
			!state.stoppedJump &&
			!grounded && vel.y < 0 &&
			!input.isHeld(Control.Jump, player)
		) {
			vel.y *= 0.21875f;
			state.stoppedJump = true;
		}
		if (state.airMove && !grounded) {
			airMove();
		}
		if (state.canJump && grounded) {
			if (input.isPressed(Control.Jump, player)) {
				grounded = false;
				if (input.isHeld(Control.Dash, player) && state.useDashJumpSpeed) {
					isDashing = true;
				}
				if (state.canStopJump) {
					state.stoppedJump = false;
				}
				vel.y = -getJumpSpeed();
				playSound("ridejump", sendRpc: true);
			}
		}
		if (state.normalCtrl) {
			normalCtrl();
		}
		if (state.attackCtrl) {
			return attackCtrl();
		}
		return false;
	}

	public virtual void airMove() {
		int xDpadDir = input.getXDir(player);
		if (xDpadDir != 0) {
			float moveSpeed = 0;
			if (canMove()) {
				if (state.useDashJumpSpeed) {
					moveSpeed = getDashOrRunSpeed() * xDpadDir;
				} else {
					moveSpeed = getRunSpeed() * xDpadDir;
				}
			}
			if (canTurn()) { xDir = xDpadDir; }
			if (moveSpeed != 0) { moveXY(moveSpeed, 0); }
		}
	}

	public virtual bool normalCtrl() {
		// Ground normal states.
		if (grounded) {
			if (input.isPressed(Control.Jump, player) && canJump()) {
				vel.y = -getJumpSpeed();
				isDashing = (
					isDashing || player.dashPressed(out _) && canDash()
				);
				changeState(new RAJump());
				return true;
			}
			if (player.dashPressed(out string dashControl) && canDash()) {
				changeState(new RADash(dashControl));
				return true;
			}
			if (input.isPressed(Control.Taunt, player)) {
				//changeState(new RATaunt());
				return true;
			}
		}
		return false;
	}

	public virtual bool attackCtrl() {
		return false;
	}

	// Control flags.
	public bool canTurn() {
		return true;
	}
	public bool canMove() {
		return true;
	}
	public bool canJump() {
		return true;
	}
	public bool canDash() {
		return true;
	}

	public virtual void changeToIdleOrFall(string transitionSprite = "") {
		if (grounded) {
			RideArmorState idleState = new RAIdle();
			if (transitionSprite != "") {
				idleState.sprite = transitionSprite;
				idleState.transitionSprite = transitionSprite;
			}
			changeState(idleState);
		} else {
			if (vel.y * gravityModifier < 0 && state.canStopJump && !state.stoppedJump) {
				changeState(new RAJump());
			} else {
				changeState(new RAFall());
			}
		}
	}

	// Physics.
	public virtual float getRunSpeed() {
		// Slow down the ride on push.
		if (xFlinchPushVel != 0) {
			return 0.25f;
		}
		return 1;
	}

	public virtual float getDashSpeed() {
		// Slow down the ride on push.
		if (xFlinchPushVel != 0) {
			return 0.3125f;
		}
		return 2.5f;
	}

	public virtual float getDashOrRunSpeed() => !isDashing ? getRunSpeed() : getDashSpeed();
	public virtual float getJumpSpeed() => Physics.JumpSpeed;

	// Statemachine.
	public override void statePreUpdate() {
		state.stateFrames += speedMul;
		state.preUpdate();
	}
	public override void stateUpdate() {
		state.update();
	}
	public override void statePostUpdate() {
		state.postUpdate();
	}

	public bool changeState(RideArmorState newState) {
		newState.ride = this;
		if (newState.sprite != "") {
			changeSpriteFromName(newState.sprite, true);
		}
		if (!state.canExit(this, newState)) {
			return false; 
		}
		if (!newState.canEnter(this, state)) {
			return false;
		}
		RideArmorState oldState = state;
		state = newState;
		newState.onEnter(oldState);
		return true;
	}
	
	// Events.
	public virtual void onLanding() {
		playSound("crash", sendRpc: true);
	}

	// Sprites.
	public virtual string getSprite(string spriteName) => $"ridearmor_{spriteName}";

	public void changeSpriteFromName(string spriteName, bool resetFrame) {
		changeSprite(getSprite(spriteName), resetFrame);
	}

	// General Vehicle stuff.
	public virtual void setPilot(Character chara) {
		shutdown = false;
		manualShutdown = false;
		neutralClaimed = false;
		character = chara;
		character.rideArmor = this;
		character.changeState(new InRideArmor());
		changeState(new RAActivating());
	}

	public virtual void ejectPilot(Character? chara) {
		enterCooldown = 6;
		shutdown = true;
		stopMoving();
		changeState(new RADeactive());
		if (character != null && (character == chara || chara == null)) {
			character.rideArmor = null;
			if (character.charState is InRideArmor) {
				character.changeToIdleOrFall();
			}
			character = null;
		}
	}

	public virtual void setRemote(Character character) {
		
	}
	public virtual void disableRemote() {
		
	}
	public void leavePlatform(Character character) {
		
	}

	public virtual Point getPilotPos(Character? character) {
		return getFirstPOIOrDefault();
	}

	public virtual Point getMK5Pos() {
		return pos;
	}
	
	// For collision
	public override Collider? getGlobalCollider() {
		(float xSize, float ySize) = getGlobalColliderSize();
		return new Collider(
			new Rect(0f, 0f, xSize, ySize).getPoints(),
			false, this, false, false,
			HitboxFlag.Hurtbox, Point.zero
		);
	}

	public override void onCollision(CollideData other) {
		base.onCollision(other);
		if (other.gameObject is Character chara && chara.ownedByLocalPlayer) {
			enterCode(chara);
		}
		if (!ownedByLocalPlayer) { return; }

		// Move zone movement.
		if (other.gameObject is MoveZone moveZone) {
			if (moveZone.moveVel.x != 0) {
				xPushVel = moveZone.moveVel.x;
			}
			if (moveZone.moveVel.y != 0) {
				yPushVel = moveZone.moveVel.y;
			}
		}

	}

	public void enterCode(Character chara) {
		// Skip if already has a main pilot.
		if (character != null || enterCooldown > 0) {
			return;
		}
		// Non-neutral check applies identically online and offline.
		if (neutralId == null) {
			if (netOwner != chara.player) {
				return;
			}
		}
		// Neutral online check.
		else if (Global.serverClient != null) {
			if (!ownedByLocalPlayer || !chara.ownedByLocalPlayer) {
				if (!ownedByLocalPlayer && chara.ownedByLocalPlayer &&
					chara.charState is Fall fallState
				) {
					fallState.setLimboVehicleCheck(this);
				}
				return;
			}
		}
		// Owner check.
		if (chara.charState.normalCtrl && chara.vel.y > 0) {
			setPilot(chara);
		}
	}

	public override Collider? getTerrainCollider() {
		if (physicsCollider == null) {
			return null;
		}
		(float xSize, float ySize) = getTerrainColliderSize();
		return new Collider(
			new Rect(0f, 0f, xSize, ySize).getPoints(),
			false, this, false, false,
			HitboxFlag.Hurtbox, Point.zero
		);
	}

	public virtual (float, float) getTerrainColliderSize() => (28, 44);
	public virtual (float, float) getGlobalColliderSize() => (28, 48);

	// Damagable stuff.
	public virtual void applyDamage(float damage, Player owner, Actor? actor, int? weaponIndex, int? projId) {
	}
	public virtual bool canBeDamaged(int damagerAlliance, int? damagerPlayerId, int? projId) {
		return false;
	}
	public virtual void heal(Player healer, float healAmount, bool drawHealText = true) {
	}
	public virtual bool isInvincible(Player attacker, int? projId) => !alive;
	public virtual bool canBeHealed(int healerAlliance) => healerAlliance != alliance && canBeHealed();
	public virtual bool canBeHealed() => alive && health < maxHealth;
	public virtual bool isPlayableDamagable() => true;

	// Damage stuff.
	public void playHurtAnim() {
		
	}

	public void creditKill(Player? killer, Player? assister, int? weaponIndex) {
		if (killer != null && killer != player) {
			killer.awardCurrency();
		}
		if (assister != null && assister != player) {
			assister.awardCurrency();
		}

		if (ownedByLocalPlayer) {
			RPC.creditPlayerKillVehicle.sendRpc(killer, assister, this, weaponIndex);
		}
	}

	// Render.
	public override Point getCamCenterPos() {
		return pos.round().addxy(0, -24);
	}

	// HUD stuff.
	public virtual void renderHud(Point offset, HUDHealthPosition position) {
		renderLifebar(offset, position);
	}
	public virtual void renderLifebar(Point offset, HUDHealthPosition position) {
		(string healthBaseSprite, int baseSpriteIndex) = ("hud_health_base_mech", 0);
		(string healthTopSprite, int baseTopIndex) = ("hud_health_top", 0);

		HudDraw.renderLifebar(
			offset, position, health > 0,
			(decimal)health, (decimal)maxHealth,
			0, 0,
			healthBaseSprite, baseSpriteIndex,
			healthTopSprite, baseTopIndex
		);
	}
	// Usually the fly bar. Skip otherwise.
	public virtual bool renderAmmo(Point offset, HUDHealthPosition position) {
		return false;
	}
	// We do not want to render this for the most part.
	// Only if the character is not null.
	public Point renderName(Point offset) {
		return offset;
	}
	// Here we render the character HP as "ammo".
	public Point renderMiniHUD(Point offset) {
		return offset;
	}

	// All the ride armors in the series.
	public enum RaTypes {
		EG01,
		EG01Alt,
		BlackBear,
		BlackBearMK2,
		Rabbit,
		Chimera,
		Kangaroo,
		Hawk,
		Frog,
		MiniGoliath,
		Goliath,
		Cyclops,
		Golem,
		DevilBear,
	}

	public override List<byte> getCustomActorNetData() {
		return [
			Helpers.boolArrayToByte([
				alive,
				shutdown,
				neutralClaimed
			]),
			(byte)MathF.Ceiling(health),
		];
	}

	public override void updateCustomActorNetData(byte[] data) {
		// Bool variables.
		bool[] boolData = Helpers.byteToBoolArray(data[0]);
		alive = boolData[0];
		shutdown = boolData[1];
		neutralClaimed = boolData[2];

		// Other vars.
		health = data[1];
	}
}

// State for the character itself.
public class InRideArmor : CharState {
	public bool isHiding;
	public float stunTime;
	public float frozenTime;
	public float crystalizeTime;
	public bool queueExit;
	public RideArmor? ride => character?.rideArmor;

	public InRideArmor() : base("ra_idle") {
		useGravity = false;
		pushImmune = true;
		useGravity = false;
	}

	public override void preUpdate() {
		base.preUpdate();
		character.grounded = true;

		// Eject.
		bool ejectInput = (
			player.input.isHeld(Control.Up, player) &&
			player.input.isPressed(Control.Jump, player)
		);
		if (ejectInput && character.canEjectFromRideArmor()) {
			ride?.shutdown = true;
			queueExit = true;
		}
	}

	public override void update() {
		base.update();
		// Eject.
		if (queueExit) {
			character.stopMoving();
			character.vel.y = -character.getJumpPower();
			character.changeState(character.getJumpState());
			character.charState.stoppedJump = false;
			return;
		}
		// Exit if our ride explodes.
		if (ride?.destroyed != false) {
			character.changeToIdleOrFall();
			return;
		}
	}

	public override void postUpdate() {
		base.update();
		// Sync with ride armor.
		if (ride != null) {
			character.xDir = ride.xDir;
			Point? pilotPos = ride.getFirstPOIOffsetOnly();
			if (pilotPos != null) {
				character.changePos(pilotPos.Value);
			}
		}
	}

	public override void onEnter(CharState oldState) {
		base.onEnter(oldState);
	}

	public override void onExit(CharState? newState) {
		base.onExit(newState);
		if (character.rideArmor != null) {
			character.rideArmor.ejectPilot(character);
		}
	}

	public void checkCrystalizeTime() {
	}

	public void crystalize(float v) {
	}

	public void freeze(float v) {
	}

	public void stun(float v) {
	}
}