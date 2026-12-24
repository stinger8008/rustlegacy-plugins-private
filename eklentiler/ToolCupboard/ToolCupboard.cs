// ToolCupboard: a Tool Cupboard protects the base it stands in.
// - Put it down inside your base (on a foundation or a ceiling). Around it, and around the whole building it stands on,
//   only its owner and the players they add can place building pieces or objects. Everybody else reads "Cannot build here".
// - E opens its menu: the owner adds or removes players (online ones by a click, others by name or SteamID), adds their whole
//   team, or picks the cupboard up. /tc does the same from inside the area: /tc add <name>, /tc remove <name>, /tc list.
// - Explosive Charges can still be placed (raids), and the cupboard itself can be broken: the protection ends with it.
// - The cupboard is a real placed object of the game: the world save keeps it, a wipe removes it. Who may build is kept in
//   plugins/data/ToolCupboard.json, by its position.
// - One cupboard per area: a second one is refused inside a protected area. Where two areas overlap, the older one decides.
// - Admins follow the rule like everybody (so it can be tested); /tc admin turns their bypass on or off. /tc give: one cupboard.
// - Other plugins ask before they place something: CallPlugin( "ToolCupboard", "blocked", steamId, x, y ) is "yes" or "no".
// Install: plugins/ToolCupboard.cs ("ToolCupboard" in enabled.txt). Settings: plugins/config/ToolCupboard.json.
// Texts: English or Turkish for each player (Dil plugin, /lang).
// Script engine rules: test objects with != null, no static fields that change, callbacks with one parameter at most.
using RustLegacy;

public class ToolCupboardConfig
{
	/// <summary>Meters protected around the cupboard.</summary>
	public float RadiusMeters { get; set; } = 25f;
	/// <summary>Meters protected around every piece of the building it stands on, however big (0: only the radius above).</summary>
	public float BuildingMarginMeters { get; set; } = 15f;
	/// <summary>It must stand on a foundation or a ceiling.</summary>
	public bool NeedsBuilding { get; set; } = true;
	/// <summary>Health: tools, weapons and explosives break it. A wood wall has 1000.</summary>
	public float Health { get; set; } = 1000f;
	/// <summary>It does not wear out with time.</summary>
	public bool NoDecay { get; set; } = true;
	public Dictionary<string, int> Cost { get; set; } = new Dictionary<string, int> { { "Wood", 300 }, { "Metal Fragments", 50 } };
	public float CraftSeconds { get; set; } = 20f;
	public bool NeedsWorkbench { get; set; } = false;
	/// <summary>Items anybody may place in a protected area, by name. Explosive Charges always may.</summary>
	public List<string> AlwaysAllowed { get; set; } = new List<string>();
	/// <summary>Our own model (the "apache" Workshop addon); FallbackModel, a model of the game, shows while the addon lacks it.</summary>
	public string Model { get; set; } = "models/toolcupboard/tool_cupboard.vmdl";
	public string FallbackModel { get; set; } = "models/legacy/prop_tool_cabinet/prop_tool_cabinet.vmdl";
	/// <summary>Inventory icon: an https picture or the name of a game item.</summary>
	public string Icon { get; set; } = "https://raw.githubusercontent.com/stinger8008/rustlegacy-icons/main/toolcupboard/tool_cupboard.png";
}

public class ToolCupboardPlayer
{
	public string Steam { get; set; } = "";
	public string Name { get; set; } = "";
}

/// <summary>Who may build around one cupboard. It never moves, so its position tells which one it is.</summary>
public class ToolCupboardRecord
{
	public float X { get; set; }
	public float Y { get; set; }
	public float Z { get; set; }
	public string Owner { get; set; } = "";
	public string OwnerName { get; set; } = "";
	/// <summary>Unix seconds: where two areas overlap, the older cupboard decides.</summary>
	public long Placed { get; set; }
	public List<ToolCupboardPlayer> Allowed { get; set; } = new List<ToolCupboardPlayer>();
}

