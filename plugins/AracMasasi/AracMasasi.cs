// AracMasasi (Vehicle Workbench): players craft their own vehicles.
// - The Vehicle Workbench is crafted and put down: held in hand, the table's own ghost shows, a left click puts it (on any
//   ground: dirt, stone, wood). A placed table is the plugin's own object: it breaks (TableHealth), its owner takes it back
//   with "Pick up the table" in its menu. E opens "Build vehicle": Catamount (car) and Motorbike.
// - A vehicle picked shows its ghost: the player picks where it comes out (inside a garage, say) near the table. The
//   materials are taken, the vehicle comes out there when the time is up. Its builder gets a numbered Vehicle Key.
// - Vehicles come out locked. Who carries the key drives it and opens its trunk and tank; /carlock (or /kilit, Server plugin
//   key 4) locks / unlocks their vehicle nearby. Keys can be given away; the table makes copies.
// - Without the key, at a locked vehicle, a Handmade Lockpick starts picking the lock: a few seconds beside it, one lockpick
//   spent, and the lock opens or not (the vehicle is stolen). Failed: the lockpick breaks.
// Admin: /vehicle give (a table and 5 lockpicks), /vehicle list (saved vehicles). /arac works too.
// Install: plugins/AracMasasi.cs ("AracMasasi" in enabled.txt). Settings: plugins/config/AracMasasi.json.
// Table model: the "apache" Workshop addon (models/vworkbench). Icons: an https picture or an item's name.
// Texts: English or Turkish for each player (Dil plugin, /lang).
using RustLegacy;

public class AracTarifi
{
	/// <summary>The vehicle's name in the game (catalog): "Catamount", "Motorbike", or a vehicle of another plugin.</summary>
	public string Vehicle { get; set; } = "";
	public string Title { get; set; } = "";
	/// <summary>Icon in the menu (Material icon).</summary>
	public string Icon { get; set; } = "directions_car";
	public Dictionary<string, int> Cost { get; set; } = new Dictionary<string, int>();
	public float BuildSeconds { get; set; } = 30f;
	/// <summary>Ghost shown while picking its spot: a model path or an sbox.game package.</summary>
	public string Model { get; set; } = "";
}

public class AracMasasiConfig
{
	public Dictionary<string, int> TableCost { get; set; } = new Dictionary<string, int> { { "Wood", 200 }, { "Metal Fragments", 100 } };
	public float TableCraftSeconds { get; set; } = 30f;
	/// <summary>Crafting the table needs a Workbench nearby.</summary>
	public bool TableNeedsWorkbench { get; set; } = true;
	/// <summary>Model of the table (from the addon). Empty: the game's Workbench model.</summary>
	public string TableModel { get; set; } = "models/vworkbench/vehicle_workbench.vmdl";
	/// <summary>Inventory icon: an https picture (i.imgur.com, raw.githubusercontent.com...) or the name of an item of the game. A local file path does not work.</summary>
	public string TableIcon { get; set; } = "https://raw.githubusercontent.com/stinger8008/rustlegacy-icons/main/vworkbench/vehicle_workbench.png";
	public string KeyIcon { get; set; } = "https://raw.githubusercontent.com/stinger8008/rustlegacy-icons/main/vworkbench/vehicle_key.png";
	/// <summary>How far one can be from the table to use it (meters).</summary>
	public float ReachMeters { get; set; } = 4f;
	/// <summary>Placed with its own ghost while held (false: the game's Workbench ghost).</summary>
	public bool OwnTablePlacing { get; set; } = true;
	/// <summary>How far from the table the vehicle may come out (meters).</summary>
	public float SpawnMaxMeters { get; set; } = 20f;
	/// <summary>Tables one player may have (0: no limit).</summary>
	public int MaxTablesPerPlayer { get; set; } = 2;
	/// <summary>Health of the table: guns, tools and explosives break it (0: unbreakable). A wood wall has 1000.</summary>
	public float TableHealth { get; set; } = 1000f;
	public List<AracTarifi> Vehicles { get; set; } = new List<AracTarifi>
	{
		new AracTarifi { Vehicle = "Motorbike", Title = "Motorbike", Icon = "two_wheeler", BuildSeconds = 30f, Model = "rust.motorbikea",
			Cost = new Dictionary<string, int> { { "Metal Fragments", 300 }, { "Low Quality Metal", 5 }, { "Low Grade Fuel", 50 } } },
		new AracTarifi { Vehicle = "Catamount", Title = "Catamount", Icon = "directions_car", BuildSeconds = 60f, Model = "models/legacy/catamount/catamount_body.vmdl",
			Cost = new Dictionary<string, int> { { "Metal Fragments", 600 }, { "Low Quality Metal", 10 }, { "Low Grade Fuel", 100 } } },
	};
	/// <summary>Fuel in the tank of a new vehicle (-1: full).</summary>
	public int StartFuel { get; set; } = 10;
	/// <summary>Vehicles come out locked.</summary>
	public bool LockOnSpawn { get; set; } = true;
	public Dictionary<string, int> KeyCopyCost { get; set; } = new Dictionary<string, int> { { "Metal Fragments", 25 } };
	/// <summary>Used when the game has no recipe for the Handmade Lockpick.</summary>
	public Dictionary<string, int> LockpickCost { get; set; } = new Dictionary<string, int> { { "Metal Fragments", 20 }, { "Cloth", 5 } };
	public float LockpickCraftSeconds { get; set; } = 10f;
	/// <summary>Seconds to pick a lock, and the chance that it opens (0-1). Each try uses up one lockpick.</summary>
	public float PickSeconds { get; set; } = 8f;
	public float PickChance { get; set; } = 0.35f;
}

