using System;
using System.Collections.Generic;
using System.Linq;

namespace MMXOnline;

public partial class KaiserSigma : Character {
	public bool isVirus;
	public bool winTauntOnce;
	public float missileCooldown;
	public Anim exhaustL;
	public Anim exhaustR;
	public float hoverCooldown;
	public float jumpCooldown;
	public float maxJumpCooldown = 20;
	public float[] mineCooldown = [0, 0];
	public int[] mineMod = [0, 0];

	public KaiserSigmaFlyWeapon hoverWp = new();

	public string lastSprite = "";
	public int lastFrameIndex;
	public int lastXDir = 1;

	public bool showExhaust;
	public int exaustDir;

	public int beamState;
	public float beamCooldown;
	public float beamPartTime;
	public bool isUpBeam;
	public KaiserSigmaBeamProj? beamProj;
	public SoundWrapper? beamChargeSound;
	public SoundWrapper? beamSound;

	public KaiserSigma(
		Player player, float x, float y, int xDir, bool isVisible,
		ushort? netId, bool ownedByLocalPlayer, bool isWarpIn = false,
		bool isRevive = false, int? heartTanks = null, bool isATrans = false
	) : base(
		player, x, y, xDir, isVisible, netId, ownedByLocalPlayer, isWarpIn, heartTanks, isATrans
	) { 
		charId = CharIds.KaiserSigma;
		exhaustL = new Anim(
			pos, "kaisersigma_exhaust", xDir,
			null, false, sendRpc: true
		) {
			visible = false
		};
		exhaustR = new Anim(
			pos, "kaisersigma_exhaust", xDir,
			null, false, sendRpc: true
		) {
			visible = false
		};
		maxHealth = getMaxHealth();
		if (!ownedByLocalPlayer || !isRevive) {
			health = maxHealth;
		}
		if (!ownedByLocalPlayer) {
			visible = true;
		} else {
			if (isRevive) {
				useGravity = false;
				changeSprite("kaisersigma_enter", true);
				changeState(new KaiserSigmaRevive(player.explodeDieEffect), true);
			} else {
				visible = true;
				changeSprite("kaisersigma_idle", true);
				changeState(new KaiserSigmaIdleState(), true);
			}
		}
		grounded = true;
		altSoundId = AltSoundIds.X3;
	}

	public override CharState getIdleState() => getKState(new KaiserSigmaIdleState());
	public override CharState getRunState(bool skipInto = false) => getKState(new KaiserSigmaWalkState());
	public override CharState getJumpState() => getKState(new KaiserSigmaJumpState());
	public override CharState getAirJumpState() => getKState(new KaiserSigmaJumpState());
	public override CharState getFallState() => getKState(new KaiserSigmaFallState());
	public override CharState getTauntState() => getKState(new KaiserSigmaTauntState());
	public CharState getKState(CharState newState) => isVirus ? new KaiserVirusState() : newState;

	public override int getMaxHealth() {
		if (isATrans) {
			return base.getMaxHealth();
		}
		return MathInt.Ceiling(Player.getModifiedHealth(32) * Player.getHpMod());
	}

	public override void preUpdate() {
		base.preUpdate();

		Helpers.decrementFrames(ref missileCooldown);
		Helpers.decrementFrames(ref hoverCooldown);
		Helpers.decrementFrames(ref jumpCooldown);
		maxJumpCooldown = 20;
		Helpers.decrementFrames(ref mineCooldown[0]);
		Helpers.decrementFrames(ref mineCooldown[1]);

		if (charState is not KaiserSigmaHoverState && hoverCooldown == 0) {
			hoverWp.addAmmo(2 * speedMul, player);
		}
	}

