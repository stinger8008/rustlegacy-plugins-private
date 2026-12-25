// ApacheHeli: an AH-64 Apache that behaves like Rust's Patrol Helicopter.
// Every 2-4 hours it comes in from the edge of the map, patrols over towns and rad towns, then leaves.
// A player with a gun in hand gets a spoken warning, then a last warning; one who still holds it is shot.
// Players at home (a building piece over their head) are left alone, gun in hand or not, unless they were already its target when they went in.
// Anyone who shoots at it is attacked at once and is left alone after 30 s out of sight.
// It fires machine gun bursts at players in the open, and rockets and incendiary rockets at players inside a base.
// Health: body, main rotor and tail rotor, worked out from the game's own M4 damage ("how many M4 bullets" in the config).
// Shot down, it spins, crashes, explodes and burns. It leaves 4 crates (they burn first, then open). The cooled wreck gives metal.
// Map (G and minimap): a helicopter icon, then wreck and crate icons once it is down.
// Admin: /heli (call it now), /heli here (near you), /heli stop (remove), /heli info (health and damage), /heli yaw <degrees>.
// Install: plugins/ApacheHeli.cs in the server's data folder. Settings: plugins/config/ApacheHeli.json.
using RustLegacy;

public class ApacheHeliLoot
{
	public string Item { get; set; } = "";
	public int Min { get; set; } = 1;
	public int Max { get; set; } = 1;
	/// <summary>0 to 1: the chance this item goes into a crate.</summary>
	public float Chance { get; set; } = 1f;
}

/// <summary>A place it patrols and hovers over for a while: a safe zone, a town.</summary>
public class ApacheHeliPoint
{
	public string Name { get; set; } = "";
	public Vector3 Position { get; set; }
}

public class ApacheHeliSalvage
{
	public string Item { get; set; } = "";
	/// <summary>Amount the whole wreck gives; each player gets a share in proportion to their damage.</summary>
	public int Amount { get; set; } = 1;
}

public class ApacheHeliConfig
{
	/// <summary>Model: "models/apache/ah64.vmdl" with the Workshop addon, ModelScale 1. Until then a game model stands in.</summary>
	public string Model { get; set; } = "models/legacy/catamount/catamount_body.vmdl";
	/// <summary>The spinning rotors, separate models of the addon. Empty: none.</summary>
	public string RotorModel { get; set; } = "models/apache/ah64_rotor.vmdl";
	public string TailRotorModel { get; set; } = "models/apache/ah64_tailrotor.vmdl";
	public float ModelScale { get; set; } = 2.2f;
	/// <summary>Correction (degrees) when the model's nose does not face forward.</summary>
	public float ModelYaw { get; set; } = 0f;
	public string EngineSound { get; set; } = "plugin_machine_loop";
	public string GunSound { get; set; } = "plugin_bang";
	/// <summary>Engine: heard up to EngineMeters. The far sound (muffled) carries to EngineFarMeters, so from afar it sounds like it comes from a distance.</summary>
	public float EngineMeters { get; set; } = 250f;
	public string EngineFarSound { get; set; } = "sounds/apache/ah64_far.sound";
	public float EngineFarMeters { get; set; } = 1000f;
	/// <summary>The gun heard from afar, played with GunSound.</summary>
	public string GunFarSound { get; set; } = "sounds/apache/m230_far.sound";
	/// <summary>Over a patrol point it flies figure eights this wide (meters) instead of standing still.</summary>
	public float HoverEightMeters { get; set; } = 40f;
	public string RocketSound { get; set; } = "plugin_cannon";
	/// <summary>Played when it blows up in the air and when it hits the ground.</summary>
	public string ExplosionSound { get; set; } = "sounds/apache/plane_explosion_1.sound";
	/// <summary>Seconds it stops and stares at a new target before it attacks (one who shot it: half).</summary>
	public float EngageDelaySeconds { get; set; } = 3f;

	/// <summary>Minutes between two helicopters; MinMinutes 0: only with /heli.</summary>
	public float MinMinutes { get; set; } = 120f;
	public float MaxMinutes { get; set; } = 240f;
	public int MinPlayers { get; set; } = 1;
	/// <summary>Minutes it stays, then it leaves.</summary>
	public float PatrolMinutes { get; set; } = 20f;

	/// <summary>Health as "how many M4 bullets": multiplied by the game's M4 damage. Rust's ratios: body 10000, main rotor 900, tail 500.</summary>
	public float BodyHitsM4 { get; set; } = 300f;
	public float MainRotorHitsM4 { get; set; } = 30f;
	public float TailRotorHitsM4 { get; set; } = 17f;
	/// <summary>Bullet damage used if the M4 is not found.</summary>
	public float FallbackBulletDamage { get; set; } = 30f;
	/// <summary>As on the wiki: it falls when both rotors are destroyed. false: when either is.</summary>
	public bool CrashNeedsBothRotors { get; set; } = true;
	/// <summary>Damage multipliers: bullets, melee, explosions.</summary>
	public float BulletScale { get; set; } = 1f;
	public float MeleeScale { get; set; } = 0.25f;
	public float ExplosionScale { get; set; } = 0.35f;
	/// <summary>In the model's own coordinates (inches, before scale): above this height is the main rotor, behind this X the tail rotor.</summary>
	public float MainRotorAboveZ { get; set; } = 115f;
	public float TailRotorBehindX { get; set; } = -320f;

	/// <summary>Flight: meters per second, and meters above the ground.</summary>
	public float Speed { get; set; } = 14f;
	/// <summary>Acceleration (m/s²), turn rate (degrees/s), most nose tilt and bank (degrees).</summary>
	public float Acceleration { get; set; } = 5f;
	public float TurnDegreesPerSecond { get; set; } = 35f;
	public float MaxPitch { get; set; } = 12f;
	public float MaxRoll { get; set; } = 18f;
	/// <summary>Set -1 if it banks the wrong way in turns.</summary>
	public float RollSign { get; set; } = 1f;
	/// <summary>Finds the model's nose by itself from its tail boom (once), then turns false.</summary>
	public bool AutoYaw { get; set; } = true;
	public float PatrolHeight { get; set; } = 40f;
	public float FightHeight { get; set; } = 22f;
	public float OrbitMeters { get; set; } = 45f;
	/// <summary>How far it sees and picks targets.</summary>
	public float SightMeters { get; set; } = 140f;
	/// <summary>Someone who shot it is forgotten after this many seconds out of sight.</summary>
	public float ForgetSeconds { get; set; } = 30f;
	/// <summary>Warnings to a player with a gun in hand: seconds after the first one, then after the last one, before it opens fire.</summary>
	public float WarnSeconds { get; set; } = 15f;
	public float FinalWarnSeconds { get; set; } = 6f;
	/// <summary>A player who put the gun away and takes it out again within this many seconds gets only the last warning.</summary>
	public float WarnMemorySeconds { get; set; } = 60f;
	/// <summary>The spoken warnings, played to the warned player.</summary>
	public string WarnSound { get; set; } = "sounds/apache/announce_1.sound";
	public string FinalWarnSound { get; set; } = "sounds/apache/announce_2.sound";

	/// <summary>Machine gun: bullet damage is the game's M4 damage times this.</summary>
	public float GunDamageOfM4 { get; set; } = 0.6f;
	public int BurstShots { get; set; } = 12;
	public float BurstPauseSeconds { get; set; } = 3f;
	/// <summary>Hit chance up close; it drops with distance.</summary>
	public float GunHitChance { get; set; } = 0.35f;
	public float GunMeters { get; set; } = 120f;

	/// <summary>Rockets: how many per attack run, interval, damage and radius.</summary>
	public int Rockets { get; set; } = 6;
	public float RocketIntervalSeconds { get; set; } = 25f;
	public float RocketDamage { get; set; } = 70f;
	public float RocketMeters { get; set; } = 5f;
	/// <summary>One rocket in this many is incendiary; its fire burns this much per second.</summary>
	public int IncendiaryEvery { get; set; } = 3;
	public float FireSeconds { get; set; } = 12f;
	public float FireDamage { get; set; } = 8f;

	/// <summary>Crash: explosion damage and radius, how long the crates and the wreck burn.</summary>
	public float CrashDamage { get; set; } = 120f;
	public float CrashMeters { get; set; } = 10f;
	public float CrateFireSeconds { get; set; } = 120f;
	public float WreckFireSeconds { get; set; } = 300f;
	public float WreckStayMinutes { get; set; } = 30f;
	public int Crates { get; set; } = 4;
	public int CrateSlots { get; set; } = 12;
	/// <summary>How many different items go into a crate.</summary>
	public int ItemsPerCrateMin { get; set; } = 3;
	public int ItemsPerCrateMax { get; set; } = 5;
	/// <summary>What the explosion costs the players' PCs (a weak one stuttered). The first blast always shows; ExtraBlasts more follow, BlastGapSeconds apart (0 to 5).</summary>
	public int ExtraBlasts { get; set; } = 2;
	public float BlastGapSeconds { get; set; } = 0.35f;
	/// <summary>Particles of the fireball (0: none, 200 at most), size of the metal debris and of the dust (0: none, 3 at most).</summary>
	public int FireballParticles { get; set; } = 40;
	public float DebrisScale { get; set; } = 1.5f;
	public float DustScale { get; set; } = 1.5f;
	/// <summary>Only players this near get the explosion's particles.</summary>
	public float EffectMeters { get; set; } = 400f;
	/// <summary>Width of the fire on the wreck and on each crate. FireClings: small flames all over them and on the ground, prettier but
	/// up to 36 particle systems for the wreck and 12 for each crate, in place of 6 and 5.</summary>
	public float WreckFireMeters { get; set; } = 3f;
	public float CrateFireMeters { get; set; } = 0.8f;
	public bool FireClings { get; set; } = false;
	/// <summary>Volumetric smoke around the wreck: how wide (0: none), and for how many seconds.</summary>
	public float WreckSmokeMeters { get; set; } = 12f;
	public float WreckSmokeSeconds { get; set; } = 20f;
	/// <summary>The crates appear, and open, one after the other, this many seconds apart (0 to 0.5).</summary>
	public float CrateGapSeconds { get; set; } = 0.25f;