public class AracKaydi
{
	/// <summary>Id of the vehicle's GameObject; after a server restart it is found again by its position.</summary>
	public string Id { get; set; } = "";
	public string Vehicle { get; set; } = "";
	public int Code { get; set; }
	public bool Locked { get; set; } = true;
	public string Owner { get; set; } = "";
	public float X { get; set; }
	public float Y { get; set; }
	public float Z { get; set; }
}

/// <summary>A table on the island: the plugin's own prop (placed with its own ghost, anywhere a player stands).</summary>
public class AracMasaKaydi
{
	public float X { get; set; }
	public float Y { get; set; }
	public float Z { get; set; }
	public float Yaw { get; set; }
	public string Owner { get; set; } = "";
	public float Health { get; set; }
}

public class AracMasasiData
{
	public int NextCode { get; set; } = 0;
	public List<AracMasaKaydi> Tables { get; set; } = new List<AracMasaKaydi>();
	public List<AracKaydi> Vehicles { get; set; } = new List<AracKaydi>();
}

public class AracInsa
{
	public GameObject Table;
	public Vector3 At;
	public float Yaw;
	public string Steam = "";
	public int Index;
	public int Code;
	public float Ends;
}

/// <summary>What a player is placing with the plugin's ghost: the table, or the spot of a vehicle.</summary>
public class AracYerlestirme
{
	public bool Table;
	public GameObject From;
	public int Index;
}

public class AracKurcalama
{
	public string Steam = "";
	public AracKaydi Record;
	public float Ends;
}

public class AracMasasi : RustPlugin
{
	const float Meter = 39.37f;
	const string TableId = "vehicle_workbench";
	const string KeyId = "vehicle_key";
	const string Lockpick = "Handmade Lockpick";
	const string Accent = "#d08a2a";

	public override string Description => "Vehicle Workbench: craft a Catamount or a Motorbike, lock it with its key, steal one with a lockpick.";

	AracMasasiConfig _config;
	AracMasasiData _data;
	bool _dirty;
	float _loadedAt;
	readonly List<AracInsa> _builds = new List<AracInsa>();
	readonly List<AracKurcalama> _picks = new List<AracKurcalama>();
	/// <summary>SteamID -> the table whose menu they opened.</summary>
	readonly Dictionary<string, GameObject> _openTable = new Dictionary<string, GameObject>();
	readonly Dictionary<string, float> _lastRefused = new Dictionary<string, float>();
	readonly Dictionary<string, AracYerlestirme> _placing = new Dictionary<string, AracYerlestirme>();
	/// <summary>The tables' props, in the order of _data.Tables.</summary>
	readonly List<GameObject> _tables = new List<GameObject>();

	public override void OnLoaded()
	{
		_config = LoadConfig<AracMasasiConfig>();
		_data = LoadData<AracMasasiData>();
		_loadedAt = RealTime.Now;
		if ( _data.NextCode < 1000 ) _data.NextCode = Game.Random.Int( 1000, 8000 );

		var table = new PluginItem { Id = TableId, Base = "Workbench", Title = "Vehicle Workbench", UseLabel = "Build vehicle",
			Description = "A welded scrap bench. Put it down, E builds a vehicle: Motorbike, Catamount." };
		if ( _config.TableModel != "" ) table.Model = _config.TableModel;
		if ( IconOk( _config.TableIcon ) ) table.Icon = _config.TableIcon;
		DefineItem( table );
		var tableRecipe = new PluginRecipe { Result = TableId, Duration = _config.TableCraftSeconds, Workbench = _config.TableNeedsWorkbench, KnownByDefault = true };
		foreach ( var c in _config.TableCost ) tableRecipe.Ingredients[c.Key] = c.Value;
		DefineRecipe( tableRecipe );

		var key = new PluginItem { Id = KeyId, Base = "Paper", Title = "Vehicle Key",
			Description = "The key of one vehicle. Carry it to drive that vehicle; /carlock locks or unlocks it." };
		if ( IconOk( _config.KeyIcon ) ) key.Icon = _config.KeyIcon;
		key.Stats["MaxStack"] = 1f;
		DefineItem( key );

		if ( ItemDatabase.Find( Lockpick ) == null ) Puts( "No Handmade Lockpick in this version of the game: vehicles cannot be stolen" );
		else if ( RecipeOf( Lockpick ) == null && _config.LockpickCost.Count > 0 )
		{
			var pick = new PluginRecipe { Result = Lockpick, Duration = _config.LockpickCraftSeconds, KnownByDefault = true };
			foreach ( var c in _config.LockpickCost ) pick.Ingredients[c.Key] = c.Value;
			DefineRecipe( pick );
		}

		foreach ( var v in _config.Vehicles )
		{
			if ( v == null || v.Vehicle == "" ) continue;
			if ( v.Title == "" ) v.Title = v.Vehicle;
			if ( v.Model != "" && !v.Model.EndsWith( ".vmdl" ) ) UsePackage( v.Model );   // a cloud model: every machine fetches it
		}

		AddCommand( "vehicle", OnArac, "Vehicle Workbench: the menu of the table nearby", false, "[give | list]" );
		AddCommand( "arac", OnArac, "Vehicle Workbench: the menu of the table nearby", false, "[ver | liste]" );
		AddCommand( "carlock", OnKilit, "Lock / unlock your vehicle nearby (carry its key)" );
		AddCommand( "kilit", OnKilit, "Lock / unlock your vehicle nearby (carry its key)" );
		AddTile( new PluginTile { Label = "Vehicle Workbench", Command = "/arac ver", Icon = "directions_car", AdminOnly = true, Description = "A Vehicle Workbench and 5 lockpicks" } );
		foreach ( var p in Players ) OnPlayerConnected( p );
		foreach ( var t in _data.Tables ) _tables.Add( SpawnTable( t ) );
		Every( 1f, Tick );
		Every( 0.25f, CheckHands );
		Every( 30f, Track );
		Puts( $"{_data.Vehicles.Count} saved vehicles" );
	}

