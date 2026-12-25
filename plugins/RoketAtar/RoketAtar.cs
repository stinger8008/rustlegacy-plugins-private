// RoketAtar (Rocket Launcher): an RPG-7 with its own model, animations, sounds and a real rocket.
// - First person: the game's own arms hold it, with the sleeves and gloves of the armor the player wears.
//   The warhead leaves the tube with the shot, and the left hand puts the next one in while reloading.
// - The rocket flies in a straight line, leaves a smoke trail and explodes on the first thing it meets:
//   it is armour-piercing, so it hurts what it hits only if that is a vehicle: the Apache, the BTR, the players' cars and motorbikes.
//   Buildings, doors, players, bots and animals take nothing.
// - Crafting: both at a workbench, once learned from their blueprints, which come up in weapon crates and airdrops.
// - Ammo: the "Rocket" item. It is made from the base weapon's ammo (Pipe Shotgun: Handmade Shell), which the game
//   would load too: Swap() takes care that only rockets go into the launcher, and that no rocket goes into a shotgun.
// Models and sounds: models/rpg7/* and sounds/rpg7/* in the Workshop addon.
// Admin: /rpg (launcher and rockets) | /rpg <number of rockets>
// Turkish: /roket. Texts: English or Turkish (Dil plugin, /lang).
// Install: plugins/RoketAtar.cs, "RoketAtar" in enabled.txt. Settings: plugins/config/RoketAtar.json.
// Script engine rules: test objects with != null, no static fields that change, callbacks with one parameter at most.
using RustLegacy;

public class RoketAtarConfig
{
	/// <summary>The one-shot gun it is made from: its third person pose and its ammo.</summary>
	public string BaseWeapon { get; set; } = "Pipe Shotgun";
	public string ViewModel { get; set; } = "models/rpg7/v_rpg7.vmdl";
	public string WorldModel { get; set; } = "models/rpg7/w_rpg7.vmdl";
	public string RocketModel { get; set; } = "models/rpg7/rocket.vmdl";
	/// <summary>https pictures (see Images in the guide) or item names. Empty: the base item's icon.</summary>
	public string LauncherIcon { get; set; } = "";
	public string RocketIcon { get; set; } = "";

	public string ViewOffset { get; set; } = "0,-2,-4";
	public string Sight { get; set; } = "rpg7_gun 6.5,-3.57,5.1";
	public string Muzzle { get; set; } = "rpg7_gun 28,-3.9,2.2";
	public string WorldOffset { get; set; } = "0,0,0";
	public string WorldAngles { get; set; } = "0,90,-90";
	public float DeploySeconds { get; set; } = 2.03f;
	public float ReloadSeconds { get; set; } = 4.9f;
	public float RecoilDegrees { get; set; } = 6f;

	/// <summary>Meters per second.</summary>
	public float RocketSpeed { get; set; } = 90f;
	/// <summary>It explodes in the air after that many meters.</summary>
	public float RocketRange { get; set; } = 350f;
	public float BlastMeters { get; set; } = 7f;
	/// <summary>A rocket that hits the Apache. Its plugin takes ExplosionScale (0.35) of it from 10,500: 6 rockets.</summary>
	public float HelicopterDamage { get; set; } = 5200f;
	/// <summary>A rocket that hits the BTR. Its plugin takes ExplosionScale (3) times it from 5,250: 3 rockets.</summary>
	public float ApcDamage { get; set; } = 600f;
	/// <summary>A rocket that hits a player's vehicle: a Catamount has 800 health (2 rockets), a Motorbike 300 (1 rocket).</summary>
	public float VehicleDamage { get; set; } = 400f;
	/// <summary>To players, bots, zombies and animals in the middle of the explosion. A player has 100 health. 0: none.</summary>
	public float PlayerDamage { get; set; } = 0f;
	/// <summary>How the two are recognised: a part of their model's path.</summary>
	public string HelicopterModels { get; set; } = "models/apache/";
	public string ApcModels { get; set; } = "models/btr82/";
	public int RocketStack { get; set; } = 5;

