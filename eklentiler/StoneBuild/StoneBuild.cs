// StoneBuild: a stone tier between wood and metal. Foundation, pillar, wall, doorway, window, ceiling, stairs and ramp in
// stone (own models, in the size of the game's pieces), and a Reinforced Metal Door.
// - Each piece is a real building piece: it takes the metal piece's grid, protection, decay and raid rules, with its own
//   model (models/stone of the "apache" addon) and its own health.
// - Icons: the game takes only an https picture (i.imgur.com, raw.githubusercontent.com...) or a game item's icon. A piece
//   whose Icon is not https shows its base's icon (Metal Wall...), tinted the colour of stone so it is told apart.
// - Health: walls, doorways, windows and the door fall to 3 Explosive Charges (600 each): 1500 (wood 1000 = 2, metal 2000 = 4).
//   Foundations, pillars and ceilings ignore explosions, as their wood and metal ones.
// - Craft: Stones, Wood Planks and Metal Fragments, between the wood and the metal piece; a workbench; learned from blueprints.
// - Blueprints drop from crates (loot tables below), zombies and mutants.
// - Now and then a zombie's sack also holds a ready stone piece or two (ZombiePieceChance, ZombiePieces).
// Admins: /stone gives one of each piece and the door, /stone bp one of each blueprint.
// Install: copy this file into the server's data folder, plugins/StoneBuild.cs. Settings: plugins/config/StoneBuild.json.
// Script engine rules: test objects with != null, no static fields that change, callbacks with one parameter at most.
using RustLegacy;

public class StonePieceConfig
{
	public string Id { get; set; } = "";
	/// <summary>The game's item it behaves like: "Metal Wall", "Metal Door"...</summary>
	public string Base { get; set; } = "";
	/// <summary>The game's blueprint item its blueprint copies ("Metal Wall BP"); empty: no blueprint, known by everyone.</summary>
	public string BaseBlueprint { get; set; } = "";
	public string Title { get; set; } = "";
	public string Description { get; set; } = "";
	/// <summary>Placed model: a model path of a mounted addon or a model package of sbox.game. Empty: the base's (doors must keep it).</summary>
	public string Model { get; set; } = "";
	/// <summary>Inventory icon: a file of a mounted addon ("ui/stone/stone_wall.png"), an https image or an item name. Empty: the base's.</summary>
	public string Icon { get; set; } = "";
	/// <summary>Color on the icon, the name and the model ("#rrggbb"); empty: none.</summary>
	public string Tint { get; set; } = "";
	/// <summary>Health once placed; 0: the base's.</summary>
	public float Health { get; set; } = 0f;
	/// <summary>What one costs to craft, item name: amount. Empty: it cannot be crafted.</summary>
	public Dictionary<string, int> Cost { get; set; } = new Dictionary<string, int>();
	public float CraftSeconds { get; set; } = 10f;
	/// <summary>How often its blueprint is picked among the others when a crate or a zombie drops one.</summary>
	public float BlueprintWeight { get; set; } = 1f;
	/// <summary>Other values changed from the base, by property name (as PluginItem.Stats).</summary>
	public Dictionary<string, float> Stats { get; set; } = new Dictionary<string, float>();
}

public class StoneDropConfig
{
	/// <summary>Id of one of the Pieces.</summary>
	public string Id { get; set; } = "";
	/// <summary>How often it is picked among the others.</summary>
	public float Weight { get; set; } = 1f;
	/// <summary>1 to Max of them at once.</summary>
	public int Max { get; set; } = 1;
}