	public override void OnUnloaded()
	{
		Track();
		SaveData( _data );
		foreach ( var t in _tables ) if ( t != null && t.IsValid() ) RemoveProp( t );   // spawned again at the next load
		_tables.Clear();
	}


	public override void OnPlayerConnected( RustPlayer player ) => SetButton( player, "kilit", L( player, "Vehicle lock" ), "/kilit", 4 );

	// ------------------------------------------------------------------ helpers

	/// <summary>The game shows an https picture or an item's icon; a local path leaves the slot empty, so the base's icon stays.</summary>
	bool IconOk( string icon )
	{
		if ( string.IsNullOrEmpty( icon ) ) return false;
		if ( icon.StartsWith( "https://" ) || ItemDatabase.Find( icon ) != null ) return true;
		Puts( $"icon not usable ({icon}): an https picture or an item name" );
		return false;
	}

	string Steam( RustPlayer p ) => p.SteamId;

	RustPlayer Online( string steamId )
	{
		foreach ( var p in Players ) if ( p != null && p.SteamId == steamId ) return p;
		return null;
	}

	string CostText( Dictionary<string, int> cost, RustPlayer p )
	{
		var text = "";
		foreach ( var c in cost )
		{
			var have = p != null ? CountItem( p, c.Key ) : 0;
			var part = $"{c.Value:#,0} {c.Key}";
			if ( p != null && have < c.Value ) part = $"<color=#ff6a5a>{part}</color>";
			text += (text == "" ? "" : ", ") + part;
		}
		return text;
	}

	bool CanPay( RustPlayer p, Dictionary<string, int> cost )
	{
		foreach ( var c in cost ) if ( CountItem( p, c.Key ) < c.Value ) return false;
		return true;
	}

	void Pay( RustPlayer p, Dictionary<string, int> cost )
	{
		foreach ( var c in cost ) TakeItem( p, c.Key, c.Value );
	}

	bool NearTable( RustPlayer p, GameObject table ) =>
		table != null && table.IsValid() && p.WorldPosition.Distance( table.WorldPosition ) <= _config.ReachMeters * Meter;

	AracInsa BuildAt( GameObject table )
	{
		foreach ( var b in _builds ) if ( b.Table == table ) return b;
		return null;
	}

	/// <summary>The key with this number in a container (a player's inventory or a bag), -1 when none.</summary>
	int KeySlot( ItemContainer c, int code )
	{
		for ( var i = 0; i < c.SlotCount; i++ )
		{
			var s = c.Get( i );
			if ( !s.IsEmpty && IsItem( s, KeyId ) && s.Data == code ) return i;
		}
		return -1;
	}

	bool HasKey( RustPlayer p, int code ) => KeySlot( p.Inventory, code ) >= 0;

	/// <summary>The numbers of the keys a player carries.</summary>
	List<int> KeysOf( RustPlayer p )
	{
		var list = new List<int>();
		for ( var i = 0; i < p.Inventory.SlotCount; i++ )
		{
			var s = p.Inventory.Get( i );
			if ( !s.IsEmpty && IsItem( s, KeyId ) && s.Data > 0 && !list.Contains( s.Data ) ) list.Add( s.Data );
		}
		return list;
	}

	/// <summary>Writes the number on a blank key just given.</summary>
	bool Stamp( ItemContainer c, int code )
	{
		var i = KeySlot( c, 0 );
		if ( i < 0 ) return false;
		var s = c.Get( i );
		s.Data = code;
		c.SetSlot( i, s );
		return true;
	}

	void GiveKey( RustPlayer p, int code )
	{
		if ( Give( p, KeyId, 1 ) == 0 && Stamp( p.Inventory, code ) ) return;
		var bag = SpawnLootBag( p.WorldPosition + Vector3.Up * 20f, "Vehicle Key", "", 600f, 4 );
		if ( bag == null ) return;
		Give( bag, KeyId, 1 );
		Stamp( bag, code );
		Notify( p, L( p, "Your inventory is full: the key is in a bag at your feet" ), "\uf084", 4f );
	}

	Vehicle VehicleOf( AracKaydi r )
	{
		if ( r.Id == "" ) return null;
		foreach ( var v in Vehicles ) if ( v != null && v.IsValid() && v.GameObject.Id.ToString() == r.Id ) return v;
		return null;
	}

