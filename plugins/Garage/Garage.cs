// Garage: garage walls in wood, stone and metal, with an opening a car drives through (150 wide, 127 high), and a Garage Door
// that closes it. The walls are real building pieces (the wall's grid, decay, raid rules). The door is this plugin's own:
// hold the Garage Door, aim at a garage wall and click. E opens and closes it; E twice quickly opens its menu, like the game's doors: Open / Close Door,
// Lock / Unlock (unlocked: anyone opens it), Change Lock (a code: others who type it may open it too), Enter Code, Remove
// (the owner takes it back) and Admin Remove. It swings up under the lintel. Texts: English or Turkish (Dil plugin). Explosive Charges bring it down (1500 health: 3 charges),
// bullets and blows do not. Doors are saved, and go with their wall.
// Blueprints for the stone and metal walls and the door drop from crates, zombies and mutants. Admin: /garage gives one of each.
// Models: models/stone of the "apache" addon. Icons: the game takes only an https picture or a game item's icon, so a piece
// whose Icon is not https shows its base's icon, tinted. Settings: plugins/config/Garage.json.
// Install: copy this file into the server's data folder, plugins/Garage.cs.
// Script engine rules: test objects with != null, no static fields that change, callbacks with one parameter at most.
using RustLegacy;

public class GaragePieceConfig
{
	public string Id { get; set; } = "";
	public string Base { get; set; } = "";
	/// <summary>The game's blueprint item its blueprint copies; empty: no blueprint, everyone knows it.</summary>
	public string BaseBlueprint { get; set; } = "";
	public string Title { get; set; } = "";
	public string Description { get; set; } = "";
	public string Model { get; set; } = "";
	public string Icon { get; set; } = "";
	/// <summary>Health once placed; 0: the base's.</summary>
	public float Health { get; set; } = 0f;
	public Dictionary<string, int> Cost { get; set; } = new Dictionary<string, int>();
	public float CraftSeconds { get; set; } = 20f;
	public bool Workbench { get; set; } = true;
	public float BlueprintWeight { get; set; } = 1f;
}

public class GarageConfig
{
	public int Version { get; set; } = 0;
	public List<GaragePieceConfig> Pieces { get; set; } = new List<GaragePieceConfig>();
	/// <summary>The door: its health (3 charges of 600 = 1800 > 1500 > 1200 = 2), its models, how long it takes to swing.</summary>
	public float DoorHealth { get; set; } = 1500f;
	public string DoorModel { get; set; } = "models/stone/garage_door.vmdl";
	public string DoorGhostModel { get; set; } = "models/stone/garage_door_ghost.vmdl";
	/// <summary>The small model that follows the view while hanging a door (an arrow of the game): what counts is the
	/// door shown in the aimed garage wall.</summary>
	public string MarkerModel { get; set; } = "models/legacy/w_arrow/w_arrow.vmdl";
	public float DoorSeconds { get; set; } = 1.6f;
	/// <summary>Height of the door's hinge (the top of the opening) above the wall's foot.</summary>
	public float HingeHeight { get; set; } = 123f;
	/// <summary>Chance that a crate roll of this loot table also holds one garage blueprint.</summary>
	public Dictionary<string, float> CrateBlueprintChance { get; set; } = new Dictionary<string, float>
	{
		{ "weaponspawnlist", 0.06f }, { "junkspawnlist", 0.02f }, { "airdrop", 0.15f },
	};
	public float ZombieBlueprintChance { get; set; } = 0.02f;
	public float MutantBlueprintChance { get; set; } = 0.05f;
	public float BagSeconds { get; set; } = 300f;
}

public class GarageDoorData
{
	public float X { get; set; }
	public float Y { get; set; }
	public float Z { get; set; }
	/// <summary>Yaw of the wall it hangs in.</summary>
	public float Yaw { get; set; }
	public string Owner { get; set; } = "";
	public bool Open { get; set; }
	/// <summary>+90 or -90: the way it swung up the last time.</summary>
	public float Swing { get; set; } = 90f;
	public float Health { get; set; } = 1500f;
	/// <summary>Its name in the menu's commands.</summary>
	public string Id { get; set; } = "";
	/// <summary>Locked: only its owner, their team, admins and those who typed the code open it.</summary>
	public bool Locked { get; set; } = true;
	/// <summary>The code of its lock; "": none yet.</summary>
	public string Code { get; set; } = "";
	/// <summary>SteamIDs of those who typed the right code (cleared when the code changes).</summary>
	public List<string> Allowed { get; set; } = new List<string>();
}

