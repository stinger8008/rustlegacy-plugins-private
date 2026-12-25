// Tabela (Sign): players craft a wooden sign, hang it on a wall or stand it on its posts, and write on it.
// - Two signs are crafted: Small Sign (1.2 m, 4 lines of 14 letters) and Wide Sign (2.4 m, 4 lines of 30 letters). Held in hand,
//   the sign's own ghost shows: a left click aimed at a wall hangs it there, aimed at the ground it stands on two posts (the wheel turns it).
// - E on a sign opens its menu: type the words, pick the line they go on, pick a color. Everyone nearby reads it. Each line is one
//   of the game's own text signs (SpawnSign), so nothing new runs on the players' PCs and nothing is needed from an addon but the models.
// - Its owner (or anyone, if the owner allows it) writes; its owner or an admin picks it up / removes it.
//   A sign breaks (SignHealth). Signs and their words come back after a restart (plugins/data/Tabela.json).
// Admin: /sign give (one of each), /sign remove (the sign you look at), /sign list. /tabela ver | sil | liste work too.
// Install: plugins/Tabela.cs ("Tabela" in enabled.txt) and the models of the apache addon (models/tabela).
// Settings: plugins/config/Tabela.json. Texts: English or Turkish for each player (Dil plugin, /lang).
using RustLegacy;

/// <summary>A kind of sign: an item, a recipe, its two models.</summary>
public class TabelaTuru
{
	/// <summary>Item id (stable: the world save keeps it).</summary>
	public string Id { get; set; } = "";
	public string Name { get; set; } = "";
	public string Description { get; set; } = "";
	/// <summary>Color of its icon frame and its name.</summary>
	public string Tint { get; set; } = "#d9a441";
	public Dictionary<string, int> Cost { get; set; } = new Dictionary<string, int>();
	public float CraftSeconds { get; set; } = 10f;
	public string WallModel { get; set; } = "";
	public string PostModel { get; set; } = "";
	/// <summary>Lines of words, letters a line, and the letters' height in centimeters.</summary>
	public int Lines { get; set; } = 4;
	public int Letters { get; set; } = 14;
	public float LetterCm { get; set; } = 14f;
	/// <summary>The writing area in inches (the model's board, inside its frame).</summary>
	public float CanvasWidth { get; set; } = 44f;
	public float CanvasHeight { get; set; } = 44f;
	/// <summary>Where the board is in the model, inches: its face forward of the origin (wall / posts), and its middle's height on posts.</summary>
	public float WallFace { get; set; } = 1.5f;
	public float PostFace { get; set; } = 0.75f;
	public float PostCenter { get; set; } = 60f;
}

public class TabelaRenk
{
	public string Name { get; set; } = "";
	public string Hex { get; set; } = "#ffffff";
}

