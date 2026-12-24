// ZombieSkin: the game's zombies wear the Codename Cure: Reanimated models (GMod), from the "Rust Legacy Apache" Workshop addon.
// Each species gets its own model, animations and head bone through SetMobLook; stats stay the game's own:
//   Zombie (walks, normal), Fast Zombie (runs, weaker), Slow Zombie (heavy, strong).
// A species with Model "" keeps the game's own zombie. Change them in plugins/config/ZombieSkin.json, then rl_plugins_reload.
// Zombie = civilian man (sivil), Fast Zombie = woman (kadin), Slow Zombie = soldier (asker).
// The plugin makes every player load the addon (a tiny invisible piece on them) and replaces the zombies already on the
// island once, so the new ones come with the new model.
// Admin: /zombi yenile replaces the zombies on the island.
// Admin: /zombie (or /zombi) [zombie|fast|slow] spawns one in front of you. Texts: English or Turkish (Dil plugin).
// Install: plugins/ZombieSkin.cs, ZombieSkin in enabled.txt.
// Script engine rules: test objects with != null, no static fields that change, callbacks with one parameter at most.
using RustLegacy;

public class ZombieSkinLook
{
	public string Species { get; set; } = "";
	/// <summary>.vmdl path in the addon; "" keeps the game's own model.</summary>
	public string Model { get; set; } = "";
	public string HeadBone { get; set; } = "ValveBiped_Bip01_Head1";
	public string Idle { get; set; } = "idle";
	public string Walk { get; set; } = "walk";
	public string Run { get; set; } = "run";
	public string Attack { get; set; } = "attack";
	public string Hit { get; set; } = "hit";
}

public class ZombieSkinConfig
{
	/// <summary>A small model of the addon, worn invisible by every player so that their game loads the addon.</summary>
	public string AnchorModel { get; set; } = "models/barber/anchor.vmdl";
	/// <summary>Seconds after the plugin starts before the zombies on the island are replaced (0 = never).</summary>
	public float RefreshAfterSeconds { get; set; } = 15f;
	public List<ZombieSkinLook> Looks { get; set; } = new List<ZombieSkinLook>
	{
		new ZombieSkinLook { Species = "Zombie", Model = "models/zombies/sivil/sivil.vmdl" },
		new ZombieSkinLook { Species = "Fast Zombie", Model = "models/zombies/kadin/kadin.vmdl" },
		new ZombieSkinLook { Species = "Slow Zombie", Model = "models/zombies/asker/asker.vmdl" },
	};
}

public class ZombieSkin : RustPlugin
{
	ZombieSkinConfig _config;
	readonly Dictionary<string, int> _anchors = new Dictionary<string, int>();
	readonly Dictionary<string, RustPlayer> _anchorOwners = new Dictionary<string, RustPlayer>();

	public override string Description => "Codename Cure models for the zombies.";

	public override void OnLoaded()
	{
		_config = LoadConfig<ZombieSkinConfig>();
		AddCommand( "zombi", OnZombi, "A zombie in front of you", true, "[zombie|fast|slow|yenile]" );
		AddCommand( "zombie", OnZombi, "A zombie in front of you", true, "[zombie|fast|slow|yenile]" );
		foreach ( var p in Players ) Anchor( p );
		if ( _config.RefreshAfterSeconds > 0f ) After( _config.RefreshAfterSeconds, () => Puts( $"{Refresh()} zombies replaced" ) );
		// last: SetMobLook is not in every game version yet, and stops OnLoaded where it is missing
		foreach ( var l in _config.Looks )
		{
			if ( l.Model == "" ) { SetMobLook( l.Species, null ); continue; }
			SetMobLook( l.Species, new PluginMob { Model = l.Model, HeadBone = l.HeadBone, Idle = l.Idle, Walk = l.Walk, Run = l.Run, Attack = l.Attack, Hit = l.Hit } );
		}
	}

	public override void OnPlayerConnected( RustPlayer player ) => Anchor( player );

	public override void OnPlayerRespawned( RustPlayer player ) => Anchor( player );

	public override void OnPlayerDisconnected( RustPlayer player )
	{
		if ( player != null ) Drop( player.SteamId );
	}

	// A tiny hidden triangle worn on the head bone (AttachModel): it moves with the head, so nothing trails behind the player.
	void Anchor( RustPlayer p )
	{
		if ( p == null ) return;
		Drop( p.SteamId );
		var h = AttachModel( p, _config.AnchorModel, "", "", "RustPlayer_Head1", true );
		if ( h == 0 ) return;
		_anchors[p.SteamId] = h;
		_anchorOwners[p.SteamId] = p;
	}

	void Drop( string id )
	{
		if ( !_anchors.ContainsKey( id ) ) return;
		if ( _anchorOwners.ContainsKey( id ) && _anchorOwners[id] != null ) DetachModel( _anchorOwners[id], _anchors[id] );
		_anchors.Remove( id );
		_anchorOwners.Remove( id );
	}

	/// <summary>Removes the zombies on the island; the game's spawners bring new ones.</summary>
	int Refresh()
	{
		var n = 0;
		foreach ( var a in Scene.GetAllComponents<Animal>().ToList() )
			if ( a != null && a.Species != null && a.Species.IsZombie && !a.IsDead ) { a.GameObject.Destroy(); n++; }
		return n;
	}

	public override void OnUnloaded()
	{
		foreach ( var id in _anchors.Keys.ToList() ) Drop( id );
		foreach ( var l in _config.Looks ) SetMobLook( l.Species, null );
	}

	void OnZombi( ChatCommand cmd )
	{
		var p = cmd.Player;
		var what = cmd.Arg( 0 );
		if ( what == "yenile" ) { Reply( p, L1( p, "{0} zombies removed, new ones come soon.", Refresh() ) ); return; }
		var species = what == "fast" ? "Fast Zombie" : what == "slow" ? "Slow Zombie" : "Zombie";
		var forward = p.Controller.EyeAngles.ToRotation().Forward.WithZ( 0f ).Normal;
		var z = SpawnMob( species, p.WorldPosition + forward * 300f + Vector3.Up * 20f );
		Reply( p, z != null ? L1( p, "A {0} in front of you.", species ) : L( p, "No zombie came out (see the console)." ) );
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
