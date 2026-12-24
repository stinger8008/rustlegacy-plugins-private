// Dekor (Decor): rugs, a chair and trinkets that change nothing in the fight and make a home. Found in loot, never crafted.
// - Held in hand, the thing's own ghost shows; the wheel turns it, a left click puts it down: on the floor, and the small things
//   (gas mask, skull with a helmet) also on top of a box or any other object of one's own.
// - Light on purpose: one material per thing, 1024 colour and 512 normal textures, 1600 to 4200 triangles and fewer from afar, no
//   light, no script on the players' PCs. Everything but the rugs is a placed object of the game itself (a Small Stash without
//   its storage): the world save keeps it, it falls with the floor that carries it, tools and explosives break it.
// - Rugs are props one walks and builds through (a placed object would refuse boxes and furnaces on it). plugins/data/Dekor.json
//   keeps them; a rug goes away when its floor is destroyed.
// - The Barrel Chair: E sits down, E stands up. The game only knows how to sit in a vehicle, so while someone sits (never before)
//   an unseen one that cannot move stands in the chair; it is gone when they get up.
// - Pick up, its owner only: hold E. A rug: E. The chair: crouch and E.
// Commands: /decor takes the thing one looks at. Admins: /decor give (one of each), /decor list. /dekor ver | liste work too.
// Install: plugins/Dekor.cs ("Dekor" in enabled.txt) and models/dekor of the apache addon. Until the server has the models,
// nothing drops. Settings: plugins/config/Dekor.json. Texts: English or Turkish for each player (Dil plugin, /lang).
// Script engine rules: test objects with != null, no static fields that change, callbacks with one parameter at most.
using RustLegacy;

public class DekorConfig
{
	/// <summary>Loot table -> chance (0 to 1) that one decor item is added to a box of it.</summary>
	public Dictionary<string, float> LootChance { get; set; } = new Dictionary<string, float>
	{
		{ "junkspawnlist", 0.10f }, { "medicalspawnlist", 0.06f }, { "ammospawnlist", 0.04f }, { "weaponspawnlist", 0.05f }, { "airdrop", 0.35f },
	};
	/// <summary>Item id -> how often it is the one drawn, in place of the plugin's own weight (0: never drops).</summary>
	public Dictionary<string, float> LootWeight { get; set; } = new Dictionary<string, float>();
	/// <summary>Things one player may have standing (rugs apart), and rugs.</summary>
	public int MaxPerPlayer { get; set; } = 40;
	public int MaxRugsPerPlayer { get; set; } = 6;
	/// <summary>Health of furniture and trinkets. A wood wall has 1000.</summary>
	public float Health { get; set; } = 75f;
	/// <summary>The chair's action at E, the same for every player.</summary>
	public string SitLabel { get; set; } = "Otur / Sit";
	/// <summary>Folder of the inventory icons, an https address; "": the icon of Wood Planks.</summary>
	public string IconUrl { get; set; } = "https://raw.githubusercontent.com/stinger8008/rustlegacy-icons/main/dekor/";
}

/// <summary>One decor item. Where: "rug", "floor" (furniture) or "small" (floor or on top of something).</summary>
public class DekorTuru
{
	public string Id = "";
	public string Name = "";
	public string Description = "";
	public string Where = "floor";
	public float Weight = 1f;
	/// <summary>A rug: half its size in inches along x and y.</summary>
	public float HalfA;
	public float HalfB;
	public string Model => "models/dekor/" + Id.Substring( 6 ) + ".vmdl";
}

/// <summary>A rug on the floor.</summary>
public class DekorHali
{
	public int Id { get; set; }
	public string Kind { get; set; } = "";
	public float X { get; set; }
	public float Y { get; set; }
	public float Z { get; set; }
	public float Yaw { get; set; }
	public string Owner { get; set; } = "";
	/// <summary>It lies on a building piece: it goes when the piece does.</summary>
	public bool OnFloor { get; set; }
}

/// <summary>Someone in a chair: the chair and the unseen vehicle that holds them.</summary>
public class DekorOturan
{
	public GameObject Chair;
	public Vehicle Seat;
	public string Steam = "";
}

public class DekorData
{
	public int NextId { get; set; } = 1;
	public List<DekorHali> Rugs { get; set; } = new List<DekorHali>();
}