	/// <summary>Wreck health as "how many Pick Axe hits".</summary>
	public float WreckHitsPickAxe { get; set; } = 40f;

	public List<ApacheHeliLoot> Loot { get; set; } = new List<ApacheHeliLoot>
	{
		new ApacheHeliLoot { Item = "M4", Chance = 0.35f },
		new ApacheHeliLoot { Item = "MP5A4", Chance = 0.45f },
		new ApacheHeliLoot { Item = "Bolt Action Rifle", Chance = 0.3f },
		new ApacheHeliLoot { Item = "P250", Chance = 0.4f },
		new ApacheHeliLoot { Item = "Shotgun", Chance = 0.3f },
		new ApacheHeliLoot { Item = "556 Ammo", Min = 60, Max = 150, Chance = 0.7f },
		new ApacheHeliLoot { Item = "9mm Ammo", Min = 60, Max = 150, Chance = 0.6f },
		new ApacheHeliLoot { Item = "Shotgun Shells", Min = 16, Max = 40, Chance = 0.4f },
		new ApacheHeliLoot { Item = "Kevlar Vest", Chance = 0.35f },
		new ApacheHeliLoot { Item = "Kevlar Helmet", Chance = 0.35f },
		new ApacheHeliLoot { Item = "Kevlar Pants", Chance = 0.3f },
		new ApacheHeliLoot { Item = "Kevlar Boots", Chance = 0.3f },
		new ApacheHeliLoot { Item = "Explosive Charge", Min = 1, Max = 2, Chance = 0.25f },
		new ApacheHeliLoot { Item = "F1 Grenade", Min = 1, Max = 3, Chance = 0.35f },
		new ApacheHeliLoot { Item = "Large Medkit", Min = 1, Max = 3, Chance = 0.5f },
		new ApacheHeliLoot { Item = "Holo sight", Chance = 0.2f },
		new ApacheHeliLoot { Item = "Silencer", Chance = 0.2f },
		new ApacheHeliLoot { Item = "Supply Signal", Chance = 0.1f },
		new ApacheHeliLoot { Item = "Low Quality Metal", Min = 10, Max = 30, Chance = 0.5f },
		new ApacheHeliLoot { Item = "M4 Blueprint", Chance = 0.05f },
	};

	/// <summary>Patrol: the places it visits (admins add them with /heli point add), hovering over each for HoverSeconds at HoverHeight.
	/// Empty: the rad towns. Between two places it flies a stretch of a ring around the island.</summary>
	public List<ApacheHeliPoint> PatrolPoints { get; set; } = new List<ApacheHeliPoint>();
	public float HoverSeconds { get; set; } = 40f;
	public float HoverHeight { get; set; } = 28f;
	public bool AroundIsland { get; set; } = true;
	/// <summary>Meters past the farthest place for the ring around the island.</summary>
	public float RingMarginMeters { get; set; } = 250f;

	/// <summary>At night a searchlight lights the ground under it, or the player it fights. Hours of the game's clock.</summary>
	public bool SearchLight { get; set; } = true;
	public float NightFrom { get; set; } = 19f;
	public float NightTo { get; set; } = 6f;
	public string SearchLightColor { get; set; } = "#fff1d6";
	public float SearchLightMeters { get; set; } = 25f;

	/// <summary>Glowing tracers on the machine gun's shots.</summary>
	public bool Tracers { get; set; } = true;
	public string TracerColor { get; set; } = "#ffb547";
	/// <summary>The tracer: a model of the addon like the game's own (a green streak), its size and its speed in m/s. Empty model: a small dot.</summary>
	public string TracerModel { get; set; } = "models/apache/tracer.vmdl";
	public float TracerScale { get; set; } = 1.5f;
	public float TracerSpeed { get; set; } = 250f;

	public List<ApacheHeliSalvage> Salvage { get; set; } = new List<ApacheHeliSalvage>
	{
		new ApacheHeliSalvage { Item = "Metal Fragments", Amount = 750 },
		new ApacheHeliSalvage { Item = "Low Quality Metal", Amount = 35 },
		new ApacheHeliSalvage { Item = "Charcoal", Amount = 400 },
	};

	public string Icon { get; set; } = "helicopter";
	public string Color { get; set; } = "#ff5a4d";
}

/// <summary>The damage a player did to the wreck, and their share.</summary>
public class ApacheHeliShare
{
	public RustPlayer Player;
	public float Damage;
	public float Paid;
	public List<int> Given = new List<int>();
}

/// <summary>Where a player is in the warnings: 1 warned, 2 last warning; Calm is when they put the gun away.</summary>
public class ApacheHeliWarning
{
	public int Stage { get; set; }
	public float At { get; set; }
	public float Calm { get; set; }
}

/// <summary>A rocket in flight.</summary>
public class ApacheHeliRocket
{
	public GameObject Prop;
	public Vector3 To;
	public bool Fire;
}

/// <summary>A fire burning on the ground.</summary>
public class ApacheHeliFire
{
	public GameObject Prop;
	public Vector3 At;
	public float Until;
}

/// <summary>A crate that burns, then opens.</summary>
public class ApacheHeliCrate
{
	public GameObject Prop;
	public Vector3 At;
}

public class ApacheHeli : RustPlugin
{
	const float Meter = 39.37f;
	const float Step = 0.25f;
	const string CrateModel = "models/legacy/weaponlootbox/weaponlootbox.vmdl";
	const string SmallModel = "models/legacy/meteor/meteor.vmdl";

	public override string Description => "A patrol helicopter like Rust's: it patrols the island, warns then shoots armed players, rockets bases, and drops 4 crates when shot down. /heli";

	ApacheHeliConfig _config;
	float _bulletDamage;
	float _bodyMax, _mainMax, _tailMax, _wreckMax;

	/// <summary>"" (none), "in" (arriving), "patrol", "fight", "leave", "crash", "wreck".</summary>
	string _state = "";
	int _round;
	float _next;
	float _leaveAt;
	GameObject _heli;
	GameObject _rotor, _tailRotor;
	// rotor hubs in the helicopter's frame (nose +X, inches, before scale)
	readonly Vector3 _mainHub = new Vector3( 5.1f, 0.6f, 133f );
	readonly Vector3 _tailHub = new Vector3( -363.5f, 32.2f, 106.1f );
	Vector3 _pos;
	float _yaw;
	Vector3 _vel;
	float _climb, _pitch, _roll;
	int _yawTries;
	float _body, _main, _tail;
	readonly List<Vector3> _route = new List<Vector3>();
	readonly List<bool> _hover = new List<bool>();
	float _hoverUntil;
	GameObject _lamp;
	GameObject _far;
	float _eight, _eightYaw;
	Vector3 _goal;
	Vector3 _exit;

	RustPlayer _target;
	readonly Dictionary<string, float> _angry = new Dictionary<string, float>();
	readonly Dictionary<string, ApacheHeliWarning> _warnings = new Dictionary<string, ApacheHeliWarning>();
	float _orbit;
	float _engageAt;
	RustPlayer _watch;
	float _watchUntil;
	Vector3 _holdAt;
	float _yawRate;
	int _damageLevel;
	float _smokeNext;
	float _nextBurst;
	int _burstLeft;
	float _nextRockets;
	int _rocketsLeft;
	float _nextRocket;
	int _rocketCount;

	readonly List<ApacheHeliRocket> _rockets = new List<ApacheHeliRocket>();
	readonly List<ApacheHeliFire> _fires = new List<ApacheHeliFire>();
	readonly List<ApacheHeliCrate> _crates = new List<ApacheHeliCrate>();
	readonly List<ItemContainer> _bags = new List<ItemContainer>();
	Vector3 _wreckAt;
	float _wreckHot;
	float _wreckGone;
	float _wreckHealth;
	readonly Dictionary<string, ApacheHeliShare> _shares = new Dictionary<string, ApacheHeliShare>();

	public override void OnLoaded()
	{
		_config = LoadConfig<ApacheHeliConfig>();
		_config.Crates = Math.Clamp( _config.Crates, 1, 8 );
		_config.CrateSlots = Math.Clamp( _config.CrateSlots, 4, 40 );
		_config.ExtraBlasts = Math.Clamp( _config.ExtraBlasts, 0, 5 );
		_config.BlastGapSeconds = Math.Clamp( _config.BlastGapSeconds, 0.1f, 2f );
		_config.CrateGapSeconds = Math.Clamp( _config.CrateGapSeconds, 0f, 0.5f );
		Balance();
		CheckItems();
		Plan();
		AddCommand( "heli", OnCommand, "Apache helicopter", true, "[here | stop | info | yaw <degrees> | point add <name> | point remove | points]" );
		Every( Step, Tick );
	}

	public override void OnUnloaded() => Clear();

	// ------------------------------------------------------------------ balance

	/// <summary>Average damage of a bullet: between DamageMin and Damage.</summary>
	float Average( ItemDefinition item ) => item.DamageMin > 0f ? (item.DamageMin + item.Damage) * 0.5f : item.Damage;

