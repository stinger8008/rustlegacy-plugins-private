// EnkazYol (Wrecks and buildings): the server's own models (addon: models/gmprop/*) on the island.
// - Wrecked cars and trucks come at random beside the island's road. They stay where they are after a restart;
//   /araba yenile draws them all again (after a change of Cars in the settings too).
//   Some have a crate next to them (CrateChance), drawn again every CrateMinutes. No weapon comes out of these crates.
// - Buildings (and cars) an admin places by hand stay for good: kept in plugins/data/EnkazYol.json, back after every restart.
// - Nobody, admins included, can build close to them: the game's own no-build zone, with its red line while you hold a piece
//   (BuildingNoBuild and CarNoBuild: meters past the end of the model; below 0: building is allowed).
// Admins: /prop: the menu | /prop ev (or any name): place it with a click | /prop sil: remove the one you look at |
//         /prop yukselt -50: raise or sink it, centimeters | /prop liste | /prop dur
//         /araba: how many | /araba yenile: draw them all again | /araba git: go to one | /araba kapat | /araba ac
// Install: plugins/EnkazYol.cs, "EnkazYol" in enabled.txt. Settings: plugins/config/EnkazYol.json.
// Script engine rules: test objects with != null, no static fields that change, callbacks with one parameter at most.
using RustLegacy;

public class EnkazModel
{
	/// <summary>The name in commands, and its texts in the menu.</summary>
	public string Id { get; set; } = "";
	public string English { get; set; } = "";
	public string Turkish { get; set; } = "";
	/// <summary>The models drawn at random (the same one in other colours).</summary>
	public List<string> Models { get; set; } = new List<string>();
	/// <summary>Meters, along and across.</summary>
	public float Length { get; set; } = 5f;
	public float Width { get; set; } = 2f;
	public bool Car { get; set; }
	/// <summary>Cars: how often it is drawn against the others; 0: never.</summary>
	public float Weight { get; set; } = 1f;
}

public class EnkazLoot
{
	public string Item { get; set; } = "";
	public int Min { get; set; } = 1;
	public int Max { get; set; } = 1;
	/// <summary>0 to 1.</summary>
	public float Chance { get; set; } = 1f;
}

public class EnkazYolConfig
{
	/// <summary>Cars along the road; 0: none.</summary>
	public int Cars { get; set; } = 28;
	/// <summary>Meters between two of them, at least.</summary>
	public float CarSpacing { get; set; } = 90f;
	/// <summary>0 to 1: the chance that a car has a crate next to it.</summary>
	public float CrateChance { get; set; } = 0.35f;
	/// <summary>Minutes before the crates are drawn again.</summary>
	public float CrateMinutes { get; set; } = 30f;
	public int CrateSlots { get; set; } = 8;
	/// <summary>A crate holds this many different items at most (at least one).</summary>
	public int CrateMaxItems { get; set; } = 2;
	/// <summary>Times the amounts of the lists below: 0.5 is half.</summary>
	public float CrateAmount { get; set; } = 0.5f;
	/// <summary>No building within this many meters of the end of a placed building; below 0: no such rule.</summary>
	public float BuildingNoBuild { get; set; } = 10f;
	/// <summary>The same around a car, placed or along the road.</summary>
	public float CarNoBuild { get; set; } = 8f;
	/// <summary>The steepest ground a car stands on, degrees.</summary>
	public float MaxSlope { get; set; } = 16f;
	public List<EnkazModel> Models { get; set; } = new List<EnkazModel>();
	/// <summary>Model of a crate -> what it can hold. No weapons in here.</summary>
	public Dictionary<string, List<EnkazLoot>> Crates { get; set; } = new Dictionary<string, List<EnkazLoot>>();
}

public class EnkazYeri
{
	public int Id { get; set; }
	public string Model { get; set; } = "";
	public string Kind { get; set; } = "";
	public float X { get; set; }
	public float Y { get; set; }
	public float Z { get; set; }
	public float Yaw { get; set; }
	public float Pitch { get; set; }
	public float Roll { get; set; }
}

public class EnkazYolData
{
	public int NextId { get; set; } = 1;
	public List<EnkazYeri> Placed { get; set; } = new List<EnkazYeri>();
	/// <summary>The cars along the road, as they were drawn.</summary>
	public List<EnkazYeri> Cars { get; set; } = new List<EnkazYeri>();
}