	public override void update() {
		base.update();

		if (charState is not Die) {
			lastSprite = sprite.name;
			lastFrameIndex = frameIndex;
			lastXDir = xDir;
		}

		if (ownedByLocalPlayer) {
			showExhaust = false;
			if (charState is KaiserSigmaBaseState ksState) {
				showExhaust = ksState.showExhaust;
				exaustDir = ksState.exhaustMoveDir;
			}
			beamCode();
		}

		if (showExhaust) {
			exhaustL.visible = true;
			exhaustR.visible = true;
			exhaustL.changePos(getFirstPOIOrDefault("exhaustL"));
			exhaustR.changePos(getFirstPOIOrDefault("exhaustR"));
			if (exaustDir != 0) {
				exhaustL.changeSpriteIfDifferent("kaisersigma_exhaust2", true);
				exhaustR.changeSpriteIfDifferent("kaisersigma_exhaust2", true);
				exhaustL.xDir = -exaustDir;
				exhaustR.xDir = -exaustDir;
			} else {
				exhaustL.changeSpriteIfDifferent("kaisersigma_exhaust", true);
				exhaustR.changeSpriteIfDifferent("kaisersigma_exhaust", true);
			}
		} else {
			exhaustL.visible = false;
			exhaustR.visible = false;
		}

		if (!ownedByLocalPlayer) {
			return;
		}

		if (weapons.Count > 0 && player.input.isHeld(Control.Down, player)) {
			player.changeWeaponControls();
		}

		if (isVirus) {
			checkLadderDown = true;
		}

		if (Global.level.gameMode.isOver && Global.level.gameMode.playerWon(player)) {
			if (!winTauntOnce && charState is KaiserSigmaIdleState) {
				winTauntOnce = true;
				changeState(new KaiserSigmaTauntState(), true);
			}
		}
	}

	public override bool normalCtrl() {
		if (isVirus) {
			return false;
		}
		// Hover
		if (!grounded && canJump() && player.input.isPressed(Control.Up, player)) {
			if (hoverCooldown == 0 && hoverWp.ammo > 0) {
				changeState(new KaiserSigmaHoverState(), true);
				return true;
			}
		}
		// Virus form.
		if (canMove() && player.input.isPressed(Control.Dash, player)) {
			if (UpgradeMenu.subtankDelay > 0) {
				Global.level.gameMode.setHUDErrorMessage(player, "Cannot become Virus in battle");
			} else {
				isVirus = true;
				changeState(new KaiserVirusState(), true);
			}
			return true;
		}
		return base.normalCtrl();
	}

	public override bool attackCtrl() {
		if (isVirus) {
			return false;
		}
		if (charState is not KaiserSigmaBaseState kaiserState) {
			return false;
		}
		if (kaiserState.canShootBallistics) {
			ballisticAttackLogic();
			if (beamState == 0 && beamCooldown <= 0 && player.input.isPressed(Control.Shoot, player)) {
				beamState = 1;
				isUpBeam = !player.input.isHeld(Control.Down, player);
			}
		}
		return false;
	}

	public override float getRunSpeed() {
		return getRunDebuffs();
	}

	public override float getJumpPower() {
		return 4 * 60 * getJumpModifier();
	}

	public override bool canDash() => false;
	public override bool canCrouch() => false;
	public override bool canUseLadder() => false;
	public override bool canJump() => base.canJump() && (!grounded || jumpCooldown <= 0);


	public override void landingCode(bool useSound = true) {
		if (useSound) {
			playSound("crashX3", sendRpc: true);
		}
		jumpCooldown = maxJumpCooldown;
		shakeCamera(sendRpc: true);
		base.landingCode(false);
	}

	public override Collider? getGlobalCollider() {
		if (isVirus) {
			if (sprite.name == "kaisersigma_virus_return") {
				return null;
			}
			Rect rect2 = new Rect(0, 0, 20, 32);
			return new Collider(
				rect2.getPoints(), false, this, false, false,
				HitboxFlag.Hurtbox, new Point(0, 0)
			);
		} else {
			Rect rect2 = new Rect(0, 0, 60, 110);
			return new Collider(
				rect2.getPoints(), false, this, false, false,
				HitboxFlag.None, new Point(0, 0)
			);
		}
	}

	public override bool canEnterRideArmor() {
		if (rideArmor != null || rideChaser != null) {
			return false;
		}
		if (isVirus && deltaPos.y > 1.5f) {
			return true;
		}
		return false;
	}


