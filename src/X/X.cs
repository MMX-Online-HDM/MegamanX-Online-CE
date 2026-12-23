using System;
using System.Collections.Generic;
using System.Linq;

namespace MMXOnline;

public class MegamanX : Character {
	// Shoot variables.
	public float shootCooldown;
	public float lastShootPressed;
	public bool bufferedShotPressed => (
		lastShootPressed <= 6 || player.input.isPressed(Control.Shoot, player)
	);
	public float specialSaberCooldown;
	public XBuster specialBuster;
	public int specialButtonMode;
	public bool isSpecialButtonCharge;

	// Armor variables.
	public ArmorId chestArmor;
	public ArmorId armArmor;
	public ArmorId legArmor;
	public ArmorId helmetArmor;

	public ArmorId hyperChestArmor => (hyperChestActive ? helmetArmor : ArmorId.None);
	public ArmorId hyperArmArmor => (hyperArmActive ? armArmor : ArmorId.None);
	public ArmorId hyperLegArmor => (hyperLegActive ? legArmor : ArmorId.None);
	public ArmorId hyperHelmetArmor => (hyperHelmetActive ? helmetArmor : ArmorId.None);

	public ArmorId fullArmor => (
		chestArmor == armArmor &&
		armArmor == legArmor &&
		legArmor == helmetArmor
		? chestArmor
		: 0
	);

	public bool anyFullArmor => (
		chestArmor > 0 &&
		armArmor > 0 &&
		legArmor > 0 &&
		helmetArmor > 0
	);

	public bool hyperChestActive;
	public bool hyperArmActive;
	public bool hyperLegActive;
	public bool hyperHelmetActive;

	public const int headArmorCost = 2;
	public const int chestArmorCost = 3;
	public const int armArmorCost = 3;
	public const int bootsArmorCost = 2;

	public float headbuttAirTime = 0;
	public int hyperChargeTarget;

	// Shoto moves.
	public float hadoukenCooldownTime;
	public float maxHadoukenCooldownTime = 60;
	public float shoryukenCooldownTime;
	public float maxShoryukenCooldownTime = 60;

	// HyperX stuff.
	public bool hasUltimateArmor;
	public bool hasFullHyperMaxArmor => (
		hyperChestArmor == ArmorId.Max &&
		hyperArmArmor == ArmorId.Max &&
		hyperLegArmor == ArmorId.Max &&
		hyperHelmetArmor == ArmorId.Max
	);
	public bool hasAnyArmor => (
		chestArmor != 0 ||
		armArmor != 0 ||
		legArmor != 0 ||
		helmetArmor != 0
	);
	public bool hasAnyHyperArmor => (
		hyperChestActive ||
		hyperArmActive ||
		hyperLegActive ||
		hyperHelmetActive
	);
	public bool usedChips;

	// Giga-attacks and armor weapons.
	public Weapon? gigaWeapon;
	public HyperNovaStrike? hyperNovaStrike;
	public GigaCrush? gigaCrush;
	public HyperCharge? hyperBuster;
	public ItemTracer itemTracer = new();
	public float barrierCooldown;
	public float barrierActiveTime;
	public Sprite barrierAnim = new Sprite("barrier_start");
	public Sprite barrierAnimBlue = new Sprite("barrier");
	public Sprite barrierAnimRed = new Sprite("barrier2");
	public float barrierAnimTime;
	public bool stockedSaber;
	public bool hyperChargeActive;
	public int stockedBusterLv;
	public int stockedMaxBusterLv;

	// Weapon-specific.
	public List<BubbleSplashProjCharged> chargedBubbles = new();
	public Projectile? strikeChainProj;
	public GravityWellProjCharged? chargedGravityWell;
	public SpinningBladeProjCharged? chargedSpinningBlade;
	public FrostShieldProjCharged? chargedFrostShield;
	public TornadoFangProjCharged? chargedTornadoFang;
	public GravityWellProj? linkedGravityWell;
	public TriadThunderProj? linkedTriadThunder;
	public BeeSwarm? chargedParasiticBomb;
	public List<MagnetMineProj> magnetMines = new();
	public List<RaySplasherTurret> rayTurrets = new();
	public RaySplasher? shootingRaySplasher = new();
	public bool rshieldActive;

	// Chamaleon Sting.
	public float stingActiveTime;
	public int stingPaletteIndex;
	public float stingPaletteTime;
	public float chargePalleteTime;

	// RaySplasher
	public float raySplasherCooldown;
	public float raySplasherCooldown2;
	public int raySplasherFrameIndex;

	// X3 Helmet.
	public bool isHealingWithChip;
	public decimal lastChipBaseHP;
	public float headChipHealthCooldown;

	// Other.
	public float weaknessCooldown;
	public float aiAttackCooldown;
	public float jumpTimeAI;
	public float stockedTime;
	public XLoadout loadout;

	// Hypercharge.
	public float fullHyperChargeAnimTime;
	public float hCAnimT1, hCAnimT2, hCAnimT3;
	public float hCAnimT4, hCAnimT5, hCAnimT6;
	public float hCAnimT7, hCAnimT8;
	public const float maxHyperChargeAnimTime = 12;
	public Sprite hyperChargePartSprite = new Sprite("hypercharge_part_1");
	public Sprite hyperChargePart2Sprite = new Sprite("charge_part_3");

	// Creation code.
	public MegamanX(
		Player player, float x, float y, int xDir,
		bool isVisible, ushort? netId, bool ownedByLocalPlayer,
		bool isWarpIn = true, XLoadout? loadout = null,
		int? heartTanks = null, bool isATrans = false
	) : base(
		player, x, y, xDir, isVisible,
		netId, ownedByLocalPlayer, isWarpIn,
		heartTanks, isATrans
	) {
		charId = CharIds.X;
		// Configure loadout. Copy if null;
		loadout ??= player.loadout.xLoadout.clone();
		// Set up final loadout.
		this.loadout = loadout;
		weapons = XLoadoutSetup.getLoadout(player, loadout);
		specialButtonMode = loadout.melee;
		// Link X-Buster or create one.
		XBuster? tempBuster = weapons.Find((Weapon w) => w is XBuster) as XBuster;
		if (tempBuster != null) {
			specialBuster = tempBuster;
		} else {
			specialBuster = new XBuster();
		}
		// Armor shenanigas.
		chestArmor = (ArmorId)player.bodyArmorNum;
		armArmor = (ArmorId)player.armArmorNum;
		legArmor = (ArmorId)player.legArmorNum;
		helmetArmor = (ArmorId)player.helmetArmorNum;
	}
	public override CharState getTauntState() {
		return new XTaunt();
	}