	void Balance()
	{
		var m4 = ItemDatabase.Find( "M4" );
		_bulletDamage = m4 != null && m4.Damage > 0f ? Average( m4 ) : _config.FallbackBulletDamage;
		_bodyMax = Math.Max( 1f, _config.BodyHitsM4 * _bulletDamage );
		_mainMax = Math.Max( 1f, _config.MainRotorHitsM4 * _bulletDamage );
		_tailMax = Math.Max( 1f, _config.TailRotorHitsM4 * _bulletDamage );
		var pick = ItemDatabase.Find( "Pick Axe" );
		_wreckMax = Math.Max( 1f, _config.WreckHitsPickAxe * (pick != null && pick.Damage > 0f ? Average( pick ) : 60f) );
		Puts( $"M4 bullet {_bulletDamage:0.#} damage: body {_bodyMax:0}, main rotor {_mainMax:0}, tail rotor {_tailMax:0}, wreck {_wreckMax:0}" );
		foreach ( var item in ItemDatabase.Items )
			if ( item.IsFirearm && item.Damage > 0f )
				Puts( $"{item.Title}: {Average( item ):0.#} damage, body falls in {_bodyMax / Math.Max( 1f, Average( item ) * Math.Max( 1, item.Pellets ) ):0} hits" );
	}

	/// <summary>Logs loot names the game does not have; they never go into a crate.</summary>
	void CheckItems()
	{
		foreach ( var loot in _config.Loot )
			if ( ItemDatabase.Find( loot.Item ) == null ) Puts( $"No such item in the game, skipped: {loot.Item}" );
		foreach ( var s in _config.Salvage )
			if ( ItemDatabase.Find( s.Item ) == null ) Puts( $"No such item in the game, skipped: {s.Item}" );
	}

	/// <summary>To see what the game really drops: airdrops and weapon crates.</summary>
	public override void OnLootSpawned( string table, Vector3 position, List<LootDrop> drops )
	{
		if ( table != "airdrop" && table != "weaponspawnlist" ) return;
		var names = new List<string>();
		foreach ( var d in drops ) names.Add( $"{d.Item} x{d.Amount}" );
		Puts( $"{table}: {string.Join( ", ", names )}" );
	}

	// ------------------------------------------------------------------ commands

	void Plan() => _next = RealTime.Now + Game.Random.Float( _config.MinMinutes, Math.Max( _config.MinMinutes, _config.MaxMinutes ) ) * 60f;

	void OnCommand( ChatCommand cmd )
	{
		var p = cmd.Player;
		var arg = cmd.Arg( 0 );
		if ( arg == "stop" ) { Clear(); Reply( p, L( p, "Helicopter removed." ) ); return; }
		if ( arg == "yaw" )
		{
			float yaw = 0f;
			if ( !float.TryParse( cmd.Arg( 1 ), out yaw ) ) { Reply( p, $"Model yaw is {_config.ModelYaw:0}. Example: /heli yaw 90" ); return; }
			_config.ModelYaw = yaw;
			_config.AutoYaw = false;
			SaveConfig( _config );
			Reply( p, $"Model yaw set to {yaw:0} degrees and saved." );
			return;
		}
		if ( arg == "points" || arg == "point" && cmd.Arg( 1 ) == "" )
		{
			if ( _config.PatrolPoints.Count == 0 ) Reply( p, L( p, "No patrol points: it patrols the rad towns. Stand in a safe zone and type /heli point add <name>." ) );
			foreach ( var pt in _config.PatrolPoints ) Reply( p, $"{pt.Name}: {MapCell( pt.Position )}, {Meters( p.WorldPosition, pt.Position ):#,0} m {Compass( p.WorldPosition, pt.Position )}" );
			return;
		}
		if ( arg == "point" && cmd.Arg( 1 ) == "add" )
		{
			var name = cmd.Arg( 2 ) != "" ? cmd.Arg( 2 ) : $"Point {_config.PatrolPoints.Count + 1}";
			_config.PatrolPoints.Add( new ApacheHeliPoint { Name = name, Position = p.WorldPosition } );
			SaveConfig( _config );
			Reply( p, L2( p, "Patrol point \"{0}\" added at {1}. It is used from the next helicopter.", name, MapCell( p.WorldPosition ) ) );
			return;
		}
		if ( arg == "point" && cmd.Arg( 1 ) == "remove" )
		{
			ApacheHeliPoint nearest = null;
			foreach ( var pt in _config.PatrolPoints )
				if ( nearest == null || Meters( p.WorldPosition, pt.Position ) < Meters( p.WorldPosition, nearest.Position ) ) nearest = pt;
			if ( nearest == null || Meters( p.WorldPosition, nearest.Position ) > 150 ) { Reply( p, L( p, "No patrol point within 150 m." ) ); return; }
			_config.PatrolPoints.Remove( nearest );
			SaveConfig( _config );
			Reply( p, L1( p, "Patrol point \"{0}\" removed.", nearest.Name ) );
			return;
		}
		if ( arg == "info" )
		{
			Reply( p, $"M4 bullet {_bulletDamage:0.#}. Body {_bodyMax:0}, main rotor {_mainMax:0}, tail {_tailMax:0}." );
			if ( _heli != null ) Reply( p, $"Now: {_state}, body {_body:0}, main rotor {_main:0}, tail {_tail:0}, {MapCell( _pos )}." );
			return;
		}
		if ( _heli != null ) { Reply( p, L1( p, "There is already a helicopter: {0}. /heli stop removes it.", MapCell( _pos ) ) ); return; }
		if ( _state != "" ) Clear();
		Arrive( arg == "here" ? (Vector3?)p.WorldPosition : null );
		Reply( p, L3( p, "Apache inbound: {0}, {1} m {2}.", MapCell( _pos ), Meters( p.WorldPosition, _pos ).ToString( "#,0" ), Compass( p.WorldPosition, _pos ) ) );
	}

	// ------------------------------------------------------------------ arrival and patrol

	void Arrive( Vector3? near )
	{
		Plan();
		_round++;
		BuildRoute( near );

		var first = _route[0];
		var from = Rotation.FromYaw( Game.Random.Float( 0f, 360f ) ).Forward;
		_pos = first + from * 1200f * Meter;
		_pos = _pos.WithZ( Ground( _pos ) + _config.PatrolHeight * Meter );
		_exit = first - from * 1500f * Meter;
		_goal = first;
		_yaw = Rotation.LookAt( (first - _pos).WithZ( 0f ) ).Yaw();
		_body = _bodyMax; _main = _mainMax; _tail = _tailMax;
		_vel = Rotation.FromYaw( _yaw ).Forward * _config.Speed * Meter;
		_climb = 0f; _pitch = 0f; _roll = 0f;
		_yawTries = 0;
		_watch = null; _engageAt = 0f; _yawRate = 0f; _damageLevel = 0; _smokeNext = 0f;
		_target = null;
		_angry.Clear();
		_warnings.Clear();
		_leaveAt = RealTime.Now + Math.Max( 1f, _config.PatrolMinutes ) * 60f;
		_nextRockets = RealTime.Now + _config.RocketIntervalSeconds;
		_state = "patrol";

		_heli = SpawnProp( _config.Model, _pos, _yaw + _config.ModelYaw );
		SetPropLook( _heli, "#ffffff", _config.ModelScale );
		SetPropHealth( _heli, 1000000f );
		_rotor = _config.RotorModel != "" ? SpawnProp( _config.RotorModel, _pos + Nose() * _mainHub * _config.ModelScale, _yaw, true, 0f, 90f ) : null;
		_tailRotor = _config.TailRotorModel != "" ? SpawnProp( _config.TailRotorModel, _pos + Nose() * _tailHub * _config.ModelScale, _yaw ) : null;
		foreach ( var r in new[] { _rotor, _tailRotor } )
		{
			if ( r == null ) continue;
			SetPropLook( r, "#ffffff", _config.ModelScale );
			SetPropHealth( r, 1000000f );
		}
		if ( _config.EngineSound != "" ) SetPropSound( _heli, _config.EngineSound, _config.EngineMeters );
		_far = null;
		if ( _config.EngineFarSound != "" )
		{
			_far = SpawnProp( SmallModel, _pos, 0f, false );
			if ( _far != null )
			{
				SetPropLook( _far, "#000000", 0.05f );
				SetPropSound( _far, _config.EngineFarSound, _config.EngineFarMeters );
			}
		}
		SetLight( _heli, "#ff3030", 4f );
		foreach ( var p in Players ) ShowIcon( p );
		foreach ( var p in Players ) Notify( p, new PluginNotice { Style = "banner", Place = "top", Title = "Apache", Text = L( p, "An attack helicopter is entering the island" ), Icon = _config.Icon, Color = _config.Color, Seconds = 8, Sound = "plugin_siren" } );
	}

	public override void OnPlayerConnected( RustPlayer player ) => ShowIcon( player );

	void ShowIcon( RustPlayer p )
	{
		if ( _state == "" ) return;
		if ( _heli != null && _state != "wreck" )
			SetMapIcon( p, "apache", _heli, new PluginMapIcon { Icon = _config.Icon, Color = _config.Color, Size = 28, Label = "Apache" } );
		else if ( _state == "wreck" )
			SetMapIcon( p, "apache", _wreckAt, new PluginMapIcon { Icon = _crates.Count > 0 ? "local_fire_department" : "inventory_2", Color = "#ff8a2a", Size = 24, Label = _crates.Count > 0 ? L( p, "Helicopter wreck (burning)" ) : L( p, "Helicopter wreck" ) } );
	}

