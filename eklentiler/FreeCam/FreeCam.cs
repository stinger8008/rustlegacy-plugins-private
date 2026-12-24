// FreeCam: an admin leaves their body and flies around as a camera, through walls too, while their character stays where it stood.
// /freecam (or /kamera, or Server plugin key 3, K by default) goes out and comes back; coming back puts them where they left.
// The game gives plugins no camera of their own. So the player's real body flies, hidden from everyone, and a stand-in (a bot that
// cannot be hurt, with their name, armor and the item they held) stands in its place.
// While away: nothing hurts them, health, food and radiation are put back as they were, their hands are empty, and they cannot
// loot, use doors, build, drop, eat or drive.
// Admins only: the game keeps a body hidden for admins alone, and a camera through walls would be a cheat for the others.
// If the server stops while someone is away, plugins/data/FreeCam.json brings them back to their spot when they join.
// Install: plugins/FreeCam.cs, FreeCam in enabled.txt. Texts: English or Turkish (Dil plugin).
// Script engine rules: test objects with != null, no static fields that change, callbacks with one parameter at most.
using RustLegacy;

public class FreeCamSpot
{
	public float X { get; set; }
	public float Y { get; set; }
	public float Z { get; set; }
	public float Yaw { get; set; }
	public float Pitch { get; set; }
	public float Health { get; set; }
	public float Calories { get; set; }
	public float Radiation { get; set; }
	/// <summary>They were already flying (/fly): they fly again once back.</summary>
	public bool Flying { get; set; }
	/// <summary>Belt slot in hand, 1 to 6; 0: empty hands.</summary>
	public int Slot { get; set; }
}

public class FreeCamData
{
	/// <summary>SteamID -> where the body of someone who is away stands.</summary>
	public Dictionary<string, FreeCamSpot> Away { get; set; } = new Dictionary<string, FreeCamSpot>();
}

public class FreeCam : RustPlugin
{
	FreeCamData _data;
	/// <summary>SteamID -> the stand-in of those who are away now.</summary>
	readonly Dictionary<string, HostileBot> _bodies = new Dictionary<string, HostileBot>();

	public override string Description => "Free camera for admins: /freecam";

	public override string TileNote( RustPlayer player ) => IsAway( player ) ? L( player, "On" ) : L( player, "Off" );

	public override void OnLoaded()
	{
		_data = LoadData<FreeCamData>();
		AddCommand( "freecam", OnFreeCam, "Free camera on or off", true );
		AddCommand( "kamera", OnFreeCam, "Free camera on or off", true );
		AddTile( new PluginTile { Label = "Free camera", Command = "/freecam", Icon = "videocam", Category = "World", AdminOnly = true, Description = "Leave your body and look around" } );
		Every( 0.5f, Check );
		foreach ( var p in Players ) OnPlayerConnected( p );
	}

	public override void OnUnloaded()
	{
		foreach ( var p in Players )
			if ( IsAway( p ) ) ComeBack( p, "" );
	}

	bool IsAway( RustPlayer p ) => p != null && _bodies.ContainsKey( p.SteamId );

	void ShowButton( RustPlayer p )
	{
		if ( !IsAdmin( p ) ) return;
		SetButton( p, "cam", IsAway( p ) ? "<b>" + L( p, "Free camera: ON" ) + "</b>" : L( p, "Free camera: OFF" ), "/freecam", 3 );
	}

	void OnFreeCam( ChatCommand cmd )
	{
		var p = cmd.Player;
		if ( IsAway( p ) ) ComeBack( p, "Back in your body." );
		else GoOut( p );
	}

	// ---------- out and back ----------

	void GoOut( RustPlayer p )
	{
		if ( p.IsDead ) { Reply( p, L( p, "Respawn first." ) ); return; }
		if ( Playing( p ) != "" || RoomOf( p ) != null ) { Notify( p, L( p, "Not during a game" ) ); return; }
		if ( p.Seated || p.Parachuting ) { Notify( p, L( p, "Get out of the vehicle first" ) ); return; }
		if ( p.HideBody ) { Notify( p, L( p, "Turn off your hidden body in the admin menu first" ) ); return; }

		var at = p.WorldPosition;
		var look = p.Controller.EyeAngles;
		var body = StandIn( p, at, look.yaw );
		if ( body == null ) { Reply( p, L( p, "The free camera could not start (see the console)." ) ); return; }

		_bodies[p.SteamId] = body;
		_data.Away[p.SteamId] = new FreeCamSpot { X = at.x, Y = at.y, Z = at.z, Yaw = look.yaw, Pitch = look.pitch, Health = p.Health, Calories = p.Calories,
			Radiation = p.Radiation, Flying = p.IsFlying, Slot = p.Inventory.ActiveBeltSlot + 1 };
		SaveData( _data );

		HoldSlot( p, 0 );
		p.HideBody = true;
		SetFly( p, true );
		// behind and above the character, so that it is the first thing they see
		var back = Rotation.FromYaw( look.yaw ).Forward * -140f;
		p.Teleport( at + back + Vector3.Up * 30f );
		SetLook( p, look.yaw, 10f );
		SetHudText( p, "cam", "<b>" + L( p, "Free camera" ) + "</b> - " + L( p, "/freecam or the same key: back to your body" ), "top" );
		Reply( p, L( p, "Free camera: <b>W A S D</b> to move, <b>Space</b> up, <b>Ctrl</b> down, <b>Shift</b> faster. Your character waits here, nothing can hurt it." ) );
		ShowButton( p );
	}