	/// <summary>true: players can craft both (the recipes below).</summary>
	public bool Craftable { get; set; } = true;
	/// <summary>true: each is learned from its blueprint. false: everyone knows both.</summary>
	public bool NeedsBlueprint { get; set; } = true;
	/// <summary>Loot table → the chance (0 to 1) that one of the two blueprints is added to a box of it.</summary>
	public Dictionary<string, float> BlueprintChance { get; set; } = new Dictionary<string, float> { { "weaponspawnlist", 0.05f }, { "airdrop", 0.2f } };
	public bool NeedsWorkbench { get; set; } = true;
	public float LauncherCraftSeconds { get; set; } = 60f;
	public float RocketCraftSeconds { get; set; } = 20f;
	public Dictionary<string, int> LauncherCost { get; set; } = new Dictionary<string, int> { { "Low Quality Metal", 40 } };
	/// <summary>Three times the game's F1 Grenade (80 Gunpowder, 40 Metal Fragments).</summary>
	public Dictionary<string, int> RocketCost { get; set; } = new Dictionary<string, int> { { "Gunpowder", 240 }, { "Metal Fragments", 120 } };
}

public class RoketAtarRocket
{
	public GameObject Prop;
	public RustPlayer Owner;
	public Vector3 At;
	public Vector3 Dir;
	public float Flown;
	public float Range;
	public float Last;
}

/// <summary>What a player carried at the last look: how the game's reloads are recognised.</summary>
public class RoketAtarBag
{
	public int InLauncher;
	public int InOther;
	public int Shells;
	public int Rockets;
	public int LauncherShots;
	public int OtherShots;
	public bool Known;
}

public class RoketAtar : RustPlugin
{
	const float Meter = 39.37f;
	const string LauncherId = "roketatar_rpg7";
	const string RocketId = "roketatar_roket";

	RoketAtarConfig _config;
	ItemDefinition _shell;
	readonly List<RoketAtarRocket> _rockets = new List<RoketAtarRocket>();
	readonly Dictionary<string, RoketAtarBag> _bags = new Dictionary<string, RoketAtarBag>();