	AracKaydi RecordOf( Vehicle v )
	{
		if ( v == null ) return null;
		var id = v.GameObject.Id.ToString();
		foreach ( var r in _data.Vehicles ) if ( r.Id == id ) return r;
		// after a restart the ids may be new: the vehicle of the same kind that stands where it was saved
		foreach ( var r in _data.Vehicles )
		{
			if ( r.Vehicle != v.Name || VehicleOf( r ) != null ) continue;
			if ( v.WorldPosition.Distance( new Vector3( r.X, r.Y, r.Z ) ) > 3f * Meter ) continue;
			r.Id = id;
			_dirty = true;
			return r;
		}
		return null;
	}

	/// <summary>The vehicle a looted container belongs to (its trunk or its tank sits on a child), null for any other.</summary>
	Vehicle VehicleOfContainer( GameObject container )
	{
		var go = container;
		for ( var depth = 0; go != null && depth < 5; depth++ )
		{
			foreach ( var v in Vehicles ) if ( v != null && v.IsValid() && v.GameObject == go ) return v;
			go = go.Parent;
		}
		return null;
	}

	// ------------------------------------------------------------------ the table

	GameObject SpawnTable( AracMasaKaydi t )
	{
		var model = _config.TableModel != "" ? _config.TableModel : "models/legacy/workbench/workbench.vmdl";
		var prop = SpawnProp( model, new Vector3( t.X, t.Y, t.Z ), t.Yaw, true );
		if ( prop == null ) return null;
		SetPropUse( prop, "Build vehicle" );
		if ( _config.TableHealth > 0f ) SetPropHealth( prop, t.Health > 0f ? Math.Min( t.Health, _config.TableHealth ) : _config.TableHealth );
		return prop;
	}

	bool IsTable( GameObject go ) => go != null && (_tables.Contains( go ) || IsItem( go, TableId ));

	public override void OnPropUse( RustPlayer player, GameObject prop )
	{
		if ( _tables.Contains( prop ) ) OnDeployableUse( player, prop );
	}

	public override void OnDeployableUse( RustPlayer player, GameObject deployable )
	{
		if ( !IsTable( deployable ) ) return;
		if ( Playing( player ) != "" ) { Notify( player, L( player, "Not during a game" ) ); return; }
		_openTable[Steam( player )] = deployable;
		ShowMenu( player, Menu( player, deployable ) );
	}

	PluginMenu Menu( RustPlayer p, GameObject table )
	{
		var menu = new PluginMenu { Title = L( p, "Vehicle Workbench" ), Icon = "directions_car", Color = Accent, KeepOpen = true, Wide = true };
		var busy = BuildAt( table );
		if ( busy != null )
		{
			var left = (int)Math.Max( 0f, busy.Ends - RealTime.Now ) + 1;
			menu.Text = L2( p, "A <b>{0}</b> is being built at this table: {1} s left. It comes out where you picked.", _config.Vehicles[busy.Index].Title, left );
		}
		else menu.Text = L( p, "Pick a vehicle and where it comes out. The materials are taken at once, the vehicle comes out when the time is up. You get its key." );
		for ( var i = 0; i < _config.Vehicles.Count; i++ )
		{
			var v = _config.Vehicles[i];
			if ( v == null || v.Vehicle == "" ) continue;
			var afford = CanPay( p, v.Cost );
			menu.Buttons.Add( new PluginMenuButton
			{
				Group = L( p, "Vehicles" ), Label = v.Title, Icon = v.Icon, Description = CostText( v.Cost, p ),
				Note = $"{v.BuildSeconds:0} s", Disabled = busy != null || !afford, Command = $"/arac yap {i}",
				Tooltip = busy != null ? L( p, "The table is busy" ) : afford ? L( p, "Build" ) : L( p, "Missing materials" ),
			} );
		}
		foreach ( var code in KeysOf( p ) )
			menu.Buttons.Add( new PluginMenuButton
			{
				Group = L( p, "Spare key" ), Label = L1( p, "Copy of key #{0}", code ), Item = "Paper", Icon = "key", Description = CostText( _config.KeyCopyCost, p ),
				Disabled = !CanPay( p, _config.KeyCopyCost ), Command = $"/arac kopya {code}",
			} );
		var mine = _tables.IndexOf( table );
		if ( mine >= 0 && (_data.Tables[mine].Owner == Steam( p ) || IsAdmin( p )) )
			menu.Buttons.Add( new PluginMenuButton { Group = L( p, "Table" ), Label = L( p, "Pick up the table" ), Icon = "move_down", Description = L( p, "The table goes back to your inventory" ),
				Disabled = BuildAt( table ) != null, Command = "/arac topla" } );
		menu.Footer = L( p, "Only who carries the key drives a locked vehicle. /carlock (key 4) locks or unlocks yours. A Handmade Lockpick can pick a lock." );
		return menu;
	}

	GameObject TableOf( RustPlayer p )
	{
		GameObject t = null;
		if ( _openTable.TryGetValue( Steam( p ), out t ) && NearTable( p, t ) ) return t;
		// the nearest table within reach
		GameObject best = null;
		var bestD = _config.ReachMeters * Meter;
		foreach ( var placed in Aimed( p ) )
		{
			if ( !IsTable( placed ) ) continue;
			var d = p.WorldPosition.Distance( placed.WorldPosition );
			if ( d <= bestD ) { best = placed; bestD = d; }
		}
		return best;
	}

