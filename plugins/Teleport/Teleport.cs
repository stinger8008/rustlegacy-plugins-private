// Teleport: admins move themselves and others. /tp (or /isinlan) opens a window with the players online.
// Commands (admins only):
//   /tp                   The window: go to a player, or bring one
//   /tp <player>          Go beside a player (part of the name, or SteamID)
//   /tp here <player>     Bring a player to you                         (Turkish: /tp cek <player>)
//   /tp aim               Go where you look, 1500 m at most             (/tp bak)
//   /tp <x> <y> [z]       Go to a point, in meters; without z: on the ground, or on the roof there
//   /tp pos               Your own coordinates, to use with the line above (/tp konum)
//   /tp back [player]     Back to where you, or that player, were before the last teleport (/tp geri)
// Nobody is moved while dead, under a parachute, or in a mini-game of another plugin. A driver gets out of the car first.
// The spots of /tp back are forgotten when the plugins restart.
// Install: plugins/Teleport.cs, Teleport in enabled.txt. Texts: English or Turkish (Dil plugin).
// Script engine rules: test objects with != null, no static fields that change, callbacks with one parameter at most.
using RustLegacy;

public class Teleport : RustPlugin
{
	/// <summary>SteamID -> where they stood before their last teleport.</summary>
	readonly Dictionary<string, Vector3> _before = new Dictionary<string, Vector3>();

	public override string Description => "Admins teleport to players, places and back: /tp";

	public override void OnLoaded()
	{
		var args = "<player> | here <player> | aim | <x> <y> [z] | pos | back [player]";
		AddCommand( "tp", OnTp, "Teleport to a player, a place, or back", true, args );
		AddCommand( "isinlan", OnTp, "Teleport to a player, a place, or back", true, "<oyuncu> | cek <oyuncu> | bak | <x> <y> [z] | konum | geri [oyuncu]" );
		AddTile( new PluginTile { Label = "Teleport", Command = "/tp", Icon = "near_me", Category = "World", AdminOnly = true, Description = "Go to a player or bring one" } );
	}

	public override void OnWipe( bool full ) => _before.Clear();

	void OnTp( ChatCommand cmd )
	{
		var p = cmd.Player;
		if ( cmd.Args.Length == 0 ) { ShowPlayers( p, false ); return; }
		var what = cmd.Arg( 0 );
		if ( what == "menu" ) { ShowPlayers( p, cmd.Arg( 1 ) == "here" ); return; }
		if ( what == "here" || what == "cek" || what == "çek" ) { Bring( p, NameFrom( cmd, 1 ) ); return; }
		if ( what == "aim" || what == "bak" ) { GoToAim( p ); return; }
		if ( what == "pos" || what == "konum" ) { TellPosition( p ); return; }
		if ( what == "back" || what == "geri" ) { Back( p, NameFrom( cmd, 1 ) ); return; }
		if ( GoToPoint( p, cmd ) ) return;
		GoToPlayer( p, NameFrom( cmd, 0 ) );
	}

	/// <summary>The words from this one on: names have spaces.</summary>
	string NameFrom( ChatCommand cmd, int first )
	{
		var name = "";
		for ( var i = first; i < cmd.Args.Length; i++ ) name += (name == "" ? "" : " ") + cmd.Args[i];
		return name.Trim();
	}

	// ---------- the commands ----------

	void GoToPlayer( RustPlayer p, string name )
	{
		var target = Find( p, name );
		if ( target == null ) return;
		if ( target.SteamId == p.SteamId ) { Reply( p, L( p, "That is you." ) ); return; }
		if ( !MayMove( p, p ) || !MayMove( p, target ) ) return;
		Move( p, Beside( target ) );
		LookAt( p, target.GameObject );
		Reply( p, L1( p, "You are beside <b>{0}</b>. To return: /tp back", target.DisplayName ) );
		Puts( $"{p.DisplayName} ({p.SteamId}) teleported to {target.DisplayName} ({target.SteamId})" );
	}