	// The tail boom reaches 390 units out on one side; nothing else does at that distance.
	// Casts a ray straight down on four sides: only the tail side hits the model, and the nose is opposite.
	void FindNose()
	{
		_yawTries++;
		var at = _heli.WorldPosition;
		var heading = _heli.WorldRotation.Yaw();
		var reach = 390f * Math.Max( 0.05f, _config.ModelScale );
		int hits = 0;
		float tail = 0f;
		for ( int k = 0; k < 4; k++ )
		{
			var side = at + Rotation.FromYaw( heading + k * 90f ).Forward * reach;
			var tr = Scene.Trace.Ray( side + Vector3.Up * 600f, side + Vector3.Down * 600f ).Run();
			if ( !tr.Hit || tr.GameObject == null ) continue;
			var g = tr.GameObject;
			int depth = 0;
			while ( g != null && g != _heli && depth < 12 ) { g = g.Parent; depth++; }
			if ( g == _heli ) { hits++; tail = k * 90f; }
		}
		if ( hits != 1 )
		{
			if ( _yawTries == 60 ) Puts( "Could not find the model's nose, set it with /heli yaw" );
			return;
		}
		var fix = _config.ModelYaw - ( tail + 180f );
		while ( fix > 180f ) fix -= 360f;
		while ( fix <= -180f ) fix += 360f;
		_yawTries = 60;
		_config.AutoYaw = false;
		if ( Math.Abs( fix - _config.ModelYaw ) > 1f )
		{
			Puts( $"Model nose was {tail + 180f:0} degrees off, ModelYaw {_config.ModelYaw:0} -> {fix:0}" );
			_config.ModelYaw = fix;
		}
		else Puts( "Model nose faces forward" );
		SaveConfig( _config );
	}

	void Tick()
	{
		var now = RealTime.Now;
		TickRockets();
		TickFires();
		if ( _state == "" )
		{
			if ( _config.MinMinutes <= 0f || now < _next ) return;
			if ( PlayerCount >= _config.MinPlayers ) Arrive( null );
			else _next = now + 60f;
			return;
		}
		if ( _state == "wreck" ) { TickWreck(); return; }
		if ( _state == "crash" ) return;
		if ( _heli == null || !_heli.IsValid ) { Clear(); return; }

		if ( _config.AutoYaw && _yawTries < 60 ) FindNose();
		if ( _state != "leave" && now >= _leaveAt ) Leave();
		if ( _state != "leave" ) Choose();

		Vector3 goal;
		float height;
		if ( _watch != null && (!Fair( _watch ) || now >= _watchUntil) ) _watch = null;
		if ( _state == "fight" && _target != null && now < _engageAt )
		{
			// a new target: stop where it is and stare at it first
			goal = _holdAt;
			height = Math.Max( _config.FightHeight, (_pos.z - Ground( _pos )) / Meter );
		}
		else if ( _state != "fight" && _state != "leave" && _watch != null )
		{
			// someone is being warned: hover and watch them
			goal = _holdAt;
			height = Math.Max( _config.HoverHeight, Math.Min( _config.PatrolHeight, (_pos.z - Ground( _pos )) / Meter ) );
		}
		else if ( _state == "fight" && _target != null )
		{
			_orbit += Step * _config.Speed * 0.6f / Math.Max( 10f, _config.OrbitMeters ) * 57.3f;
			goal = _target.WorldPosition + Rotation.FromYaw( _orbit ).Forward * _config.OrbitMeters * Meter;
			height = _config.FightHeight;
		}
		else if ( _state == "leave" )
		{
			goal = _exit;
			height = _config.PatrolHeight;
			if ( Meters( _pos, _exit ) < 60 ) { Tell( "The Apache has left the island." ); Clear(); return; }
		}
		else
		{
			goal = _goal;
			height = _config.PatrolHeight;
			var hover = _hover.Count > 0 && _hover[0];
			if ( hover && Flat( _pos, _goal ) < 150f ) height = _config.HoverHeight;
			if ( hover && _hoverUntil > 0f )
			{
				// over the place: a slow figure eight around it, the goal running a little ahead
				if ( now >= _hoverUntil ) NextGoal();
				else
				{
					var r = _config.HoverEightMeters * Meter;
					_eight += Step * Math.Max( 4f, _config.Speed * 0.55f ) * Meter / Math.Max( 1f, r * 1.2f );
					var t = _eight + 0.6f;
					var local = new Vector3( (float)Math.Sin( t ) * r, (float)Math.Sin( t ) * (float)Math.Cos( t ) * r, 0f );
					goal = _goal + Rotation.FromYaw( _eightYaw ) * local;
				}
			}
			else if ( Flat( _pos, _goal ) < (hover ? 60f : 60f) )
			{
				if ( !hover ) NextGoal();
				else { _hoverUntil = now + _config.HoverSeconds; _eight = 0f; _eightYaw = _yaw; }
			}
		}
		Fly( goal, height );
		Lamp();
		DamageLook();
		if ( _state == "fight" && now >= _engageAt ) Attack();
	}

	/// <summary>The patrol: the patrol points (or the rad towns) in a random order, with a stretch of a ring around the island between two.</summary>
	void BuildRoute( Vector3? near )
	{
		_route.Clear(); _hover.Clear(); _hoverUntil = 0f;
		var stops = new List<Vector3>();
		foreach ( var pt in _config.PatrolPoints ) stops.Add( pt.Position );
		var towns = new List<Vector3>();
		foreach ( var name in PlaceNames )
		{
			var at = FindPlace( name );
			if ( at != null ) towns.Add( at.Value );
		}
		if ( stops.Count == 0 ) stops.AddRange( towns );
		for ( var i = stops.Count - 1; i > 0; i-- ) { var j = Game.Random.Int( 0, i ); var t = stops[i]; stops[i] = stops[j]; stops[j] = t; }
		if ( near != null ) stops.Insert( 0, near.Value );
		if ( stops.Count == 0 ) stops.Add( Vector3.Zero );

		// the ring around the island: from the middle of every known place, past the farthest one
		var all = new List<Vector3>( stops );
		all.AddRange( towns );
		var center = Vector3.Zero;
		foreach ( var at in all ) center += at;
		center /= all.Count;
		var radius = 0f;
		foreach ( var at in all ) radius = Math.Max( radius, (at - center).WithZ( 0f ).Length );
		radius = Math.Max( 600f * Meter, radius + _config.RingMarginMeters * Meter );
		var ring = Math.Max( 8, stops.Count * 2 );
		var angle = Game.Random.Float( 0f, 360f );

		foreach ( var at in stops )
		{
			_route.Add( at ); _hover.Add( true );
			if ( !_config.AroundIsland ) continue;
			for ( var k = 0; k < 2; k++ )
			{
				angle += 360f / ring;
				_route.Add( (center + Rotation.FromYaw( angle ).Forward * radius).WithZ( 0f ) ); _hover.Add( false );
			}
		}
	}

	void NextGoal()
	{
		_hoverUntil = 0f;
		if ( _route.Count > 1 )
		{
			_route.Add( _route[0] ); _route.RemoveAt( 0 );
			_hover.Add( _hover[0] ); _hover.RemoveAt( 0 );
		}
		var spot = _hover[0] ? FreeSpot( _route[0], 150f ) : null;
		_goal = spot ?? _route[0];
	}

	float Flat( Vector3 a, Vector3 b ) => (a - b).WithZ( 0f ).Length / Meter;

	void Leave()
	{
		_state = "leave";
		_target = null;
		var center = Vector3.Zero;
		foreach ( var at in _route ) center += at;
		center /= Math.Max( 1, _route.Count );
		var dir = (_pos - center).WithZ( 0f );
		if ( dir.Length < 1f ) dir = Rotation.FromYaw( _yaw ).Forward;
		_exit = _pos + dir.Normal * 1500f * Meter;
		Tell( "The Apache has finished its patrol and is leaving." );
	}