public class EnkazYol : RustPlugin
{
	const float Meter = 39.37f;
	const string Dir = "models/gmprop/";
	const string CrateTitle = "Abandoned Crate";
	// the middle of the island's road, every 10 m (x,y in inches), a loop: the same line as BtrDevriye
	const string RoadLine = "56007,13218;56148,12851;56273,12477;56389,12101;56476,11717;56513,11326;56509,10932;56476,10540;56433,10149;56391,9757;56349,9366;56308,8974;56267,8583;56227,8191;56189,7799;56159,7407;56141,7013;56137,6620;56142,6226;56151,5832;56157,5439;56158,5045;56154,4651;56144,4258;56135,3864;56134,3471;56144,3077;56164,2684;56193,2291;56229,1899;56274,1508;56327,1118;56393,730;56468,343;56548,-42;56629,-427;56706,-813;56782,-1200;56858,-1586;56933,-1972;57007,-2359;57079,-2746;57149,-3134;57212,-3522;57262,-3913;57295,-4305;57308,-4698;57307,-5092;57299,-5486;57288,-5879;57277,-6273;57271,-6666;57276,-7060;57296,-7453;57327,-7846;57365,-8238;57402,-8629;57435,-9022;57463,-9415;57488,-9807;57514,-10200;57540,-10593;57567,-10986;57592,-11379;57614,-11772;57636,-12165;57661,-12558;57689,-12951;57718,-13343;57747,-13736;57774,-14129;57800,-14521;57821,-14915;57839,-15308;57861,-15701;57904,-16092;57993,-16475;58142,-16838;58360,-17165;58643,-17438;58956,-17676;59281,-17899;59602,-18126;59907,-18375;60190,-18648;60454,-18941;60706,-19243;60959,-19545;61219,-19840;61489,-20127;61772,-20401;62066,-20662;62368,-20915;62674,-21162;62982,-21408;63286,-21658;63585,-21913;63880,-22175;64169,-22442;64451,-22716;64726,-22998;64988,-23292;65234,-23599;65462,-23920;65679,-24248;65891,-24580;66099,-24915;66302,-25252;66496,-25594;66670,-25947;66793,-26321;66848,-26709;66830,-27102;66744,-27485;66615,-27857;66460,-28219;66289,-28574;66107,-28923;65918,-29268;65720,-29608;65509,-29941;65280,-30261;65036,-30570;64781,-30870;64519,-31164;64253,-31453;63982,-31739;63709,-32023;63435,-32305;63159,-32586;62881,-32865;62598,-33139;62310,-33407;62016,-33669;61720,-33928;61419,-34183;61116,-34434;60811,-34682;60503,-34928;60195,-35173;59889,-35421;59584,-35670;59279,-35919;58972,-36165;58661,-36406;58346,-36643;58029,-36877;57710,-37108;57389,-37336;57064,-37558;56734,-37772;56399,-37978;56059,-38177;55714,-38367;55366,-38550;55016,-38730;54665,-38909;54312,-39085;53957,-39254;53599,-39418;53239,-39578;52879,-39735;52517,-39891;52154,-40044;51789,-40190;51421,-40330;51050,-40462;50676,-40585;50298,-40696;49916,-40789;49530,-40869;49143,-40942;48757,-41017;48372,-41100;47989,-41191;47608,-41289;47227,-41390;46847,-41492;46466,-41593;46086,-41694;45705,-41796;45326,-41899;44945,-42001;44564,-42099;44181,-42189;43795,-42268;43407,-42336;43017,-42390;42625,-42426;42232,-42443;41838,-42448;41445,-42445;41051,-42440;40657,-42434;40264,-42422;39872,-42389;39487,-42310;39127,-42153;38806,-41926;38531,-41646;38288,-41336;38059,-41016;37835,-40692;37612,-40368;37387,-40045;37164,-39720;36942,-39395;36722,-39069;36501,-38743;36282,-38416;36067,-38086;35857,-37753;35652,-37417;35451,-37078;35253,-36738;35058,-36396;34867,-36052;34681,-35705;34507,-35352;34360,-34987;34252,-34608;34184,-34221;34157,-33828;34165,-33435;34190,-33042;34226,-32650;34277,-32260;34351,-31873;34448,-31492;34567,-31116;34705,-30748;34858,-30385;35025,-30029;35212,-29682;35423,-29350;35652,-29030;35888,-28714;36117,-28395;36319,-28057;36471,-27695;36557,-27312;36570,-26919;36515,-26529;36426,-26146;36316,-25768;36193,-25394;36061,-25023;35922,-24655;35775,-24290;35616,-23930;35441,-23577;35242,-23238;35012,-22919;34739,-22636;34429,-22393;34090,-22194;33728,-22042;33350,-21931;32964,-21857;32572,-21822;32179,-21830;31787,-21869;31398,-21927;31010,-21998;30625,-22079;30242,-22169;29861,-22268;29482,-22377;29107,-22497;28736,-22626;28368,-22766;28004,-22917;27647,-23082;27293,-23255;26941,-23432;26591,-23611;26242,-23794;25897,-23983;25554,-24177;25214,-24375;24873,-24571;24529,-24764;24186,-24956;23843,-25150;23504,-25350;23165,-25550;22823,-25746;22478,-25934;22127,-26114;21773,-26285;21413,-26444;21046,-26588;20674,-26717;20299,-26836;19921,-26944;19539,-27041;19155,-27128;18772,-27217;18391,-27319;18021,-27451;17663,-27616;17317,-27803;16978,-28003;16641,-28206;16305,-28411;15968,-28615;15629,-28815;15285,-29006;14931,-29179;14567,-29329;14195,-29458;13820,-29576;13446,-29701;13085,-29857;12765,-30085;12500,-30374;12282,-30701;12096,-31048;11927,-31403;11770,-31764;11631,-32133;11523,-32511;11449,-32898;11400,-33288;11368,-33681;11338,-34073;11301,-34465;11253,-34856;11192,-35245;11124,-35632;11055,-36020;10987,-36408;10919,-36796;10855,-37184;10794,-37573;10733,-37962;10673,-38351;10619,-38741;10574,-39132;10536,-39524;10501,-39916;10459,-40308;10406,-40698;10342,-41086;10270,-41473;10191,-41859;10110,-42244;10034,-42630;9968,-43018;9914,-43408;9868,-43799;9820,-44190;9758,-44579;9665,-44961;9530,-45331;9352,-45681;9134,-46009;8881,-46310;8607,-46592;8319,-46861;8018,-47115;7703,-47350;7372,-47563;7028,-47755;6676,-47931;6321,-48101;5963,-48265;5603,-48424;5240,-48578;4878,-48733;4521,-48898;4173,-49081;3832,-49278;3486,-49466;3127,-49628;2755,-49755;2376,-49860;1995,-49961;1616,-50068;1242,-50191;874,-50332;510,-50481;146,-50631;-223,-50769;-598,-50888;-978,-50990;-1361,-51082;-1745,-51169;-2128,-51259;-2509,-51358;-2887,-51468;-3262,-51586;-3638,-51705;-4018,-51809;-4404,-51884;-4795,-51923;-5189,-51921;-5581,-51892;-5973,-51848;-6363,-51802;-6755,-51762;-7147,-51728;-7540,-51699;-7933,-51670;-8325,-51634;-8715,-51581;-9100,-51501;-9477,-51389;-9844,-51247;-10203,-51086;-10556,-50911;-10903,-50725;-11245,-50530;-11586,-50333;-11927,-50135;-12269,-49941;-12616,-49755;-12968,-49580;-13328,-49419;-13693,-49273;-14064,-49141;-14436,-49012;-14807,-48878;-15169,-48726;-15517,-48542;-15850,-48332;-16170,-48102;-16481,-47861;-16787,-47613;-17094,-47367;-17404,-47124;-17720,-46889;-18039,-46659;-18361,-46432;-18682,-46204;-18999,-45970;-19309,-45728;-19612,-45477;-19906,-45216;-20192,-44945;-20468,-44664;-20730,-44370;-20976,-44063;-21208,-43745;-21432,-43421;-21649,-43093;-21861,-42761;-22068,-42426;-22276,-42092;-22494,-41764;-22727,-41447;-22976,-41142;-23231,-40842;-23485,-40541;-23730,-40233;-23959,-39913;-24172,-39582;-24369,-39241;-24553,-38893;-24727,-38540;-24897,-38185;-25066,-37829;-25236,-37474;-25409,-37120;-25579,-36765;-25746,-36409;-25906,-36049;-26059,-35686;-26204,-35320;-26343,-34952;-26473,-34580;-26593,-34205;-26706,-33828;-26818,-33451;-26935,-33075;-27060,-32701;-27193,-32331;-27335,-31964;-27484,-31600;-27639,-31237;-27790,-30874;-27930,-30506;-28050,-30131;-28143,-29749;-28215,-29362;-28271,-28972;-28314,-28581;-28349,-28189;-28381,-27796;-28411,-27404;-28445,-27011;-28481,-26619;-28516,-26227;-28544,-25835;-28563,-25441;-28573,-25048;-28574,-24654;-28566,-24260;-28546,-23867;-28514,-23475;-28473,-23083;-28425,-22693;-28373,-22302;-28317,-21913;-28256,-21524;-28191,-21135;-28120,-20748;-28033,-20364;-27923,-19987;-27783,-19619;-27614,-19263;-27426,-18918;-27226,-18578;-27017,-18245;-26799,-17917;-26572,-17595;-26339,-17278;-26097,-16967;-25846,-16664;-25585,-16369;-25309,-16088;-25012,-15831;-24691,-15603;-24357,-15395;-24018,-15194;-23682,-14989;-23358,-14766;-23054,-14516;-22776,-14238;-22519,-13940;-22274,-13632;-22027,-13325;-21768,-13028;-21494,-12746;-21206,-12477;-20911,-12217;-20610,-11963;-20308,-11711;-20007,-11457;-19710,-11198;-19417,-10936;-19124,-10672;-18830,-10410;-18536,-10149;-18241,-9888;-17945,-9629;-17644,-9374;-17341,-9123;-17037,-8873;-16734,-8622;-16431,-8371;-16128,-8119;-15828,-7864;-15529,-7608;-15231,-7351;-14932,-7094;-14633,-6839;-14332,-6584;-14031,-6331;-13725,-6083;-13414,-5841;-13099,-5606;-12776,-5381;-12443,-5170;-12099,-4979;-11746,-4805;-11391,-4635;-11045,-4448;-10716,-4232;-10414,-3979;-10131,-3706;-9857,-3423;-9587,-3137;-9317,-2850;-9047,-2564;-8777,-2277;-8511,-1986;-8251,-1692;-7994,-1393;-7744,-1089;-7501,-779;-7268,-462;-7043,-139;-6828,191;-6623,527;-6425,867;-6230,1210;-6036,1552;-5840,1894;-5639,2232;-5431,2566;-5213,2894;-4987,3216;-4754,3534;-4520,3850;-4286,4167;-4050,4482;-3808,4792;-3558,5097;-3303,5397;-3044,5693;-2780,5985;-2509,6270;-2232,6551;-1953,6828;-1669,7101;-1376,7364;-1068,7609;-739,7824;-385,7996;-12,8118;376,8185;769,8201;1163,8190;1555,8164;1947,8127;2339,8085;2730,8045;3123,8012;3516,7992;3910,7989;4303,8004;4695,8034;5087,8075;5478,8123;5869,8170;6261,8207;6654,8230;7047,8231;7440,8206;7830,8153;8215,8073;8596,7973;8973,7860;9348,7739;9721,7615;10095,7491;10469,7368;10843,7244;11215,7115;11582,6973;11941,6812;12286,6623;12612,6403;12924,6162;13227,5911;13525,5654;13823,5396;14124,5142;14429,4894;14738,4649;15048,4408;15359,4166;15670,3924;15983,3685;16302,3455;16626,3232;16953,3011;17276,2787;17591,2551;17892,2297;18173,2022;18429,1723;18657,1402;18865,1068;19054,723;19230,371;19396,14;19557,-346;19714,-707;19866,-1070;20010,-1436;20145,-1806;20266,-2181;20367,-2561;20437,-2948;20473,-3340;20477,-3734;20459,-4127;20432,-4520;20405,-4913;20386,-5306;20393,-5699;20438,-6090;20519,-6475;20628,-6853;20756,-7226;20899,-7592;21066,-7948;21274,-8283;21548,-8563;21883,-8765;22261,-8869;22654,-8891;23047,-8868;23438,-8825;23829,-8777;24220,-8733;24612,-8696;25005,-8675;25398,-8680;25791,-8708;26182,-8753;26572,-8809;26961,-8866;27352,-8916;27744,-8950;28138,-8956;28530,-8928;28919,-8866;29302,-8776;29677,-8658;30042,-8511;30392,-8330;30716,-8108;31009,-7846;31275,-7555;31512,-7242;31727,-6912;31928,-6573;32120,-6230;32304,-5882;32481,-5530;32656,-5177;32828,-4823;32994,-4466;33145,-4103;33281,-3733;33404,-3359;33517,-2982;33621,-2602;33721,-2222;33822,-1841;33923,-1461;34024,-1080;34122,-699;34218,-317;34316,64;34418,445;34525,823;34636,1201;34750,1578;34868,1954;34991,2328;35114,2702;35232,3077;35344,3455;35451,3834;35555,4213;35658,4593;35759,4974;35855,5355;35947,5738;36034,6122;36119,6507;36212,6889;36326,7266;36467,7633;36633,7990;36812,8341;36995,8690;37175,9040;37349,9393;37514,9750;37672,10111;37826,10473;37979,10836;38137,11197;38305,11552;38493,11898;38710,12226;38960,12530;39239,12808;39541,13060;39859,13292;40184,13514;40512,13731;40842,13946;41177,14153;41521,14344;41878,14510;42250,14637;42635,14717;43026,14764;43419,14795;43812,14817;44205,14836;44598,14856;44991,14875;45385,14890;45778,14899;46172,14903;46566,14910;46959,14928;47351,14963;47742,15009;48133,15059;48523,15108;48914,15156;49304,15209;49692,15279;50077,15361;50463,15434;50856,15458;51246,15418;51628,15324;52002,15199;52374,15070;52747,14947;53124,14832;53503,14724;53881,14617;54258,14500;54626,14363;54980,14191;55316,13986;55625,13743;55879,13444";

