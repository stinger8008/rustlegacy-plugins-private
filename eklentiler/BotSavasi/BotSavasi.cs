// BotSavasi (bot battle): two teams of bots with random armor and guns shoot at each other, to film a fight.
// Admins, in chat:
//   /savas               5 v 5 where you look (100 m at most); they stand ready, then fight after 5 seconds
//   /savas 8             8 v 8 (1 to 15 a side)
//   /savas 5 20          5 v 5, the fight starts after 20 seconds (time to hide the HUD and place the camera)
//   /savas hazir [n]     they only stand ready; /savas basla [seconds] starts the fight
//   /savas dur           cease fire: they stop where they are; /savas basla goes on
//   /savas tekrar [sec]  the same place and size again, with new armor and guns
//   /savas temizle       removes the bots and the bags they dropped
//   /savas renk          team colors (red and blue vests) on or off, from the next battle
//   /savas mesafe 40     meters between the two teams, from the next battle
// /battle is the same command, with English words: ready, start, stop, again, clear, colors, distance.
// The teams stand left and right of the spot, seen from where you are: film from there and both are in the picture.
// Bots never shoot at players, and their stray bullets do not hurt players. No name above their heads.
// Hide the HUD for the shot: Home key (Options, "Hide UI"), or hideui in the console. It is the game's own; again: back.
// Goes with FreeCam (/freecam): the body left behind is not a target.
// Install: plugins/BotSavasi.cs, BotSavasi in enabled.txt. Settings: plugins/config/BotSavasi.json.
// Script engine rules: test objects with != null, no static fields that change, callbacks with one parameter at most.
using RustLegacy;

public class BotSavasiPick
{
	public string Item { get; set; } = "";
	/// <summary>Chance beside the others of its list; for armor, "" is bare.</summary>
	public float Weight { get; set; } = 1f;
}

public class BotSavasiConfig
{
	public int PerTeam { get; set; } = 5;
	/// <summary>Meters between the two teams.</summary>
	public float Distance { get; set; } = 35f;
	/// <summary>Meters between two bots of a team.</summary>
	public float Spacing { get; set; } = 4f;
	/// <summary>Seconds they stand ready before the fight.</summary>
	public float StartDelay { get; set; } = 5f;
	/// <summary>Health of a bot (a player has 100): more, and the fight lasts longer.</summary>
	public float Health { get; set; } = 150f;
	/// <summary>0 (poor shots) to 1 (deadly). Low: more shooting, fewer deaths.</summary>
	public float Accuracy { get; set; } = 0.3f;
	public int Ammo { get; set; } = 250;
	/// <summary>Red and blue vests, to tell the teams apart.</summary>
	public bool TeamColors { get; set; } = true;
	public string RedDye { get; set; } = "#6e1812";
	public string BlueDye { get; set; } = "#163a70";
	/// <summary>Zombies and mutants within this many meters of the battle are removed while it lasts (0: they stay).</summary>
	public float NoZombiesMeters { get; set; } = 90f;
	public List<BotSavasiPick> Guns { get; set; } = new List<BotSavasiPick>
	{
		new BotSavasiPick { Item = "M4", Weight = 3f },
		new BotSavasiPick { Item = "MP5A4", Weight = 3f },
		new BotSavasiPick { Item = "Bolt Action Rifle", Weight = 1f },
		new BotSavasiPick { Item = "Shotgun", Weight = 1f },
		new BotSavasiPick { Item = "P250", Weight = 1f },
		new BotSavasiPick { Item = "9mm Pistol", Weight = 1f },
	};
	/// <summary>Armor sets, drawn piece by piece: a leather vest can go with a kevlar helmet.</summary>
	public List<BotSavasiPick> Helmets { get; set; } = new List<BotSavasiPick>
	{
		new BotSavasiPick { Item = "Kevlar Helmet", Weight = 3f }, new BotSavasiPick { Item = "Leather Helmet", Weight = 3f },
		new BotSavasiPick { Item = "Cloth Helmet", Weight = 1f }, new BotSavasiPick { Item = "", Weight = 2f },
	};
	public List<BotSavasiPick> Vests { get; set; } = new List<BotSavasiPick>
	{
		new BotSavasiPick { Item = "Kevlar Vest", Weight = 3f }, new BotSavasiPick { Item = "Leather Vest", Weight = 3f },
		new BotSavasiPick { Item = "Cloth Vest", Weight = 1f },
	};
	public List<BotSavasiPick> Pants { get; set; } = new List<BotSavasiPick>
	{
		new BotSavasiPick { Item = "Kevlar Pants", Weight = 3f }, new BotSavasiPick { Item = "Leather Pants", Weight = 3f },
		new BotSavasiPick { Item = "Cloth Pants", Weight = 1f },
	};
	public List<BotSavasiPick> Boots { get; set; } = new List<BotSavasiPick>
	{
		new BotSavasiPick { Item = "Kevlar Boots", Weight = 3f }, new BotSavasiPick { Item = "Leather Boots", Weight = 3f },
		new BotSavasiPick { Item = "Cloth Boots", Weight = 1f },
	};
}

