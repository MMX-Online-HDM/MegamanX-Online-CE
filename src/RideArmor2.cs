using System;
using System.Collections.Generic;
using System.Linq;
using SFML.Graphics;

namespace MMXOnline;

public class RideArmor2 : Actor, IDamagable, IHudDrawable {

    // Heal and Weapon stuff
    public float health = 32;
	public float maxHealth = 32;
    public bool playHealSound;
	public float healTime = 0;
	public float weaponHealAmount = 0;
	public float weaponHealTime = 0;
	public float healAmount = 0;
	public float goliathHealth = 0;
	public float goliathMaxHealth = 32;
	public float goliathHealAmount = 0;
	public float goliathhealTime = 0;
    // Charge stuff
    public float chargeTime;
	public float charge1Time = 30;
	public float charge2Time = 105;
	public float charge3Time = 180;
	public float charge4Time = 255; 
	public ChargeEffect? chargeEffect;
    // Shader
    public ShaderWrapper? colorShader;
    // Ride State
    public RideArmorState2 rideArmorState;
    public bool changedStateInFrame;
	public bool isDashing;
	public float shootAnimTime;
    // Vile V
    public bool manualDisabled = false;
    public bool ownedByMK5;
    // Character
	public int dashOffset;
	public float dashOffsetTime;
	public float lastCrashSoundTime;
    public Character? character;
    public Player? player { get { return character?.player; } }
    public Character? isVileVRider;
    public float enterCooldown;
    public bool isExploding;
    public float selfDestructTime;
    public const float maxSelfDestructTime = 10;
    public bool isRideArmorClaimed;
    public bool netColorShadersSet;
    public bool colorShadersSet;
    public int dashedInAir = 0;
    public float lastJumpPressedTime;
	public AltSoundIds altSoundId = AltSoundIds.None;
	public bool rightHeld => player?.input.isHeld(Control.Right, player) ?? false;
	public bool rightPressed => player?.input.isPressed(Control.Right, player) ?? false;
	public bool upHeld => player?.input.isHeld(Control.Up, player) ?? false;
	public bool upPressed => player?.input.isPressed(Control.Up, player) ?? false;
	public bool downHeld => player?.input.isHeld(Control.Down, player) ?? false;
	public bool downPressed => player?.input.isPressed(Control.Down, player) ?? false;
	public bool leftHeld => player?.input.isHeld(Control.Left, player) ?? false;
	public bool leftPressed => player?.input.isPressed(Control.Left, player) ?? false;
	public bool jumpHeld => player?.input.isHeld(Control.Jump, player) ?? false;
	public bool jumpPressed => player?.input.isPressed(Control.Jump, player) ?? false;
	public bool dashHeld => player?.input.isHeld(Control.Dash, player) ?? false;
	public bool dashPressed => player?.input.isPressed(Control.Dash, player) ?? false;
	public bool shootHeld => player?.input.isHeld(Control.Shoot, player) ?? false;
	public bool shootPressed => player?.input.isPressed(Control.Shoot, player) ?? false;
	public bool specialHeld => player?.input.isHeld(Control.Special1, player) ?? false;
	public bool specialPressed => player?.input.isPressed(Control.Special1, player) ?? false;
	public int ixDir => player?.input.getXDir(player) ?? 1;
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
	public float isSpawningTime;
	public bool onceFilled;
	public enum AltSoundIds {
		None,
		X1,
		X2,
		X3,
	}
    #region Status effects.
	public float invulnTime = 0;
	public float maxInvulnTime = 0;
	#endregion
	// Ctrl data
	public int altCtrlsLength = 1;

    // TODO: To make it work lol
    public Character? grabbedCharacter;
    