	public static bool canKaiserSpawn(Character character, out Point spawnPos) {
		// Get ground snapping pos
		Point groundPos;
		Point? groundHit = character.getGroundHit(Global.halfScreenH);
		if (groundHit != null) {
			groundPos = groundHit.Value;
		} else {
			spawnPos = Point.zero;
			return false;
		}

		// Check if ample space to revive in
		int w = 60;
		int h = 110;
		Rect rect = new Rect(
			new Point(groundPos.x - w / 2, groundPos.y - h),
			new Point(groundPos.x + w / 2, groundPos.y - 1)
		);
		//DrawWrappers.DrawRect(
		//	rect.x1, rect.y1, rect.x2, rect.y2, true,
		//	new Color(255, 0, 0, 64), 1, ZIndex.HUD
		//);

		List<CollideData>? hits = null;
		hits = Global.level.checkCollisionsShape(rect.getShape(), null);
		if (hits.Any(h => h.gameObject is Wall)) {
			List<Point> hitPoints = new List<Point>();
			foreach (CollideData hit in hits) {
				if (hit?.hitData?.hitPoints == null) continue;
				hitPoints.AddRange(hit.hitData.hitPoints.Where(p => p.y > character.pos.y - 30));
			}
			if (hitPoints.Count > 0) {
				Point bestHitPoint = hitPoints.OrderBy(p => p.y).First();
				float savedH = rect.h();
				rect.y2 = bestHitPoint.y - 1;
				rect.y1 = rect.y2 - savedH;
				groundPos.y = bestHitPoint.y;
			}

			//DrawWrappers.DrawRect(
			// rect.x1, rect.y1, rect.x2, rect.y2,
			// true, new Color(0, 0, 255, 64), 1, ZIndex.HUD
			//);
		}

		hits = Global.level.checkCollisionsShape(rect.getShape(), null);
		if (hits.Any(h => h.gameObject is Wall)) {
			spawnPos = Point.zero;
			return false;
		}

		spawnPos = groundPos;
		return true;
	}

	public override void destroySelf(
		string spriteName = "", string fadeSound = "",
		bool rpc = false, bool doRpcEvenIfNotOwned = false,
		bool favorDefenderProjDestroy = false
	) {
		base.destroySelf(spriteName, fadeSound, rpc, doRpcEvenIfNotOwned);

		exhaustL?.destroySelf();
		exhaustR?.destroySelf();
	}

	public override float getLabelOffY() {
		if (isVirus) {
			return 60;
		}
		return 125;
	}

	public override Weapon? getHudWeapon() => hoverWp;

	public override void render(float x, float y) {
		if (visible) {
			Point? busterPos = getFirstPOI("buster");
			if (busterPos != null) {
				busterPos = busterPos.Value.round();
				string busterSprite = isUpBeam switch {
					true => "kaisersigma_buster_up",
					false => "kaisersigma_buster_down"
				};
				Global.sprites[busterSprite].draw(
					0, busterPos.Value.x + x, busterPos.Value.y + y,
					xDir, 1, null, alpha, 1, 1, zIndex, useFrameOffsets: true
				);
			}
			string kaiserBodySprite = sprite.name + "_body";
			if (Global.sprites.ContainsKey(kaiserBodySprite)) {
				Global.sprites[kaiserBodySprite].draw(
					frameIndex, pos.x + x, pos.y + y,
					xDir, 1, null, alpha, 1, 1, zIndex, useFrameOffsets: true
				);
			}
		}
		base.render(x, y);
	}

	public override Point getCenterPos() {
		if (sprite.name.StartsWith("kaisersigma_virus")) {
			return pos.addxy(0, -16);
		} else {
			return pos.addxy(0, -60);
		}
	}

	public override Point getAimCenterPos() {
		if (isVirus) {
			return pos.addxy(13 * xDir, -95);
		}
		return getCenterPos();
	}

	public override string getSprite(string spriteName) {
		return "kaisersigma_" + spriteName;
	}

	// Melee IDs for attacks.
	public enum MeleeIds {
		None = -1,
		Suit,
		Stomp,
	}

	// This can run on both owners and non-owners. So data used must be in sync.
	public override int getHitboxMeleeId(Collider hitbox) {
		if (hitbox.name == "body") {
			return (int)MeleeIds.Suit;
		}
		if (sprite.name == "kaisersigma_fall") {
			return (int)MeleeIds.Stomp;
		}
		return (int)MeleeIds.None;
	}

	// This can be called from a RPC, so make sure there is no character conditionals here.
	public override Projectile? getMeleeProjById(int id, Point pos, bool addToLevel = true) {
		return (MeleeIds)id switch {
			MeleeIds.Suit => new GenericMeleeProj(
				new Weapon(), pos, ProjIds.Sigma3KaiserSuit, player,
				damage: 0, flinch: 0, hitCooldown: 60, isShield: true,
				addToLevel: addToLevel
			) {
				lowPiority = true
			},
			MeleeIds.Stomp => new GenericMeleeProj(
				new KaiserStompWeapon(player), pos, ProjIds.Sigma3KaiserStomp, player,
				damage: 12, flinch: Global.defFlinch, hitCooldown: 60,
				addToLevel: addToLevel
			),
			_ => null
		};
	}

	public override void updateProjFromHitbox(Projectile proj) {
		if (proj.projId == (int)ProjIds.Sigma3KaiserStomp) {
			proj.damager.damage = getKaiserStompDamage();
		}
	}