public class BotSavasi : RustPlugin
{
	const float Meter = 39.37f;
	const int MaxPerTeam = 15;

	BotSavasiConfig _config;
	readonly List<HostileBot> _red = new List<HostileBot>();
	readonly List<HostileBot> _blue = new List<HostileBot>();
	/// <summary>Bags our bots dropped, for /savas temizle.</summary>
	readonly List<LootSack> _bags = new List<LootSack>();
	/// <summary>Where our bots just fell, and when: the bag that falls there is theirs.</summary>
	readonly List<Vector3> _fellAt = new List<Vector3>();
	readonly List<float> _fellTime = new List<float>();
	Vector3 _center;
	float _yaw;
	int _size;
	bool _placed;
	bool _fighting;
	/// <summary>When the fight starts by itself; 0: it waits for /savas basla.</summary>
	float _startAt;
	string _by = "";

	public override string Description => "Bot battles to film: /savas";

	public override void OnLoaded()
	{
		_config = LoadConfig<BotSavasiConfig>();
		CheckItems( _config.Guns );
		CheckItems( _config.Helmets );
		CheckItems( _config.Vests );
		CheckItems( _config.Pants );
		CheckItems( _config.Boots );
		foreach ( var vest in _config.Vests )
		{
			if ( vest.Item == "" ) continue;
			DefineItem( new PluginItem { Id = VestId( "red", vest.Item ), Base = vest.Item, Title = "Red " + vest.Item, Tint = "#e04a3f", Dye = _config.RedDye } );
			DefineItem( new PluginItem { Id = VestId( "blue", vest.Item ), Base = vest.Item, Title = "Blue " + vest.Item, Tint = "#4a8ae0", Dye = _config.BlueDye } );
		}
		AddCommand( "savas", OnCommand, "Bot battle to film", true, "[count] [seconds] | hazir | basla | dur | tekrar | temizle | renk | mesafe" );
		AddCommand( "battle", OnCommand, "Bot battle to film", true, "[count] [seconds] | ready | start | stop | again | clear | colors | distance" );
		AddTile( new PluginTile { Label = "Bot battle", Command = "/savas", Icon = "swords", Category = "World", AdminOnly = true, Description = "5 v 5 where you look" } );
		Every( 0.5f, Tick );
	}

	public override void OnUnloaded() => Clear();

	/// <summary>Leaves out, with a line in the console, what this version of the game does not have.</summary>
	void CheckItems( List<BotSavasiPick> list )
	{
		for ( var i = list.Count - 1; i >= 0; i-- )
		{
			var name = list[i].Item;
			if ( name == "" || ItemDatabase.Find( name ) != null ) continue;
			Puts( $"no item called '{name}': left out" );
			list.RemoveAt( i );
		}
	}

	string VestId( string team, string item ) => "botsavasi_" + team + "_" + item.ToLowerInvariant().Replace( " ", "_" );

	// ---------- commands ----------

