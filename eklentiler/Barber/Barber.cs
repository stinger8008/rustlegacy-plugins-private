// Barber: a barber's window. /barber opens it: the player picks a hair style and a beard, each in a colour, and sees them
// on their own character in 3D before saving. Saved, everyone sees them; they come back after death and after a reconnect.
// A helmet hides the hair (and a closed one the beard), they come back when it is off.
// Models: the "Rust Legacy Apache" Workshop addon (models/barber/...), made from the Fallout 4 hair packs for Garry's Mod.
// Hair and beard are worn with AttachModel on the head bone: they follow every move of the head, like clothes.
// Admin: /barber ayar puts the player's saved hair and beard on sliders (forward, left, up in cm, size) in third person,
// live; Save keeps the numbers in config/Barber.json "Fits". _araclar/barber_uygula.py in the addon folder then bakes
// them into the models (recompile and publish after).
// Install: copy this file into the server's data folder, plugins/Barber.cs. Settings: plugins/config/Barber.json.
// Script engine rules: test objects with != null, no static fields that change, callbacks with one parameter at most.
using RustLegacy;

public class BarberStyle
{
	/// <summary>Short name of the model file: models/barber/hair/{Id}_{colour}.vmdl.</summary>
	public string Id { get; set; } = "";
	public string Name { get; set; } = "";
}

public class BarberColor
{
	public string Id { get; set; } = "";
	public string Name { get; set; } = "";
	/// <summary>Only for the window's swatch: the colour itself is in the model's material.</summary>
	public string Hex { get; set; } = "#ffffff";
}

public class BarberConfig
{
	/// <summary>Only admins may open the window.</summary>
	public bool AdminOnly { get; set; } = false;
	/// <summary>Where the models sit, in centimetres from the head bone (forward, left, up). The models are made for
	/// 3, 0, -156.5: change these three only if hair floats or sinks in game (/barber fit does it for you).</summary>
	public float ForwardCm { get; set; } = 3f;
	public float LeftCm { get; set; } = 0f;
	public float UpCm { get; set; } = -156.5f;
	/// <summary>"hair/uzun" → how it sits, set in game by /barber ayar. Baked into the models by _araclar/barber_uygula.py.</summary>
	public Dictionary<string, BarberFit> Fits { get; set; } = new Dictionary<string, BarberFit>();
	/// <summary>A worn item whose name contains one of these hides the hair.</summary>
	public List<string> HideHairWith { get; set; } = new List<string> { "Helmet" };
	/// <summary>A worn item whose name contains one of these hides the beard.</summary>
	public List<string> HideBeardWith { get; set; } = new List<string> { "Kevlar Helmet", "Rad Suit Helmet" };
	public List<BarberStyle> Hair { get; set; } = new List<BarberStyle>
	{
		S( "kazitma", "Buzz Cut" ), S( "klasik", "Classic Short" ), S( "yandan", "Side Part" ), S( "geriye", "Slicked Back" ),
		S( "daginik", "Messy" ), S( "kivircik", "Curly" ), S( "kakul", "Bangs" ), S( "mohikan", "Mohawk" ),
		S( "topuz", "Bun" ), S( "uzun", "Long" ),
	};
	public List<BarberStyle> Beard { get; set; } = new List<BarberStyle>
	{
		S( "kirli", "Stubble" ), S( "gur", "Full Beard" ), S( "cene", "Chin Beard" ), S( "favori", "Sideburns" ),
		S( "keci", "Goatee" ), S( "sivri", "Pointed Beard" ), S( "ince", "Thin Line" ), S( "nal", "Horseshoe Mustache" ),
		S( "halka", "Circle Beard" ), S( "biyik", "Mustache" ),
	};
	public List<BarberColor> Colors { get; set; } = new List<BarberColor>
	{
		C( "siyah", "Black", "#1e1b19" ), C( "koyu", "Dark Brown", "#3d2b1f" ), C( "kahve", "Brown", "#6b4a2f" ),
		C( "kumral", "Light Brown", "#9c7a52" ), C( "sari", "Blonde", "#dcbc7e" ), C( "kizil", "Red", "#a9472a" ),
		C( "gri", "Gray", "#9c9c9c" ), C( "beyaz", "White", "#ece8e0" ), C( "mavi", "Blue", "#2f62c0" ), C( "pembe", "Pink", "#d86aa8" ),
	};