	public float getKaiserStompDamage() {
		if (deltaPos.y >= 5) {
			return 12;
		}
		if (deltaPos.y >= 3.5) {
			return 9;
		}
		if (deltaPos.y >= 2.5) {
			return 6;
		}
		return 3;
	}

	public override bool canPickupFlag() {
		return false;
	}

	public override bool canKeepFlag() {
		return false;
	}

	public void beamCode() {
		if (beamState == 0) {
			Helpers.decrementFrames(ref beamCooldown);
			return;
		}
		if (beamState == 3 || !alive || beamProj?.destroyed == true) {
			beamProj?.destroySelf();
			beamProj = null;
			if (beamChargeSound?.deleted == false) {
				beamChargeSound.sound.Stop();
				beamChargeSound = null;
			}
			if (beamSound?.deleted == false) {
				beamSound?.sound.Stop();
				beamSound = null;
			}
			isUpBeam = true;
			beamState = 0;
			chargeTime = 0;
			beamCooldown = 30;
			beamPartTime = 0;
			return;
		}
		if (beamState == 2) {
			return;
		}
		if (chargeTime == 0) {
			beamChargeSound = playSound("kaiserSigmaCharge", sendRpc: true);
		}
		chargeTime += Global.speedMul;
		string poiName = isUpBeam ? "laserU" :"laserD";
		Point shootPos = getFirstPOIOrDefault(poiName);

		beamPartTime += Global.speedMul;
		if (beamPartTime >= 2) {
			beamPartTime = 0;
			int partSpawnAngle = Helpers.randomRange(0, 360);
			float spawnRadius = 20;
			float spawnSpeed = 150;
			Point partSpawnPos = shootPos.addxy(
				Helpers.cosd(partSpawnAngle) * spawnRadius, Helpers.sind(partSpawnAngle) * spawnRadius
			);
			Point partVel = partSpawnPos.directionToNorm(shootPos).times(spawnSpeed);
			new Anim(partSpawnPos, "kaisersigma_charge",
				1, player.getNextActorNetId(), false, sendRpc: true
			) {
				vel = partVel,
				ttl = ((spawnRadius - 2) / spawnSpeed),
			};
		}

		if (chargeTime >= 60) {
			beamState = 2;
			beamProj = new KaiserSigmaBeamProj(
				shootPos, xDir, isUpBeam, this,
				player.getNextActorNetId(), sendRpc: true
			);
			beamSound = playSound("kaiserSigmaBeam", sendRpc: true);
		}
	}

	public void ballisticAttackLogic() {
		bool weaponL = player.input.isPressed(Control.WeaponLeft, player);
		bool weaponR = player.input.isPressed(Control.WeaponRight, player);
		if (player.input.isPressed(Control.Special1, player)) {
			if (missileCooldown == 0) {
				missileCooldown = 60;
				Point posL = getFirstPOIOrDefault("missileL");
				Point posR = getFirstPOIOrDefault("missileR");

				Global.level.delayedActions.Add(
					new DelayedAction(() => {
						new KaiserSigmaMissileProj(
						posL.addxy(-8 * xDir, 0),
						1, this, player, player.getNextActorNetId(),
						rpc: true
					);
					},
					0f
				));
				Global.level.delayedActions.Add(
					new DelayedAction(() => {
						new KaiserSigmaMissileProj(
						posL, 1, this, player, player.getNextActorNetId(),
						rpc: true
					);
					},
					0.15f
				));
				Global.level.delayedActions.Add(new DelayedAction(() => {
					new KaiserSigmaMissileProj(
					posR, 1, this, player, player.getNextActorNetId(),
					rpc: true
				);
				},
					0.3f
				));
				Global.level.delayedActions.Add(
					new DelayedAction(() => {
						new KaiserSigmaMissileProj(
						posR.addxy(8 * xDir, 0),
						1, this, player, player.getNextActorNetId(),
						rpc: true
					);
					},
					0.45f
				));
			}
		}
		if (weaponL || weaponR) {
			if ((weaponR && xDir == 1) || (weaponL && xDir == -1)) {
				int tm = xDir == 1 ? 0 : 1;
				if (mineCooldown[tm] == 0) {
					mineCooldown[tm] = 60;
					if (mineMod[tm] % 2 == 0) 
						new KaiserSigmaMineProj(
							getFirstPOIOrDefault("mineR1"), xDir,
							0, this, player.getNextActorNetId(), sendRpc: true
						);
					else 
						new KaiserSigmaMineProj(
							getFirstPOIOrDefault("mineR2"), xDir,
							1, this, player.getNextActorNetId(), sendRpc: true
						);
					mineMod[tm]++;
				}
			}
			if ((weaponR && xDir == -1) || (weaponL && xDir == 1)) {
				int tm = xDir == 1 ? 1 : 0;
				if (mineCooldown[tm] == 0) {
					mineCooldown[tm] = 60;
					if (mineMod[tm] % 2 == 0) 
						new KaiserSigmaMineProj(
							getFirstPOIOrDefault("mineL1"), -xDir,
							0, this, player.getNextActorNetId(), sendRpc: true
						);
					else 
						new KaiserSigmaMineProj(
							getFirstPOIOrDefault("mineL2"), -xDir,
							1, this, player.getNextActorNetId(), sendRpc: true
						);
					mineMod[tm]++;
				}
			}
		}
	}

