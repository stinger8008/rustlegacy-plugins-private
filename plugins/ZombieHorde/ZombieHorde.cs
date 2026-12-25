// ZombieHorde: a zombie-heavy island with three zombie types of our own, on the models of the "Rust Legacy Apache" addon.
//   Walker Zombie  (civilian man, Zombie base: normal)
//   Runner Zombie  (woman, Fast Zombie base: fast, weaker)
//   Soldier Zombie (soldier, Slow Zombie base: slow, strong)
// All of them hit while still moving (HitsRunning), so they close in on you instead of swinging from 2 m away.
// Radiation zones are where the zombies live: soldiers and walkers fill a zone while a player is near it, and the first one to notice a player
// sounds the zone's alarm. Out on the roads and in the woods there are only a few walkers and runners, which rise far from the players.
// Every zombie the game's spawners would bring (and, if ConvertMutants, every mutant) comes out as one of these instead, by the same rules.
// Admin: /horde (or /zombiler) shows the count; /horde clear removes them all; /horde walker|runner|soldier spawns one in front.
// Needs ZombieSkin too (it makes every player load the addon). Install: plugins/ZombieHorde.cs, ZombieHorde in enabled.txt.
// Script engine rules: test objects with != null, no static fields that change, callbacks with one parameter at most.
using RustLegacy;

public class HordeType
{
	public string Name { get; set; } = "";
	/// <summary>Game species it is built on: Zombie, Fast Zombie or Slow Zombie (speeds and attack timing come from it).</summary>
	public string Base { get; set; } = "Zombie";
	/// <summary>0 = the base's.</summary>
	public float Health { get; set; } = 0f;
	/// <summary>0 = the base's.</summary>
	public float Damage { get; set; } = 0f;
	/// <summary>Walk and run speed, times the base's (Zombie runs 6.5 m/s, Fast Zombie 10 m/s, Slow Zombie 2 m/s).
	/// The models' walk and run clips are timed for the defaults here: change both together, or the feet slide.</summary>
	public float Speed { get; set; } = 1f;
	/// <summary>Share of the spawns (weights, any numbers).</summary>
	public float Weight { get; set; } = 1f;
	public string Model { get; set; } = "";
	/// <summary>Other models of this type: each zombie wears one of Model and these, at random.</summary>
	public List<string> MoreModels { get; set; } = new List<string>();
	/// <summary>"" = the base's colour; "#ffffff" = the model's own colours.</summary>
	public string Tint { get; set; } = "#ffffff";
	/// <summary>Where this type rises: "zone" (radiation zones only), "outside" (roads and woods only) or "both".</summary>
	public string Where { get; set; } = "both";
	/// <summary>Its sounds: "male" or "female" (sounds/zombies/male_idle.sound...); "" = the game's own only.</summary>
	public string Voice { get; set; } = "male";
	/// <summary>Its loot sack holds only poor things: no guns, blueprints, Kevlar, explosives or research kits (PoorLootRemoves), and PoorLootAmount of the amounts.</summary>
	public bool PoorLoot { get; set; } = false;
}

public class ZombieHordeConfig
{
	public List<HordeType> Types { get; set; } = new List<HordeType>
	{
		new HordeType { Name = "Walker Zombie", Base = "Zombie", Speed = 0.47f, Weight = 50f, Model = "models/zombies/sivil/sivil.vmdl",
			MoreModels = new List<string> { "models/zombies/sivil2/sivil2.vmdl", "models/zombies/sivil3/sivil3.vmdl" }, Where = "both", Voice = "male", PoorLoot = true },
		new HordeType { Name = "Runner Zombie", Base = "Fast Zombie", Speed = 0.45f, Weight = 30f, Model = "models/zombies/kadin/kadin.vmdl",
			MoreModels = new List<string> { "models/zombies/kadin2/kadin2.vmdl" }, Where = "outside", Voice = "female", PoorLoot = true },
		new HordeType { Name = "Soldier Zombie", Base = "Slow Zombie", Speed = 0.8f, Weight = 45f, Health = 350f, Damage = 65f, Where = "zone", Voice = "male", Model = "models/zombies/asker/asker.vmdl",
			MoreModels = new List<string> { "models/zombies/pointman/pointman.vmdl", "models/zombies/sniper/sniper.vmdl" } },
	};
	/// <summary>Most zombies of this plugin on the island at once.</summary>
	public int MaxZombies { get; set; } = 70;
	/// <summary>Mutants of the radiation towns come out as zombies too.</summary>
	public bool ConvertMutants { get; set; } = true;
	/// <summary>Zombies kept around each player (within AroundMeters), by day and by night.</summary>
	public int PerPlayerDay { get; set; } = 2;
	public int PerPlayerNight { get; set; } = 4;
	public float AroundMeters { get; set; } = 150f;
	/// <summary>New ones appear this far from the player, and rise out of the ground.</summary>
	public float SpawnMinMeters { get; set; } = 90f;
	public float SpawnMaxMeters { get; set; } = 140f;
	/// <summary>Seconds between two top-ups around the players.</summary>
	public float TopUpSeconds { get; set; } = 45f;
	/// <summary>Zombies farther than this from every player are cleared (0 = never).</summary>
	public float ClearBeyondMeters { get; set; } = 200f;
	/// <summary>Zombies hit while still moving. Needs a bone named "Spine" in the model (the game plays the blow on the upper body).</summary>
	public bool HitsRunning { get; set; } = true;
	public float NightFrom { get; set; } = 20f;
	public float NightTo { get; set; } = 6f;