	static BarberStyle S( string id, string name ) => new BarberStyle { Id = id, Name = name };
	static BarberColor C( string id, string name, string hex ) => new BarberColor { Id = id, Name = name, Hex = hex };
}

/// <summary>What one player wears: style ids ("" for none) and colour ids.</summary>
/// <summary>How a style sits, on top of its model: centimetres from the head bone and a size (1 = as made).</summary>
public class BarberFit
{
	public float ForwardCm { get; set; } = 0f;
	public float LeftCm { get; set; } = 0f;
	public float UpCm { get; set; } = 0f;
	public float Scale { get; set; } = 1f;
}

/// <summary>An admin fitting a style in game: the part on the sliders and the numbers not saved yet.</summary>
public class BarberTune
{
	public string Part { get; set; } = "hair";
	public BarberLook Look { get; set; } = new BarberLook();
	public Dictionary<string, BarberFit> Fits { get; set; } = new Dictionary<string, BarberFit>();
}

public class BarberLook
{
	public string Hair { get; set; } = "";
	public string HairColor { get; set; } = "koyu";
	public string Beard { get; set; } = "";
	public string BeardColor { get; set; } = "koyu";
}

public class BarberData
{
	/// <summary>SteamID → saved look.</summary>
	public Dictionary<string, BarberLook> Looks { get; set; } = new Dictionary<string, BarberLook>();
}

/// <summary>An open window: the look being tried, and its tab.</summary>
public class BarberDraft
{
	public BarberLook Look { get; set; } = new BarberLook();
	public string Tab { get; set; } = "hair";
}

public class Barber : RustPlugin
{
	const string Accent = "#c9a06a";
	const string None = "None";

	public override string Description => "Barber: pick a hair style and a beard, colour them, see them in 3D. /barber";

	BarberConfig _config;
	BarberData _data;
	readonly Dictionary<string, BarberDraft> _drafts = new Dictionary<string, BarberDraft>();
	/// <summary>SteamID → the hair / beard prop on their head now.</summary>
	readonly Dictionary<string, int> _hair = new Dictionary<string, int>();
	readonly Dictionary<string, int> _beard = new Dictionary<string, int>();
	/// <summary>SteamID → what is on their head now, "hair|beard", to see when it must change.</summary>
	readonly Dictionary<string, string> _shown = new Dictionary<string, string>();
	/// <summary>SteamIDs of those /barber 3p put in third person.</summary>
	readonly HashSet<string> _third = new HashSet<string>();
	/// <summary>SteamID → their fitting, and the two props on their head meanwhile.</summary>
	readonly Dictionary<string, BarberTune> _tune = new Dictionary<string, BarberTune>();
	readonly Dictionary<string, GameObject> _tuneHair = new Dictionary<string, GameObject>();
	readonly Dictionary<string, GameObject> _tuneBeard = new Dictionary<string, GameObject>();

	public override void OnLoaded()
	{
		_config = LoadConfig<BarberConfig>();
		_data = LoadData<BarberData>();
		AddCommand( "barber", OnBarber, "Barber: hair and beard", _config.AdminOnly );
		foreach ( var p in Players ) Refresh( p );
		// a helmet put on or taken off, a death, a respawn: every second and a half the heads are checked
		Every( 1.5f, RefreshAll );
	}

	public override void OnUnloaded()
	{
		foreach ( var p in Players ) { Strip( p ); TuneProps( p, false ); if ( _third.Contains( p.SteamId ) ) SetThirdPerson( p, false ); }
	}

	public override void OnPlayerReady( RustPlayer player ) => Refresh( player );
	public override void OnPlayerRespawned( RustPlayer player ) => Refresh( player );
	public override void OnPlayerDeath( RustPlayer player, RustLegacy.DamageInfo info ) { Strip( player ); EndTune( player ); }
	const string HeadBone = "RustPlayer_Head1";