	public override void OnLoaded()
	{
		_config = LoadConfig<RoketAtarConfig>();
		var gun = ItemDatabase.Find( _config.BaseWeapon );
		if ( gun == null || gun.AmmoItem == null ) { Puts( $"No such gun in the game: {_config.BaseWeapon}" ); return; }
		_shell = gun.AmmoItem;

		var rpg = new PluginItem
		{
			Id = LauncherId, Base = _config.BaseWeapon, Title = "RPG-7", Description = "Fires armour-piercing rockets: they damage vehicles only (helicopter, APC, cars, motorbikes), not buildings or players. / Delici mermi atar: sadece araçlara hasar verir (helikopter, APC, oyuncu araçları). Binalara ve oyunculara hasar vermez.",
			Tint = "#8a9a5b", Tracer = "none", ViewModel = _config.ViewModel, WorldModel = _config.WorldModel,
			Sight = _config.Sight, Muzzle = _config.Muzzle, ViewOffset = _config.ViewOffset, ViewAngles = "0,0,0",
			WorldOffset = _config.WorldOffset, WorldAngles = _config.WorldAngles, WorldScale = 1f,
		};
		if ( IconOk( _config.LauncherIcon ) ) rpg.Icon = _config.LauncherIcon;
		rpg.Sequences["deploy"] = "deploy";
		rpg.Sequences["idle"] = "idle";
		rpg.Sequences["fire"] = "fire";
		rpg.Sequences["reload"] = "reload";
		rpg.Sounds["fire"] = "sounds/rpg7/rpg7_fire.sound";
		rpg.Sounds["reload"] = "sounds/rpg7/rpg7_reload.sound";
		rpg.Sounds["deploy"] = "sounds/rpg7/rpg7_deploy.sound";
		// the gun's own bullet does nothing: the rocket is the plugin's
		rpg.Stats["Damage"] = 0f;
		rpg.Stats["DamageMin"] = 0f;
		rpg.Stats["Pellets"] = 1f;
		rpg.Stats["Range"] = 10f;
		rpg.Stats["Spread"] = 0f;
		rpg.Stats["ClipSize"] = 1f;
		rpg.Stats["FireRate"] = 1f;
		rpg.Stats["Automatic"] = 0f;
		rpg.Stats["DeployTime"] = _config.DeploySeconds;
		rpg.Stats["ReloadTime"] = _config.ReloadSeconds;
		rpg.Stats["RecoilPitchMin"] = _config.RecoilDegrees * 0.8f;
		rpg.Stats["RecoilPitchMax"] = _config.RecoilDegrees;
		rpg.Stats["RecoilYawMin"] = -1f;
		rpg.Stats["RecoilYawMax"] = 1f;
		DefineItem( rpg );

		var rocket = new PluginItem { Id = RocketId, Base = _shell.Title, Title = "RPG Rocket", Description = "Armour-piercing rocket for the RPG-7: damages vehicles only. / RPG-7 için delici mermi: sadece araçlara hasar verir.", Tint = "#8a9a5b" };
		if ( IconOk( _config.RocketIcon ) ) rocket.Icon = _config.RocketIcon;
		rocket.Stats["MaxStack"] = Math.Max( 1, _config.RocketStack );
		DefineItem( rocket );

		if ( _config.Craftable )
		{
			Recipe( LauncherId, _config.LauncherCost, _config.LauncherCraftSeconds );
			Recipe( RocketId, _config.RocketCost, _config.RocketCraftSeconds );
			if ( _config.NeedsBlueprint )
			{
				Blueprint( LauncherId, "RPG-7", "M4 Blueprint", IconOk( _config.LauncherIcon ) ? _config.LauncherIcon : gun.Title );
				Blueprint( RocketId, "RPG Rocket", "F1 Grenade Blueprint", IconOk( _config.RocketIcon ) ? _config.RocketIcon : _shell.Title );
			}
		}

		AddCommand( "rpg", OnCommand, "RPG-7 and rockets", true, "[rockets]" );
		AddCommand( "roket", OnCommand, "RPG-7 ve roket", true, "[roket sayısı]" );
		Every( 0.05f, Fly );
		Every( 0.2f, LookAtBags );
		Puts( $"RPG-7 ready: made from {gun.Title}, ammo {_shell.Title}, craftable {_config.Craftable}, blueprints {_config.NeedsBlueprint}" );
	}

	public override void OnUnloaded()
	{
		foreach ( var r in _rockets ) if ( r.Prop != null ) RemoveProp( r.Prop );
		_rockets.Clear();
	}

	void Recipe( string result, Dictionary<string, int> cost, float seconds )
	{
		var recipe = new PluginRecipe { Result = result, Duration = seconds, Workbench = _config.NeedsWorkbench, KnownByDefault = !_config.NeedsBlueprint };
		foreach ( var c in cost )
		{
			if ( ItemDatabase.Find( c.Key ) == null ) { Puts( $"No such item in the game, {result} not craftable: {c.Key}" ); return; }
			recipe.Ingredients[c.Key] = c.Value;
		}
		DefineRecipe( recipe );
	}

	/// <summary>The item that teaches the recipe when studied.</summary>
	void Blueprint( string id, string title, string from, string icon )
	{
		if ( ItemDatabase.Find( from ) == null ) { Puts( $"No such item in the game, no blueprint for {title}: {from}" ); return; }
		DefineItem( new PluginItem { Id = id + "_bp", Base = from, Title = title + " Blueprint", Description = $"Study it to learn how to craft the {title}. / Çalışınca {title} yapmayı öğrenirsin.",
			Icon = icon, Tint = "#8a9a5b", Teaches = id } );
	}