	// Updates at the start of the frame.
	public override void preUpdate() {
		base.preUpdate();
		Helpers.decrementFrames(ref barrierActiveTime);

		// Max armor barrier sprite.
		if (barrierActiveTime > 0) {
			if (!barrierAnim.isAnimOver()) {
				barrierAnim.update();
			} else {
				barrierAnimRed.update();
				barrierAnimBlue.update();
			}
			barrierAnimTime += speedMul;
		} else {
			if (barrierAnimTime != 0) {
				barrierAnim.restart();
				barrierAnimBlue.restart();
				barrierAnimRed.restart();
			}
			barrierAnimTime = 0;
		}

		Helpers.decrementFrames(ref weaknessCooldown);
		if (!ownedByLocalPlayer) {
			return;
		}
		Helpers.decrementFrames(ref shootCooldown);
		Helpers.decrementFrames(ref barrierCooldown);
		Helpers.decrementFrames(ref specialSaberCooldown);
		Helpers.decrementFrames(ref hadoukenCooldownTime);
		Helpers.decrementFrames(ref shoryukenCooldownTime);
		Helpers.decrementFrames(ref stingActiveTime);

		if (lastShootPressed < 100) {
			lastShootPressed += Global.gameSpeed;
		}
		player.hadoukenAmmo += Global.speedMul;
		if (player.hadoukenAmmo > player.fgMoveMaxAmmo) player.hadoukenAmmo = player.fgMoveMaxAmmo;
		player.shoryukenAmmo += Global.speedMul;
		if (player.shoryukenAmmo > player.fgMoveMaxAmmo) player.shoryukenAmmo = player.fgMoveMaxAmmo;

		Helpers.decrementFrames(ref aiAttackCooldown);
		// Strike chain extending the shoot anim.
		if (hasLastingProj() && shootAnimTime > 0) {
			shootAnimTime = 4;
		}
		// For the shooting animation.
		if (shootAnimTime > 0) {
			shootAnimTime -= speedMul;
			if (shootAnimTime <= 0) {
				shootAnimTime = 0;
				if (sprite.name == getSprite(charState.shootSpriteEx)) {
					changeSpriteFromName(charState.defaultSprite, false);
					if (charState is WallSlide) {
						frameIndex = sprite.totalFrameNum - 1;
					}
				}
			}
		}
		if (stockedSaber || stockedMaxBusterLv >= 1 || stockedBusterLv >= 1) {
			stockedTime += speedMul;
			if (stockedTime >= 62f) {
				stockedTime = 0;
				playSound("stockedSaber");
			}
		}
		if (stingActiveTime > 0 && currentWeapon is ChameleonSting) {
			currentWeapon.ammo -= Global.spf * 3 * (hyperArmArmor == ArmorId.Max ? 0.5f : 1);
			if (currentWeapon.ammo < 0) {
				currentWeapon.ammo = 0;
				stingActiveTime = 0;
			}
			player.delaySubtank();
			enterCombat();
		}

		if (hyperHelmetArmor == ArmorId.Max && alive) {
			if (health >= lastChipBaseHP) {
				lastChipBaseHP = health;
			}
			if (stingActiveTime <= 0 && health < lastChipBaseHP) {
				if (headChipHealthCooldown <= 0) {
					isHealingWithChip = true;
					addHealth(1, false);
					isHealingWithChip = false;
					headChipHealthCooldown = 45;
				} else {
					headChipHealthCooldown -= speedMul;
				}
			}
		}

		if (player.input.isPressed(Control.Shoot, player) ||
			(specialButtonMode == 0 &&
			player.input.isPressed(Control.Special1, player))
		) {
			lastShootPressed = 6;
		}
	}

	// General update.
	public override void update() {
		base.update();

		if (!ownedByLocalPlayer) {
			return;
		}
		chargedParasiticBomb?.update();
		gigaWeapon?.update();
		hyperNovaStrike?.update();
		itemTracer?.update();
		shootingRaySplasher?.burstLogic(this);

		if (!weapons.Contains(specialBuster)) {
			specialBuster.update();
		}

		// Charge and release charge logic.
		chargeLogic(shootCharge);
		player.changeWeaponControls();
	}

	// Late updates. Before render.
	public override void postUpdate() {
		base.postUpdate();
		if (!ownedByLocalPlayer) {
			return;
		}
		/*if (!charState.normalCtrl) {
			lastShootPressed = 100;
		}*/
		hyperChargeActive = currentWeapon is HyperCharge;
	}

	public override bool normalCtrl() {
		quickArmorUpgrade();
		fastChipActivation();
		if (grounded) {
			if (legArmor == ArmorId.Max &&
				player.input.isPressed(Control.Dash, player) &&
				player.input.isHeld(Control.Up, player) &&
				canDash() && ctfFlag == null
			) {
				changeState(new UpDash(Control.Dash));
				return true;
			}
			if (legArmor == ArmorId.Light && grounded &&
				player.dashPressed(out string dashControlL) &&
				canDash()
			) {
				changeState(new LightDash(dashControlL), true);
				return true;
			}
		} else if (!grounded) {
			if (legArmor == ArmorId.Max &&
				player.input.isPressed(Control.Dash, player) &&
				player.input.isHeld(Control.Up, player) &&
				canAirDash() && canDash() && ctfFlag == null
			) {
				changeState(new UpDash(Control.Dash));
				return true;
			}
			if (legArmor == ArmorId.Giga && !grounded &&
				player.dashPressed(out string dashControlG) &&
				canAirDash() && canDash()
			) {
				changeState(new GigaAirDash(dashControlG), true);
				return true;
			}
			if (!player.isAI && hasUltimateArmor &&
				player.input.isPressed(Control.Jump, player) &&
				canJump() && !isDashing && canAirDash() && flag == null
			) {
				dashedInAir++;
				changeState(new XHover(), true);
				return true;
			}
		}
		return base.normalCtrl();
	}

	public override bool attackCtrl() {
		if (player.input.isPressed(Control.Special1, player) && helmetArmor == ArmorId.Giga &&
			itemTracer.isOffCooldown()
		) {
			itemTracer.shoot(this, [0, hyperHelmetArmor == ArmorId.Giga ? 1 : 0]);
			itemTracer.triggerCooldown();
		}
		if (stockedSaber && player.input.isPressed(Control.Special1, player)) {
			changeState(new XMaxWaveSaberState(), true);
			return true;
		}
		if (player.input.isPressed(Control.Special1, player) && !hasAnyArmor &&
			stingActiveTime <= 0
		) {
			if (specialButtonMode == 1 && specialSaberCooldown <= 0 && !hasLockingProj()) {
				changeState(new X6SaberState(grounded), true);
				specialSaberCooldown = 60;
				return true;
			} else if (specialButtonMode == 0 && specialBuster.isOffCooldown() && !isCharging()) {
				shoot(0, specialBuster, false);
				return true;
			}
		}
		if (gigaAttackSpecialOption()) {
			return true;
		}
		if (bufferedShotPressed && stockedMaxBusterLv >= 1) {
			shoot(1, specialBuster, false);
			return true;
		}
		if (bufferedShotPressed && stockedBusterLv >= 1) {
			shoot(1, currentWeapon ?? specialBuster, true);
			return true;
		}
		if (shotokanMoves()) {
			return true;
		}
		if (currentWeapon != null && canShoot() && (
				bufferedShotPressed && !isCharging() ||
				currentWeapon.isStream && getChargeLevel() < 2 &&
				player.input.isHeld(Control.Shoot, player)
			)
		) {
			if (currentWeapon.isOffCooldown()) {
				shoot(0);
				return true;
			}
		}
		return base.attackCtrl();
	}

	public bool gigaAttackSpecialOption() {
		Point inputDir = player.input.getInputDir(player);
		int oldSlot, newSlot;
		if (Options.main.gigaCrushSpecial &&
			player.input.isPressed(Control.Special1, player) &&
			player.input.isHeld(Control.Down, player) &&
			weapons.Any(w => w is GigaCrush)
		) {
			oldSlot = weaponSlot;
			newSlot = weapons.FindIndex(w => w is GigaCrush);
			player.changeWeaponSlot(newSlot);
			shoot(getChargeLevel());
			player.changeWeaponSlot(oldSlot);
			return true;
		} else if (Options.main.novaStrikeSpecial &&
			  player.input.isPressed(Control.Special1, player) &&
			  weapons.Any(w => w is HyperNovaStrike) &&
			  !inputDir.isZero()
		  ) {
			oldSlot = weaponSlot;
			newSlot = weapons.FindIndex(w => w is HyperNovaStrike);
			player.changeWeaponSlot(newSlot);
			shoot(getChargeLevel());
			player.changeWeaponSlot(oldSlot);
			return true;
		}
		return false;
	}

