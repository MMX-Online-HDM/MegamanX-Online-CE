using System;
using System.Collections.Generic;
using System.Linq;
using SFML.Graphics;

namespace MMXOnline;

// Base ride armor.
// As an abstract class cannot be created directly.
public abstract class RideArmor : Actor, IDamagable, IHudDrawable {
	// Owner and data.
	public Player owner;
	public Character? pilot;
	public Player player => pilot?.player ?? owner;
	public RideArmorState state;
	public Input nullInput = new(false);
	public Input input => pilot != null && !shutdown ? pilot.player.input : nullInput;

	// Etc.
	public RaNumIds raNum = 0;
	public int menuIcon = 37;
	public static Weapon netWeapon = new Weapon(WeaponIds.MechGenericWeapon, 0);
	public float? selfDestructTime = null;

	// HP stuff.
	public float health;
	public float maxHealth;
	public float healAmount;
	public float healTime;
	public bool playHealSound;
	public bool alive = true;
	public int alliance;
	public float shieldHealth;
	public float shieldMaxHealth;
	public float shieldHealAmount;
	public float shieldhealTime;
	public string healSound = "heal";
	public float defensePoints;

	// Mode flags.
	public bool isPenta;
	public bool neutralClaimed;
	public byte? neutralId;

	// Movements
	public bool isDashing;
	public bool shutdown = true;
	public bool remoteLinked;
	public bool manualShutdown;
	public bool stompActive;

	// Etc.
	public bool isExploding;
	public float enterCooldown;
	public bool lastFrameWasUnderwater;
	public bool controlsDisabled;

	// Attacks.
	public float shootAnimTime;
	public float invulnTime;

	// Hover stuff. Diferent rides use diferent hover exausts.
	// So we track that here.
	public Anim? hoverExhaust;
	public bool useDefaultHover;
	public float genericHoverTime;

	public RideArmor(
		Point pos, Player owner, bool isPlatform, ushort? netId,
		byte? neutralId = null, bool sendRpc = true, bool addToLevel = true
	) : base(
		"", pos, netId, owner.ownedByLocalPlayer, !addToLevel
	) {
		// Object flags.
		hasStateMachine = true;
		syncOnLateJoin = true;
		splashable = true;
		cleanUpOnPlayerLeave = true;
		gravityWellable = true;
		useFrameProjs = true;
		slideOnIce = true;

		// Base stuff.
		this.owner = owner;
		netOwner = owner;
		if (neutralId != 255) {
			this.neutralId = neutralId;
		}
		isPenta = isPlatform;
		state = new RALimbo();
		state.ride = this;
		if (ownedByLocalPlayer) {
			changeState(new RADeactive());
		}
		maxHealth = 32;
		health = maxHealth;
	}