public class GarageData
{
	public List<GarageDoorData> Doors { get; set; } = new List<GarageDoorData>();
}

public class Garage : RustPlugin
{
	const int DefaultsVersion = 2;
	const string DoorId = "garage_door";
	GarageConfig _config;
	GarageData _data;
	/// <summary>The door's prop for each saved door (same index as _data.Doors).</summary>
	readonly Dictionary<GarageDoorData, GameObject> _props = new Dictionary<GarageDoorData, GameObject>();
	/// <summary>SteamIDs of those hanging a door now.</summary>
	readonly HashSet<string> _placing = new HashSet<string>();
	/// <summary>The door each of them sees in the garage wall they look at (no collision).</summary>
	readonly Dictionary<string, GameObject> _previews = new Dictionary<string, GameObject>();
	/// <summary>The belt slot of the Garage Door each of them took: another slot taken ends the hanging.</summary>
	readonly Dictionary<string, int> _slots = new Dictionary<string, int>();
	/// <summary>The wall each preview stands in.</summary>
	readonly Dictionary<string, GameObject> _previewWalls = new Dictionary<string, GameObject>();
	/// <summary>SteamID -> time until which a wrong code keeps them out (5 s, as the game's doors).</summary>
	readonly Dictionary<string, float> _wrongUntil = new Dictionary<string, float>();

	List<GaragePieceConfig> Defaults()
	{
		return new List<GaragePieceConfig>
		{
			new GaragePieceConfig { Id = "wood_garage", Base = "Wood Wall", Title = "Wood Garage Wall", Description = "A wall with an opening a car drives through. Takes a Garage Door.",
				Model = "models/stone/wood_garage.vmdl", Icon = "ui/stone/wood_garage.png", Cost = new Dictionary<string, int> { { "Wood Planks", 5 } }, Workbench = false },
			new GaragePieceConfig { Id = "stone_garage", Base = "Metal Wall", BaseBlueprint = "Metal Wall BP", Title = "Stone Garage Wall", Description = "A stone wall with an opening a car drives through. Takes a Garage Door.",
				Model = "models/stone/stone_garage.vmdl", Icon = "ui/stone/stone_garage.png", Health = 1500f,
				Cost = new Dictionary<string, int> { { "Stones", 50 }, { "Wood Planks", 3 }, { "Metal Fragments", 10 } } },
			new GaragePieceConfig { Id = "metal_garage", Base = "Metal Wall", BaseBlueprint = "Metal Wall BP", Title = "Metal Garage Wall", Description = "A metal wall with an opening a car drives through. Takes a Garage Door.",
				Model = "models/stone/metal_garage.vmdl", Icon = "ui/stone/metal_garage.png", Cost = new Dictionary<string, int> { { "Low Quality Metal", 4 } } },
			new GaragePieceConfig { Id = DoorId, Base = "Metal Door", BaseBlueprint = "Metal Doorway BP", Title = "Garage Door", Description = "Hold it and click on a garage wall. E opens and closes it.",
				Icon = "ui/stone/garage_door.png", Cost = new Dictionary<string, int> { { "Metal Fragments", 250 }, { "Low Quality Metal", 1 } }, CraftSeconds = 40f, BlueprintWeight = 0.7f },
		};
	}