public class ToolCupboardData
{
	public List<ToolCupboardRecord> Cupboards { get; set; } = new List<ToolCupboardRecord>();
}

/// <summary>A cupboard standing on the island now.</summary>
public class ToolCupboardLive
{
	public DeployableObject Placed;
	public GameObject Object;
	public ToolCupboardRecord Record;
	/// <summary>The pieces of the building it stands on.</summary>
	public List<Vector3> Pieces = new List<Vector3>();
}

public class ToolCupboard : RustPlugin
{
	const float Meter = 39.37f;
	const string ItemId = "tool_cupboard";
	const string Accent = "#c98a3c";
	const string Red = "#ff5a4d";
	const string Green = "#8fd14f";

	public override string Description => "Tool Cupboard: only the players its owner adds can build around it. /tc";

	ToolCupboardConfig _config;
	ToolCupboardData _data;
	string _model = "";
	float _loadedAt;
	float _nextTouch;
	bool _dirty;
	readonly List<ToolCupboardLive> _live = new List<ToolCupboardLive>();
	/// <summary>SteamID: the cupboard whose menu they opened.</summary>
	readonly Dictionary<string, GameObject> _open = new Dictionary<string, GameObject>();
	/// <summary>Players with the cupboard's ghost in front of them.</summary>
	readonly List<string> _placing = new List<string>();
	/// <summary>Admins who build anywhere for now.</summary>
	readonly List<string> _bypass = new List<string>();
	/// <summary>SteamID: the plaque on their screen ("blocked", "allowed").</summary>
	readonly Dictionary<string, string> _shown = new Dictionary<string, string>();

	public override void OnLoaded()
	{
		_config = LoadConfig<ToolCupboardConfig>();
		_data = LoadData<ToolCupboardData>();
		_loadedAt = RealTime.Now;
		_model = ModelOk( _config.Model ) ? _config.Model : _config.FallbackModel;

		// a wooden box without its storage: placed, damaged and saved by the game
		var item = new PluginItem { Id = ItemId, Base = "Wood Storage Box", Title = "Tool Cupboard", UseLabel = "Tool Cupboard", Model = _model,
			Description = "Put it down in your base: only you and the players you add can build around it. E opens its list." };
		if ( _config.Icon != "" ) item.Icon = _config.Icon;
		item.Stats["StorageSlots"] = 0f;
		item.Stats["MaxHealth"] = Math.Max( 1f, _config.Health );
		DefineItem( item );
		var recipe = new PluginRecipe { Result = ItemId, Duration = _config.CraftSeconds, Workbench = _config.NeedsWorkbench, KnownByDefault = true };
		foreach ( var c in _config.Cost ) recipe.Ingredients[c.Key] = c.Value;
		DefineRecipe( recipe );

		AddCommand( "tc", OnCommand, "Tool Cupboard: who may build around yours", false, "[add <name> | remove <name> | list | team | clear | pickup]" );
		AddTile( new PluginTile { Label = "Tool Cupboard", Command = "/tc", Icon = "shield", Description = "Who may build around your base" } );
		Refresh();
		Every( 1f, Tick );
		Every( 0.25f, CheckHands );
		Puts( $"{_live.Count} cupboards on the island, {_data.Cupboards.Count} saved lists, model {_model}" );
	}

	public override void OnUnloaded()
	{
		SaveData( _data );
	}

	public override void OnWipe( bool full )
	{
		_data.Cupboards.Clear();
		_live.Clear();
		SaveData( _data );
	}

	public override void OnPlayerDisconnected( RustPlayer player )
	{
		_placing.Remove( player.SteamId );
		_shown.Remove( player.SteamId );
		_open.Remove( player.SteamId );
	}

	bool ModelOk( string path )
	{
		if ( path == null || path == "" ) return false;
		var model = Model.Load( path );
		return model != null && !model.IsError;
	}

	// ------------------------------------------------------------------ the cupboards and their areas