	/// <summary>One step of flight: speed changes slowly, height stays smooth, it banks in turns and dips its nose to speed up.</summary>
	void Fly( Vector3 goal, float height )
	{
		var flat = (goal - _pos).WithZ( 0f );
		var dist = flat.Length;
		var speed = _config.Speed * Meter * (_state == "leave" ? 1.4f : 1f);
		// desired velocity: full speed, slowing down over the last meters
		var want = dist > 1f ? flat / dist * Math.Min( speed, dist * 0.6f ) : Vector3.Zero;
		var dv = want - _vel;
		var accel = Math.Max( 1f, _config.Acceleration ) * Meter * Step;
		if ( dv.Length > accel ) dv = dv.Normal * accel;
		_vel += dv;
		var next = _pos + _vel * Step;

		// height: look a little ahead, follow it smoothly
		var ahead = _vel.Length > 10f ? next + _vel.Normal * 40f * Meter : next;
		var ground = Math.Max( Ground( next ), Ground( ahead ) );
		var targetZ = ground + height * Meter;
		var climb = Math.Clamp( (targetZ - _pos.z) * 0.6f, -4f * Meter, 7f * Meter );
		_climb += (climb - _climb) * 0.2f;
		next = next.WithZ( _pos.z + _climb * Step );

		// heading: the prey while shooting, otherwise where it flies
		var face = Rotation.FromYaw( _yaw ).Forward;
		if ( _state == "fight" && _target != null && (Meters( _pos, _target.WorldPosition ) <= _config.GunMeters || RealTime.Now < _engageAt) ) face = (_target.WorldPosition - next).WithZ( 0f );
		else if ( _watch != null && _state != "fight" && _state != "leave" ) face = (_watch.WorldPosition - next).WithZ( 0f );
		else if ( _vel.Length > 2f * Meter ) face = _vel.WithZ( 0f );
		var turn = AngleDiff( Rotation.LookAt( face ).Yaw(), _yaw );
		var rate = Math.Clamp( turn * 1.2f, -_config.TurnDegreesPerSecond, _config.TurnDegreesPerSecond );
		if ( _tail <= 0f ) rate = 120f;   // no tail rotor: it spins around
		_yawRate += (rate - _yawRate) * 0.3f;
		rate = _yawRate;
		_yaw += rate * Step;

		// lean: nose down with forward speed, sideways with side speed and turning
		var fwd = Vector3.Dot( _vel, Rotation.FromYaw( _yaw ).Forward ) / Math.Max( 1f, speed );
		var side = Vector3.Dot( _vel, Rotation.FromYaw( _yaw ).Right ) / Math.Max( 1f, speed );
		var wantPitch = Math.Clamp( fwd, -1f, 1f ) * _config.MaxPitch;
		var wantRoll = Math.Clamp( side * _config.MaxRoll + rate * 0.25f, -_config.MaxRoll, _config.MaxRoll ) * _config.RollSign;
		_pitch += (wantPitch - _pitch) * 0.1f;
		_roll += (wantRoll - _roll) * 0.1f;

		var moved = next - _pos;
		_pos = next;
		// a move lasts a little longer than a step, so it never halts between two; it aims as far ahead as it lasts,
		// so when the next one takes over the prop is where the helicopter is and its speed does not jump
		var lead = Step * 0.3f;
		var showPos = _pos + moved / Step * lead;
		var show = Rotation.From( _pitch, _yaw + rate * lead, _roll );
		Place( _heli, showPos, show * Rotation.FromYaw( _config.ModelYaw ), Step * 1.3f, 0f );
		MoveRotors( showPos, show, Step * 1.3f );
		if ( _far != null ) MoveProp( _far, showPos, 0f, Step * 1.3f );
	}

	/// <summary>The helicopter's attitude: heading, nose tilt and bank.</summary>
	Rotation Nose() => Rotation.From( _pitch, _yaw, _roll );

	void Place( GameObject prop, Vector3 at, Rotation rot, float seconds, float spin )
	{
		var a = rot.Angles();
		MoveProp( prop, at, a.yaw, seconds, spin, a.pitch, a.roll );
	}

	// A move's spin turns the prop around its own Y axis. Each move jumps back by spin x seconds at its start:
	// a whole number of blade gaps (90 degrees, four blades), so the jump does not show.
	void MoveRotors( Vector3 at, Rotation nose, float seconds )
	{
		var scale = _config.ModelScale;
		if ( _rotor != null ) Place( _rotor, at + nose * _mainHub * scale, nose * Rotation.FromRoll( 90f ), seconds, 270f / seconds );
		if ( _tailRotor != null ) Place( _tailRotor, at + nose * _tailHub * scale, nose, seconds, 360f / seconds );
	}

	bool Night() => _config.NightFrom > _config.NightTo ? Hour >= _config.NightFrom || Hour < _config.NightTo : Hour >= _config.NightFrom && Hour < _config.NightTo;

	/// <summary>The searchlight: a light a few meters over the ground it looks at, under the helicopter or on its target.</summary>
	void Lamp()
	{
		var on = _config.SearchLight && Night();
		if ( !on ) { RemoveLamp(); return; }
		var aim = _state == "fight" && _target != null ? _target.WorldPosition : _pos + _vel * 1.5f;
		var at = aim.WithZ( Math.Min( Ground( aim ) + 7f * Meter, _pos.z - 3f * Meter ) );
		if ( _lamp == null )
		{
			_lamp = SpawnProp( SmallModel, at, 0f, false );
			if ( _lamp == null ) return;
			SetPropLook( _lamp, "#000000", 0.05f );
			SetLight( _lamp, _config.SearchLightColor, Math.Clamp( _config.SearchLightMeters, 1f, 30f ), 12f );
			return;
		}
		MoveProp( _lamp, at, 0f, Step * 1.3f );
	}

	void RemoveLamp()
	{
		if ( _lamp != null ) RemoveProp( _lamp );
		_lamp = null;
	}

	/// <summary>A glowing tracer from the gun to where the shot lands: a tiny prop that leaves a trail of light.</summary>
	void Tracer( Vector3 from, Vector3 to )
	{
		if ( !_config.Tracers ) return;
		var model = _config.TracerModel != "" ? _config.TracerModel : SmallModel;
		var dir = Rotation.LookAt( to - from );
		var bullet = SpawnProp( model, from, dir.Yaw(), false, dir.Pitch() );
		if ( bullet == null ) return;
		if ( _config.TracerModel != "" ) SetPropLook( bullet, "#ffffff", _config.TracerScale );
		else SetPropLook( bullet, _config.TracerColor, 0.05f );
		var seconds = Math.Clamp( Meters( from, to ) / Math.Max( 50f, _config.TracerSpeed ), 0.05f, 0.6f );
		After( 0.05f, () =>
		{
			if ( bullet == null || !bullet.IsValid ) return;
			MoveProp( bullet, to, dir.Yaw(), seconds, 0f, dir.Pitch() );
		} );
		After( seconds + 0.1f, () => { if ( bullet != null && bullet.IsValid ) RemoveProp( bullet ); } );
	}

	void DropRotors()
	{
		if ( _far != null ) RemoveProp( _far );
		_far = null;
		if ( _rotor != null ) RemoveProp( _rotor );
		if ( _tailRotor != null ) RemoveProp( _tailRotor );
		_rotor = null; _tailRotor = null;
	}

	float AngleDiff( float a, float b )
	{
		var d = (a - b) % 360f;
		if ( d > 180f ) d -= 360f;
		if ( d < -180f ) d += 360f;
		return d;
	}

	float Ground( Vector3 at )
	{
		var trace = Scene.Trace.Ray( at.WithZ( 60000f ), at.WithZ( -5000f ) ).WithoutTags( "player", "trigger", "hostilebot", "animal", "ragdoll" );
		// its own props are solid: the rotors over it would read as ground and it would climb forever
		if ( _heli != null ) trace = trace.IgnoreGameObjectHierarchy( _heli );
		if ( _rotor != null ) trace = trace.IgnoreGameObjectHierarchy( _rotor );
		if ( _tailRotor != null ) trace = trace.IgnoreGameObjectHierarchy( _tailRotor );
		if ( _lamp != null ) trace = trace.IgnoreGameObjectHierarchy( _lamp );
		if ( _far != null ) trace = trace.IgnoreGameObjectHierarchy( _far );
		var tr = trace.Run();
		return tr.Hit ? Math.Max( tr.HitPosition.z, 0f ) : 0f;
	}

	// ------------------------------------------------------------------ targets

	bool Visible( RustPlayer p )
	{
		var tr = Scene.Trace.Ray( _pos + Vector3.Down * 120f, p.WorldPosition + Vector3.Up * 50f ).WithoutTags( "player", "hostilebot", "trigger", "animal", "ragdoll" ).IgnoreGameObjectHierarchy( _heli ).Run();
		return !tr.Hit;
	}

	/// <summary>Inside a base: a building piece over their head (a ceiling or a roof).</summary>
	bool InBase( RustPlayer p )
	{
		var head = p.WorldPosition + Vector3.Up * 60f;
		var tr = Scene.Trace.Ray( head, head + Vector3.Up * 12f * Meter ).WithoutTags( "player", "hostilebot", "trigger", "animal", "ragdoll" ).Run();
		if ( !tr.Hit || tr.GameObject == null ) return false;
		var g = tr.GameObject;
		for ( var i = 0; i < 6 && g != null; i++ )
		{
			if ( PlacedItem( g ) != null ) return true;
			g = g.Parent;
		}
		return false;
	}

	/// <summary>Stop and stare at a player for a while (warnings).</summary>
	void Watch( RustPlayer p, float seconds )
	{
		if ( _watch == null ) _holdAt = _pos;
		_watch = p;
		_watchUntil = RealTime.Now + seconds;
	}

	/// <summary>A new target: it stops and stares before the attack.</summary>
	void Engage( RustPlayer p, float seconds )
	{
		if ( _target == p ) return;
		_holdAt = _pos;
		_engageAt = RealTime.Now + Math.Max( 0f, seconds );
	}

	/// <summary>Damage shows: a smoke trail below 60 % of the body's health, black smoke and flames below 35 %, a big fire below 15 %.</summary>
	void DamageLook()
	{
		var health = _bodyMax > 0f ? _body / _bodyMax : 1f;
		var rotors = (_main <= 0f ? 1 : 0) + (_tail <= 0f ? 1 : 0);
		var level = health < 0.15f ? 3 : health < 0.35f ? 2 : health < 0.6f || rotors > 0 ? 1 : 0;
		if ( level != _damageLevel )
		{
			_damageLevel = level;
			_smokeNext = 0f;
			SetPropFire( _heli, level >= 3 ? 3f : level >= 2 ? 1.2f : 0f, false, 0.6f );
			SetPropSmoke( _heli, level >= 2 ? 10f : 0f );
			if ( level >= 2 ) PlayEffect( new PluginEffect { Name = "Explosion" }, _pos, Vector3.Zero, 600f );
		}
		if ( level == 0 || RealTime.Now < _smokeNext ) return;
		_smokeNext = RealTime.Now + 9f;
		PlayEffect( new PluginEffect
		{
			Image = "smoke", Color = level >= 2 ? "#151515" : "#4a4a4a", Seconds = 10f, Count = level >= 2 ? 40 : 20,
			Size = level >= 2 ? 3f : 2f, Life = level >= 2 ? 6f : 4f, Speed = 1f, Gravity = -0.15f, Opacity = 0.85f, Trail = true
		}, _heli, Vector3.Up * 60f, Vector3.Up, 800f );
	}