	public override string Description => "Wrecked cars along the road with crates, and buildings admins place for good (/prop, /araba)";

	EnkazYolConfig _config;
	EnkazYolData _data;
	readonly List<Vector3> _road = new List<Vector3>();
	/// <summary>The placed ones: id -> object.</summary>
	readonly Dictionary<int, GameObject> _placed = new Dictionary<int, GameObject>();
	readonly List<GameObject> _cars = new List<GameObject>();
	/// <summary>The no-build zones: of the placed ones by id, and of the road cars.</summary>
	readonly Dictionary<int, GameObject> _zones = new Dictionary<int, GameObject>();
	readonly List<GameObject> _carZones = new List<GameObject>();
	readonly List<EnkazModel> _carKinds = new List<EnkazModel>();
	/// <summary>SteamID -> the model that player is placing.</summary>
	readonly Dictionary<string, string> _placing = new Dictionary<string, string>();
	/// <summary>SteamID -> the last one that player placed.</summary>
	readonly Dictionary<string, int> _last = new Dictionary<string, int>();
	/// <summary>Draws of the crates: an old timer finds another number and stops.</summary>
	int _round;
	int _goTo;

	// ------------------------------------------------------------------ defaults
	EnkazModel M( string id, string english, string turkish, float length, float width, bool car, float weight, string models )
	{
		var m = new EnkazModel { Id = id, English = english, Turkish = turkish, Length = length, Width = width, Car = car, Weight = weight };
		foreach ( var n in models.Split( ' ' ) ) m.Models.Add( Dir + n + ".vmdl" );
		return m;
	}