	/// <summary>Finds the cupboards of the island and the buildings under them. The world save may load after the plugin.</summary>
	void Refresh()
	{
		_live.Clear();
		foreach ( var d in Scene.GetAllComponents<DeployableObject>() )
		{
			if ( d == null || !IsItem( d.GameObject, ItemId ) ) continue;
			var live = new ToolCupboardLive { Placed = d, Object = d.GameObject, Record = RecordOf( d ) };
			var building = _config.BuildingMarginMeters > 0f ? d.Carrier() : null;
			if ( building != null )
				foreach ( var piece in building.Pieces ) if ( piece != null ) live.Pieces.Add( piece.WorldPosition );
			_live.Add( live );
		}
	}

	ToolCupboardRecord RecordAt( Vector3 at )
	{
		foreach ( var r in _data.Cupboards ) if ( at.Distance( new Vector3( r.X, r.Y, r.Z ) ) < 12f ) return r;
		return null;
	}

	/// <summary>The saved list of a cupboard; a new one when it has none (placed while the plugin was off).</summary>
	ToolCupboardRecord RecordOf( DeployableObject d )
	{
		var r = RecordAt( d.WorldPosition );
		if ( r != null ) return r;
		r = new ToolCupboardRecord { X = d.WorldPosition.x, Y = d.WorldPosition.y, Z = d.WorldPosition.z, Owner = OwnerOf( d.GameObject ), Placed = d.PlacedAt };
		var owner = Online( r.Owner );
		if ( owner != null ) r.OwnerName = owner.DisplayName;
		_data.Cupboards.Add( r );
		_dirty = true;
		return r;
	}

	float Flat( Vector3 a, Vector3 b )
	{
		var x = a.x - b.x;
		var y = a.y - b.y;
		return MathF.Sqrt( x * x + y * y ) / Meter;
	}

	bool Covers( ToolCupboardLive c, Vector3 at )
	{
		if ( c.Object == null || !c.Object.IsValid() ) return false;
		if ( Flat( c.Object.WorldPosition, at ) <= _config.RadiusMeters ) return true;
		foreach ( var piece in c.Pieces ) if ( Flat( piece, at ) <= _config.BuildingMarginMeters ) return true;
		return false;
	}

	/// <summary>The cupboard that decides at a point: the oldest whose area holds it; null: none.</summary>
	ToolCupboardLive AreaAt( Vector3 at )
	{
		ToolCupboardLive best = null;
		foreach ( var c in _live )
			if ( (best == null || c.Record.Placed < best.Record.Placed) && Covers( c, at ) ) best = c;
		return best;
	}

	ToolCupboardPlayer AllowedIn( ToolCupboardRecord r, string steam )
	{
		foreach ( var a in r.Allowed ) if ( a.Steam == steam ) return a;
		return null;
	}

	bool MayBuild( ToolCupboardRecord r, string steam ) => r.Owner == steam || AllowedIn( r, steam ) != null;

	bool Bypass( RustPlayer p ) => _bypass.Contains( p.SteamId ) && IsAdmin( p );

	string OwnerName( RustPlayer reader, ToolCupboardRecord r ) => r.OwnerName != "" ? RichChat.Strip( r.OwnerName ) : L( reader, "another player" );

	/// <summary>Not allowed there: the cupboard that refuses, null when they may build.</summary>
	ToolCupboardLive Refuser( RustPlayer p, Vector3 at )
	{
		if ( Playing( p ) != "" || Bypass( p ) ) return null;
		var area = AreaAt( at );
		return area == null || MayBuild( area.Record, p.SteamId ) ? null : area;
	}

	void TellRefused( RustPlayer p, ToolCupboardLive c )
	{
		Notify( p, new PluginNotice { Id = "tc_no", Title = L( p, "Cannot build here" ), Text = L1( p, "Protected by the Tool Cupboard of {0}", OwnerName( p, c.Record ) ),
			Icon = "block", Color = Red, Seconds = 3f } );
	}