	public override void OnPlayerDisconnected( RustPlayer player )
	{
		Strip( player );
		_third.Remove( player.SteamId );
		_drafts.Remove( player.SteamId );
		TuneProps( player, false );
		_tune.Remove( player.SteamId );
	}

	// ------------------------------------------------------------------ on the head

	/// <summary>On the head: one model a style, coloured in game.</summary>
	string Model( string kind, string style ) => $"models/barber/{kind}/{style}.vmdl";
	/// <summary>In the window: a bust wearing the style, in its colour.</summary>
	string Bust( string kind, string style, string color ) => style == "" ? "models/barber/preview/bust.vmdl" : $"models/barber/preview/{kind}_{style}_{color}.vmdl";
	string Hex( string color ) => ColorOf( color ) != null ? ColorOf( color ).Hex : "#ffffff";

	BarberLook LookOf( RustPlayer p ) => _data.Looks.ContainsKey( p.SteamId ) ? _data.Looks[p.SteamId] : null;

	bool Wears( RustPlayer p, List<string> words )
	{
		if ( words == null || words.Count == 0 || p.Inventory == null ) return false;
		for ( var i = PlayerInventory.ArmorStart; i < p.Inventory.Slots.Count; i++ )
		{
			var worn = p.Inventory.Get( i ).Definition;
			if ( worn == null ) continue;
			foreach ( var w in words ) if ( w != "" && worn.DisplayTitle.Contains( w ) ) return true;
		}
		return false;
	}

	void RefreshAll()
	{
		foreach ( var p in Players ) Refresh( p );
	}

	/// <summary>Puts on their head what they saved, minus what a helmet hides; nothing changes if it is there already.</summary>
	void Refresh( RustPlayer p )
	{
		if ( p == null || _tune.ContainsKey( p.SteamId ) ) return;
		var look = LookOf( p );
		var hair = "";
		var beard = "";
		if ( look != null && !p.IsDead )
		{
			if ( look.Hair != "" && !Wears( p, _config.HideHairWith ) ) hair = $"{look.Hair} {look.HairColor}";
			if ( look.Beard != "" && !Wears( p, _config.HideBeardWith ) ) beard = $"{look.Beard} {look.BeardColor}";
		}
		var key = $"{hair}|{beard}";
		if ( _shown.ContainsKey( p.SteamId ) && _shown[p.SteamId] == key ) return;
		Strip( p );
		var ok = true;
		if ( hair != "" ) { var h = Wear( p, Model( "hair", look.Hair ), Hex( look.HairColor ) ); if ( h != 0 ) _hair[p.SteamId] = h; else ok = false; }
		if ( beard != "" ) { var b = Wear( p, Model( "beard", look.Beard ), Hex( look.BeardColor ) ); if ( b != 0 ) _beard[p.SteamId] = b; else ok = false; }
		if ( !ok ) { Strip( p ); return; }   // the body is not there yet: tried again in a second and a half
		_shown[p.SteamId] = key;
	}

	/// <summary>The model on the head bone, in its colour; 0 if the game refused it.</summary>
	int Wear( RustPlayer p, string model, string hex ) => AttachModel( p, model, "", hex, HeadBone, false );

	void Strip( RustPlayer p )
	{
		if ( p == null ) return;
		var id = p.SteamId;
		if ( _hair.ContainsKey( id ) ) { DetachModel( p, _hair[id] ); _hair.Remove( id ); }
		if ( _beard.ContainsKey( id ) ) { DetachModel( p, _beard[id] ); _beard.Remove( id ); }
		_shown.Remove( id );
	}

	// ------------------------------------------------------------------ the window