	EnkazLoot I( string item, int min, int max, float chance ) => new EnkazLoot { Item = item, Min = min, Max = max, Chance = chance };

	void Defaults()
	{
		_config.Models.Add( M( "ev", "House", "Ev", 16f, 33f, false, 0f, "ev" ) );
		_config.Models.Add( M( "apartman", "Apartment block (5 floors)", "Apartman (5 kat)", 67.1f, 17.1f, false, 0f, "apartman_1510" ) );
		_config.Models.Add( M( "blok", "Tower block (green)", "Yüksek blok (yeşil)", 53.4f, 17.5f, false, 0f, "apartman_p49" ) );
		_config.Models.Add( M( "blok2", "Tower block (blue)", "Yüksek blok (mavi)", 53.4f, 17.5f, false, 0f, "apartman_p49_2" ) );
		_config.Models.Add( M( "kamaz", "Kamaz truck", "Kamaz kamyon", 9.4f, 3.2f, true, 0.6f, "kamaz kamaz_2 kamaz_3" ) );
		_config.Models.Add( M( "lada", "Lada wreck", "Lada enkazı", 4.9f, 2f, true, 1.2f, "lada lada_2 lada_3" ) );
		_config.Models.Add( M( "sedan", "Rusty sedan", "Paslı sedan", 4.7f, 2.1f, true, 1f, "sedan" ) );
		_config.Models.Add( M( "yanik", "Burnt car", "Yanık araba", 5.9f, 3.9f, true, 0.8f, "araba_b" ) );
	}

	void DefaultCrates()
	{
		_config.Crates["models/legacy/boxloot/boxloot.vmdl"] = new List<EnkazLoot>
		{
			I( "Wood", 30, 100, 0.6f ), I( "Metal Fragments", 15, 60, 0.6f ), I( "Cloth", 5, 15, 0.5f ), I( "Leather", 3, 10, 0.4f ),
			I( "Low Grade Fuel", 5, 20, 0.6f ), I( "Low Quality Metal", 2, 8, 0.25f ), I( "Can of Beans", 1, 2, 0.4f ), I( "Chocolate Bar", 1, 2, 0.3f ),
		};
		_config.Crates["models/legacy/medicallootbox/medicallootbox.vmdl"] = new List<EnkazLoot>
		{
			I( "Bandage", 2, 5, 0.8f ), I( "Small Medkit", 1, 2, 0.5f ), I( "Large Medkit", 1, 1, 0.2f ), I( "Anti-Radiation Pills", 1, 4, 0.4f ),
		};
	}

	// ------------------------------------------------------------------ life
	public override void OnLoaded()
	{
		_config = LoadConfig<EnkazYolConfig>();
		_data = LoadData<EnkazYolData>();
		if ( _config.Models.Count == 0 ) Defaults();
		if ( _config.Crates.Count == 0 ) DefaultCrates();
		SaveConfig( _config );
		foreach ( var pair in _config.Crates )
			foreach ( var l in pair.Value )
				if ( ItemDatabase.Find( l.Item ?? "" ) == null ) Log.Warning( $"[EnkazYol] crate: no item called '{l.Item}'" );
		foreach ( var k in _config.Models ) if ( k.Car && k.Weight > 0f && k.Models.Count > 0 ) _carKinds.Add( k );
		foreach ( var pair in RoadLine.Split( ';' ) )
		{
			var xy = pair.Split( ',' );
			if ( xy.Length == 2 ) _road.Add( new Vector3( float.Parse( xy[0] ), float.Parse( xy[1] ), 0f ) );
		}
		AddCommand( "prop", OnProp, "Buildings and cars placed for good: menu | name | sil | yukselt | liste | dur", true, "[name | sil | yukselt <cm> | liste | dur]" );
		AddCommand( "araba", OnCars, "Wrecked cars along the road: yenile | git | ac | kapat", true, "[yenile | git | ac | kapat]" );
		AddTile( new PluginTile { Label = "Props", Command = "/prop", Icon = "apartment", Category = "World", AdminOnly = true, Description = "Place buildings and cars for good" } );
		foreach ( var y in _data.Placed ) Spawn( y );
		Puts( $"{_placed.Count} of {_data.Placed.Count} placed props are back" );
		// a little later: the players' buildings are there by then, and no car comes into one
		After( 10f, StartCars );
	}