	/// <summary>What the player looks at, a few meters ahead (the table they may stand at).</summary>
	List<GameObject> Aimed( RustPlayer p )
	{
		var list = new List<GameObject>();
		var aim = Aim( p, _config.ReachMeters );
		var go = aim != null ? aim.Target : null;
		for ( var depth = 0; go != null && depth < 4; depth++ ) { list.Add( go ); go = go.Parent; }
		return list;
	}

	void OnArac( ChatCommand cmd )
	{
		var p = cmd.Player;
		var what = cmd.Args.Length > 0 ? cmd.Arg( 0 ) : "";
		if ( what == "give" ) what = "ver";
		else if ( what == "list" ) what = "liste";
		if ( what == "ver" )
		{
			if ( !IsAdmin( p ) ) { Reply( p, L( p, "Admins only." ) ); return; }
			Give( p, TableId, 1 );
			Give( p, Lockpick, 5 );
			Reply( p, L( p, "A Vehicle Workbench and 5 Handmade Lockpicks given." ) );
			return;
		}
		if ( what == "liste" )
		{
			if ( !IsAdmin( p ) ) { Reply( p, L( p, "Admins only." ) ); return; }
			var text = L1( p, "{0} saved vehicles:", _data.Vehicles.Count );
			foreach ( var r in _data.Vehicles )
				text += $"\n#{r.Code} {r.Vehicle} {(r.Locked ? L( p, "locked" ) : L( p, "unlocked" ))}, {MapCell( new Vector3( r.X, r.Y, r.Z ) )}{(VehicleOf( r ) == null ? " (" + L( p, "not found" ) + ")" : "")}";
			Reply( p, text );
			return;
		}
		if ( p.IsDead ) { Reply( p, L( p, "Respawn first." ) ); return; }
		if ( Playing( p ) != "" ) { Notify( p, L( p, "Not during a game" ) ); return; }
		var table = TableOf( p );
		if ( table == null ) { CloseMenu( p ); Reply( p, L( p, "Stand at a Vehicle Workbench and use it with E." ) ); return; }

		if ( what == "yap" )
		{
			int i = -1;
			if ( !int.TryParse( cmd.Arg( 1 ), out i ) || i < 0 || i >= _config.Vehicles.Count || _config.Vehicles[i] == null ) { ShowMenu( p, Menu( p, table ) ); return; }
			var v = _config.Vehicles[i];
			if ( BuildAt( table ) != null ) Notify( p, L( p, "The table is busy: let the last vehicle finish" ) );
			else if ( !CanPay( p, v.Cost ) ) Notify( p, L( p, "Missing materials" ) );
			else
			{
				CloseMenu( p );
				_placing[Steam( p )] = new AracYerlestirme { From = table, Index = i };
				StartPlacing( p, new PluginPlacing { Model = v.Model != "" ? v.Model : "models/legacy/catamount/catamount_body.vmdl", Label = L1( p, "{0}: where it comes out", v.Title ),
					Color = "#33ff33", Reach = Math.Max( 4f, _config.SpawnMaxMeters ), Upright = true } );
				Notify( p, new PluginNotice { Id = "arac_yer", Title = L1( p, "Where should the {0} come out?", v.Title ), Text = L1( p, "Put the ghost within {0} m of the table (inside a garage is fine). The wheel turns it.", _config.SpawnMaxMeters.ToString( "0" ) ),
					Icon = v.Icon, Color = Accent, Seconds = 8f } );
			}
			return;
		}
		else if ( what == "topla" )
		{
			var i = _tables.IndexOf( table );
			if ( i < 0 || (_data.Tables[i].Owner != Steam( p ) && !IsAdmin( p )) ) { Notify( p, L( p, "This table is not yours" ) ); }
			else if ( BuildAt( table ) != null ) Notify( p, L( p, "A vehicle is being built at the table" ) );
			else
			{
				RemoveProp( table );
				_tables.RemoveAt( i );
				_data.Tables.RemoveAt( i );
				_dirty = true;
				CloseMenu( p );
				if ( Give( p, TableId, 1 ) > 0 ) Notify( p, L( p, "Your inventory is full: the table could not be given" ) );
				return;
			}
		}
		else if ( what == "kopya" )
		{
			int code = 0;
			if ( int.TryParse( cmd.Arg( 1 ), out code ) && code > 0 && HasKey( p, code ) )
			{
				if ( !CanPay( p, _config.KeyCopyCost ) ) Notify( p, L( p, "Missing materials" ) );
				else
				{
					Pay( p, _config.KeyCopyCost );
					GiveKey( p, code );
					PlaySound( "plugin_hammer", table.WorldPosition );
					Notify( p, new PluginNotice { Style = "gain", Text = L1( p, "Copy of key #{0}", code ) } );
				}
			}
		}
		ShowMenu( p, Menu( p, table ) );
	}