	void Bring( RustPlayer p, string name )
	{
		if ( name == "" ) { ShowPlayers( p, true ); return; }
		var target = Find( p, name );
		if ( target == null ) return;
		if ( target.SteamId == p.SteamId ) { Reply( p, L( p, "That is you." ) ); return; }
		if ( !MayMove( p, p ) || !MayMove( p, target ) ) return;
		Move( target, Beside( p ) );
		Notify( target, L( target, "An admin brought you here" ) );
		Reply( p, L1( p, "<b>{0}</b> is beside you. To send them back: /tp back {0}", target.DisplayName ) );
		Puts( $"{p.DisplayName} ({p.SteamId}) brought {target.DisplayName} ({target.SteamId})" );
	}

	void GoToAim( RustPlayer p )
	{
		if ( !MayMove( p, p ) ) return;
		var aim = Aim( p, 1500f );
		if ( aim == null || aim.Meters <= 0f ) { Reply( p, L( p, "Nothing to land on there. Look at the ground or a building." ) ); return; }
		// a little off the surface, so that a wall does not hold them
		Move( p, aim.Point + aim.Normal * 24f );
		Reply( p, L( p, "Teleported. To return: /tp back" ) );
	}

	/// <summary>True when the words are coordinates, moved or not.</summary>
	bool GoToPoint( RustPlayer p, ChatCommand cmd )
	{
		if ( cmd.Args.Length != 2 && cmd.Args.Length != 3 ) return false;
		var n = new float[3];
		for ( var i = 0; i < cmd.Args.Length; i++ )
		{
			float value = 0f;
			if ( !float.TryParse( cmd.Args[i].Trim( ',' ), out value ) ) return false;
			n[i] = value;
		}
		// the island is about 4 km from its middle to its edge; far beyond, the numbers are a mistake
		if ( Math.Abs( n[0] ) > 10000f || Math.Abs( n[1] ) > 10000f || Math.Abs( n[2] ) > 3000f ) { Reply( p, L( p, "Too far: coordinates are in meters. Yours: /tp pos" ) ); return true; }
		if ( !MayMove( p, p ) ) return true;
		var at = new Vector3( n[0] * Meter, n[1] * Meter, n[2] * Meter );
		if ( cmd.Args.Length == 2 )
		{
			var tr = Scene.Trace.Ray( at.WithZ( 60000f ), at.WithZ( -5000f ) ).WithoutTags( "player", "trigger", "hostilebot", "animal", "ragdoll" ).Run();
			if ( !tr.Hit ) { Reply( p, L( p, "There is no ground at that point." ) ); return true; }
			at = tr.HitPosition + Vector3.Up * 4f;
		}
		Move( p, at );
		Reply( p, L( p, "Teleported. To return: /tp back" ) );
		return true;
	}

	void TellPosition( RustPlayer p )
	{
		var at = p.WorldPosition;
		var numbers = $"{at.x / Meter:0} {at.y / Meter:0} {at.z / Meter:0.0}";
		Reply( p, L2( p, "You are at <b>{0}</b> ({1}).", numbers, MapCell( at ) ) );
	}

	void Back( RustPlayer p, string name )
	{
		var who = name == "" ? p : Find( p, name );
		if ( who == null ) return;
		if ( !_before.ContainsKey( who.SteamId ) ) { Reply( p, L( p, "No earlier spot to return to." ) ); return; }
		if ( !MayMove( p, who ) ) return;
		// the spot left now is kept in its place: a second /tp back goes there again
		Move( who, _before[who.SteamId] );
		if ( who.SteamId == p.SteamId ) { Reply( p, L( p, "Back where you were." ) ); return; }
		Notify( who, L( who, "An admin sent you back" ) );
		Reply( p, L1( p, "<b>{0}</b> is back where they were.", who.DisplayName ) );
		Puts( $"{p.DisplayName} ({p.SteamId}) sent back {who.DisplayName} ({who.SteamId})" );
	}