public class TabelaConfig
{
	public List<TabelaTuru> Signs { get; set; } = new List<TabelaTuru>
	{
		new TabelaTuru { Id = "tabela_small", Name = "Small Sign", Tint = "#d9a441", Lines = 4, Letters = 14, LetterCm = 14f, CanvasWidth = 44f, CanvasHeight = 44f, PostCenter = 60f,
			Description = "A plank sign to write on. Hang it on a wall or stand it on the ground, then E: write.",
			WallModel = "models/tabela/sign_small_wall.vmdl", PostModel = "models/tabela/sign_small_post.vmdl",
			Cost = new Dictionary<string, int> { { "Wood", 150 } } },
		new TabelaTuru { Id = "tabela_wide", Name = "Wide Sign", Tint = "#e07b39", Lines = 4, Letters = 30, LetterCm = 14f, CanvasWidth = 92f, CanvasHeight = 44f, PostCenter = 60f,
			Description = "A wide plank sign to write on. Hang it on a wall or stand it on the ground, then E: write.",
			WallModel = "models/tabela/sign_wide_wall.vmdl", PostModel = "models/tabela/sign_wide_post.vmdl", CraftSeconds = 15f,
			Cost = new Dictionary<string, int> { { "Wood", 250 }, { "Metal Fragments", 25 } } },
	};
	/// <summary>Inventory icon: an https picture (i.imgur.com, raw.githubusercontent.com...) or an item's name. A local path does not work.</summary>
	public string Icon { get; set; } = "Wood Planks";
	/// <summary>The colors of the words; the first is a new sign's.</summary>
	public List<TabelaRenk> Colors { get; set; } = new List<TabelaRenk>
	{
		new TabelaRenk { Name = "White", Hex = "#ffffff" }, new TabelaRenk { Name = "Black", Hex = "#141414" },
		new TabelaRenk { Name = "Yellow", Hex = "#ffe14a" }, new TabelaRenk { Name = "Red", Hex = "#ff4a3d" },
		new TabelaRenk { Name = "Green", Hex = "#6ee05a" }, new TabelaRenk { Name = "Blue", Hex = "#5ab4ff" },
	};
	/// <summary>"text": outlined letters on the planks; "plate": on a dark plate.</summary>
	public string Style { get; set; } = "text";
	/// <summary>From how far the words show (meters).</summary>
	public float ViewMeters { get; set; } = 30f;
	/// <summary>How far a player opens a sign from (meters).</summary>
	public float ReachMeters { get; set; } = 4f;
	public int MaxSignsPerPlayer { get; set; } = 10;
	/// <summary>A sign's health: weapons, tools and explosives break it (0: unbreakable).</summary>
	public float SignHealth { get; set; } = 300f;
}

public class TabelaKaydi
{
	public string Id { get; set; } = "";
	public string Kind { get; set; } = "";
	public bool Wall { get; set; }
	public float X { get; set; }
	public float Y { get; set; }
	public float Z { get; set; }
	public float Yaw { get; set; }
	public string Owner { get; set; } = "";
	public string OwnerName { get; set; } = "";
	/// <summary>Anyone may write on it.</summary>
	public bool Open { get; set; }
	public float Health { get; set; }
	public List<string> Lines { get; set; } = new List<string>();
	public string Color { get; set; } = "";
}

public class TabelaData
{
	public int NextId { get; set; } = 1;
	public List<TabelaKaydi> Signs { get; set; } = new List<TabelaKaydi>();
}

/// <summary>What a player does: puts a sign down (the sign's ghost), or has the menu of one open.</summary>
public class TabelaOyuncu
{
	public string Placing = "";   // kind id of the sign being put down, "" when none
	public string Sign = "";      // the sign whose menu they opened
}

public class Tabela : RustPlugin
{
	const float Meter = 39.37f;
	const string Accent = "#d9a441";

	public override string Description => "Signs: craft one, hang it on a wall or stand it up, write on it for everyone to read.";

	TabelaConfig _config;
	TabelaData _data;
	bool _dirty;
	float _lastSave;
	readonly Dictionary<string, GameObject> _props = new Dictionary<string, GameObject>();
	/// <summary>Sign id → its lines of words (the game's text signs), "" lines left out.</summary>
	readonly Dictionary<string, List<GameObject>> _words = new Dictionary<string, List<GameObject>>();
	readonly Dictionary<string, TabelaOyuncu> _players = new Dictionary<string, TabelaOyuncu>();