	public bool shotokanMoves() {
		bool inputCheckH = false;
		bool inputCheckS = false;
		if (hasHadoukenEquipped()) {
			inputCheckH = player.input.checkHadoken(player, xDir, Control.Shoot);
		}
		if (hasShoryukenEquipped()) {
			inputCheckS = player.input.checkShoryuken(player, xDir, Control.Shoot);
		}
		if (inputCheckH && canUseFgMove() && grounded &&
			player.hadoukenAmmo >= player.fgMoveMaxAmmo &&
			hadoukenCooldownTime == 0
		) {
			if (!player.hasAllItems()) player.currency -= 3;
			player.hadoukenAmmo = 0;
			changeState(new Hadouken(), true);
			return true;
		}
		if (inputCheckS && canUseFgMove() && grounded &&
			player.shoryukenAmmo >= player.fgMoveMaxAmmo &&
			shoryukenCooldownTime == 0
		) {
			if (!player.hasAllItems()) player.currency -= 3;
			player.shoryukenAmmo = 0;
			changeState(new Shoryuken(isUnderwater()), true);
			return true;
		}
		return false;
	}

	// Shoots stuff.
	public void shoot(int chargeLevel) {
		shoot(chargeLevel, currentWeapon ?? specialBuster, false);
	}

	public void shootCharge(int chargeLevel) {
		Weapon targetWeapon = currentWeapon ?? specialBuster;
		if (isSpecialButtonCharge) {
			targetWeapon = specialBuster;
		}
		shoot(chargeLevel, targetWeapon, false);
	}

	public void shoot(int chargeLevel, Weapon weapon, bool busterStock) {
		lastShootPressed = 100;
		// Check if can shoot.
		if (!weapon.canShoot(chargeLevel, this) || weapon.shootCooldown > 0) {
			return;
		}
		// Calls the weapon shoot function.
		bool useCrossShotAnim = false;
		bool isStockActive = busterStock;
		if (chargeLevel >= 3 && armArmor == ArmorId.Giga || busterStock) {
			if (!busterStock) {
				stockedBusterLv = 2;
				isStockActive = true;
			}
			if (!weapon.hasCustomChargeAnim && charState.normalCtrl && charState.attackCtrl && charState is not WallSlide) {
				useCrossShotAnim = true;
			} else {
				chargeLevel = 3;
			}
		}
		if (charState is LadderClimb or WallSlide) {
			useCrossShotAnim = false;
			turnToInput(player.input, player);
		}
		if (!busterStock && chargeLevel >= 3 && hasFullHyperMaxArmor) {
			stockedSaber = true;
		}
		// Changes to shoot animation and gets sound.
		if (!useCrossShotAnim && (chargeLevel < 3 || !weapon.hasCustomChargeAnim)) {
			setShootAnim();
			shootAnimTime = DefaultShootAnimTime;
		}
		string shootSound = weapon.shootSounds[chargeLevel];
		// Shoot.
		if (useCrossShotAnim) {
			changeState(new X2ChargeShot(null, stockedBusterLv), true);
			stopCharge();
			return;
		} else {
			weapon.shoot(this, [chargeLevel, busterStock ? 1 : 0]);
			if (isStockActive && stockedBusterLv > 0) {
				stockedBusterLv--;
			}
		}
		// Sets up global shoot cooldown to the weapon shootCooldown.
		float baseCooldown = weapon.getFireRate(this, chargeLevel, [busterStock ? 1 : 0]);
		if (stockedBusterLv == 0 || busterStock || weapon.fireRate <= 10) {
			weapon.triggerCooldown(baseCooldown);
		} else {
			weapon.triggerCooldown(10);
		}
		if (weapon.switchCooldown < weapon.shootCooldown) {
			shootCooldown = weapon.switchCooldown;
		} else {
			shootCooldown = weapon.shootCooldown;
		}
		// Add ammo.
		weapon.addAmmo(-weapon.getAmmoUsage(this, chargeLevel), player);
		// Play sound if any.
		if (shootSound != "") {
			playSound(shootSound, sendRpc: true);
		}
		// Stop charge if this was a charge shot.
		if (chargeLevel >= 1) {
			stopCharge();
		}
	}

	public void quickArmorUpgrade() {
		if (!player.input.isHeld(Control.Special2, player)) {
			hyperProgress = 0;
			return;
		}
		if (health <= 0 || hasUltimateArmor) {
			hyperProgress = 0;
			return;
		}
		if (fullArmor == ArmorId.Max && !hasFullHyperMaxArmor) {
			if (player.currency < Player.goldenArmorCost || hasAnyHyperArmor) {
				hyperProgress = 0;
				return;
			}
		} else if (player.currency < Player.ultimateArmorCost) {
			hyperProgress = 0;
			return;
		}
		if (charState is not WarpIn && anyFullArmor) {
			hyperProgress += Global.spf;
		}
		if (hyperProgress < 1) {
			return;
		}
		hyperProgress = 0;
		if (fullArmor == ArmorId.Max && !hasFullHyperMaxArmor) {
			player.currency -= Player.goldenArmorCost;
			hyperChestActive = true;
			hyperArmActive = true;
			hyperLegActive = true;
			hyperHelmetActive = true;
			Global.playSound("ching");
			return;
		}
		// Ultimate or Seraph armor.
		player.currency -= Player.ultimateArmorCost;
		hasUltimateArmor = true;
		if (!weapons.Any(w => w is HyperNovaStrike)) {
			weapons.Add(new HyperNovaStrike());
		}
		Global.playSound("chingX4");
		return;
	}

	public void fastChipActivation() {
		if (charState is not Die && fullArmor == ArmorId.Max &&
			!hasFullHyperMaxArmor && !hasUltimateArmor &&
			player.input.isPressed(Control.Special1, player)
		) {
			Point iDir = player.input.getInputDir(player);
			if (iDir.y == 1) {
				fastChipActive(false, false, false, true);
				fastChipMessage("Foot");
			} else if (iDir.y == -1) {
				fastChipActive(true, false, false, false);
				fastChipMessage("Head");
			} else if (iDir.x == -1) {
				fastChipActive(false, false, true, false);
				fastChipMessage("Arm");
			} else if (iDir.x == 1) {
				fastChipActive(false, true, false, false);
				fastChipMessage("Body");
			}
		}
		return;
	}
	public void fastChipMessage(string Armor) {
		Global.level.gameMode.setHUDErrorMessage
		(
			 player, "Equipped " + Armor + " chip.",
			playSound: false, resetCooldown: true
		);
	}

	public void fastChipActive(bool Helmet, bool Chest, bool Arm, bool Leg) {
		hyperHelmetActive = Helmet;
		hyperChestActive = Chest;
		hyperArmActive = Arm;
		hyperLegActive = Leg;
	}

	// Movement related stuff.
	public override float getRunSpeed() {
		if (charState is XHover) {
			return 2 * getRunDebuffs();
		}
		return base.getRunSpeed();
	}

	public override float getDashSpeed() {
		if (flag != null || !isDashing) {
			return getRunSpeed();
		}
		return 3.5f * getRunDebuffs();
	}

	public override void onFlagPickup(Flag flag) {
		if (chargedParasiticBomb != null) {
			chargedParasiticBomb.destroy();
		}
		rshieldActive = false;
		stingActiveTime = 0;
		popAllBubbles();
		base.onFlagPickup(flag);
	}

	public override bool canAirDash() {
		return dashedInAir == 0 || (dashedInAir < 2 && hyperLegArmor == ArmorId.Max);
	}

	// Handles Bubble Splash Charged jump height
	public override float getJumpPower() {
		float jumpModifier = 0;
		jumpModifier += (chargedBubbles.Count / 6.0f) * 50;

		return jumpModifier + base.getJumpPower();
	}


	public override float getGravity() {
		float modifier = 1;
		if (chargedBubbles.Count > 0) {
			if (isUnderwater()) {
				modifier = 1 - (0.01f * chargedBubbles.Count);
			} else {
				modifier = 1 - (0.05f * chargedBubbles.Count);
			}
		}
		return base.getGravity() * modifier;
	}

	// Attack related stuff.
	public void setShootAnim() {
		string shootSprite = getSprite(charState.shootSpriteEx);
		if (!Global.sprites.ContainsKey(shootSprite)) {
			if (grounded) { shootSprite = getSprite("shoot"); } else { shootSprite = getSprite("fall_shoot"); }
		}
		if (shootAnimTime == 0) {
			changeSprite(shootSprite, false);
		} else if (charState is Idle && !charState.inTransition()) {
			frameIndex = 0;
			frameTime = 0;
		}
	}