	public override void OnLoaded()
	{
		_config = LoadConfig<GarageConfig>();
		if ( _config.Version < DefaultsVersion || _config.Pieces.Count == 0 )
		{
			_config.Pieces = Defaults();
			_config.Version = DefaultsVersion;
			SaveConfig( _config );
		}
		_data = LoadData<GarageData>();
		foreach ( var piece in _config.Pieces )
		{
			if ( piece == null || piece.Id == "" ) continue;
			if ( ItemDatabase.Find( piece.Base ) == null ) { Puts( $"{piece.Id}: no item called {piece.Base} in this version of the game" ); continue; }
			var item = new PluginItem { Id = piece.Id, Base = piece.Base, Title = piece.Title, Description = piece.Description };
			if ( piece.Model != "" ) item.Model = piece.Model;
			item.Icon = WebIcon( piece ) != "" ? WebIcon( piece ) : piece.Base;
			if ( TintOf( piece ) != "" ) item.Tint = TintOf( piece );
			if ( piece.Health > 0f ) item.Stats["MaxHealth"] = piece.Health;
			DefineItem( item );
			if ( piece.Cost.Count == 0 ) continue;
			var learned = Learned( piece );
			var recipe = new PluginRecipe { Result = piece.Id, Duration = piece.CraftSeconds, Workbench = piece.Workbench, KnownByDefault = !learned };
			foreach ( var cost in piece.Cost ) recipe.Ingredients[cost.Key] = cost.Value;
			DefineRecipe( recipe );
			if ( learned )
				DefineItem( new PluginItem { Id = piece.Id + "_bp", Base = piece.BaseBlueprint, Title = piece.Title + " BP",
					Description = $"Study it to learn how to craft the {piece.Title}.", Icon = WebIcon( piece ) != "" ? WebIcon( piece ) : piece.Base, Tint = TintOf( piece ), Teaches = piece.Id } );
		}
		AddCommand( "garage", OnGarageCommand, "One of each garage wall and a Garage Door, or /garage bp", true, "[bp]" );
		AddCommand( "garagedoor", OnDoorCommand, "The menu of a garage door (E on it)", false, "open | lock | code | enter | remove | adminremove" );
		var named = false;
		foreach ( var d in _data.Doors ) if ( d.Id == "" ) { d.Id = NewId(); named = true; }
		if ( named ) SaveData( _data );
		// the buildings are back a moment after the plugins: then the doors, and a look every few seconds for walls that are gone
		After( 3f, () => SpawnAll() );
		Every( 5f, () => CheckWalls() );
		Every( 0.15f, () => UpdatePreviews() );
		Puts( $"{_data.Doors.Count} garage doors" );
	}

	public override void OnUnloaded()
	{
		foreach ( var prop in _props.Values ) if ( prop != null ) RemoveProp( prop );
		_props.Clear();
		foreach ( var prop in _previews.Values ) if ( prop != null ) RemoveProp( prop );
		_previews.Clear();
		SaveData( _data );
	}

	public override void OnWipe( bool full )
	{
		foreach ( var prop in _props.Values ) if ( prop != null ) RemoveProp( prop );
		_props.Clear();
		_data.Doors.Clear();
		SaveData( _data );
	}

	/// <summary>Where the icons are: the game shows only https pictures, so "ui/stone/x.png" is read as this + "stone/x.png".</summary>
	const string IconUrl = "https://raw.githubusercontent.com/stinger8008/rustlegacy-icons/main/";

	/// <summary>The piece's icon as the game can show it (an https picture), else "": the base's icon.</summary>
	string WebIcon( GaragePieceConfig piece )
	{
		if ( piece.Icon == null || piece.Icon == "" ) return "";
		if ( piece.Icon.StartsWith( "https://" ) ) return piece.Icon;
		if ( piece.Icon.StartsWith( "ui/" ) ) return IconUrl + piece.Icon.Substring( 3 );
		return "";
	}

	/// <summary>Tells the borrowed icons apart: stone colour for the stone wall, amber for the door.</summary>
	string TintOf( GaragePieceConfig piece ) => WebIcon( piece ) != "" ? "" : piece.Id == "stone_garage" ? "#cdb88c" : piece.Id == DoorId ? "#e0a040" : "";

	bool Learned( GaragePieceConfig piece )
	{
		return piece.Cost.Count > 0 && piece.BaseBlueprint != "" && ItemDatabase.Find( piece.BaseBlueprint ) != null;
	}

	// ---------- the door: where it hangs, how it looks open or shut ----------

	Vector3 WallPos( GarageDoorData d ) => new Vector3( d.X, d.Y, d.Z );

	Vector3 Hinge( GarageDoorData d ) => WallPos( d ) + Vector3.Up * _config.HingeHeight;

	/// <summary>The door's model: its width along its own Y, so it turns a quarter from the wall's yaw.</summary>
	float DoorYaw( GarageDoorData d ) => d.Yaw + 90f;