	public override bool? CanBuild( RustPlayer player, ItemDefinition item, Vector3 position )
	{
		if ( player == null || item == null ) return null;
		if ( IsItem( item, ItemId ) ) return false;   // only with its own ghost, see OnPlaced
		if ( item.DeployableType == DeployableType.Explosive || _config.AlwaysAllowed.Contains( item.DisplayTitle ) ) return null;
		Refresh();
		var refuser = Refuser( player, position );
		if ( refuser == null ) return null;
		TellRefused( player, refuser );
		return false;
	}

	/// <summary>For the plugins that place their own objects: "blocked", SteamID, x, y (whole numbers): "yes" or "no". The player is told why.</summary>
	public override string OnPluginCall( string method, string[] args )
	{
		if ( method != "blocked" || args.Length < 3 ) return null;
		var player = Online( args[0] );
		int x = 0;
		int y = 0;
		if ( player == null || !int.TryParse( args[1], out x ) || !int.TryParse( args[2], out y ) ) return "no";
		Refresh();
		var refuser = Refuser( player, new Vector3( x, y, 0f ) );
		if ( refuser == null ) return "no";
		TellRefused( player, refuser );
		return "yes";
	}

	public override void OnBuildingDestroyed( GameObject target, RustPlayer attacker, RustLegacy.DamageInfo info )
	{
		if ( !IsItem( target, ItemId ) ) return;
		var r = RecordAt( target.WorldPosition );
		if ( r == null ) return;
		_data.Cupboards.Remove( r );
		_dirty = true;
		var owner = Online( r.Owner );
		if ( owner != null && owner != attacker )
			Notify( owner, new PluginNotice { Title = L( owner, "Your Tool Cupboard was destroyed" ), Text = L1( owner, "Anybody can build at your base now ({0})", MapCell( target.WorldPosition ) ),
				Icon = "warning", Color = Red, Seconds = 10f } );
	}

	// ------------------------------------------------------------------ putting it down (its own ghost)

	/// <summary>In hand, the game would show the ghost of its base, a box: it stays put away and its own model follows the view.</summary>
	public override bool? CanHoldItem( RustPlayer player, ItemDefinition item )
	{
		if ( item == null ) return null;
		if ( !IsItem( item, ItemId ) )
		{
			if ( _placing.Contains( player.SteamId ) ) EndPlacing( player );
			return null;
		}
		if ( Playing( player ) != "" ) return false;
		if ( !_placing.Contains( player.SteamId ) )
		{
			_placing.Add( player.SteamId );
			StartPlacing( player, new PluginPlacing { Model = _model, Label = L( player, "Tool Cupboard" ), Color = "#33ff33", Reach = 4f, Grid = 0.25f, Upright = true } );
		}
		return false;
	}

	public override void OnPlacingKey( RustPlayer player, string key )
	{
		if ( !_placing.Contains( player.SteamId ) ) return;
		if ( key == "menu" || key == "remove" || key == "undo" ) EndPlacing( player );
	}

	void EndPlacing( RustPlayer p )
	{
		_placing.Remove( p.SteamId );
		StopPlacing( p );
	}

	/// <summary>The ghost lives while the cupboard's slot is selected; refused in hand, the game may have no slot selected.</summary>
	void CheckHands()
	{
		for ( var i = _placing.Count - 1; i >= 0; i-- )
		{
			var p = Online( _placing[i] );
			if ( p == null ) { _placing.RemoveAt( i ); continue; }
			var keep = !p.IsDead && CountItem( p, ItemId ) > 0;
			var slot = p.Inventory.ActiveBeltSlot;
			if ( keep && slot >= 0 )
			{
				var stack = p.Inventory.Get( PlayerInventory.BeltStart + slot );
				keep = !stack.IsEmpty && IsItem( stack, ItemId );
			}
			if ( !keep ) EndPlacing( p );
		}
	}

