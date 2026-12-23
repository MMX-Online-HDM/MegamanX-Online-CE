namespace MMXOnline;

public class VileMK2Grab : Weapon {
	public static VileMK2Grab netWeapon = new();

	public VileMK2Grab() : base() {
		fireRate = 45;
		index = (int)WeaponIds.VileMK2Grab;
		killFeedIndex = 63;
	}
}

public class VileMK2GrabState : CharState {
	public Character? victim;
	float leechTime = 120;
	public bool victimWasGrabbedSpriteOnce;
	float timeWaiting;

	public VileMK2GrabState(Character? victim) : base("grab") {
		this.victim = victim;
		grabTime = VileMK2Grabbed.maxGrabTime * 60;
		attackCtrl = true;
	}

	public override void update() {
		base.update();
		grabTime -= character.speedMul;
		leechTime += character.speedMul;

		if (victimWasGrabbedSpriteOnce && !victim?.sprite.name.EndsWith("_grabbed") == true) {
			character.changeToIdleOrFall();
			return;
		}

		if (victim?.sprite.name.EndsWith("_grabbed") == true|| victim?.sprite.name.EndsWith("_die") == true) {
			victimWasGrabbedSpriteOnce = true;
		}
		if (!victimWasGrabbedSpriteOnce) {
			timeWaiting += character.speedMul;
			if (timeWaiting >= 60) {
				victimWasGrabbedSpriteOnce = true;
			}
			if (character.isDefenderFavored()) {
				if (leechTime >= 30) {
					leechTime = 0;
					character.addHealth(1);
				}
				return;
			}
		}

		if (leechTime >= 30) {
			leechTime = 0;
			character.addHealth(1);
			Damager damager = new Damager(player, 1, 0, 0);
			damager.applyDamage(
				victim, false, VileMK2Grab.netWeapon,
				character, (int)ProjIds.VileMK2Grab
			);
		}

		if (stateFrames >= 2 && player.input.isPressed(Control.Special1, player)) {
			character.changeToIdleOrFall();
			return;
		}

		if (grabTime <= 0) {
			character.changeToIdleOrFall();
			return;
		}
	}

	public override void onExit(CharState? newState) {
		base.onExit(newState);
		if (newState is not VileMK2GrabState && victim != null) {
			victim.grabInvulnTime = 2;
			victim.stunInvulnTime = 1;
			victim?.releaseGrab(character, true);
		}
		if (character != null && character is Vile vile){
			vile.mk2GrabCooldown = 1.5f;
		}
	}
}

public class VileMK2Grabbed : GenericGrabbedState {
	public const float maxGrabTime = 4;
	public VileMK2Grabbed(Character? grabber) : base(grabber, maxGrabTime, "grab") {
	}

	public override void onEnter(CharState oldState) {
		base.onEnter(oldState);
		character.canBeGrounded = false;
	}

	public override void onExit(CharState? newState) {
		base.onExit(newState);
		character.canBeGrounded = true;
	}
}