	public override Point? getNullableShootPos() {
		Point? busterOffsetPos = currentFrame.getBusterOffset();
		if (busterOffsetPos == null) {
			return null;
		}
		Point busterOffset = busterOffsetPos.Value;
		if (armArmor == ArmorId.Max && sprite.needsX3BusterCorrection()) {
			if (busterOffset.x > 0) { busterOffset.x += 4; } else if (busterOffset.x < 0) { busterOffset.x -= 4; }
		}
		busterOffset.x *= xDir;
		if (currentWeapon is RollingShield && charState is Dash) {
			busterOffset.y -= 2;
		}
		return pos.add(busterOffset);
	}

	public override bool canShoot() {
		if (!canShootCharge() || shootCooldown > 0) {
			return false;
		}
		return charState.attackCtrl;
	}

	public override bool canShootCharge() {
		bool hasStockCharge = stockedBusterLv >= 1 && stockedMaxBusterLv >= 1 && stockedSaber;
		if (isInvulnerableAttack() ||
			hasLastingProj() && !hasStockCharge ||
			hasLockingProj() ||
			currentWeapon?.isOffCooldown() != true && !hasStockCharge ||
			linkedTriadThunder != null
		) {
			return false;
		}
		return charState.attackCtrl;
	}

	public override bool canCharge() {
		if (stingActiveTime > 0) {
			return false;
		}
		return base.canCharge() && !isInvulnerableAttack() && !hasLockingProj();
	}

	public override void increaseCharge() {
		if (armArmor == ArmorId.Light) {
			chargeTime += speedMul * 1.5f;
			return;
		}
		chargeTime += speedMul;
	}

	public override bool chargeButtonHeld() {
		if (specialButtonMode == 0 && !hasAnyArmor &&
			player.input.isHeld(Control.Special1, player)
		) {
			isSpecialButtonCharge = true;
			return true;
		}
		if (player.input.isHeld(Control.Shoot, player)) {
			isSpecialButtonCharge = false;
			return true;
		}
		return false;
	}

	public override void onWeaponChange(Weapon oldWeapon, Weapon newWeapon) {
		if (newWeapon is not ChameleonSting &&
			(newWeapon is not HyperCharge || weapons[hyperChargeTarget] is not ChameleonSting)
		) {
			stingActiveTime = 0;
		}
	}

	public override bool canAddAmmo() {
		if (weapons.Count == 0) { return false; }
		bool hasEmptyAmmo = false;
		foreach (Weapon weapon in weapons) {
			if (weapon.canHealAmmo && weapon.ammo < weapon.maxAmmo) {
				return true;
			}
		}
		return hasEmptyAmmo;
	}

	public override void addAmmo(float amount) {
		getRefillTargetWeapon()?.addAmmoHeal(amount);
	}

	public override void addPercentAmmo(float amount) {
		getRefillTargetWeapon()?.addAmmoPercentHeal(amount);
	}

	public Weapon? getRefillTargetWeapon() {
		if (currentWeapon != null && currentWeapon.canHealAmmo && currentWeapon.ammo < currentWeapon.maxAmmo) {
			return currentWeapon;
		}
		foreach (Weapon weapon in weapons) {
			if (weapon is GigaCrush or HyperNovaStrike or HyperCharge && weapon.ammo < weapon.maxAmmo) {
				return weapon;
			}
		}
		Weapon? targetWeapon = null;
		float targetAmmo = Int32.MaxValue;
		foreach (Weapon weapon in weapons) {
			if (!weapon.canHealAmmo) {
				continue;
			}
			if (weapon != currentWeapon &&
				weapon.ammo < weapon.maxAmmo &&
				weapon.ammo < targetAmmo
			) {
				targetWeapon = weapon;
				targetAmmo = targetWeapon.ammo;
			}
		}
		return targetWeapon;
	}

	public void activateMaxBarrier(bool isFlinchOrStun) {
		if (!ownedByLocalPlayer ||
			barrierActiveTime > 0 ||
			barrierCooldown > 0
		) {
			return;
		}
		if (isFlinchOrStun) {
			barrierActiveTime = 90;
		} else {
			barrierActiveTime = 45;
		}
	}

	public override bool canBeDamaged(int damagerAlliance, int? damagerPlayerId, int? projId) {
		bool damaged = base.canBeDamaged(damagerAlliance, damagerPlayerId, projId);

		// Bommerang can go thru invisibility check
		if (player.alliance != damagerAlliance && projId != null && Damager.isBoomerang(projId)) {
			return damaged;
		}
		if (stingActiveTime > 0) {
			return false;
		}
		return damaged;
	}

	public override bool isInvulnerable(bool ignoreRideArmorHide = false, bool factorHyperMode = false) {
		bool invul = base.isInvulnerable(ignoreRideArmorHide, factorHyperMode);
		if (stingActiveTime > 0) {
			return !factorHyperMode;
		}
		return invul;
	}

	public override bool isStealthy(int alliance) {
		return player.alliance != alliance && stingActiveTime > 0;
	}

	public override float onDamage(float fDamage, Player? attacker, Actor? actor, int? projId) {
		if (fDamage > 0 && chestArmor == ArmorId.Max) {
			activateMaxBarrier(
				charState is Hurt or GenericGrabbedState or VileMK2Grabbed or GenericStun
			);
		}
		if (rshieldActive && actor is Projectile { isMelee: false } &&
			!Damager.isArmorPiercing(projId) && !Damager.isDot(projId) 
		) {
			Weapon? rsWp = currentWeapon as RollingShield ?? weapons.FirstOrDefault(
				w => w is RollingShield
			);
			if (rsWp != null && rsWp.ammo >= 0) {
				rsWp.ammo -= MathF.Floor(fDamage * 1.25f);
				if (rsWp.ammo <= 0) { rshieldActive = false; }
				return 0;
			}
			rshieldActive = false;
		}
		return fDamage;
	}

	public bool hasHadoukenEquipped() {
		return !Global.level.is1v1() && fullArmor == ArmorId.Light;
	}

	public bool hasShoryukenEquipped() {
		return !Global.level.is1v1() && fullArmor == ArmorId.Giga;
	}

	public bool hasFgMoveEquipped() {
		return hasHadoukenEquipped() || hasShoryukenEquipped();
	}

	public bool canAffordFgMove() {
		return player.currency >= 3 || player.hasAllItems();
	}

	public bool canUseFgMove() {
		return (
			!isInvulnerableAttack() &&
			stingActiveTime == 0 && canAffordFgMove()
		);
	}

	public bool hasLastingProj() {
		return (
			chargedSpinningBlade?.destroyed == false ||
			chargedFrostShield?.destroyed == false ||
			chargedTornadoFang?.destroyed == false ||
			strikeChainProj?.destroyed == false ||
			shootingRaySplasher != null
		);
	}

	public bool hasLockingProj() {
		return (
			chargedFrostShield?.destroyed == false ||
			chargedTornadoFang?.destroyed == false ||
			chargedSpinningBlade?.destroyed == false ||
			linkedTriadThunder?.destroyed == false ||
			shootingRaySplasher != null
		);
	}

	public void removeLastingProjs() {
		chargedSpinningBlade?.destroySelf();
		chargedSpinningBlade = null;
		chargedFrostShield?.destroySelf();
		chargedFrostShield = null;
		chargedTornadoFang?.destroySelf();
		chargedTornadoFang = null;
		strikeChainProj?.destroySelf();
		strikeChainProj = null;
	}

	public void popAllBubbles() {
		for (int i = chargedBubbles.Count - 1; i >= 0; i--) {
			chargedBubbles[i].destroySelf();
		}
		chargedBubbles.Clear();
	}