	public override void OnLootSpawned( string table, Vector3 position, List<LootDrop> drops )
	{
		if ( !_config.Craftable || !_config.NeedsBlueprint || !_config.BlueprintChance.ContainsKey( table ) ) return;
		if ( Game.Random.Float( 0f, 1f ) >= _config.BlueprintChance[table] ) return;
		drops.Add( new LootDrop { Item = (Game.Random.Float( 0f, 1f ) < 0.5f ? LauncherId : RocketId) + "_bp", Amount = 1 } );
	}

	bool IconOk( string icon )
	{
		if ( string.IsNullOrEmpty( icon ) ) return false;
		if ( icon.StartsWith( "https://" ) || ItemDatabase.Find( icon ) != null ) return true;
		Puts( $"icon not usable ({icon}): an https picture or an item name" );
		return false;
	}

	void OnCommand( ChatCommand cmd )
	{
		var p = cmd.Player;
		if ( p == null ) return;
		int n = 0;
		int.TryParse( cmd.Arg( 0 ), out n );
		n = n <= 0 ? 5 : Math.Min( n, 50 );
		var has = false;
		for ( var i = 0; i < p.Inventory.SlotCount; i++ ) if ( IsLauncher( p.Inventory.Get( i ) ) ) has = true;
		if ( !has ) Give( p, LauncherId );
		Give( p, RocketId, n );
		Reply( p, T( p, $"RPG-7 and {n} rockets. Press R to load one.", $"RPG-7 ve {n} roket verildi. Doldurmak için R'ye bas." ) );
	}

	// ------------------------------------------------------------------ the shot

	public override void OnAttack( RustPlayer player, ItemDefinition item )
	{
		if ( player == null || item == null || _shell == null ) return;
		var launcher = IsItem( item, LauncherId ) || IsLauncher( player.Inventory.ActiveStack );
		if ( !launcher && (item.AmmoItem == null || item.AmmoItem.ItemId != _shell.ItemId) ) return;
		var bag = BagOf( player );
		if ( !launcher ) { bag.OtherShots++; return; }
		bag.LauncherShots++;
		Launch( player );
	}

	void Launch( RustPlayer p )
	{
		var look = p.Controller.EyeAngles.ToRotation();
		var forward = look.Forward;
		var eye = p.WorldPosition + Vector3.Up * (p.Controller.IsDucking ? 36f : 64f);
		var range = _config.RocketRange * Meter;

		// it leaves the tube a little right of the eye and flies to what the crosshair is on
		var from = eye + forward * 45f + look.Right * 5f - look.Up * 3f;
		var muzzle = Trace( p, eye, from );
		if ( muzzle.Hit ) { Explode( p, muzzle.HitPosition, muzzle.Normal, muzzle.GameObject ); return; }
		var aim = Trace( p, eye, eye + forward * range );
		var target = aim.Hit && aim.Distance > 3f * Meter ? aim.HitPosition : eye + forward * range;
		var dir = (target - from).Normal;
		var turn = Rotation.LookAt( dir );

		var prop = SpawnProp( _config.RocketModel, from, turn.Yaw(), false, turn.Pitch() );
		var r = new RoketAtarRocket { Prop = prop, Owner = p, At = from, Dir = dir, Range = range, Last = RealTime.Now };
		_rockets.Add( r );

		// one smooth move to the end of its way; Fly() follows it and stops it at what comes in between
		var far = from.Distance( target );
		if ( prop != null )
		{
			MoveProp( prop, target, turn.Yaw(), Math.Max( 0.05f, far / Speed() ), 0f, turn.Pitch() );
			SetPropSound( prop, "sounds/rpg7/rpg7_flight.sound", 60f );
			var life = Math.Clamp( far / Speed(), 0.3f, 8f );
			PlayEffect( new PluginEffect { Image = "smoke", Color = "#b8b8b8", Seconds = life, Count = 45, Size = 0.5f, Life = 1.6f, Speed = 0.4f, Gravity = -0.03f, Opacity = 0.6f, Trail = true }, prop, new Vector3( -40f, 0f, 0f ), Vector3.Backward, 400f );
			PlayEffect( new PluginEffect { Image = "fire", Seconds = life, Count = 40, Size = 0.25f, Life = 0.12f, Speed = 5f, Spread = 12f }, prop, new Vector3( -40f, 0f, 0f ), Vector3.Backward, 400f );
		}
		// the backblast, behind the shooter
		PlayEffect( new PluginEffect { Image = "smoke", Color = "#c8c4bc", Count = 18, Size = 0.9f, Life = 1.4f, Speed = 7f, Spread = 25f, Opacity = 0.5f }, eye - forward * 45f, -forward, 150f );
	}