	void OnBarber( ChatCommand cmd )
	{
		var p = cmd.Player;
		var what = cmd.Arg( 0 );
		if ( what == "try" ) Try( p, cmd.Args );
		else if ( what == "tab" ) { Draft( p ).Tab = cmd.Arg( 1 ) == "beard" ? "beard" : "hair"; Page( p ); }
		else if ( what == "save" ) Save( p );
		else if ( what == "reset" ) { _drafts.Remove( p.SteamId ); Page( p ); }
		else if ( what == "close" ) { _drafts.Remove( p.SteamId ); CloseMenu( p ); }
		else if ( what == "fit" ) Reply( p, "Hair and beard follow the head bone now: nothing to fit." );
		else if ( what == "ayar" || what == "tune" ) Tune( p, cmd.Args );
		else if ( what == "3p" || what == "kamera" ) View( p );
		else { _drafts.Remove( p.SteamId ); Page( p ); }
	}

	BarberDraft Draft( RustPlayer p )
	{
		if ( _drafts.ContainsKey( p.SteamId ) ) return _drafts[p.SteamId];
		var draft = new BarberDraft();
		var saved = LookOf( p );
		if ( saved != null ) draft.Look = new BarberLook { Hair = saved.Hair, HairColor = saved.HairColor, Beard = saved.Beard, BeardColor = saved.BeardColor };
		if ( ColorOf( draft.Look.HairColor ) == null ) draft.Look.HairColor = _config.Colors.Count > 0 ? _config.Colors[0].Id : "";
		if ( ColorOf( draft.Look.BeardColor ) == null ) draft.Look.BeardColor = draft.Look.HairColor;
		_drafts[p.SteamId] = draft;
		return draft;
	}

	BarberStyle StyleOf( List<BarberStyle> list, string idOrName )
	{
		foreach ( var s in list ) if ( s.Id == idOrName || s.Name == idOrName ) return s;
		return null;
	}

	/// <summary>A style by the name the window showed this player (in their language).</summary>
	BarberStyle StyleShown( RustPlayer p, List<BarberStyle> list, string name )
	{
		foreach ( var s in list ) if ( L( p, s.Name ) == name ) return s;
		return StyleOf( list, name );
	}

	BarberColor ColorShown( RustPlayer p, string name )
	{
		foreach ( var c in _config.Colors ) if ( L( p, c.Name ) == name ) return c;
		return ColorOf( name );
	}

	BarberColor ColorOf( string idOrName )
	{
		foreach ( var c in _config.Colors ) if ( c.Id == idOrName || c.Name == idOrName ) return c;
		return null;
	}

	/// <summary>The clothes they wear, without what covers the head: the preview shows the hair.</summary>
	List<string> Clothes( RustPlayer p )
	{
		var list = new List<string>();
		if ( p.Inventory == null ) return list;
		for ( var i = PlayerInventory.ArmorStart; i < p.Inventory.Slots.Count; i++ )
		{
			var worn = p.Inventory.Get( i ).Definition;
			if ( worn != null && !worn.DisplayTitle.Contains( "Helmet" ) ) list.Add( worn.DisplayTitle );
		}
		return list;
	}

	/// <summary>A bust in 3D wearing one style: the 3D window shows one model, the tab's.</summary>
	PluginPreview Preview( RustPlayer p, string model ) => new PluginPreview { Body = "None", Model = model, Scale = 1f };

	PluginPreview Shown( RustPlayer p, BarberDraft d )
	{
		var l = d.Look;
		if ( d.Tab == "beard" ) return Preview( p, l.Beard != "" ? Bust( "beard", l.Beard, l.BeardColor ) : Bust( "hair", l.Hair, l.HairColor ) );
		return Preview( p, l.Hair != "" ? Bust( "hair", l.Hair, l.HairColor ) : Bust( "beard", l.Beard, l.BeardColor ) );
	}