	void Spawn( GarageDoorData d )
	{
		var prop = SpawnProp( _config.DoorModel, Hinge( d ), DoorYaw( d ), true, d.Open ? d.Swing : 0f, 0f );
		if ( prop == null ) return;
		SetPropHealth( prop, d.Health );
		SetPropUse( prop, "Garage Door" );
		_props[d] = prop;
	}

	void SpawnAll()
	{
		foreach ( var d in _data.Doors ) if ( !_props.ContainsKey( d ) ) Spawn( d );
	}

	GarageDoorData DoorOf( GameObject prop )
	{
		foreach ( var pair in _props ) if ( pair.Value == prop ) return pair.Key;
		return null;
	}

	void Remove( GarageDoorData d )
	{
		if ( _props.ContainsKey( d ) )
		{
			if ( _props[d] != null ) RemoveProp( _props[d] );
			_props.Remove( d );
		}
		_data.Doors.Remove( d );
		SaveData( _data );
	}

	// ---------- the garage walls in the world ----------

	bool IsGarageWall( GameObject go )
	{
		return go != null && (IsItem( go, "wood_garage" ) || IsItem( go, "stone_garage" ) || IsItem( go, "metal_garage" ));
	}

	/// <summary>The nearest garage wall within <paramref name="reach"/> units of a spot; null: none.</summary>
	GameObject WallNear( Vector3 at, float reach )
	{
		GameObject best = null;
		var bestDistance = reach;
		foreach ( var piece in Scene.GetAllComponents<StructurePiece>() )
		{
			if ( piece == null ) continue;
			var go = piece.GameObject;
			if ( !IsGarageWall( go ) ) continue;
			var distance = go.WorldPosition.Distance( at );
			if ( distance < bestDistance ) { best = go; bestDistance = distance; }
		}
		return best;
	}

	void CheckWalls()
	{
		var gone = new List<GarageDoorData>();
		foreach ( var d in _data.Doors ) if ( WallNear( WallPos( d ), 40f ) == null ) gone.Add( d );
		foreach ( var d in gone ) Remove( d );
	}

	// ---------- hanging a door ----------

	/// <summary>Taking the Garage Door in hand: it is put away (hanging needs empty hands, or the game would try to hang it
	/// as a metal door at the same click). Then the door shows in the garage wall looked at, like a door in a doorway,
	/// and a click hangs it there. Another item: no more.</summary>
	public override bool? CanHoldItem( RustPlayer player, ItemDefinition item )
	{
		if ( item == null ) return null;
		if ( IsItem( item, DoorId ) )
		{
			if ( !_placing.Contains( player.SteamId ) )
			{
				_placing.Add( player.SteamId );
				_slots[player.SteamId] = player.Inventory != null ? player.Inventory.ActiveBeltSlot : -1;
				Puts( $"{player.DisplayName} takes a Garage Door (slot {_slots[player.SteamId]}): hanging starts" );
				StartPlacing( player, new PluginPlacing { Model = _config.MarkerModel, Label = L( player, "Garage Door: look at a garage wall and click" ), Reach = 6f, Color = "#9fd0ff" } );
				Notify( player, L( player, "The door leaves your hand: look at a garage wall, it shows there, and click. Another slot: stop." ), "\uf1b9", 5f );
			}
			return false;
		}
		if ( _placing.Contains( player.SteamId ) ) StopHanging( player );
		return null;
	}

	void StopHanging( RustPlayer player )
	{
		_placing.Remove( player.SteamId );
		_slots.Remove( player.SteamId );
		StopPlacing( player );
		HidePreview( player.SteamId );
	}

	void HidePreview( string id )
	{
		if ( _previews.ContainsKey( id ) && _previews[id] != null ) RemoveProp( _previews[id] );
		_previews.Remove( id );
		_previewWalls.Remove( id );
	}

	/// <summary>The garage wall a player looks at, within reach, that has no door yet; null: none.</summary>
	GameObject AimedWall( RustPlayer player )
	{
		var aim = Aim( player, 6f );
		if ( aim == null ) return null;
		GameObject wall = null;
		if ( aim.Target != null && IsGarageWall( aim.Target ) ) wall = aim.Target;
		else if ( aim.Target != null && aim.Target.Root != null && IsGarageWall( aim.Target.Root ) ) wall = aim.Target.Root;
		else wall = WallNear( aim.Point, 180f );   // the wall's own spot is the middle of its foot
		if ( wall == null ) return null;
		foreach ( var other in _data.Doors ) if ( WallPos( other ).Distance( wall.WorldPosition ) < 20f ) return null;
		return wall;
	}