	public override int getHitboxMeleeId(Collider hitbox) {
		return (int)(sprite.name switch {
			"mmx_speedburner" => MeleeIds.SpeedBurnerCharged,
			"mmx_shoryuken" => MeleeIds.Shoryuken,
			"mmx_beam_saber" or "mmx_beam_saber_air" => MeleeIds.MaxZSaber,
			"mmx_beam_saber2" => MeleeIds.ZSaber,
			"mmx_beam_saber_air2" => MeleeIds.ZSaberAir,
			"mmx_nova_strike" or "mmx_nova_strike_down" or "mmx_nova_strike_up" => MeleeIds.NovaStrike,
			// Light  Helmet.
			"mmx_jump" or "mmx_jump_shoot" or "mmx_wall_kick" or "mmx_wall_kick_shoot"
			when helmetArmor == ArmorId.Light && stingActiveTime == 0 && invulnTime == 0 => MeleeIds.LightHeadbutt,
			// Light Helmet when it up-dashes.
			"mmx_up_dash" or "mmx_up_dash_shoot"
			when helmetArmor == ArmorId.Light && stingActiveTime == 0 && invulnTime == 0 => MeleeIds.LightHeadbuttEX,
			// Nothing.
			_ => MeleeIds.None
		});
	}

	public override Projectile? getMeleeProjById(int id, Point projPos, bool addToLevel = true) {
		return id switch {
			(int)MeleeIds.SpeedBurnerCharged => new GenericMeleeProj(
				SpeedBurner.netWeapon, projPos, ProjIds.SpeedBurnerCharged, player,
				4, Global.defFlinch, 30, addToLevel: addToLevel
			),
			(int)MeleeIds.LightHeadbutt => new GenericMeleeProj(
				LhHeadbutt.netWeapon, projPos, ProjIds.Headbutt, player,
				2, Global.halfFlinch, 30, addToLevel: addToLevel
			),
			(int)MeleeIds.LightHeadbuttEX => new GenericMeleeProj(
				LhHeadbutt.netWeapon, projPos, ProjIds.Headbutt, player,
				4, Global.defFlinch, 30, addToLevel: addToLevel
			),
			(int)MeleeIds.Shoryuken => new GenericMeleeProj(
				ShoryukenWeapon.netWeapon, projPos, ProjIds.Shoryuken, player,
				Damager.ohkoDamage, Global.defFlinch, 30, addToLevel: addToLevel
			),
			(int)MeleeIds.MaxZSaber => new GenericMeleeProj(
				ZXSaber.netWeapon, projPos, ProjIds.XSaber, player,
				4, Global.defFlinch, 30, addToLevel: addToLevel, isZSaberEffect: true,
				clashTier: ClashTier.Strong
			),
			(int)MeleeIds.ZSaber => new GenericMeleeProj(
				ZXSaber.netWeapon, projPos, ProjIds.X6Saber, player,
				3, 0, 30, addToLevel: addToLevel, isZSaberEffect: true, clashTier: ClashTier.Weak
			),
			(int)MeleeIds.ZSaberAir => new GenericMeleeProj(
				ZXSaber.netWeapon, projPos, ProjIds.X6Saber, player,
				2, 0, 30, addToLevel: addToLevel, isZSaberEffect: true, clashTier: ClashTier.Weak
			),
			(int)MeleeIds.NovaStrike => new GenericMeleeProj(
				HyperNovaStrike.netWeapon, projPos, ProjIds.NovaStrike, player,
				4, Global.defFlinch, 30, addToLevel: addToLevel
			),
			(int)MeleeIds.RollingShield => new RollingShieldProjCharged(
				pos, xDir, this, addToLevel: addToLevel
			),
			_ => null
		};
	}

	// Rolling shield.
	public override Dictionary<int, Func<Projectile>> getGlobalProjs() {
		if (rshieldActive && globalCollider != null) {
			Dictionary<int, Func<Projectile>> retProjs = new() {
				[(int)ProjIds.RollingShieldCharged] = () => {
					return new RollingShieldProjCharged(pos, xDir, this) {
						meleeId = (int)MeleeIds.RollingShield
					};
				}
			};
			return retProjs;
		}
		return base.getGlobalProjs();
	}

	public enum MeleeIds {
		None = -1,
		SpeedBurnerCharged,
		LightHeadbutt,
		LightHeadbuttEX,
		Shoryuken,
		MaxZSaber,
		ZSaber,
		ZSaberAir,
		NovaStrike,
		RollingShield,
	}

	// Other overrides.
	public override void onFlinchOrStun(CharState newState) {
		strikeChainProj?.destroySelf();
		// Remove all linked stuff on stun.
		if (newState is not Hurt hurtState) {
			removeLastingProjs();
		}
		// Reset P-Bomb on flinch.
		else {
			chargedParasiticBomb?.reset(hurtState.isMiniFlinch());
		}
		base.onFlinchOrStun(newState);
	}

	public override bool changeState(CharState newState, bool forceChange = true) {
		bool hasChanged = base.changeState(newState, forceChange);
		if (!hasChanged || !ownedByLocalPlayer) {
			return hasChanged;
		}
		return true;
	}

	public override void getHealthNameOffsets(out bool shieldDrawn, ref float healthPct) {
		shieldDrawn = false;
		if (rideArmor != null) {
			shieldDrawn = true;
			healthPct = rideArmor.health / rideArmor.maxHealth;
		} else if (rshieldActive && currentWeapon != null) {
			shieldDrawn = true;
			healthPct = currentWeapon.ammo / currentWeapon.maxAmmo;
		}
	}

	public override void destroySelf(
		string spriteName = "", string fadeSound = "",
		bool disableRpc = false, bool doRpcEvenIfNotOwned = false,
		bool favorDefenderProjDestroy = false
	) {
		removeLastingProjs();
		chargedParasiticBomb?.destroy();

		for (int i = magnetMines.Count - 1; i >= 0; i--) {
			magnetMines[i].destroySelf();
		}
		magnetMines.Clear();
		for (int i = rayTurrets.Count - 1; i >= 0; i--) {
			rayTurrets[i].destroySelf();
		}
		rayTurrets.Clear();

		base.destroySelf(spriteName, fadeSound, disableRpc, doRpcEvenIfNotOwned, favorDefenderProjDestroy);
	}

	public override string getSprite(string spriteName) {
		return "mmx_" + spriteName;
	}

