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
	public Character? character;
	public Player player => character?.player ?? owner;
	public RideArmorState state;
	public bool changedStateInFrame;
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
	public float shieldHealth;
	public float shieldMaxHealth;
	public float shieldHealAmount;
	public float shieldhealTime;
	public string healSound = "heal";

	// Mode flags.
	public bool ownedByMK5;
	public bool neutralClaimed;
	public byte? neutralId;

	// Movements
	public bool isDashing;
	public bool shutdown = true;
	public bool manualShutdown;

	// Etc.
	public bool isExploding;
	public float enterCooldown;
	public float shootAnimTime;
	public float isSpawningTime;
	public bool vanillaLikeHover;
	public bool swimLikeFrog;
	public bool flyLikeHawk;
	public Anim? hoverExhaust;
	public bool regularHovering;
	public bool hoveredOnce;
	public float hoverTime;
	public float hoverMaxTime = 60;
	public bool hawkHovering;
	public float flyTime;
	public float flyMaxTime = 300;
	public bool isSwimming;
	public float swimTime;
	public float swimMaxTime = 300;
	public bool bounceSwim;
	public float bounceSwimTime;
	public bool lastFrameWasUnderwater;
	public bool onceSmoke;
	public bool onceFilled;

	public float invulnTime;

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

		isSpawningTime = 60;
		
	}

	public static RideArmor createFromType(
		int type, Point pos, Player owner, bool isPlatform, ushort? netId,
		byte? neutralId = null, bool sendRpc = true, bool addToLevel = true
	) {
		return type switch {
			1 => new RArmorEG01(
				pos, owner, isPlatform,
				netId, neutralId, sendRpc, addToLevel
			),
			2 => new RArmorRabbit(
				pos, owner, isPlatform,
				netId, neutralId, sendRpc, addToLevel
			),
			3 => new RArmorChimera(
				pos, owner, isPlatform,
				netId, neutralId, sendRpc, addToLevel
			),
			4 => new RArmorKangaroo(
				pos, owner, isPlatform,
				netId, neutralId, sendRpc, addToLevel
			),
			5 => new RArmorHawk(
				pos, owner, isPlatform,
				netId, neutralId, sendRpc, addToLevel
			),
			6 => new RArmorFrog(
				pos, owner, isPlatform,
				netId, neutralId, sendRpc, addToLevel
			),
			7 => new RArmorGoliath(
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
		changedStateInFrame = false;
		updateProjectileCooldown();
		Helpers.decrementFrames(ref enterCooldown);
		Helpers.decrementFrames(ref isSpawningTime);
		Helpers.decrementTime(ref invulnTime);
	}
	public override void update() {
		base.update();
		if (!ownedByLocalPlayer) { return; }
		if (!shutdown) {
			updateCtrl();
		}
		regularHoverCode();
		hawkFlyingCode();
		swimLikeFrogCode();
		heal();
	}
	public override void postUpdate() {
		base.postUpdate();
		if (!ownedByLocalPlayer) { return; }
		// Stop dash on ground.
		if (grounded && !state.useDashJumpSpeed) {
			isDashing = false;
		}
		if (sprite.name.Contains("attack")) {
        	character?.zIndex = ZIndex.Character - 100;
        } else {
        	character?.zIndex = ZIndex.Character + 1000;
        }
		if (character != null) {
			var charPos = character.getCharRideArmorPos();
			character.xDir = xDir;
			character.changePos(pos.add(charPos));
		}
	}

	public virtual bool updateCtrl() {
		if (!ownedByLocalPlayer) {
			return false;
		}
		if (state.exitOnLanding && grounded) {
			landingCode();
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
				//vel.y = -getJumpSpeed();
				isDashing = (
					isDashing || player.dashPressed(out _) && canDash()
				);
				changeState(getJumpState());
				return true;
			}
			if (player.dashPressed(out string dashControl) && canDash()) {
				changeState(getDashState(dashControl), true);
				return true;
			}
			if (input.isPressed(Control.Taunt, player)) {
				changeState(new RATaunt());
				return true;
			}
		}
		return false;
	}

	public virtual bool attackCtrl() {
		if (input.isPressed(Control.Shoot, player) && state is not RADash) {
			changeState(new RAAttack(), true);
		}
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
		return 1.35f;
	}

	public virtual float getDashSpeed() {
		// Slow down the ride on push.
		if (xFlinchPushVel != 0) {
			return 0.3125f;
		}
		return 2.85f;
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

	public bool changeState(RideArmorState newState, bool forceChange = false) {
		newState.ride = this;
		if (!forceChange && (state.GetType() == newState.GetType() || changedStateInFrame)
		) {
			return false;
		}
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
	public virtual void landingCode(bool useSound = true) {
		if (useSound) playSound("ridewalk", sendRpc: true);
		new Anim(pos.addxy(-15 * xDir, 0), "dust", 1, player.getNextActorNetId(), true, true, true);
		new Anim(pos.addxy(10 * xDir, 0), "dust", 1, player.getNextActorNetId(), true, true, true);

		if (grounded && (input.getXDir(player) != 0)) {
			changeState(getRunState("land"));
			return;
		}

		RideArmorState idleState = getIdleState();
		idleState.transitionSprite = "land";
		if (idleState.transitionSprite != "") {
			idleState.sprite = idleState.transitionSprite;
		}
		changeState(idleState, false);
	}
	public virtual Point getLandDustEffectPos() {
		float XPos = 24;
		float yPos = -35;
		return pos.addxy(XPos * xDir, yPos);
	}
	public virtual Point getDashDustEffectPos(int xDir) {
		float dashXPos = -24;
		return pos.addxy(dashXPos * xDir + (5 * xDir), -4);
	}
	public virtual void landingSmokeAnim() {
		float XPos = 24;
		float XPos2 = 12;
		float YPos = -35;
		if (sprite.name.Contains("land") && sprite.frameIndex == 0 && !onceSmoke) {
			onceSmoke = true;
			new Anim(pos.addxy(XPos * xDir, YPos), "torpedo_smoke", xDir, player.getNextActorNetId(), true, sendRpc: true) {  vel = new Point(25 * xDir, 25) };
			new Anim(pos.addxy(XPos2 * xDir, YPos), "torpedo_smoke", xDir, player.getNextActorNetId(), true, sendRpc: true) {  vel = new Point(25 * xDir, 25) };
		}
		if (!sprite.name.Contains("attack_dash")) {
			onceSmoke = false;
		}
	}
    public virtual RideArmorState getIdleState() => new RAIdle();
	public virtual RideArmorState getDashState(string dashControl) => new RADash(dashControl);
	public virtual RideArmorState getRunState(string transitionSprite = "") => new RAWalk(transitionSprite);
	public virtual RideArmorState getJumpState() => new RAJumpStart();
	public virtual RideArmorState getAirJumpState() => new RAJump();
	public virtual RideArmorState getFallState() => new RAFall();
	public virtual RideArmorState getTauntState() => new RATaunt();
	
	// Events.
	public virtual void onLanding() {
		playSound("crash", sendRpc: true);
	}

	// Sprites.
	public virtual string getSprite(string spriteName) => $"c{spriteName}";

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
	public virtual float getJumpPower() {
		return Physics.JumpSpeed;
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
		if (!ownedByLocalPlayer) return;

		if (damage > 0 && owner != null) {
			addDamageTextHelper(owner, damage, maxHealth, true);
		}

		if (shieldHealth > 0) {
			shieldHealth -= damage;
			if (shieldHealth < 0) shieldHealth = 0;
		} else {
			health -= damage;
		}

		if ((damage > 0 || Damager.alwaysAssist(projId)) && owner != null && weaponIndex != null) {
			damageHistory.Add(new DamageEvent(owner, weaponIndex.Value, projId, false, Global.time));
		}

		if (health <= 0) {
			health = 0;
		}
		if (health <= 0) {
			int? assisterProjId = null;
			int? assisterWeaponId = null;
			Player? killer = null;
			Player? assister = null;
			getKillerAndAssister(player, ref killer, ref assister, ref weaponIndex, ref assisterProjId, ref assisterWeaponId);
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
			Global.level.addEffect(new ExplodeDieEffect(netOwner, centerPos, pos, getSprite(state.sprite), 1, zIndex, false, 15, 0.5f, false));
			Anim.createGibEffect(explosionPieceName(spriteName), getCenterPos(), netOwner, sendRpc: true);
		} 
	}
	public virtual string explosionPieceName(string spriteName) {
		return spriteName + "pieces";
	}
	public virtual bool canBeDamaged(int damagerAlliance, int? damagerPlayerId, int? projId) {
		if (Global.level.isRace()) return false;
		if (character == null) return false;
		if (invulnTime > 0) return false;
		return !character.isInvulnerable(true) && character.player.alliance != damagerAlliance;;
	}
	public virtual void heal(Player healer, float healAmount, bool drawHealText = true) {
		commonHealLogic(healer, healAmount, health, maxHealth, drawHealText);
		if (health < maxHealth) {
			playHealSound = true;
		}
		this.healAmount = healAmount;
	}
	public virtual bool isInvincible(Player attacker, int? projId) => !alive;
	public virtual bool canBeHealed(int healerAlliance) => healerAlliance != alliance && canBeHealed();
	public virtual bool canBeHealed() => alive && health < maxHealth;
	public virtual bool isPlayableDamagable() => true;
	public virtual void heal() {
		if (character != null) {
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

		if (player != null && player.isMainPlayer) {
			if (hoverTime > 0) {
				float healthPct = Helpers.clamp01((60 - hoverTime) / 60);
				float sy = -40;
				float sx = 0;
				if (xDir == -1) sx = 90;
				drawFuelMeter(healthPct, sx, sy);
			}
		}

		//Fonts.drawText(FontType.Green, state?.ToString(), pos.x, pos.y,Alignment.Center, isWorldPos: true, depth: ZIndex.HUD);
		Fonts.drawText(FontType.Green, sprite.name.ToString(), pos.x, pos.y + 10,Alignment.Center, isWorldPos: true, depth: ZIndex.HUD);
	}
	public override List<ShaderWrapper> getShaders() {
		var shaders = base.getShaders() ?? new List<ShaderWrapper>();
		if (timeStopTime > timeStopThreshold && player != null) {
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
		Minishield,
		shield,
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

	public virtual void regularHoverCode() {
		if (vanillaLikeHover == false) return;

		if (grounded) {
			hoveredOnce = false;
			hoverTime = 0;
		}
		if (hoverExhaust != null) {
			destroyHoverAnim();
		}

		if (state is not RAFall) { 
			regularHovering = false;
			return;
		}

		if (input.isHeld(Control.Jump, player)) {
			if (!hoveredOnce) {
				regularHovering = true;
				hoveredOnce = true;
			}
		} else {
			regularHovering = false;
		}
		if (regularHovering) {
			hoverTime += Global.speedMul;
			vel.y = getHoverVelY(-53);
			if (hoverTime >= hoverMaxTime) {
				regularHovering = false;
			}
			if (hoverExhaust == null) {
				hoverExhaust = new Anim(pos, "ra_blackbear_hover", xDir, player.getNextActorNetId(), false);
				hoverExhaust.setzIndex(ZIndex.Character - 100);
			}
			if (hoverExhaust != null) {
				hoverExhaust.changePos(hoverExhaustPos());
				if (Global.isOnFrameCycle(4)) {
					hoverExhaust.visible = false;
				} else {
					hoverExhaust.visible = true;
				}
			}
		}
	}
	public void destroyHoverAnim() {
		hoverExhaust?.destroySelf();
		hoverExhaust = null;
	}
	public virtual Point hoverExhaustPos() {
		return new Point(pos.x - 25 * xDir, pos.y - 32);
	}
	public virtual void hawkFlyingCode() {
		if (flyLikeHawk == false) return;
		if (character?.flag != null) return;

		if (grounded && flyTime > 0) {
			Helpers.decrementFrames(ref flyTime);
		}
		if (flyTime >= flyMaxTime) {
			hawkHovering = false;
			return;
		}
		if (state is not RAFall) return;

		if (input.isHeld(Control.Jump, player) && pos.y > -5) {
			hawkHovering = true;
		} else {
			hawkHovering = false;
		}

		if (hawkHovering) {
			flyTime += Global.speedMul;
			vel.y = getHoverVelY(-106);
		}
	}
	public virtual void swimLikeFrogCode() {
		if (character?.flag != null) return;
		if (swimLikeFrog == false) return;

		if (!isUnderwater()) {
			if (lastFrameWasUnderwater && input.isHeld(Control.Jump, player)) {
				vel.y = -425;
				if (input.isHeld(Control.Dash, player)) {
					vel.y *= 1.5f;
				}
			}
		}
		lastFrameWasUnderwater = isUnderwater();
		
		Helpers.decrementFrames(ref bounceSwimTime);
		if (grounded && swimTime > 0) {
			Helpers.decrementFrames(ref swimTime);
		}
		
		if (isUnderwater()) {
			if (swimTime >= swimMaxTime) {
				isSwimming = false;
				return;
			}

			if (state is not RAFall) return;

			if (input.isHeld(Control.Jump, player)) {
				isSwimming = true;
			} else {
				isSwimming = false;
			}

			if (isSwimming && bounceSwim) {
				bounceSwim = false;
				swimTime += 10;
				vel.y = getHoverVelY(-160);
				bounceSwimTime += 30;
			}
			if (isSwimming && bounceSwimTime <= 0) {
				bounceSwim = true;
			}
		}
	}
	public virtual float getHoverVelY(float velY) {
		if (gravityWellModifier > 1) {
			velY = 53;
		}
		return velY;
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