	/// <summary>A gun in hand.</summary>
	bool Armed( RustPlayer p )
	{
		var item = p.Inventory.ActiveItem;
		return item != null && item.IsFirearm;
	}

	/// <summary>Armed players it can see get a warning, then a last warning; one who still holds the gun becomes a target.</summary>
	void Warn()
	{
		var now = RealTime.Now;
		foreach ( var p in Players )
		{
			if ( !Fair( p ) || Angry( p ) ) continue;
			ApacheHeliWarning w = null;
			_warnings.TryGetValue( p.SteamId, out w );
			var armed = Armed( p );
			var near = Meters( _pos, p.WorldPosition ) <= _config.SightMeters;
			if ( near && (armed || w != null) && InBase( p ) )
			{
				// at home: none of its business. Back outside with the gun, they get the last warning
				if ( w != null && w.Calm <= 0f )
				{
					w.Calm = now;
					if ( _watch == p ) _watch = null;
					CloseNotice( p, "apache_warn" );
				}
				if ( w != null && now - w.Calm > _config.WarnMemorySeconds ) _warnings.Remove( p.SteamId );
				continue;
			}
			if ( armed && near && Visible( p ) )
			{
				if ( w == null )
				{
					w = new ApacheHeliWarning { Stage = 1, At = now };
					_warnings[p.SteamId] = w;
					WarnPlayer( p, 1 );
					Watch( p, _config.WarnSeconds + _config.FinalWarnSeconds + 2f );
				}
				else if ( w.Calm > 0f )
				{
					w.Calm = 0f; w.Stage = 2; w.At = now;
					WarnPlayer( p, 2 );
					Watch( p, _config.FinalWarnSeconds + 2f );
				}
				else if ( w.Stage == 1 && now - w.At >= _config.WarnSeconds )
				{
					w.Stage = 2; w.At = now;
					WarnPlayer( p, 2 );
				}
				else if ( w.Stage == 2 && now - w.At >= _config.FinalWarnSeconds )
				{
					_warnings.Remove( p.SteamId );
					_angry[p.SteamId] = now;
					Notify( p, new PluginNotice { Id = "apache_warn", Style = "banner", Place = "top", Title = "APACHE", Text = L( p, "You were warned. Engaging." ), Icon = "gps_fixed", Color = "#ff3030", Seconds = 4 } );
				}
			}
			else if ( w != null )
			{
				if ( !armed && w.Calm <= 0f )
				{
					w.Calm = now;
					if ( _watch == p ) _watchUntil = Math.Min( _watchUntil, now + 4f );
					Notify( p, new PluginNotice { Id = "apache_warn", Title = "APACHE", Text = L( p, "Weapon lowered. Keep it down." ), Icon = "check", Color = "#7fd46a", Seconds = 4 } );
				}
				if ( w.Calm > 0f && now - w.Calm > _config.WarnMemorySeconds ) _warnings.Remove( p.SteamId );
			}
		}
	}

	void WarnPlayer( RustPlayer p, int stage )
	{
		var last = stage == 2;
		var seconds = last ? _config.FinalWarnSeconds : _config.WarnSeconds;
		Notify( p, new PluginNotice
		{
			Id = "apache_warn", Style = "banner", Place = "top",
			Title = last ? L( p, "APACHE: FINAL WARNING" ) : L( p, "APACHE: WARNING" ),
			Text = last ? L1( p, "Drop your weapon now or you will be shot ({0} s)", seconds.ToString( "0" ) ) : L1( p, "Put your weapon away or you will be shot ({0} s)", seconds.ToString( "0" ) ),
			Icon = "warning", Color = last ? "#ff3030" : "#ffb020", Seconds = Math.Max( 4f, seconds )
		} );
		var sound = last ? _config.FinalWarnSound : _config.WarnSound;
		if ( sound != "" ) PlaySound( p, sound );
	}

	bool Fair( RustPlayer p ) => p != null && p.IsValid && !p.IsDead && !p.IsFlying && RoomOf( p ) == null;

	bool Angry( RustPlayer p ) => _angry.ContainsKey( p.SteamId ) && _angry[p.SteamId] > RealTime.Now - _config.ForgetSeconds;

	void Choose()
	{
		Warn();
		// keep the current one while it is hostile (forgotten after 30 s without seeing it)
		if ( _target != null )
		{
			// killed: it is over, it does not wait for them at their bed
			if ( _target.IsDead ) _angry.Remove( _target.SteamId );
			var keep = Fair( _target ) && Meters( _pos, _target.WorldPosition ) < _config.SightMeters * 2f;
			if ( keep )
			{
				var seen = Visible( _target );
				if ( (seen || InBase( _target )) && Angry( _target ) ) _angry[_target.SteamId] = RealTime.Now;
				keep = Angry( _target );
			}
			if ( !keep ) { _target = null; if ( _burstLeft > 0 ) { _burstLeft = 0; _nextBurst = RealTime.Now + _config.BurstPauseSeconds; } }
		}
		if ( _target == null )
		{
			RustPlayer best = null;
			var bestMeters = 0;
			foreach ( var p in Players )
			{
				if ( !Fair( p ) ) continue;
				var meters = Meters( _pos, p.WorldPosition );
				var angry = Angry( p );
				if ( meters > _config.SightMeters * (angry ? 2f : 1f) ) continue;
				if ( !angry ) continue;
				if ( best == null || meters < bestMeters ) { best = p; bestMeters = meters; }
			}
			if ( best != null ) Engage( best, _config.EngageDelaySeconds );
			_target = best;
			if ( best != null ) _orbit = Rotation.LookAt( (_pos - best.WorldPosition).WithZ( 0f ) ).Yaw();
		}
		_state = _target != null ? "fight" : "patrol";
	}

	// ------------------------------------------------------------------ attack

	void Attack()
	{
		var now = RealTime.Now;
		var t = _target;
		var meters = Meters( _pos, t.WorldPosition );
		var seen = Visible( t );
		var inBase = InBase( t );

		// machine gun: bursts. A burst lasts as long as the gun sound (12 shots, 8 a second = 1.5 s) and, once started,
		// keeps firing to its end, so the shots and the sound stay together; out of sight its shots only miss.
		var inRange = seen && meters <= _config.GunMeters;
		if ( _burstLeft <= 0 && now >= _nextBurst && inRange )
		{
			_burstLeft = _config.BurstShots;
			var start = _pos + Vector3.Down * 80f + Rotation.FromYaw( _yaw ).Forward * 150f;
			if ( _config.GunSound != "" ) PlaySound( _config.GunSound, start, 250f );
			if ( _config.GunFarSound != "" ) PlaySound( _config.GunFarSound, start, 800f );
		}
		if ( _burstLeft > 0 )
		{
			var shots = Math.Min( _burstLeft, 2 );
			_burstLeft -= shots;
			if ( _burstLeft <= 0 ) _nextBurst = now + _config.BurstPauseSeconds;
			var muzzle = _pos + Vector3.Down * 80f + Rotation.FromYaw( _yaw ).Forward * 150f;
			PlayEffect( new PluginEffect { Name = "flash_tp", Scale = 2f }, muzzle, (t.WorldPosition - muzzle).Normal, 400f );
			var chance = inRange ? _config.GunHitChance * Math.Clamp( 1.2f - meters / Math.Max( 1f, _config.GunMeters ), 0.2f, 1f ) : 0f;
			for ( var i = 0; i < shots; i++ )
			{
				if ( Game.Random.Float( 0f, 1f ) < chance )
				{
					Tracer( muzzle, t.WorldPosition + Vector3.Up * 45f );
					t.TakeDamage( new RustLegacy.DamageInfo( _bulletDamage * _config.GunDamageOfM4, RustLegacy.DamageType.Bullet, _heli, t.WorldPosition ) );
					PlayEffect( new PluginEffect { Name = "Blood" }, t.WorldPosition + Vector3.Up * 45f );
				}
				else
				{
					var miss = t.WorldPosition + new Vector3( Game.Random.Float( -1f, 1f ), Game.Random.Float( -1f, 1f ), 0f ) * 3f * Meter;
					Tracer( muzzle, miss.WithZ( Ground( miss ) ) );
					PlayEffect( new PluginEffect { Name = "DirtImpact" }, miss.WithZ( Ground( miss ) ) );
				}
			}
		}

		// rockets: only at a player inside a base, a salvo now and then; the gun is for players in the open
		if ( !inBase ) _rocketsLeft = 0;
		if ( inBase && _rocketsLeft <= 0 && now >= _nextRockets && meters > 25 && meters < 160 )
		{
			_rocketsLeft = _config.Rockets;
			_nextRockets = now + _config.RocketIntervalSeconds;
		}
		if ( _rocketsLeft > 0 && now >= _nextRocket )
		{
			_rocketsLeft--;
			_nextRocket = now + 0.5f;
			_rocketCount++;
			var fire = _config.IncendiaryEvery > 0 && _rocketCount % _config.IncendiaryEvery == 0;
			var to = t.WorldPosition + new Vector3( Game.Random.Float( -1f, 1f ), Game.Random.Float( -1f, 1f ), 0f ) * 3f * Meter;
			to = to.WithZ( Ground( to ) );
			FireRocket( to, fire );
		}
	}