	void Page( RustPlayer p )
	{
		var d = Draft( p );
		var beard = d.Tab == "beard";
		var styles = beard ? _config.Beard : _config.Hair;
		var style = beard ? d.Look.Beard : d.Look.Hair;
		var color = beard ? d.Look.BeardColor : d.Look.HairColor;
		var kind = beard ? "beard" : "hair";
		var menu = new PluginMenu { Title = L( p, "Barber" ), Icon = "content_cut", Color = Accent, KeepOpen = true, Wide = true,
			Text = beard ? L( p, "Pick your beard and its colour. The preview shows the beard; saved, it sits on your head with your hair." )
				: L( p, "Pick your hair and its colour, see it in 3D on the right. Like it? <b>Save</b>." ) };
		menu.Tabs.Add( new PluginMenuButton { Label = L( p, "Hair" ), Icon = "face", Command = "/barber tab hair", Selected = !beard } );
		menu.Tabs.Add( new PluginMenuButton { Label = L( p, "Beard" ), Icon = "mood", Command = "/barber tab beard", Selected = beard } );
		menu.Preview = Shown( p, d );
		menu.Changed = $"/barber try {kind} {{style}} | {{color}}";

		var names = new List<string> { L( p, None ) };
		var pictures = new List<PluginPreview> { Preview( p, Bust( kind, "", color ) ) };
		var current = L( p, None );
		foreach ( var s in styles )
		{
			names.Add( L( p, s.Name ) );
			pictures.Add( Preview( p, Bust( kind, s.Id, color ) ) );
			if ( s.Id == style ) current = L( p, s.Name );
		}
		menu.Fields.Add( new PluginMenuField { Id = "style", Label = beard ? L( p, "Beard" ) : L( p, "Hair" ), Type = "choice", Options = names, Pictures = pictures, Value = current } );

		var colors = new List<string>();
		var swatches = new List<PluginPreview>();
		var colorName = "";
		foreach ( var c in _config.Colors )
		{
			colors.Add( L( p, c.Name ) );
			if ( style != "" ) swatches.Add( Preview( p, Bust( kind, style, c.Id ) ) );
			if ( c.Id == color ) colorName = L( p, c.Name );
		}
		var field = new PluginMenuField { Id = "color", Label = L( p, "Colour" ), Type = "choice", Options = colors, Value = colorName };
		if ( style != "" ) field.Pictures = swatches;
		menu.Fields.Add( field );

		menu.Buttons.Add( new PluginMenuButton { Bottom = true, Label = L( p, "Save" ), Icon = "check", Color = Accent, Command = "/barber save" } );
		menu.Buttons.Add( new PluginMenuButton { Bottom = true, Label = L( p, "Start over" ), Icon = "undo", Command = "/barber reset" } );
		menu.Buttons.Add( new PluginMenuButton { Bottom = true, Label = L( p, "Third person" ), Icon = "videocam", Command = "/barber 3p" } );
		menu.Buttons.Add( new PluginMenuButton { Bottom = true, Label = L( p, "Close" ), Icon = "close", Command = "/barber close" } );
		menu.Footer = L( p, "A helmet hides the hair; it comes back when the helmet is off." );
		ShowMenu( p, menu );
	}

	/// <summary>"/barber try hair Classic Short | Dark Brown": the window's fields changed; names can hold spaces.</summary>
	void Try( RustPlayer p, string[] args )
	{
		if ( args.Length < 2 ) return;
		var d = Draft( p );
		var beard = args[1] == "beard";
		var rest = "";
		for ( var i = 2; i < args.Length; i++ ) rest += (rest == "" ? "" : " ") + args[i];
		rest = rest.Replace( "\"", "" );
		var cut = rest.IndexOf( "|" );
		var styleName = (cut < 0 ? rest : rest.Substring( 0, cut )).Trim();
		var colorName = cut < 0 ? "" : rest.Substring( cut + 1 ).Trim();
		var styles = beard ? _config.Beard : _config.Hair;
		var oldStyle = beard ? d.Look.Beard : d.Look.Hair;
		var style = styleName == L( p, None ) || styleName == None ? "" : (StyleShown( p, styles, styleName ) != null ? StyleShown( p, styles, styleName ).Id : oldStyle);
		var c = ColorShown( p, colorName );
		if ( beard ) { d.Look.Beard = style; if ( c != null ) d.Look.BeardColor = c.Id; }
		else { d.Look.Hair = style; if ( c != null ) d.Look.HairColor = c.Id; }
		d.Tab = beard ? "beard" : "hair";
		// picking a style or none changes which colour pictures the window shows: build it again; a colour only moves the preview
		if ( (oldStyle == "") != (style == "") || oldStyle != style ) Page( p );
		else UpdatePreview( p, Shown( p, d ) );
	}