	public override void OnPlaced( RustPlayer player, Vector3 position, float yaw, float pitch, float roll )
	{
		if ( !_placing.Contains( player.SteamId ) ) return;
		if ( player.IsDead || CountItem( player, ItemId ) < 1 ) { EndPlacing( player ); return; }
		if ( position.Distance( player.WorldPosition ) > 5f * Meter ) { Notify( player, L( player, "Too far" ) ); return; }
		ItemDefinition def = ItemVariants.Find( ItemId );
		if ( def == null ) return;
		Rotation rotation = Rotation.FromYaw( yaw );
		Vector3 eye = player.WorldPosition + Vector3.Up * 60f;
		GameObject body = player.GameObject;
		Scene scene = Scene;

		Refresh();
		var refuser = Refuser( player, position );
		if ( refuser != null ) { TellRefused( player, refuser ); return; }
		if ( AreaAt( position ) != null ) { Notify( player, L( player, "There is already a Tool Cupboard in this area" ), "\uf05e", 4f ); return; }
		if ( NoPlacementZone.Blocks( Scene, def, position, rotation ) ) { Notify( player, L( player, "Cannot build here" ), "\uf05e", 3f ); return; }
		string reason = null;
		if ( BuildingPlacer.IsBlockedByWallOrShelter( scene, def, position, rotation, eye, body, out reason ) )
		{ Notify( player, reason != null && reason != "" ? reason : L( player, "Cannot build here" ), "\uf05e", 3f ); return; }

		var placed = DeployableObject.Spawn( Scene, def, position, rotation, player.SteamId );
		if ( placed == null ) { Puts( $"cupboard could not be put: {player.DisplayName} {position}" ); return; }
		var under = placed.Carrier();
		if ( _config.NeedsBuilding && under == null )
		{
			placed.Remove();
			Notify( player, L( player, "Put it in your base, on a foundation or a ceiling" ), "\uf05e", 4f );
			return;
		}
		if ( !TakeItem( player, ItemId, 1 ) ) { placed.Remove(); EndPlacing( player ); return; }
		placed.PlacedAt = Now();
		var old = RecordAt( position );
		if ( old != null ) _data.Cupboards.Remove( old );
		_data.Cupboards.Add( new ToolCupboardRecord { X = position.x, Y = position.y, Z = position.z, Owner = player.SteamId, OwnerName = player.DisplayName, Placed = Now() } );
		SaveData( _data );
		SaveWorldSoon();
		Refresh();
		EndPlacing( player );
		PlaySound( "plugin_hammer", position );
		Notify( player, new PluginNotice { Title = L( player, "Your base is protected" ), Text = L1( player, "Only you can build within {0} m. Press E on the cupboard to add players.", _config.RadiusMeters.ToString( "0" ) ),
			Icon = "shield", Color = Accent, Seconds = 8f } );
		Puts( $"{player.DisplayName} ({player.SteamId}) put a cupboard at {MapCell( position )}" );
	}

	long Now() => (DateTime.UtcNow.Ticks - 621355968000000000L) / 10000000L;

	// ------------------------------------------------------------------ menu and command

	public override void OnDeployableUse( RustPlayer player, GameObject deployable )
	{
		if ( !IsItem( deployable, ItemId ) ) return;
		Refresh();
		var c = LiveOf( deployable );
		if ( c == null ) return;
		_open[player.SteamId] = deployable;
		ShowMenu( player, Menu( player, c, false ) );
	}

	ToolCupboardLive LiveOf( GameObject go )
	{
		foreach ( var c in _live ) if ( c.Object == go ) return c;
		return null;
	}

	bool MayManage( RustPlayer p, ToolCupboardRecord r ) => r.Owner == p.SteamId || IsAdmin( p );