	void FireRocket( Vector3 to, bool fire )
	{
		var side = (_rocketCount % 2 == 0 ? 1f : -1f) * 90f;
		var from = _pos + Vector3.Down * 60f + Rotation.FromYaw( _yaw + side ).Forward * 100f;
		var rock = SpawnProp( SmallModel, from, _yaw, false );
		SetPropLook( rock, fire ? "#ff6020" : "#606060", 0.12f );
		SetPropFire( rock, 0.6f );
		if ( _config.RocketSound != "" ) PlaySound( _config.RocketSound, from, 500f );
		var r = new ApacheHeliRocket { Prop = rock, To = to, Fire = fire };
		_rockets.Add( r );
		var seconds = Math.Clamp( from.Distance( to ) / (90f * Meter), 0.4f, 2.5f );
		After( 0.1f, () => { if ( _rockets.Contains( r ) ) MoveProp( rock, to, _yaw, seconds ); } );
		After( 0.1f + seconds, () => { if ( _rockets.Contains( r ) ) Explode( r ); } );
	}

	void TickRockets()
	{
		for ( var i = _rockets.Count - 1; i >= 0; i-- )
			if ( _rockets[i].Prop == null || !_rockets[i].Prop.IsValid ) _rockets.RemoveAt( i );
	}

	void Explode( ApacheHeliRocket r )
	{
		_rockets.Remove( r );
		RemoveProp( r.Prop );
		Blast( r.To, _config.RocketMeters );
		Hurt( r.To, _config.RocketMeters, _config.RocketDamage );
		if ( r.Fire ) StartFire( r.To, _config.FireSeconds );
	}

	void Blast( Vector3 at, float meters ) => RustLegacy.Protection.Explode( Scene, at + Vector3.Up * 20f, meters * Meter, 0f, null, Rotation.Identity );

	/// <summary>Explosion: full damage at the center, none at the edge.</summary>
	void Hurt( Vector3 at, float around, float damage )
	{
		foreach ( var p in Players )
		{
			if ( !Fair( p ) ) continue;
			var meters = p.WorldPosition.Distance( at ) / Meter;
			if ( meters >= around ) continue;
			p.TakeDamage( new RustLegacy.DamageInfo( damage * (1f - meters / around), RustLegacy.DamageType.Explosion, _heli, at ) );
		}
	}

	void StartFire( Vector3 at, float seconds )
	{
		var prop = SpawnProp( SmallModel, at, 0f, false );
		SetPropLook( prop, "#202020", 0.15f );
		SetPropFire( prop, 2.5f, true, 0.6f );
		SetLight( prop, "#ff8a2a", 6f );
		_fires.Add( new ApacheHeliFire { Prop = prop, At = at, Until = RealTime.Now + seconds } );
	}

	void TickFires()
	{
		for ( var i = _fires.Count - 1; i >= 0; i-- )
		{
			var f = _fires[i];
			if ( RealTime.Now >= f.Until ) { RemoveProp( f.Prop ); _fires.RemoveAt( i ); continue; }
			foreach ( var p in Players )
				if ( Fair( p ) && p.WorldPosition.Distance( f.At ) < 2.5f * Meter ) p.TakeDamage( new RustLegacy.DamageInfo( _config.FireDamage * Step, RustLegacy.DamageType.Generic ) );
		}
	}

	// ------------------------------------------------------------------ damage

	public override void OnPropDamaged( GameObject prop, RustPlayer attacker, RustLegacy.DamageInfo info )
	{
		if ( prop == null ) return;
		if ( _state == "wreck" && prop == _heli ) { Salvage( attacker ); return; }
		var onRotor = prop == _rotor && _rotor != null;
		var onTail = prop == _tailRotor && _tailRotor != null;
		if ( prop != _heli && !onRotor && !onTail || _state == "" || _state == "crash" ) return;
		SetPropHealth( prop, 1000000f );   // we keep the health ourselves
		var scale = info.Type == RustLegacy.DamageType.Explosion ? _config.ExplosionScale : info.Type == RustLegacy.DamageType.Melee ? _config.MeleeScale : _config.BulletScale;
		var amount = info.Amount * scale;
		if ( amount <= 0f ) return;

		var local = Nose().Inverse * (info.Position - _pos) / Math.Max( 0.01f, _config.ModelScale );
		// an explosion always counts on the body, also on a rotor: the number of rockets it takes does not depend on where they hit
		var aimed = info.Type != RustLegacy.DamageType.Explosion;
		if ( _main > 0f && aimed && (onRotor || !onTail && local.z > _config.MainRotorAboveZ) )
		{
			_main -= amount;
			if ( _main <= 0f )
			{
				_main = 0f;
				if ( _rotor != null ) { RemoveProp( _rotor ); _rotor = null; }
				Tell( "The Apache's main rotor is shattered!" );
			}
		}
		else if ( _tail > 0f && aimed && (onTail || local.x < _config.TailRotorBehindX) )
		{
			_tail -= amount;
			if ( _tail <= 0f )
			{
				_tail = 0f;
				if ( _tailRotor != null ) { RemoveProp( _tailRotor ); _tailRotor = null; }
				Tell( "The Apache's tail rotor is shattered, it is losing control!" );
			}
		}
		else _body -= amount;

		if ( attacker != null )
		{
			_angry[attacker.SteamId] = RealTime.Now;
			if ( _state != "leave" && (_target == null || !Visible( _target )) )
			{
				if ( _target != attacker ) Engage( attacker, _config.EngageDelaySeconds * 0.5f );
				_target = attacker; _state = "fight";
			}
		}

		var rotorsDown = _config.CrashNeedsBothRotors ? _main <= 0f && _tail <= 0f : _main <= 0f || _tail <= 0f;
		if ( _body <= 0f || rotorsDown ) Crash( attacker );
	}

	// ------------------------------------------------------------------ crash, crates, wreck

	void Crash( RustPlayer killer )
	{
		_state = "crash";
		_target = null;
		if ( killer != null ) foreach ( var p in Players ) Reply( p, L1( p, "{0} shot down the Apache!", $"<color={_config.Color}>{killer.DisplayName}</color>" ) );
		else Tell( "The Apache is going down!" );
		SetPropFire( _heli, _config.WreckFireMeters );
		SetPropSmoke( _heli, 0f );
		PlayEffect( new PluginEffect { Name = "Explosion" }, _pos, Vector3.Zero, 1000f );
		PlayEffect( new PluginEffect { Name = "metal_wall_debris", Scale = 1.5f }, _pos, Vector3.Zero, _config.EffectMeters );
		if ( _config.ExplosionSound != "" ) PlaySound( _config.ExplosionSound, _pos, 1500f );
		PlayEffect( new PluginEffect { Image = "smoke", Color = "#111111", Seconds = 8f, Count = 20, Size = 3f, Life = 4f, Speed = 1f, Gravity = -0.2f, Trail = true }, _heli, Vector3.Zero, Vector3.Up, 1000f );
		var ahead = _pos + Rotation.FromYaw( _yaw ).Forward * 40f * Meter + Rotation.FromYaw( _yaw + 90f ).Forward * Game.Random.Float( -20f, 20f ) * Meter;
		var spot = FreeSpot( ahead, 40f ) ?? ahead.WithZ( Ground( ahead ) );
		var seconds = Math.Clamp( (_pos.z - spot.z) / (25f * Meter), 2.5f, 7f );
		var round = _round;
		DropRotors();
		RemoveLamp();
		Place( _heli, spot + Vector3.Up * 40f, Rotation.From( 15f, _yaw, 25f ) * Rotation.FromYaw( _config.ModelYaw ), seconds, 240f );
		After( seconds, () => { if ( _round == round && _state == "crash" ) Impact( spot ); } );
	}

	void Impact( Vector3 spot )
	{
		_state = "wreck";
		_wreckAt = spot;
		_pos = spot;
		_wreckHot = RealTime.Now + _config.WreckFireSeconds;
		_wreckGone = RealTime.Now + Math.Max( 1f, _config.WreckStayMinutes ) * 60f;
		Place( _heli, spot + Vector3.Up * 40f, Rotation.From( 8f, _yaw, 18f ) * Rotation.FromYaw( _config.ModelYaw ), 0.2f, 0f );
		SetPropLook( _heli, "#3a3a3a", _config.ModelScale );
		SetPropSound( _heli, "blaze_loop", 200f );
		SetLight( _heli, "#ff8a2a", 20f );
		SetPropHealth( _heli, 1000000f );
		PlaySound( "meteor_impact", spot, 2000f );
		if ( _config.ExplosionSound != "" ) PlaySound( _config.ExplosionSound, spot, 1500f );
		Boom( spot );
		Hurt( spot, _config.CrashMeters, _config.CrashDamage );

		// the wreck's own fire and smoke once the first blast is past
		var r = _round;
		After( 0.5f, () =>
		{
			if ( _round != r || _heli == null || !_heli.IsValid ) return;
			SetPropFire( _heli, _config.WreckFireMeters, _config.FireClings );
			if ( _config.WreckSmokeSeconds > 0f ) SetPropSmoke( _heli, _config.WreckSmokeMeters );
		} );
		if ( _config.WreckSmokeSeconds > 0f ) After( 0.5f + _config.WreckSmokeSeconds, () => { if ( _round == r && _heli != null && _heli.IsValid ) SetPropSmoke( _heli, 0f ); } );
		for ( var i = 0; i < _config.Crates; i++ )
		{
			var n = i;
			After( 0.6f + n * _config.CrateGapSeconds, () => { if ( _round == r ) DropCrate( spot, n ); } );
		}
		After( Math.Max( 5f, _config.CrateFireSeconds ), () => { if ( _round == r ) OpenCrates(); } );
	}