	public override List<byte> getCustomActorNetData() {
		List<byte> customData = base.getCustomActorNetData();
		customData.Add(Helpers.boolArrayToByte([
			showExhaust,
			exaustDir != 0,
			exaustDir == 1
		]));

		return customData;
	}

	public override void updateCustomActorNetData(byte[] data) {
		// Update base arguments.
		base.updateCustomActorNetData(data);
		data = data[data[0]..];
		if (data.Length == 0) {
			return;
		}

		// Per-player data.
		bool[] flags = Helpers.byteToBoolArray(data[0]);

		showExhaust = flags[0];
		if (flags[1]) {
			exaustDir = flags[2] ? 1 : -1;
		} else {
			exaustDir = 0;
		}
	}

	public override (float, float) getTerrainColliderSize() {
		if (isVirus) {
			return getGlobalColliderSize();
		}
		return (46, 78 - 16);
	}

	public override Point getCamCenterPos() {
		if (rideArmor != null) {
			return base.getCamCenterPos();
		}
		if (isVirus) {
			return pos.round().addxy(camOffsetX, -12);
		}
		return pos.round().addxy(camOffsetX, -55);
	}

	public override bool isNonDamageStatusImmune() {
		return true;
	}

	public override bool isPushImmune() {
		return !isVirus;
	}

	public override (string, int) getBaseHpSprite() {
		return ("hud_health_base", 4);
	}

	public override bool onDeath(Player? killer, Actor? damager, Character? enemyChar) {
		player.lastDeathWasSigmaHyper = true;

		visible = false;
		string deathSprite = "";
		if (lastSprite.StartsWith("kaisersigma_virus")) {
			deathSprite = lastSprite;
			Point explodeCenterPos = pos.addxy(0, -16);
			ExplodeDieEffect ede = new(
				player, explodeCenterPos, explodeCenterPos,
				"empty", 1, zIndex, false, 16, 3, false, false
			);
			Global.level.addEffect(ede);
		} else {
			deathSprite = lastSprite + "_body";
			if (!Global.sprites.ContainsKey(deathSprite)) {
				deathSprite = "kaisersigma_idle";
			}
			Point explodeCenterPos = pos.addxy(0, -55);
			ExplodeDieEffect ede = new(
				player, explodeCenterPos, explodeCenterPos, "empty",
				1, zIndex, false, 60, 3, false, false
			);
			Global.level.addEffect(ede);

			Anim headAnim = new Anim(
				pos, lastSprite, 1,
				player.getNextActorNetId(), true, sendRpc: true
			);
			headAnim.ttl = 3;
			headAnim.blink = true;
			headAnim.setFrameIndexSafe(lastFrameIndex);
			headAnim.xDir = lastXDir;
			headAnim.frameSpeed = 0;
		}

		Anim anim = new Anim(
			pos, deathSprite, 1, player.getNextActorNetId(),
			true, sendRpc: true, zIndex: ZIndex.Background + 1000
		);
		anim.ttl = 3;
		anim.blink = true;
		anim.setFrameIndexSafe(lastFrameIndex);
		anim.xDir = lastXDir;
		anim.frameSpeed = 0;

		return base.onDeath(killer, damager, enemyChar);
	}
}

public class KaiserSigmaFlyWeapon : Weapon {
	public KaiserSigmaFlyWeapon() : base() {
		weaponBarBaseIndex = 66;
		weaponBarIndex = 40;

		allowSmallBar = false;
		drawRoundedDown = true;

		ammo = 480;
		maxAmmo = 480;
		ammoDisplayScale = 17;
	}
}