	void UpdatePreviews()
	{
		var gone = new List<string>();
		var dropped = new List<RustPlayer>();
		foreach ( var id in _placing )
		{
			var player = FindPlayer( id );
			if ( player == null || player.IsDead ) { gone.Add( id ); continue; }
			// the door is put away on purpose (hanging needs empty hands), so its slot stays chosen with nothing in hand:
			// stop when another belt slot is chosen, or when no Garage Door is left
			var slot = player.Inventory != null ? player.Inventory.ActiveBeltSlot : -1;
			var from = _slots.ContainsKey( id ) ? _slots[id] : -1;
			if ( (slot >= 0 && from >= 0 && slot != from) || CountItem( player, DoorId ) < 1 ) { dropped.Add( player ); continue; }
			if ( from < 0 && slot >= 0 ) _slots[id] = slot;
			var wall = AimedWall( player );
			if ( wall == null ) { HidePreview( id ); continue; }
			if ( _previewWalls.ContainsKey( id ) && _previewWalls[id] == wall && _previews[id] != null ) continue;
			HidePreview( id );
			var preview = SpawnProp( _config.DoorGhostModel, wall.WorldPosition, wall.WorldRotation.Yaw(), false, 0f, 0f );
			if ( preview == null ) continue;
			_previews[id] = preview;
			_previewWalls[id] = wall;
		}
		foreach ( var id in gone ) { _placing.Remove( id ); _slots.Remove( id ); HidePreview( id ); }
		foreach ( var player in dropped ) { Puts( $"{player.DisplayName} put the Garage Door away: hanging stops" ); StopHanging( player ); }
	}

	/// <summary>Right click, X or Q while hanging: give up.</summary>
	public override void OnPlacingKey( RustPlayer player, string key )
	{
		if ( !_placing.Contains( player.SteamId ) ) return;
		if ( key == "menu" || key == "remove" || key == "undo" ) StopHanging( player );
	}

	/// <summary>The game would hang the Garage Door's base (a metal door) in a doorway: not this one.</summary>
	public override bool? CanBuild( RustPlayer player, ItemDefinition item, Vector3 position )
	{
		if ( item != null && IsItem( item, DoorId ) ) return false;
		return null;
	}

	public override void OnPlaced( RustPlayer player, Vector3 position, float yaw, float pitch, float roll )
	{
		if ( !_placing.Contains( player.SteamId ) ) return;
		if ( CountItem( player, DoorId ) < 1 ) { StopHanging( player ); return; }
		var wall = AimedWall( player );
		var aim = Aim( player, 6f );
		Puts( $"{player.DisplayName} clicks to hang a door: aim {(aim == null ? "nothing" : aim.Kind)}, garage wall {(wall != null ? "found" : "none")}" );
		if ( wall == null ) { Notify( player, L( player, "Look at a garage wall without a door (wood, stone or metal)" ), "\uf1b9", 3f ); return; }
		if ( CallPlugin( "ToolCupboard", "blocked", player.SteamId, ((int)wall.WorldPosition.x).ToString(), ((int)wall.WorldPosition.y).ToString() ) == "yes" ) return;   // a Tool Cupboard protects this base
		if ( !TakeItem( player, DoorId, 1 ) ) return;
		var at = wall.WorldPosition;
		var d = new GarageDoorData { X = at.x, Y = at.y, Z = at.z, Yaw = wall.WorldRotation.Yaw(), Owner = player.SteamId, Health = _config.DoorHealth, Id = NewId() };
		_data.Doors.Add( d );
		SaveData( _data );
		Spawn( d );
		StopHanging( player );
		Notify( player, L( player, "Garage Door hung: E opens it, E twice opens its menu" ), "\uf1b9", 4f );
		Puts( $"{player.DisplayName} hung a Garage Door" );
	}

	// ---------- using it: E opens its menu, like the game's doors ----------

	string NewId()
	{
		var most = 0;
		foreach ( var d in _data.Doors )
		{
			int n;
			if ( int.TryParse( d.Id, out n ) && n > most ) most = n;
		}
		return (most + 1).ToString();
	}

