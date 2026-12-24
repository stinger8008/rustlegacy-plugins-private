// UzakCiglik (distant screams): now and then a scream is heard from far away, at a random spot, never close to anybody.
// Each player has their own random wait. When it is over, a spot MinMeters..MaxMeters from them, and at least MinMeters
// from every other player, plays one of the sounds. Everyone who hears it starts a new wait, so a group does not get
// one scream per player.
// Admin: /ciglik (or /scream) plays one now; /ciglik 3 plays the third sound of the list.
// Sounds: sounds/ciglik/* in the "Rust Legacy Apache" addon. How loud they are at a distance is in the .sound files.
// Install: plugins/UzakCiglik.cs, UzakCiglik in enabled.txt. Settings: plugins/config/UzakCiglik.json.
// Script engine rules: test objects with != null, no static fields that change, callbacks with one parameter at most.
using RustLegacy;

public class UzakCiglikConfig
{
	/// <summary>Seconds between two screams for a player: a random time between these two.</summary>
	public float MinSeconds { get; set; } = 600f;
	public float MaxSeconds { get; set; } = 1500f;
	/// <summary>How far from the player the scream comes, in meters. No player is ever closer to it than MinMeters.</summary>
	public float MinMeters { get; set; } = 80f;
	public float MaxMeters { get; set; } = 200f;
	/// <summary>Only between NightFrom and NightTo (the hour of the island).</summary>
	public bool OnlyAtNight { get; set; } = false;
	public float NightFrom { get; set; } = 20f;
	public float NightTo { get; set; } = 6f;
	/// <summary>One is drawn at random, never the same twice in a row.</summary>
	public List<string> Sounds { get; set; } = new List<string>
	{
		"sounds/ciglik/ciglik_1.sound", "sounds/ciglik/ciglik_2.sound", "sounds/ciglik/ciglik_3.sound", "sounds/ciglik/ciglik_4.sound",
		"sounds/ciglik/ciglik_5.sound", "sounds/ciglik/ciglik_6.sound", "sounds/ciglik/ciglik_7.sound", "sounds/ciglik/ciglik_8.sound",
	};
}

public class UzakCiglik : RustPlugin
{
	const float Meter = 39.37f;
	/// <summary>The .sound files are silent beyond this ("Distance": 16000 inches).</summary>
	const float HearMeters = 406f;
	UzakCiglikConfig _config;
	/// <summary>Steam id of a player -> when their next scream is due.</summary>
	readonly Dictionary<string, float> _next = new Dictionary<string, float>();
	int _last = -1;

	public override string Description => "Screams far away, at random.";

	public override void OnLoaded()
	{
		_config = LoadConfig<UzakCiglikConfig>();
		AddCommand( "ciglik", OnScream, "A distant scream now", true, "[number]" );
		AddCommand( "scream", OnScream, "A distant scream now", true, "[number]" );
		Every( 2f, Tick );
	}

	void Tick()
	{
		if ( _config.Sounds == null || _config.Sounds.Count == 0 ) return;
		var now = RealTime.Now;
		foreach ( var p in Players.ToList() )
		{
			if ( p == null || p.IsDead ) continue;
			var id = p.SteamId.ToString();
			if ( !_next.ContainsKey( id ) ) { _next[id] = now + Wait(); continue; }
			if ( now < _next[id] ) continue;
			if ( _config.OnlyAtNight && !Night() ) { _next[id] = now + Wait(); continue; }
			var at = Spot( p.WorldPosition );
			if ( !at.HasValue ) { _next[id] = now + 10f; continue; }   // no good spot around: again soon
			_next[id] = now + Wait();
			Scream( at.Value, Pick() );
		}
	}

	void Scream( Vector3 at, int index )
	{
		_last = index;
		PlaySound( _config.Sounds[index], at, HearMeters );
		foreach ( var p in Players )
			if ( p != null && Meters( p.WorldPosition, at ) < HearMeters ) _next[p.SteamId.ToString()] = RealTime.Now + Wait();
	}

	float Wait()
	{
		var min = Math.Max( 5f, _config.MinSeconds );
		return Game.Random.Float( min, Math.Max( min, _config.MaxSeconds ) );
	}

	int Pick()
	{
		var n = _config.Sounds.Count;
		var i = Game.Random.Int( 0, n - 1 );
		if ( i == _last && n > 1 ) i = ( i + Game.Random.Int( 1, n - 1 ) ) % n;
		return i;
	}

	/// <summary>A point just above the ground, MinMeters..MaxMeters from there and not closer than MinMeters to any player; none when not found.</summary>
	Vector3? Spot( Vector3 from )
	{
		var min = Math.Max( 0f, _config.MinMeters );
		var max = Math.Max( min, _config.MaxMeters );
		for ( var tries = 0; tries < 12; tries++ )
		{
			var dir = Rotation.FromYaw( Game.Random.Float( 0f, 360f ) ).Forward;
			var at = from + dir * Game.Random.Float( min, max ) * Meter;
			var tr = Scene.Trace.Ray( at.WithZ( from.z + 6000f ), at.WithZ( from.z - 6000f ) )
				.WithoutTags( "player", "trigger", "hostilebot", "animal", "ragdoll" ).Run();
			if ( !tr.Hit || tr.EndPosition.z < 0f ) continue;   // nothing there, or the sea
			var spot = tr.EndPosition + Vector3.Up * 60f;
			var close = false;
			foreach ( var p in Players )
				if ( p != null && Meters( p.WorldPosition, spot ) < min ) { close = true; break; }
			if ( !close ) return spot;
		}
		return null;
	}

	bool Night() => _config.NightFrom > _config.NightTo ? Hour >= _config.NightFrom || Hour < _config.NightTo : Hour >= _config.NightFrom && Hour < _config.NightTo;

	static float Meters( Vector3 a, Vector3 b ) => ( a - b ).Length / Meter;

	void OnScream( ChatCommand cmd )
	{
		var p = cmd.Player;
		if ( p == null ) return;
		var tr = CallPlugin( "Dil", "lang", p.SteamId ) == "tr";
		if ( _config.Sounds == null || _config.Sounds.Count == 0 )
		{
			Reply( p, tr ? "Ayar dosyasında ses yok." : "No sounds in the settings." );
			return;
		}
		var index = Pick();
		var n = 0;
		if ( int.TryParse( cmd.Arg( 0 ), out n ) && n >= 1 && n <= _config.Sounds.Count ) index = n - 1;
		var at = Spot( p.WorldPosition );
		if ( !at.HasValue )
		{
			Reply( p, tr ? "Etrafta uygun bir nokta bulunamadı, başka yerde dene." : "No good spot around, try somewhere else." );
			return;
		}
		Scream( at.Value, index );
		var m = (int)Meters( p.WorldPosition, at.Value );
		Reply( p, tr ? $"Çığlık {index + 1}, {m} m uzakta." : $"Scream {index + 1}, {m} m away." );
	}
}