	public override void OnLoaded()
	{
		_config = LoadConfig<TabelaConfig>();
		_data = LoadData<TabelaData>();
		if ( _config.Colors.Count == 0 ) _config.Colors.Add( new TabelaRenk { Name = "White", Hex = "#ffffff" } );

		foreach ( var k in _config.Signs )
		{
			if ( k == null || k.Id == "" ) continue;
			k.Lines = Math.Clamp( k.Lines, 1, 8 );
			k.Letters = Math.Clamp( k.Letters, 4, 60 );
			var item = new PluginItem { Id = k.Id, Base = "Wood Storage Box", Title = k.Name, Description = k.Description, Tint = k.Tint, UseLabel = "Write" };
			if ( k.PostModel != "" ) item.Model = k.PostModel;
			if ( IconOk( _config.Icon ) ) item.Icon = _config.Icon;
			DefineItem( item );
			var recipe = new PluginRecipe { Result = k.Id, Duration = k.CraftSeconds, Workbench = false, KnownByDefault = true };
			foreach ( var c in k.Cost ) recipe.Ingredients[c.Key] = c.Value;
			DefineRecipe( recipe );
		}

		AddCommand( "sign", OnTabela, "Sign: the menu of the sign you look at", false, "[give | remove | list]" );
		AddCommand( "tabela", OnTabela, "Tabela: baktığın tabelanın menüsü", false, "[ver | sil | liste]" );
		AddTile( new PluginTile { Label = "Signs", Command = "/tabela ver", Icon = "signpost", AdminOnly = true, Description = "One Small Sign and one Wide Sign" } );

		for ( var i = _data.Signs.Count - 1; i >= 0; i-- )
		{
			var s = _data.Signs[i];
			if ( KindOf( s ) == null ) { Puts( $"sign {s.Id}: no kind {s.Kind} in the config, left out" ); continue; }
			Spawn( s );
		}
		// the painting window of the earlier version: closed on every PC
		foreach ( var p in Players ) if ( p != null ) SendToClient( p, "open", null );
		Every( 0.25f, CheckHands );
		Every( 2f, Tick );
		Puts( $"{_data.Signs.Count} signs" );
	}

	public override void OnUnloaded()
	{
		Track();
		SaveData( _data );
		foreach ( var e in _words ) foreach ( var w in e.Value ) if ( w != null && w.IsValid() ) RemoveProp( w );
		foreach ( var e in _props ) if ( e.Value != null && e.Value.IsValid() ) RemoveProp( e.Value );
		_words.Clear();
		_props.Clear();
		foreach ( var p in Players ) if ( p != null ) StopPlacing( p );
	}

	public override void OnPlayerDisconnected( RustPlayer player ) => _players.Remove( player.SteamId );

	public override void OnPlayerConnected( RustPlayer player ) => SendToClient( player, "open", null );

	// ------------------------------------------------------------------ helpers

	bool IconOk( string icon )
	{
		if ( string.IsNullOrEmpty( icon ) ) return false;
		if ( icon.StartsWith( "https://" ) || ItemDatabase.Find( icon ) != null ) return true;
		Puts( $"icon not usable ({icon}): an https picture or an item name" );
		return false;
	}

	TabelaOyuncu State( RustPlayer p )
	{
		TabelaOyuncu s = null;
		if ( !_players.TryGetValue( p.SteamId, out s ) ) { s = new TabelaOyuncu(); _players[p.SteamId] = s; }
		return s;
	}

	RustPlayer Online( string steamId )
	{
		foreach ( var p in Players ) if ( p != null && p.SteamId == steamId ) return p;
		return null;
	}

	TabelaTuru KindOf( TabelaKaydi s )
	{
		foreach ( var k in _config.Signs ) if ( k != null && k.Id == s.Kind ) return k;
		return null;
	}

	TabelaTuru KindById( string id )
	{
		foreach ( var k in _config.Signs ) if ( k != null && k.Id == id ) return k;
		return null;
	}

	TabelaKaydi SignById( string id )
	{
		if ( id == "" ) return null;
		foreach ( var s in _data.Signs ) if ( s.Id == id ) return s;
		return null;
	}

	TabelaKaydi SignOfProp( GameObject go )
	{
		for ( var depth = 0; go != null && depth < 4; depth++ )
		{
			foreach ( var e in _props ) if ( e.Value == go ) return SignById( e.Key );
			go = go.Parent;
		}
		return null;
	}