public class StoneBuildConfig
{
	/// <summary>Version of the defaults this config was written with: an older one is replaced by the new pieces.</summary>
	public int Version { get; set; } = 0;
	/// <summary>Players know the recipes without a blueprint (true: blueprints are not needed and do not drop).</summary>
	public bool KnownByDefault { get; set; } = false;
	/// <summary>Crafting needs a workbench, as metal pieces.</summary>
	public bool Workbench { get; set; } = true;
	/// <summary>Chance that a crate roll of this loot table also holds one stone blueprint (0 to 1).</summary>
	public Dictionary<string, float> CrateBlueprintChance { get; set; } = new Dictionary<string, float>
	{
		{ "weaponspawnlist", 0.12f }, { "junkspawnlist", 0.04f }, { "ammospawnlist", 0.03f }, { "medicalspawnlist", 0.02f }, { "airdrop", 0.25f },
	};
	/// <summary>Chance that a zombie / a mutant killed by a player leaves a bag with one stone blueprint.</summary>
	public float ZombieBlueprintChance { get; set; } = 0.05f;
	public float MutantBlueprintChance { get; set; } = 0.10f;
	/// <summary>Chance that the loot sack of a zombie or a mutant also holds a ready stone piece (0 to 1; 0: never).</summary>
	public float ZombiePieceChance { get; set; } = 0.10f;
	/// <summary>The pieces it may hold, by id.</summary>
	public List<StoneDropConfig> ZombiePieces { get; set; } = new List<StoneDropConfig>
	{
		new StoneDropConfig { Id = "stone_wall", Weight = 30f, Max = 2 },
		new StoneDropConfig { Id = "stone_pillar", Weight = 25f, Max = 2 },
		new StoneDropConfig { Id = "stone_doorway", Weight = 12f },
		new StoneDropConfig { Id = "stone_window", Weight = 10f },
		new StoneDropConfig { Id = "stone_ceiling", Weight = 8f },
		new StoneDropConfig { Id = "stone_foundation", Weight = 6f },
		new StoneDropConfig { Id = "stone_stairs", Weight = 5f },
		new StoneDropConfig { Id = "stone_ramp", Weight = 4f },
	};
	/// <summary>Seconds the bag stays on the ground.</summary>
	public float BagSeconds { get; set; } = 300f;
	public List<StonePieceConfig> Pieces { get; set; } = new List<StonePieceConfig>();
}

public class StoneBuild : RustPlugin
{
	/// <summary>The colour of the stone pieces' icons and names (their icon is the metal piece's).</summary>
	const string StoneTint = "#cdb88c";

	/// <summary>Where the icons are: the game shows only https pictures, so "ui/stone/x.png" is read as this + "stone/x.png".</summary>
	const string IconUrl = "https://raw.githubusercontent.com/stinger8008/rustlegacy-icons/main/";

	/// <summary>The piece's icon as the game can show it (an https picture), else "": the base's icon.</summary>
	string WebIcon( StonePieceConfig piece )
	{
		if ( piece.Icon == null || piece.Icon == "" ) return "";
		if ( piece.Icon.StartsWith( "https://" ) ) return piece.Icon;
		if ( piece.Icon.StartsWith( "ui/" ) ) return IconUrl + piece.Icon.Substring( 3 );
		return "";
	}

	const int DefaultsVersion = 3;
	StoneBuildConfig _config;

	/// <summary>Per piece, k = the wood planks of its wood version (wall 4): 10k Stones + k/2 Wood Planks + 2k Metal Fragments.
	/// The wood wall costs 4 planks (40 wood), the metal one 4 Low Quality Metal (60 fragments, smelted): the stone one,
	/// 40 Stones, 2 planks and 8 fragments, sits between.</summary>
	Dictionary<string, int> Cost( int k )
	{
		return new Dictionary<string, int> { { "Stones", 10 * k }, { "Wood Planks", (k + 1) / 2 }, { "Metal Fragments", 2 * k } };
	}

	StonePieceConfig P( string id, string from, string title, string description, int k, float seconds, float weight )
	{
		return new StonePieceConfig { Id = id, Base = from, BaseBlueprint = from + " BP", Title = title, Description = description,
			Model = $"models/stone/{id}.vmdl", Icon = $"ui/stone/{id}.png", Health = 1500f, Cost = Cost( k ), CraftSeconds = seconds, BlueprintWeight = weight };
	}