    public RideArmor2(
		Player owner, Point pos, ushort? netId, bool ownedByLocalPlayer, bool sendRpc = false
	) : base(
		"", pos, netId, ownedByLocalPlayer, true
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
		isSpawningTime = 60;

		Global.level.addGameObject(this);

		spriteFrameToSounds["ridearmor_run/2"] = "ridewalk";
		spriteFrameToSounds["ridearmor_run/6"] = "ridewalk2";

		spriteToCollider["deactivating"] = getLowCollider();
		spriteToCollider["warp_beam"] = null;

		playSound("shootMecha", sendRpc: true);
		cActorId = CActorIds.RideArmor;
		if (sendRpc) {
			RPC.createActor.sendRpc(this, owner, owner.character, getSerialExtra());
		}
	}
	public override void preUpdate() {
		base.preUpdate();
		changedStateInFrame = false;
		updateProjectileCooldown();
		Helpers.decrementFrames(ref enterCooldown);
		Helpers.decrementTime(ref invulnTime);
		Helpers.decrementFrames(ref isSpawningTime);
	}
	public override void update() {
		base.update();
        updateCtrl();
		regularHoverCode();
		hawkFlyingCode();
		swimLikeFrogCode();
		heal();
		if (Global.level.checkTerrainCollisionOnce(this, 0, -1) != null && vel.y < 0) {
			vel.y = 0;
		}
		if (ownedByLocalPlayer && ownedByMK5) {
			var mk5Pos = getMK5Pos();
			var hitsAbove = Global.level.getTriggerList(this, 0, -2);
			foreach (var hit in hitsAbove) {
				if (ownedByMK5 &&
					enterCooldown >= 0 &&
					hit.gameObject is Character chr &&
					chr.player == netOwner &&
					chr.pos.y <= mk5Pos.y + 10 &&
					chr.canLandOnRideArmor()
				) {
					isVileVRider = chr;
					chr.rideArmorPlatform2 = this;
					if (rideArmorState is RideDeactive) {
						changeState(new RideActivating(), true);
					}
					break;
				}
			}
			if (isVileVRider != null) {
				isVileVRider.changePos(mk5Pos.addxy(0, 1));
			}
			if (isVileVRider?.rideArmorPlatform2 == null) {
				isVileVRider = null;
			} else {
				character = isVileVRider;
			}
		}
	}
	public override void postUpdate() {
		base.postUpdate();
		postUpdateCtrl();
		if (character != null &&
			(character.destroyed || character.charState is not InRideArmor)
		) {
			enterCooldown = 30;
			character.rideArmor2 = null;
			removeCharacter();
			changeState(new RideDeactive(), true);
		} else {
			rideArmorState?.update();
		}
		if (character != null) {
			var charPos = character.getCharRideArmorPos();
			character.xDir = xDir;
			character.changePos(pos.add(charPos));
		}
		if (sprite.name.Contains("attack")) {
        	character?.zIndex = ZIndex.Character - 100;
        } else {
        	character?.zIndex = ZIndex.Character + 1000;
        }
	}
    public override void statePreUpdate() {
		rideArmorState.stateFrames += 1f * Global.speedMul;
		rideArmorState.preUpdate();
	}
	public override void stateUpdate() {
		rideArmorState.update();
	}
	public override void statePostUpdate() {
		rideArmorState.postUpdate();
	}
	public virtual bool postUpdateCtrl() {
		if (!ownedByLocalPlayer) {
			return false;
		}
		return false;
	}
	public virtual bool updateCtrl() {
		if (player == null) return false;
		if (!ownedByLocalPlayer) {
			return false;
		}
		if (rideArmorState.exitOnLanding && grounded) {
			landingCode();
			return true;
		}
		if (rideArmorState.exitOnAirborne && !grounded) {
			changeState(getFallState());
			return true;
		}
		if (rideArmorState.canStopJump &&
			!rideArmorState.stoppedJump &&
			!grounded && vel.y < 0 &&
			!jumpHeld
		) {
			vel.y *= 0.21875f;
			rideArmorState.stoppedJump = true;
		}
		if (rideArmorState.airMove && !grounded) {
			airMove();
		}
		if (rideArmorState.canJump && (grounded || canAirJump() && character?.flag == null)) {
			if (jumpPressed) {
				bool wasGrounded = grounded;
				if (!grounded) {
					dashedInAir++;
				} else {
					grounded = false;
				}
				if (player.input.isHeld(Control.Dash, player) && rideArmorState.useDashJumpSpeed && canDash()) {
					isDashing = true;
				}
				if (rideArmorState.canStopJump) {
					rideArmorState.stoppedJump = false;
				}
				vel.y = -getJumpPower();
				//playAltSound("jump", sendRpc: true, altParams: "larmor");
				if (wasGrounded && dashedInAir == 0 && isDashing) {
					dashedInAir++;
				}
			}
		}
		if (rideArmorState.normalCtrl) {
			normalCtrl();
		}
		if (rideArmorState.attackCtrl && invulnTime <= 0 && !isSoftLocked()) {
			return attackCtrl();
		}
		if (rideArmorState.altCtrls.Any(b => b)) {
			return altCtrl(rideArmorState.altCtrls);
		}
		return false;
	}
	public virtual bool normalCtrl() {
		if (player == null) return false;
		// Ground normal states.
		if (grounded) {
			if (jumpPressed && canJump()) {
				isDashing = (isDashing || player.dashPressed(out _) && canDash());
				if (isDashing) {
					dashedInAir++;
				}
				changeState(getJumpState());
				return true;
			} else if (player.dashPressed(out string dashControl) && canDash()) {
				changeState(getDashState(dashControl), true);
				return true;
			} else if (jumpPressed && jumpHeld) {
				changeState(getJumpState());
				return true;
			}
			if (player.input.isPressed(Control.Taunt, player)) {
				changeState(getTauntState());
				return true;
			}
		}
		// Air normal states.
		else {
			if (player.dashPressed(out string dashControl) && canAirDash() && canDash() && character?.flag == null) {
				changeState(new RideAirDash(dashControl));
				return true;
			}
			if (player.input.isPressed(Control.Taunt, player)) {
				changeState(getTauntState());
				return true;
			} 
			if (canAirJump() && character?.flag == null) {
				if (jumpPressed && canJump()) {
					lastJumpPressedTime = Global.time;
				}
				if ((jumpPressed || Global.time - lastJumpPressedTime < 0.1f) && character?.flag == null) {
					lastJumpPressedTime = 0;
					dashedInAir++;
					vel.y = -getJumpPower();
					changeState(getAirJumpState(), true);
					return true;
				}
			} else {
				lastJumpPressedTime = 0;
			}
		}
		return false;
	}
    public virtual bool attackCtrl() {
		if (shootPressed && rideArmorState is not RideDash and not RideAirDash) {
			changeState(new RideAttack(), true);
		}
		return false;
	}
    public virtual bool altCtrl(bool[] ctrls) {
		return false;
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

		Fonts.drawText(FontType.Green, rideArmorState?.ToString(), pos.x, pos.y,Alignment.Center, isWorldPos: true, depth: ZIndex.HUD);
		Fonts.drawText(FontType.Green, sprite.name.ToString(), pos.x, pos.y + 10,Alignment.Center, isWorldPos: true, depth: ZIndex.HUD);
	}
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
		return true;
	}
	// We do not want to render this for the most part.
	// Only if the character is not null.
	public virtual Point renderName(Point offset) {
		return offset;
	}
	// Here we render the character HP as "ammo".
	public virtual Point renderMiniHUD(Point offset) {
		return offset;
	}
	public override void onCollision(CollideData other) {
		base.onCollision(other);
		if (isExploding) return;
		if (enterCooldown > 0) return;

		// Move zone movement.
		if (other.gameObject is MoveZone moveZone) {
			if (moveZone.moveVel.x != 0) {
				xPushVel = moveZone.moveVel.x;
			}
			if (moveZone.moveVel.y != 0) {
				yPushVel = moveZone.moveVel.y;
			}
		}

		if (canBeEntered()) {
			var chr = other.otherCollider.actor as Character;
			if (chr != null && chr.canEnterRideArmor() && chr.charState is Fall && MathF.Abs(chr.pos.x - pos.x) < 10) {
				if (Global.serverClient != null) {
					if (chr?.linkedRideArmor2 != this || selfDestructTime > 0) {
						return;
					}
				}
				putCharInRideArmor(chr);
			}
		}
	}
	#region loads of virtuals
	public virtual bool canBeEntered() {
		return !ownedByMK5 &&
			rideArmorState is RideDeactive &&
			!rideArmorState.inTransition() &&
			character == null;
	}
	public virtual float setMaxHealth() {
		return maxHealth;
	}
    public virtual bool canJump() {
		if (isSoftLocked()) return false;
		return true;
	}
    public virtual bool canMove() {
		if (isSoftLocked()) {
			return false;
		}
		return true;
	}
    public virtual bool canTurn() {
		return true;
	}
    public virtual bool isSoftLocked() {
		if (rideArmorState is RideDeactive) return true;
		return false;
	}
    public virtual void setColorShaders() {
       
    }
    public virtual bool canAirDash() {
		if (dashedInAir == 0) return true;
		return false;
	}
    public virtual bool canAirJump() {
		return false;
	}
    public virtual float getDashSpeed() {
		return 1.5f;
	}
    public virtual float getRunSpeed() {
		return 0.75f;
	}
    public virtual float getJumpPower() {
		return Physics.JumpSpeed;
	}
	public virtual float getDashOrRunSpeed() {
		if (!isDashing) {
			return getRunSpeed() * 2f;
		}
		return getDashSpeed() * 1.75f;
	}
	public virtual void airMove() {
		if (player == null) return;
		Point move = new Point(0, 0);
		float runSpeed = getDashOrRunSpeed();
		int ixDir = player.input.getXDir(player);
		if (ixDir != 0) {
			if (canTurn()) { xDir = ixDir; }
			if (canMove()) { move.x = runSpeed * ixDir; }
		}
		if (move.magnitude > 0) {
			movePoint(move);
		}
	}
    public virtual bool canDash() {
		return character?.flag == null;
	}
	public void addCharacter(Character character) {
		this.character = character;
	}
	public void removeCharacter() {
		character = null;
		isRideArmorClaimed = false;
	}
	public virtual bool isSpawning() {
		if (rideArmorState is RideDropIn) return true;
		if (isSpawningTime > 0) return true;
		return false;
	}
	public virtual void putCharInRideArmor(Character chr) {
		if (chr.rideArmor2 == this || character == chr) {
			return;
		}
		addCharacter(chr);
		chr.rideArmor2 = this;
		chr.changeState(new InRideArmor(), true);
		changeState(new RideActivating(), true);
	}
	public virtual void playCrashSound() {
		if (Global.time - lastCrashSoundTime > 0.33f) {
			playAltSound("crash", forcePlay: true, sendRpc: true);
		}
		lastCrashSoundTime = Global.time;
	}
	public virtual void addDamageText(string text, FontType color) {
		int xOff = 0;
		int yOff = 0;

		for (int i = damageTexts.Count - 1; i >= 0; i--) {
			if (damageTexts[i].time < 6) {
				yOff -= (6 - (int)damageTexts[i].time);
			}
		}
		damageTexts.Add(new DamageText(text, 0, pos, new Point(xOff, yOff), (int)color));
	}
	public virtual void playHurtAnim() {
		if (ownedByLocalPlayer) {
			new Anim(pos.addxy(0, -25), "ra_elec", 1, player?.getNextActorNetId(), true, sendRpc: true, host: this);
		}
	}
	public virtual Point getDashDustEffectPos(int xDir) {
		float dashXPos = -24;
		return pos.addxy(dashXPos * xDir + (5 * xDir), -4);
	}
	/*
	public virtual bool canGrab() {
		return false;
		//return Global.serverClient == null && rideArmorState is RAIdle && !rideArmorState.inTransition() && character != null && !character.isInvulnerable();
	}
	public Point? getCarryPos() {
		var cf = sprite.getCurrentFrame();
		if (cf == null || cf.POIs.Length < 2) return null;
		var offset = cf.POIs[1];
		offset.x *= xDir;
		return pos.add(offset);
	} */
	public virtual bool canAttack() {
		if (character == null) return false;
		bool ignoreRideArmorHide = true;
		return !string.IsNullOrEmpty(rideArmorState?.attackSprite) && !character.isInvulnerable(ignoreRideArmorHide, true) && !sprite.name.Contains("attack");
	}
	public virtual void regularHoverCode() {
		if (player == null) return;
		if (vanillaLikeHover == false) return;

		if (grounded) {
			hoveredOnce = false;
			hoverTime = 0;
		}
		if (hoverExhaust != null) {
			destroyHoverAnim();
		}

		if (rideArmorState is not RideFall) { 
			regularHovering = false;
			return;
		}

		if (jumpHeld) {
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
				hoverExhaust = new Anim(pos, "ridearmor_hover", xDir, player.getNextActorNetId(), false);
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
		if (player == null) return;
		if (flyLikeHawk == false) return;
		if (character?.flag != null) return;

		if (grounded && flyTime > 0) {
			Helpers.decrementFrames(ref flyTime);
		}
		if (flyTime >= flyMaxTime) {
			hawkHovering = false;
			return;
		}
		if (rideArmorState is not RideFall) return;

		if (jumpHeld && pos.y > -5) {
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
		if (player == null) return;
		if (character?.flag != null) return;
		if (swimLikeFrog == false) return;

		if (!isUnderwater()) {
			if (lastFrameWasUnderwater && jumpHeld) {
				vel.y = -425;
				if (dashHeld) {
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

			if (rideArmorState is not RideFall) return;

			if (jumpHeld) {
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
	#endregion
	#region Vile V
	public Point getMK5Pos() {
		return getFirstPOIOrDefault().addxy(0, 0);
	}
	public void linkMK5(Character character) {
		addCharacter(character);
		changeState(new RideActivating(), true);
	}
	public void unlinkMK5() {
		removeCharacter();
		if (rideArmorState is not RideCalldown) {
			changeState(new RideDeactive(), true);
		}
	}
	#endregion
    #region State Changes
    public virtual string getSprite(string spriteName) {
		return spriteName;
	}
    public void changeSpriteFromName(string spriteName, bool resetFrame) {
		changeSprite(getSprite(spriteName), resetFrame);
	}
	public void changeSpriteFromNameIfDifferent(string spriteName, bool resetFrame) {
		string realSpriteName = getSprite(spriteName);
		if (sprite?.name != realSpriteName) {
			changeSprite(realSpriteName, resetFrame);
		}
	}
    public virtual bool changeState(RideArmorState2 newState, bool forceChange = false) {
		if (newState == null) {
			return false;
		}
		if (rideArmorState == null) {
			return false;
		}
		// Set the character as soon as posible.
		newState?.rideArmor = this;
		newState?.altCtrls = new bool[altCtrlsLength];
		// Check if we can change.
		if (!forceChange &&
			(rideArmorState.GetType() == newState?.GetType() || changedStateInFrame)
		) {
			return false;
		}
		
		if (!rideArmorState.canExit(this, newState)) {
			return false; 
		}
		if (!rideArmorState.canEnter(this)) {
			return false;
		}
		RideArmorState2 oldState = rideArmorState;
		oldState.onExit(newState);

		changedStateInFrame = true;	
		bool hasShootAnim = newState.canUseShootAnim();
		if (shootAnimTime > 0 && hasShootAnim) {
			changeSprite(getSprite(newState.shootSpriteEx), true);
		} else {
			string spriteName = sprite.name;
			if (newState.sprite == newState.transitionSprite &&
				!Global.sprites.ContainsKey(getSprite(newState.transitionSprite))
			) {
				newState.sprite = newState.defaultSprite;
			}
			if (Global.sprites.ContainsKey(getSprite(newState.sprite))) {
				changeSprite(getSprite(newState.sprite), true);
				if (spriteName == sprite.name) {
					sprite.frameIndex = 0;
					sprite.frameTime = 0;
					sprite.animTime = 0;
					sprite.frameSpeed = 1;
					sprite.loopCount = 0;
					sprite.visible = true;
				}
			}
		}
		rideArmorState = newState;
		newState.onEnter(oldState);
		return true;
	}
    public virtual void changeToIdleOrFall(string transitionSprite = "") {
		if (grounded) {
			RideArmorState2 idleState = getIdleState();
			idleState.transitionSprite = transitionSprite;
			if (idleState.transitionSprite != "") {
				idleState.sprite = idleState.transitionSprite;
			}
			changeState(idleState, true);
		} else {
			changeState(getFallState(), true);
		}
	}
    public virtual void landingCode(bool useSound = true) {
		if (player == null) return;

		dashedInAir = 0;
		if (useSound) playAltSound("ridewalk", sendRpc: true, altParams: "");
		new Anim(pos.addxy(-15 * xDir, 0), "dust", 1, player.getNextActorNetId(), true, true, true);
		new Anim(pos.addxy(10 * xDir, 0), "dust", 1, player.getNextActorNetId(), true, true, true);

		if (grounded && (leftHeld || rightHeld)) {
			changeState(getRunState("land"));
			return;
		}

		RideArmorState2 idleState = getIdleState();
		idleState.transitionSprite = "land";
		if (idleState.transitionSprite != "") {
			idleState.sprite = idleState.transitionSprite;
		}
		changeState(idleState, false);
	}
	public virtual Point getLandDustEffectPos(int i) {
		float XPos = 24;
		return pos.addxy(XPos * xDir, -35);
	}
	public virtual void landingSmokeAnim() {
		if (player == null) return;
		float XPos = 24;
		float XPos2 = 12;
		float YPos = -35;
		if (sprite.name.Contains("land") && sprite.frameIndex == 0 && !onceSmoke) {
			onceSmoke = true;
			new Anim(pos.addxy(XPos * xDir, YPos), "torpedo_smoke", xDir, player.getNextActorNetId(), true, sendRpc: true) {  vel = new Point(25 * xDir, 25)};
			new Anim(pos.addxy(XPos2 * xDir, YPos), "torpedo_smoke", xDir, player.getNextActorNetId(), true, sendRpc: true) {  vel = new Point(25 * xDir, 25) };
		}
		if (!sprite.name.Contains("attack_dash")) {
			onceSmoke = false;
		}
	}
    public virtual void onExitState(RideArmorState2 oldState, RideArmorState2 newState) {}
    public virtual RideArmorState2 getIdleState() => new RideIdle();
	public virtual RideArmorState2 getDashState(string dashControl) => new RideDash(dashControl);
	public virtual RideArmorState2 getRunState(string transitionSprite = "") => new RideRun(transitionSprite);
	public virtual RideArmorState2 getJumpState() => new RideJumpStart();
	public virtual RideArmorState2 getAirJumpState() => new RideJump();
	public virtual RideArmorState2 getFallState() => new RideFall();
	public virtual RideArmorState2 getTauntState() => new RideTaunt();

    #endregion
	#region sound
	public SoundWrapper? playAltSound(
		string soundKey, bool forcePlay = false,
		bool sendRpc = false, string altParams = ""
	) {
		if (altParams == null) {
			return playSound(getAltSound(soundKey), forcePlay, sendRpc);
		}
		return playSound(getAltSound(soundKey, altParams), forcePlay, sendRpc);
	}

	public virtual string getAltSound(string sound, string options = "") {
		string apendix = altSoundId switch {
			AltSoundIds.X1 => "x1",
			AltSoundIds.X2 => "x2",
			AltSoundIds.X3 => "x3",
			_ => ""
		};
		if (apendix != "" && Global.soundBuffers.ContainsKey(sound.ToLower() + apendix)) {
			return sound + apendix;
		}
		return sound;
	}
	#endregion
	#region explode 

	public void explode(bool shrapnel = false) {
		if (!ownedByLocalPlayer) return;
		if (!isExploding) {
			isExploding = true;
			var centerPos = pos.addxy(0, -30);
			explodeAnim(centerPos, shrapnel);
			rideArmorState?.onExit(null);
			destroySelf();
		}
	}
	
	public override void destroySelf(string spriteName = "", string fadeSound = "", bool rpc = false, bool doRpcEvenIfNotOwned = false, bool favorDefenderProjDestroy = false) {
		destroyHoverAnim();
		/*
		if (hawkElec != null) {
			hawkElec.destroySelf();
		} */

		if (character != null && !(character.charState is Die)) {
			if (!ownedByMK5) {
				character.changeState(character.getFallState(), true);
				character.changePos(pos.addxy(0, -10));
			}
			removeCharacter();
		}
		base.destroySelf(spriteName, fadeSound, rpc, doRpcEvenIfNotOwned);
	}

	public virtual void explodeAnim(Point centerPos, bool shrapnel = false, string spriteName = "") {
		if (!ownedByLocalPlayer) return;
		if (netOwner != null) {
			Global.level.addEffect(new ExplodeDieEffect(netOwner, centerPos, pos, getSprite(rideArmorState.sprite), 1, zIndex, false, 15, 0.5f, false));
			Anim.createGibEffect(explosionPieceName(spriteName), getCenterPos(), netOwner, sendRpc: true);
		} 
	}
	public virtual string explosionPieceName(string spriteName) {
		return spriteName + "pieces";
	}
	#endregion
	#region etc
	public override List<ShaderWrapper> getShaders() {
		var shaders = base.getShaders() ?? new List<ShaderWrapper>();
		if (colorShader != null) {
			shaders.Add(colorShader);
		}
		if (timeStopTime > timeStopThreshold && player != null) {
			if (!Global.level.darkHoldProjs.Any(
				dhp => dhp.screenShader != null && dhp.inRange(this))
			) {
				shaders.Add(Player.darkHoldShader);
			}
		}
		return shaders;
	}
	#endregion
	#region Damagable stuff
	public virtual void applyDamage(float damage, Player? owner, Actor? actor, int? weaponIndex, int? projId) {
		if (!ownedByLocalPlayer) return;

		if (damage > 0 && owner != null) {
			addDamageTextHelper(owner, damage, maxHealth, true);
		}

		if (goliathHealth > 0) {
			goliathHealth -= damage;
			if (goliathHealth < 0) goliathHealth = 0;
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
			//if (character != null && !ownedByMK5 && character.linkedRideArmor == this) {
			//	character.invulnTime = 1;
			//}

			int? assisterProjId = null;
			int? assisterWeaponId = null;
			Player? killer = null;
			Player? assister = null;
			getKillerAndAssister(player, ref killer, ref assister, ref weaponIndex, ref assisterProjId, ref assisterWeaponId);
			creditKill(killer, assister, weaponIndex);

			explode();
		}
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
	public bool canBeDamaged(int damagerAlliance, int? damagerPlayerId, int? projId) {
		if (Global.level.isRace()) return false;
		if (character == null) return false;
		if (invulnTime > 0) return false;
		return !character.isInvulnerable(true) && character.player.alliance != damagerAlliance;
	}
	public virtual bool isInvincible(Player? attacker, int? projId) {
		return false;
	}
	public virtual bool canBeHealed() => health < maxHealth;
	public virtual void heal(Player healer, float healAmount, bool drawHealText = true) {
		commonHealLogic(healer, healAmount, health, maxHealth, drawHealText);
		if (health < maxHealth) {
			playHealSound = true;
		}
		this.healAmount = healAmount;
	}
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
						playAltSound("heal", forcePlay: true, sendRpc: true);
					}
				}
			}
			if (goliathHealth >= goliathMaxHealth) {
				goliathHealAmount = 0;
			}
			if (goliathHealAmount > 0 && goliathHealth > 0) {
				goliathhealTime += Global.spf;
				if (goliathhealTime > 0.05) {
					goliathhealTime = 0;
					goliathHealAmount--;
					goliathHealth = Helpers.clampMax(goliathHealth + 1, goliathMaxHealth);
				}
			}
		}
	}
	public virtual void fillHealthToMax() {
		healAmount += (float)Math.Ceiling(maxHealth);
	}
	public bool isPlayableDamagable() {
		return true;
	}
	#endregion
	#region Colliders
	public override Collider? getTerrainCollider() {
		if (physicsCollider == null) {
			return null;
		}
		return new Collider(
			new Rect(0f, 0f, 26, 46).getPoints(),
			false, this, false, false,
			HitboxFlag.Hurtbox, new Point(0, 0)
		);
	}
	public override Collider? getGlobalCollider() {
		int yHeight = 50;
		var rect = new Rect(0, 0, 26, yHeight);
		return new Collider(rect.getPoints(), false, this, false, false, HitboxFlag.Hurtbox, new Point(0, 0));
	}
	public Collider? getLowCollider() {
		var rect = new Rect(0, 0, 26, 40);
		return new Collider(rect.getPoints(), false, this, false, false, HitboxFlag.Hurtbox, new Point(0, 0));
	}
	#endregion
	#region Netcode
	public override List<byte> getCustomActorNetData() {
		List<byte> customData = new();
		// 1 means riding it, 0 means not.
		customData.Add((byte)(character != null ? 1 : 0)); 
		customData.Add((byte)MathF.Ceiling(health));

		return customData;
	}
	public override void updateCustomActorNetData(byte[] data) {
		int isOwnerRiding = data[0];
		if (isOwnerRiding == 0) {
			character = null;
		} else if (isOwnerRiding == 1) {
			character = netOwner?.character;
		}
		health = data[1];
		if (!netColorShadersSet) {
			setColorShaders();
			netColorShadersSet = true;
		}
	}

	#endregion

}