	/// <summary>The sign the player looks at, within reach.</summary>
	TabelaKaydi Aimed( RustPlayer p )
	{
		var aim = Aim( p, _config.ReachMeters );
		return aim != null ? SignOfProp( aim.Target ) : null;
	}

	bool MayWrite( RustPlayer p, TabelaKaydi s ) => s.Open || s.Owner == p.SteamId || IsAdmin( p );

	bool Near( RustPlayer p, TabelaKaydi s ) => p.WorldPosition.Distance( new Vector3( s.X, s.Y, s.Z ) ) <= (_config.ReachMeters + 2f) * Meter;

	TabelaRenk ColorOf( TabelaKaydi s )
	{
		foreach ( var c in _config.Colors ) if ( c.Hex == s.Color ) return c;
		return _config.Colors[0];
	}

	/// <summary>Its lines, as many as the kind has.</summary>
	void Fit( TabelaKaydi s, TabelaTuru k )
	{
		if ( s.Lines == null ) s.Lines = new List<string>();
		while ( s.Lines.Count < k.Lines ) s.Lines.Add( "" );
		if ( s.Lines.Count > k.Lines ) s.Lines.RemoveRange( k.Lines, s.Lines.Count - k.Lines );
		for ( var i = 0; i < s.Lines.Count; i++ ) if ( s.Lines[i] == null ) s.Lines[i] = "";
	}

	string CostText( Dictionary<string, int> cost )
	{
		var text = "";
		foreach ( var c in cost ) text += (text == "" ? "" : ", ") + $"{c.Value:#,0} {c.Key}";
		return text;
	}

	// ------------------------------------------------------------------ the sign in the world

	/// <summary>The board of a sign: its middle and which way it faces, in world inches.</summary>
	void Frame( TabelaKaydi s, TabelaTuru k, out Vector3 center, out Vector3 fwd )
	{
		var a = s.Yaw * MathF.PI / 180f;
		fwd = new Vector3( MathF.Cos( a ), MathF.Sin( a ), 0f );
		var origin = new Vector3( s.X, s.Y, s.Z );
		center = s.Wall ? origin + fwd * k.WallFace : origin + fwd * k.PostFace + Vector3.Up * k.PostCenter;
	}

	void Spawn( TabelaKaydi s )
	{
		var k = KindOf( s );
		if ( k == null ) return;
		Fit( s, k );
		var prop = SpawnProp( s.Wall ? k.WallModel : k.PostModel, new Vector3( s.X, s.Y, s.Z ), s.Yaw, true );
		if ( prop == null ) { Puts( $"sign {s.Id} could not be placed" ); return; }
		SetPropUse( prop, "Write" );
		if ( _config.SignHealth > 0f ) SetPropHealth( prop, s.Health > 0f ? Math.Min( s.Health, _config.SignHealth ) : _config.SignHealth );
		_props[s.Id] = prop;
		_words[s.Id] = new List<GameObject>();
		Render( s );
	}

	void Remove( TabelaKaydi s )
	{
		Clear( s );
		_words.Remove( s.Id );
		GameObject prop = null;
		if ( _props.TryGetValue( s.Id, out prop ) && prop != null && prop.IsValid() ) RemoveProp( prop );
		_props.Remove( s.Id );
		_data.Signs.Remove( s );
		_dirty = true;
	}

	void Clear( TabelaKaydi s )
	{
		List<GameObject> words = null;
		if ( !_words.TryGetValue( s.Id, out words ) ) return;
		foreach ( var w in words ) if ( w != null && w.IsValid() ) RemoveProp( w );
		words.Clear();
	}