	void Save( RustPlayer p )
	{
		var d = Draft( p );
		_data.Looks[p.SteamId] = new BarberLook { Hair = d.Look.Hair, HairColor = d.Look.HairColor, Beard = d.Look.Beard, BeardColor = d.Look.BeardColor };
		SaveData( _data );
		_shown.Remove( p.SteamId );
		Refresh( p );
		_drafts.Remove( p.SteamId );
		CloseMenu( p );
		var hair = StyleOf( _config.Hair, d.Look.Hair );
		var beard = StyleOf( _config.Beard, d.Look.Beard );
		Notify( p, L2( p, "Hair: {0}, beard: {1}", L( p, hair != null ? hair.Name : None ), L( p, beard != null ? beard.Name : None ) ), "\uf0c4", 4f );
	}

	/// <summary>/barber 3p: third person on and off, to look at the hair and beard on their own head.</summary>
	void View( RustPlayer p )
	{
		var on = !_third.Contains( p.SteamId );
		if ( on ) _third.Add( p.SteamId ); else _third.Remove( p.SteamId );
		SetThirdPerson( p, on );
		Reply( p, on ? L( p, "Third person on. <b>/barber 3p</b> again turns it off." ) : L( p, "Back to first person." ) );
	}

	// ------------------------------------------------------------------ admins

	/// <summary>/barber fit [forward left up]: centimetres from the head bone, for every head.</summary>
	void Fit( RustPlayer p, string[] args )
	{
		if ( !IsAdmin( p ) ) { Reply( p, L( p, "Admins only." ) ); return; }
		if ( args.Length >= 4 )
		{
			var f = 0f;
			var l = 0f;
			var u = 0f;
			if ( !float.TryParse( args[1], out f ) || !float.TryParse( args[2], out l ) || !float.TryParse( args[3], out u ) )
			{
				Reply( p, L( p, "Use: /barber fit <forward> <left> <up> (centimetres, example: /barber fit 3 0 -156.5)" ) );
				return;
			}
			_config.ForwardCm = f; _config.LeftCm = l; _config.UpCm = u;
			SaveConfig( _config );
			foreach ( var other in Players ) { Strip( other ); Refresh( other ); }
		}
		Reply( p, L3( p, "Hair and beard sit: forward {0} cm, left {1} cm, up {2} cm. Default: 3 0 -156.5", _config.ForwardCm, _config.LeftCm, _config.UpCm ) );
	}

	// ------------------------------------------------------------------ fitting in game (admins)

	BarberFit FitOf( BarberTune t, string key )
	{
		if ( !t.Fits.ContainsKey( key ) )
		{
			var saved = _config.Fits.ContainsKey( key ) ? _config.Fits[key] : new BarberFit();
			t.Fits[key] = new BarberFit { ForwardCm = saved.ForwardCm, LeftCm = saved.LeftCm, UpCm = saved.UpCm, Scale = saved.Scale };
		}
		return t.Fits[key];
	}

	string KeyOf( BarberTune t ) => t.Part == "beard" ? $"beard/{t.Look.Beard}" : $"hair/{t.Look.Hair}";

	/// <summary>/barber ayar [set | save | reset | exit]</summary>
	void Tune( RustPlayer p, string[] args )
	{
		if ( !IsAdmin( p ) ) { Reply( p, L( p, "Admins only." ) ); return; }
		var what = args.Length > 1 ? args[1] : "";
		var id = p.SteamId;
		if ( what == "exit" ) { EndTune( p ); CloseMenu( p ); return; }
		if ( !_tune.ContainsKey( id ) )
		{
			var look = LookOf( p );
			if ( look == null || (look.Hair == "" && look.Beard == "") ) { Reply( p, L( p, "Save a hair or a beard with /barber first, then fit it with /barber ayar." ) ); return; }
			_tune[id] = new BarberTune { Part = look.Hair != "" ? "hair" : "beard",
				Look = new BarberLook { Hair = look.Hair, HairColor = look.HairColor, Beard = look.Beard, BeardColor = look.BeardColor } };
			Strip( p );
			SetThirdPerson( p, true );
			_third.Add( id );
		}
		var t = _tune[id];
		if ( what == "set" ) TuneSet( p, t, args );
		else if ( what == "save" )
		{
			foreach ( var k in t.Fits.Keys ) _config.Fits[k] = t.Fits[k];
			SaveConfig( _config );
			Reply( p, L( p, "Saved in config/Barber.json. To put it into the models: run _araclar/barber_uygula.py, then recompile models/barber and publish." ) );
		}
		else if ( what == "reset" ) { var f = FitOf( t, KeyOf( t ) ); f.ForwardCm = 0f; f.LeftCm = 0f; f.UpCm = 0f; f.Scale = 1f; }
		TuneProps( p, true );
		TunePage( p, t );
	}