	// ---------- noise: a gunshot brings the zombies around it (they come at the shooter) ----------
	/// <summary>Zombies this close to a gunshot come at the shooter (0 = off). Melee swings make no noise.</summary>
	public float GunshotMeters { get; set; } = 60f;
	/// <summary>Bows and crossbows are silent (false = they bring zombies like a gun).</summary>
	public bool BowsSilent { get; set; } = true;
	/// <summary>A gun with a silencer on it is silent.</summary>
	public bool SilencerSilent { get; set; } = true;
	/// <summary>Zombies this close to a player driving a car or a heli come at them (0 = off).</summary>
	public float VehicleMeters { get; set; } = 35f;

	// ---------- herds ----------
	/// <summary>0 to 1: how often a top-up brings a whole herd instead of one or two zombies (0 = no herds).</summary>
	public float HerdChance { get; set; } = 0.15f;
	public int HerdMin { get; set; } = 3;
	public int HerdMax { get; set; } = 6;
	/// <summary>How far apart the zombies of one herd appear.</summary>
	public float HerdSpreadMeters { get; set; } = 7f;
	/// <summary>When one zombie of a herd notices a player, the whole herd comes at them.</summary>
	public bool HerdAlertsTogether { get; set; } = true;

	// ---------- alert: the player hears and sees that a zombie noticed them ----------
	/// <summary>Played to the player a zombie starts chasing ("" = none). The zombie's own scream is heard around it anyway.</summary>
	public string AlertSound { get; set; } = "zombie_alert";
	/// <summary>Shows "A zombie noticed you!" for a moment.</summary>
	public bool AlertText { get; set; } = true;
	/// <summary>The same player is warned at most once in this many seconds.</summary>
	public float AlertEverySeconds { get; set; } = 6f;

	// ---------- blood on the screen ----------
	/// <summary>Hitting a zombie this close splashes blood on your screen (0 = off).</summary>
	public float BloodHitMeters { get; set; } = 2.5f;
	/// <summary>Killing a zombie this close splashes more blood (0 = off).</summary>
	public float BloodKillMeters { get; set; } = 4f;
	public float BloodSeconds { get; set; } = 1.2f;

	// ---------- performance ----------
	/// <summary>A dead zombie's body lies this long (the game keeps it 300 s; each one is a ragdoll of 11 physics bodies). 0 = the game's time.
	/// The loot sack it drops stays as long as before.</summary>
	public float CorpseSeconds { get; set; } = 30f;
	/// <summary>Game animals that never spawn on the island (and are cleared when the plugin loads). Mutants still come out as zombies when ConvertMutants.
	/// Animals of other plugins (a custom mob such as an Alpha Wolf) are left alone.</summary>
	public List<string> RemoveAnimals { get; set; } = new List<string> { "Bear", "Wolf", "Mutant Bear", "Mutant Wolf" };

	// ---------- radiation zones ----------
	/// <summary>Zombies kept in each radiation zone while a player is within ZoneActiveMeters of it, by day and by night (types whose Where is zone or both).</summary>
	public int ZoneZombiesDay { get; set; } = 10;
	public int ZoneZombiesNight { get; set; } = 14;
	public float ZoneActiveMeters { get; set; } = 300f;
	/// <summary>Zone zombies farther than this from every player are cleared (they rise again when someone comes back).</summary>
	public float ZoneClearMeters { get; set; } = 380f;
	public float ZoneTopUpSeconds { get; set; } = 15f;
	/// <summary>Zombies of roads and woods at most (out of MaxZombies), the game's spawners included.</summary>
	public int MaxOutside { get; set; } = 25;
	/// <summary>When a zone zombie notices a player, the zone's zombies this close come too.</summary>
	public float ZoneAlarmCallsMeters { get; set; } = 70f;
	/// <summary>The horde sound: heard around a player now and then (every HordeSoundMin..Max seconds, at random)
	/// while at least HordeSoundZombies zombies chase them within 50 m ("" = none).</summary>
	public string HordeSound { get; set; } = "sounds/zombies/rad_alarm.sound";
	public int HordeSoundZombies { get; set; } = 6;
	public float HordeSoundMin { get; set; } = 15f;
	public float HordeSoundMax { get; set; } = 45f;
	public float HordeSoundHeardMeters { get; set; } = 120f;
	/// <summary>One zone sounds its alarm at most once in this many seconds.</summary>
	public float ZoneAlarmEverySeconds { get; set; } = 60f;

	// ---------- targets ----------
	/// <summary>A chasing zombie whose first target is farther than this goes for another player close to it (within RetargetNearMeters);
	/// when the first one comes back that close, it goes back to them.</summary>
	public float RetargetMeters { get; set; } = 50f;
	public float RetargetNearMeters { get; set; } = 15f;

	// ---------- sounds (VJ Gmod of the Dead) ----------
	/// <summary>Seconds between two moans of one zombie while a player is within SoundMeters (min, max).</summary>
	public float IdleSoundMin { get; set; } = 7f;
	public float IdleSoundMax { get; set; } = 16f;
	public float SoundMeters { get; set; } = 30f;
	/// <summary>Played where a zombie rises out of the ground ("" = none).</summary>
	public string RiseSound { get; set; } = "sounds/zombies/rise.sound";

	// ---------- poor loot ----------
	/// <summary>Drops whose name holds one of these go from a PoorLoot zombie's sack (guns go anyway).</summary>
	public List<string> PoorLootRemoves { get; set; } = new List<string> { "Blueprint", " BP", "Kevlar", "Explosive", "C4", "Grenade", "Research" };
	/// <summary>Times the amounts left in a PoorLoot zombie's sack, 1 at least: 0.75 is three quarters.</summary>
	public float PoorLootAmount { get; set; } = 0.75f;
	/// <summary>What a poor sack holds when nothing is left.</summary>
	public string PoorLootLeft { get; set; } = "Cloth";
}