	// Keep in mind Vile weapon scroll uses this.
	public static RideArmor createFromType(
		int type, Point pos, Player owner, bool isPlatform, ushort? netId,
		byte? neutralId = null, bool sendRpc = true, bool addToLevel = true
	) {
		return type switch {
			0 => new RArmorBlackbear(
				pos, owner, isPlatform,
				netId, neutralId, sendRpc, addToLevel
			),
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
			4 => new RArmorBlackbearMK2(
				pos, owner, isPlatform,
				netId, neutralId, sendRpc, addToLevel
			),
			5 => new RArmorGoliath(
				pos, owner, isPlatform,
				netId, neutralId, sendRpc, addToLevel
			),
			6 => new RArmorDevilBear(
				pos, owner, isPlatform,
				netId, neutralId, sendRpc, addToLevel
			),
			_ => new RArmorChimera(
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

	// States.
    public virtual RideArmorState getIdleState(string tspr = "") => new RAIdle(tspr);
	public virtual RideArmorState getDashState(string dashControl) => new RADash(dashControl);
	public virtual RideArmorState getWalkState() => new RAWalk();
	public virtual RideArmorState getJumpState() => new RAJump();
	public virtual RideArmorState getAirJumpState() => new RAHover();
	public virtual RideArmorState getFallState() => new RAFall();
	public virtual RideArmorState getLandState() => new RALand();
	public virtual RideArmorState getTauntState() => new RATaunt();

	// Update.
	public override void preUpdate() {
		base.preUpdate();
		updateProjectileCooldown();
		Helpers.decrementFrames(ref enterCooldown);
		Helpers.decrementTime(ref invulnTime);
		if (!ownedByLocalPlayer) { return; }
		stompActive = false;
		if (grounded) {
			if (genericHoverTime < 60) {
				genericHoverTime += speedMul * 2f;
				if (genericHoverTime > 60) { genericHoverTime = 60; }
			}
			if (vel.y > 0) {
				stompActive = true;
			}
		}
		stompActive = !grounded && vel.y > 0;
		controlsDisabled = pilot == null || pilot.charState is InRideArmor iras && !iras.ctrl;
	}

	public override void update() {
		base.update();
		if (!ownedByLocalPlayer) { return; }
		if (!shutdown) {
			updateCtrl();
		}
		healLogic();
		platformLogic();

		if (pilot?.destroyed == true) {
			unlinkPilot(pilot);
		}
	}

	public override void postUpdate() {
		base.postUpdate();
		if (!ownedByLocalPlayer) { return; }
		// Stop dash on ground.
		if (grounded && !state.useDashSpeed) {
			isDashing = false;
		}
	}

	public virtual bool updateCtrl() {
		if (!ownedByLocalPlayer) {
			return false;
		}
		bool isHiding = false;
		controlsDisabled = pilot == null;
		if (pilot.charState is InRideArmor iras) {
			if (!iras.ctrl) {
				controlsDisabled = true;
			}
			isHiding = iras.isHiding;
		}
		if (state.exitOnLanding && grounded) {
			changeState(getLandState());
			onLanding();
			return true;
		}
		if (state.exitOnAirborne && !grounded) {
			changeState(getFallState());
			return true;
		}
		if (controlsDisabled) {
			return false;
		}
		if (!isHiding &&
			state.canStopJump &&
			!state.stoppedJump &&
			!grounded && vel.y < 0 &&
			!input.isHeld(Control.Jump, player)
		) {
			vel.y *= 0.21875f;
			state.stoppedJump = true;
		}
		if (canMove() && state.airMove && !grounded) {
			airMove();
		}
		if (canJump() && state.canJump && grounded) {
			if (input.isPressed(Control.Jump, player)) {
				grounded = false;
				if (input.isHeld(Control.Dash, player) && state.useDashSpeed) {
					isDashing = true;
				}
				if (state.canStopJump) {
					state.stoppedJump = false;
				}
				vel.y = -getJumpSpeed();
				playSound("ridejump", sendRpc: true);
			}
		}
		if (!isHiding && state.normalCtrl) {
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
				if (state.useDashSpeed) {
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
			if (input.isPressed(Control.Jump, player) &&
				!input.isHeld(Control.Up, player) &&
				canJump()
			) {
				vel.y = -getJumpSpeed();
				changeState(getJumpState());
				isDashing = (
					isDashing || player.dashPressed(out _) && canDash()
				);
				return true;
			}
			if (player.dashPressed(out string dashControl) && canDash()) {
				changeState(getDashState(dashControl));
				return true;
			}
			if (input.isPressed(Control.Taunt, player)) {
				changeState(getTauntState());
				return true;
			}
		} else {
			if (useDefaultHover && input.isPressed(Control.Jump, player) && canJump()) {
				changeState(getAirJumpState());
				return true;
			}
		}
		return false;
	}

	public virtual bool attackCtrl() {
		return false;
	}

	// Control flags.
	public virtual bool canTurn() {
		return !controlsDisabled && pilot.charState is not InRideArmor { isHiding: true };
	}
	public virtual bool canMove() {
		return !controlsDisabled && pilot.charState is not InRideArmor { isHiding: true };
	}
	public virtual bool canJump() {
		return !controlsDisabled && pilot.charState is not InRideArmor { isHiding: true };
	}
	public virtual bool canDash() {
		return !controlsDisabled && pilot.charState is not InRideArmor { isHiding: true };
	}

	public virtual void changeToIdleOrFall(string transitionSprite = "") {
		if (grounded) {
			RideArmorState idleState = getIdleState(transitionSprite);
			changeState(idleState);
		} else {
			if (vel.y * gravityModifier < 0 && state.canStopJump && !state.stoppedJump) {
				changeState(getJumpState());
			} else {
				changeState(getFallState());
			}
		}
	}

	// Platform rides logic.
	public void platformLogic() {
		if (!isPenta) {
			return;
		}
		if (!ownedByLocalPlayer) {
			return;
		}
		Point platPos = getPilotPos();
		List<CollideData> hitsAbove = Global.level.getTriggerList(this, 0, -4);
		foreach (CollideData hit in hitsAbove) {
			if (enterCooldown == 0 && hit.gameObject is Character chr &&
				chr.player == netOwner && chr.pos.y <= platPos.y + 10 &&
				chr.rideArmorPlatform == null && chr.canLandOnRideArmor()
			) {
				setPlatform(chr);
				if (shutdown) {
					changeState(new RAActivating());
				}
				break;
			}
		}
	}

	// Physics.
	public virtual float getRunSpeed() {
		// Slow down the ride on push.
		if (xFlinchPushVel != 0) {
			return 0.25f;
		}
		return 1.25f;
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
		oldState.onExit(newState);
		newState.onEnter(oldState);
		return true;
	}

	public virtual Point getLandDustEffectPos(int i) {
		float xPos = 24;
		float yPos = -35;
		return pos.addxy(xPos * xDir, yPos);
	}

	public virtual void landingSmokeAnim() {
		float xPos = 24;
		float xPos2 = 12;
		float yPos = -35;
		new Anim(
			pos.addxy(xPos * xDir, yPos), "torpedo_smoke", xDir,
			player.getNextActorNetId(), true, sendRpc: true
		) {  vel = new Point(25 * xDir, 25) };
		new Anim(
			pos.addxy(xPos2 * xDir, yPos), "torpedo_smoke", xDir,
			player.getNextActorNetId(), true, sendRpc: true
		) {  vel = new Point(25 * xDir, 25) };
	}
	
	// Events.
	public virtual void onLanding() {
		playSound("crash", sendRpc: true);
		//landingSmokeAnim();
	}

	// Sprites.
	public virtual string getSprite(string spriteName) => $"c{spriteName}";

	public void changeSpriteFromName(string spriteName, bool resetFrame) {
		changeSprite(getSprite(spriteName), resetFrame);
	}

	// -------------------------
	// General Vehicle stuff.
	// -------------------------

	// Links a pilot and sets it physically in the piloting state.
	public virtual void setPilot(Character chara) {
		pilot = chara;
		pilot.rideArmor = this;
		pilot.changeState(new InRideArmor());
		afterLink(chara);
	}
	public virtual void ejectPilot(Character? chara = null) {
		enterCooldown = 6;
		unlinkRide(chara);
	}

	// Links a pilot setting the ride as platform.
	public void setPlatform(Character chara) {
		pilot = chara;
		chara.rideArmorPlatform = this;
		afterLink(chara);
	}
	public void leavePlatform(Character? chara) {
		Character? oldPilot = chara ?? pilot;
		unlinkRide(oldPilot);
	}

	// Links a pilot without setting it as part of a ride armor.
	public virtual void setRemote(Character chara) {
		pilot = chara;
		remoteLinked = true;
		afterLink(chara);
	}
	public virtual void disableRemote() {
		remoteLinked = false;
		unlinkPilot(pilot);
	}

	// Generic stuff to do after linkage.
	public void afterLink(Character chara) {
		// Activation variables.
		if (shutdown || manualShutdown) {
			changeState(new RAActivating());
		}
		shutdown = false;
		manualShutdown = false;
		neutralClaimed = false;
	}
	// Removes any physical link if such exists.
	public void unlinkRide(Character? chara) {
		unlinkRideSub(chara);
		if (!remoteLinked && (chara == pilot || pilot == null)) {
			pilot = null;
			shutdown = true;
			changeState(new RADeactive());
		}
		if (pilot == null) {
			shutdown = true;
			changeState(new RADeactive());
		}
	}
	public void unlinkPilot(Character? chara) {
		unlinkRideSub(chara);
		if (chara == pilot || pilot == null) {
			pilot = null;
			shutdown = true;
			remoteLinked = false;
			changeState(new RADeactive());
		}
		if (pilot == null) {
			shutdown = true;
			changeState(new RADeactive());
		}
	}
	public void unlinkRideSub(Character? chara) {
		if (chara == null) {
			return;
		}
		if (chara.rideArmorPlatform == this) {
			chara.rideArmorPlatform = null;
		}
		if (chara.rideArmor == this) {
			chara.rideArmor = null;
		}
	}

	public virtual Point getPilotPos(Character? character = null) {
		if (currentFrame.POIs.Length != 0) {
			Point pilotPos = currentFrame.POIs[0];
			pilotPos.x *= xDir;
			return pos + pilotPos.round();
		}
		return getCenterPos();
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
		if ((!isPenta || neutralId != null) && shutdown && other.myCollider?.isHurtBox() != true &&
			other.gameObject is Character chara && chara.ownedByLocalPlayer
		) {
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
		if (pilot != null || enterCooldown > 0) {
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
		if (!isPenta && chara.charState.normalCtrl && chara.vel.y > 0) {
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
	public virtual void applyDamage(
		float damage, Player owner, Actor? actor, int? weaponIndex, int? projId
	) {
		if (!ownedByLocalPlayer) {
			return;
		}
		bool isInstakill = damage >= 200 && damage <= Damager.ohkoDamage;

		float dbred = 0;
		if (this is RArmorDevilBear devilBear) {
			// Insakill immunity.
			if (isInstakill) { damage = maxHealth / 4; }
			// Penta ones reduce damage by 75%.
			if (isPenta && devilBear.brickWallMode) { dbred = 0.875f; }
			// Others by 25/50%.
			else {
				dbred = 0.25f;
				if (!Damager.isArmorPiercing(projId)) { dbred += 0.25f; }
			}
		}
		damage -= dbred;

		// Draw damage.
		if (damage > 0 && owner != null) {
			addDamageTextHelper(owner, damage, maxHealth, true);
		}
		if (shieldHealth > 0) {
			shieldHealth -= damage;
			if (shieldHealth >= 0 || isInstakill) {
				damage = 0;
			} else {
				damage = -shieldHealth;
				shieldHealth = 0;
			}
		}
		health -= damage;

		if ((damage > 0 || Damager.alwaysAssist(projId)) && owner != null && weaponIndex != null) {
			damageHistory.Add(new DamageEvent(owner, weaponIndex.Value, projId, false, Global.time));
		}

		if (health <= 0) {
			health = 0;
		}
		if (health <= 0 && alive) {
			alive = false;
			int? assisterProjId = null;
			int? assisterWeaponId = null;
			Player? killer = null;
			Player? assister = null;
			getKillerAndAssister(
				player, ref killer, ref assister, ref weaponIndex,
				ref assisterProjId, ref assisterWeaponId
			);
			creditKill(killer, assister, weaponIndex);
			explode();
		}
	}

	public void explode(bool shrapnel = false) {
		if (!ownedByLocalPlayer) return;
		if (!isExploding) {
			isExploding = true;
			var centerPos = pos.addxy(0, -30);
			explodeAnim(centerPos, shrapnel);
			state?.onExit(null);
			destroySelf();
		}
	}

	public virtual void explodeAnim(Point centerPos, bool shrapnel = false, string spriteName = "") {
		if (!ownedByLocalPlayer) return;
		if (netOwner != null) {
			Global.level.addEffect(
				new ExplodeDieEffect(netOwner, centerPos, pos,
				getSprite(state.sprite), 1, zIndex, false, 15, 0.5f, false)
			);
			Anim.createGibEffect(
				getSprite("pieces"), getCenterPos(), netOwner, sendRpc: true
			);
		} 
	}
	public virtual bool canBeDamaged(int damagerAlliance, int? damagerPlayerId, int? projId) {
		if (pilot == null || !alive || shutdown ||
			invulnTime > 0 || state.invulnerable || state.immortal
		) {
			return false;
		}
		return !pilot.isInvulnerable(true) && pilot.player.alliance != damagerAlliance;;
	}
	public virtual void heal(Player healer, float healAmount, bool drawHealText = true) {
		commonHealLogic(healer, healAmount, health, maxHealth, drawHealText);
		if (health < maxHealth) {
			playHealSound = true;
		}
		this.healAmount = healAmount;
	}
	public virtual bool isInvincible(Player attacker, int? projId) {
		return !alive || shutdown || state.immortal || state.invincible || state.invulnerable;
	}
	public virtual bool canBeHealed(int healerAlliance) => healerAlliance != alliance && canBeHealed();
	public virtual bool canBeHealed() => alive && health < maxHealth;
	public virtual bool isPlayableDamagable() => true;
	public virtual void healLogic() {
		if (health >= maxHealth) {
			healAmount = 0;
		}
		if (healAmount > 0 && health > 0) {
			healTime += Global.spf;
			if (healTime > 0.05) {
				healTime = 0;
				healAmount--;
				health = Helpers.clampMax(health + 1, maxHealth);
				if (player == Global.level.mainPlayer || playHealSound) {
					playSound(healSound, forcePlay: true, sendRpc: true);
				}
			}
		}
		if (shieldHealth >= shieldMaxHealth) {
			shieldHealAmount = 0;
		}
		if (shieldHealAmount > 0 && shieldHealth > 0) {
			shieldhealTime += Global.spf;
			if (shieldhealTime > 0.05) {
				shieldhealTime = 0;
				shieldHealAmount--;
				shieldHealth = Helpers.clampMax(shieldHealth + 1, shieldMaxHealth);
			}
		}
	}
	public virtual void fillHealthToMax() {
		healAmount += (float)Math.Ceiling(maxHealth);
	}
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

	public virtual (string name, bool isFront, int? frameIndex) getPilotAnim() {
		if (sprite.name == getSprite("run")) {
			return ("ra_run", true, null);
		}
		if (sprite.name.Contains("punch") && sprite.name != "ra_blackbear_chargepunch_end") {
			return ("ra_attack", false, frameIndex);
		}
		return ("ra_idle", true, null);
	}
	public virtual string hoverExhaustAnim() {
		string hoverSpr = getSprite("hover_exaust");
		if (Global.sprites.ContainsKey(hoverSpr)) {
			return hoverSpr;
		}
		return "ra_eg01_hover_exaust";
	}
	public virtual Point hoverExhaustPos() => new Point(pos.x - 25 * xDir, pos.y - 32);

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
			(decimal)shieldHealth, 0,
			healthBaseSprite, baseSpriteIndex,
			healthTopSprite, baseTopIndex
		);
	}
	// Usually the fly bar. Skip otherwise.
	public virtual int renderAmmo(Point offset, HUDHealthPosition position) {
		if (!useDefaultHover) {
			return 0;
		}
		Point ammoPosition = GameMode.getHUDHealthPosition(position, false) + offset;

		GameMode.renderAmmo(
			ammoPosition.x, ammoPosition.y,
			59, 57, genericHoverTime, 0, 60, false,
			"hud_weapon_full", "hud_weapon_base",
			ammoDisplayScale: 3
		);
		return 1;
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
	// Draws blinking iframes and damage text.
	public override void render(float x, float y) {
		if (!shouldRender(x, y)) {
			return;
		}
		float? savedAlpha = null;
		if (invulnTime > 0) {
			savedAlpha = alpha;
			if (Global.flFrameCount % 4 < 2) {
				alpha *= 0.15f;
			} else {
				alpha *= 0.85f;
			}
		}
		base.render(x, y);
		if (savedAlpha != null) {
			alpha = savedAlpha.Value;
		}
		renderDamageText(35);
	}

	public override List<ShaderWrapper> getShaders() {
		var shaders = base.getShaders() ?? new List<ShaderWrapper>();
		if (timeStopTime > timeStopThreshold) {
			if (!Global.level.darkHoldProjs.Any(
				dhp => dhp.screenShader != null && dhp.inRange(this))
			) {
				shaders.Add(Player.darkHoldShader);
			}
		}
		return shaders;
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
		List<byte> customData = [];
		customData.Add(
			Helpers.boolArrayToByte([
				alive,
				shutdown,
				neutralClaimed,
				stompActive,
			])
		);
		customData.Add((byte)MathF.Ceiling(health));
		customData.AddRange(BitConverter.GetBytes(pilot?.netId ?? ushort.MaxValue));
		return customData;
	}

	public override void updateCustomActorNetData(byte[] data) {
		// Bool variables.
		bool[] boolData = Helpers.byteToBoolArray(data[0]);
		alive = boolData[0];
		shutdown = boolData[1];
		neutralClaimed = boolData[2];
		stompActive = boolData[3];

		// Other vars.
		health = data[1];
		ushort pilotId = BitConverter.ToUInt16(data.AsSpan()[2..4]);
		if (pilotId == ushort.MaxValue) {
			pilot = null;
		} else {
			pilot = Global.level.getActorByNetId(pilotId) as Character;
		}
	}
}

// State for the character itself.
public class InRideArmor : CharState {
	public bool ctrl;
	public bool isHiding;
	public float frozenTime;
	public float stunTime;
	public float crystalizeTime;
	public Anim? stunAnim;
	public Anim? freezeAnim;
	public bool queueExit;
	public long savedZIndex;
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
		ctrl = (
			!queueExit &&
			frozenTime <= 0 &&
			stunTime <= 0 &&
			crystalizeTime <= 0
		);
	}

	public override void update() {
		base.update();
		handleStuns();
		// Eject.
		if (queueExit) {
			if (ride != null) {
				character.changePosX(ride.pos.x);
				ride.ejectPilot(character);
				character.changeToIdleOrFall();
			}
			character.stopMoving();
			character.vel.y = -character.getJumpPower();
			character.changeState(character.getJumpState());
			character.charState.stoppedJump = false;
			return;
		}
		// Exit if our ride explodes.
		if (ride?.destroyed != false) {
			ride?.ejectPilot(character);
			character.changeToIdleOrFall();
			return;
		}
		if ((ride.grounded || isHiding) && character is Vile vile) {
			setHiding(vile.player.input.isHeld(Control.Down, player));
		}
	}

	public override void postUpdate() {
		base.update();
		// Sync with ride armor.
		if (ride != null) {
			if (ride.currentFrame.POIs.Length != 0) {
				Point pilotPos = ride.currentFrame.POIs[0];
				pilotPos.x *= character.xDir;
				character.changePos(ride.pos + pilotPos.round());
			}
			character.xDir = ride.xDir;

			if (!isHiding && (!character.sprite.name.Contains("ra_show") || !character.isAnimOver())) {
				// Sync anim.
				var anim = ride.getPilotAnim();
				if (character.sprite.name != character.getSprite(anim.name)) {
					character.changeSpriteFromName(anim.name, true);
				}
				if (anim.frameIndex != null && anim.frameIndex < character.sprite.totalFrameNum) {
					character.sprite.frameIndex = anim.frameIndex.Value;
				}
				character.zIndex = ride.zIndex + (anim.isFront ? 1 : -1);
			}
		}
	}

	public override void onEnter(CharState oldState) {
		base.onEnter(oldState);
		savedZIndex = character.zIndex;
	}

	public override void onExit(CharState? newState) {
		base.onExit(newState);
		character.zIndex = savedZIndex;
		character.move(new Point(0, 16), false);
		ride?.unlinkRide(character);
		if (character.isCrystalized) {
			character.crystalizeEnd();
			Global.serverClient?.rpc(RPC.playerToggle, (byte)player.id, (byte)RPCToggleType.StopCrystalize);
		}
	}

	public void setHiding(bool hide) {
		if (isHiding == hide) {
			return;
		}
		if (character.sprite.name.Contains("ra_show")) {
			return;
		}
		isHiding = hide;
		character.changeSpriteFromName(isHiding ? "ra_hide" : "ra_show", true);
	}

	public void handleStuns() {
		float healthPercent = (float)(character.health / character.maxHealth);
		if (frozenTime > 0) {
			if (freezeAnim == null) {
				freezeAnim = new Anim(
					character.pos, "frozen_block_head", character.xDir,
					character.player.getNextActorNetId(), false, sendRpc: true);
			}
			freezeAnim.pos = character.pos;
			frozenTime -= (Global.spf + (healthPercent * player.input.mashCount * 0.25f));
			if (frozenTime <= 0) {
				frozenTime = 0;
				character.freezeInvulnTime = 2;
				character.breakFreeze(player, sendRpc: true);
				if (freezeAnim != null) {
					freezeAnim.destroySelf();
					freezeAnim = null;
				}
			}
		}

		if (stunTime > 0) {
			stunTime -= (Global.spf + (healthPercent * player.input.mashCount * 0.25f));
			if (stunTime <= 0) {
				character.stunInvulnTime = 2;
				stunTime = 0;
			}
		}

		if (crystalizeTime > 0) {
			crystalizeTime -= (Global.spf + (healthPercent * player.input.mashCount * 0.25f));
			checkCrystalizeTime();
		}

		if (stunTime > 0) {
			if (stunAnim == null) stunAnim = new Anim(
				character.getCenterPos(), "vile_stun_static", 1,
				character.player.getNextActorNetId(), false, sendRpc: true
			);
			stunAnim.pos = character.getCenterPos();
		} else if (stunAnim != null) {
			stunAnim.destroySelf();
			stunAnim = null;
		}
	}

	public void freeze(float freezeTime) {
		if (freezeTime > frozenTime) {
			frozenTime = freezeTime;
		}
	}

	public void stun(float timeToStun) {
		if (timeToStun > stunTime) {
			stunTime = timeToStun;
		}
	}

	public void crystalize(float timeToCrystalize) {
		if (timeToCrystalize > crystalizeTime) {
			crystalizeTime = timeToCrystalize;
			character.crystalizeStart();
			Global.serverClient?.rpc(
				RPC.playerToggle, (byte)player.id, (byte)RPCToggleType.StartCrystalize
			);
		}
	}

	public void checkCrystalizeTime() {
		if (crystalizeTime <= 0) {
			character.crystalizeInvulnTime = 2;
			crystalizeTime = 0;
			character.crystalizeEnd();
			Global.serverClient?.rpc(
				RPC.playerToggle, (byte)player.id, (byte)RPCToggleType.StopCrystalize
			);
		}
	}
}

public enum RaNumIds {
	Null = -1,
	BlackBear,
	Kangaroo,
	Hawk,
	Frog,
	BlackBearMK2,
	Goliath,
	DevilBear,
	Chimera = 10,
	Rabbit,
	MiniGoliath,
	Cyclops,
	Golem
}