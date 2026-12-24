// Dil (Language): every custom plugin of this server talks English or Turkish, as each player picks.
// /lang (or /dil) opens a menu with flags: Türkçe or English, kept for each player (plugins/data/Dil.json). The same menu has a
// vote, one per player and changeable, for the next language of the server (VoteLanguages in plugins/config/Dil.json);
// admins see the counts there and with /lang votes. /lang tr and /lang en switch at once. Flags: rustlegacy-icons/flags.
// A player who never picked gets Default (plugins/config/Dil.json, "en"), and a small question the first time they join.
// The game itself tells only its own languages (en, fr, de, es, it, pt, ru), never Turkish: so the game's language cannot
// pick Turkish by itself.
// The Turkish texts of all the plugins are in one table below (English text -> Turkish). A missing line stays English.
// Plugins/config/Dil.json "Turkish" adds or changes lines without touching this file.
// Other plugins ask: CallPlugin( "Dil", "t", steamId, english ) -> the text in that player's language;
// CallPlugin( "Dil", "lang", steamId ) -> "tr" or "en". Without this plugin they stay in English.
// Install: plugins/Dil.cs, "Dil" in enabled.txt.
// Script engine rules: test objects with != null, no static fields that change, callbacks with one parameter at most.
using RustLegacy;

public class DilConfig
{
	/// <summary>Language of a player who never picked one: "en" or "tr".</summary>
	public string Default { get; set; } = "en";
	/// <summary>Ask a new player once which language they want.</summary>
	public bool AskOnJoin { get; set; } = true;
	/// <summary>English text -> Turkish: added to the table of the plugin, or put in place of its line.</summary>
	public Dictionary<string, string> Turkish { get; set; } = new Dictionary<string, string>();
	/// <summary>The languages players may vote for, as the next one of the server (/lang shows the vote).</summary>
	public List<DilVoteLanguage> VoteLanguages { get; set; } = new List<DilVoteLanguage>();
}

public class DilVoteLanguage
{
	public string Code { get; set; } = "";
	/// <summary>Its name in its own language.</summary>
	public string Name { get; set; } = "";
	/// <summary>An https picture of its flag (i.imgur.com, raw.githubusercontent.com...).</summary>
	public string Flag { get; set; } = "";
}

public class DilData
{
	/// <summary>SteamID -> "tr" or "en".</summary>
	public Dictionary<string, string> Players { get; set; } = new Dictionary<string, string>();
	/// <summary>SteamID -> the code of the language they want next (one vote each, changeable).</summary>
	public Dictionary<string, string> Votes { get; set; } = new Dictionary<string, string>();
}

public class Dil : RustPlugin
{
	DilConfig _config;
	DilData _data;
	Dictionary<string, string> _tr;
	const string Flags = "https://raw.githubusercontent.com/stinger8008/rustlegacy-icons/main/flags/";

	public override string Description => "English or Turkish for every player, and a vote for the next language: /lang";

	public override void OnLoaded()
	{
		_config = LoadConfig<DilConfig>();
		if ( _config.VoteLanguages.Count == 0 ) { _config.VoteLanguages = VoteDefaults(); SaveConfig( _config ); }
		_data = LoadData<DilData>();
		_tr = Table();
		foreach ( var pair in _config.Turkish ) _tr[pair.Key] = pair.Value;
		AddCommand( "lang", OnLang, "Language: English or Turkish, and the vote for the next one", false, "tr | en | vote <code> | votes" );
		AddCommand( "dil", OnLang, "Dil: Türkçe ya da İngilizce, ve sıradaki dil için oy", false, "tr | en | oy <kod> | oylar" );
		AddTile( new PluginTile { Label = "Language / Dil", Command = "/lang", Icon = "translate", Category = "Settings", Description = "English / Türkçe" } );
		Puts( $"{_tr.Count} Turkish lines, {_data.Players.Count} players with a language, {_data.Votes.Count} votes for the next one" );
	}

	List<DilVoteLanguage> VoteDefaults()
	{
		return new List<DilVoteLanguage>
		{
			V( "de", "Deutsch" ), V( "ru", "Русский" ), V( "fr", "Français" ), V( "es", "Español" ), V( "pl", "Polski" ),
			V( "ro", "Română" ), V( "az", "Azərbaycanca" ), F( "ar", "العربية", "sa" ), F( "uk", "Українська", "ua" ), V( "pt", "Português" ),
			V( "it", "Italiano" ), V( "nl", "Nederlands" ),
		};
	}

	DilVoteLanguage V( string code, string name ) => F( code, name, code );

	DilVoteLanguage F( string code, string name, string flag ) => new DilVoteLanguage { Code = code, Name = name, Flag = Flags + flag + ".png" };

	public override string TileNote( RustPlayer player ) => LangOf( player.SteamId ) == "tr" ? "Türkçe" : "English";

	string LangOf( string steamId )
	{
		if ( steamId != null && _data.Players.ContainsKey( steamId ) ) return _data.Players[steamId];
		return _config.Default == "tr" ? "tr" : "en";
	}

	string Text( string steamId, string english )
	{
		if ( english == null ) return "";
		if ( LangOf( steamId ) != "tr" ) return english;
		return _tr.ContainsKey( english ) ? _tr[english] : english;
	}

	public override string OnPluginCall( string method, string[] args )
	{
		if ( method == "t" && args.Length >= 2 ) return Text( args[0], args[1] );
		if ( method == "lang" && args.Length >= 1 ) return LangOf( args[0] );
		return null;
	}