public class ZombieHorde : RustPlugin
{
	const float Meter = 39.37f;
	ZombieHordeConfig _config;
	readonly List<Animal> _zombies = new List<Animal>();
	readonly List<Vector3> _queue = new List<Vector3>();
	readonly List<string> _queueBase = new List<string>();
	bool _spawning;
	readonly List<string> _variants = new List<string>();
	readonly List<string> _variantType = new List<string>();
	int _lastLogged = -1;
	// herds: the herd number of each zombie (0 = alone)
	readonly Dictionary<Animal, int> _herdOf = new Dictionary<Animal, int>();
	int _nextHerd = 1;
	// zombies seen running (chasing) at the last look, to tell when one starts
	readonly HashSet<Animal> _chasing = new HashSet<Animal>();
	// when each zombie was last pushed at a player by us, and when each player was last warned
	readonly Dictionary<Animal, float> _pokedAt = new Dictionary<Animal, float>();
	readonly Dictionary<string, float> _warnedAt = new Dictionary<string, float>();
	readonly Dictionary<string, float> _shotAt = new Dictionary<string, float>();
	bool _poking;
	// zombie bodies on the ground and when they fell
	readonly List<PlayerCorpse> _corpses = new List<PlayerCorpse>();
	readonly List<float> _corpseAt = new List<float>();
	// radiation zones: centre and radius (inches); the zone of each zombie that lives in one; when each zone last sounded its alarm
	readonly List<Vector3> _zoneAt = new List<Vector3>();
	readonly List<float> _zoneRadius = new List<float>();
	readonly Dictionary<Animal, int> _zoneOf = new Dictionary<Animal, int>();
	readonly Dictionary<int, float> _alarmAt = new Dictionary<int, float>();
	// targets: the player who first alerted each zombie, and the one it chases now
	readonly Dictionary<Animal, RustPlayer> _firstTarget = new Dictionary<Animal, RustPlayer>();
	readonly Dictionary<Animal, RustPlayer> _target = new Dictionary<Animal, RustPlayer>();
	// sounds: when each zombie moans next, the last sequence seen, the last pain
	readonly Dictionary<Animal, float> _moanAt = new Dictionary<Animal, float>();
	readonly Dictionary<Animal, string> _seq = new Dictionary<Animal, string>();
	readonly Dictionary<Animal, float> _painAt = new Dictionary<Animal, float>();
	readonly Dictionary<string, float> _hordeSoundAt = new Dictionary<string, float>();
	// poor loot: where PoorLoot zombies were last hit, and when
	readonly List<Vector3> _poorAt = new List<Vector3>();
	readonly List<float> _poorTime = new List<float>();

	public override string Description => "A zombie-heavy island: three zombie types of our own.";

	public override void OnLoaded()
	{
		_config = LoadConfig<ZombieHordeConfig>();
		AddCommand( "horde", OnHorde, "Zombies of the horde", true, "[clear|walker|runner|soldier]" );
		AddCommand( "zombiler", OnHorde, "Zombies of the horde", true, "[clear|walker|runner|soldier]" );
		foreach ( var t in _config.Types )
		{
			if ( t.Name == "" ) continue;
			// one mob per model: "Walker Zombie", "Walker Zombie 2", "Walker Zombie 3"...
			var models = new List<string> { t.Model };
			foreach ( var m in t.MoreModels ) if ( m != null && m != "" ) models.Add( m );
			for ( var i = 0; i < models.Count; i++ )
			{
				var name = i == 0 ? t.Name : t.Name + " " + ( i + 1 );
				_variants.Add( name );
				_variantType.Add( t.Name );
				Define( t, name, models[i] );
			}
		}
		Every( 0.5f, SpawnQueued );
		Every( Math.Max( 5f, _config.TopUpSeconds ), TopUp );
		Every( 30f, ClearFar );
		Every( 0.5f, Watch );
		Every( 1f, Vehicles );
		Every( 5f, ClearCorpses );
		After( 3f, RemoveAnimals );
		After( 2f, FindZones );
		Every( 120f, FindZones );
		Every( Math.Max( 5f, _config.ZoneTopUpSeconds ), ZoneTopUp );
		Every( 1f, Sounds );
	}

	// ---------- radiation zones ----------

	void FindZones()
	{
		var before = _zoneAt.Count;
		_zoneAt.Clear();
		_zoneRadius.Clear();
		foreach ( var z in Scene.GetAllComponents<RadiationZone>() )
		{
			if ( z == null || !z.IsValid ) continue;
			_zoneAt.Add( z.WorldPosition );
			_zoneRadius.Add( Math.Max( 10f * Meter, z.WorldRadius ) );
		}
		if ( _zoneAt.Count == before ) return;
		var sizes = "";
		for ( var i = 0; i < _zoneAt.Count && i < 12; i++ ) sizes += $" {_zoneRadius[i] / Meter:0}m";
		Puts( $"{_zoneAt.Count} radiation zones, radius:{sizes}" );
	}

	/// <summary>The radiation zone a point is in, or -1.</summary>
	int ZoneAt( Vector3 at )
	{
		for ( var i = 0; i < _zoneAt.Count; i++ )
			if ( ( _zoneAt[i] - at ).WithZ( 0f ).Length < _zoneRadius[i] ) return i;
		return -1;
	}

	int InZone( int zone )
	{
		var n = 0;
		foreach ( var a in _zombies ) if ( _zoneOf.TryGetValue( a, out var z ) && z == zone ) n++;
		return n;
	}

	int Outside()
	{
		var n = 0;
		foreach ( var a in _zombies ) if ( !_zoneOf.ContainsKey( a ) ) n++;
		return n;
	}

