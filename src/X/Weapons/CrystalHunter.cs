using System;
using System.Collections.Generic;
using System.Linq;
using SFML.Graphics;

namespace MMXOnline;

public class CrystalHunter : Weapon {
	public static CrystalHunter netWeapon = new();

	public CrystalHunter() : base() {
		displayName = "Crystal Hunter";
		shootSounds = new string[] { "crystalHunter", "crystalHunter", "crystalHunter", "crystalHunterCharged" };
		fireRate = 75;
		switchCooldown = 45;
		index = (int)WeaponIds.CrystalHunter;
		weaponBarBaseIndex = 9;
		weaponBarIndex = weaponBarBaseIndex;
		weaponSlotIndex = 9;
		killFeedIndex = 20;
		weaknessIndex = (int)WeaponIds.MagnetMine;
		damage = "0-3/0";
		effect = "U:Crystalize enemies on contact.\nC:Slows down the area by 25%.";
		hitcooldown = "0-1/0";
		flinch = "0-26/0";
		maxAmmo = 16;
		ammo = maxAmmo;
	}

	public override float getAmmoUsage(int chargeLevel) {
		if (chargeLevel >= 3) return 4;
		return 1;
	}

	public override void shoot(Character character, int[] args) {
		MegamanX mmx = character as MegamanX ?? throw new NullReferenceException();

		int chargeLevel = args[0];
		Point pos = character.getShootPos();
		int xDir = character.getShootXDir();
		Player player = character.player;

		if (chargeLevel < 3) {
			new CrystalHunterProj(pos, xDir, mmx, player, player.getNextActorNetId(), rpc: true);
		} else {
			new CrystalHunterCharged(
				mmx, pos, player.getNextActorNetId(), sendRpc: true
			);
		}
	}
}

public class CrystalHunterProj : Projectile {
	public CrystalHunterProj(
		Point pos, int xDir, Actor owner, Player player, ushort? netId, bool rpc = false
	) : base(
		pos, xDir, owner, "crystalhunter_proj", netId, player	
	) {
		weapon = CrystalHunter.netWeapon;
		damager.damage = 0;
		damager.hitCooldown = 0;
		damager.flinch = 0;
		vel = new Point(250 * xDir, 0);
		maxTime = 0.6f;
		useGravity = true;
		destroyOnHit = true;
		//reflectable = true;
		gravityModifier = 0.4f;
		projId = (int)ProjIds.CrystalHunter;

		if (rpc) {
			rpcCreate(pos, owner, ownerPlayer, netId, xDir);
		}
	}

	public static Projectile rpcInvoke(ProjParameters args) {
		return new CrystalHunterProj(
			args.pos, args.xDir, args.owner, args.player, args.netId
		);
	}
}

public class CrystalHunterCharged : Actor {
	public float time;
	public Player ownerPlayer;
	public ShaderWrapper? timeSlowShader;
	public const int radius = 120;
	public float drawRadius = 120;
	public float drawAlpha = 64;
	public bool isSnails;
	public float maxTime = 4;
	public float soundTime;
	public Actor? rootProj;

	public CrystalHunterCharged(
		Actor owner, Point pos, ushort? netId,
		Player? altPlayer = null, float? overrideTime = null,
		bool sendRpc = false
	) : base(
		"empty", pos, netId,
		altPlayer?.ownedByLocalPlayer ?? owner?.ownedByLocalPlayer ??
		(netId == null || Global.level.getPlayerByIdSafe(netId.Value).ownedByLocalPlayer),
		false
	) {
		netOwner = (
			altPlayer ?? owner?.netOwner ?? Global.level.getPlayerByIdSafe(netId)
		);
		ownerPlayer = netOwner;
		useGravity = false;
		isSnails = overrideTime != null;

		if (Options.main.enablePostProcessing) {
			timeSlowShader = ownerPlayer.timeSlowShader;
		}
		Global.level.chargedCrystalHunters.Add(this);

		if (isSnails) {
			maxTime = overrideTime!.Value;
		}
		cActorId = CActorIds.CrystalHunterCharged;

		if (sendRpc) {
			RPC.createActor.sendRpc(this, netOwner, null, getSerialExtra());
		}
		canBeLocal = false;
		syncOnLateJoin = true;
	}

	[RpcCreateActor(CActorIds.CrystalHunterCharged)]
	public static Actor rpcInvoke(ActorRpcParameters arg) {
		return new CrystalHunterCharged(
			arg.owner, arg.pos, arg.netId, arg.player
		);
	}

	public override void update() {
		base.update();
		var screenCoords = new Point(pos.x - Global.level.camera.fpX, pos.y - Global.level.camera.fpY);
		var normalizedCoords = new Point(screenCoords.x / Global.viewScreenW, 1 - screenCoords.y / Global.viewScreenH);

		//if (isSnails) {
		Helpers.decrementFrames(ref soundTime);
		if (soundTime == 0) {
			playSound("csnailSlowLoop");
			soundTime = 65;
		}
		//} Why only snail gets the cool sound???

		if (timeSlowShader != null) {
			timeSlowShader.SetUniform("x", normalizedCoords.x);
			timeSlowShader.SetUniform("y", normalizedCoords.y);
			timeSlowShader.SetUniform("t", Global.time);
			timeSlowShader.SetUniform("r", 0.5f * (drawRadius / (120f / Global.viewSize)));
		}

		if (timeSlowShader == null) {
			drawRadius = 120 + 0.5f * MathF.Sin(Global.time * 10);
			drawAlpha = 64f + 32f * MathF.Sin(Global.time * 10);
		}
		time += Global.spf;
		if (time > maxTime) {
			destroySelf(disableRpc: true);
		}
		if (ownedByLocalPlayer && rootProj != null) {
			changePos(rootProj.pos);
		}
	}

	public override void onDestroy() {
		base.onDestroy();
		Global.level.chargedCrystalHunters.Remove(this);
	}

	public override void render(float x, float y) {
		base.render(x, y);

		Color fillColor = new Color(99, 82, 247, 32);
		Color outlineColor = new Color(66, 49, 247, 32);
		Color lineColor = new Color(208, 200, 240, 128);
		if (ownerPlayer.alliance != Global.level.mainPlayer.alliance) {
			Level level = Global.level;
			if (level != null && level.gameMode?.isTeamMode == true) {
				fillColor = new Color(247, 82, 99, 32);
				outlineColor = new Color(247, 49, 66, 32);
			}
		}
		float lineRadius = drawRadius - 8;
		Color color = fillColor;
		long depth = ZIndex.Foreground + 10;
		uint? pointCount = 25;
		DrawWrappers.DrawCircle(
			 pos.x + x, pos.y + y, lineRadius - 4, filled: true,
			 color, 4, depth, isWorldPos: true, outlineColor, pointCount
		);
		float randY = Helpers.randomRange(-1f, 1f);
		float xLen = MathF.Sqrt(1f - MathF.Pow(randY, 2)) * lineRadius;
		float randThickness = Helpers.randomRange(0.5f, 2f);
		DrawWrappers.DrawLine(
			pos.x - xLen, pos.y + randY * lineRadius, pos.x + xLen, pos.y + randY * lineRadius,
			lineColor, randThickness, -2000001L
		);
	}
}