	/// <summary>One of the game's text signs for each line that has words, spaced evenly down the board, just in front of it.</summary>
	void Render( TabelaKaydi s )
	{
		var k = KindOf( s );
		if ( k == null || !_words.ContainsKey( s.Id ) ) return;
		Clear( s );
		Vector3 center, fwd;
		Frame( s, k, out center, out fwd );
		var color = ColorOf( s ).Hex;
		var step = k.CanvasHeight / k.Lines;
		for ( var i = 0; i < s.Lines.Count; i++ )
		{
			if ( s.Lines[i] == "" ) continue;
			var at = center + fwd * 0.3f + Vector3.Up * (k.CanvasHeight / 2f - step * (i + 0.5f));
			var sign = new PluginSign { Text = s.Lines[i], Color = color, Style = _config.Style, Place = "front", Size = k.LetterCm, Meters = _config.ViewMeters, Opacity = 0.85f };
			var w = SpawnSign( at, sign, s.Yaw );
			if ( w != null ) _words[s.Id].Add( w );
		}
	}

	// ------------------------------------------------------------------ E: the sign's menu

	public override void OnPropUse( RustPlayer player, GameObject prop )
	{
		var s = SignOfProp( prop );
		if ( s != null ) OpenMenu( player, s );
	}

	public override void OnDeployableUse( RustPlayer player, GameObject deployable )
	{
		var s = SignOfProp( deployable );
		if ( s != null ) OpenMenu( player, s );
	}

	void OpenMenu( RustPlayer p, TabelaKaydi s )
	{
		var st = State( p );
		st.Sign = s.Id;
		ShowMenu( p, Menu( p, s ) );
	}

	PluginMenu Menu( RustPlayer p, TabelaKaydi s )
	{
		var k = KindOf( s );
		Fit( s, k );
		var mine = s.Owner == p.SteamId;
		var may = MayWrite( p, s );
		var menu = new PluginMenu { Title = L( p, k.Name ), Icon = "signpost", Color = Accent, KeepOpen = true };
		if ( may )
		{
			menu.Text = L1( p, "Type the words, then press the line they go on ({0} letters at most).", k.Letters );
			menu.Input = L( p, "Words" );
			for ( var i = 0; i < k.Lines; i++ )
			{
				var now = s.Lines[i] == "" ? L( p, "empty" ) : s.Lines[i];
				menu.Buttons.Add( new PluginMenuButton { Group = L( p, "Write on line" ), Label = L1( p, "Line {0}", i + 1 ), Description = now, Icon = "edit", Color = Accent,
					Command = $"/tabela yaz {i + 1} {{input}}" } );
			}
			for ( var i = 0; i < k.Lines; i++ )
				menu.Buttons.Add( new PluginMenuButton { Group = L( p, "Erase a line" ), Label = (i + 1).ToString(), Disabled = s.Lines[i] == "", Command = $"/tabela temizle {i + 1}" } );
			menu.Buttons.Add( new PluginMenuButton { Group = L( p, "Erase a line" ), Label = L( p, "All" ), Icon = "delete_sweep", Command = "/tabela temizle hepsi" } );
			var now2 = ColorOf( s );
			for ( var i = 0; i < _config.Colors.Count; i++ )
				menu.Buttons.Add( new PluginMenuButton { Group = L( p, "Color" ), Label = $"<color={_config.Colors[i].Hex}>■</color> {L( p, _config.Colors[i].Name )}", Color = _config.Colors[i].Hex,
					Selected = _config.Colors[i] == now2, Command = $"/tabela renk {i + 1}" } );
		}
		else
		{
			menu.Text = L( p, "Only its owner writes on this sign." );
			foreach ( var line in s.Lines ) if ( line != "" ) menu.Buttons.Add( new PluginMenuButton { Group = L( p, "It reads" ), Label = line } );
		}
		if ( mine || IsAdmin( p ) )
		{
			menu.Buttons.Add( new PluginMenuButton { Group = L( p, "Sign" ), Label = s.Open ? L( p, "Anyone can write: On" ) : L( p, "Anyone can write: Off" ),
				Icon = s.Open ? "lock_open" : "lock", Command = "/tabela izin" } );
			menu.Buttons.Add( new PluginMenuButton { Group = L( p, "Sign" ), Label = L( p, "Pick up the sign" ), Icon = "move_down",
				Description = L( p, "The sign goes back to your inventory, its words are lost" ), Command = "/tabela topla" } );
		}
		if ( IsAdmin( p ) && !mine )
			menu.Buttons.Add( new PluginMenuButton { Group = L( p, "Admin" ), Label = L( p, "Remove the sign" ), Icon = "delete", Color = "#ff6a5a",
				Description = L1( p, "Put by {0}", s.OwnerName != "" ? s.OwnerName : s.Owner ), Command = "/tabela sil" } );
		menu.Footer = L( p, "Everyone nearby reads it." );
		return menu;
	}