	/// <summary>Fills each zone a player is close to, two at a time.</summary>
	void ZoneTopUp()
	{
		var want = Night() ? _config.ZoneZombiesNight : _config.ZoneZombiesDay;
		if ( want <= 0 ) return;
		Prune();
		for ( var z = 0; z < _zoneAt.Count; z++ )
		{
			if ( Count() >= _config.MaxZombies ) return;
			if ( Nearest( _zoneAt[z], _config.ZoneActiveMeters ) == null ) continue;
			var n = Math.Min( 2, want - InZone( z ) );
			for ( var i = 0; i < n; i++ )
			{
				var at = InsideZone( z );
				if ( !at.HasValue ) continue;
				var a = Spawn( Pick( true ), at.Value );
				if ( a != null ) _zoneOf[a] = z;
			}
		}
	}

	/// <summary>A point on the ground in a zone, not in sight range of a player (not closer than 25 m).</summary>
	Vector3? InsideZone( int z )
	{
		for ( var tries = 0; tries < 6; tries++ )
		{
			var at = _zoneAt[z] + Rotation.FromYaw( Game.Random.Float( 0f, 360f ) ).Forward * Game.Random.Float( 0f, _zoneRadius[z] * 0.85f );
			var tr = Scene.Trace.Ray( at.WithZ( _zoneAt[z].z + 3000f ), at.WithZ( _zoneAt[z].z - 3000f ) )
				.WithoutTags( "player", "trigger", "hostilebot", "animal", "ragdoll" ).Run();
			if ( !tr.Hit || tr.EndPosition.z < 0f ) continue;
			if ( Nearest( tr.EndPosition, 25f ) != null ) continue;
			return tr.EndPosition;
		}
		return null;
	}

	/// <summary>The bears and wolves already on the island go.</summary>
	void RemoveAnimals()
	{
		var n = 0;
		foreach ( var a in Scene.GetAllComponents<Animal>().ToList() )
		{
			if ( a == null || !a.IsValid || a.IsDead || a.CustomSpecies != "" && a.CustomSpecies != null ) continue;
			if ( !_config.RemoveAnimals.Contains( a.SpeciesName ) ) continue;
			a.GameObject.Destroy();
			n++;
		}
		if ( n > 0 ) Puts( $"{n} bears and wolves removed" );
	}

	void Define( HordeType t, string name, string model )
	{
			DefineMob( new PluginMob
			{
				Name = name, Base = t.Base, Health = t.Health, Damage = t.Damage, Speed = t.Speed, Tint = t.Tint,
				HitsRunning = _config.HitsRunning, Rises = true, Aggressive = "yes",
				Model = model, HeadBone = "ValveBiped_Bip01_Head1",
				Idle = "idle", Walk = "walk", Run = "run", Attack = "attack", Hit = "hit",
			} );
	}

	public override void OnUnloaded()
	{
		foreach ( var a in _zombies ) if ( a != null && a.IsValid && !a.IsDead ) a.GameObject.Destroy();
		_zombies.Clear();
	}

	/// <summary>The game's zombies (and mutants) come out as ours; the game's spawn point tries again later, up to our cap.</summary>
	public override bool? CanSpawnAnimal( string kind, string species, Vector3 position )
	{
		if ( _spawning ) return null;
		var zombie = kind == "zombie" && ( species == "Zombie" || species == "Fast Zombie" || species == "Slow Zombie" );
		var mutant = kind == "mutant" && _config.ConvertMutants;
		if ( !zombie && !mutant ) return _config.RemoveAnimals.Contains( species ) ? (bool?)false : null;
		var zone = ZoneAt( position );
		if ( Count() < _config.MaxZombies && _queue.Count < 20 && ( zone >= 0 || Outside() < _config.MaxOutside ) )
		{
			_queue.Add( position );
			_queueBase.Add( zombie ? species : "" );
		}
		return false;
	}

	void SpawnQueued()
	{
		if ( _queue.Count == 0 ) return;
		var at = _queue[0];
		var b = _queueBase[0];
		_queue.RemoveAt( 0 );
		_queueBase.RemoveAt( 0 );
		if ( Count() >= _config.MaxZombies ) return;
		var zone = ZoneAt( at );
		if ( zone < 0 && Outside() >= _config.MaxOutside ) return;
		var a = Spawn( Pick( zone >= 0 ), at );
		if ( a != null && zone >= 0 ) _zoneOf[a] = zone;
	}

	/// <summary>Keeps PerPlayer zombies around each living player.</summary>
	void TopUp()
	{
		var want = Night() ? _config.PerPlayerNight : _config.PerPlayerDay;
		if ( want <= 0 ) return;
		Prune();
		foreach ( var p in Players )
		{
			if ( p == null || p.IsDead ) continue;
			if ( Count() >= _config.MaxZombies || Outside() >= _config.MaxOutside ) return;
			if ( ZoneAt( p.WorldPosition ) >= 0 ) continue;   // a zone fills itself
			var near = 0;
			foreach ( var a in _zombies )
				if ( !_zoneOf.ContainsKey( a ) && Meters( a.WorldPosition, p.WorldPosition ) < _config.AroundMeters ) near++;
			if ( near >= want ) continue;
			// now and then a whole herd, farther out
			if ( _config.HerdChance > 0f && Game.Random.Float( 0f, 1f ) < _config.HerdChance )
			{
				var where = Around( p.WorldPosition );
				if ( where.HasValue ) { SpawnHerd( where.Value ); continue; }
			}
			// one or two at a time, so they trickle in
			var n = Math.Min( 2, want - near );
			for ( var i = 0; i < n; i++ )
			{
				var at = Around( p.WorldPosition );
				if ( at.HasValue ) Spawn( Pick( false ), at.Value );
			}
		}
	}