	public override void OnUnloaded()
	{
		foreach ( var pair in _placed ) if ( pair.Value != null ) RemoveProp( pair.Value );
		_placed.Clear();
		foreach ( var pair in _zones ) if ( pair.Value != null ) pair.Value.Destroy();
		_zones.Clear();
		ClearCars();
		foreach ( var p in Players ) if ( _placing.ContainsKey( p.SteamId ) ) StopPlacing( p );
		_placing.Clear();
	}

	bool Spawn( EnkazYeri y )
	{
		var prop = SpawnProp( y.Model, new Vector3( y.X, y.Y, y.Z ), y.Yaw, true, y.Pitch, y.Roll );
		if ( prop == null ) { Log.Warning( $"[EnkazYol] {y.Model} could not be put: is the addon published?" ); return false; }
		_placed[y.Id] = prop;
		DropZone( y.Id );
		var zone = Zone( y );
		if ( zone != null ) _zones[y.Id] = zone;
		return true;
	}

	/// <summary>The game's own no-build zone around a model: a piece is refused there, and a red line shows it to who holds one.
	/// null: that rule is off.</summary>
	GameObject Zone( EnkazYeri y )
	{
		var k = Kind( y.Kind );
		if ( k == null ) return null;
		var margin = k.Car ? _config.CarNoBuild : _config.BuildingNoBuild;
		if ( margin < 0f ) return null;
		var half = k.Car ? k.Length / 2f : MathF.Sqrt( k.Length * k.Length + k.Width * k.Width ) / 2f;
		var go = new GameObject( true, "enkaz_nobuild" );
		go.WorldPosition = new Vector3( y.X, y.Y, y.Z );
		var zone = go.Components.Create<NoPlacementZone>();
		zone.Radius = (half + margin) * Meter;
		go.NetworkSpawn();
		return go;
	}

	void DropZone( int id )
	{
		if ( _zones.ContainsKey( id ) && _zones[id] != null ) _zones[id].Destroy();
		_zones.Remove( id );
	}

	// ------------------------------------------------------------------ placing for good
	void OnProp( ChatCommand cmd )
	{
		var p = cmd.Player;
		var a = (cmd.Arg( 0 ) ?? "").ToLowerInvariant();
		if ( a == "" || a == "menu" ) { Menu( p ); return; }
		if ( a == "dur" || a == "stop" ) { EndPlacing( p ); Reply( p, T( p, "Placing is over.", "Yerleştirme bitti." ) ); return; }
		if ( a == "sil" || a == "kaldir" || a == "kaldır" || a == "remove" ) { Remove( p, Target( p ) ); return; }
		if ( a == "liste" || a == "list" )
		{
			if ( _data.Placed.Count == 0 ) { Reply( p, T( p, "Nothing is placed yet.", "Henüz yerleştirilen bir şey yok." ) ); return; }
			foreach ( var y in _data.Placed )
			{
				var at = new Vector3( y.X, y.Y, y.Z );
				Reply( p, $"#{y.Id} {KindName( p, y.Kind )}: {MapCell( at )}, {Meters( p.WorldPosition, at ):0} m" );
			}
			return;
		}
		if ( a == "yukselt" || a == "yükselt" || a == "raise" )
		{
			var y = Target( p );
			int cm = 0;
			if ( !int.TryParse( cmd.Arg( 1 ) ?? "", out cm ) || cm == 0 ) { Reply( p, T( p, "Centimeters up, or down with a minus: /prop yukselt -50", "Kaç santim yukarı, eksiyle aşağı: /prop yukselt -50" ) ); return; }
			if ( y == null ) { Reply( p, T( p, "Look at a placed prop first.", "Önce yerleştirilen bir modele bak." ) ); return; }
			y.Z += cm / 100f * Meter;
			SaveData( _data );
			if ( _placed.ContainsKey( y.Id ) && _placed[y.Id] != null ) RemoveProp( _placed[y.Id] );
			_placed.Remove( y.Id );
			Spawn( y );
			Reply( p, T( p, $"{KindName( p, y.Kind )} moved by {cm} cm.", $"{KindName( p, y.Kind )} {cm} cm oynatıldı." ) );
			return;
		}
		var kind = Kind( a );
		if ( kind == null ) { Menu( p ); return; }
		var model = kind.Models[Game.Random.Int( 0, kind.Models.Count - 1 )];
		_placing[p.SteamId] = model;
		StartPlacing( p, new PluginPlacing { Model = model, Label = KindName( p, kind.Id ), Color = "#9be15d", Reach = 100f } );
		Reply( p, T( p, "Empty your hands. Click: place it for good. Wheel: turn. R: raise or tilt with the wheel. X: undo. Right click: remove. /prop dur: done.",
			"Elin boş olsun. Sol tık: kalıcı koy. Tekerlek: çevir. R: tekerlekle yükselt/eğ. X: geri al. Sağ tık: baktığını sil. /prop dur: bitir." ) );
	}