	void Build( RustPlayer p, GameObject table, int index, Vector3 at, float yaw )
	{
		var v = _config.Vehicles[index];
		if ( BuildAt( table ) != null ) { Notify( p, L( p, "The table is busy: let the last vehicle finish" ) ); return; }
		if ( !CanPay( p, v.Cost ) ) { Notify( p, L( p, "Missing materials" ) ); return; }
		Pay( p, v.Cost );
		var b = new AracInsa { Table = table, At = at, Yaw = yaw, Steam = Steam( p ), Index = index,
			Code = _data.NextCode++, Ends = RealTime.Now + Math.Max( 1f, v.BuildSeconds ) };
		_dirty = true;
		_builds.Add( b );
		PlaySound( "plugin_hammer", table.WorldPosition );
		Notify( p, new PluginNotice { Id = "arac_insa", Title = L1( p, "Building the {0}", v.Title ), Text = L( p, "It comes out where you picked: {time}" ), Icon = v.Icon, Color = Accent,
			Seconds = Math.Max( 1f, v.BuildSeconds ), Progress = true } );
	}

	void Finish( AracInsa b )
	{
		var v = _config.Vehicles[b.Index];
		var p = Online( b.Steam );
		var at = b.At;
		var place = b.At;
		var car = SpawnVehicle( v.Vehicle, place + Vector3.Up * 20f, b.Yaw, _config.StartFuel );
		if ( car == null )
		{
			Puts( $"{v.Vehicle} could not come out: no such vehicle on this server?" );
			var bag = SpawnLootBag( at + Vector3.Up * 30f, "Vehicle materials", "", 900f, 12 );
			if ( bag != null ) foreach ( var c in v.Cost ) Give( bag, c.Key, c.Value );
			if ( p != null ) Notify( p, L1( p, "The {0} could not come out: the materials are in a bag by the table", v.Title ) );
			return;
		}
		var r = new AracKaydi { Id = car.GameObject.Id.ToString(), Vehicle = car.Name, Code = b.Code, Locked = _config.LockOnSpawn, Owner = b.Steam,
			X = car.WorldPosition.x, Y = car.WorldPosition.y, Z = car.WorldPosition.z };
		_data.Vehicles.Add( r );
		_dirty = true;
		PlaySound( "plugin_hammer", at );
		if ( p != null )
		{
			GiveKey( p, b.Code );
			Notify( p, new PluginNotice { Title = L1( p, "{0} ready", v.Title ), Text = r.Locked ? L1( p, "Where you picked. You have key #{0}, the vehicle is locked.", b.Code ) : L1( p, "Where you picked. You have key #{0}, the vehicle is unlocked.", b.Code ),
				Icon = v.Icon, Color = Accent, Seconds = 6f } );
		}
		else
		{
			// not here: the key waits in a bag beside the table
			var bag = SpawnLootBag( at + Vector3.Up * 30f, "Vehicle Key", "", 3600f, 4 );
			if ( bag != null ) { Give( bag, KeyId, 1 ); Stamp( bag, b.Code ); }
		}
	}

	// ------------------------------------------------------------------ placing (the plugin's own ghosts)

	/// <summary>The table in hand: the game would show the Workbench's ghost, so it stays put away and ours follows the view.</summary>
	public override bool? CanHoldItem( RustPlayer player, ItemDefinition item )
	{
		AracYerlestirme now = null;
		if ( !_config.OwnTablePlacing || item == null || !IsItem( item, TableId ) )
		{
			// another item taken in hand: the table's ghost goes away
			if ( item != null && _placing.TryGetValue( Steam( player ), out now ) && now.Table ) EndPlacing( player );
			return null;
		}
		if ( !_placing.TryGetValue( Steam( player ), out now ) || !now.Table )
		{
			_placing[Steam( player )] = new AracYerlestirme { Table = true };
			StartPlacing( player, new PluginPlacing { Model = _config.TableModel != "" ? _config.TableModel : "models/legacy/workbench/workbench.vmdl",
				Label = L( player, "Vehicle Workbench" ), Color = "#33ff33", Reach = 5f, Upright = true } );
		}
		return false;
	}

	public override void OnPlaced( RustPlayer player, Vector3 position, float yaw, float pitch, float roll )
	{
		AracYerlestirme s = null;
		if ( !_placing.TryGetValue( Steam( player ), out s ) ) return;
		if ( s.Table )
		{
			if ( CountItem( player, TableId ) <= 0 ) { EndPlacing( player ); return; }
			if ( position.Distance( player.WorldPosition ) > 6f * Meter ) { Notify( player, L( player, "Too far" ) ); return; }
			if ( CallPlugin( "ToolCupboard", "blocked", player.SteamId, ((int)position.x).ToString(), ((int)position.y).ToString() ) == "yes" ) return;   // a Tool Cupboard protects this base
			var count = 0;
			foreach ( var t in _data.Tables ) if ( t.Owner == Steam( player ) ) count++;
			if ( _config.MaxTablesPerPlayer > 0 && count >= _config.MaxTablesPerPlayer && !IsAdmin( player ) )
			{ Notify( player, L1( player, "You can put {0} Vehicle Workbenches at most", _config.MaxTablesPerPlayer ) ); return; }
			var rec = new AracMasaKaydi { X = position.x, Y = position.y, Z = position.z, Yaw = yaw, Owner = Steam( player ), Health = _config.TableHealth };
			var prop = SpawnTable( rec );
			if ( prop == null ) { Puts( $"table could not be put: {player.DisplayName} {position}" ); Notify( player, L( player, "The table could not be put down (see the console)" ) ); return; }
			TakeItem( player, TableId, 1 );
			_data.Tables.Add( rec );
			_tables.Add( prop );
			_dirty = true;
			PlaySound( "plugin_hammer", position );
			EndPlacing( player );
			return;
		}
		var table = s.From;
		if ( table == null || !table.IsValid() ) { EndPlacing( player ); Notify( player, L( player, "The table is gone" ) ); return; }
		if ( position.Distance( table.WorldPosition ) > _config.SpawnMaxMeters * Meter ) { Notify( player, L1( player, "It can be {0} m from the table at most", _config.SpawnMaxMeters.ToString( "0" ) ) ); return; }
		EndPlacing( player );
		Build( player, table, s.Index, position, yaw );
	}