public class Dekor : RustPlugin
{
	const float Meter = 39.37f;
	const float Reach = 4f;
	const string Accent = "#c9785a";
	const string ChairId = "dekor_chair";
	const string SeatName = "Barrel Chair";
	const string SeatModel = "models/dekor/seat.vmdl";

	public override string Description => "Decor: rugs, furniture and trinkets found in loot, to make a home of a base. /decor";

	DekorConfig _config;
	DekorData _data;
	readonly List<DekorTuru> _kinds = new List<DekorTuru>();
	/// <summary>The addon's models are on this server.</summary>
	bool _ready;
	float _loadedAt;
	bool _checkSoon;
	int _next;
	readonly Dictionary<int, GameObject> _rugs = new Dictionary<int, GameObject>();
	readonly List<DekorOturan> _sitting = new List<DekorOturan>();
	readonly Dictionary<int, int> _missed = new Dictionary<int, int>();
	/// <summary>SteamID: the kind whose ghost they have in front of them.</summary>
	readonly Dictionary<string, string> _placing = new Dictionary<string, string>();

	void Kind( string id, string name, string where, float weight, float a, float b, string description )
	{
		_kinds.Add( new DekorTuru { Id = "dekor_" + id, Name = name, Where = where, Weight = weight, HalfA = a, HalfB = b, Description = description } );
	}

	public override void OnLoaded()
	{
		_config = LoadConfig<DekorConfig>();
		_data = LoadData<DekorData>();
		_loadedAt = RealTime.Now;

		Kind( "rug_kilim", "Patched Kilim", "rug", 1f, 43f, 25f, "A worn, patched rug for the floor. Boxes and furniture stand on it." );
		Kind( "rug_bear", "Bear Pelt", "rug", 0.35f, 36f, 36f, "A whole bear, head and all, for the floor. A rare trophy." );
		Kind( "rug_wolf", "Wolf Pelt", "rug", 0.6f, 34f, 32f, "A whole wolf, head and all, for the floor. A trophy." );
		Kind( "chair", "Barrel Chair", "floor", 1f, 0f, 0f, "An oil barrel cut into a chair. Put it on the floor and sit in it: E." );
		Kind( "gasmask", "Old Gas Mask", "small", 1f, 0f, 0f, "Cracked, it protects from nothing. Goes on the floor or on a box." );
		Kind( "skull_helmet", "Soldier's Skull", "small", 0.7f, 0f, 0f, "The helmet did not help. Goes on the floor or on a box." );
		Kind( "skull_stake", "Skull on a Stake", "floor", 1f, 0f, 0f, "A warning to the neighbours. Goes on the floor or the ground." );

		_ready = true;
		foreach ( var k in _kinds )
		{
			var model = Model.Load( k.Model );
			var ok = model != null && !model.IsError;
			if ( !ok ) _ready = false;
			var item = new PluginItem { Id = k.Id, Base = "Small Stash", Title = k.Name, Description = k.Description, Tint = "", Model = k.Model,
				Icon = _config.IconUrl != "" ? _config.IconUrl + k.Id.Substring( 6 ) + ".png" : "Wood Planks" };
			if ( k.Id == ChairId ) item.UseLabel = _config.SitLabel;
			item.Stats["StorageSlots"] = 0f;
			item.Stats["MaxHealth"] = Math.Max( 1f, _config.Health );
			item.Stats["MaxStack"] = 5f;
			DefineItem( item );
			// the room checks of this plugin measure the thing itself, not the stash it is made from
			var def = ItemVariants.Find( k.Id );
			try { if ( ok && def != null ) def.PlaceModel = model; }
			catch ( Exception e ) { Puts( $"{k.Id}: measured as a stash ({e.Message})" ); }
		}

		var seat = Model.Load( SeatModel );
		if ( seat == null || seat.IsError ) _ready = false;
		DefineVehicle( new PluginVehicle
		{
			Name = SeatName, Category = "Decor", MapIcon = "chair", Model = SeatModel, Health = 100f, Mass = 100f, NoSeats = true, NoStorages = true, FuelSlots = -1,
			// facing +x, the chair's front; the pelvis on the cushion, the fists on the armrests, the feet on the floor
			Driver = new VehiclePoint( -2f, 0f, 16.8f ), Eyes = new VehiclePoint( 0f, 0f, 43f ), Exit = new VehiclePoint( 0f, 12f, 2f ), CenterOfMass = new VehiclePoint( 0f, 0f, 4f ),
			Limbs = new VehicleLimbs { LeftHand = new VehiclePoint( 2f, 11f, 23.5f ), RightHand = new VehiclePoint( 2f, -11f, 23.5f ),
				LeftFoot = new VehiclePoint( 16.5f, 5f, 4f ), RightFoot = new VehiclePoint( 16.5f, -5f, 4f ), Lean = -5f },
			Colliders = new List<VehicleCollider> { new VehicleCollider { Shape = "box", Center = new VehiclePoint( 0f, 0f, 8f ), Size = new VehiclePoint( 21f, 21f, 14f ) } },
			// a part, so that the Catamount's wheels are not drawn
			Parts = new List<VehiclePart> { new VehiclePart { Bone = "none", Kind = "wheel" } },
			Headlights = new List<VehiclePoint>(), EngineSound = "none", StartSound = "none", SkidSound = "none", ImpactSound = "none",
			CameraBack = 2.2f, CameraUp = 1.2f, DriverExposed = true, Protection = new float[] { 200f, 200f, 200f, 200f, 200f, 200f },
		} );
		// or the game would keep three of them along the road, as it does with every vehicle of a plugin
		WorldVehicles( new PluginWorldVehicle { Vehicle = SeatName, Count = 0 } );

		AddCommand( "decor", OnCommand, "Decor: pick up the thing you look at", false, "[give | list]" );
		AddCommand( "dekor", OnCommand, "Dekor: baktığın süs eşyasını topla", false, "[ver | liste]" );
		AddTile( new PluginTile { Label = "Decor", Command = "/decor give", Icon = "chair", AdminOnly = true, Description = "One of each decor item" } );

		foreach ( var r in _data.Rugs ) Lay( r );
		Every( 0.25f, CheckHands );
		Every( 5f, CheckRugs );
		Every( 1f, CheckSeats );
		Every( 10f, RemoveStrays );
		Puts( $"{_kinds.Count} decor items, {_data.Rugs.Count} rugs" + (_ready ? "" : ". The addon's models/dekor is not here yet: nothing drops until it is published") );
	}

