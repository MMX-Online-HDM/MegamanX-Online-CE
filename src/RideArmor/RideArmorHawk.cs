using System;
using System.Collections.Generic;

namespace MMXOnline;

public class RArmorHawk : RideArmor {
	// Cooldowns.
	public float bombsCooldown;
	public float shootCooldown;
	public List<float> streamCooldowns = [];
	// Fly.
	public RaHawkFlyModule flyModule = new();
	
	public RArmorHawk(
		Point pos, Player owner, bool isPlatform, ushort? netId,
		byte? neutralId = null, bool sendRpc = true, bool addToLevel = true
	) : base(
		pos, owner, isPlatform, netId, neutralId, sendRpc, addToLevel
	) {
		raNum = RaNumIds.Hawk;
		cActorId = CActorIds.RideArmorHawk;
		useDefaultHover = false;
		maxHealth = 24;

		if (sendRpc) {
			RPC.createActor.sendRpc(this, this.owner, null, getSerialExtra());
		}
		spriteFrameToSounds["ra_hawk_run/4"] = "ridewalk2X3";
		spriteFrameToSounds["ra_hawk_run/9"] = "ridewalkX3";
	}

	[RpcCreateActor(CActorIds.RideArmorHawk)]
	public static Actor rpcInvoke(ActorRpcParameters arg) {
		return new RArmorHawk(
			arg.pos, arg.player, arg.extraData[1] == 1,
			arg.netId, arg.extraData[0]
		);
	}

	[CreateLocalActor("ride_armor_h")]
	public static Actor localInvoke(ActorLocalParameters arg, bool sendRpc) {
		return new RArmorHawk(
			arg.pos, arg.player, arg.extraData[0] == 1,
			arg.netId, arg.neutralId, sendRpc
		);
	}

	public override string getSprite(string spriteName) => $"ra_hawk_{spriteName}";
	public override Point hoverExhaustPos() => new Point(pos.x - 20 * xDir, pos.y - 45);

	public override void preUpdate() {
		for (int i = streamCooldowns.Count -1; i >= 0; i--) {
			streamCooldowns[i] -= speedMul;
			if (streamCooldowns[i] <= 0) { streamCooldowns.RemoveAt(i); }
		}
		Helpers.decrementFrames(ref shootCooldown);
		base.preUpdate();
	}

	public override void update() {
		base.update();
		flyModule.update(this);
	}

	public override bool attackCtrl() {
		if (input.isPressed(Control.Shoot, player) &&
			shootCooldown <= 0 && streamCooldowns.Count < 3
		) {
			if (!grounded && input.isHeld(Control.Down, player)) {
				changeState(new HawkAirShootDown());
				return true;
			}
			changeState(new HawkShoot());
			return true;
		}
		if (!grounded && bombsCooldown <= 0 && input.isPressed(Control.Shoot, player)) {
			bombsCooldown = 60 * 2;
			changeState(new HawkAirShootGrenade());
		}
		return base.attackCtrl();
	}

	public void shoot() {
		Point? shootPosA = getFirstPOIOrDefault("a");
		Point? shootPosB = getFirstPOIOrDefault("b");
		if (shootPosA == null || shootPosB == null) {
			return;
		}
		shootCooldown = 10;
		streamCooldowns.Add(90);
		new RAHawkMissile(
			shootPosA.Value, xDir, this, false,
			player.getNextActorNetId(), sendRpc: true
		);
		new RAHawkMissile(
			shootPosB.Value, xDir, this, false,
			player.getNextActorNetId(), sendRpc: true
		);
		new Anim(
			shootPosA.Value, "dust", 1, player.getNextActorNetId(), true, true, true
		) { vel = new Point(0, -100) };
		new Anim(
			shootPosB.Value, "dust", 1, player.getNextActorNetId(), true, true, true
		) { vel = new Point(0, -100) };
		playSound("hawkShootX3", forcePlay: false, sendRpc: true);
	}