	public override void OnPlacingKey( RustPlayer player, string key )
	{
		if ( !_placing.ContainsKey( Steam( player ) ) ) return;
		if ( key == "menu" || key == "remove" || key == "undo" ) { EndPlacing( player ); Notify( player, L( player, "Cancelled" ) ); }
	}

	void EndPlacing( RustPlayer p )
	{
		_placing.Remove( Steam( p ) );
		StopPlacing( p );
		CloseNotice( p, "arac_yer" );
	}

	public override void OnPlayerDisconnected( RustPlayer player ) => _placing.Remove( player.SteamId );

	// ------------------------------------------------------------------ locks

	public override bool? CanEnterVehicle( RustPlayer player, Vehicle vehicle )
	{
		var r = RecordOf( vehicle );
		if ( r == null || !r.Locked || HasKey( player, r.Code ) ) return null;
		Refuse( player, r );
		return false;
	}

	public override bool? CanLoot( RustPlayer player, GameObject container )
	{
		var v = VehicleOfContainer( container );
		if ( v == null ) return null;
		var r = RecordOf( v );
		if ( r == null || !r.Locked || HasKey( player, r.Code ) ) return null;
		Refuse( player, r );
		return false;
	}

	/// <summary>Locked: with a lockpick they start picking it, else they are told why.</summary>
	void Refuse( RustPlayer p, AracKaydi r )
	{
		foreach ( var k in _picks ) if ( k.Steam == Steam( p ) ) return;   // already at it
		float last = 0f;
		if ( _lastRefused.TryGetValue( Steam( p ), out last ) && RealTime.Now - last < 1.5f ) return;
		_lastRefused[Steam( p )] = RealTime.Now;
		if ( ItemDatabase.Find( Lockpick ) == null || CountItem( p, Lockpick ) <= 0 )
		{
			Notify( p, new PluginNotice { Title = L( p, "Vehicle locked" ), Text = L( p, "You need its key or a Handmade Lockpick" ), Icon = "lock", Color = "#ff6a5a", Seconds = 3f } );
			return;
		}
		_picks.Add( new AracKurcalama { Steam = Steam( p ), Record = r, Ends = RealTime.Now + Math.Max( 1f, _config.PickSeconds ) } );
		PlaySound( "plugin_click", p.WorldPosition, 8f );
		Notify( p, new PluginNotice { Id = "arac_kurcala", Title = L( p, "Picking the lock" ), Text = L( p, "Stay by the vehicle: {time}" ), Icon = "lock_open",
			Color = Accent, Seconds = Math.Max( 1f, _config.PickSeconds ), Progress = true } );
	}

	void PickDone( AracKurcalama k )
	{
		var p = Online( k.Steam );
		if ( p == null || p.IsDead ) return;
		var v = VehicleOf( k.Record );
		if ( v == null || !_data.Vehicles.Contains( k.Record ) ) return;
		if ( p.WorldPosition.Distance( v.WorldPosition ) > 5f * Meter ) { CloseNotice( p, "arac_kurcala" ); Notify( p, L( p, "You walked away: picking stopped" ) ); return; }
		if ( !k.Record.Locked ) return;
		if ( CountItem( p, Lockpick ) <= 0 ) { Notify( p, L( p, "No lockpick left" ) ); return; }
		TakeItem( p, Lockpick, 1 );
		if ( Game.Random.Float( 0f, 1f ) < Math.Clamp( _config.PickChance, 0f, 1f ) )
		{
			k.Record.Locked = false;
			_dirty = true;
			Notify( p, new PluginNotice { Title = L( p, "Lock picked" ), Text = L( p, "The vehicle is open. Get in and go!" ), Icon = "lock_open", Color = "#7ad04a", Seconds = 4f } );
			var owner = Online( k.Record.Owner );
			if ( owner != null && owner != p ) Notify( owner, new PluginNotice { Title = L( owner, "Your vehicle's lock was picked" ), Text = $"{k.Record.Vehicle} #{k.Record.Code}, {MapCell( v.WorldPosition )}", Icon = "warning", Color = "#ff6a5a", Seconds = 8f } );
		}
		else Notify( p, new PluginNotice { Title = L( p, "Lockpick broke" ), Text = L( p, "The lock held. Try again." ), Icon = "lock", Color = "#ff6a5a", Seconds = 3f } );
	}