	void Menu( RustPlayer p )
	{
		var menu = new PluginMenu { Title = T( p, "Buildings and cars", "Binalar ve arabalar" ), Icon = "apartment",
			Text = T( p, "Pick one, then click where it goes. It stays after a restart.", "Birini seç, koyacağın yere tıkla. Sunucu yeniden başlasa da kalır." ) };
		foreach ( var k in _config.Models )
			menu.Buttons.Add( new PluginMenuButton { Label = KindName( p, k.Id ), Command = "/prop " + k.Id, Icon = k.Car ? "directions_car" : "apartment",
				Group = k.Car ? T( p, "Cars", "Arabalar" ) : T( p, "Buildings", "Binalar" ), Note = $"{k.Length:0} × {k.Width:0} m" } );
		menu.Buttons.Add( new PluginMenuButton { Label = T( p, "Remove the one I look at", "Baktığımı sil" ), Command = "/prop sil", Icon = "delete", Bottom = true } );
		menu.Buttons.Add( new PluginMenuButton { Label = T( p, "Draw the road cars again", "Yoldaki arabaları yenile" ), Command = "/araba yenile", Icon = "casino", Bottom = true } );
		ShowMenu( p, menu );
	}

	public override void OnPlaced( RustPlayer player, Vector3 position, float yaw, float pitch, float roll )
	{
		if ( !_placing.ContainsKey( player.SteamId ) || !IsAdmin( player ) ) return;
		var model = _placing[player.SteamId];
		var kind = "";
		foreach ( var k in _config.Models ) if ( k.Models.Contains( model ) ) kind = k.Id;
		var y = new EnkazYeri { Id = _data.NextId, Model = model, Kind = kind, X = position.x, Y = position.y, Z = position.z, Yaw = yaw, Pitch = pitch, Roll = roll };
		if ( !Spawn( y ) ) { Reply( player, T( player, "The model could not be put: is the addon published?", "Model konamadı: addon yayınlandı mı?" ) ); return; }
		_data.NextId++;
		_data.Placed.Add( y );
		SaveData( _data );
		_last[player.SteamId] = y.Id;
		Puts( $"{player.DisplayName} placed {model} at {MapCell( position )}" );
	}

	public override void OnPlacingKey( RustPlayer player, string key )
	{
		if ( !_placing.ContainsKey( player.SteamId ) || !IsAdmin( player ) ) return;
		if ( key == "remove" ) Remove( player, Target( player ) );
		else if ( key == "undo" ) { if ( _last.ContainsKey( player.SteamId ) ) Remove( player, ById( _last[player.SteamId] ) ); }
		else if ( key == "menu" ) { EndPlacing( player ); Menu( player ); }
	}

	public override void OnPlayerDisconnected( RustPlayer player ) => _placing.Remove( player.SteamId );

	void EndPlacing( RustPlayer p )
	{
		if ( _placing.Remove( p.SteamId ) ) StopPlacing( p );
	}

	EnkazYeri ById( int id )
	{
		foreach ( var y in _data.Placed ) if ( y.Id == id ) return y;
		return null;
	}

	/// <summary>The placed prop a player looks at, within 100 m; null: none.</summary>
	EnkazYeri Target( RustPlayer p )
	{
		var aim = Aim( p, 100f );
		if ( aim == null || aim.Target == null ) return null;
		foreach ( var y in _data.Placed )
		{
			if ( !_placed.ContainsKey( y.Id ) || _placed[y.Id] == null ) continue;
			if ( aim.Target == _placed[y.Id] || aim.Target.Root == _placed[y.Id] ) return y;
		}
		return null;
	}

	void Remove( RustPlayer p, EnkazYeri y )
	{
		if ( y == null ) { Reply( p, T( p, "Look at a placed prop first.", "Önce yerleştirilen bir modele bak." ) ); return; }
		if ( _placed.ContainsKey( y.Id ) && _placed[y.Id] != null ) RemoveProp( _placed[y.Id] );
		_placed.Remove( y.Id );
		DropZone( y.Id );
		_data.Placed.Remove( y );
		SaveData( _data );
		Reply( p, T( p, $"{KindName( p, y.Kind )} removed.", $"{KindName( p, y.Kind )} silindi." ) );
	}

	EnkazModel Kind( string id )
	{
		foreach ( var k in _config.Models ) if ( k.Id == id && k.Models.Count > 0 ) return k;
		return null;
	}

	string KindName( RustPlayer p, string id )
	{
		foreach ( var k in _config.Models ) if ( k.Id == id ) return T( p, k.English, k.Turkish );
		return id;
	}

	// ------------------------------------------------------------------ cars along the road
	void OnCars( ChatCommand cmd )
	{
		var p = cmd.Player;
		var a = (cmd.Arg( 0 ) ?? "").ToLowerInvariant();
		if ( a == "yenile" || a == "refresh" )
		{
			SpawnCars();
			Reply( p, T( p, $"{_cars.Count} cars are drawn again along the road.", $"Yol kenarına yeniden {_cars.Count} araba dağıtıldı." ) );
		}
		else if ( a == "git" || a == "go" )
		{
			if ( _cars.Count == 0 ) { Reply( p, T( p, "There are no cars.", "Araba yok." ) ); return; }
			_goTo = (_goTo + 1) % _cars.Count;
			if ( _cars[_goTo] != null ) p.Teleport( _cars[_goTo].WorldPosition + Vector3.Up * 6f * Meter );
		}
		else if ( a == "kapat" || a == "off" )
		{
			_config.Cars = 0;
			SaveConfig( _config );
			ClearCars();
			Reply( p, T( p, "The road cars are off.", "Yol arabaları kapatıldı." ) );
		}
		else if ( a == "ac" || a == "aç" || a == "on" )
		{
			if ( _config.Cars <= 0 ) _config.Cars = 28;
			SaveConfig( _config );
			SpawnCars();
			Reply( p, T( p, $"{_cars.Count} cars along the road.", $"Yol kenarında {_cars.Count} araba var." ) );
		}
		else Reply( p, T( p, $"{_cars.Count} cars along the road. /araba yenile | git | ac | kapat", $"Yol kenarında {_cars.Count} araba var. /araba yenile | git | ac | kapat" ) );
	}