	PluginMenu Menu( RustPlayer p, ToolCupboardLive c, bool refresh )
	{
		var r = c.Record;
		var manage = MayManage( p, r );
		var mine = r.Owner == p.SteamId;
		var menu = new PluginMenu { Title = L( p, "Tool Cupboard" ), Icon = "shield", Color = Accent, KeepOpen = true, Refresh = refresh };
		menu.Text = L1( p, "Owner: <b>{0}</b>", OwnerName( p, r ) ) + "\n"
			+ (MayBuild( r, p.SteamId ) ? $"<color={Green}>{L( p, "You can build here." )}</color>" : $"<color={Red}>{L( p, "You cannot build here." )}</color>")
			+ " " + L1( p, "Protected: {0} m around it and the whole building it stands on.", _config.RadiusMeters.ToString( "0" ) );
		if ( !MayBuild( r, p.SteamId ) && !manage ) return menu;

		foreach ( var a in r.Allowed )
			menu.Buttons.Add( new PluginMenuButton { Group = L( p, "Can build here" ), Label = RichChat.Strip( a.Name ), Icon = "person", Note = manage ? L( p, "Remove" ) : "",
				Command = manage ? $"/tc remove {a.Steam}" : "", Color = Green } );
		if ( r.Allowed.Count == 0 ) menu.Buttons.Add( new PluginMenuButton { Group = L( p, "Can build here" ), Label = L( p, "Only the owner so far" ), Icon = "lock" } );
		if ( manage )
		{
			foreach ( var other in Players )
			{
				if ( other == null || MayBuild( r, other.SteamId ) ) continue;
				menu.Buttons.Add( new PluginMenuButton { Group = L( p, "Add a player" ), Label = RichChat.Strip( other.DisplayName ), Icon = "person_add", Command = $"/tc add {other.SteamId}" } );
			}
			menu.Input = L( p, "Name or SteamID" );
			menu.Buttons.Add( new PluginMenuButton { Group = L( p, "Add a player" ), Label = L( p, "Add the name typed below" ), Icon = "keyboard", Command = "/tc add {input}" } );
			if ( mine && TeamOf( p.SteamId ).Count > 1 )
				menu.Buttons.Add( new PluginMenuButton { Group = L( p, "Add a player" ), Label = L( p, "Add my whole team" ), Icon = "group_add", Command = "/tc team" } );
			if ( r.Allowed.Count > 0 )
				menu.Buttons.Add( new PluginMenuButton { Group = L( p, "Cupboard" ), Label = L( p, "Clear the list" ), Icon = "delete_sweep", Command = "/tc clear" } );
			menu.Buttons.Add( new PluginMenuButton { Group = L( p, "Cupboard" ), Label = L( p, "Pick up the cupboard" ), Icon = "move_down", Description = L( p, "The protection ends" ), Command = "/tc pickup" } );
		}
		else menu.Buttons.Add( new PluginMenuButton { Group = L( p, "Cupboard" ), Label = L( p, "Take me off the list" ), Icon = "logout", Command = $"/tc remove {p.SteamId}" } );
		return menu;
	}

	/// <summary>The cupboard a command is about: the one looked at, the one whose menu they opened, else the one of the area they stand in.</summary>
	ToolCupboardLive CupboardFor( RustPlayer p )
	{
		var aimed = Aimed( p, 5f );
		if ( aimed != null && IsItem( aimed, ItemId ) ) return LiveOf( aimed );
		GameObject opened = null;
		if ( _open.TryGetValue( p.SteamId, out opened ) && opened != null && opened.IsValid() && opened.WorldPosition.Distance( p.WorldPosition ) < 6f * Meter ) return LiveOf( opened );
		return AreaAt( p.WorldPosition );
	}