	/// <summary>What a player typed, kept to what a sign shows: no markup, one line, so many letters.</summary>
	string Clean( string text, int letters )
	{
		var sb = new System.Text.StringBuilder();
		foreach ( var c in text )
		{
			if ( c == '<' || c == '>' || c == '{' || c == '}' || char.IsControl( c ) ) continue;
			sb.Append( c );
		}
		var t = sb.ToString().Trim();
		while ( t.Contains( "  " ) ) t = t.Replace( "  ", " " );
		return t.Length > letters ? t.Substring( 0, letters ).TrimEnd() : t;
	}

	void OnTabela( ChatCommand cmd )
	{
		var p = cmd.Player;
		var what = cmd.Args.Length > 0 ? cmd.Arg( 0 ).ToLowerInvariant() : "";
		if ( what == "give" ) what = "ver";
		else if ( what == "remove" ) what = "sil";
		else if ( what == "list" ) what = "liste";
		if ( what == "ver" )
		{
			if ( !IsAdmin( p ) ) { Reply( p, L( p, "Admins only." ) ); return; }
			foreach ( var k in _config.Signs ) if ( k != null && k.Id != "" ) Give( p, k.Id, 1 );
			Reply( p, L( p, "One of each sign given." ) );
			return;
		}
		if ( what == "liste" )
		{
			if ( !IsAdmin( p ) ) { Reply( p, L( p, "Admins only." ) ); return; }
			var text = L1( p, "{0} signs:", _data.Signs.Count );
			foreach ( var s in _data.Signs )
				text += $"\n#{s.Id} {s.Kind} {s.OwnerName}, {MapCell( new Vector3( s.X, s.Y, s.Z ) )}";
			Reply( p, text );
			return;
		}

		var st = State( p );
		var sign = SignById( st.Sign );
		if ( sign == null || !Near( p, sign ) ) sign = Aimed( p );
		if ( sign == null ) { CloseMenu( p ); Reply( p, L( p, "Look at a sign and use it with E." ) ); return; }
		st.Sign = sign.Id;
		var mine = sign.Owner == p.SteamId;
		var kind = KindOf( sign );
		Fit( sign, kind );

		if ( what == "sil" || what == "topla" )
		{
			if ( !mine && !IsAdmin( p ) ) { Notify( p, L( p, "This sign is not yours" ) ); return; }
			var id = sign.Kind;
			Remove( sign );
			CloseMenu( p );
			if ( what == "topla" ) { if ( Give( p, id, 1 ) > 0 ) Notify( p, L( p, "Your inventory is full: the sign could not be given" ) ); }
			else Notify( p, L( p, "Sign removed" ) );
			PlaySound( "plugin_wood_hit", p.WorldPosition );
			return;
		}
		if ( what == "" ) { OpenMenu( p, sign ); return; }
		if ( what == "izin" )
		{
			if ( mine || IsAdmin( p ) ) { sign.Open = !sign.Open; _dirty = true; }
		}
		else if ( !MayWrite( p, sign ) ) Notify( p, L( p, "Only its owner writes on this sign." ) );
		else if ( what == "yaz" || what == "write" )
		{
			var line = 0;
			if ( cmd.Args.Length < 3 || !int.TryParse( cmd.Arg( 1 ), out line ) || line < 1 || line > kind.Lines ) { ShowMenu( p, Menu( p, sign ) ); return; }
			var words = new List<string>();
			for ( var i = 2; i < cmd.Args.Length; i++ ) words.Add( cmd.Arg( i ) );
			var text = Clean( string.Join( " ", words ), kind.Letters );
			if ( text != "" && text != sign.Lines[line - 1] )
			{
				sign.Lines[line - 1] = text;
				_dirty = true;
				Render( sign );
				PlaySound( "plugin_paper", new Vector3( sign.X, sign.Y, sign.Z ) );
			}
		}
		else if ( what == "temizle" || what == "erase" )
		{
			var arg = cmd.Args.Length > 1 ? cmd.Arg( 1 ).ToLowerInvariant() : "";
			var line = 0;
			if ( arg == "hepsi" || arg == "all" ) for ( var i = 0; i < sign.Lines.Count; i++ ) sign.Lines[i] = "";
			else if ( int.TryParse( arg, out line ) && line >= 1 && line <= sign.Lines.Count ) sign.Lines[line - 1] = "";
			_dirty = true;
			Render( sign );
		}
		else if ( what == "renk" || what == "color" )
		{
			var n = 0;
			if ( cmd.Args.Length > 1 && int.TryParse( cmd.Arg( 1 ), out n ) && n >= 1 && n <= _config.Colors.Count && sign.Color != _config.Colors[n - 1].Hex )
			{
				sign.Color = _config.Colors[n - 1].Hex;
				_dirty = true;
				Render( sign );
			}
		}
		ShowMenu( p, Menu( p, sign ) );
	}