	/// <summary>"/barber ayar set Beard | 0.5 | 0 | -1.2 | 103": the window's fields changed.</summary>
	void TuneSet( RustPlayer p, BarberTune t, string[] args )
	{
		var rest = "";
		for ( var i = 2; i < args.Length; i++ ) rest += (rest == "" ? "" : " ") + args[i];
		var parts = rest.Replace( "\"", "" ).Split( '|' );
		if ( parts.Length < 5 ) return;
		var part = parts[0].Trim() == L( p, "Beard" ) || parts[0].Trim() == "Beard" ? "beard" : "hair";
		if ( part == "beard" && t.Look.Beard == "" ) part = "hair";
		if ( part == "hair" && t.Look.Hair == "" ) part = "beard";
		if ( part != t.Part ) { t.Part = part; return; }   // the sliders now show the other part's numbers
		var f = FitOf( t, KeyOf( t ) );
		f.ForwardCm = Num( parts[1], f.ForwardCm );
		f.LeftCm = Num( parts[2], f.LeftCm );
		f.UpCm = Num( parts[3], f.UpCm );
		f.Scale = Num( parts[4], f.Scale * 100f ) / 100f;
	}

	void TunePage( RustPlayer p, BarberTune t )
	{
		var f = FitOf( t, KeyOf( t ) );
		var style = t.Part == "beard" ? StyleOf( _config.Beard, t.Look.Beard ) : StyleOf( _config.Hair, t.Look.Hair );
		var menu = new PluginMenu { Title = L( p, "Barber: fitting" ), Icon = "tune", Color = Accent, KeepOpen = true, Opacity = 0.85f,
			Text = L1( p, "Fitting <b>{0}</b> on your head. Look straight ahead and stand still: the sliders move it live.", style != null ? L( p, style.Name ) : "" ) };
		var partNames = new List<string>();
		if ( t.Look.Hair != "" ) partNames.Add( L( p, "Hair" ) );
		if ( t.Look.Beard != "" ) partNames.Add( L( p, "Beard" ) );
		menu.Fields.Add( new PluginMenuField { Id = "part", Label = L( p, "Part" ), Type = "choice", Options = partNames, Value = t.Part == "beard" ? L( p, "Beard" ) : L( p, "Hair" ) } );
		menu.Fields.Add( new PluginMenuField { Id = "f", Label = L( p, "Forward (cm, - back)" ), Type = "slider", Min = -8, Max = 8, Step = 0.1f, Value = Fmt( f.ForwardCm ) } );
		menu.Fields.Add( new PluginMenuField { Id = "u", Label = L( p, "Up (cm, - down)" ), Type = "slider", Min = -8, Max = 8, Step = 0.1f, Value = Fmt( f.UpCm ) } );
		menu.Fields.Add( new PluginMenuField { Id = "l", Label = L( p, "Left (cm, - right)" ), Type = "slider", Min = -4, Max = 4, Step = 0.1f, Value = Fmt( f.LeftCm ) } );
		menu.Fields.Add( new PluginMenuField { Id = "s", Label = L( p, "Size (%)" ), Type = "slider", Min = 80, Max = 125, Step = 1, Value = Fmt( f.Scale * 100f ) } );
		menu.Changed = "/barber ayar set {part} | {f} | {l} | {u} | {s}";
		menu.Buttons.Add( new PluginMenuButton { Bottom = true, Label = L( p, "Save" ), Icon = "check", Color = Accent, Command = "/barber ayar save" } );
		menu.Buttons.Add( new PluginMenuButton { Bottom = true, Label = L( p, "Reset this one" ), Icon = "undo", Command = "/barber ayar reset" } );
		menu.Buttons.Add( new PluginMenuButton { Bottom = true, Label = L( p, "Exit" ), Icon = "close", Command = "/barber ayar exit" } );
		menu.Footer = L( p, "Numbers are added to the model as it is now. Save keeps them; they reach every player once baked into the models." );
		ShowMenu( p, menu );
	}