	void OnCommand( ChatCommand cmd )
	{
		var p = cmd.Player;
		var what = (cmd.Arg( 0 ) ?? "").ToLowerInvariant();
		if ( what == "temizle" || what == "sil" || what == "clear" )
		{
			var n = Alive( _red ) + Alive( _blue );
			Clear();
			Reply( p, T( p, $"Battle cleared ({n} bots were left).", $"Savaş temizlendi ({n} bot kalmıştı)." ) );
			return;
		}
		if ( what == "basla" || what == "başla" || what == "start" )
		{
			if ( Alive( _red ) + Alive( _blue ) == 0 ) { Reply( p, T( p, "No teams yet: /battle ready", "Henüz takım yok: /savas hazir" ) ); return; }
			StartIn( Number( cmd.Arg( 1 ), 0f, 0f, 600f ) );
			_by = p.SteamId;
			return;
		}
		if ( what == "dur" || what == "stop" )
		{
			_startAt = 0f;
			SetFighting( false );
			Reply( p, T( p, "Cease fire. /battle start goes on.", "Ateş kesildi. /savas basla devam ettirir." ) );
			return;
		}
		if ( what == "tekrar" || what == "again" )
		{
			if ( !_placed ) { Reply( p, T( p, "No battle to repeat yet: /battle", "Tekrarlanacak savaş yok: /savas" ) ); return; }
			Begin( p, _size, Number( cmd.Arg( 1 ), _config.StartDelay, 0f, 600f ) );
			return;
		}
		if ( what == "renk" || what == "colors" )
		{
			_config.TeamColors = !_config.TeamColors;
			SaveConfig( _config );
			Reply( p, _config.TeamColors ? T( p, "Team colors on, from the next battle.", "Takım renkleri açık (sonraki savaştan itibaren)." )
				: T( p, "Team colors off, from the next battle.", "Takım renkleri kapalı (sonraki savaştan itibaren)." ) );
			return;
		}
		if ( what == "mesafe" || what == "distance" )
		{
			_config.Distance = Number( cmd.Arg( 1 ), _config.Distance, 10f, 80f );
			SaveConfig( _config );
			Reply( p, T( p, $"Teams stand {_config.Distance:0} m apart, from the next battle.", $"Takımlar arası {_config.Distance:0} m (sonraki savaştan itibaren)." ) );
			return;
		}
		var ready = what == "hazir" || what == "hazır" || what == "ready";
		int count = 0;
		if ( !ready && what != "" && !int.TryParse( what, out count ) )
		{
			Reply( p, T( p, "/battle [count] [seconds], ready, start, stop, again, clear, colors, distance [m]",
				"/savas [kişi] [saniye], hazir, basla, dur, tekrar, temizle, renk, mesafe [m]" ) );
			return;
		}
		var size = (int)Number( ready ? cmd.Arg( 1 ) : what, _config.PerTeam, 1f, MaxPerTeam );
		var aim = Aim( p, 100f );
		if ( aim == null ) { Reply( p, T( p, "Look at the ground where the battle should be (100 m at most).", "Savaşın olacağı yere, zemine bak (en fazla 100 m)." ) ); return; }
		_center = aim.Point;
		_yaw = p.Controller.EyeAngles.yaw;
		_size = size;
		_placed = true;
		Begin( p, size, ready ? -1f : Number( cmd.Arg( 1 ), _config.StartDelay, 0f, 600f ) );
	}

	float Number( string text, float other, float min, float max )
	{
		int n = 0;
		if ( text == null || !int.TryParse( text, out n ) ) return Math.Clamp( other, min, max );
		return Math.Clamp( (float)n, min, max );
	}

	/// <summary>New teams at the spot. delay: seconds before the fight; negative: it waits for /savas basla.</summary>
	void Begin( RustPlayer p, int size, float delay )
	{
		Clear();
		_by = p.SteamId;
		// left and right of the spot, seen from the player
		PlaceTeam( _red, "red", size, _yaw + 90f );
		PlaceTeam( _blue, "blue", size, _yaw - 90f );
		if ( _red.Count == 0 || _blue.Count == 0 )
		{
			Clear();
			Reply( p, T( p, "Not enough flat, open ground there. Try another spot or /battle distance 20.", "Orada yeterince düz ve açık alan yok. Başka yer dene ya da /savas mesafe 20 yaz." ) );
			return;
		}
		ClearZombies();
		if ( delay >= 0f ) StartIn( delay );
		var sides = $"{_red.Count} v {_blue.Count}";
		if ( delay < 0f ) Reply( p, T( p, $"{sides} ready. /battle start begins the fight.", $"{sides} hazır. /savas basla ile başlar." ) );
		else Reply( p, T( p, $"{sides}: the fight starts in {delay:0} s. Home key: hide or show the HUD.", $"{sides}: savaş {delay:0} sn sonra başlıyor. Home tuşu HUD'u gizler/açar." ) );
	}