	List<StonePieceConfig> Defaults()
	{
		return new List<StonePieceConfig>
		{
			P( "stone_foundation", "Metal Foundation", "Stone Foundation", "Stone blocks and a flagstone floor.", 8, 60f, 1f ),
			P( "stone_pillar", "Metal Pillar", "Stone Pillar", "A column of cut stone.", 2, 5f, 1f ),
			P( "stone_wall", "Metal Wall", "Stone Wall", "Rough stone laid in mortar. 3 Explosive Charges bring it down.", 4, 20f, 1.2f ),
			P( "stone_doorway", "Metal Doorway", "Stone Doorway", "A stone wall with a door frame. 3 Explosive Charges bring it down.", 4, 10f, 1f ),
			P( "stone_window", "Metal Window", "Stone Window", "A stone wall with a window. 3 Explosive Charges bring it down.", 4, 20f, 0.8f ),
			P( "stone_ceiling", "Metal Ceiling", "Stone Ceiling", "Flagstones laid over the pillars.", 6, 60f, 1f ),
			P( "stone_stairs", "Metal Stairs", "Stone Stairs", "Two flights of stone steps.", 5, 20f, 0.7f ),
			P( "stone_ramp", "Metal Ramp", "Stone Ramp", "A paved stone slope.", 5, 15f, 0.7f ),
			new StonePieceConfig { Id = "reinforced_metal_door", Base = "Metal Door", BaseBlueprint = "Metal Doorway BP", Title = "Reinforced Metal Door",
				Description = "Riveted steel plates over a metal door. 3 Explosive Charges open it.", Tint = "#7d8a99", Health = 1500f,
				Cost = new Dictionary<string, int> { { "Metal Fragments", 300 }, { "Low Quality Metal", 2 } }, CraftSeconds = 45f, BlueprintWeight = 0.5f },
		};
	}

	public override void OnLoaded()
	{
		_config = LoadConfig<StoneBuildConfig>();
		if ( _config.Version < DefaultsVersion || _config.Pieces.Count == 0 )
		{
			// a config of an earlier version (3 pieces, Stones only): the new pieces replace it, the other settings stay
			_config.Pieces = Defaults();
			_config.Version = DefaultsVersion;
			SaveConfig( _config );
			Puts( "config updated to the new stone pieces and costs" );
		}

		var defined = 0;
		foreach ( var piece in _config.Pieces )
		{
			if ( piece == null || piece.Id == "" ) continue;
			if ( ItemDatabase.Find( piece.Base ) == null ) { Puts( $"{piece.Id}: no item called {piece.Base} in this version of the game" ); continue; }
			var item = new PluginItem { Id = piece.Id, Base = piece.Base, Title = piece.Title, Description = piece.Description };
			if ( piece.Model != "" ) item.Model = piece.Model;
			item.Icon = WebIcon( piece ) != "" ? WebIcon( piece ) : piece.Base;   // the metal piece's icon, borrowed by its name
			if ( piece.Tint != "" ) { item.Tint = piece.Tint; item.PaintModel = true; }
			else if ( piece.Id.StartsWith( "stone_" ) && WebIcon( piece ) == "" ) item.Tint = StoneTint;   // a borrowed icon, told apart
			if ( piece.Health > 0f ) item.Stats["MaxHealth"] = piece.Health;
			foreach ( var stat in piece.Stats ) item.Stats[stat.Key] = stat.Value;
			DefineItem( item );
			if ( piece.Cost.Count > 0 )
			{
				var learned = Learned( piece );
				var recipe = new PluginRecipe { Result = piece.Id, Duration = piece.CraftSeconds, Workbench = _config.Workbench, KnownByDefault = !learned };
				foreach ( var cost in piece.Cost ) recipe.Ingredients[cost.Key] = cost.Value;
				DefineRecipe( recipe );
				if ( learned )
					DefineItem( new PluginItem { Id = piece.Id + "_bp", Base = piece.BaseBlueprint, Title = piece.Title + " BP",
						Description = $"Study it to learn how to craft the {piece.Title}.", Icon = WebIcon( piece ) != "" ? WebIcon( piece ) : piece.Base,
						Tint = piece.Tint != "" ? piece.Tint : piece.Id.StartsWith( "stone_" ) && WebIcon( piece ) == "" ? StoneTint : "", Teaches = piece.Id } );
			}
			defined++;
		}
		Puts( $"{defined} stone items defined" );
		AddCommand( "stone", OnStone, "Stone pieces, or /stone bp for their blueprints", true, "[bp] [amount]" );
	}