	public override void OnUnloaded()
	{
		SaveData( _data );
		foreach ( var s in new List<DekorOturan>( _sitting ) ) StandUp( s );
		foreach ( var e in _rugs ) if ( e.Value != null && e.Value.IsValid() ) RemoveProp( e.Value );
		_rugs.Clear();
		foreach ( var p in Players ) if ( p != null && _placing.ContainsKey( p.SteamId ) ) StopPlacing( p );
		_placing.Clear();
	}

	public override void OnWipe( bool full )
	{
		foreach ( var s in new List<DekorOturan>( _sitting ) ) StandUp( s );
		foreach ( var e in _rugs ) if ( e.Value != null && e.Value.IsValid() ) RemoveProp( e.Value );
		_rugs.Clear();
		_data.Rugs.Clear();
		SaveData( _data );
	}

	public override void OnPlayerDisconnected( RustPlayer player ) => _placing.Remove( player.SteamId );

	// ------------------------------------------------------------------ helpers

	DekorTuru KindById( string id )
	{
		foreach ( var k in _kinds ) if ( k.Id == id ) return k;
		return null;
	}

	/// <summary>The decor item a placed object is, null for the rest.</summary>
	DekorTuru KindOf( GameObject placed )
	{
		if ( placed == null || !placed.IsValid() ) return null;
		foreach ( var k in _kinds ) if ( IsItem( placed, k.Id ) ) return k;
		return null;
	}

	RustPlayer Online( string steam )
	{
		foreach ( var p in Players ) if ( p != null && p.SteamId == steam ) return p;
		return null;
	}

	void No( RustPlayer p, string english ) => Notify( p, L( p, english ), "\uf05e", 3f );

	// ------------------------------------------------------------------ loot