	void OnCommand( ChatCommand cmd )
	{
		var p = cmd.Player;
		var what = cmd.Args.Length > 0 ? cmd.Arg( 0 ) : "";
		if ( what == "give" || what == "admin" )
		{
			if ( !IsAdmin( p ) ) { Reply( p, L( p, "Admins only." ) ); return; }
			if ( what == "give" ) { Give( p, ItemId, 1 ); return; }
			var on = !_bypass.Contains( p.SteamId );
			if ( on ) _bypass.Add( p.SteamId ); else _bypass.Remove( p.SteamId );
			Reply( p, on ? L( p, "You build anywhere now, cupboards or not. /tc admin turns it off." ) : L( p, "Cupboards stop you like any player now." ) );
			return;
		}
		if ( p.IsDead ) { Reply( p, L( p, "Respawn first." ) ); return; }
		Refresh();
		var c = CupboardFor( p );
		if ( c == null )
		{
			var text = L( p, "No Tool Cupboard here. Craft one and put it in your base: only the players you add can build around it." );
			foreach ( var other in _live ) if ( other.Record.Owner == p.SteamId ) text += "\n" + L1( p, "Yours: {0}", MapCell( other.Object.WorldPosition ) );
			Reply( p, text );
			return;
		}
		var r = c.Record;
		if ( what == "" ) { _open[p.SteamId] = c.Object; ShowMenu( p, Menu( p, c, false ) ); return; }
		var words = new List<string>( cmd.Args );
		words.RemoveAt( 0 );
		var name = string.Join( " ", words ).Trim();
		if ( what == "list" )
		{
			if ( !MayBuild( r, p.SteamId ) && !IsAdmin( p ) ) { Reply( p, L( p, "Only its owner can do that." ) ); return; }
			var text = L1( p, "Owner: <b>{0}</b>", OwnerName( p, r ) );
			foreach ( var a in r.Allowed ) text += "\n" + RichChat.Strip( a.Name );
			Reply( p, text );
			return;
		}
		var target = what == "remove" ? Listed( r, name ) : null;
		var leaving = target != null && target.Steam == p.SteamId;
		if ( !MayManage( p, r ) && !leaving ) { Reply( p, L( p, "Only its owner can do that." ) ); return; }

		if ( what == "add" ) Add( p, r, name );
		else if ( what == "remove" )
		{
			if ( target == null ) Notify( p, L( p, "Nobody by that name on the list" ) );
			else
			{
				r.Allowed.Remove( target );
				_dirty = true;
				Notify( p, L1( p, "{0} can no longer build here", RichChat.Strip( target.Name ) ), "\uf235", 3f );
			}
		}
		else if ( what == "team" )
		{
			// the owner's own team, also when an admin has the menu open
			foreach ( var steam in TeamOf( r.Owner ) )
			{
				if ( MayBuild( r, steam ) ) continue;
				var mate = Online( steam );
				r.Allowed.Add( new ToolCupboardPlayer { Steam = steam, Name = mate != null ? mate.DisplayName : steam } );
			}
			_dirty = true;
		}
		else if ( what == "clear" ) { r.Allowed.Clear(); _dirty = true; }
		else if ( what == "pickup" ) { PickUp( p, c ); return; }
		else { Reply( p, "/tc add <name> | remove <name> | list | team | clear | pickup" ); return; }
		ShowMenu( p, Menu( p, c, true ) );
	}

	/// <summary>Someone of the list by SteamID or name; a part of the name will do when only one has it.</summary>
	ToolCupboardPlayer Listed( ToolCupboardRecord r, string name )
	{
		if ( name == "" ) return null;
		var part = name.ToLowerInvariant();
		ToolCupboardPlayer found = null;
		var several = false;
		foreach ( var a in r.Allowed )
		{
			if ( a.Steam == name || a.Name.ToLowerInvariant() == part ) return a;
			if ( !a.Name.ToLowerInvariant().Contains( part ) ) continue;
			if ( found != null ) several = true;
			found = a;
		}
		return several ? null : found;
	}

	bool IsSteamId( string text )
	{
		if ( text.Length != 17 || !text.StartsWith( "7656" ) ) return false;
		foreach ( var ch in text ) if ( ch < '0' || ch > '9' ) return false;
		return true;
	}

	void Add( RustPlayer p, ToolCupboardRecord r, string name )
	{
		if ( name == "" ) { Notify( p, L( p, "Write a name: /tc add <name>" ) ); return; }
		var other = FindPlayer( name );
		var steam = other != null ? other.SteamId : IsSteamId( name ) ? name : "";
		if ( steam == "" ) { Notify( p, L1( p, "No player called {0} online. Use their SteamID if they are away.", RichChat.Strip( name ) ) ); return; }
		var shown = other != null ? other.DisplayName : steam;
		if ( MayBuild( r, steam ) ) { Notify( p, L1( p, "{0} can already build here", RichChat.Strip( shown ) ) ); return; }
		r.Allowed.Add( new ToolCupboardPlayer { Steam = steam, Name = shown } );
		_dirty = true;
		Notify( p, L1( p, "{0} can build here now", RichChat.Strip( shown ) ), "\uf234", 3f );
		if ( other != null && other != p )
			Notify( other, new PluginNotice { Title = L( other, "You can build here now" ), Text = L2( other, "{0} added you to the Tool Cupboard at {1}", RichChat.Strip( p.DisplayName ), MapCell( new Vector3( r.X, r.Y, r.Z ) ) ),
				Icon = "shield", Color = Green, Seconds = 6f } );
	}