	public override void render(float x, float y) {
		if (!shouldRender(x, y)) {
			return;
		}
		if (sprite.name == "mmx_frozen") {
			Global.sprites["frozen_block"].draw(
				0, pos.x + x - (xDir * 2), pos.y + y + 1, xDir, 1, null, 1, 1, 1, zIndex + 1
			);
		}
		if (barrierActiveTime > 0) {
			float bAlpha = barrierAnimTime % 4 <= 1 ? 0.5f : 0.25f;
			if (!barrierAnim.isAnimOver()) {
				barrierAnim.drawSimple(
					getCenterPos().addxy(x, y), xDir, zIndex + 10, alpha: barrierAnimTime, actor: this
				);
			} else if (hyperChestArmor == ArmorId.Max) {
				barrierAnimRed.drawSimple(
					getCenterPos().addxy(x, y), xDir, zIndex + 10, alpha: bAlpha, actor: this
				);
			} else {
				barrierAnimBlue.drawSimple(
					getCenterPos().addxy(x, y), xDir, zIndex + 10, alpha: bAlpha, actor: this
				);
			}
		}
		if (getChargeShaders().Count != 0) {
			chargePalleteTime += Global.gameSpeed;
		} else {
			chargePalleteTime = 0;
		}
		float backupAlpha = alpha;
		if (stingActiveTime > 0) {
			if (stingPaletteTime > 6) {
				stingPaletteTime = 0;
				stingPaletteIndex++;
				if (stingPaletteIndex >= 9) {
					stingPaletteIndex = 0;
				}
			} else {
				stingPaletteTime++;
			}
			if (stingPaletteTime % 4 <= 1) {
				alpha *= 0.3f;
			}
		}
		if (hyperChargeActive && currentWeapon?.ammo > 0) {
			drawHyperCharge(x, y);
		} else if (!hyperChargeActive) {
			fullHyperChargeAnimTime = 0;
			hCAnimT1 = 0;
			hCAnimT2 = 0;
			hCAnimT4 = 0;
			hCAnimT5 = 0;
			hCAnimT6 = 0;
			hCAnimT7 = 0;
			hCAnimT8 = 0;
        }
		base.render(x, y);
		alpha = backupAlpha;
	}
	public void drawHyperCharge(float x, float y) {
		var fatCharge = hyperChargePartSprite; //sprite
		var thinCharge = hyperChargePart2Sprite; //sprite

		float baseXDir = (xDir == 1) ? 1 : -1;
		float baseX = getCenterPos().x + x;
		float baseY = getCenterPos().y + y;

		fullHyperChargeAnimTime += Global.speedMul;
		if (fullHyperChargeAnimTime >= 26) {
			hCAnimT1 = 0;
			hCAnimT2 = 0;
			hCAnimT3 = 0;
			hCAnimT4 = 0;
			hCAnimT5 = 0;
			hCAnimT6 = 0;
			hCAnimT7 = 0;
			hCAnimT8 = 0;
			fullHyperChargeAnimTime = 0;
		}

		//1th two diagonals
		if (fullHyperChargeAnimTime > 0 && fullHyperChargeAnimTime < 12) {
			hCAnimT1 += Global.speedMul;
			int frameIndex = (int)((hCAnimT1 / maxHyperChargeAnimTime) * fatCharge.totalFrameNum);
			int offsetIndex = (int)(hCAnimT1 % 12);
			float[] yOffset = { 0, 0, 1, 1, 2, 2, 3, 3, 4, 4, 5, 5 };
			float[] xOffset = { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11 };

			fatCharge.draw(
				frameIndex,
				baseX + (14 * baseXDir) + (xOffset[offsetIndex] * baseXDir),
				baseY - yOffset[offsetIndex] - 7,
				1, 1, null, 1, 1, 1, zIndex + 1
			);
			fatCharge.draw(
				frameIndex,
				baseX - (10 * baseXDir) - (xOffset[offsetIndex] * baseXDir),
				baseY + yOffset[offsetIndex] + 5,
				1, 1, null, 1, 1, 1, zIndex + 1
			);
		}

		//2th two diagonals
		if (fullHyperChargeAnimTime > 2 && fullHyperChargeAnimTime < 14) {
			hCAnimT2 += Global.speedMul;
			int frameIndex2 = (int)((hCAnimT2 / maxHyperChargeAnimTime) * fatCharge.totalFrameNum);
			int offsetIndex2 = (int)(hCAnimT2 % 12);
			float[] yOffset2 = { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11 };
			float[] xOffset2 = { 0, 0, 1, 1, 2, 1, 1, 1, 2, 2, 3, 3 };

			fatCharge.draw(
				frameIndex2,
				baseX - (1 * baseXDir) - (xOffset2[offsetIndex2] * baseXDir),
				baseY - yOffset2[offsetIndex2] - 14,
				1, 1, null, 1, 1, 1, zIndex + 1
			);
			fatCharge.draw(
				frameIndex2,
				baseX + (5 * baseXDir) + (xOffset2[offsetIndex2] * baseXDir),
				baseY + yOffset2[offsetIndex2] + 13,
				1, 1, null, 1, 1, 1, zIndex + 1
			);
		}

		//3th two diagonals
		if (fullHyperChargeAnimTime > 4 && fullHyperChargeAnimTime < 16) {
			hCAnimT3 += Global.speedMul;
			int frameIndex3 = (int)((hCAnimT3 / maxHyperChargeAnimTime) * thinCharge.totalFrameNum);
			int offsetIndex3 = (int)(hCAnimT3 % 12);
			float[] yOffset3 = { 0, 1, 1, 2, 3, 4, 5, 6, 6, 7, 7, 8 };
			float[] xOffset3 = { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 9, 10 };

			thinCharge.draw(
				frameIndex3,
				baseX + (15 * baseXDir) + (xOffset3[offsetIndex3] * baseXDir),
				baseY + yOffset3[offsetIndex3] + 3,
				1, 1, null, 1, 1, 1, zIndex + 1
			);
			thinCharge.draw(
				frameIndex3,
				baseX - (10 * baseXDir) - (xOffset3[offsetIndex3] * baseXDir),
				baseY - yOffset3[offsetIndex3] - 5,
				1, 1, null, 1, 1, 1, zIndex + 1
			);
		}

		//4th two diagonals
		if (fullHyperChargeAnimTime > 6 && fullHyperChargeAnimTime < 18) {
			hCAnimT4 += Global.speedMul;
			int frameIndex4 = (int)((hCAnimT4 / maxHyperChargeAnimTime) * fatCharge.totalFrameNum);
			int offsetIndex4 = (int)(hCAnimT4 % 12);
			float[] yOffset4 = { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11 };
			float[] xOffset4 = { 0, 0, 1, 1, 2, 2, 3, 3, 4, 4, 5, 5 };

			fatCharge.draw(
				frameIndex4,
				baseX + (7 * baseXDir) + (xOffset4[offsetIndex4] * baseXDir),
				baseY - yOffset4[offsetIndex4] - 13,
				1, 1, null, 1, 1, 1, zIndex + 1
			);
			fatCharge.draw(
				frameIndex4,
				baseX - (2 * baseXDir) - (xOffset4[offsetIndex4] * baseXDir),
				baseY + yOffset4[offsetIndex4] + 12,
				1, 1, null, 1, 1, 1, zIndex + 1
			);

		}

		//5th two diagonals
		if (fullHyperChargeAnimTime > 8 && fullHyperChargeAnimTime < 20) {
			hCAnimT5 += Global.speedMul;
			int frameIndex5 = (int)((hCAnimT5 / maxHyperChargeAnimTime) * fatCharge.totalFrameNum);
			int offsetIndex5 = (int)(hCAnimT5 % 12);
			float[] yOffset5 = { 0, 1, 2, 3, 3, 4, 5, 6, 7, 8, 9, 10 };
			float[] xOffset5 = { 0, 1, 2, 3, 3, 4, 5, 6, 7, 8, 9, 10 };

			fatCharge.draw(
				frameIndex5,
				baseX - (6 * baseXDir) - (xOffset5[offsetIndex5] * baseXDir),
				baseY - yOffset5[offsetIndex5] - 9,
				1, 1, null, 1, 1, 1, zIndex + 1
			);
			fatCharge.draw(
				frameIndex5,
				baseX + (10 * baseXDir) + (xOffset5[offsetIndex5] * baseXDir),
				baseY + yOffset5[offsetIndex5] + 8,
				1, 1, null, 1, 1, 1, zIndex + 1
			);
		}

		//6th two diagonals
		if (fullHyperChargeAnimTime > 10 && fullHyperChargeAnimTime < 22) {
			hCAnimT6 += Global.speedMul;
			int frameIndex6 = (int)((hCAnimT6 / maxHyperChargeAnimTime) * fatCharge.totalFrameNum);
			int offsetIndex6 = (int)(hCAnimT6 % 12);
			float[] yOffset6 = { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11 };
			float[] xOffset6 = { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11 };

			fatCharge.draw(
				frameIndex6,
				baseX + (12 * baseXDir) + (xOffset6[offsetIndex6] * baseXDir),
				baseY - yOffset6[offsetIndex6] - 9,
				1, 1, null, 1, 1, 1, zIndex + 1
			);
			fatCharge.draw(
				frameIndex6,
				baseX - (5 * baseXDir) - (xOffset6[offsetIndex6] * baseXDir),
				baseY + yOffset6[offsetIndex6] + 8,
				1, 1, null, 1, 1, 1, zIndex + 1
			);

		}

		//7th two Horizontals
		if (fullHyperChargeAnimTime > 12 && fullHyperChargeAnimTime < 24) {
			hCAnimT7 += Global.speedMul;
			int frameIndex6 = (int)((hCAnimT7 / maxHyperChargeAnimTime) * fatCharge.totalFrameNum);
			int offsetIndex7 = (int)(hCAnimT7 % 12);
			float[] xOffset7 = { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11};

			fatCharge.draw(
				frameIndex6,
				baseX + (16 * baseXDir) + (xOffset7[offsetIndex7] * baseXDir),
				baseY - 1,
				1, 1, null, 1, 1, 1, zIndex + 1
			);
			fatCharge.draw(
				frameIndex6,
				baseX - (11 * baseXDir) - (xOffset7[offsetIndex7] * baseXDir),
				baseY - 1,
				1, 1, null, 1, 1, 1, zIndex + 1
			);
		}

		//8th two verticals
		if (fullHyperChargeAnimTime > 14 && fullHyperChargeAnimTime <= 25) {
			hCAnimT8 += Global.speedMul;
			int frameIndex6 = (int)((hCAnimT8 / maxHyperChargeAnimTime) * fatCharge.totalFrameNum);
			int offsetIndex8 = (int)(hCAnimT8 % 12);
			float[] yOffset8 = { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11 };

			fatCharge.draw(
				frameIndex6,
				baseX + (2 * baseXDir),
				baseY - yOffset8[offsetIndex8] - 16,
				1, 1, null, 1, 1, 1, zIndex + 1
			);
			fatCharge.draw(
				frameIndex6,
				baseX + (4 * baseXDir),
				baseY + yOffset8[offsetIndex8] + 14,
				1, 1, null, 1, 1, 1, zIndex + 1
			);
		}
	}