	// ------------------------------------------------------------------ placing (the plugin's own ghost)

	/// <summary>A sign in hand: the game would show the box's ghost, so it stays put away and the sign's own follows the view.
	/// Any other item taken in hand ends the ghost.</summary>
	public override bool? CanHoldItem( RustPlayer player, ItemDefinition item )
	{
		var st = State( player );
		TabelaTuru kind = null;
		if ( item != null ) foreach ( var k in _config.Signs ) if ( k != null && IsItem( item, k.Id ) ) kind = k;
		if ( kind == null )
		{
			if ( item != null && st.Placing != "" ) EndPlacing( player );
			return null;
		}
		if ( st.Placing != kind.Id )
		{
			st.Placing = kind.Id;
			StartPlacing( player, new PluginPlacing { Model = kind.PostModel, Label = L1( player, "{0}: aim at a wall to hang it, at the ground to stand it", L( player, kind.Name ) ),
				Color = "#33ff33", Reach = 5f, Upright = true } );
		}
		return false;
	}

	public override void OnPlaced( RustPlayer player, Vector3 position, float yaw, float pitch, float roll )
	{
		var st = State( player );
		if ( st.Placing == "" ) return;
		var k = KindById( st.Placing );
		if ( k == null || CountItem( player, k.Id ) <= 0 ) { EndPlacing( player ); return; }
		var count = 0;
		foreach ( var s in _data.Signs ) if ( s.Owner == player.SteamId ) count++;
		if ( _config.MaxSignsPerPlayer > 0 && count >= _config.MaxSignsPerPlayer && !IsAdmin( player ) )
		{ Notify( player, L1( player, "You can put {0} signs at most", _config.MaxSignsPerPlayer ) ); return; }

		var rec = new TabelaKaydi { Id = (_data.NextId++).ToString(), Kind = k.Id, Owner = player.SteamId, OwnerName = player.DisplayName, Health = _config.SignHealth };
		var aim = Aim( player, 5f );
		if ( aim != null && aim.Kind != "player" && aim.Kind != "bot" && aim.Kind != "animal" && aim.Kind != "vehicle" && MathF.Abs( aim.Normal.z ) < 0.5f && SignOfProp( aim.Target ) == null )
		{
			// a wall: flat on it, facing out
			var n = aim.Normal;
			rec.Wall = true;
			rec.Yaw = MathF.Atan2( n.y, n.x ) * 180f / MathF.PI;
			var at = aim.Point + n * 0.2f;
			rec.X = at.x; rec.Y = at.y; rec.Z = at.z;
		}
		else
		{
			if ( position.Distance( player.WorldPosition ) > 6f * Meter ) { Notify( player, L( player, "Too far" ) ); return; }
			rec.Wall = false;
			rec.Yaw = yaw;
			rec.X = position.x; rec.Y = position.y; rec.Z = position.z;
		}
		if ( CallPlugin( "ToolCupboard", "blocked", player.SteamId, ((int)rec.X).ToString(), ((int)rec.Y).ToString() ) == "yes" ) return;   // a Tool Cupboard protects this base
		_data.Signs.Add( rec );
		Spawn( rec );
		if ( !_props.ContainsKey( rec.Id ) )
		{
			_data.Signs.Remove( rec );
			Notify( player, L( player, "The sign could not be put down (see the console)" ) );
			return;
		}
		TakeItem( player, k.Id, 1 );
		_dirty = true;
		PlaySound( "plugin_hammer", new Vector3( rec.X, rec.Y, rec.Z ) );
		EndPlacing( player );
		Notify( player, new PluginNotice { Title = L( player, k.Name ), Text = L( player, "Use it with E to write on it" ), Icon = "brush", Color = Accent, Seconds = 4f } );
	}