	float Speed() => Math.Max( 10f, _config.RocketSpeed ) * Meter;

	SceneTraceResult Trace( RustPlayer p, Vector3 from, Vector3 to )
	{
		var trace = Scene.Trace.Ray( from, to ).WithoutTags( "trigger", "ragdoll" );
		if ( p != null ) trace = trace.IgnoreGameObjectHierarchy( p.GameObject );
		return trace.Run();
	}

	void Fly()
	{
		for ( var i = _rockets.Count - 1; i >= 0; i-- )
		{
			var r = _rockets[i];
			var now = RealTime.Now;
			var step = Math.Min( (now - r.Last) * Speed(), r.Range - r.Flown );
			r.Last = now;
			var to = r.At + r.Dir * step;
			var tr = Trace( r.Owner, r.At, to );
			var end = tr.Hit ? tr.HitPosition : to;

			// a body's middle within half a meter of the way: the trace can slip past a player
			RustPlayer near = null;
			foreach ( var p in Players )
			{
				if ( p == null || p == r.Owner || p.IsDead ) continue;
				var middle = p.WorldPosition + Vector3.Up * 38f;
				var along = Math.Clamp( (middle - r.At).Dot( r.Dir ), 0f, r.At.Distance( end ) );
				var spot = r.At + r.Dir * along;
				var off = middle - spot;
				if ( off.WithZ( 0f ).Length > 20f || Math.Abs( off.z ) > 40f ) continue;
				near = p;
				end = spot;
			}

			r.At = to;
			r.Flown += step;
			if ( near == null && !tr.Hit && r.Flown < r.Range - 1f ) continue;
			_rockets.RemoveAt( i );
			if ( r.Prop != null ) RemoveProp( r.Prop );
			var normal = tr.Hit && near == null ? tr.Normal : -r.Dir;
			Explode( r.Owner, end, normal, near != null ? near.GameObject : tr.Hit ? tr.GameObject : null );
		}
	}

	void Explode( RustPlayer owner, Vector3 at, Vector3 normal, GameObject hit )
	{
		var attacker = owner != null ? owner.GameObject : null;
		var center = at + normal * 10f;
		DirectHit( hit, attacker, at );
		// the game's own explosion, for its flash only: no damage
		RustLegacy.Protection.Explode( Scene, center, _config.BlastMeters * Meter, 0f, attacker, Rotation.Identity );
		HurtBodies( center, attacker );
		PlaySound( "sounds/rpg7/rpg7_explode.sound", center, 500f );
		PlayEffect( new PluginEffect { Image = "smoke", Color = "#3a3632", Count = 14, Size = 2f, Life = 3.5f, Speed = 2.5f, Gravity = -0.05f, Radius = 1f, Opacity = 0.7f }, center, normal, 400f );
		PlayEffect( new PluginEffect { Image = "chip", Color = "#5a5148", Count = 40, Size = 0.12f, Life = 1.6f, Speed = 11f, Spread = 70f, Gravity = 1f }, center, normal, 200f );
	}