	/// <summary>The fitting's two props, hung on the head with the numbers on the sliders; off with on = false.</summary>
	void TuneProps( RustPlayer p, bool on )
	{
		var id = p.SteamId;
		if ( _tuneHair.ContainsKey( id ) ) { if ( _tuneHair[id] != null && _tuneHair[id].IsValid ) RemoveProp( _tuneHair[id] ); _tuneHair.Remove( id ); }
		if ( _tuneBeard.ContainsKey( id ) ) { if ( _tuneBeard[id] != null && _tuneBeard[id].IsValid ) RemoveProp( _tuneBeard[id] ); _tuneBeard.Remove( id ); }
		if ( !on || !_tune.ContainsKey( id ) ) return;
		var t = _tune[id];
		if ( t.Look.Hair != "" ) { var h = TuneProp( p, "hair", t.Look.Hair, t.Look.HairColor, FitOf( t, $"hair/{t.Look.Hair}" ) ); if ( h != null ) _tuneHair[id] = h; }
		if ( t.Look.Beard != "" ) { var b = TuneProp( p, "beard", t.Look.Beard, t.Look.BeardColor, FitOf( t, $"beard/{t.Look.Beard}" ) ); if ( b != null ) _tuneBeard[id] = b; }
	}

	GameObject TuneProp( RustPlayer p, string kind, string style, string color, BarberFit f )
	{
		var prop = SpawnProp( $"models/barber/ayar/{kind}_{style}.vmdl", p.WorldPosition, 0f, false );
		if ( prop == null ) return null;
		SetPropLook( prop, Hex( color ), f.Scale );
		AttachProp( prop, p, "head", new Vector3( f.ForwardCm, f.LeftCm, f.UpCm ) );
		return prop;
	}

	void EndTune( RustPlayer p )
	{
		if ( p == null || !_tune.ContainsKey( p.SteamId ) ) return;
		TuneProps( p, false );
		_tune.Remove( p.SteamId );
		if ( _third.Contains( p.SteamId ) ) { _third.Remove( p.SteamId ); SetThirdPerson( p, false ); }
		_shown.Remove( p.SteamId );
		Refresh( p );
	}

	/// <summary>A slider's value, with a point or a comma, whatever the server's language; the old value if unreadable.</summary>
	float Num( string text, float old )
	{
		var t = text.Trim().Replace( ',', '.' );
		if ( t == "" ) return old;
		var neg = t.StartsWith( "-" );
		if ( neg || t.StartsWith( "+" ) ) t = t.Substring( 1 );
		var whole = 0f;
		var frac = 0f;
		var scale = 0.1f;
		var dot = false;
		foreach ( var c in t )
		{
			if ( c == '.' ) { if ( dot ) return old; dot = true; continue; }
			if ( c < '0' || c > '9' ) return old;
			if ( !dot ) whole = whole * 10f + (c - '0');
			else { frac += (c - '0') * scale; scale *= 0.1f; }
		}
		var v = whole + frac;
		return neg ? -v : v;
	}

	/// <summary>A number with a point and one decimal, whatever the server's language.</summary>
	string Fmt( float v )
	{
		var tenths = (int)Math.Round( Math.Abs( v ) * 10f );
		return (v < 0f && tenths != 0 ? "-" : "") + (tenths / 10) + "." + (tenths % 10);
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