	public override void chargeGfx() {
		if (ownedByLocalPlayer) {
			chargeEffect.stop();
		}
		if (isCharging()) {
			chargeSound.play();
			int chargeType = 0;
			if (hasFullHyperMaxArmor) {
				chargeType = 3;
			} else if (armArmor == ArmorId.Max) {
				chargeType = 0;
			}
			chargeEffect.update(getChargeLevel(), chargeType);
		}
	}

	public override string getAltSound(string sound, string options = "") {
		int gameSound = options.ToLower() switch {
			"larmor" => (int)legArmor,
			"aarmor" => (int)armArmor,
			"carmor" => (int)chestArmor,
			"harmor" => (int)helmetArmor,
			_ => 0
		};
		string apendix = gameSound switch {
			1 => "x1",
			2 => "x2",
			3 => "x3",
			_ => ""
		};
		if (apendix != "" && Global.soundBuffers.ContainsKey(sound.ToLower() + apendix)) {
			return sound + apendix;
		}
		return sound;
	}

	public override List<ShaderWrapper> getShaders() {
		List<ShaderWrapper> baseShaders = base.getShaders();
		List<ShaderWrapper> shaders = new();
		ShaderWrapper? palette = null;
		int index = currentWeapon?.index ?? 0;

		if (stingActiveTime > 0 && stingPaletteIndex != 0) {
			palette = player.xStingPaletteShader;
			palette.SetUniform("palette", stingPaletteIndex);

			shaders.Add(palette);
			shaders.AddRange(baseShaders);
			return shaders;
		}
		if (index >= (int)WeaponIds.GigaCrush) {
			index = 0;
		}
		if (index == (int)WeaponIds.HyperCharge && ownedByLocalPlayer) {
			index = weapons[player.hyperChargeSlot].index;
		}
		if (hasFullHyperMaxArmor) {
			index = 25;
		}
		if (hasUltimateArmor && index == 0) {
			index = 30;
		}
		palette = player.xPaletteShader;

		palette?.SetUniform("palette", index);

		List<ShaderWrapper?> chargePalletes = getChargeShaders() as List<ShaderWrapper?>;
		if (chargePalletes.Count > 0) {
			if (chargePalletes.Count == 1) {
				chargePalletes.Add(null);
			}
			ShaderWrapper? targetChargePallete = chargePalletes[MathInt.Floor(
				(chargePalleteTime % (chargePalletes.Count * 2)) / 2f
			)];
			if (targetChargePallete != null) {
				palette = targetChargePallete;
			}
		}

		if (charState is SpeedBurnerCharState) {
			palette = player.speedBurnerOrange;
			if (Global.isOnFrameCycle(8)) {
				palette = player.speedBurnerGrey;
			}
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

	public List<ShaderWrapper> getChargeShaders() {
		List<ShaderWrapper> chargePalletes = new();
		ShaderWrapper? defaultChargePallete = null;
		int chargeLevel = getDisplayChargeLevel();
		if (chargeLevel > 0) {
			defaultChargePallete = getDisplayChargeLevel() switch {
				1 => Player.XBlueC,
				2 => Player.XYellowC,
				3 when hasFullHyperMaxArmor => Player.XGreenC,
				3 when armArmor == ArmorId.Max => Player.XOrangeC,
				_ => Player.XPinkC,
			};
			chargePalletes.Add(defaultChargePallete);
		}
		if (stockedMaxBusterLv >= 1) {
			if (defaultChargePallete != Player.XOrangeC) {
				chargePalletes.Add(Player.XOrangeC);
			} else {
				chargePalletes.Add(Player.XPinkC);
			}
		}
		if (stockedBusterLv >= 1) {
			if (!chargePalletes.Contains(Player.XPinkC)) {
				chargePalletes.Add(Player.XPinkC);
			} else if (!chargePalletes.Contains(Player.XOrangeC)) {
				chargePalletes.Add(Player.XOrangeC);
			}
		}
		if (stockedSaber) {
			if (!chargePalletes.Contains(Player.XGreenC)) {
				chargePalletes.Add(Player.XGreenC);
			} else if (!chargePalletes.Contains(Player.XOrangeC)) {
				chargePalletes.Add(Player.XOrangeC);
			}
		}
		if (hyperChargeActive && currentWeapon?.ammo > 0) {
			if (!chargePalletes.Contains(Player.XOrangeC)) {
				chargePalletes.Add(Player.XOrangeC);
			}
			
		}
		return chargePalletes;
	}

	public ushort getArmorByte() {
		int armorByte = (byte)chestArmor;
		armorByte += (byte)armArmor << 4;
		armorByte += (byte)legArmor << 8;
		armorByte += (byte)helmetArmor << 12;

		return (ushort)armorByte;
	}

	public void setArmorByte(int armorByte) {
		int[] values = new int[4];
		for (int i = values.Length - 1; i >= 0; i--) {
			int offF = (i + 1) * 4;
			int offB = i * 4;
			values[i] = ((armorByte >> offF << offF) ^ armorByte) >> offB;
		}
		chestArmor = (ArmorId)values[0];
		armArmor = (ArmorId)values[1];
		legArmor = (ArmorId)values[2];
		helmetArmor = (ArmorId)values[3];
	}

	public static int[] getArmorVals(int armorByte) {
		int[] values = new int[4];
		for (int i = values.Length - 1; i >= 0; i--) {
			int offF = (i + 1) * 4;
			int offB = i * 4;
			values[i] = ((armorByte >> offF << offF) ^ armorByte) >> offB;
		}
		return [
			values[0],
			values[1],
			values[2],
			values[3]
		];
	}

	public override List<byte> getCustomActorNetData() {
		List<byte> customData = base.getCustomActorNetData();

		int weaponIndex = currentWeapon?.index ?? 255;
		byte ammo = (byte)MathF.Ceiling(currentWeapon?.ammo ?? 0);
		if (weaponIndex == (int)WeaponIds.HyperCharge) {
			weaponIndex = weapons[player.hyperChargeSlot].index;
			ammo = (byte)MathF.Ceiling(weapons[player.hyperChargeSlot].ammo);
		}
		customData.Add((byte)weaponIndex);
		customData.Add(ammo);
		customData.AddRange(BitConverter.GetBytes(getArmorByte()));

		// Stocked charge flags.
		customData.Add(Helpers.boolArrayToByte([
			stingActiveTime > 0,
			stockedBusterLv >= 1,
			stockedMaxBusterLv >= 1,
			stockedSaber,
			hyperChargeActive,
			rshieldActive,
		]));

		// Hyper Armor Flags.
		customData.Add(Helpers.boolArrayToByte([
			hyperChestActive,
			hyperArmActive,
			hyperLegActive,
			hyperHelmetActive,
			hasUltimateArmor
		]));

		return customData;
	}

	public override void updateCustomActorNetData(byte[] data) {
		// Update base arguments.
		base.updateCustomActorNetData(data);
		data = data[data[0]..];

		// Per-player data.
		Weapon? targetWeapon = weapons.Find(w => w.index == data[0]);
		if (targetWeapon != null) {
			weaponSlot = weapons.IndexOf(targetWeapon);
			targetWeapon.ammo = data[1];
		}
		setArmorByte(BitConverter.ToUInt16(data[2..4]));

		// Stocked charge and weapon flags.
		bool[] boolData = Helpers.byteToBoolArray(data[4]);
		stingActiveTime = boolData[0] ? 20 : 0;
		stockedBusterLv = boolData[1] ? 1 : 0;
		stockedMaxBusterLv = boolData[2] ? 1 : 0;
		stockedSaber = boolData[3];
		hyperChargeActive = boolData[4];
		rshieldActive = boolData[5];

		// Hyper Armor Flags.
		bool[] armorBoolData = Helpers.byteToBoolArray(data[5]);
		hyperChestActive = armorBoolData[0];
		hyperArmActive = armorBoolData[1];
		hyperLegActive = armorBoolData[2];
		hyperHelmetActive = armorBoolData[3];
		hasUltimateArmor = armorBoolData[4];
	}

	public override void aiAttack(Actor? target) {
		Helpers.decrementTime(ref jumpTimeAI);
		float enemyDist = 300;
		float enemyDistY = 30;
		if (target != null) {
			enemyDist = MathF.Abs(target.pos.x - pos.x);
			enemyDistY = MathF.Abs(target.pos.y - pos.y);
		}
		int novaStrikeSlot = weapons.FindIndex(w => w is HyperNovaStrike);
		int gCrushSlot = weapons.FindIndex(w => w is GigaCrush);
		int hyperbuster = weapons.FindIndex(w => w is HyperCharge);
		bool isTargetClose = enemyDist <= 40;
		bool isTargetInAir = enemyDistY >= 20;
		bool isFacingTarget = (pos.x < target?.pos.x && xDir == 1) || (pos.x >= target?.pos.x && xDir == -1);
		int Xattack = Helpers.randomRange(1, 7);
		if (charState.normalCtrl) {
			player.press(Control.Shoot);
		}
		if (isTargetInAir) {
			doJumpAI();
		}
		if (stockedSaber && charState.attackCtrl && isFacingTarget) {
			stockedSaber = false;
			changeState(new XMaxWaveSaberState(), true);
			return;
		}
		if (getChargeLevel() >= 3 && isFacingTarget) {
			player.release(Control.Shoot);
		}
		if (currentWeapon?.ammo <= 0) {
			player.changeWeaponSlot(getRandomWeaponIndex());
		}
		if (canShoot() && canChangeWeapons() && charState is not LadderClimb && currentWeapon != null && aiAttackCooldown <= 0) {
			switch (Xattack) {
				case 1 when target is MegamanX or Axl or Vile or NeoSigma && hasHadoukenEquipped() && canUseFgMove() &&
					isTargetClose && player.hadoukenAmmo >= player.fgMoveMaxAmmo && hadoukenCooldownTime == 0:
					player.currency -= 3;
					player.hadoukenAmmo = 0;
					hadoukenCooldownTime = maxHadoukenCooldownTime;
					changeState(new Hadouken(), true);
					break;
				case 2 when isTargetInAir && isTargetClose && hasShoryukenEquipped() && canUseFgMove() &&
					player.shoryukenAmmo >= player.fgMoveMaxAmmo && shoryukenCooldownTime == 0:
					player.currency -= 3;
					player.shoryukenAmmo = 0;
					shoryukenCooldownTime = maxShoryukenCooldownTime;
					changeState(new Shoryuken(isUnderwater()), true);
					break;
				case 3 when !hasAnyArmor && specialSaberCooldown <= 0 && isTargetClose:
					specialSaberCooldown = 60;
					changeState(new X6SaberState(grounded), true);
					break;
				case 4 when hyperNovaStrike?.ammo >= hyperNovaStrike?.getAmmoUsage(0) &&
					isFacingTarget && hasUltimateArmor:
					player.changeWeaponSlot(novaStrikeSlot);
					player.press(Control.Shoot);
					player.release(Control.Shoot);
					break;
				case 5 when gigaCrush?.ammo >= gigaCrush?.getAmmoUsage(0) &&
				 	isFacingTarget && player.hasBodyArmor(2):
					player.changeWeaponSlot(gCrushSlot);
					player.press(Control.Shoot);
					player.release(Control.Shoot);
					break;
				case 6 when hyperBuster?.ammo >= hyperBuster?.getAmmoUsage(0) &&
					isFacingTarget && armArmor == ArmorId.Max:
					player.changeWeaponSlot(hyperbuster);
					player.press(Control.Shoot);
					player.release(Control.Shoot);
					break;
				case 7 when (
					stockedBusterLv >= 1 || stockedMaxBusterLv >= 1 || stockedSaber
				) && isFacingTarget:
					player.press(Control.Shoot);
					player.release(Control.Shoot);
					break;
				default:
					player.press(Control.Shoot);
					break;
			}
			aiAttackCooldown = 10;
		}
		base.aiAttack(target);
	}
	public override void aiDodge(Actor? target) {
		
		base.aiDodge(target);
	}

	public override void aiUpdate(Actor? target) {
		if (!player.isMainPlayer && !Global.level.is1v1()) {
			if (player.aiArmorUpgradeIndex < player.aiArmorUpgradeOrder.Count) {
				var upgradeNumber = player.aiArmorUpgradeOrder[player.aiArmorUpgradeIndex];
				if (upgradeNumber == 0 && player.currency >= MegamanX.bootsArmorCost) {
					UpgradeArmorMenu.upgradeBootsArmor(player, player.aiArmorPath);
					player.aiArmorUpgradeIndex++;
				} else if (upgradeNumber == 1 && player.currency >= MegamanX.chestArmorCost) {
					UpgradeArmorMenu.upgradeBodyArmor(player, player.aiArmorPath);
					player.aiArmorUpgradeIndex++;
				} else if (upgradeNumber == 2 && player.currency >= MegamanX.headArmorCost) {
					UpgradeArmorMenu.upgradeHelmetArmor(player, player.aiArmorPath);
					player.aiArmorUpgradeIndex++;
				} else if (upgradeNumber == 3 && player.currency >= MegamanX.armArmorCost) {
					UpgradeArmorMenu.upgradeArmArmor(player, player.aiArmorPath);
					player.aiArmorUpgradeIndex++;
				}
			}
			if (health >= maxHealth) {
				if (!hasUltimateArmor && player.currency >= Player.ultimateArmorCost) {
					player.currency -= Player.ultimateArmorCost;
					hasUltimateArmor = true;
					if (!weapons.Any(w => w is HyperNovaStrike)) {
						weapons.Add(new HyperNovaStrike());
					}
				}
				if (fullArmor == ArmorId.Max && !hasFullHyperMaxArmor &&
					player.currency >= Player.goldenArmorCost
				) {
					player.currency -= Player.goldenArmorCost;
					hyperChestActive = true;
					hyperArmActive = true;
					hyperLegActive = true;
					hyperHelmetActive = true;
				}
			}
		}
		base.aiUpdate(target);
	}
	public void doJumpAI(float jumpTimeAI = 0.75f) {
		if (jumpTimeAI > 0) {
			player.press(Control.Jump);
		}
	}
	
}