	public override void OnLootSpawned( string table, Vector3 position, List<LootDrop> drops )
	{
		if ( !_ready || drops == null || !_config.LootChance.ContainsKey( table ) ) return;
		if ( Game.Random.Float( 0f, 1f ) >= _config.LootChance[table] ) return;
		var total = 0f;
		foreach ( var k in _kinds ) total += WeightOf( k );
		if ( total <= 0f ) return;
		var roll = Game.Random.Float( 0f, total );
		foreach ( var k in _kinds )
		{
			var w = WeightOf( k );
			if ( w <= 0f ) continue;
			roll -= w;
			if ( roll > 0f ) continue;
			drops.Add( new LootDrop { Item = k.Id, Amount = 1 } );
			return;
		}
	}

	float WeightOf( DekorTuru k ) => _config.LootWeight.ContainsKey( k.Id ) ? Math.Max( 0f, _config.LootWeight[k.Id] ) : k.Weight;

	// ------------------------------------------------------------------ in hand: the thing's own ghost

	public override bool? CanHoldItem( RustPlayer player, ItemDefinition item )
	{
		if ( item == null ) return null;
		DekorTuru kind = null;
		foreach ( var k in _kinds ) if ( IsItem( item, k.Id ) ) { kind = k; break; }
		if ( kind == null )
		{
			if ( _placing.ContainsKey( player.SteamId ) ) EndPlacing( player );
			return null;
		}
		if ( Playing( player ) != "" ) return false;
		if ( _placing.ContainsKey( player.SteamId ) && _placing[player.SteamId] == kind.Id ) return false;
		_placing[player.SteamId] = kind.Id;
		var hint = kind.Where == "small" ? "{0}: aim at the floor or a box" : "{0}: aim at the floor";
		StartPlacing( player, new PluginPlacing { Model = kind.Model, Label = L1( player, hint, L( player, kind.Name ) ), Color = "#33ff33", Reach = Reach, Upright = true } );
		return false;
	}

	/// <summary>Only with the ghost above, never the game's own way.</summary>
	public override bool? CanBuild( RustPlayer player, ItemDefinition item, Vector3 position )
	{
		if ( item == null ) return null;
		foreach ( var k in _kinds ) if ( IsItem( item, k.Id ) ) return false;
		return null;
	}

	public override void OnPlacingKey( RustPlayer player, string key )
	{
		if ( _placing.ContainsKey( player.SteamId ) ) EndPlacing( player );
	}

	void EndPlacing( RustPlayer p )
	{
		_placing.Remove( p.SteamId );
		StopPlacing( p );
	}

	/// <summary>The ghost lives while the item's slot is selected.</summary>
	void CheckHands()
	{
		if ( _placing.Count == 0 ) return;
		foreach ( var steam in new List<string>( _placing.Keys ) )
		{
			var p = Online( steam );
			if ( p == null ) { _placing.Remove( steam ); continue; }
			var id = _placing[steam];
			var keep = !p.IsDead && CountItem( p, id ) > 0;
			var slot = p.Inventory.ActiveBeltSlot;
			if ( keep && slot >= 0 )
			{
				var stack = p.Inventory.Get( PlayerInventory.BeltStart + slot );
				keep = !stack.IsEmpty && IsItem( stack, id );
			}
			if ( !keep ) EndPlacing( p );
		}
	}

	// ------------------------------------------------------------------ putting it down