	GarageDoorData DoorById( string id )
	{
		foreach ( var d in _data.Doors ) if ( d.Id == id ) return d;
		return null;
	}

	bool IsTeam( RustPlayer player, GarageDoorData d )
	{
		if ( player.SteamId == d.Owner ) return true;
		var team = TeamOf( d.Owner );
		if ( team != null ) foreach ( var id in team ) if ( id == player.SteamId ) return true;
		return false;
	}

	/// <summary>Owner, team, admins and those who typed the code: the door's own people.</summary>
	bool Authorized( RustPlayer player, GarageDoorData d ) => IsTeam( player, d ) || IsAdmin( player ) || d.Allowed.Contains( player.SteamId );

	bool MayOpen( RustPlayer player, GarageDoorData d ) => !d.Locked || Authorized( player, d );

	/// <summary>The game tells a plugin's prop only that E was pressed, not that it is held: so one E opens or closes the door,
	/// two E in quick succession (DoubleSeconds) open its menu. Who may not open it gets the menu at once (Enter Code).</summary>
	const float DoubleSeconds = 0.35f;
	readonly Dictionary<string, float> _pressAt = new Dictionary<string, float>();
	readonly Dictionary<string, GarageDoorData> _pressDoor = new Dictionary<string, GarageDoorData>();

	public override void OnPropUse( RustPlayer player, GameObject prop )
	{
		var d = DoorOf( prop );
		if ( d == null ) return;
		var id = player.SteamId;
		if ( !MayOpen( player, d ) ) { ShowDoorMenu( player, d ); return; }
		if ( _pressAt.ContainsKey( id ) && _pressDoor.ContainsKey( id ) && _pressDoor[id] == d && RealTime.Now - _pressAt[id] < DoubleSeconds )
		{
			_pressAt.Remove( id );
			_pressDoor.Remove( id );
			ShowDoorMenu( player, d );
			return;
		}
		var at = RealTime.Now;
		_pressAt[id] = at;
		_pressDoor[id] = d;
		After( DoubleSeconds, () => SinglePress( id, at ) );
	}

	/// <summary>No second E came: open or close it.</summary>
	void SinglePress( string id, float at )
	{
		if ( !_pressAt.ContainsKey( id ) || _pressAt[id] != at ) return;
		var d = _pressDoor.ContainsKey( id ) ? _pressDoor[id] : null;
		_pressAt.Remove( id );
		_pressDoor.Remove( id );
		var player = FindPlayer( id );
		if ( d == null || player == null || player.IsDead || !_data.Doors.Contains( d ) || !MayOpen( player, d ) ) return;
		Toggle( player, d );
	}

	void ShowDoorMenu( RustPlayer p, GarageDoorData d )
	{
		var mine = IsTeam( p, d );
		var state = d.Locked ? L( p, "Locked" ) : L( p, "Unlocked" );
		if ( d.Code != "" && (mine || IsAdmin( p )) ) state += " · " + L( p, "Code lock" );
		var menu = new PluginMenu { Title = L( p, "Garage Door" ), Icon = "garage", Color = "#9fd0ff", Text = state };
		if ( MayOpen( p, d ) )
			menu.Buttons.Add( new PluginMenuButton { Label = d.Open ? L( p, "Close Door" ) : L( p, "Open Door" ), Icon = "door_front", Command = $"/garagedoor open {d.Id}" } );
		else if ( d.Code != "" )
			menu.Buttons.Add( new PluginMenuButton { Label = L( p, "Enter Code" ), Icon = "dialpad", Command = $"/garagedoor entermenu {d.Id}" } );
		if ( Authorized( p, d ) )
			menu.Buttons.Add( new PluginMenuButton { Label = d.Locked ? L( p, "Unlock" ) : L( p, "Lock" ), Icon = d.Locked ? "lock_open" : "lock", Command = $"/garagedoor lock {d.Id}" } );
		if ( mine )
		{
			menu.Buttons.Add( new PluginMenuButton { Label = L( p, "Change Lock" ), Icon = "vpn_key", Command = $"/garagedoor codemenu {d.Id}" } );
			menu.Buttons.Add( new PluginMenuButton { Label = L( p, "Remove" ), Icon = "delete", Command = $"/garagedoor remove {d.Id}", Description = L( p, "The Garage Door goes back to your inventory" ) } );
		}
		if ( IsAdmin( p ) )
			menu.Buttons.Add( new PluginMenuButton { Label = L( p, "Admin Remove" ), Icon = "shield", Color = "#ff7a1a", Command = $"/garagedoor adminremove {d.Id}" } );
		if ( menu.Buttons.Count == 0 ) { Notify( p, L( p, "Locked" ), "\uf023", 2f ); return; }
		ShowMenu( p, menu );
	}