	void ClearFar()
	{
		Prune();
		if ( _zombies.Count != _lastLogged ) { Puts( $"{_zombies.Count} zombies" ); _lastLogged = _zombies.Count; }
		if ( _config.ClearBeyondMeters <= 0f ) return;
		foreach ( var a in _zombies.ToList() )
		{
			var close = false;
			var beyond = _zoneOf.ContainsKey( a ) ? _config.ZoneClearMeters : _config.ClearBeyondMeters;
			foreach ( var p in Players )
				if ( p != null && Meters( a.WorldPosition, p.WorldPosition ) < beyond ) { close = true; break; }
			if ( !close ) { a.GameObject.Destroy(); _zombies.Remove( a ); }
		}
	}

	/// <summary>HerdMin..HerdMax zombies together, up to the cap; they rise around one point and come at a player together.</summary>
	void SpawnHerd( Vector3 at )
	{
		var size = Game.Random.Int( Math.Max( 1, _config.HerdMin ), Math.Max( _config.HerdMin, _config.HerdMax ) );
		var herd = _nextHerd++;
		for ( var i = 0; i < size && Count() < _config.MaxZombies; i++ )
		{
			var off = Rotation.FromYaw( Game.Random.Float( 0f, 360f ) ).Forward * Game.Random.Float( 0f, _config.HerdSpreadMeters ) * Meter;
			var tr = Scene.Trace.Ray( ( at + off ).WithZ( at.z + 400f ), ( at + off ).WithZ( at.z - 800f ) )
				.WithoutTags( "player", "trigger", "hostilebot", "animal", "ragdoll" ).Run();
			var a = Spawn( Pick( false ), tr.Hit ? tr.EndPosition : at );
			if ( a != null ) _herdOf[a] = herd;
		}
	}

	Animal Spawn( HordeType t, Vector3 at )
	{
		if ( t == null ) return null;
		// a random model of this type
		var names = new List<string>();
		for ( var i = 0; i < _variants.Count; i++ ) if ( _variantType[i] == t.Name ) names.Add( _variants[i] );
		var name = names.Count > 0 ? names[Game.Random.Int( 0, names.Count - 1 )] : t.Name;
		_spawning = true;
		var a = SpawnMob( name, at + Vector3.Up * 10f );
		_spawning = false;
		if ( a != null )
		{
			_zombies.Add( a );
			if ( _config.RiseSound != "" ) PlaySound( _config.RiseSound, at, _config.SoundMeters );
		}
		return a;
	}

	/// <summary>A point on the ground SpawnMin..SpawnMax meters from the player, or none when the ground is not found or is under water.</summary>
	Vector3? Around( Vector3 from )
	{
		for ( var tries = 0; tries < 6; tries++ )
		{
			var dir = Rotation.FromYaw( Game.Random.Float( 0f, 360f ) ).Forward;
			var at = from + dir * Game.Random.Float( _config.SpawnMinMeters, Math.Max( _config.SpawnMinMeters, _config.SpawnMaxMeters ) ) * Meter;
			var tr = Scene.Trace.Ray( at.WithZ( from.z + 3000f ), at.WithZ( from.z - 3000f ) )
				.WithoutTags( "player", "trigger", "hostilebot", "animal", "ragdoll" ).Run();
			if ( !tr.Hit ) continue;
			if ( Math.Abs( tr.EndPosition.z - from.z ) > 15f * Meter ) continue;   // a cliff or a roof
			if ( tr.EndPosition.z < 0f ) continue;   // the sea
			if ( ZoneAt( tr.EndPosition ) >= 0 ) continue;   // zones fill themselves
			return tr.EndPosition;
		}
		return null;
	}

	/// <summary>A weighted pick among the types that rise in a zone (zone) or on roads and in woods (!zone).</summary>
	HordeType Pick( bool zone )
	{
		var total = 0f;
		foreach ( var t in _config.Types ) if ( Fits( t, zone ) ) total += Math.Max( 0f, t.Weight );
		if ( total <= 0f ) return null;
		var r = Game.Random.Float( 0f, total );
		HordeType last = null;
		foreach ( var t in _config.Types )
		{
			if ( !Fits( t, zone ) ) continue;
			last = t;
			r -= Math.Max( 0f, t.Weight );
			if ( r <= 0f ) return t;
		}
		return last;
	}

	static bool Fits( HordeType t, bool zone ) => t.Name != "" && ( t.Where == "both" || t.Where == ( zone ? "zone" : "outside" ) );

	/// <summary>The type of a zombie, by its mob name ("Walker Zombie 2").</summary>
	HordeType TypeOf( Animal a )
	{
		if ( a == null ) return null;
		var name = a.CustomSpecies != null && a.CustomSpecies != "" ? a.CustomSpecies : a.SpeciesName;
		return TypeOfName( name );
	}

	HordeType TypeOfName( string name )
	{
		var i = _variants.IndexOf( name );
		if ( i < 0 ) return null;
		foreach ( var t in _config.Types ) if ( t.Name == _variantType[i] ) return t;
		return null;
	}

	void Voice( Animal a, string what, float meters )
	{
		var t = TypeOf( a );
		if ( t == null || t.Voice == "" || a == null || !a.IsValid ) return;
		PlaySound( $"sounds/zombies/{t.Voice}_{what}.sound", a.WorldPosition, meters );
	}

	/// <summary>Our type built on the game species, or a weighted pick when none is.</summary>
	HordeType TypeFor( string species )
	{
		foreach ( var t in _config.Types ) if ( t.Name != "" && t.Base == species ) return t;
		return Pick( false );
	}

	void Prune()
	{
		_zombies.RemoveAll( a => a == null || !a.IsValid || a.IsDead );
		if ( _herdOf.Count + _moanAt.Count + _seq.Count > _zombies.Count * 4 + 40 ) Tidy();
	}

