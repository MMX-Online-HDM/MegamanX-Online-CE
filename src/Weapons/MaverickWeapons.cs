using System;

namespace MMXOnline;

public class MaverickWeapon : Weapon {
	public Player? player;
	public MaverickModeId controlMode;
	public MaverickModeId trueControlMode;

	public bool isMenuOpened;
	public float cooldown;
	public bool summonedOnce;
	public float lastHealth;
	public const float summonerCooldown = 2;
	public const float tagTeamCooldown = 4;
	public const float strikerCooldown = 4;
	public SavedMaverickData? smd;
	protected Maverick? _maverick;
	public Maverick? maverick {
		get {
			if (_maverick != null && _maverick.destroyed) {
				if (_maverick.controlMode == MaverickModeId.Striker) {
					cooldown = strikerCooldown;
				}
				lastHealth = _maverick.health;
				if (_maverick.health <= 0) smd = null;
				else smd = new SavedMaverickData(_maverick);
				_maverick = null;
			}
			return _maverick;
		}
		set {
			_maverick = value;
		}
	}
	public int selCommandIndex = 2;
	public int selCommandIndexX = 1;
	public const int maxCommandIndex = 4;
	public float currencyHUDAnimTime;
	public const float currencyHUDMaxAnimTime = 0.75f;
	public float currencyGainCooldown;
	public float currencyGainMaxCooldown {
		get {
			return 10 + player?.currency ?? 0;
		}
	}

	public bool isMoth;

	public MaverickWeapon(Player? player, int controlMode) {
		trueControlMode = (MaverickModeId)controlMode;
		this.controlMode = trueControlMode;
		lastHealth = player?.getMaverickMaxHp(this.controlMode) ?? 32;
		this.player = player;

		drawAmmo = false;
	}

	public override void update() {
		base.update();
		Helpers.decrementTime(ref cooldown);

		if (player != null && !summonedOnce && player.character != null) {
			if (currencyGainCooldown < currencyGainMaxCooldown) {
				currencyGainCooldown += Global.spf;
				if (currencyGainCooldown >= currencyGainMaxCooldown) {
					currencyGainCooldown = 0;
					currencyHUDAnimTime = Global.spf;
					if (Global.level.isHyperMatch()) {
						player.currency += 5 + Global.level.server.customMatchSettings.currencyGain;
					} else if (Global.level?.server?.customMatchSettings != null) {
						player.currency += Global.level.server.customMatchSettings.currencyGain;
					} else {
						player.currency++;
					}
				}
			}
		}

		if (currencyHUDAnimTime > 0) {
			currencyHUDAnimTime += Global.spf;
			if (currencyHUDAnimTime > currencyHUDMaxAnimTime) {
				currencyHUDAnimTime = 0;
			}
		}
	}

	public virtual Maverick summonMV(
		Actor owner, Point pos, int xDir, ushort? netId,
		Player? altPlayer = null, bool sendRpc = false,
		MaverickState? overrideState = null, bool addToLevel = true,
		byte[]? extraArgs = null
	) {
		// By default returns nothing.
		throw new Exception("Error summoning maverick on maverick weapon " + GetType().Name);
	}

	public Maverick summon(Character chara, Point destPos, int xDir, bool isMothHatch = false) {
		maverick = summonMV(
			chara, destPos, xDir, chara.player.getNextActorNetId(),
			player, true, extraArgs: [(byte)(isMothHatch ? 1 : 0)]
		);
		maverick.ownerChar = chara;
		maverick.controlMode = controlMode;
		maverick.trueControlMode = trueControlMode;
		maverick.rootWeapon = this;
		maverick.maxHealth = chara.player.getMaverickMaxHp(controlMode);
		maverick.health = maverick.maxHealth;

		if (summonedOnce) {
			maverick.setHealth(lastHealth);
		} else {
			lastHealth = maverick.maxHealth;
		}
		smd?.applySavedMaverickData(maverick, controlMode == MaverickModeId.Puppeteer);
		if (controlMode == MaverickModeId.Striker) {
			maverick.ammo = maverick.maxAmmo;
		}
		summonedOnce = true;
		return maverick;
	}

	public bool canUseSubtank(SubTank subtank) {
		return maverick != null && maverick.health < maverick.maxHealth;
	}

	public bool canIssueOrders() {
		return controlMode is MaverickModeId.Summoner or MaverickModeId.Puppeteer;
	}

	public bool canIssueAttack() {
		return controlMode is MaverickModeId.Summoner;
	}
}

public class SigmaMenuWeapon : Weapon {
	public SigmaMenuWeapon() {
		index = (int)WeaponIds.Sigma;
		weaponSlotIndex = 65;
		displayName = "Sigma";
		fireRate = 60 * 4;
		drawAmmo = false;
		drawCooldown = false;
	}
}