	/// <summary>A bot that looks like this player: name, armor, item in hand, crouched or standing.</summary>
	HostileBot StandIn( RustPlayer p, Vector3 at, float yaw )
	{
		var name = "FreeCam " + p.SteamId;
		var kit = new Dictionary<string, int>();
		for ( var i = 0; i < 4; i++ )
		{
			var piece = p.Inventory.Get( PlayerInventory.ArmorStart + i ).Definition;
			if ( piece != null ) kit[piece.Title] = 1;
		}
		DefineBot( new PluginBot { Name = name, Behavior = "passive", Invulnerable = true, NoTorch = true, Kit = kit, Pose = p.Controller.IsDucking ? "crouch" : "" } );
		var bot = SpawnBot( name, at + Vector3.Up * 10f, yaw );
		if ( bot == null ) return null;
		bot.DisplayName = p.DisplayName;
		var held = p.Inventory.ActiveStack.Definition;
		if ( held != null )
		{
			bot.ShownVariantId = held.VariantId;
			bot.ShownItemId = held.ItemId;
		}
		return bot;
	}

	void RemoveBody( string id )
	{
		if ( !_bodies.ContainsKey( id ) ) return;
		var bot = _bodies[id];
		_bodies.Remove( id );
		if ( bot != null && bot.IsValid ) RemoveBot( bot );
	}

	/// <summary>Back in the body, with the vitals they left with. why: an English text told to them, "" for none.</summary>
	void ComeBack( RustPlayer p, string why )
	{
		RemoveBody( p.SteamId );
		RemoveHudText( p, "cam" );
		p.HideBody = false;
		SetFly( p, false );
		if ( _data.Away.ContainsKey( p.SteamId ) )
		{
			var spot = _data.Away[p.SteamId];
			_data.Away.Remove( p.SteamId );
			SaveData( _data );
			if ( !p.IsDead )
			{
				p.Teleport( new Vector3( spot.X, spot.Y, spot.Z ) );
				SetLook( p, spot.Yaw, spot.Pitch );
				p.Health = Math.Clamp( spot.Health, 1f, p.MaxHealth );
				p.Calories = spot.Calories;
				p.Radiation = spot.Radiation;
				if ( spot.Flying ) SetFly( p, true );
				HoldSlot( p, spot.Slot );
			}
		}
		if ( why != "" ) Reply( p, L( p, why ) );
		ShowButton( p );
	}

	/// <summary>Twice a second: whoever lost the flight or the hidden body (the admin menu, admin rights taken away) comes back.</summary>
	void Check()
	{
		if ( _bodies.Count == 0 ) return;
		foreach ( var p in Players.ToList() )
			if ( IsAway( p ) && !p.IsDead && (!p.IsFlying || !p.HideBody) ) ComeBack( p, "Free camera ended: back in your body." );
	}

	// ---------- joins, leaves, deaths ----------

	public override void OnPlayerConnected( RustPlayer player )
	{
		ShowButton( player );
		if ( IsAway( player ) || !_data.Away.ContainsKey( player.SteamId ) ) return;
		// the server stopped while they were away: the save has the camera's spot. After the game has given them back their admin modes.
		After( 3f, () => { if ( player != null && player.IsValid && !IsAway( player ) ) ComeBack( player, "Free camera ended: back in your body." ); } );
	}

	/// <summary>Before the game saves them: they sleep where their character stood.</summary>
	public override void OnPlayerDisconnected( RustPlayer player )
	{
		if ( !IsAway( player ) ) return;
		if ( _data.Away.ContainsKey( player.SteamId ) ) _data.Away[player.SteamId].Flying = false;
		ComeBack( player, "" );
	}

	public override void OnPlayerDeath( RustPlayer player, RustLegacy.DamageInfo info )
	{
		if ( IsAway( player ) ) ComeBack( player, "" );
	}

	public override void OnWipe( bool full )
	{
		_data.Away.Clear();
		SaveData( _data );
	}

	// ---------- a camera has no hands ----------

	bool? NotAway( RustPlayer p )
	{
		if ( IsAway( p ) ) return false;
		return null;
	}

	public override bool? CanHoldItem( RustPlayer player, ItemDefinition item ) => NotAway( player );
	public override bool? CanUseItem( RustPlayer player, ItemDefinition item ) => NotAway( player );
	public override bool? CanDropItem( RustPlayer player, ItemDefinition item ) => NotAway( player );
	public override bool? CanLoot( RustPlayer player, GameObject container ) => NotAway( player );
	public override bool? CanUseDoor( RustPlayer player, GameObject door ) => NotAway( player );
	public override bool? CanBuild( RustPlayer player, ItemDefinition item, Vector3 position ) => NotAway( player );
	public override bool? CanEnterVehicle( RustPlayer player, Vehicle vehicle ) => NotAway( player );

	public override string CanRunCommand( RustPlayer player, string command, string[] args )
	{
		if ( command == "fly" && IsAway( player ) ) return L( player, "Leave the free camera first: /freecam" );
		return null;
	}

	// ---------- language: the Dil plugin gives each player English or Turkish (/lang tr | en) ----------

	/// <summary>english in this player's language (the Dil plugin's table); English without that plugin.</summary>
	string L( RustPlayer p, string english )
	{
		if ( p == null ) return english;
		var s = CallPlugin( "Dil", "t", p.SteamId, english );
		return s == null || s == "" ? english : s;
	}
}