	/// <summary>The explosion. Blast already draws the game's own explosion with its sound: no second one over it. The rest comes in the next moments,
	/// not all in one frame.</summary>
	void Boom( Vector3 spot )
	{
		var round = _round;
		Blast( spot + Vector3.Up * 40f, 8f );
		After( 0.1f, () =>
		{
			if ( _round != round ) return;
			if ( _config.DebrisScale > 0f ) PlayEffect( new PluginEffect { Name = "metal_wall_debris", Scale = _config.DebrisScale }, spot + Vector3.Up * 40f, Vector3.Zero, _config.EffectMeters );
			if ( _config.FireballParticles > 0 ) PlayEffect( new PluginEffect { Image = "fire", Color = "#ff8a2a", Count = _config.FireballParticles, Size = 1.5f, Life = 1.2f, Speed = 14f, Gravity = 0.6f, Radius = 2f }, spot + Vector3.Up * 60f, Vector3.Up, _config.EffectMeters );
		} );
		After( 0.25f, () =>
		{
			if ( _round == round && _config.DustScale > 0f ) PlayEffect( new PluginEffect { Name = "SupplyImpactSmoke", Scale = _config.DustScale }, spot, Vector3.Zero, _config.EffectMeters );
		} );
		for ( var i = 0; i < _config.ExtraBlasts; i++ )
		{
			var at = spot + Rotation.FromYaw( i * 120f ).Forward * 4f * Meter;
			After( _config.BlastGapSeconds * (i + 1), () => { if ( _round == round ) Blast( at, 5f ); } );
		}
	}

	/// <summary>One of the burning crates around the wreck.</summary>
	void DropCrate( Vector3 spot, int i )
	{
		var near = spot + Rotation.FromYaw( i * 360f / _config.Crates + Game.Random.Float( -20f, 20f ) ).Forward * Game.Random.Float( 7f, 12f ) * Meter;
		var at = FreeSpot( near, 4f ) ?? near.WithZ( Ground( near ) );
		var crate = SpawnProp( CrateModel, at + Vector3.Up * 10f, Game.Random.Float( 0f, 360f ) );
		SetPropFire( crate, _config.CrateFireMeters, _config.FireClings, 0.5f );
		_crates.Add( new ApacheHeliCrate { Prop = crate, At = at } );
		if ( i == 0 ) foreach ( var p in Players ) ShowIcon( p );
	}

	/// <summary>The crates' fire goes out: loot crates take their place.</summary>
	void OpenCrates()
	{
		var r = _round;
		for ( var i = 0; i < _crates.Count; i++ )
		{
			var c = _crates[i];
			After( i * _config.CrateGapSeconds, () => { if ( _round == r ) OpenCrate( c ); } );
		}
	}

	void OpenCrate( ApacheHeliCrate c )
	{
		if ( !_crates.Remove( c ) ) return;
		RemoveProp( c.Prop );
		var bag = SpawnLootBag( c.At + Vector3.Up * 10f, "Helicopter Crate", "", Math.Max( 60f, _config.WreckStayMinutes * 60f ), _config.CrateSlots, CrateModel );
		if ( bag != null ) { Fill( bag ); _bags.Add( bag ); }
		if ( _crates.Count > 0 ) return;
		// the last one: tell the players
		foreach ( var p in Players )
		{
			ShowIcon( p );
			if ( Meters( p.WorldPosition, _wreckAt ) < 250 ) Notify( p, new PluginNotice { Title = L( p, "The helicopter crates have cooled" ), Text = L( p, "They can be opened now" ), Icon = "inventory_2", Color = "#ff8a2a", Seconds = 6, Sound = "plugin_start" } );
		}
	}

	void Fill( ItemContainer bag )
	{
		var pool = new List<ApacheHeliLoot>();
		foreach ( var l in _config.Loot ) if ( ItemDatabase.Find( l.Item ) != null ) pool.Add( l );
		var want = Game.Random.Int( Math.Max( 1, _config.ItemsPerCrateMin ), Math.Max( _config.ItemsPerCrateMin, _config.ItemsPerCrateMax ) );
		var given = 0;
		for ( var tries = 0; tries < 60 && given < want && pool.Count > 0; tries++ )
		{
			var i = Game.Random.Int( 0, pool.Count - 1 );
			var l = pool[i];
			if ( Game.Random.Float( 0f, 1f ) > l.Chance ) continue;
			Give( bag, l.Item, Game.Random.Int( Math.Max( 1, l.Min ), Math.Max( l.Min, l.Max ) ) );
			pool.RemoveAt( i );
			given++;
		}
	}

	void TickWreck()
	{
		var now = RealTime.Now;
		if ( _wreckHot > 0f && now >= _wreckHot )
		{
			_wreckHot = 0f;
			_wreckHealth = _wreckMax;
			SetPropFire( _heli, 0f );
			SetPropSmoke( _heli, 0f );
			SetPropSound( _heli, "" );
			SetLight( _heli, "" );
			SetPropHealth( _heli, _wreckHealth );
			SetPropText( _heli, "The wreck has cooled: harvest it", "#ffb060", 20f, 3f, 30f );
		}
		if ( now >= _wreckGone || _heli == null || !_heli.IsValid ) { Settle(); Clear(); return; }
	}

	/// <summary>Whoever hits the cold wreck gets metal for their damage (as in the Meteor plugin).</summary>
	void Salvage( RustPlayer attacker )
	{
		if ( _wreckHot > 0f )
		{
			SetPropHealth( _heli, 1000000f );
			if ( attacker != null ) Notify( attacker, new PluginNotice { Id = "hot", Text = L( attacker, "The wreck is still burning" ), Icon = "local_fire_department", Color = "#ff8a2a", Seconds = 2 } );
			return;
		}
		var dealt = _wreckHealth - PropHealth( _heli );
		_wreckHealth = PropHealth( _heli );
		if ( attacker != null && dealt > 0f )
		{
			if ( !_shares.ContainsKey( attacker.SteamId ) ) _shares[attacker.SteamId] = new ApacheHeliShare();
			var share = _shares[attacker.SteamId];
			share.Player = attacker;
			share.Damage += dealt;
			Pay( share );
		}
		if ( _wreckHealth <= 0f ) { Settle(); _heli = null; Clear(); }
	}

	void Pay( ApacheHeliShare share )
	{
		share.Paid = share.Damage;
		if ( share.Player == null || !share.Player.IsValid || share.Player.IsDead ) return;
		for ( var i = 0; i < _config.Salvage.Count; i++ )
		{
			var due = Due( share, i );
			if ( due <= 0 || ItemDatabase.Find( _config.Salvage[i].Item ) == null ) continue;
			var got = due - Give( share.Player, _config.Salvage[i].Item, due );
			share.Given[i] += got;
			if ( got > 0 ) Notify( share.Player, new PluginNotice { Style = "gain", Text = $"{got} x {_config.Salvage[i].Item}" } );
		}
	}

	int Due( ApacheHeliShare share, int i )
	{
		while ( share.Given.Count <= i ) share.Given.Add( 0 );
		return (int)(_config.Salvage[i].Amount * Math.Min( 1f, share.Damage / _wreckMax ) + 0.001f) - share.Given[i];
	}

	void Settle()
	{
		foreach ( var id in new List<string>( _shares.Keys ) ) Pay( _shares[id] );
		_shares.Clear();
	}

	// ------------------------------------------------------------------ cleanup

	void Clear()
	{
		_round++;
		_state = "";
		if ( _heli != null ) RemoveProp( _heli );
		_heli = null;
		DropRotors();
		RemoveLamp();
		_target = null;
		foreach ( var r in _rockets ) RemoveProp( r.Prop );
		_rockets.Clear();
		foreach ( var f in _fires ) RemoveProp( f.Prop );
		_fires.Clear();
		foreach ( var c in _crates ) RemoveProp( c.Prop );
		_crates.Clear();
		_bags.Clear();
		_shares.Clear();
		_warnings.Clear();
		foreach ( var p in Players ) CloseNotice( p, "apache_warn" );
		foreach ( var p in Players ) { RemoveMapIcon( p, "apache" ); RemoveHudText( p, "apache" ); }
	}

	/// <summary>A chat line to everyone, each in their own language.</summary>
	void Tell( string english )
	{
		foreach ( var p in Players ) Reply( p, L( p, english ) );
	}

	// ---------- language: the Dil plugin gives each player English or Turkish (/lang tr | en) ----------

	/// <summary>english in this player's language (the Dil plugin's table); English without that plugin.</summary>
	string L( RustPlayer p, string english )
	{
		if ( p == null ) return english;
		var s = CallPlugin( "Dil", "t", p.SteamId, english );
		return s == null || s == "" ? english : s;
	}

	/// <summary>The same with {0} replaced by a value.</summary>
	string L1( RustPlayer p, string english, object a ) => L( p, english ).Replace( "{0}", a != null ? a.ToString() : "" );

	string L2( RustPlayer p, string english, object a, object b ) => L1( p, english, a ).Replace( "{1}", b != null ? b.ToString() : "" );

	string L3( RustPlayer p, string english, object a, object b, object c ) => L2( p, english, a, b ).Replace( "{2}", c != null ? c.ToString() : "" );
}