	public override void OnPlacingKey( RustPlayer player, string key )
	{
		var st = State( player );
		if ( st.Placing == "" ) return;
		if ( key == "menu" || key == "remove" || key == "undo" ) { EndPlacing( player ); Notify( player, L( player, "Cancelled" ) ); }
	}

	void EndPlacing( RustPlayer p )
	{
		var st = State( p );
		st.Placing = "";
		StopPlacing( p );
	}

	/// <summary>The ghost of a sign lives while its slot is selected.</summary>
	void CheckHands()
	{
		if ( _players.Count == 0 ) return;
		List<string> keys = new List<string>( _players.Keys );
		foreach ( var id in keys )
		{
			var st = _players[id];
			if ( st.Placing == "" ) continue;
			var p = Online( id );
			if ( p == null ) { _players.Remove( id ); continue; }
			if ( p.IsDead || !SignInHand( p, st.Placing ) ) EndPlacing( p );
		}
	}

	bool SignInHand( RustPlayer p, string kind )
	{
		if ( CountItem( p, kind ) <= 0 ) return false;
		var slot = p.Inventory.ActiveBeltSlot;
		if ( slot < 0 ) return true;
		var stack = p.Inventory.Get( PlayerInventory.BeltStart + slot );
		return !stack.IsEmpty && IsItem( stack, kind );
	}

	// ------------------------------------------------------------------ timers

	void Tick()
	{
		Track();
		if ( _dirty && RealTime.Now - _lastSave > 5f ) { _dirty = false; _lastSave = RealTime.Now; SaveData( _data ); }
	}

	/// <summary>Signs broken down are gone for good; the others keep their health.</summary>
	void Track()
	{
		for ( var i = _data.Signs.Count - 1; i >= 0; i-- )
		{
			var s = _data.Signs[i];
			GameObject prop = null;
			if ( !_props.TryGetValue( s.Id, out prop ) ) continue;
			if ( prop == null || !prop.IsValid() ) { Remove( s ); continue; }
			if ( _config.SignHealth > 0f ) { var hp = PropHealth( prop ); if ( Math.Abs( hp - s.Health ) > 1f ) { s.Health = hp; _dirty = true; } }
		}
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