	/// <summary>Learned from a blueprint (else known by everyone).</summary>
	bool Learned( StonePieceConfig piece )
	{
		return !_config.KnownByDefault && piece.Cost.Count > 0 && piece.BaseBlueprint != "" && ItemDatabase.Find( piece.BaseBlueprint ) != null;
	}

	/// <summary>One blueprint, picked by BlueprintWeight; "" when there are none.</summary>
	string PickBlueprint()
	{
		var total = 0f;
		foreach ( var piece in _config.Pieces ) if ( piece != null && piece.Id != "" && Learned( piece ) ) total += Math.Max( 0f, piece.BlueprintWeight );
		if ( total <= 0f ) return "";
		var roll = Game.Random.Float( 0f, total );
		foreach ( var piece in _config.Pieces )
		{
			if ( piece == null || piece.Id == "" || !Learned( piece ) ) continue;
			roll -= Math.Max( 0f, piece.BlueprintWeight );
			if ( roll <= 0f ) return piece.Id + "_bp";
		}
		return "";
	}

	// ---------- stone on stone ----------

	/// <summary>The stone building pieces: the game takes them for metal ones (their base), so without this a metal wall would
	/// go on a stone foundation and a stone wall on a metal one.</summary>
	readonly string[] _stoneIds = { "stone_foundation", "stone_pillar", "stone_wall", "stone_doorway", "stone_window", "stone_ceiling", "stone_stairs", "stone_ramp", "stone_garage" };
	readonly string[] _metalTitles = { "Metal Foundation", "Metal Pillar", "Metal Wall", "Metal Doorway", "Metal Window", "Metal Ceiling", "Metal Stairs", "Metal Ramp", "Metal Garage Wall" };

	bool IsStone( GameObject go )
	{
		if ( go == null ) return false;
		foreach ( var id in _stoneIds ) if ( IsItem( go, id ) ) return true;
		return false;
	}

	bool IsStoneItem( ItemDefinition item )
	{
		foreach ( var id in _stoneIds ) if ( IsItem( item, id ) ) return true;
		return false;
	}

	/// <summary>A metal piece looked at: a building piece of the game that is not wood and not stone.</summary>
	bool IsMetalPiece( GameObject go )
	{
		if ( go == null || IsStone( go ) || go.Components.Get<StructurePiece>() == null ) return false;
		return !go.Name.ToLowerInvariant().Contains( "wood" );
	}

	public override bool? CanBuild( RustPlayer player, ItemDefinition item, Vector3 position )
	{
		if ( item == null ) return null;
		var stone = IsStoneItem( item );
		var metal = false;
		if ( !stone ) foreach ( var title in _metalTitles ) if ( item.Title == title ) metal = true;
		if ( !stone && !metal ) return null;
		// what it goes on: the piece looked at, else the nearest piece under the spot
		var on = Aimed( player, 8f );
		if ( on != null && on.Components.Get<StructurePiece>() == null && on.Root != null ) on = on.Root;
		if ( on == null || on.Components.Get<StructurePiece>() == null ) on = PieceNear( position );
		if ( on == null ) return null;
		if ( stone && IsMetalPiece( on ) ) { Notify( player, L( player, "Stone pieces go only on stone" ), "\uf05e", 3f ); return false; }
		if ( metal && IsStone( on ) ) { Notify( player, L( player, "Only stone pieces go on stone" ), "\uf05e", 3f ); return false; }
		return null;
	}