	void ShowCodeMenu( RustPlayer p, GarageDoorData d, bool change )
	{
		var menu = new PluginMenu { Title = change ? L( p, "Change Lock" ) : L( p, "Enter Code" ), Icon = change ? "vpn_key" : "dialpad", Color = "#9fd0ff",
			Text = change ? L( p, "A new code of 4 digits. Who types it may open the door; those who knew the old one no longer can." ) : L( p, "The door's code, 4 digits." ) };
		var field = new PluginMenuField { Id = "code", Label = L( p, "Code" ), Placeholder = "0000" };
		if ( !change ) field.Type = "secret";
		menu.Fields.Add( field );
		menu.Buttons.Add( new PluginMenuButton { Label = L( p, "OK" ), Icon = "check", Command = change ? $"/garagedoor code {d.Id} {{code}}" : $"/garagedoor enter {d.Id} {{code}}" } );
		ShowMenu( p, menu );
	}

	void Toggle( RustPlayer player, GarageDoorData d )
	{
		if ( !_props.ContainsKey( d ) || _props[d] == null ) return;
		var prop = _props[d];
		if ( !d.Open )
		{
			// it swings up away from whoever opens it
			var forward = Rotation.FromYaw( DoorYaw( d ) ).Forward;
			d.Swing = (player.WorldPosition - Hinge( d )).Dot( forward ) > 0f ? 90f : -90f;
		}
		d.Open = !d.Open;
		MoveProp( prop, Hinge( d ), DoorYaw( d ), _config.DoorSeconds, 0f, d.Open ? d.Swing : 0f, 0f );
		SaveData( _data );
	}

	static bool IsCode( string code )
	{
		if ( code == null || code.Length != 4 ) return false;
		foreach ( var c in code ) if ( c < '0' || c > '9' ) return false;
		return true;
	}

	void OnDoorCommand( ChatCommand cmd )
	{
		var p = cmd.Player;
		var what = cmd.Arg( 0 );
		var d = DoorById( cmd.Arg( 1 ) );
		if ( d == null || p.IsDead ) return;
		if ( p.WorldPosition.Distance( Hinge( d ) ) > 6f * 39.37f ) { Notify( p, L( p, "Too far from the door" ), "\uf1b9", 2f ); return; }
		var mine = IsTeam( p, d );
		if ( what == "open" )
		{
			if ( !MayOpen( p, d ) ) { Notify( p, L( p, "Locked" ), "\uf023", 2f ); return; }
			Toggle( p, d );
		}
		else if ( what == "lock" )
		{
			if ( !Authorized( p, d ) ) return;
			d.Locked = !d.Locked;
			SaveData( _data );
			Notify( p, d.Locked ? L( p, "Door is now locked" ) : L( p, "Door is now unlocked" ), d.Locked ? "\uf023" : "\uf09c", 2f );
		}
		else if ( what == "codemenu" ) { if ( mine ) ShowCodeMenu( p, d, true ); }
		else if ( what == "entermenu" ) { if ( d.Code != "" ) ShowCodeMenu( p, d, false ); }
		else if ( what == "code" )
		{
			if ( !mine ) return;
			if ( !IsCode( cmd.Arg( 2 ) ) ) { Notify( p, L( p, "The code is 4 digits" ), "\uf084", 3f ); return; }
			d.Code = cmd.Arg( 2 );
			d.Allowed.Clear();
			d.Locked = true;
			SaveData( _data );
			Notify( p, L1( p, "New code: {0}. The door is locked.", d.Code ), "\uf084", 4f );
		}
		else if ( what == "enter" )
		{
			if ( d.Code == "" || mine ) return;
			if ( _wrongUntil.ContainsKey( p.SteamId ) && _wrongUntil[p.SteamId] > RealTime.Now ) { Notify( p, L( p, "Wait a few seconds before another try" ), "\uf023", 2f ); return; }
			if ( cmd.Arg( 2 ) != d.Code )
			{
				_wrongUntil[p.SteamId] = RealTime.Now + 5f;
				Notify( p, L( p, "Wrong code" ), "\uf023", 2f );
				return;
			}
			if ( !d.Allowed.Contains( p.SteamId ) ) d.Allowed.Add( p.SteamId );
			SaveData( _data );
			Notify( p, L( p, "Code accepted: you may open this door" ), "\uf09c", 3f );
		}
		else if ( what == "remove" || what == "adminremove" )
		{
			var admin = what == "adminremove";
			if ( admin ? !IsAdmin( p ) : !mine ) return;
			if ( !admin && Give( p, DoorId, 1 ) > 0 ) Notify( p, L( p, "Your inventory is full" ), "\uf071", 3f );
			Remove( d );
			Notify( p, L( p, "Garage Door removed" ), "\uf1f8", 2f );
			Puts( $"{p.DisplayName} ({p.SteamId}) removed a Garage Door{(admin ? " (admin)" : "")}" );
		}
	}