	void OnKilit( ChatCommand cmd )
	{
		var p = cmd.Player;
		if ( p.IsDead ) return;
		// the vehicle they drive, else the nearest one they hold the key of
		AracKaydi best = null;
		Vehicle bestV = null;
		var bestD = 6f * Meter;
		var keys = KeysOf( p );
		foreach ( var r in _data.Vehicles )
		{
			if ( !keys.Contains( r.Code ) ) continue;
			var v = VehicleOf( r );
			if ( v == null ) continue;
			var d = p.DrivingVehicle == v ? 0f : p.WorldPosition.Distance( v.WorldPosition );
			if ( d <= bestD ) { best = r; bestV = v; bestD = d; }
		}
		if ( best == null ) { Notify( p, keys.Count == 0 ? L( p, "You carry no vehicle key" ) : L( p, "No vehicle of your keys nearby (6 m)" ) ); return; }
		best.Locked = !best.Locked;
		_dirty = true;
		PlaySound( "plugin_lock", bestV.WorldPosition, 10f );
		Notify( p, new PluginNotice { Title = best.Locked ? L( p, "Vehicle locked" ) : L( p, "Vehicle unlocked" ), Text = $"{best.Vehicle} #{best.Code}", Icon = best.Locked ? "lock" : "lock_open",
			Color = best.Locked ? Accent : "#7ad04a", Seconds = 2.5f } );
	}

	public override void OnVehicleDestroyed( Vehicle vehicle, RustLegacy.DamageInfo info )
	{
		var r = RecordOf( vehicle );
		if ( r == null ) return;
		_data.Vehicles.Remove( r );
		_dirty = true;
	}

	// ------------------------------------------------------------------ timers

	void Tick()
	{
		var now = RealTime.Now;
		for ( var i = _builds.Count - 1; i >= 0; i-- )
		{
			if ( _builds[i].Ends > now ) continue;
			var b = _builds[i];
			_builds.RemoveAt( i );
			Finish( b );
		}
		for ( var i = _picks.Count - 1; i >= 0; i-- )
		{
			var k = _picks[i];
			var p = Online( k.Steam );
			var v = VehicleOf( k.Record );
			// walked away or died: it stops at once
			if ( p == null || p.IsDead || v == null || p.WorldPosition.Distance( v.WorldPosition ) > 5f * Meter )
			{
				_picks.RemoveAt( i );
				if ( p != null ) { CloseNotice( p, "arac_kurcala" ); Notify( p, L( p, "Lock picking stopped" ) ); }
				continue;
			}
			if ( k.Ends > now ) continue;
			_picks.RemoveAt( i );
			PickDone( k );
		}
		if ( _dirty ) { _dirty = false; SaveData( _data ); }
	}

	/// <summary>The table's ghost lives while the table's slot is selected: another slot, or none, ends it.</summary>
	void CheckHands()
	{
		if ( _placing.Count == 0 ) return;
		List<string> gone = null;
		foreach ( var e in _placing )
		{
			if ( !e.Value.Table ) continue;
			var p = Online( e.Key );
			if ( p != null && !p.IsDead && TableInHand( p ) ) continue;
			if ( gone == null ) gone = new List<string>();
			gone.Add( e.Key );
		}
		if ( gone != null )
			foreach ( var id in gone )
			{
				var p = Online( id );
				if ( p != null ) EndPlacing( p ); else _placing.Remove( id );
			}
	}

	/// <summary>The table's ghost may stay: its slot is selected, or none is (refused in hand, the game may have put it away);
	/// another slot, an empty one included, or no table left ends it.</summary>
	bool TableInHand( RustPlayer p )
	{
		if ( CountItem( p, TableId ) <= 0 ) return false;
		var slot = p.Inventory.ActiveBeltSlot;
		if ( slot < 0 ) return true;
		var stack = p.Inventory.Get( PlayerInventory.BeltStart + slot );
		return !stack.IsEmpty && IsItem( stack, TableId );
	}

	/// <summary>Keeps each vehicle's last place (to find it again after a restart); drops the records of vehicles gone for good.</summary>
	void Track()
	{
		for ( var i = _tables.Count - 1; i >= 0; i-- )
		{
			var prop = _tables[i];
			if ( prop == null || !prop.IsValid() )
			{
				// broken down: gone for good
				_tables.RemoveAt( i );
				_data.Tables.RemoveAt( i );
				_dirty = true;
				continue;
			}
			if ( _config.TableHealth > 0f ) { var hp = PropHealth( prop ); if ( Math.Abs( hp - _data.Tables[i].Health ) > 1f ) { _data.Tables[i].Health = hp; _dirty = true; } }
		}
		var settled = RealTime.Now - _loadedAt > 300f;   // the world's vehicles are surely loaded by then
		for ( var i = _data.Vehicles.Count - 1; i >= 0; i-- )
		{
			var r = _data.Vehicles[i];
			var v = VehicleOf( r );
			if ( v == null )
			{
				// a restart gave it a new id: look for it where it was
				foreach ( var other in Vehicles ) if ( other != null && other.IsValid() && RecordOf( other ) == r ) { v = other; break; }
			}
			if ( v == null )
			{
				if ( settled ) { _data.Vehicles.RemoveAt( i ); _dirty = true; }
				continue;
			}
			var at = v.WorldPosition;
			if ( Math.Abs( at.x - r.X ) + Math.Abs( at.y - r.Y ) + Math.Abs( at.z - r.Z ) > 10f ) { r.X = at.x; r.Y = at.y; r.Z = at.z; _dirty = true; }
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

	string L3( RustPlayer p, string english, object a, object b, object c ) => L2( p, english, a, b ).Replace( "{2}", c != null ? c.ToString() : "" );
}