	void Tidy()
	{
		foreach ( var a in _herdOf.Keys.ToList() ) if ( !_zombies.Contains( a ) ) _herdOf.Remove( a );
		foreach ( var a in _pokedAt.Keys.ToList() ) if ( !_zombies.Contains( a ) ) _pokedAt.Remove( a );
		_chasing.RemoveWhere( a => !_zombies.Contains( a ) );
		foreach ( var a in _zoneOf.Keys.ToList() ) if ( !_zombies.Contains( a ) ) _zoneOf.Remove( a );
		foreach ( var a in _firstTarget.Keys.ToList() ) if ( !_zombies.Contains( a ) ) _firstTarget.Remove( a );
		foreach ( var a in _target.Keys.ToList() ) if ( !_zombies.Contains( a ) ) _target.Remove( a );
		foreach ( var a in _moanAt.Keys.ToList() ) if ( !_zombies.Contains( a ) ) _moanAt.Remove( a );
		foreach ( var a in _seq.Keys.ToList() ) if ( !_zombies.Contains( a ) ) _seq.Remove( a );
		foreach ( var a in _painAt.Keys.ToList() ) if ( !_zombies.Contains( a ) ) _painAt.Remove( a );
	}

	// ---------- noise, herds, alerts ----------

	/// <summary>Makes a zombie come at a player: a harmless blow from them, which the game answers with a chase (and the zombie's scream).
	/// The game gives plugins no other way to set a zombie's target.</summary>
	void Provoke( Animal a, RustPlayer p, bool force = false )
	{
		if ( a == null || !a.IsValid || a.IsDead || p == null || p.IsDead ) return;
		var now = RealTime.Now;
		if ( !force && _pokedAt.TryGetValue( a, out var at ) && now - at < 8f ) return;
		_pokedAt[a] = now;
		Chases( a, p );
		_poking = true;
		a.TakeDamage( new RustLegacy.DamageInfo( 0f, RustLegacy.DamageType.Generic, p.GameObject, a.WorldPosition ) );
		_poking = false;
		Warn( p );
	}

	/// <summary>Every zombie within meters of a spot comes at the player.</summary>
	void Noise( RustPlayer p, Vector3 at, float meters )
	{
		if ( meters <= 0f ) return;
		Prune();
		foreach ( var a in _zombies.ToList() )
			if ( Meters( a.WorldPosition, at ) < meters ) Provoke( a, p );
	}

	/// <summary>Gunshots are loud; bows, silencers and melee are not. Called for every bullet: kept short.</summary>
	public override void OnAttack( RustPlayer player, ItemDefinition item )
	{
		if ( _config.GunshotMeters <= 0f || player == null || item == null || !item.IsFirearm ) return;
		if ( item.IsBow && _config.BowsSilent ) return;
		var now = RealTime.Now;
		if ( _shotAt.TryGetValue( player.SteamId, out var last ) && now - last < 1f ) return;
		if ( _config.SilencerSilent )
		{
			var stack = player.Inventory.ActiveStack;
			if ( stack.HasMod( WeaponModFlags.Audio ) ) return;
		}
		_shotAt[player.SteamId] = now;
		Noise( player, player.WorldPosition, _config.GunshotMeters );
	}

	/// <summary>Engines are loud.</summary>
	void Vehicles()
	{
		if ( _config.VehicleMeters <= 0f ) return;
		foreach ( var p in Players )
			if ( p != null && !p.IsDead && p.IsDriving ) Noise( p, p.WorldPosition, _config.VehicleMeters );
	}

	/// <summary>Remembers who a zombie goes for; the first one stays its first target.</summary>
	void Chases( Animal a, RustPlayer p )
	{
		if ( a == null || p == null ) return;
		if ( !_firstTarget.TryGetValue( a, out var first ) || first == null || !first.IsValid || first.IsDead ) _firstTarget[a] = p;
		_target[a] = p;
	}

	/// <summary>Twice a second: a zombie that just broke into a run has noticed someone (its herd or its zone joins in and the player is warned);
	/// one that just swung growls; a chaser whose first target ran far goes for someone close, and back to the first when they come back.</summary>
	void Watch()
	{
		Prune();
		foreach ( var a in _zombies.ToList() )
		{
			var seq = a.Sequence;
			if ( !_seq.TryGetValue( a, out var last ) || last != seq )
			{
				_seq[a] = seq;
				if ( seq == "attack" ) Voice( a, "attack", _config.SoundMeters );
			}
			var running = seq == "run";
			var was = _chasing.Contains( a );
			if ( running && was ) { Retarget( a ); continue; }
			if ( running == was ) continue;
			if ( !running ) { _chasing.Remove( a ); continue; }
			_chasing.Add( a );
			var p = Nearest( a.WorldPosition, 60f );
			if ( p == null ) continue;
			if ( !_target.ContainsKey( a ) ) Chases( a, p );
			Voice( a, "alert", _config.SoundMeters + 10f );
			Warn( p );
			if ( _zoneOf.TryGetValue( a, out var zone ) ) ZoneAlarm( zone, a, p );
			if ( !_config.HerdAlertsTogether || !_herdOf.TryGetValue( a, out var herd ) ) continue;
			foreach ( var o in _zombies.ToList() )
				if ( o != a && _herdOf.TryGetValue( o, out var h ) && h == herd && Meters( o.WorldPosition, a.WorldPosition ) < 40f ) Provoke( o, p );
		}
	}