	/// <summary>The one thing the rocket flew into: damage if it is the APC, the helicopter or a player's vehicle. Anything else gets nothing.</summary>
	void DirectHit( GameObject hit, GameObject attacker, Vector3 at )
	{
		if ( hit == null ) return;
		var target = hit.Components.GetInAncestorsOrSelf<RustLegacy.IDamageable>();
		if ( target == null ) return;
		// someone sitting in a vehicle stands for it
		if ( target is RustPlayer rider && rider.DrivingVehicle != null ) target = rider.DrivingVehicle;
		var damage = target is Vehicle ? _config.VehicleDamage : 0f;
		var look = hit.Components.GetInAncestorsOrSelf<ModelRenderer>();
		if ( look != null && look.Model != null && look.Model.Name != null )
		{
			if ( look.Model.Name.Contains( _config.HelicopterModels ) ) damage = _config.HelicopterDamage;
			else if ( look.Model.Name.Contains( _config.ApcModels ) ) damage = _config.ApcDamage;
		}
		if ( damage > 0f ) target.TakeDamage( new RustLegacy.DamageInfo( damage, RustLegacy.DamageType.Explosion, attacker, at ) );
	}

	/// <summary>PlayerDamage (0: none) to players, bots, zombies and animals near it; none behind a wall.</summary>
	void HurtBodies( Vector3 center, GameObject attacker )
	{
		if ( _config.PlayerDamage <= 0f ) return;
		foreach ( var p in Players )
		{
			if ( p == null || p.IsDead ) continue;
			var damage = BodyDamage( center, p.WorldPosition );
			if ( damage > 0f ) p.TakeDamage( new RustLegacy.DamageInfo( damage, RustLegacy.DamageType.Explosion, attacker, center ) );
		}
		foreach ( var b in Scene.GetAllComponents<HostileBot>().ToList() )
		{
			var damage = BodyDamage( center, b.WorldPosition );
			if ( damage > 0f ) b.TakeDamage( new RustLegacy.DamageInfo( damage, RustLegacy.DamageType.Explosion, attacker, center ) );
		}
		foreach ( var a in Scene.GetAllComponents<Animal>().ToList() )
		{
			var damage = BodyDamage( center, a.WorldPosition );
			if ( damage > 0f ) a.TakeDamage( new RustLegacy.DamageInfo( damage, RustLegacy.DamageType.Explosion, attacker, center ) );
		}
	}

	float BodyDamage( Vector3 center, Vector3 feet )
	{
		var middle = feet + Vector3.Up * 38f;
		var share = 1f - center.Distance( middle ) / (_config.BlastMeters * Meter);
		if ( share <= 0f ) return 0f;
		var wall = Scene.Trace.Ray( center, middle ).WithoutTags( "trigger", "ragdoll", "player", "hostilebot", "animal" ).Run();
		return wall.Hit ? 0f : _config.PlayerDamage * share;
	}

	// ------------------------------------------------------------------ only rockets in the launcher

	bool IsLauncher( ItemStack s ) => !s.IsEmpty && IsItem( s, LauncherId );

	RoketAtarBag BagOf( RustPlayer p )
	{
		if ( !_bags.ContainsKey( p.SteamId ) ) _bags[p.SteamId] = new RoketAtarBag();
		return _bags[p.SteamId];
	}

	void LookAtBags()
	{
		foreach ( var p in Players )
			if ( p != null && !p.IsDead && p.Inventory != null ) LookAtBag( p, BagOf( p ) );
	}