	/// <summary>The building piece nearest to a spot, within 120 units; null: none.</summary>
	GameObject PieceNear( Vector3 at )
	{
		GameObject best = null;
		var bestDistance = 120f;
		foreach ( var piece in Scene.GetAllComponents<StructurePiece>() )
		{
			if ( piece == null ) continue;
			var distance = piece.GameObject.WorldPosition.Distance( at );
			if ( distance < bestDistance ) { best = piece.GameObject; bestDistance = distance; }
		}
		return best;
	}

	public override void OnLootSpawned( string table, Vector3 position, List<LootDrop> drops )
	{
		if ( drops == null ) return;
		if ( table == "ailootlist" ) AddZombiePiece( drops );
		if ( _config.KnownByDefault || !_config.CrateBlueprintChance.ContainsKey( table ) ) return;
		if ( Game.Random.Float( 0f, 1f ) >= _config.CrateBlueprintChance[table] ) return;
		var bp = PickBlueprint();
		if ( bp != "" ) drops.Add( new LootDrop { Item = bp, Amount = 1 } );
	}

	/// <summary>Now and then, a ready stone piece in a zombie's sack, picked by Weight. A sack another plugin emptied
	/// (a zombie the BTR killed) stays empty.</summary>
	void AddZombiePiece( List<LootDrop> drops )
	{
		if ( drops.Count == 0 || Game.Random.Float( 0f, 1f ) >= _config.ZombiePieceChance ) return;
		var total = 0f;
		foreach ( var d in _config.ZombiePieces ) if ( CanDrop( d ) ) total += d.Weight;
		if ( total <= 0f ) return;
		var roll = Game.Random.Float( 0f, total );
		foreach ( var d in _config.ZombiePieces )
		{
			if ( !CanDrop( d ) ) continue;
			roll -= d.Weight;
			if ( roll > 0f ) continue;
			drops.Add( new LootDrop { Item = d.Id, Amount = Game.Random.Int( 1, Math.Max( 1, d.Max ) ) } );
			return;
		}
	}

	/// <summary>One of the Pieces, with a weight.</summary>
	bool CanDrop( StoneDropConfig d )
	{
		if ( d == null || d.Weight <= 0f ) return false;
		foreach ( var piece in _config.Pieces ) if ( piece != null && piece.Id != "" && piece.Id == d.Id ) return true;
		return false;
	}

	public override void OnAnimalKilled( string kind, string species, Vector3 position, RustPlayer killer, RustLegacy.DamageInfo info )
	{
		if ( killer == null || _config.KnownByDefault ) return;
		var chance = kind == "zombie" ? _config.ZombieBlueprintChance : kind == "mutant" ? _config.MutantBlueprintChance : 0f;
		if ( chance <= 0f || Game.Random.Float( 0f, 1f ) >= chance ) return;
		var bp = PickBlueprint();
		if ( bp == "" ) return;
		var bag = SpawnLootBag( position + Vector3.Up * 10f, "Blueprint", "", Math.Max( 30f, _config.BagSeconds ), 1 );
		if ( bag != null ) Give( bag, bp, 1 );
	}

	void OnStone( ChatCommand cmd )
	{
		var p = cmd.Player;
		if ( p.IsDead ) { Reply( p, L( p, "Respawn first." ) ); return; }
		var bps = cmd.Args.Length > 0 && cmd.Arg( 0 ) == "bp";
		var amount = 1;
		var at = bps ? 1 : 0;
		if ( cmd.Args.Length > at && !int.TryParse( cmd.Arg( at ), out amount ) ) amount = 1;
		foreach ( var piece in _config.Pieces )
		{
			if ( piece == null || piece.Id == "" ) continue;
			if ( !bps ) Give( p, piece.Id, amount );
			else if ( Learned( piece ) ) Give( p, piece.Id + "_bp", 1 );
		}
		Reply( p, bps ? L( p, "Stone blueprints: one of each." ) : L1( p, "Stone pieces: {0} of each.", amount ) );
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