	void ClearCars()
	{
		_round++;
		ClearCrates();
		foreach ( var c in _cars ) if ( c != null ) RemoveProp( c );
		_cars.Clear();
		_carSpots.Clear();
		foreach ( var z in _carZones ) if ( z != null ) z.Destroy();
		_carZones.Clear();
	}

	/// <summary>For the crates: where each car stands, its yaw and its kind, same order as _cars.</summary>
	readonly List<EnkazYeri> _carSpots = new List<EnkazYeri>();

	/// <summary>At the start: the cars of last time where they were; the first time, a draw.</summary>
	void StartCars()
	{
		if ( _config.Cars <= 0 ) return;
		if ( _data.Cars.Count == 0 ) { SpawnCars(); return; }
		ClearCars();
		foreach ( var s in _data.Cars ) PutCar( s );
		Puts( $"{_cars.Count} of {_data.Cars.Count} cars are back along the road, {_carZones.Count + _zones.Count} no-build zones" );
		Crates( _round );
	}

	bool PutCar( EnkazYeri s )
	{
		var prop = SpawnProp( s.Model, new Vector3( s.X, s.Y, s.Z ), s.Yaw, true, s.Pitch, s.Roll );
		if ( prop == null ) return false;
		_cars.Add( prop );
		_carSpots.Add( s );
		var zone = Zone( s );
		if ( zone != null ) _carZones.Add( zone );
		return true;
	}

	void SpawnCars()
	{
		ClearCars();
		if ( _config.Cars <= 0 || _carKinds.Count == 0 || _road.Count < 10 ) return;
		var refused = 0;
		for ( var tries = 0; tries < _config.Cars * 25 && _cars.Count < _config.Cars; tries++ )
			if ( !TryCar() ) refused++;
		_data.Cars.Clear();
		foreach ( var s in _carSpots ) _data.Cars.Add( s );
		SaveData( _data );
		Puts( $"{_cars.Count} cars along the road ({refused} places refused), {_carZones.Count + _zones.Count} no-build zones" );
		Crates( _round );
	}

	EnkazModel DrawKind()
	{
		var all = 0f;
		foreach ( var k in _carKinds ) all += k.Weight;
		var at = Game.Random.Float( 0f, all );
		foreach ( var k in _carKinds )
		{
			at -= k.Weight;
			if ( at <= 0f ) return k;
		}
		return _carKinds[0];
	}

	bool TryCar()
	{
		var i = Game.Random.Int( 0, _road.Count - 1 );
		var a = _road[i];
		foreach ( var s in _carSpots ) if ( Flat( a, new Vector3( s.X, s.Y, 0f ) ) < _config.CarSpacing ) return false;
		foreach ( var p in Players ) if ( Flat( a, p.WorldPosition ) < 30f ) return false;
		var kind = DrawKind();
		var way = (_road[(i + 1) % _road.Count] - a).WithZ( 0f ).Normal;
		var side = Game.Random.Int( 0, 1 ) == 0 ? 1f : -1f;
		var turn = Game.Random.Float( -35f, 35f );
		// the road is 10 m wide: half of it, then half of the car as it is turned
		var rad = MathF.Abs( turn ) * MathF.PI / 180f;
		var half = MathF.Sin( rad ) * kind.Length / 2f + MathF.Cos( rad ) * kind.Width / 2f;
		var off = 5.3f + half + Game.Random.Float( 0f, 4f );
		var road = Ground( a.WithZ( 60000f ) );
		if ( road == null ) return false;
		var mid = a + new Vector3( way.y, -way.x, 0f ) * side * off * Meter;
		var yaw = MathF.Atan2( way.y, way.x ) * 180f / MathF.PI + turn + (Game.Random.Int( 0, 1 ) == 0 ? 0f : 180f);
		var rot = Rotation.FromYaw( yaw );
		var f = rot.Forward * kind.Length * 0.4f * Meter;
		var l = rot.Left * kind.Width * 0.4f * Meter;
		// the ground just under the height of the road: a roof, a tree or a cliff is far from it
		var c = Near( mid, road.Value ); var f1 = Near( mid + f, road.Value ); var b1 = Near( mid - f, road.Value );
		var l1 = Near( mid + l, road.Value ); var r1 = Near( mid - l, road.Value );
		if ( c == null || f1 == null || b1 == null || l1 == null || r1 == null ) return false;
		var up = (f1.Value - b1.Value) / (kind.Length * 0.8f * Meter);
		var lean = (l1.Value - r1.Value) / (kind.Width * 0.8f * Meter);
		var steep = MathF.Tan( _config.MaxSlope * MathF.PI / 180f );
		if ( MathF.Abs( up ) > steep || MathF.Abs( lean ) > steep ) return false;
		// a hump or a hole in the middle: it would float or sink
		if ( MathF.Abs( c.Value - (f1.Value + b1.Value) / 2f ) > 0.3f * Meter || MathF.Abs( c.Value - (l1.Value + r1.Value) / 2f ) > 0.3f * Meter ) return false;
		var z = (c.Value + (f1.Value + b1.Value + l1.Value + r1.Value) / 4f) / 2f;
		if ( !Clear( mid.WithZ( z ), rot, kind, up, lean ) ) return false;
		var spot = new EnkazYeri { Kind = kind.Id, Model = kind.Models[Game.Random.Int( 0, kind.Models.Count - 1 )], X = mid.x, Y = mid.y, Z = z - 0.04f * Meter,
			Yaw = yaw, Pitch = -MathF.Atan( up ) * 180f / MathF.PI, Roll = MathF.Atan( lean ) * 180f / MathF.PI };
		return PutCar( spot );
	}