	public override void OnPlayerReady( RustPlayer player )
	{
		if ( !_config.AskOnJoin || _data.Players.ContainsKey( player.SteamId ) ) return;
		Notify( player, new PluginNotice { Id = "dil", Title = "Language / Dil", Text = "Which language do you want? / Hangi dili istersin?",
			Icon = "translate", Color = "#ccff00", Seconds = 25f, Accept = "/lang tr", AcceptText = "Türkçe", Refuse = "/lang en", RefuseText = "English" } );
	}

	void OnLang( ChatCommand cmd )
	{
		var p = cmd.Player;
		var what = (cmd.Arg( 0 ) ?? "").ToLowerInvariant();
		if ( what == "tr" || what == "turkce" || what == "türkçe" || what == "turkish" ) Set( p, "tr" );
		else if ( what == "en" || what == "eng" || what == "english" || what == "ingilizce" ) Set( p, "en" );
		else if ( what == "vote" || what == "oy" ) Vote( p, (cmd.Arg( 1 ) ?? "").ToLowerInvariant() );
		else if ( what == "votes" || what == "oylar" ) Results( p );
		else ShowPicker( p );
	}

	void Set( RustPlayer p, string lang )
	{
		_data.Players[p.SteamId] = lang;
		SaveData( _data );
		CloseNotice( p, "dil" );
		CloseMenu( p );
		Notify( p, new PluginNotice { Id = "dil", Title = lang == "tr" ? "Dil: Türkçe" : "Language: English",
			Text = lang == "tr" ? "Değiştirmek için /lang" : "To change it: /lang", Icon = Flags + (lang == "tr" ? "tr" : "gb") + ".png", Color = "#ccff00", Seconds = 5f } );
	}

	DilVoteLanguage VoteLanguage( string code )
	{
		foreach ( var l in _config.VoteLanguages ) if ( l != null && l.Code == code ) return l;
		return null;
	}

	int VotesFor( string code )
	{
		var n = 0;
		foreach ( var v in _data.Votes.Values ) if ( v == code ) n++;
		return n;
	}

	void Vote( RustPlayer p, string code )
	{
		var tr = LangOf( p.SteamId ) == "tr";
		var l = VoteLanguage( code );
		if ( l == null ) { ShowPicker( p ); return; }
		if ( _data.Votes.ContainsKey( p.SteamId ) && _data.Votes[p.SteamId] == code ) _data.Votes.Remove( p.SteamId );   // the same again takes it back
		else _data.Votes[p.SteamId] = code;
		SaveData( _data );
		var mine = _data.Votes.ContainsKey( p.SteamId );
		Notify( p, new PluginNotice { Id = "dil", Title = mine ? (tr ? "Oyun: " : "Your vote: ") + l.Name : (tr ? "Oyun geri alındı" : "Vote taken back"),
			Text = tr ? "Sıradaki dil için oy verdin, istediğin zaman değiştirebilirsin." : "Your vote for the next language. You can change it any time.",
			Icon = l.Flag, Color = "#ccff00", Seconds = 4f } );
		ShowPicker( p );
	}

	/// <summary>The counts, most first: admins only (also in the menu).</summary>
	void Results( RustPlayer p )
	{
		if ( !IsAdmin( p ) ) { ShowPicker( p ); return; }
		var lines = new List<string>();
		var done = new List<string>();
		for ( var round = 0; round < _config.VoteLanguages.Count; round++ )
		{
			DilVoteLanguage best = null;
			var most = -1;
			foreach ( var l in _config.VoteLanguages )
			{
				if ( l == null || done.Contains( l.Code ) ) continue;
				var n = VotesFor( l.Code );
				if ( n > most ) { most = n; best = l; }
			}
			if ( best == null ) break;
			done.Add( best.Code );
			if ( most > 0 ) lines.Add( $"{best.Name}: <b>{most}</b>" );
		}
		Reply( p, lines.Count == 0 ? "No votes yet. / Henüz oy yok." : $"Next language votes ({_data.Votes.Count}): " + string.Join( ", ", lines ) );
	}

	void ShowPicker( RustPlayer p )
	{
		var now = LangOf( p.SteamId );
		var tr = now == "tr";
		var admin = IsAdmin( p );
		var mine = _data.Votes.ContainsKey( p.SteamId ) ? _data.Votes[p.SteamId] : "";
		var menu = new PluginMenu { Title = "Language / Dil", Icon = "translate", Color = "#ccff00", KeepOpen = true,
			Text = tr ? "Sunucu eklentilerinin dili. Aşağıda sıradaki dil için oy verebilirsin." : "The language of this server's plugins. Below, vote for the next language." };
		var pick = tr ? "Dil seç" : "Pick a language";
		menu.Buttons.Add( new PluginMenuButton { Group = pick, Label = "Türkçe", Image = Flags + "tr.png", Command = "/lang tr", Selected = tr } );
		menu.Buttons.Add( new PluginMenuButton { Group = pick, Label = "English", Image = Flags + "gb.png", Command = "/lang en", Selected = !tr } );
		var group = tr ? "Sıradaki dil için oy ver (1 oy)" : "Vote for the next language (1 vote)";
		foreach ( var l in _config.VoteLanguages )
		{
			if ( l == null || l.Code == "" ) continue;
			var n = VotesFor( l.Code );
			var note = admin ? $"{n} {(tr ? "oy" : n == 1 ? "vote" : "votes")}" : l.Code == mine ? (tr ? "Senin oyun" : "Your vote") : "";
			menu.Buttons.Add( new PluginMenuButton { Group = group, Label = l.Name, Image = l.Flag, Command = $"/lang vote {l.Code}", Selected = l.Code == mine, Note = note,
				Tooltip = l.Code == mine ? (tr ? "Tekrar tıkla: oyu geri al" : "Click again: take your vote back") : (tr ? "Bu dile oy ver" : "Vote for this language") } );
		}
		if ( admin ) menu.Stats.Add( new PluginMenuStat { Label = tr ? "Toplam oy" : "Votes", Value = _data.Votes.Count.ToString(), Icon = "how_to_vote" } );
		menu.Footer = admin ? (tr ? "Sayıları sadece adminler görür. /lang votes: sıralı liste." : "Only admins see the counts. /lang votes: the list, most first.")
			: (tr ? "Her oyuncunun tek oyu var, istediğin zaman değiştirebilirsin." : "One vote per player; you can change it any time.");
		ShowMenu( p, menu );
	}