	void Retarget( Animal a )
	{
		if ( _config.RetargetMeters <= 0f ) return;
		_firstTarget.TryGetValue( a, out var first );
		_target.TryGetValue( a, out var now );
		var firstOk = first != null && first.IsValid && !first.IsDead;
		// the first target came back: them again
		if ( firstOk && now != first && Meters( first.WorldPosition, a.WorldPosition ) < _config.RetargetNearMeters ) { Provoke( a, first, true ); return; }
		if ( now == null || !now.IsValid || now.IsDead || Meters( now.WorldPosition, a.WorldPosition ) > _config.RetargetMeters )
		{
			RustPlayer other = null;
			var d = _config.RetargetNearMeters;
			foreach ( var p in Players )
			{
				if ( p == null || p.IsDead || p == now ) continue;
				var m = Meters( p.WorldPosition, a.WorldPosition );
				if ( m < d ) { d = m; other = p; }
			}
			if ( other != null ) Provoke( a, other, true );
		}
	}

	/// <summary>A zone zombie noticed someone: the alarm sounds and the zone's zombies around come at them.</summary>
	void ZoneAlarm( int zone, Animal by, RustPlayer p )
	{
		var now = RealTime.Now;
		if ( _alarmAt.TryGetValue( zone, out var at ) && now - at < _config.ZoneAlarmEverySeconds ) return;
		_alarmAt[zone] = now;
		foreach ( var o in _zombies.ToList() )
			if ( o != by && _zoneOf.TryGetValue( o, out var z ) && z == zone && Meters( o.WorldPosition, by.WorldPosition ) < _config.ZoneAlarmCallsMeters ) Provoke( o, p );
	}

	/// <summary>Once a second: zombies near a player moan now and then; a big horde after a player is heard now and then.</summary>
	void Sounds()
	{
		var now = RealTime.Now;
		if ( _config.HordeSound != "" )
			foreach ( var p in Players )
			{
				if ( p == null || p.IsDead ) continue;
				if ( _hordeSoundAt.TryGetValue( p.SteamId, out var next ) && now < next ) continue;
				var n = 0;
				foreach ( var a in _chasing )
					if ( a != null && a.IsValid && !a.IsDead && Meters( a.WorldPosition, p.WorldPosition ) < 50f ) n++;
				if ( n < _config.HordeSoundZombies ) continue;
				_hordeSoundAt[p.SteamId] = now + Game.Random.Float( _config.HordeSoundMin, Math.Max( _config.HordeSoundMin, _config.HordeSoundMax ) );
				if ( next == 0f ) _hordeSoundAt[p.SteamId] = now + Game.Random.Float( 2f, 8f );   // first time: soon, not at once
				else PlaySound( _config.HordeSound, p.WorldPosition, _config.HordeSoundHeardMeters );
			}
		foreach ( var a in _zombies )
		{
			if ( a == null || !a.IsValid || a.IsDead ) continue;
			if ( _moanAt.TryGetValue( a, out var at ) && now < at ) continue;
			_moanAt[a] = now + Game.Random.Float( _config.IdleSoundMin, Math.Max( _config.IdleSoundMin, _config.IdleSoundMax ) );
			if ( at == 0f ) continue;   // first look: wait a while
			if ( Nearest( a.WorldPosition, _config.SoundMeters ) == null ) continue;
			Voice( a, "idle", _config.SoundMeters );
		}
	}

	void Warn( RustPlayer p )
	{
		if ( p == null ) return;
		var now = RealTime.Now;
		if ( _warnedAt.TryGetValue( p.SteamId, out var at ) && now - at < _config.AlertEverySeconds ) return;
		_warnedAt[p.SteamId] = now;
		if ( _config.AlertSound != "" ) PlaySound( p, _config.AlertSound );
		if ( _config.AlertText )
			SetHud( p, "zombie_alert", new PluginHudBlock { X = 50, Y = 22, Look = "pill", Icon = "visibility", Color = "#ff3b30", Animation = "pulse",
				Text = L( p, "A zombie noticed you!" ), Countdown = 2.5f } );
	}

	RustPlayer Nearest( Vector3 at, float within )
	{
		RustPlayer best = null;
		var d = within;
		foreach ( var p in Players )
		{
			if ( p == null || p.IsDead ) continue;
			var m = Meters( p.WorldPosition, at );
			if ( m < d ) { d = m; best = p; }
		}
		return best;
	}

	// ---------- blood on the screen ----------

	public override void OnAnimalDamaged( Animal animal, RustPlayer attacker, RustLegacy.DamageInfo info )
	{
		if ( _poking || animal == null || info.Amount <= 0f || !_zombies.Contains( animal ) ) return;
		var now = RealTime.Now;
		if ( !_painAt.TryGetValue( animal, out var pain ) || now - pain > 0.8f )
		{
			_painAt[animal] = now;
			if ( animal.Health - info.Amount > 0f ) Voice( animal, "pain", _config.SoundMeters );
		}
		var t = TypeOf( animal );
		if ( t != null && t.PoorLoot )
		{
			_poorAt.Add( animal.WorldPosition );
			_poorTime.Add( now );
			if ( _poorAt.Count > 40 ) { _poorAt.RemoveAt( 0 ); _poorTime.RemoveAt( 0 ); }
		}
		if ( attacker == null ) return;
		Chases( animal, attacker );   // the game sends a zombie at whoever hits it
		if ( _config.BloodHitMeters <= 0f ) return;
		if ( Meters( animal.WorldPosition, attacker.WorldPosition ) <= _config.BloodHitMeters ) Blood( attacker, 0.45f );
	}