	/// <summary>Counts what is loaded and what is carried.</summary>
	RoketAtarBag Look( RustPlayer p )
	{
		var now = new RoketAtarBag();
		for ( var i = 0; i < p.Inventory.SlotCount; i++ )
		{
			var s = p.Inventory.Get( i );
			if ( s.IsEmpty ) continue;
			var def = s.Definition;
			if ( def == null ) continue;
			if ( s.ItemId == _shell.ItemId ) { if ( IsItem( s, RocketId ) ) now.Rockets += s.Amount; else now.Shells += s.Amount; }
			else if ( IsItem( s, LauncherId ) ) now.InLauncher += s.Data;
			else if ( def.AmmoItem != null && def.AmmoItem.ItemId == _shell.ItemId ) now.InOther += s.Data;
		}
		return now;
	}

	/// <summary>The game loads any of the two into both guns: a round that went into the wrong gun is exchanged for the right one, or taken out.</summary>
	void LookAtBag( RustPlayer p, RoketAtarBag was )
	{
		var now = Look( p );
		if ( was.Known )
		{
			var launcher = now.InLauncher - was.InLauncher + was.LauncherShots;
			var other = now.InOther - was.InOther + was.OtherShots;
			var shells = now.Shells - was.Shells;
			var rockets = now.Rockets - was.Rockets;
			var changed = false;
			if ( launcher > 0 && shells < 0 && rockets >= 0 )
			{
				// shells in the launcher
				var n = Math.Min( launcher, -shells );
				if ( now.Rockets >= n ) TakeOut( p, true, n );
				else
				{
					Unload( p, true, n );
					Notify( p, T( p, "The RPG-7 only takes RPG Rockets", "RPG-7'ye sadece RPG roketi girer" ) );
				}
				Give( p, _shell.Title, n );
				changed = true;
			}
			else if ( launcher < 0 && shells > 0 && rockets <= 0 )
			{
				// unloaded, or a reload left halfway: the game gives a shell back
				var n = Math.Min( -launcher, shells );
				TakeOut( p, false, n );
				Give( p, RocketId, n );
				changed = true;
			}
			else if ( other > 0 && rockets < 0 && shells >= 0 )
			{
				// rockets in a shotgun
				var n = Math.Min( other, -rockets );
				if ( now.Shells >= n ) TakeOut( p, false, n ); else Unload( p, false, n );
				Give( p, RocketId, n );
				changed = true;
			}
			if ( changed ) now = Look( p );
		}
		now.Known = true;
		_bags[p.SteamId] = now;
	}

	/// <summary>Takes n rockets, or n plain shells, out of the inventory.</summary>
	void TakeOut( RustPlayer p, bool rockets, int n )
	{
		for ( var i = 0; i < p.Inventory.SlotCount && n > 0; i++ )
		{
			var s = p.Inventory.Get( i );
			if ( s.IsEmpty || s.ItemId != _shell.ItemId || IsItem( s, RocketId ) != rockets ) continue;
			var take = Math.Min( n, s.Amount );
			n -= take;
			p.Inventory.SetSlot( i, take >= s.Amount ? ItemStack.Empty : s.WithAmount( s.Amount - take ) );
		}
	}

	/// <summary>Takes n rounds out of the gun in hand.</summary>
	void Unload( RustPlayer p, bool launcher, int n )
	{
		for ( var i = 0; i < p.Inventory.SlotCount && n > 0; i++ )
		{
			var s = p.Inventory.Get( i );
			if ( s.IsEmpty || s.Data <= 0 || s.Definition == null || IsItem( s, LauncherId ) != launcher ) continue;
			if ( s.Definition.AmmoItem == null || s.Definition.AmmoItem.ItemId != _shell.ItemId ) continue;
			var take = Math.Min( n, s.Data );
			n -= take;
			p.Inventory.SetSlot( i, s.WithData( s.Data - take ) );
		}
	}

	string T( RustPlayer p, string english, string turkish )
	{
		if ( p == null ) return english;
		var lang = CallPlugin( "Dil", "lang", p.SteamId );
		return lang == "tr" ? turkish : english;
	}
}