	public override void OnPropDamaged( GameObject prop, RustPlayer attacker, RustLegacy.DamageInfo info )
	{
		var d = DoorOf( prop );
		if ( d == null ) return;
		if ( info.Type != DamageType.Explosion )
		{
			SetPropHealth( prop, d.Health );   // only charges and grenades hurt it
			return;
		}
		d.Health = PropHealth( prop );
		if ( d.Health <= 0f )
		{
			_props.Remove( d );   // the game takes the prop away itself
			_data.Doors.Remove( d );
		}
		SaveData( _data );
	}

	// ---------- blueprints in loot ----------

	string PickBlueprint()
	{
		var total = 0f;
		foreach ( var piece in _config.Pieces ) if ( piece != null && Learned( piece ) ) total += Math.Max( 0f, piece.BlueprintWeight );
		if ( total <= 0f ) return "";
		var roll = Game.Random.Float( 0f, total );
		foreach ( var piece in _config.Pieces )
		{
			if ( piece == null || !Learned( piece ) ) continue;
			roll -= Math.Max( 0f, piece.BlueprintWeight );
			if ( roll <= 0f ) return piece.Id + "_bp";
		}
		return "";
	}

	public override void OnLootSpawned( string table, Vector3 position, List<LootDrop> drops )
	{
		if ( !_config.CrateBlueprintChance.ContainsKey( table ) || Game.Random.Float( 0f, 1f ) >= _config.CrateBlueprintChance[table] ) return;
		var bp = PickBlueprint();
		if ( bp != "" ) drops.Add( new LootDrop { Item = bp, Amount = 1 } );
	}

	public override void OnAnimalKilled( string kind, string species, Vector3 position, RustPlayer killer, RustLegacy.DamageInfo info )
	{
		if ( killer == null ) return;
		var chance = kind == "zombie" ? _config.ZombieBlueprintChance : kind == "mutant" ? _config.MutantBlueprintChance : 0f;
		if ( chance <= 0f || Game.Random.Float( 0f, 1f ) >= chance ) return;
		var bp = PickBlueprint();
		if ( bp == "" ) return;
		var bag = SpawnLootBag( position + Vector3.Up * 10f, "Blueprint", "", Math.Max( 30f, _config.BagSeconds ), 1 );
		if ( bag != null ) Give( bag, bp, 1 );
	}

	void OnGarageCommand( ChatCommand cmd )
	{
		var p = cmd.Player;
		if ( p.IsDead ) { Reply( p, L( p, "Respawn first." ) ); return; }
		var bps = cmd.Args.Length > 0 && cmd.Arg( 0 ) == "bp";
		foreach ( var piece in _config.Pieces )
		{
			if ( piece == null || piece.Id == "" ) continue;
			if ( !bps ) Give( p, piece.Id, 1 );
			else if ( Learned( piece ) ) Give( p, piece.Id + "_bp", 1 );
		}
		Reply( p, bps ? L( p, "Garage blueprints: one of each." ) : L( p, "Garage walls and a Garage Door: one of each." ) );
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