	public override void OnAnimalKilled( string kind, string species, Vector3 position, RustPlayer killer, RustLegacy.DamageInfo info )
	{
		if ( _config.CorpseSeconds > 0f && ( kind == "zombie" || _variants.Contains( species ) ) ) After( 0.5f, () => FindCorpse( position ) );
		var t = TypeOfName( species );
		if ( t != null && t.Voice != "" ) PlaySound( $"sounds/zombies/{t.Voice}_death.sound", position, _config.SoundMeters + 5f );
		if ( killer == null || _config.BloodKillMeters <= 0f || kind != "zombie" && kind != "mob" && !_variants.Contains( species ) ) return;
		if ( Meters( position, killer.WorldPosition ) <= _config.BloodKillMeters ) Blood( killer, 0.75f );
	}

	// ---------- poor loot ----------

	/// <summary>The sack of a walker or a runner that just died (one was hit there a moment ago) holds only poor things.</summary>
	public override void OnLootSpawned( string table, Vector3 position, List<LootDrop> drops )
	{
		if ( drops == null || _poorAt.Count == 0 ) return;
		var now = RealTime.Now;
		var poor = false;
		for ( var i = _poorAt.Count - 1; i >= 0; i-- )
			if ( now - _poorTime[i] < 1.5f && Meters( _poorAt[i], position ) < 4f ) { poor = true; _poorAt.RemoveAt( i ); _poorTime.RemoveAt( i ); break; }
		if ( !poor ) return;
		for ( var i = drops.Count - 1; i >= 0; i-- )
		{
			var d = drops[i];
			var def = ItemDatabase.Find( d.Item );
			var bad = def != null && def.IsFirearm;
			foreach ( var w in _config.PoorLootRemoves ) if ( w != "" && d.Item.Contains( w ) ) bad = true;
			if ( bad ) { drops.RemoveAt( i ); continue; }
			d.Amount = Math.Max( 1, (int)MathF.Round( d.Amount * _config.PoorLootAmount ) );
		}
		if ( drops.Count == 0 && _config.PoorLootLeft != "" ) drops.Add( new LootDrop { Item = _config.PoorLootLeft, Amount = Game.Random.Int( 1, 3 ) } );
	}

	// ---------- bodies ----------

	/// <summary>The body the game laid down where a zombie died.</summary>
	void FindCorpse( Vector3 at )
	{
		PlayerCorpse best = null;
		var d = 4f;
		foreach ( var c in Scene.GetAllComponents<PlayerCorpse>() )
		{
			if ( c == null || !c.IsValid || _corpses.Contains( c ) ) continue;
			var m = Meters( c.WorldPosition, at );
			if ( m < d ) { d = m; best = c; }
		}
		if ( best == null ) return;
		_corpses.Add( best );
		_corpseAt.Add( RealTime.Now );
	}

	void ClearCorpses()
	{
		var now = RealTime.Now;
		for ( var i = _corpses.Count - 1; i >= 0; i-- )
		{
			var c = _corpses[i];
			var gone = c == null || !c.IsValid;
			if ( !gone && now - _corpseAt[i] < _config.CorpseSeconds ) continue;
			if ( !gone ) c.GameObject.Destroy();
			_corpses.RemoveAt( i );
			_corpseAt.RemoveAt( i );
		}
	}

	/// <summary>A red splash around the edges of the screen that fades out.</summary>
	void Blood( RustPlayer p, float strength )
	{
		var a = "0." + Math.Clamp( (int)( strength * 100f ), 0, 99 ).ToString( "00" );
		SetHud( p, "zombie_blood", new PluginHudBlock { X = 50, Y = 50, Look = "", Text = " ", Animation = "fade", Countdown = Math.Max( 0.2f, _config.BloodSeconds ),
			Css = $"width: 6000px; height: 4000px; background-image: radial-gradient( circle, rgba( 120, 0, 0, 0 ) 10%, rgba( 110, 0, 0, {a} ) 27% );" } );
	}

	int Count()
	{
		Prune();
		return _zombies.Count;
	}

	bool Night() => _config.NightFrom > _config.NightTo ? Hour >= _config.NightFrom || Hour < _config.NightTo : Hour >= _config.NightFrom && Hour < _config.NightTo;

	static float Meters( Vector3 a, Vector3 b ) => ( a - b ).Length / Meter;

	void OnHorde( ChatCommand cmd )
	{
		var p = cmd.Player;
		var what = cmd.Arg( 0 );
		if ( what == "clear" )
		{
			var n = Count();
			foreach ( var a in _zombies ) a.GameObject.Destroy();
			_zombies.Clear();
			Reply( p, L1( p, "{0} zombies removed.", n ) );
			return;
		}
		HordeType t = null;
		if ( what == "walker" ) t = TypeFor( "Zombie" );
		if ( what == "runner" ) t = TypeFor( "Fast Zombie" );
		if ( what == "soldier" ) t = TypeFor( "Slow Zombie" );
		if ( t != null )
		{
			var forward = p.Controller.EyeAngles.ToRotation().Forward.WithZ( 0f ).Normal;
			var z = Spawn( t, p.WorldPosition + forward * 300f );
			Reply( p, z != null ? L1( p, "A {0} in front of you.", L( p, t.Name ) ) : L( p, "No zombie came out (see the console)." ) );
			return;
		}
		Reply( p, L2( p, "{0} zombies of the horde on the island ({1} at most).", Count(), _config.MaxZombies ) );
	}

	// ---------- language: the Dil plugin gives each player English or Turkish (/lang tr | en) ----------

	string L( RustPlayer p, string english )
	{
		if ( p == null ) return english;
		var s = CallPlugin( "Dil", "t", p.SteamId, english );
		return s == null || s == "" ? english : s;
	}

	string L1( RustPlayer p, string english, object a ) => L( p, english ).Replace( "{0}", a != null ? a.ToString() : "" );

	string L2( RustPlayer p, string english, object a, object b ) => L1( p, english, a ).Replace( "{1}", b != null ? b.ToString() : "" );
}