	public override void OnPlaced( RustPlayer player, Vector3 position, float yaw, float pitch, float roll )
	{
		if ( !_placing.ContainsKey( player.SteamId ) ) return;
		var k = KindById( _placing[player.SteamId] );
		if ( k == null || player.IsDead || CountItem( player, k.Id ) < 1 ) { EndPlacing( player ); return; }
		if ( !_ready ) { No( player, "The decor models are not on the server yet" ); return; }

		// the host's own look at the spot, not what the player's PC says
		var aim = Aim( player, Reach + 1f );
		if ( aim == null || aim.Kind == "player" || aim.Kind == "bot" || aim.Kind == "animal" || aim.Kind == "vehicle" )
		{ No( player, "Aim at the floor" ); return; }
		if ( CallPlugin( "ToolCupboard", "blocked", player.SteamId, ((int)aim.Point.x).ToString(), ((int)aim.Point.y).ToString() ) == "yes" ) return;   // it told them why

		if ( k.Where == "rug" ) { PlaceRug( player, k, aim, yaw ); return; }

		if ( _config.MaxPerPlayer > 0 && !IsAdmin( player ) && CountOf( player.SteamId ) >= _config.MaxPerPlayer )
		{ Notify( player, L1( player, "You can have {0} decor items standing at most", _config.MaxPerPlayer ), "\uf05e", 3f ); return; }

		ItemDefinition def = ItemVariants.Find( k.Id );
		if ( def == null ) return;
		Vector3 at = aim.Point;
		GameObject on = null;
		if ( aim.Normal.z < 0.8f ) { No( player, "Aim at the floor" ); return; }
		if ( aim.Kind == "object" )
		{
			if ( k.Where != "small" ) { No( player, "Only small things go on top of others" ); return; }
			// nothing on top of decor: no towers to climb. The rest: one's own, or their things could no longer be picked up
			if ( KindOf( aim.Target ) != null ) { No( player, "Nothing goes on top of that" ); return; }
			if ( OwnerOf( aim.Target ) != player.SteamId && !IsAdmin( player ) ) { No( player, "This is not yours" ); return; }
			on = aim.Target;
		}

		Rotation rotation = Rotation.FromYaw( yaw );
		if ( NoPlacementZone.Blocks( Scene, def, at, rotation ) ) { No( player, "Cannot build here" ); return; }
		if ( on == null )
		{
			Vector3 eye = player.WorldPosition + Vector3.Up * 60f;
			GameObject body = player.GameObject;
			Scene scene = Scene;
			string reason = null;
			// not in a doorway, through a wall, in a rock, on someone nor in another object
			if ( BuildingPlacer.IsBlockedByWallOrShelter( scene, def, at, rotation, eye, body, out reason ) )
			{ Notify( player, reason != null && reason != "" ? reason : L( player, "Cannot build here" ), "\uf05e", 3f ); return; }
		}

		if ( !TakeItem( player, k.Id, 1 ) ) { EndPlacing( player ); return; }
		var placed = DeployableObject.Spawn( Scene, def, at, rotation, player.SteamId, on );
		if ( placed == null ) { Give( player, k.Id, 1 ); Puts( $"{k.Id} could not be put: {player.DisplayName} {at}" ); return; }
		placed.PlacedAt = Now();
		SaveWorldSoon();
		Done( player, k, at );
	}

	void Done( RustPlayer player, DekorTuru k, Vector3 at )
	{
		PlaySound( k.Where == "rug" ? "plugin_bag" : "plugin_drop", at, 15f );
		if ( CountItem( player, k.Id ) < 1 ) EndPlacing( player );
		Notify( player, new PluginNotice { Id = "dekor", Title = L( player, k.Name ), Text = L( player, k.Where == "rug" ? "To take it back: E" : k.Id == ChairId ? "To sit: E. To take it back: crouch and E" : "To take it back: hold E" ), Icon = "chair", Color = Accent, Seconds = 3f } );
	}

	int CountOf( string steam )
	{
		var n = 0;
		foreach ( var d in Scene.GetAllComponents<DeployableObject>() )
			if ( d != null && d.Variant != 0 && d.OwnerSteamId == steam && KindOf( d.GameObject ) != null ) n++;
		return n;
	}

	long Now() => (DateTime.UtcNow.Ticks - 621355968000000000L) / 10000000L;

	// ------------------------------------------------------------------ rugs