	void PickUp( RustPlayer p, ToolCupboardLive c )
	{
		if ( c.Object.WorldPosition.Distance( p.WorldPosition ) > 6f * Meter ) { Notify( p, L( p, "Too far" ) ); return; }
		if ( Give( p, ItemId, 1 ) > 0 ) { Notify( p, L( p, "Your inventory is full" ) ); return; }
		_data.Cupboards.Remove( c.Record );
		c.Placed.Remove();
		SaveData( _data );
		SaveWorldSoon();
		CloseMenu( p );
		_live.Remove( c );
		Notify( p, L( p, "Cupboard picked up: the base is no longer protected" ), "\uf132", 4f );
	}

	// ------------------------------------------------------------------ timers

	RustPlayer Online( string steam )
	{
		foreach ( var p in Players ) if ( p != null && p.SteamId == steam ) return p;
		return null;
	}

	/// <summary>A building piece or an object to place in hand (the cupboard's ghost too).</summary>
	bool AboutToBuild( RustPlayer p )
	{
		if ( _placing.Contains( p.SteamId ) ) return true;
		var slot = p.Inventory.ActiveBeltSlot;
		if ( slot < 0 ) return false;
		var stack = p.Inventory.Get( PlayerInventory.BeltStart + slot );
		if ( stack.IsEmpty || stack.Definition == null ) return false;
		var def = stack.Definition;
		return (def.Kind == ItemKind.Structure || def.Kind == ItemKind.Deployable) && def.DeployableType != DeployableType.Explosive;
	}

	void Tick()
	{
		var scanned = false;
		foreach ( var p in Players )
		{
			if ( p == null ) continue;
			var state = "";
			if ( !p.IsDead && Playing( p ) == "" && AboutToBuild( p ) )
			{
				if ( !scanned ) { Refresh(); scanned = true; }
				var area = AreaAt( p.WorldPosition );
				if ( area != null ) state = MayBuild( area.Record, p.SteamId ) || Bypass( p ) ? "allowed" : "blocked";
			}
			string was = "";
			if ( !_shown.TryGetValue( p.SteamId, out was ) ) was = "";
			if ( was == state ) continue;
			_shown[p.SteamId] = state;
			if ( state == "" ) RemoveStatus( p, "tc" );
			else SetStatus( p, "tc", state == "blocked" ? L( p, "BUILDING BLOCKED" ) : L( p, "YOU CAN BUILD" ), state == "blocked" ? Red : Green, state == "blocked" ? "block" : "shield" );
		}

		if ( RealTime.Now >= _nextTouch )
		{
			_nextTouch = RealTime.Now + 60f;
			if ( !scanned ) Refresh();
			foreach ( var c in _live ) if ( _config.NoDecay ) c.Placed.DecayTouch();
			DropLost();
		}
		if ( _dirty ) { _dirty = false; SaveData( _data ); }
	}

	/// <summary>Forgets the lists of cupboards gone for good (their floor fell). Not before the world is surely loaded.</summary>
	void DropLost()
	{
		if ( RealTime.Now - _loadedAt < 300f ) return;
		for ( var i = _data.Cupboards.Count - 1; i >= 0; i-- )
		{
			var there = false;
			foreach ( var c in _live ) if ( c.Record == _data.Cupboards[i] ) there = true;
			if ( there ) continue;
			_data.Cupboards.RemoveAt( i );
			_dirty = true;
		}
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