    public override float getRunSpeed() {
		if (xFlinchPushVel != 0) { return 0.25f; }
        if (isUnderwater()) { return 1f; }
		return 1.5f;
	}

    public override float getDashSpeed() {
		if (xFlinchPushVel != 0) { return 0.3125f; }
        if (isUnderwater()) { return 2.25f; }
		return 2.75f;
	}

	public override int renderAmmo(Point offset, HUDHealthPosition position) {
		Point ammoPosition = GameMode.getHUDHealthPosition(position, false) + offset;
		GameMode.renderAmmo(
			ammoPosition.x, ammoPosition.y,
			59, 47, flyModule.timeLeft, 0, flyModule.maxTime, false,
			"hud_weapon_full", "hud_weapon_base",
			ammoDisplayScale: 12
		);
		return 1;
	}

	public override Projectile? getMeleeProjById(int id, Point projPos, bool addToLevel = true) {
		return id switch {
			(int)MeleeIds.Stomp => new GenericMeleeProj(
				MechHawkStompWeapon.netWeapon,
				projPos, ProjIds.MechStomp, player,
				3, Global.defFlinch, 30, addToLevel: addToLevel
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
		Stomp
	}
}

public class RideArmorHawkState : RideArmorState {
	public RArmorHawk hawk = null!;
	public RideArmorHawkState(
		string sprite, string shootSprite = "",
		string transitionSprite = ""
	) : base(
		sprite, shootSprite, transitionSprite
	) {
	}
	public override void onEnter(RideArmorState oldState) {
		base.onEnter(oldState);
		hawk = ride as RArmorHawk ?? throw new NullReferenceException();
	}
}

public class HawkShoot : RideArmorHawkState {
	public bool shot;

	public HawkShoot() : base("shoot") {
		landSprite = "shoot";
		airSprite = "shoot_air";
		canJump = true;
		airMove = true;
		normalCtrl = true;
		attackCtrl = true;
		useDashSpeed = true;
	}

	public override void update() {
		base.update();
		if (!shot) {
			shot = true;
			hawk.shoot();
		}
		if (ride.isAnimOver()) {
			ride.changeToIdleOrFall();
		}
	}
}

public class HawkAirShootDown : RideArmorHawkState {
	public Point? shootPosA => ride.getFirstPOIOrDefault("a");
	public Point? shootPosB => ride.getFirstPOIOrDefault("b");
	public bool shot;

	public HawkAirShootDown() : base("shoot_air_down") {
		canJump = true;
		airMove = true;
		useDashSpeed = true;
		exitOnLanding = true;
	}

	public override void update() {
		base.update();
		if (shootPosA != null && shootPosB != null && !shot && ride.sprite.frameIndex >= 1) {
			shot = true;
			hawk.shootCooldown = 12;
			hawk.streamCooldowns.Add(90);
			new RAHawkMissile(
				shootPosA.Value, hawk.xDir, ride, true,
				player.getNextActorNetId(), sendRpc: true
			);
			new RAHawkMissile(
				shootPosB.Value, hawk.xDir, ride, true,
				player.getNextActorNetId(), sendRpc: true
			);
			new Anim(
				shootPosA.Value, "dust", ride.xDir, player.getNextActorNetId(), true, true
			) { vel = new Point(0, -100) };
			new Anim(
				shootPosB.Value, "dust", ride.xDir, player.getNextActorNetId(), true, true
			) { vel = new Point(0, -100) };
			hawk.playSound("hawkShootX3", forcePlay: false, sendRpc: true);
		}
		if (hawk.isAnimOver()) {
			hawk.changeToIdleOrFall();
		}
	}
}

public class HawkAirShootGrenade : RideArmorHawkState {
	public HawkAirShootGrenade() : base("shoot_air_down2") {
		airMove = true;
		useDashSpeed = true;
		exitOnLanding = true;
	}
	public override void update() {
		base.update();
		if (hawk.isAnimOver()) {
			hawk.changeToIdleOrFall();
		}
	}
}