	void PlaceRug( RustPlayer player, DekorTuru k, PluginAim aim, float yaw )
	{
		if ( aim.Kind == "object" || aim.Normal.z < 0.95f ) { No( player, "Aim at the floor" ); return; }
		var mine = 0;
		var under = 0;
		var at = aim.Point;
		foreach ( var r in _data.Rugs )
		{
			if ( r.Owner == player.SteamId ) mine++;
			if ( Math.Abs( r.Z - at.z ) < 12f && new Vector3( r.X - at.x, r.Y - at.y, 0f ).Length < 110f ) under++;
		}
		if ( _config.MaxRugsPerPlayer > 0 && mine >= _config.MaxRugsPerPlayer && !IsAdmin( player ) )
		{ Notify( player, L1( player, "You can have {0} rugs at most", _config.MaxRugsPerPlayer ), "\uf05e", 3f ); return; }
		ItemDefinition def = ItemVariants.Find( k.Id );
		Rotation rotation = Rotation.FromYaw( yaw );
		if ( def == null || NoPlacementZone.Blocks( Scene, def, at, rotation ) ) { No( player, "Cannot build here" ); return; }
		// not into the next room
		for ( var i = 0; i < 4; i++ )
		{
			var corner = rotation * new Vector3( k.HalfA * 0.85f * (i % 2 == 0 ? 1f : -1f), k.HalfB * 0.85f * (i < 2 ? 1f : -1f), 0f );
			var from = at + Vector3.Up * 6f;
			var tr = Scene.Trace.Ray( from, from + corner ).WithTag( "structure" ).Run();
			if ( tr.Hit ) { No( player, "It does not fit here" ); return; }
		}
		if ( !TakeItem( player, k.Id, 1 ) ) { EndPlacing( player ); return; }
		// each rug over another lies a little higher, or the two would flicker
		var rug = new DekorHali { Id = _data.NextId++, Kind = k.Id, X = at.x, Y = at.y, Z = at.z + 0.15f * Math.Min( under, 5 ), Yaw = yaw, Owner = player.SteamId, OnFloor = aim.Kind == "building" };
		_data.Rugs.Add( rug );
		Lay( rug );
		SaveData( _data );
		Done( player, k, at );
	}

	void Lay( DekorHali r )
	{
		var k = KindById( r.Kind );
		if ( k == null ) return;
		var prop = SpawnProp( k.Model, new Vector3( r.X, r.Y, r.Z ), r.Yaw, false );
		if ( prop == null ) return;
		SetPropUse( prop, "Rug" );
		_rugs[r.Id] = prop;
	}

	void TakeUp( DekorHali r )
	{
		if ( _rugs.ContainsKey( r.Id ) && _rugs[r.Id] != null && _rugs[r.Id].IsValid() ) RemoveProp( _rugs[r.Id] );
		_rugs.Remove( r.Id );
		_missed.Remove( r.Id );
		_data.Rugs.Remove( r );
		SaveData( _data );
	}

	DekorHali RugOf( GameObject prop )
	{
		foreach ( var r in _data.Rugs ) if ( _rugs.ContainsKey( r.Id ) && _rugs[r.Id] == prop ) return r;
		return null;
	}

	DekorHali RugById( int id )
	{
		foreach ( var r in _data.Rugs ) if ( r.Id == id ) return r;
		return null;
	}

	/// <summary>The rug at a point of the floor, the top one.</summary>
	DekorHali RugAt( Vector3 point )
	{
		DekorHali best = null;
		foreach ( var r in _data.Rugs )
		{
			var k = KindById( r.Kind );
			if ( k == null || Math.Abs( r.Z - point.z ) > 10f ) continue;
			Vector3 local = Rotation.FromYaw( -r.Yaw ) * new Vector3( point.x - r.X, point.y - r.Y, 0f );
			if ( Math.Abs( local.x ) > k.HalfA || Math.Abs( local.y ) > k.HalfB ) continue;
			if ( best == null || r.Z > best.Z ) best = r;
		}
		return best;
	}

	/// <summary>E on a rug asks first: one looks at the floor all day.</summary>
	public override void OnPropUse( RustPlayer player, GameObject prop )
	{
		var r = RugOf( prop );
		if ( r == null ) return;
		var k = KindById( r.Kind );
		if ( r.Owner != player.SteamId && !IsAdmin( player ) ) { No( player, "This is not yours" ); return; }
		var menu = new PluginMenu { Title = L( player, k.Name ), Icon = "chair", Color = Accent };
		menu.Buttons.Add( new PluginMenuButton { Label = L( player, "Take the rug" ), Icon = "pan_tool", Command = $"/decor rug {r.Id}" } );
		ShowMenu( player, menu );
	}

	void PickUpRug( RustPlayer p, DekorHali r )
	{
		if ( r.Owner != p.SteamId && !IsAdmin( p ) ) { No( p, "This is not yours" ); return; }
		if ( p.WorldPosition.Distance( new Vector3( r.X, r.Y, r.Z ) ) > (Reach + 2f) * Meter ) { No( p, "Too far" ); return; }
		if ( Give( p, r.Kind, 1 ) > 0 ) { No( p, "Your inventory is full" ); return; }
		TakeUp( r );
		PlaySound( "plugin_bag", p.WorldPosition, 15f );
	}