	// ---------- window ----------

	void ShowPlayers( RustPlayer p, bool here )
	{
		var menu = new PluginMenu { Title = L( p, "Teleport" ), Icon = "near_me", Color = "#ccff00", Search = true };
		menu.Tabs.Add( new PluginMenuButton { Label = L( p, "Go to a player" ), Icon = "near_me", Command = "/tp menu", Selected = !here } );
		menu.Tabs.Add( new PluginMenuButton { Label = L( p, "Bring a player" ), Icon = "person_add", Command = "/tp menu here", Selected = here } );
		var others = 0;
		foreach ( var other in Players )
		{
			if ( other == null || other.SteamId == p.SteamId ) continue;
			others++;
			menu.Buttons.Add( new PluginMenuButton { Label = other.DisplayName, Icon = "person", Disabled = other.IsDead,
				Note = other.IsDead ? L( p, "Dead" ) : $"{MapCell( other.WorldPosition )}, {Meters( p.WorldPosition, other.WorldPosition ):0} m",
				Command = (here ? "/tp here " : "/tp ") + other.SteamId } );
		}
		if ( others == 0 ) menu.Text = L( p, "Nobody else is online." );
		menu.Buttons.Add( new PluginMenuButton { Label = L( p, "Where I look" ), Icon = "my_location", Command = "/tp aim", Bottom = true } );
		menu.Buttons.Add( new PluginMenuButton { Label = L( p, "Back" ), Icon = "undo", Command = "/tp back", Bottom = true, Disabled = !_before.ContainsKey( p.SteamId ) } );
		ShowMenu( p, menu );
	}

	// ---------- helpers ----------

	RustPlayer Find( RustPlayer p, string name )
	{
		var found = FindPlayer( name );
		if ( found == null ) Reply( p, L1( p, "No player called <b>{0}</b> online.", name ) );
		return found;
	}

	/// <summary>Whether who can be moved now; if not, p (who asked) is told why.</summary>
	bool MayMove( RustPlayer p, RustPlayer who )
	{
		var self = who.SteamId == p.SteamId;
		if ( who.IsDead ) { Reply( p, self ? L( p, "Respawn first." ) : L1( p, "<b>{0}</b> is dead.", who.DisplayName ) ); return false; }
		if ( who.Parachuting ) { Reply( p, L( p, "Not under a parachute." ) ); return false; }
		if ( Playing( who ) != "" || RoomOf( who ) != null )
		{
			Reply( p, self ? L( p, "Not during a game" ) : L1( p, "<b>{0}</b> is in a game.", who.DisplayName ) );
			return false;
		}
		return true;
	}

	void Move( RustPlayer who, Vector3 to )
	{
		_before[who.SteamId] = who.WorldPosition;
		who.Teleport( to );
	}

	/// <summary>A free spot with a floor about 1.4 m from this player: behind, then the sides, then in front. None: their own spot.</summary>
	Vector3 Beside( RustPlayer target )
	{
		var at = target.WorldPosition;
		var yaw = target.Controller.EyeAngles.yaw;
		var turns = new List<float> { 180f, 90f, 270f, 0f };
		foreach ( var turn in turns )
		{
			var way = Rotation.FromYaw( yaw + turn ).Forward;
			var chest = at + Vector3.Up * 45f;
			var wall = Scene.Trace.Ray( chest, chest + way * 80f ).WithoutTags( "player", "trigger", "ragdoll" ).Run();
			if ( wall.Hit ) continue;
			var spot = chest + way * 55f;
			var floor = Scene.Trace.Ray( spot, spot + Vector3.Down * 120f ).WithoutTags( "player", "trigger", "ragdoll" ).Run();
			if ( floor.Hit ) return floor.HitPosition + Vector3.Up * 4f;
		}
		return at;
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
}