	// ---------- teams ----------

	void PlaceTeam( List<HostileBot> team, string side, int size, float direction )
	{
		var away = Rotation.FromYaw( direction ).Forward;
		var along = Rotation.FromYaw( direction + 90f ).Forward;
		var middle = _center + away * (_config.Distance * 0.5f * Meter);
		for ( var i = 0; i < size; i++ )
		{
			// a loose line, not a parade: a little forward or back each
			var want = middle + along * ((i - (size - 1) * 0.5f) * _config.Spacing * Meter) + away * (Game.Random.Float( -2f, 2f ) * Meter);
			var spot = FreeSpot( want, 1f );
			if ( !spot.HasValue ) spot = FreeSpot( want, 5f );
			if ( !spot.HasValue ) spot = FreeSpot( want, 10f );
			if ( !spot.HasValue ) continue;
			var name = "Savas " + side + " " + (i + 1);
			DefineBot( new PluginBot
			{
				Name = name, Base = "Survivor", Behavior = "passive", Team = "savas_" + side, HideName = true,
				Health = _config.Health, Accuracy = _config.Accuracy, Range = _config.Distance * 0.5f + 40f, Kit = RandomKit( side ),
			} );
			// facing the other team
			var bot = SpawnBot( name, spot.Value + Vector3.Up * 10f, direction + 180f );
			if ( bot == null ) continue;
			bot.DisplayName = (side == "red" ? "Red " : "Blue ") + (i + 1);
			team.Add( bot );
		}
	}

	Dictionary<string, int> RandomKit( string side )
	{
		var kit = new Dictionary<string, int>();
		var vest = Pick( _config.Vests );
		if ( vest != "" ) kit[_config.TeamColors ? VestId( side, vest ) : vest] = 1;
		var helmet = Pick( _config.Helmets );
		if ( helmet != "" ) kit[helmet] = 1;
		var pants = Pick( _config.Pants );
		if ( pants != "" ) kit[pants] = 1;
		var boots = Pick( _config.Boots );
		if ( boots != "" ) kit[boots] = 1;
		var gun = Pick( _config.Guns );
		if ( gun != "" )
		{
			kit[gun] = 1;
			var item = ItemDatabase.Find( gun );
			if ( item != null && item.AmmoItem != null ) kit[item.AmmoItem.Title] = Math.Max( 1, _config.Ammo );
		}
		return kit;
	}

	string Pick( List<BotSavasiPick> list )
	{
		var total = 0f;
		foreach ( var one in list ) total += Math.Max( 0f, one.Weight );
		if ( total <= 0f ) return "";
		var roll = Game.Random.Float( 0f, total );
		foreach ( var one in list )
		{
			roll -= Math.Max( 0f, one.Weight );
			if ( roll <= 0f && one.Weight > 0f ) return one.Item;
		}
		return list[list.Count - 1].Item;
	}

	bool Lives( HostileBot bot ) => bot != null && bot.IsValid && bot.Health > 0f;

	int Alive( List<HostileBot> team )
	{
		var n = 0;
		foreach ( var bot in team ) if ( Lives( bot ) ) n++;
		return n;
	}

	bool IsOurs( HostileBot bot ) => bot != null && (_red.Contains( bot ) || _blue.Contains( bot ));

	// ---------- the fight ----------

	void StartIn( float seconds )
	{
		if ( seconds <= 0f ) { _startAt = 0f; SetFighting( true ); }
		else _startAt = RealTime.Now + seconds;
	}

	void SetFighting( bool on )
	{
		_fighting = on;
		foreach ( var bot in _red ) SetFighting( bot, on );
		foreach ( var bot in _blue ) SetFighting( bot, on );
	}