	public override void OnBuildingDestroyed( GameObject target, RustPlayer attacker, RustLegacy.DamageInfo info )
	{
		if ( _data.Rugs.Count == 0 || _checkSoon ) return;
		_checkSoon = true;
		// twice: a rug goes when its floor is missed two times
		After( 2f, () => { foreach ( var r in new List<DekorHali>( _data.Rugs ) ) CheckRug( r ); } );
		After( 4f, () => { _checkSoon = false; foreach ( var r in new List<DekorHali>( _data.Rugs ) ) CheckRug( r ); } );
	}

	/// <summary>One rug every 5 seconds: a floor also goes by decay or the Hammer.</summary>
	void CheckRugs()
	{
		if ( _data.Rugs.Count == 0 ) return;
		_next = (_next + 1) % _data.Rugs.Count;
		CheckRug( _data.Rugs[_next] );
	}

	void CheckRug( DekorHali r )
	{
		// the world save may load after the plugin
		if ( !r.OnFloor || RealTime.Now - _loadedAt < 180f ) return;
		var at = new Vector3( r.X, r.Y, r.Z );
		var tr = Scene.Trace.Ray( at + Vector3.Up * 8f, at + Vector3.Down * 24f ).WithTag( "structure" ).Run();
		if ( tr.Hit ) { _missed.Remove( r.Id ); return; }
		var n = _missed.ContainsKey( r.Id ) ? _missed[r.Id] + 1 : 1;
		_missed[r.Id] = n;
		if ( n >= 2 ) TakeUp( r );
	}

	// ------------------------------------------------------------------ picking up the rest (the game's own Pick Up)

	/// <summary>The game lets anyone pick up a box or a stash: decor is its owner's.</summary>
	public override bool? CanLoot( RustPlayer player, GameObject container )
	{
		if ( KindOf( container ) == null || OwnerOf( container ) == player.SteamId || IsAdmin( player ) ) return null;
		return false;
	}

	void OnCommand( ChatCommand cmd )
	{
		var p = cmd.Player;
		var what = cmd.Args.Length > 0 ? cmd.Arg( 0 ) : "";
		if ( what == "give" || what == "ver" || what == "list" || what == "liste" )
		{
			if ( !IsAdmin( p ) ) { Reply( p, L( p, "Admins only." ) ); return; }
			if ( what == "give" || what == "ver" )
			{
				var left = 0;
				foreach ( var k in _kinds ) left += Give( p, k.Id, 1 );
				Reply( p, left > 0 ? L( p, "Your inventory is full" ) : L( p, "One of each decor item given." ) );
				if ( !_ready ) Reply( p, L( p, "The decor models are not on the server yet" ) );
				return;
			}
			var standing = 0;
			foreach ( var d in Scene.GetAllComponents<DeployableObject>() ) if ( d != null && d.Variant != 0 && KindOf( d.GameObject ) != null ) standing++;
			Reply( p, L2( p, "{0} decor items and {1} rugs on the island", standing, _data.Rugs.Count ) );
			return;
		}
		if ( p.IsDead ) return;
		if ( what == "rug" )
		{
			var id = 0;
			if ( cmd.Args.Length < 2 || !int.TryParse( cmd.Arg( 1 ), out id ) ) return;
			var asked = RugById( id );
			if ( asked != null ) PickUpRug( p, asked );
			return;
		}
		var aim = Aim( p, Reach + 1f );
		var kind = aim != null && aim.Kind == "object" ? KindOf( aim.Target ) : null;
		if ( kind == null )
		{
			var rug = aim != null ? RugAt( aim.Point ) : null;
			if ( rug != null ) PickUpRug( p, rug );
			else Reply( p, L( p, "Rugs, furniture and trinkets are found in crates. Look at one of yours and write /decor to take it back." ) );
			return;
		}
		PickUp( p, aim.Target, kind );
	}

