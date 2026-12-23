using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace MMXOnline;

public class ActorSpawner {
	// Local stuff.
	public string[] types;
	public ActorLocalCreate createFunct;
	public Point pos;
	public float respawnTime = 60 * 60;
	public float time;
	public Actor? currentActor;
	public int teamSide;
	public int xDir;
	public byte[] extraArgs;
	public static byte globalNeutralId = 1;
	public byte? neutralId;

	public ActorSpawner(
		string[] types, Point pos, int xDir, int teamSide, int? respawnTime,
		byte[]? extraArgs = null, bool useNeutralId = false
	) {
		this.types = types;
		this.pos = pos;
		this.xDir = xDir;
		this.teamSide = teamSide;
		this.extraArgs = extraArgs ?? [];
		if (useNeutralId) {
			neutralId = globalNeutralId++;
		}

		if (teamSide < 0) {
			teamSide = GameMode.stageEnemyAlliance;
		}
		if (respawnTime != null) {
			this.respawnTime = MathF.Ceiling(respawnTime.Value * 60);
		}
		time = 0;

		// Default to met if we cannot find anything.
		createFunct = Met.localInvoke;

		// Iterate each subtype searching for a matching enemy.
		// Settle on the first found.
		foreach (string type in types) {
			if (functs.ContainsKey(type)) {
				createFunct = functs[type];
				break;
			}
		}
	}

	public void update() {
		if (!Global.isHost || currentActor?.destroyed == false) {
			time = respawnTime;
			return;
		}

		if (time > 0) {
			time -= Global.gameSpeed;
			return;
		}
		time = respawnTime;

		currentActor = createFunct(
			new ActorLocalParameters() {
				pos = pos,
				xDir = xDir,
				byteAngle = 0,
				player = Global.level.mainPlayer,
				netId = Global.level.mainPlayer.getNextActorNetId(),
				neutralId = neutralId,
				extraData = extraArgs
			}, true
		);
	}

	// Main list.
	public static Dictionary<string, ActorLocalCreate> functs = new() {
		{ "met", Met.localInvoke }
	};
}

// Local invoke hook.
public delegate Actor ActorLocalCreate(ActorLocalParameters arg, bool sendRpc);

[AttributeUsage(AttributeTargets.Method)]
public class CreateLocalActorAttribute : Attribute {
	public string[] actorName;

	public CreateLocalActorAttribute(params string[] actorName) {
		this.actorName = actorName;
	}

	public static void populateInvokeList(bool isFirstLoad = false) {
		// Local Invoke array.
		MethodInfo[] invokeFields = (
			// Get the current exe/dll data.
			Assembly.GetExecutingAssembly()
			// Get every single class inside the program.
			.GetTypes()
			// Select all public static stuff in the program.
			.SelectMany(type => type.GetMethods(BindingFlags.Public | BindingFlags.Static))
			// Select now those marked with [CreateLocalActor].
			.Where(f => f.IsDefined(typeof(CreateLocalActorAttribute), false))
			// Put all that thing in a array.
			.ToArray()
		);

		foreach (MethodInfo data in invokeFields) {
			// Get main attrib. Usually this should always exist.
			// We error check anyway in case something very off goes on.
			CreateLocalActorAttribute? attrib = data.GetCustomAttribute<CreateLocalActorAttribute>();
			if (attrib == null) {
				throw new Exception($"Error parsing LocalActor attrib on {data}");
			}
			// Get function.
			// This can be the wrong function so we check that.
			ActorLocalCreate? value = data.CreateDelegate<ActorLocalCreate>();
			if (value == null) {
				throw new Exception($"Error parsing LocalActor function on {attrib.actorName[0]}");
			}
			// Iterate each projId.
			foreach (string actorName in attrib.actorName) {
				// Avoid duplicates.
				if (ActorSpawner.functs.ContainsKey(actorName) && isFirstLoad) {
					throw new Exception($"Error on LocalActor attrib, {actorName} already exists.");
				} else {
					ActorSpawner.functs.Remove(actorName);
				}
				// Add to main list.
				ActorSpawner.functs.Add(actorName, value);
			}
		}
	}
}