	/// <summary>A fighter hunts the other team around the middle; a passive one stands where it is.</summary>
	void SetFighting( HostileBot bot, bool on )
	{
		if ( !Lives( bot ) ) return;
		bot.Home = on ? _center : bot.WorldPosition;
		if ( !on ) bot.HomeYaw = bot.WorldRotation.Yaw();
		bot.Behavior = on ? BotBehavior.Fighter : BotBehavior.Passive;
		// without this, a passive one keeps shooting at whoever it was fighting
		bot.HoldFire = !on;
	}

	void Tick()
	{
		if ( _red.Count == 0 && _blue.Count == 0 ) return;
		if ( _startAt > 0f && RealTime.Now >= _startAt ) { _startAt = 0f; SetFighting( true ); }
		ClearZombies();
		if ( !_fighting ) return;
		var red = Alive( _red );
		var blue = Alive( _blue );
		if ( red > 0 && blue > 0 ) return;
		// over: the winners stand where they are
		SetFighting( false );
		var p = FindPlayer( _by );
		if ( p == null ) return;
		var who = red > 0 ? T( p, $"Red won, {red} left.", $"Kırmızı kazandı, {red} kişi kaldı." )
			: blue > 0 ? T( p, $"Blue won, {blue} left.", $"Mavi kazandı, {blue} kişi kaldı." ) : T( p, "Nobody left.", "Kimse kalmadı." );
		Reply( p, who + " " + T( p, "/battle again or /battle clear", "/savas tekrar ya da /savas temizle" ) );
	}

	void ClearZombies()
	{
		if ( _config.NoZombiesMeters <= 0f || Scene == null ) return;
		foreach ( var animal in Scene.GetAllComponents<Animal>().ToList() )
		{
			if ( animal == null || !animal.IsValid || animal.IsDead || animal.Species == null || animal.Species.Kind == "animal" ) continue;
			if ( (animal.WorldPosition - _center).Length < _config.NoZombiesMeters * Meter ) animal.GameObject.Destroy();
		}
	}

	void Clear()
	{
		_startAt = 0f;
		_fighting = false;
		foreach ( var bot in _red ) if ( bot != null && bot.IsValid ) RemoveBot( bot );
		foreach ( var bot in _blue ) if ( bot != null && bot.IsValid ) RemoveBot( bot );
		_red.Clear();
		_blue.Clear();
		foreach ( var bag in _bags ) if ( bag != null && bag.IsValid ) bag.GameObject.Destroy();
		_bags.Clear();
		_fellAt.Clear();
		_fellTime.Clear();
	}

	// ---------- players are left alone ----------

	public override bool? CanBotTarget( HostileBot bot, RustPlayer player )
	{
		if ( IsOurs( bot ) ) return false;
		return null;
	}

	public override bool? CanTakeDamage( RustPlayer victim, RustLegacy.DamageInfo info )
	{
		if ( _red.Count == 0 && _blue.Count == 0 ) return null;
		if ( info.Attacker == null || !info.Attacker.IsValid ) return null;
		if ( IsOurs( info.Attacker.GetComponent<HostileBot>() ) ) return false;
		return null;
	}

	// ---------- their bags ----------

	public override void OnBotKilled( HostileBot bot, RustPlayer killer, RustLegacy.DamageInfo info )
	{
		if ( !IsOurs( bot ) ) return;
		_fellAt.Add( bot.WorldPosition );
		_fellTime.Add( RealTime.Now );
	}

	public override void OnLootBagSpawned( LootSack bag )
	{
		for ( var i = _fellAt.Count - 1; i >= 0; i-- )
		{
			if ( RealTime.Now - _fellTime[i] > 3f ) { _fellAt.RemoveAt( i ); _fellTime.RemoveAt( i ); continue; }
			if ( (bag.WorldPosition - _fellAt[i]).WithZ( 0f ).Length > Meter ) continue;
			_bags.Add( bag );
			_fellAt.RemoveAt( i );
			_fellTime.RemoveAt( i );
			return;
		}
	}

	/// <summary>English or Turkish, as the player chose with the Dil plugin (/lang).</summary>
	string T( RustPlayer p, string english, string turkish )
	{
		if ( p == null ) return english;
		var lang = CallPlugin( "Dil", "lang", p.SteamId );
		return lang == "tr" ? turkish : english;
	}
}