	void PickUp( RustPlayer p, GameObject placed, DekorTuru kind )
	{
		if ( OwnerOf( placed ) != p.SteamId && !IsAdmin( p ) ) { No( p, "This is not yours" ); return; }
		if ( SittingIn( placed ) != null ) { No( p, "Someone is sitting there" ); return; }
		if ( Give( p, kind.Id, 1 ) > 0 ) { No( p, "Your inventory is full" ); return; }
		Demolish( placed );
		SaveWorldSoon();
	}

	// ------------------------------------------------------------------ the chair

	/// <summary>E on the chair: anyone sits down in it; crouching, its owner takes it back.</summary>
	public override void OnDeployableUse( RustPlayer player, GameObject deployable )
	{
		var k = KindOf( deployable );
		if ( k == null || k.Id != ChairId || player.IsDead ) return;
		if ( player.Controller != null && player.Controller.IsDucking ) { PickUp( player, deployable, k ); return; }
		if ( Playing( player ) != "" || player.IsFlying || player.Seated ) return;
		if ( SittingIn( deployable ) != null ) { No( player, "Someone is sitting there" ); return; }
		if ( _placing.ContainsKey( player.SteamId ) ) EndPlacing( player );

		// the model faces -x, a vehicle +x
		Vector3 front = deployable.WorldRotation * new Vector3( -1f, 0f, 0f );
		var seat = SpawnVehicle( SeatName, deployable.WorldPosition, MathF.Atan2( front.y, front.x ) * 180f / MathF.PI, 0 );
		if ( seat == null ) return;
		seat.Held = true;
		// it stands inside the chair: fixed, or the two would push each other away
		var body = seat.GameObject.GetComponent<Rigidbody>();
		if ( body != null ) body.MotionEnabled = false;
		// the way out of the seat is looked for around the chair's own box, which would close every side
		deployable.Tags.Add( "trigger" );
		var s = new DekorOturan { Chair = deployable, Seat = seat, Steam = player.SteamId };
		_sitting.Add( s );
		if ( !SeatPlayer( player, seat ) ) { StandUp( s ); return; }   // the game told them why (a broken leg)
		// the host keeps it, not the PC of who sits: no key of theirs moves it
		seat.Network.AssignOwnership( Connection.Host );
		SetHudStyle( player, "vehicle", "display: none" );   // health and speed of a chair
	}

	DekorOturan SittingIn( GameObject chair )
	{
		foreach ( var s in _sitting ) if ( s.Chair == chair ) return s;
		return null;
	}

	/// <summary>They pressed E, died, left or were moved away.</summary>
	public override void OnVehicleExit( RustPlayer player, Vehicle vehicle )
	{
		foreach ( var s in new List<DekorOturan>( _sitting ) )
		{
			if ( s.Seat != vehicle ) continue;
			Free( s );
			After( 0.5f, () => { if ( vehicle != null && vehicle.IsValid() ) RemoveVehicle( vehicle ); } );
		}
	}

	/// <summary>The chair is a chair again.</summary>
	void Free( DekorOturan s )
	{
		_sitting.Remove( s );
		if ( s.Chair != null && s.Chair.IsValid() ) s.Chair.Tags.Remove( "trigger" );
		var p = Online( s.Steam );
		if ( p != null ) SetHudStyle( p, "vehicle", "" );
	}

	void StandUp( DekorOturan s )
	{
		var seat = s.Seat;
		if ( seat != null && seat.IsValid() ) RemoveVehicle( seat );   // whoever sits gets out first: OnVehicleExit
		if ( _sitting.Contains( s ) ) Free( s );
	}

	/// <summary>The chair was broken under them, or nobody sits there any more.</summary>
	void CheckSeats()
	{
		if ( _sitting.Count == 0 ) return;
		foreach ( var s in new List<DekorOturan>( _sitting ) )
			if ( s.Chair == null || !s.Chair.IsValid() || s.Seat == null || !s.Seat.IsValid() || s.Seat.Driver == null ) StandUp( s );
	}

	/// <summary>The world was saved while someone sat, then the server restarted: that seat comes back without its sitter.</summary>
	void RemoveStrays()
	{
		foreach ( var v in new List<Vehicle>( Vehicles ) )
			if ( v != null && v.IsValid() && v.Name == SeatName && v.Driver == null ) RemoveVehicle( v );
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