	/// <summary>Nothing stands where the car goes: rays through its box, 1 m over the ground, along it and across it.</summary>
	bool Clear( Vector3 at, Rotation rot, EnkazModel kind, float up, float lean )
	{
		var hl = (kind.Length / 2f + 0.5f) * Meter;
		var hw = (kind.Width / 2f + 0.4f) * Meter;
		var fwd = rot.Forward + Vector3.Up * up;
		var left = rot.Left + Vector3.Up * lean;
		var mid = at + Vector3.Up * 1f * Meter;
		for ( var s = -1; s <= 1; s++ )
		{
			if ( Blocked( mid + left * hw * s - fwd * hl, mid + left * hw * s + fwd * hl ) ) return false;
			if ( Blocked( mid + fwd * hl * s - left * hw, mid + fwd * hl * s + left * hw ) ) return false;
		}
		return !Blocked( mid - fwd * hl - left * hw, mid + fwd * hl + left * hw ) && !Blocked( mid - fwd * hl + left * hw, mid + fwd * hl - left * hw );
	}

	bool Blocked( Vector3 from, Vector3 to ) =>
		Scene.Trace.Ray( from, to ).WithoutTags( "player", "trigger", "hostilebot", "animal", "ragdoll" ).Run().Hit;

	/// <summary>The first thing under a point, however high; null: nothing.</summary>
	float? Ground( Vector3 from )
	{
		var tr = Scene.Trace.Ray( from, from.WithZ( -5000f ) ).WithoutTags( "player", "trigger", "hostilebot", "animal", "ragdoll" ).Run();
		if ( !tr.Hit ) return null;
		return tr.HitPosition.z;
	}

	/// <summary>The ground of a point within 3 m of a height; null when it is higher or lower, or under something.</summary>
	float? Near( Vector3 at, float height )
	{
		var g = Ground( at.WithZ( height + 40f * Meter ) );
		if ( g == null || MathF.Abs( g.Value - height ) > 3f * Meter ) return null;
		return g;
	}

	float Flat( Vector3 a, Vector3 b ) => (a - b).WithZ( 0f ).Length / Meter;

	// ------------------------------------------------------------------ crates
	/// <summary>Draws the crates, and again every CrateMinutes; the old ones go just before.</summary>
	void Crates( int round )
	{
		if ( round != _round ) return;
		ClearCrates();
		var seconds = Math.Max( 1f, _config.CrateMinutes ) * 60f;
		var count = 0;
		foreach ( var s in _carSpots )
		{
			if ( Game.Random.Float( 0f, 1f ) >= _config.CrateChance ) continue;
			var kind = Kind( s.Kind );
			if ( kind == null ) continue;
			if ( Crate( s, kind, seconds - 5f ) ) count++;
		}
		Puts( $"{count} crates beside the cars" );
		After( seconds, () => Crates( round ) );
	}

	/// <summary>Takes every crate of ours away, those left by an earlier run of the plugin too: they outlive a reload, and
	/// new ones would come on top of them.</summary>
	void ClearCrates()
	{
		var old = new List<GameObject>();
		foreach ( var c in Scene.GetAllComponents<ItemContainer>() )
			if ( c.DisplayName == CrateTitle && c.GameObject != null ) old.Add( c.GameObject );
		foreach ( var g in old ) g.Destroy();
		if ( old.Count > 0 ) Puts( $"{old.Count} old crates taken away" );
	}

	bool Crate( EnkazYeri s, EnkazModel kind, float seconds )
	{
		if ( _config.Crates.Count == 0 ) return false;
		var pick = Game.Random.Int( 0, _config.Crates.Count - 1 );
		var model = ""; List<EnkazLoot> loot = null;
		foreach ( var pair in _config.Crates )
		{
			if ( pick == 0 ) { model = pair.Key; loot = pair.Value; }
			pick--;
		}
		if ( loot == null || loot.Count == 0 ) return false;
		var rot = Rotation.FromYaw( s.Yaw );
		var car = new Vector3( s.X, s.Y, s.Z );
		for ( var i = 0; i < 6; i++ )
		{
			// beside it, or in front of it or behind it
			var way = Game.Random.Int( 0, 1 ) == 0 ? 1f : -1f;
			var at = Game.Random.Int( 0, 2 ) > 0
				? car + rot.Left * way * (kind.Width / 2f + 0.9f) * Meter + rot.Forward * Game.Random.Float( -0.3f, 0.3f ) * kind.Length * Meter
				: car + rot.Forward * way * (kind.Length / 2f + 1f) * Meter;
			var z = Near( at, s.Z );
			if ( z == null || MathF.Abs( z.Value - s.Z ) > 1.2f * Meter ) continue;
			// nothing there already: two rays across its place, 45 cm over the ground
			var over = at.WithZ( z.Value + 0.45f * Meter );
			var x = rot.Forward * 0.6f * Meter; var y = rot.Left * 0.6f * Meter;
			if ( Blocked( over - x, over + x ) || Blocked( over - y, over + y ) ) continue;
			var box = SpawnLootBag( at.WithZ( z.Value + 5f ), CrateTitle, "", seconds, Math.Max( 4, _config.CrateSlots ), model );
			if ( box == null ) return false;
			// the list in another order each time, until the crate has its share
			var left = new List<EnkazLoot>();
			foreach ( var l in loot ) if ( ItemDatabase.Find( l.Item ?? "" ) != null ) left.Add( l );
			var given = 0;
			var most = Math.Max( 1, _config.CrateMaxItems );
			while ( left.Count > 0 && given < most )
			{
				var n = Game.Random.Int( 0, left.Count - 1 );
				var l = left[n];
				left.RemoveAt( n );
				// the last one comes for sure: no crate is empty
				if ( Game.Random.Float( 0f, 1f ) >= l.Chance && (given > 0 || left.Count > 0) ) continue;
				var amount = Game.Random.Int( l.Min, Math.Max( l.Min, l.Max ) ) * _config.CrateAmount;
				Give( box, l.Item, Math.Max( 1, (int)MathF.Round( amount ) ) );
				given++;
			}
			return true;
		}
		return false;
	}

	/// <summary>English or Turkish, as the player chose with the Dil plugin (/lang).</summary>
	string T( RustPlayer p, string english, string turkish )
	{
		if ( p == null ) return english;
		var lang = CallPlugin( "Dil", "lang", p.SteamId );
		return lang == "tr" ? turkish : english;
	}
}
