// Give: an item menu like the admin menu's. /give opens it (also a "Give" button in the inventory screen and Server plugin
// key 2, J by default): items sorted by category, a search box, one click gives a stack. /give <item> [amount] gives directly.
// Admins only by default: set AdminOnly to false in plugins/config/Give.json for a creative server (see also Creative.cs).
// Install: copy this file into the server's data folder, plugins/Give.cs.
// Script engine rules: test objects with != null, no static fields that change, callbacks with one parameter at most.
using RustLegacy;

public class GiveConfig
{
	/// <summary>Only admins (and the host of a lobby) may give themselves items.</summary>
	public bool AdminOnly { get; set; } = true;
	/// <summary>Largest amount one /give can ask for.</summary>
	public int MaxAmount { get; set; } = 1000;
}

public class Give : RustPlugin
{
	GiveConfig _config;

	public override void OnLoaded()
	{
		_config = LoadConfig<GiveConfig>();
		AddCommand( "give", OnGive, "Item menu, or give an item directly", _config.AdminOnly, "[item] [amount]" );
		AddTile( new PluginTile { Label = "Give items", Command = "/give", Icon = "redeem", Category = "World", AdminOnly = _config.AdminOnly } );
		foreach ( var p in Players ) ShowButton( p );
	}

	public override void OnPlayerConnected( RustPlayer player ) => ShowButton( player );

	void ShowButton( RustPlayer p )
	{
		if ( !_config.AdminOnly || IsAdmin( p ) ) SetButton( p, "menu", L( p, "Give" ), "/give", 2 );
	}

	/// <summary>One window per category (and "All", and "Custom" for the plugins' own items), an icon per item: a click runs
	/// "/give Item amount" with the amount of the form. Built on each /give, so items a plugin defines later show up by themselves.</summary>
	PluginMenu BuildMenu( RustPlayer p, string shown )
	{
		var menu = new PluginMenu { Title = L( p, "Give items" ), Icon = "redeem", Color = "#ccff00", Wide = true, Grid = true, Search = true, KeepOpen = true };
		menu.Fields.Add( new PluginMenuField { Id = "amount", Label = L( p, "Amount" ), Type = "choice", Value = "Stack", Options = new List<string> { "1", "10", "100", "Stack" } } );
		// name typed after /give -> item: the game's items by Title, then every plugin item (StoneBuild, Garage, AracMasasi...
		// and their blueprints) by its own name; ItemDatabase.Items holds only the game's
		var byName = new Dictionary<string, ItemDefinition>();
		var custom = new List<string>();
		foreach ( var item in ItemDatabase.Items )
			if ( item != null && !string.IsNullOrEmpty( item.Title ) && !item.IsTransient && !byName.ContainsKey( item.Title ) ) byName[item.Title] = item;
		foreach ( var item in ItemVariants.All )
		{
			if ( item == null || item.IsTransient ) continue;
			var name = item.DisplayTitle;
			if ( string.IsNullOrEmpty( name ) || byName.ContainsKey( name ) ) continue;
			byName[name] = item;
			custom.Add( name );
		}
		// plain loops: sorting with LINQ lambdas is fragile in the script engine
		var names = new List<string>( byName.Keys );
		names.Sort();
		custom.Sort();
		var categories = new List<string>();
		foreach ( var name in names ) if ( !categories.Contains( byName[name].CategoryName ) ) categories.Add( byName[name].CategoryName );
		categories.Sort();
		menu.Tabs.Add( new PluginMenuButton { Label = L( p, "All" ), Icon = "apps", Command = "/give menu", Selected = shown == "" } );
		if ( custom.Count > 0 )
		{
			menu.Tabs.Add( new PluginMenuButton { Label = L( p, "Custom" ), Icon = "extension", Command = "/give menu custom", Selected = shown == "custom" } );
			if ( shown == "custom" ) foreach ( var name in custom ) AddButton( menu, byName[name], name, "Custom" );
		}
		foreach ( var category in categories )
		{
			menu.Tabs.Add( new PluginMenuButton { Label = category, Command = $"/give menu {category}", Selected = shown == category.ToLowerInvariant() } );
			if ( shown != "" && shown != category.ToLowerInvariant() ) continue;
			foreach ( var name in names ) if ( byName[name].CategoryName == category ) AddButton( menu, byName[name], name, category );
		}
		return menu;
	}

	void AddButton( PluginMenu menu, ItemDefinition item, string name, string group )
	{
		var stack = item.MaxStack;
		// a plugin item's own icon (ui/stone/..., or its base's); the game's items by title
		var icon = item.VariantId > 0 && !string.IsNullOrEmpty( item.IconPath ) ? item.IconPath : item.Title;
		menu.Buttons.Add( new PluginMenuButton { Label = name, Note = stack > 1 ? $"x{stack}" : "", Item = icon, Group = group, Command = $"/give {name} {{amount}}" } );
	}

	void OnGive( ChatCommand cmd )
	{
		var p = cmd.Player;
		if ( cmd.Args.Length == 0 || cmd.Arg( 0 ) == "menu" )
		{
			var shown = new List<string>( cmd.Args );
			if ( shown.Count > 0 ) shown.RemoveAt( 0 );
			ShowMenu( p, BuildMenu( p, string.Join( " ", shown ).ToLowerInvariant() ) );
			return;
		}
		if ( p.IsDead ) { Reply( p, L( p, "Respawn first." ) ); return; }
		// the last word is the amount when it is a number: item names have spaces ("Large Wood Storage")
		var amount = 1;
		var words = new List<string>( cmd.Args );
		string last = words[words.Count - 1];
		int n = 0;
		var stacked = words.Count > 1 && last == "Stack";
		if ( words.Count > 1 && (stacked || int.TryParse( last, out n )) ) { amount = n; words.RemoveAt( words.Count - 1 ); }
		var name = string.Join( " ", words );
		var item = ItemVariants.Find( name );   // a plugin's item first
		if ( item == null ) item = ItemDatabase.Find( name );
		if ( item != null && item.IsTransient && !IsAdmin( p ) ) item = null;   // the admins' own (Uber, Invisible), which the menu leaves out
		if ( item == null ) { Reply( p, L1( p, "No item called <b>{0}</b>. /give opens the list.", name ) ); return; }
		if ( stacked ) amount = item.MaxStack;
		amount = Math.Clamp( amount, 1, _config.MaxAmount );
		amount -= Give( p, item.DisplayTitle, amount );
		if ( amount <= 0 ) { Notify( p, L( p, "Your inventory is full" ) ); return; }
		p.NotifyInventoryGain( $"{amount} x {item.DisplayTitle}" );
		Puts( $"{p.DisplayName} ({p.SteamId}) gave themselves {amount} x {item.DisplayTitle}" );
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