	/// <summary>Turkish texts of every custom plugin, by their English text. {0}, {1}... are values put in by the plugin.</summary>
	Dictionary<string, string> Table()
	{
		return new Dictionary<string, string>
		{
			// apache
			{ "Helicopter removed.", "Helikopter kaldırıldı." },
			{ "No patrol points: it patrols the rad towns. Stand in a safe zone and type /heli point add <name>.", "Devriye noktası yok: rad town'ları dolaşır. Güvenli bölgede dur ve /heli point add <isim> yaz." },
			{ "No patrol point within 150 m.", "150 m içinde devriye noktası yok." },
			{ "Patrol point \"{0}\" removed.", "\"{0}\" devriye noktası silindi." },
			{ "Patrol point \"{0}\" added at {1}. It is used from the next helicopter.", "\"{0}\" devriye noktası {1} karesine eklendi. Bir sonraki helikopterden itibaren kullanılır." },
			{ "There is already a helicopter: {0}. /heli stop removes it.", "Zaten bir helikopter var: {0}. /heli stop kaldırır." },
			{ "Apache inbound: {0}, {1} m {2}.", "Apache geliyor: {0}, {1} m {2}." },
			{ "An attack helicopter is entering the island", "Bir saldırı helikopteri adaya giriyor" },
			{ "Helicopter wreck (burning)", "Helikopter enkazı (yanıyor)" },
			{ "Helicopter wreck", "Helikopter enkazı" },
			{ "The Apache has left the island.", "Apache adadan ayrıldı." },
			{ "The Apache has finished its patrol and is leaving.", "Apache devriyesini bitirdi, adadan ayrılıyor." },
			{ "The Apache's main rotor is shattered!", "Apache'nin ana rotoru parçalandı!" },
			{ "The Apache's tail rotor is shattered, it is losing control!", "Apache'nin kuyruk rotoru parçalandı, kontrolü kaybediyor!" },
			{ "The Apache is going down!", "Apache düşüyor!" },
			{ "{0} shot down the Apache!", "{0} Apache'yi düşürdü!" },
			{ "You were warned. Engaging.", "Uyarıldın. Ateş açılıyor." },
			{ "Weapon lowered. Keep it down.", "Silah indirildi. Öyle kalsın." },
			{ "APACHE: FINAL WARNING", "APACHE: SON UYARI" },
			{ "APACHE: WARNING", "APACHE: UYARI" },
			{ "Drop your weapon now or you will be shot ({0} s)", "Silahını hemen bırak yoksa vurulursun ({0} sn)" },
			{ "Put your weapon away or you will be shot ({0} s)", "Silahını indir yoksa vurulursun ({0} sn)" },
			{ "The helicopter crates have cooled", "Helikopter sandıkları soğudu" },
			{ "They can be opened now", "Artık açılabilirler" },
			{ "The wreck is still burning", "Enkaz hâlâ yanıyor" },
			// arac
			{ "Vehicle lock", "Araç kilidi" },
			{ "Your inventory is full: the key is in a bag at your feet", "Envanterin dolu: anahtar ayağının dibindeki çantada" },
			{ "Vehicle Workbench", "Araç Masası" },
			{ "A <b>{0}</b> is being built at this table: {1} s left. It comes out where you picked.", "Masada şu an bir <b>{0}</b> yapılıyor: {1} sn kaldı. Bitince seçtiğin yerde çıkar." },
			{ "Pick a vehicle and where it comes out. The materials are taken at once, the vehicle comes out when the time is up. You get its key.", "Bir araç ve çıkacağı yeri seç. Malzemeler hemen alınır, araç süre dolunca çıkar. Anahtarı sana verilir." },
			{ "Vehicles", "Araçlar" },
			{ "The table is busy", "Masa meşgul" },
			{ "Build", "Yap" },
			{ "Missing materials", "Malzemen eksik" },
			{ "Spare key", "Yedek anahtar" },
			{ "Copy of key #{0}", "Anahtar #{0} kopyası" },
			{ "Table", "Masa" },
			{ "Pick up the table", "Masayı topla" },
			{ "The table goes back to your inventory", "Masa envanterine geri döner" },
			{ "Only who carries the key drives a locked vehicle. /carlock (key 4) locks or unlocks yours. A Handmade Lockpick can pick a lock.", "Kilitli araca anahtarı olan biner. /kilit (tuş 4) aracını kilitler ya da açar. Handmade Lockpick ile kilit kurcalanabilir." },
			{ "A Vehicle Workbench and 5 Handmade Lockpicks given.", "Bir Araç Masası ve 5 Handmade Lockpick verildi." },
			{ "{0} saved vehicles:", "{0} kayıtlı araç:" },
			{ "locked", "kilitli" },
			{ "unlocked", "açık" },
			{ "not found", "bulunamadı" },
			{ "Stand at a Vehicle Workbench and use it with E.", "Bir Araç Masası'nın yanında dur ve E ile kullan." },
			{ "The table is busy: let the last vehicle finish", "Masa meşgul: önceki araç bitsin" },
			{ "{0}: where it comes out", "{0}: çıkacağı yer" },
			{ "Where should the {0} come out?", "{0} nerede çıksın?" },
			{ "Put the ghost within {0} m of the table (inside a garage is fine). The wheel turns it.", "Silüeti masanın {0} m yakınında bir yere koy (garajın içi olur). Tekerlek döndürür." },
			{ "This table is not yours", "Bu masa senin değil" },
			{ "A vehicle is being built at the table", "Masada araç yapılıyor" },
			{ "Your inventory is full: the table could not be given", "Envanterin dolu: masa verilemedi" },
			{ "Building the {0}", "{0} yapılıyor" },
			{ "It comes out where you picked: {time}", "Seçtiğin yerde çıkacak: {time}" },
			{ "The {0} could not come out: the materials are in a bag by the table", "{0} çıkarılamadı: malzemeler masanın yanındaki çantada" },
			{ "{0} ready", "{0} hazır" },
			{ "Where you picked. You have key #{0}, the vehicle is locked.", "Seçtiğin yerde. Anahtar #{0} sende, araç kilitli." },
			{ "Where you picked. You have key #{0}, the vehicle is unlocked.", "Seçtiğin yerde. Anahtar #{0} sende, araç açık." },
			{ "Too far", "Çok uzak" },
			{ "You can put {0} Vehicle Workbenches at most", "En fazla {0} Araç Masası koyabilirsin" },
			{ "The table could not be put down (see the console)", "Masa konamadı (konsola bak)" },
			{ "The table is gone", "Masa artık yok" },
			{ "It can be {0} m from the table at most", "Masadan en fazla {0} m uzakta olabilir" },
			{ "Cancelled", "Vazgeçildi" },
			{ "Vehicle locked", "Araç kilitli" },
			{ "You need its key or a Handmade Lockpick", "Anahtarı ya da bir Handmade Lockpick gerekir" },
			{ "Picking the lock", "Kilit kurcalanıyor" },
			{ "Stay by the vehicle: {time}", "Aracın yanından ayrılma: {time}" },
			{ "You walked away: picking stopped", "Araçtan uzaklaştın: kurcalama bitti" },
			{ "No lockpick left", "Lockpick'in kalmadı" },
			{ "Lock picked", "Kilit açıldı" },
			{ "The vehicle is open. Get in and go!", "Araç artık açık. Bin ve kaç!" },
			{ "Your vehicle's lock was picked", "Aracının kilidi kırıldı" },
			{ "Lockpick broke", "Lockpick kırıldı" },
			{ "The lock held. Try again.", "Kilit dayandı. Bir daha dene." },
			{ "You carry no vehicle key", "Üstünde araç anahtarı yok" },
			{ "No vehicle of your keys nearby (6 m)", "Anahtarını taşıdığın araç yakında değil (6 m)" },
			{ "Vehicle unlocked", "Araç açıldı" },
			{ "Lock picking stopped", "Kurcalama yarıda kaldı" },
			// barber
			{ "Buzz Cut", "Kazıtma" },
			{ "Classic Short", "Klasik Kısa" },
			{ "Side Part", "Yandan Ayrık" },
			{ "Slicked Back", "Geriye Taralı" },
			{ "Messy", "Dağınık" },
			{ "Curly", "Kıvırcık" },
			{ "Bangs", "Kâküllü" },
			{ "Mohawk", "Mohikan" },
			{ "Bun", "Topuz" },
			{ "Long", "Uzun" },
			{ "Stubble", "Kirli Sakal" },
			{ "Full Beard", "Gür Sakal" },
			{ "Chin Beard", "Çene Sakalı" },
			{ "Sideburns", "Favori" },
			{ "Goatee", "Keçi Sakal" },
			{ "Pointed Beard", "Sivri Sakal" },
			{ "Thin Line", "İnce Hat" },
			{ "Horseshoe Mustache", "Nal Bıyık" },
			{ "Circle Beard", "Halka Sakal" },
			{ "Mustache", "Bıyık" },
			{ "Black", "Siyah" },
			{ "Dark Brown", "Koyu Kahve" },
			{ "Brown", "Kahverengi" },
			{ "Light Brown", "Kumral" },
			{ "Blonde", "Sarı" },
			{ "Red", "Kızıl" },
			{ "Gray", "Gri" },
			{ "White", "Beyaz" },
			{ "Blue", "Mavi" },
			{ "Pink", "Pembe" },
			{ "None", "Yok" },
			{ "Hair: {0}, beard: {1}", "Saç: {0}, sakal: {1}" },
			{ "Barber", "Berber" },
			{ "Pick your beard and its colour. The preview shows the beard; saved, it sits on your head with your hair.", "Sakalını ve rengini seç. Önizlemede sakal görünür; kaydedince kafanda saçınla birlikte olur." },
			{ "Pick your hair and its colour, see it in 3D on the right. Like it? <b>Save</b>.", "Saçını ve rengini seç, sağda 3D gör. Beğenince <b>Kaydet</b>." },
			{ "Hair", "Saç" },
			{ "Beard", "Sakal" },
			{ "Colour", "Renk" },
			{ "Save", "Kaydet" },
			{ "Start over", "Baştan al" },
			{ "Third person", "3. şahıs" },
			{ "Close", "Kapat" },
			{ "A helmet hides the hair; it comes back when the helmet is off.", "Kask saçı gizler, çıkarınca geri gelir." },
			{ "Third person on. <b>/barber 3p</b> again turns it off.", "Üçüncü şahıs açık. Kapatmak için tekrar <b>/barber 3p</b>." },
			{ "Back to first person.", "Birinci şahısa döndün." },
			{ "Admins only.", "Sadece adminler." },
			{ "Use: /barber fit <forward> <left> <up> (centimetres, example: /barber fit 3 0 -156.5)", "Kullanım: /barber fit <ileri> <sol> <yukarı> (santimetre, örnek: /barber fit 3 0 -156.5)" },
			{ "Hair and beard sit: forward {0} cm, left {1} cm, up {2} cm. Default: 3 0 -156.5", "Saç/sakal yeri: ileri {0} cm, sol {1} cm, yukarı {2} cm. Varsayılan: 3 0 -156.5" },
			// garage
			{ "The door leaves your hand: look at a garage wall, it shows there, and click. Another slot: stop.", "Kapı elinden çıkar: bir garaj duvarına bak, kapı orada görünür, tıkla. Başka slot seçersen vazgeçilir." },
			{ "Look at a garage wall without a door (wood, stone or metal)", "Kapısı olmayan bir garaj duvarına bak (ahşap, taş ya da metal)" },
			{ "Garage Door hung: E opens it, E twice opens its menu", "Garaj kapısı takıldı: E açar/kapatır, iki kez E menüyü açar" },
			{ "Garage Door: look at a garage wall and click", "Garaj kapısı: bir garaj duvarına bak ve tıkla" },
			{ "Garage blueprints: one of each.", "Garaj planları: her birinden bir tane." },
			{ "Garage walls and a Garage Door: one of each.", "Garaj duvarları ve bir garaj kapısı: her birinden bir tane." },
			{ "Locked", "Kilitli" },
			{ "Unlocked", "Kilit açık" },
			{ "Code lock", "Şifreli kilit" },
			{ "Garage Door", "Garaj Kapısı" },
			{ "Close Door", "Kapıyı Kapat" },
			{ "Open Door", "Kapıyı Aç" },
			{ "Enter Code", "Şifre Gir" },
			{ "Unlock", "Kilidi Aç" },
			{ "Lock", "Kilitle" },
			{ "Change Lock", "Kilidi Değiştir" },
			{ "Remove", "Kaldır" },
			{ "The Garage Door goes back to your inventory", "Garaj kapısı envanterine geri döner" },
			{ "Admin Remove", "Admin Kaldır" },
			{ "A new code of 4 digits. Who types it may open the door; those who knew the old one no longer can.", "4 haneli yeni şifre. Bu şifreyi giren kapıyı açabilir; eski şifreyi bilenler artık açamaz." },
			{ "The door's code, 4 digits.", "Kapının şifresi, 4 hane." },
			{ "Code", "Şifre" },
			{ "OK", "Tamam" },
			{ "Too far from the door", "Kapıya çok uzaksın" },
			{ "Door is now locked", "Kapı kilitlendi" },
			{ "Door is now unlocked", "Kapının kilidi açıldı" },
			{ "The code is 4 digits", "Şifre 4 haneli olmalı" },
			{ "New code: {0}. The door is locked.", "Yeni şifre: {0}. Kapı kilitlendi." },
			{ "Wait a few seconds before another try", "Tekrar denemeden önce birkaç saniye bekle" },
			{ "Wrong code", "Yanlış şifre" },
			{ "Code accepted: you may open this door", "Şifre doğru: bu kapıyı açabilirsin" },
			{ "Your inventory is full", "Envanterin dolu" },
			{ "Garage Door removed", "Garaj kapısı kaldırıldı" },
			// tool cupboard
			{ "Tool Cupboard", "Alet Dolabı" },
			{ "Cannot build here", "Buraya inşa edilemez" },
			{ "Protected by the Tool Cupboard of {0}", "Burayı {0} adlı oyuncunun Alet Dolabı koruyor" },
			{ "another player", "başka bir oyuncu" },
			{ "Your Tool Cupboard was destroyed", "Alet Dolabın kırıldı" },
			{ "Anybody can build at your base now ({0})", "Artık üssüne herkes inşa edebilir ({0})" },
			{ "There is already a Tool Cupboard in this area", "Bu alanda zaten bir Alet Dolabı var" },
			{ "Put it in your base, on a foundation or a ceiling", "Üssünün içine, bir temelin ya da tavanın üstüne koy" },
			{ "Your base is protected", "Üssün artık korunuyor" },
			{ "Only you can build within {0} m. Press E on the cupboard to add players.", "{0} m içinde sadece sen inşa edebilirsin. Oyuncu eklemek için dolaba E'ye bas." },
			{ "Owner: <b>{0}</b>", "Sahibi: <b>{0}</b>" },
			{ "You can build here.", "Burada inşa edebilirsin." },
			{ "You cannot build here.", "Burada inşa edemezsin." },
			{ "Protected: {0} m around it and the whole building it stands on.", "Korunan alan: dolabın {0} m çevresi ve üstünde durduğu binanın tamamı." },
			{ "Can build here", "İnşa edebilenler" },
			{ "Only the owner so far", "Şimdilik sadece sahibi" },
			{ "Add a player", "Oyuncu ekle" },
			{ "Name or SteamID", "İsim ya da SteamID" },
			{ "Add the name typed below", "Yazdığım ismi ekle" },
			{ "Add my whole team", "Tüm takımımı ekle" },
			{ "Cupboard", "Dolap" },
			{ "Clear the list", "Listeyi temizle" },
			{ "Pick up the cupboard", "Dolabı topla" },
			{ "The protection ends", "Koruma kalkar" },
			{ "Take me off the list", "Beni listeden çıkar" },
			{ "You build anywhere now, cupboards or not. /tc admin turns it off.", "Artık dolaplar seni durdurmaz, her yere inşa edebilirsin. /tc admin kapatır." },
			{ "Cupboards stop you like any player now.", "Dolaplar artık seni de her oyuncu gibi durdurur." },
			{ "No Tool Cupboard here. Craft one and put it in your base: only the players you add can build around it.", "Burada Alet Dolabı yok. Bir tane üret ve üssüne koy: çevresine sadece eklediğin oyuncular inşa edebilir." },
			{ "Yours: {0}", "Seninki: {0}" },
			{ "Only its owner can do that.", "Bunu sadece sahibi yapabilir." },
			{ "Nobody by that name on the list", "Listede bu isimde biri yok" },
			{ "{0} can no longer build here", "{0} artık burada inşa edemez" },
			{ "Write a name: /tc add <name>", "İsim yaz: /tc add <isim>" },
			{ "No player called {0} online. Use their SteamID if they are away.", "{0} adında çevrimiçi oyuncu yok. Oyunda değilse SteamID'sini yaz." },
			{ "{0} can already build here", "{0} zaten burada inşa edebiliyor" },
			{ "{0} can build here now", "{0} artık burada inşa edebilir" },
			{ "You can build here now", "Artık burada inşa edebilirsin" },
			{ "{0} added you to the Tool Cupboard at {1}", "{0} seni {1} karesindeki Alet Dolabına ekledi" },
			{ "Cupboard picked up: the base is no longer protected", "Dolap toplandı: üs artık korunmuyor" },
			{ "BUILDING BLOCKED", "İNŞA YASAK" },
			{ "YOU CAN BUILD", "İNŞA EDEBİLİRSİN" },
			// small
			{ "A {0} in front of you.", "Önüne bir {0} çıktı." },
			{ "No zombie came out (see the console).", "Zombi çıkmadı (konsola bak)." },
			{ "{0} zombies removed.", "{0} zombi silindi." },
			{ "{0} zombies of the horde on the island ({1} at most).", "Adada sürüden {0} zombi var (en fazla {1})." },
			{ "A zombie noticed you!", "Bir zombi seni fark etti!" },
			{ "The zone is on alert!", "Bölge alarma geçti!" },
			{ "Walker Zombie", "Yürüyen Zombi" },
			{ "Runner Zombie", "Koşan Zombi" },
			{ "Soldier Zombie", "Asker Zombi" },
			{ "Walker Zombie 2", "Yürüyen Zombi" },
			{ "Walker Zombie 3", "Yürüyen Zombi" },
			{ "Runner Zombie 2", "Koşan Zombi" },
			{ "Soldier Zombie 2", "Asker Zombi" },
			{ "Soldier Zombie 3", "Asker Zombi" },
			{ "{0} players online", "{0} oyuncu online" },
			{ "{0} washed up on the beach. Welcome!", "{0} sahile vurdu. Hoş geldin!" },
			{ "On", "Açık" },
			{ "Off", "Kapalı" },
			{ "Fly: ON", "Uçma: AÇIK" },
			{ "Fly: OFF", "Uçma: KAPALI" },
			{ "Not during a game", "Oyun sırasında olmaz" },
			{ "Flying: <b>W A S D</b> to move, <b>Space</b> up, <b>Ctrl</b> down, <b>Shift</b> faster.", "Uçuyorsun: <b>W A S D</b> hareket, <b>Space</b> yukarı, <b>Ctrl</b> aşağı, <b>Shift</b> hızlı." },
			{ "Back on your feet.", "Yere indin." },
			{ "Give", "Ver" },
			{ "Give items", "Eşya ver" },
			{ "Amount", "Miktar" },
			{ "All", "Tümü" },
			{ "Custom", "Özel" },
			{ "No item called <b>{0}</b>. /give opens the list.", "<b>{0}</b> adında eşya yok. /give listeyi açar." },
			// stone
			{ "Stone pieces go only on stone", "Taş parçalar sadece taşın üstüne konur" },
			{ "Only stone pieces go on stone", "Taşın üstüne sadece taş parçalar konur" },
			{ "Respawn first.", "Önce yeniden doğ." },
			{ "Stone blueprints: one of each.", "Taş planları: her birinden bir tane." },
			{ "Stone pieces: {0} of each.", "Taş parçalar: her birinden {0} tane." },
			// yerler
			{ "Example: /place add models/my_place/house.vmdl 1", "Örnek: /yer ekle models/benim_yerim/ev.vmdl 1" },
			{ "Look at the ground (within 200 m) and try again.", "Yere bak (200 m içinde) ve tekrar dene." },
			{ "Place #{0} put: {1}. To turn it: /place rotate 90", "Yer #{0} koyuldu: {1}. Döndürmek için /yer don 90" },
			{ "No place yet. First /place add", "Henüz hiç yer yok. Önce /yer ekle" },
			{ "Example: /place rotate 90", "Örnek: /yer don 90" },
			{ "Place #{0}: facing {1}°, size {2}", "Yer #{0}: yön {1}°, boyut {2}" },
			{ "No place yet.", "Henüz hiç yer yok." },
			{ "#{0} {1} ({2} m away)", "#{0} {1} ({2} m uzakta)" },
			{ "No place to remove.", "Silinecek yer yok." },
			{ "No such place. See /place list.", "Böyle bir yer yok. /yer liste ile bak." },
			{ "Place #{0} removed.", "Yer #{0} silindi." },
			{ "/place add <model> [size], /place rotate <degrees>, /place size <number>, /place up <metres>, /place list, /place remove [number]", "/yer ekle <model> [boyut], /yer don <derece>, /yer boyut <sayı>, /yer yukari <metre>, /yer liste, /yer sil [numara]" },
			// tabela
			{ "Anyone can write: Off", "Herkes yazabilir: Kapalı" },
			{ "Anyone can write: On", "Herkes yazabilir: Açık" },
			{ "Color", "Renk" },
			{ "Erase a line", "Satır sil" },
			{ "Everyone nearby reads it.", "Yakındaki herkes okuyabilir." },
			{ "Green", "Yeşil" },
			{ "It reads", "Üstünde yazan" },
			{ "Line {0}", "{0}. satır" },
			{ "Only its owner writes on this sign.", "Bu tabelaya sadece sahibi yazabilir." },
			{ "The sign goes back to your inventory, its words are lost", "Tabela envanterine döner, yazısı silinir" },
			{ "Type the words, then press the line they go on ({0} letters at most).", "Yazını yaz, sonra gideceği satıra bas (en fazla {0} harf)." },
			{ "Use it with E to write on it", "E ile üstüne yaz" },
			{ "Words", "Yazı" },
			{ "Write on line", "Satıra yaz" },
			{ "Yellow", "Sarı" },
			{ "empty", "boş" },
			{ "Write", "Yaz" },
			{ "Signs", "Tabelalar" },
			{ "A plank sign to write on. Hang it on a wall or stand it on the ground, then E: write.", "Üstüne yazı yazılan tahta tabela. Duvara as ya da yere dik, sonra E: yaz." },
			{ "A wide plank sign to write on. Hang it on a wall or stand it on the ground, then E: write.", "Üstüne yazı yazılan geniş tahta tabela. Duvara as ya da yere dik, sonra E: yaz." },
			{ "Small Sign", "Küçük Tabela" },
			{ "Wide Sign", "Geniş Tabela" },
			{ "Admin", "Admin" },
			{ "Anyone can paint: Off", "Herkes boyayabilir: Kapalı" },
			{ "Anyone can paint: On", "Herkes boyayabilir: Açık" },
			{ "Brush {0}", "Fırça {0}" },
			{ "Clear the picture", "Resmi temizle" },
			{ "Colors", "Renkler" },
			{ "Empty your hands", "Elini boşalt" },
			{ "Eraser", "Silgi" },
			{ "Eraser, {0}", "Silgi, {0}" },
			{ "Everyone nearby sees the picture.", "Yakındaki herkes resmi görür." },
			{ "Fill", "Kova" },
			{ "Left click paints, right click erases, X undoes, Q brings this menu back", "Sol tık boyar, sağ tık siler, X geri alır, Q menüyü açar" },
			{ "Look at a sign and use it with E.", "Bir tabelaya bak ve E ile kullan." },
			{ "Nothing to undo", "Geri alınacak bir şey yok" },
			{ "One of each sign given.", "Her tabeladan bir tane verildi." },
			{ "Only its owner paints this sign.", "Bu tabelayı sadece sahibi boyayabilir." },
			{ "Painting", "Boyuyorsun" },
			{ "Painting, {0}", "Boya, {0}" },
			{ "Pick an empty slot of your belt, then Start painting", "Kemerinde boş bir slot seç, sonra Boyamaya başla" },
			{ "Pick up the sign", "Tabelayı topla" },
			{ "Put by {0}", "Koyan: {0}" },
			{ "Remove the sign", "Tabelayı kaldır" },
			{ "Sign removed", "Tabela kaldırıldı" },
			{ "Sign", "Tabela" },
			{ "Start painting", "Boyamaya başla" },
			{ "The sign could not be put down (see the console)", "Tabela konamadı (konsola bak)" },
			{ "The sign goes back to your inventory, its picture is lost", "Tabela envanterine döner, resmi silinir" },
			{ "This sign is not yours", "Bu tabela senin değil" },
			{ "Too detailed: use fewer colors or bigger areas", "Çok detaylı: daha az renk ya da daha büyük alanlar kullan" },
			{ "Tool", "Araç" },
			{ "Undo", "Geri al" },
			{ "Use it with E to paint it", "Boyamak için E ile kullan" },
			{ "You can put {0} signs at most", "En fazla {0} tabela koyabilirsin" },
			{ "Your inventory is full: the sign could not be given", "Envanterin dolu: tabela verilemedi" },
			{ "{0} signs:", "{0} tabela:" },
			{ "{0} x {1} pixels. Pick a color and a brush, then <b>Start painting</b>: the crosshair is the brush.", "{0} x {1} piksel. Bir renk ve fırça seç, sonra <b>Boyamaya başla</b>: nişangâh fırçan olur." },
			{ "{0}: aim at a wall to hang it, at the ground to stand it", "{0}: duvara nişan al asılsın, yere nişan al dikilsin" },
			{ "Paintable signs", "Boyanabilir tabelalar" },
			{ "Brush", "Fırça" },
			{ "Clear", "Temizle" },
			{ "Cancel", "Vazgeç" },
			{ "Left click paints, right click erases.", "Sol tık boyar, sağ tık siler." },
			{ "Sign options", "Tabela ayarları" },
			{ "E on the sign opens the painting window.", "Tabelaya E basınca boyama penceresi açılır." },
			{ "Paint", "Boya" },
			{ "Undo the last save", "Son kaydı geri al" },
			{ "Pick an empty slot of your belt, then use the sign again", "Kemerinde boş bir slot seç, sonra tabelayı tekrar kullan" },
			// dekor
			{ "Patched Kilim", "Yamalı Kilim" },
			{ "Bear Pelt", "Ayı Postu" },
			{ "Wolf Pelt", "Kurt Postu" },
			{ "Barrel Chair", "Varil Sandalye" },
			{ "Old Gas Mask", "Eski Gaz Maskesi" },
			{ "Soldier's Skull", "Kasklı Kuru Kafa" },
			{ "Skull on a Stake", "Kazıkta Kuru Kafa" },
			{ "Someone is sitting there", "Orada biri oturuyor" },
			{ "To sit: E. To take it back: crouch and E", "Oturmak için: E. Geri almak için: çömelip E" },
			{ "{0}: aim at the floor or a box", "{0}: zemine ya da bir kutuya nişan al" },
			{ "The decor models are not on the server yet", "Dekor modelleri henüz sunucuda yok" },
			{ "Aim at the floor", "Zemine nişan al" },
			{ "{0}: aim at the floor", "{0}: zemine nişan al" },
			{ "You can have {0} decor items standing at most", "En fazla {0} dekor eşyası koyabilirsin" },
			{ "You can have {0} rugs at most", "En fazla {0} halı serebilirsin" },
			{ "Only small things go on top of others", "Üst üste sadece küçük eşyalar konur" },
			{ "Nothing goes on top of that", "Bunun üstüne bir şey konmaz" },
			{ "This is not yours", "Bu senin değil" },
			{ "To take it back: E", "Geri almak için: E" },
			{ "To take it back: hold E", "Geri almak için: E'ye basılı tut" },
			{ "It does not fit here", "Buraya sığmıyor" },
			{ "Take the rug", "Halıyı topla" },
			{ "One of each decor item given.", "Her dekor eşyasından bir tane verildi." },
			{ "{0} decor items and {1} rugs on the island", "Adada {0} dekor eşyası ve {1} halı var" },
			{ "Rugs, furniture and trinkets are found in crates. Look at one of yours and write /decor to take it back.", "Halılar, sandalyeler ve süs eşyaları sandıklardan çıkar. Kendi eşyana bakıp /dekor yazarsan geri alırsın." },
			// teleport
			{ "Teleport", "Işınlan" },
			{ "Go to a player", "Oyuncuya git" },
			{ "Bring a player", "Oyuncuyu çek" },
			{ "Where I look", "Baktığım yer" },
			{ "Back", "Geri dön" },
			{ "Dead", "Ölü" },
			{ "Nobody else is online.", "Senden başka çevrimiçi oyuncu yok." },
			{ "No player called <b>{0}</b> online.", "<b>{0}</b> adında çevrimiçi oyuncu yok." },
			{ "That is you.", "Bu sensin." },
			{ "You are beside <b>{0}</b>. To return: /tp back", "<b>{0}</b> oyuncusunun yanındasın. Geri dönmek için: /tp geri" },
			{ "<b>{0}</b> is beside you. To send them back: /tp back {0}", "<b>{0}</b> yanına geldi. Geri göndermek için: /tp geri {0}" },
			{ "An admin brought you here", "Bir admin seni yanına çekti" },
			{ "An admin sent you back", "Bir admin seni geri gönderdi" },
			{ "Nothing to land on there. Look at the ground or a building.", "Orada inecek yer yok. Yere ya da bir binaya bak." },
			{ "Teleported. To return: /tp back", "Işınlandın. Geri dönmek için: /tp geri" },
			{ "Too far: coordinates are in meters. Yours: /tp pos", "Çok uzak: koordinatlar metre cinsinden. Seninki: /tp konum" },
			{ "There is no ground at that point.", "O noktada zemin yok." },
			{ "You are at <b>{0}</b> ({1}).", "Konumun: <b>{0}</b> ({1})." },
			{ "No earlier spot to return to.", "Dönülecek önceki bir yer yok." },
			{ "Back where you were.", "Eski yerine döndün." },
			{ "<b>{0}</b> is back where they were.", "<b>{0}</b> eski yerine döndü." },
			{ "<b>{0}</b> is dead.", "<b>{0}</b> ölü." },
			{ "Not under a parachute.", "Paraşütteyken olmaz." },
			{ "<b>{0}</b> is in a game.", "<b>{0}</b> bir oyunda." },
		};
	}
}
