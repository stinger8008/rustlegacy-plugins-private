// BtrDevriye (BTR Patrol): a BTR-82A armoured car that drives around the island with 4 soldiers walking beside it.
// - Its 8 wheels turn as it drives, the front ones steer, and its turret and 30 mm gun turn to whoever it watches.
// - A player who comes within WarnMeters gets a warning with a countdown: still there after WarnSeconds (10), they are shot.
//   Players at home (a building piece over their head) are left alone, unless they were already its target when they went in.
//   Whoever hits the BTR or one of its soldiers is shot at once. Out of sight for ForgetSeconds, they are forgotten.
// - The turret fires 30 mm bursts at range and the coaxial machine gun up close; the soldiers join the same fight.
//   In a fight it moves: by turns it closes in, backs off along the road (in reverse if need be) or holds, and stops before what is in its way.
//   Its warning is a loudspeaker announcement (sounds/btr82/btr82_warn.sound) heard around it.
// - It drives slowly along the island's road (the loop of 36 road pieces), on its right side, at a soldier's walk.
//   The soldiers walk beside it; it stops while it warns or fights, and waits for them when they fall behind.
// - On its way it shoots the zombies near it (machine gun); a zombie it kills drops no loot.
// - Destroyed, it explodes like the Apache: blasts, fire, burning crates that open once they cool. A new one comes after RespawnMinutes.
// - Path "road" (default): the road. Path "points": the points an admin puts down with /btr point add, in order.
// Models and sounds: models/btr82/* and sounds/btr82/* in the Workshop addon (from the LVS BTR-82 addon, Bogdan).
// Admin: /btr (where is it) | /btr here | /btr stop | /btr point add <name> | /btr point remove | /btr points | /btr info
// Turkish: /btr burada | dur | nokta ekle | nokta sil | noktalar. Texts: English or Turkish (Dil plugin, /lang).
// Install: plugins/BtrDevriye.cs, "BtrDevriye" in enabled.txt. Settings: plugins/config/BtrDevriye.json.
// Script engine rules: test objects with != null, no static fields that change, callbacks with one parameter at most.
using RustLegacy;

public class BtrPoint
{
	public string Name { get; set; } = "";
	public Vector3 Position { get; set; }
}

public class BtrLoot
{
	public string Item { get; set; } = "";
	public int Min { get; set; } = 1;
	public int Max { get; set; } = 1;
	/// <summary>0 to 1: the chance it goes into a crate.</summary>
	public float Chance { get; set; } = 1f;
}

public class BtrDevriyeConfig
{
	public bool Enabled { get; set; } = true;
	public string BodyModel { get; set; } = "models/btr82/btr82_body.vmdl";
	public string TurretModel { get; set; } = "models/btr82/btr82_turret.vmdl";
	public string GunModel { get; set; } = "models/btr82/btr82_gun.vmdl";
	public string WheelModel { get; set; } = "models/btr82/btr82_wheel.vmdl";
	public float ModelScale { get; set; } = 1f;
	/// <summary>1 or -1: flip it if the wheels look like they turn backwards.</summary>
	public float WheelSpinSign { get; set; } = 1f;

	public string EngineSound { get; set; } = "sounds/btr82/btr82_engine.sound";
	public float EngineMeters { get; set; } = 150f;
	public string CannonSound { get; set; } = "sounds/btr82/btr82_cannon.sound";
	public string MachineGunSound { get; set; } = "sounds/btr82/btr82_pkt.sound";
	/// <summary>The loudspeaker announcement, played at the BTR (heard around it) when it warns someone.</summary>
	public string WarnSound { get; set; } = "sounds/btr82/btr82_warn.sound";
	public float WarnSoundMeters { get; set; } = 120f;
	/// <summary>Seconds between two announcements, however many players it warns.</summary>
	public float WarnSoundEverySeconds { get; set; } = 8f;

	/// <summary>Players on the server before it comes out.</summary>
	public int MinPlayers { get; set; } = 1;
	public float RespawnMinutes { get; set; } = 30f;
	/// <summary>"road": along the island's road. "points": the admin's route points (/btr point add), in order.</summary>
	public string Path { get; set; } = "road";
	/// <summary>Meters right of the road's middle.</summary>
	public float RoadSideMeters { get; set; } = 2f;
	/// <summary>Meters a second on the road: 3.5 is about 13 km/h (1.5 for soldiers walking beside it).</summary>
	public float Speed { get; set; } = 3.5f;
	public float TurnDegreesPerSecond { get; set; } = 30f;
	/// <summary>Seconds it waits at each route point ("points" only).</summary>
	public float StopSeconds { get; set; } = 8f;

	public float WarnMeters { get; set; } = 50f;
	public float WarnSeconds { get; set; } = 10f;
	/// <summary>true: only players with a gun in hand are warned; false: everyone who comes close.</summary>
	public bool OnlyArmed { get; set; } = false;
	public float SightMeters { get; set; } = 110f;
	/// <summary>Shot at from inside a base (a roof over the shooter): it backs away from them, firing, for FleeSeconds
	/// or until it is FleeMeters away, at FleeSpeed m/s.</summary>
	public float FleeSeconds { get; set; } = 25f;
	public float FleeMeters { get; set; } = 70f;
	public float FleeSpeed { get; set; } = 4f;
	public float ForgetSeconds { get; set; } = 30f;

	/// <summary>Health as "how many M4 bullets": half of the Apache's body (300). Bullets do BulletScale of their damage to its armour, explosives ExplosionScale.</summary>
	public float HealthHitsM4 { get; set; } = 150f;
	public float BulletScale { get; set; } = 1f;

	/// <summary>In a fight it does not stand still: by turns it closes in, backs off or holds, FightSpeed m/s,
	/// every FightMoveMinSeconds to FightMoveMaxSeconds, and keeps out of what is in its way.</summary>
	public bool FightMoves { get; set; } = true;
	public float FightSpeed { get; set; } = 4f;
	public float FightMoveMinSeconds { get; set; } = 3f;
	public float FightMoveMaxSeconds { get; set; } = 7f;
	public float FightCloseMeters { get; set; } = 18f;
	public float MeleeScale { get; set; } = 0f;
	public float ExplosionScale { get; set; } = 3f;
	public float FallbackBulletDamage { get; set; } = 30f;

	/// <summary>30 mm cannon: shots per burst (one burst = the sound, 1.5 s), pause, damage as M4 bullets, chance to hit, range.</summary>
	public int CannonShots { get; set; } = 9;
	public float CannonPauseSeconds { get; set; } = 4f;
	public float CannonDamageOfM4 { get; set; } = 0.8f;
	public float CannonHitChance { get; set; } = 0.08f;
	public float CannonMeters { get; set; } = 110f;
	/// <summary>Coaxial machine gun: used within this many meters, between the cannon's bursts.</summary>
	public float MachineGunMeters { get; set; } = 45f;
	public int MachineGunShots { get; set; } = 14;
	public float MachineGunPauseSeconds { get; set; } = 2.5f;
	public float MachineGunDamageOfM4 { get; set; } = 0.4f;
	public float MachineGunHitChance { get; set; } = 0.12f;
	public float TurretDegreesPerSecond { get; set; } = 70f;
	public string TracerModel { get; set; } = "models/apache/tracer.vmdl";
	public float TracerScale { get; set; } = 1.2f;

	/// <summary>Soldiers walking beside it, 0 to 4.</summary>
	public int Escorts { get; set; } = 0;
	public string EscortName { get; set; } = "BTR Soldier";
	/// <summary>"guard": they walk to their place beside the BTR. "fighter": they run to it.</summary>
	public string EscortBehavior { get; set; } = "guard";
	/// <summary>It waits when a soldier is this many meters from its place.</summary>
	public float EscortWaitMeters { get; set; } = 12f;
	public float EscortHealth { get; set; } = 150f;
	public float EscortAccuracy { get; set; } = 0.45f;
	/// <summary>Meters around the BTR where the soldiers fight.</summary>
	public float EscortRange { get; set; } = 40f;
	public float EscortRespawnMinutes { get; set; } = 5f;
	public Dictionary<string, int> EscortKit { get; set; } = new Dictionary<string, int>
	{
		["Kevlar Helmet"] = 1, ["Kevlar Vest"] = 1, ["Kevlar Pants"] = 1, ["M4"] = 1, ["556 Ammo"] = 180,
	};

	public int Crates { get; set; } = 2;
	public int CrateSlots { get; set; } = 12;
	public int ItemsPerCrateMin { get; set; } = 3;
	public int ItemsPerCrateMax { get; set; } = 5;
	public float WreckMinutes { get; set; } = 10f;
	/// <summary>Seconds the crates burn before they can be opened (as the Apache's).</summary>
	public float CrateFireSeconds { get; set; } = 20f;
	public string ExplosionSound { get; set; } = "sounds/apache/plane_explosion_1.sound";

	/// <summary>What the explosion costs the players' PCs (a weak one stuttered). The first blast always shows; ExtraBlasts more follow, BlastGapSeconds apart (0 to 5).</summary>
	public int ExtraBlasts { get; set; } = 2;
	public float BlastGapSeconds { get; set; } = 0.35f;
	/// <summary>Particles of the fireball (0: none, 200 at most), size of the metal debris and of the dust (0: none, 3 at most).</summary>
	public int FireballParticles { get; set; } = 40;
	public float DebrisScale { get; set; } = 1.5f;
	public float DustScale { get; set; } = 1.5f;
	/// <summary>Only players this near get the explosion's particles.</summary>
	public float EffectMeters { get; set; } = 400f;
	/// <summary>Width of the fire on the wreck and on each crate. FireClings: small flames all over them and on the ground, prettier but
	/// up to 36 particle systems for the wreck and 12 for each crate, in place of 6 and 5.</summary>
	public float WreckFireMeters { get; set; } = 2.5f;
	public float CrateFireMeters { get; set; } = 0.8f;
	public bool FireClings { get; set; } = false;
	/// <summary>Volumetric smoke around the wreck: how wide (0: none), and for how many seconds.</summary>
	public float WreckSmokeMeters { get; set; } = 10f;
	public float WreckSmokeSeconds { get; set; } = 20f;
	/// <summary>The crates appear, and open, one after the other, this many seconds apart (0 to 0.5).</summary>
	public float CrateGapSeconds { get; set; } = 0.25f;

	/// <summary>It shoots the zombies within ZombieMeters while it drives; the ones it kills drop nothing.</summary>
	public bool KillZombies { get; set; } = true;
	public float ZombieMeters { get; set; } = 45f;
	public float ZombieHitChance { get; set; } = 0.6f;
	public float ZombieDamageOfM4 { get; set; } = 1.5f;
	public bool ZombieLoot { get; set; } = false;
	public List<BtrLoot> Loot { get; set; } = new List<BtrLoot>
	{
		new BtrLoot { Item = "M4", Chance = 0.35f },
		new BtrLoot { Item = "MP5A4", Chance = 0.4f },
		new BtrLoot { Item = "P250", Chance = 0.4f },
		new BtrLoot { Item = "556 Ammo", Min = 60, Max = 150, Chance = 0.7f },
		new BtrLoot { Item = "9mm Ammo", Min = 60, Max = 150, Chance = 0.6f },
		new BtrLoot { Item = "Kevlar Vest", Chance = 0.3f },
		new BtrLoot { Item = "Kevlar Helmet", Chance = 0.3f },
		new BtrLoot { Item = "Explosive Charge", Min = 1, Max = 2, Chance = 0.2f },
		new BtrLoot { Item = "F1 Grenade", Min = 1, Max = 3, Chance = 0.35f },
		new BtrLoot { Item = "Large Medkit", Min = 1, Max = 2, Chance = 0.5f },
		new BtrLoot { Item = "Low Quality Metal", Min = 10, Max = 30, Chance = 0.6f },
	};

	public List<BtrPoint> Route { get; set; } = new List<BtrPoint>();
	public string Icon { get; set; } = "local_shipping";
	public string Color { get; set; } = "#c9a227";
}

public class BtrWarning
{
	public float At { get; set; }
}

public class BtrEscort
{
	public HostileBot Bot;
	public int Slot;
	public float BackAt;
	public Vector3 LastGoTo;
}

public class BtrDevriye : RustPlugin
{
	const float Meter = 39.37f;
	const float Step = 0.25f;
	const string CrateModel = "models/legacy/weaponlootbox/weaponlootbox.vmdl";
	const string SmallModel = "models/legacy/meteor/meteor.vmdl";
	const float WheelRadius = 25f;

	// the model's parts, in its own frame (X forward, Y left, Z up, inches, before scale)
	readonly Vector3 _turretAt = new Vector3( 36.43f, 0f, 80.29f );
	readonly Vector3 _gunAt = new Vector3( 16.51f, 5.34f, 103.83f );
	readonly Vector3 _muzzle = new Vector3( 128.84f, -1.76f, 100.78f );
	readonly Vector3 _coax = new Vector3( 43.49f, -24.27f, 107.13f );
	readonly float[] _axles = { 87.06f, 28.51f, -40.47f, -99.02f };
	const float WheelY = 49.14f;
	const float WheelZ = 24.65f;
	// the soldiers' places beside it, meters (X ahead, Y left)
	readonly Vector3[] _slots = { new Vector3( 1f, 6f, 0f ), new Vector3( 1f, -6f, 0f ), new Vector3( -9f, 6f, 0f ), new Vector3( -9f, -6f, 0f ) };

	// the middle of the island's road, every 10 m (x,y in inches), read from models/legacy/road/road_000..035
	const string RoadLine = "56007,13218;56148,12851;56273,12477;56389,12101;56476,11717;56513,11326;56509,10932;56476,10540;56433,10149;56391,9757;56349,9366;56308,8974;56267,8583;56227,8191;56189,7799;56159,7407;56141,7013;56137,6620;56142,6226;56151,5832;56157,5439;56158,5045;56154,4651;56144,4258;56135,3864;56134,3471;56144,3077;56164,2684;56193,2291;56229,1899;56274,1508;56327,1118;56393,730;56468,343;56548,-42;56629,-427;56706,-813;56782,-1200;56858,-1586;56933,-1972;57007,-2359;57079,-2746;57149,-3134;57212,-3522;57262,-3913;57295,-4305;57308,-4698;57307,-5092;57299,-5486;57288,-5879;57277,-6273;57271,-6666;57276,-7060;57296,-7453;57327,-7846;57365,-8238;57402,-8629;57435,-9022;57463,-9415;57488,-9807;57514,-10200;57540,-10593;57567,-10986;57592,-11379;57614,-11772;57636,-12165;57661,-12558;57689,-12951;57718,-13343;57747,-13736;57774,-14129;57800,-14521;57821,-14915;57839,-15308;57861,-15701;57904,-16092;57993,-16475;58142,-16838;58360,-17165;58643,-17438;58956,-17676;59281,-17899;59602,-18126;59907,-18375;60190,-18648;60454,-18941;60706,-19243;60959,-19545;61219,-19840;61489,-20127;61772,-20401;62066,-20662;62368,-20915;62674,-21162;62982,-21408;63286,-21658;63585,-21913;63880,-22175;64169,-22442;64451,-22716;64726,-22998;64988,-23292;65234,-23599;65462,-23920;65679,-24248;65891,-24580;66099,-24915;66302,-25252;66496,-25594;66670,-25947;66793,-26321;66848,-26709;66830,-27102;66744,-27485;66615,-27857;66460,-28219;66289,-28574;66107,-28923;65918,-29268;65720,-29608;65509,-29941;65280,-30261;65036,-30570;64781,-30870;64519,-31164;64253,-31453;63982,-31739;63709,-32023;63435,-32305;63159,-32586;62881,-32865;62598,-33139;62310,-33407;62016,-33669;61720,-33928;61419,-34183;61116,-34434;60811,-34682;60503,-34928;60195,-35173;59889,-35421;59584,-35670;59279,-35919;58972,-36165;58661,-36406;58346,-36643;58029,-36877;57710,-37108;57389,-37336;57064,-37558;56734,-37772;56399,-37978;56059,-38177;55714,-38367;55366,-38550;55016,-38730;54665,-38909;54312,-39085;53957,-39254;53599,-39418;53239,-39578;52879,-39735;52517,-39891;52154,-40044;51789,-40190;51421,-40330;51050,-40462;50676,-40585;50298,-40696;49916,-40789;49530,-40869;49143,-40942;48757,-41017;48372,-41100;47989,-41191;47608,-41289;47227,-41390;46847,-41492;46466,-41593;46086,-41694;45705,-41796;45326,-41899;44945,-42001;44564,-42099;44181,-42189;43795,-42268;43407,-42336;43017,-42390;42625,-42426;42232,-42443;41838,-42448;41445,-42445;41051,-42440;40657,-42434;40264,-42422;39872,-42389;39487,-42310;39127,-42153;38806,-41926;38531,-41646;38288,-41336;38059,-41016;37835,-40692;37612,-40368;37387,-40045;37164,-39720;36942,-39395;36722,-39069;36501,-38743;36282,-38416;36067,-38086;35857,-37753;35652,-37417;35451,-37078;35253,-36738;35058,-36396;34867,-36052;34681,-35705;34507,-35352;34360,-34987;34252,-34608;34184,-34221;34157,-33828;34165,-33435;34190,-33042;34226,-32650;34277,-32260;34351,-31873;34448,-31492;34567,-31116;34705,-30748;34858,-30385;35025,-30029;35212,-29682;35423,-29350;35652,-29030;35888,-28714;36117,-28395;36319,-28057;36471,-27695;36557,-27312;36570,-26919;36515,-26529;36426,-26146;36316,-25768;36193,-25394;36061,-25023;35922,-24655;35775,-24290;35616,-23930;35441,-23577;35242,-23238;35012,-22919;34739,-22636;34429,-22393;34090,-22194;33728,-22042;33350,-21931;32964,-21857;32572,-21822;32179,-21830;31787,-21869;31398,-21927;31010,-21998;30625,-22079;30242,-22169;29861,-22268;29482,-22377;29107,-22497;28736,-22626;28368,-22766;28004,-22917;27647,-23082;27293,-23255;26941,-23432;26591,-23611;26242,-23794;25897,-23983;25554,-24177;25214,-24375;24873,-24571;24529,-24764;24186,-24956;23843,-25150;23504,-25350;23165,-25550;22823,-25746;22478,-25934;22127,-26114;21773,-26285;21413,-26444;21046,-26588;20674,-26717;20299,-26836;19921,-26944;19539,-27041;19155,-27128;18772,-27217;18391,-27319;18021,-27451;17663,-27616;17317,-27803;16978,-28003;16641,-28206;16305,-28411;15968,-28615;15629,-28815;15285,-29006;14931,-29179;14567,-29329;14195,-29458;13820,-29576;13446,-29701;13085,-29857;12765,-30085;12500,-30374;12282,-30701;12096,-31048;11927,-31403;11770,-31764;11631,-32133;11523,-32511;11449,-32898;11400,-33288;11368,-33681;11338,-34073;11301,-34465;11253,-34856;11192,-35245;11124,-35632;11055,-36020;10987,-36408;10919,-36796;10855,-37184;10794,-37573;10733,-37962;10673,-38351;10619,-38741;10574,-39132;10536,-39524;10501,-39916;10459,-40308;10406,-40698;10342,-41086;10270,-41473;10191,-41859;10110,-42244;10034,-42630;9968,-43018;9914,-43408;9868,-43799;9820,-44190;9758,-44579;9665,-44961;9530,-45331;9352,-45681;9134,-46009;8881,-46310;8607,-46592;8319,-46861;8018,-47115;7703,-47350;7372,-47563;7028,-47755;6676,-47931;6321,-48101;5963,-48265;5603,-48424;5240,-48578;4878,-48733;4521,-48898;4173,-49081;3832,-49278;3486,-49466;3127,-49628;2755,-49755;2376,-49860;1995,-49961;1616,-50068;1242,-50191;874,-50332;510,-50481;146,-50631;-223,-50769;-598,-50888;-978,-50990;-1361,-51082;-1745,-51169;-2128,-51259;-2509,-51358;-2887,-51468;-3262,-51586;-3638,-51705;-4018,-51809;-4404,-51884;-4795,-51923;-5189,-51921;-5581,-51892;-5973,-51848;-6363,-51802;-6755,-51762;-7147,-51728;-7540,-51699;-7933,-51670;-8325,-51634;-8715,-51581;-9100,-51501;-9477,-51389;-9844,-51247;-10203,-51086;-10556,-50911;-10903,-50725;-11245,-50530;-11586,-50333;-11927,-50135;-12269,-49941;-12616,-49755;-12968,-49580;-13328,-49419;-13693,-49273;-14064,-49141;-14436,-49012;-14807,-48878;-15169,-48726;-15517,-48542;-15850,-48332;-16170,-48102;-16481,-47861;-16787,-47613;-17094,-47367;-17404,-47124;-17720,-46889;-18039,-46659;-18361,-46432;-18682,-46204;-18999,-45970;-19309,-45728;-19612,-45477;-19906,-45216;-20192,-44945;-20468,-44664;-20730,-44370;-20976,-44063;-21208,-43745;-21432,-43421;-21649,-43093;-21861,-42761;-22068,-42426;-22276,-42092;-22494,-41764;-22727,-41447;-22976,-41142;-23231,-40842;-23485,-40541;-23730,-40233;-23959,-39913;-24172,-39582;-24369,-39241;-24553,-38893;-24727,-38540;-24897,-38185;-25066,-37829;-25236,-37474;-25409,-37120;-25579,-36765;-25746,-36409;-25906,-36049;-26059,-35686;-26204,-35320;-26343,-34952;-26473,-34580;-26593,-34205;-26706,-33828;-26818,-33451;-26935,-33075;-27060,-32701;-27193,-32331;-27335,-31964;-27484,-31600;-27639,-31237;-27790,-30874;-27930,-30506;-28050,-30131;-28143,-29749;-28215,-29362;-28271,-28972;-28314,-28581;-28349,-28189;-28381,-27796;-28411,-27404;-28445,-27011;-28481,-26619;-28516,-26227;-28544,-25835;-28563,-25441;-28573,-25048;-28574,-24654;-28566,-24260;-28546,-23867;-28514,-23475;-28473,-23083;-28425,-22693;-28373,-22302;-28317,-21913;-28256,-21524;-28191,-21135;-28120,-20748;-28033,-20364;-27923,-19987;-27783,-19619;-27614,-19263;-27426,-18918;-27226,-18578;-27017,-18245;-26799,-17917;-26572,-17595;-26339,-17278;-26097,-16967;-25846,-16664;-25585,-16369;-25309,-16088;-25012,-15831;-24691,-15603;-24357,-15395;-24018,-15194;-23682,-14989;-23358,-14766;-23054,-14516;-22776,-14238;-22519,-13940;-22274,-13632;-22027,-13325;-21768,-13028;-21494,-12746;-21206,-12477;-20911,-12217;-20610,-11963;-20308,-11711;-20007,-11457;-19710,-11198;-19417,-10936;-19124,-10672;-18830,-10410;-18536,-10149;-18241,-9888;-17945,-9629;-17644,-9374;-17341,-9123;-17037,-8873;-16734,-8622;-16431,-8371;-16128,-8119;-15828,-7864;-15529,-7608;-15231,-7351;-14932,-7094;-14633,-6839;-14332,-6584;-14031,-6331;-13725,-6083;-13414,-5841;-13099,-5606;-12776,-5381;-12443,-5170;-12099,-4979;-11746,-4805;-11391,-4635;-11045,-4448;-10716,-4232;-10414,-3979;-10131,-3706;-9857,-3423;-9587,-3137;-9317,-2850;-9047,-2564;-8777,-2277;-8511,-1986;-8251,-1692;-7994,-1393;-7744,-1089;-7501,-779;-7268,-462;-7043,-139;-6828,191;-6623,527;-6425,867;-6230,1210;-6036,1552;-5840,1894;-5639,2232;-5431,2566;-5213,2894;-4987,3216;-4754,3534;-4520,3850;-4286,4167;-4050,4482;-3808,4792;-3558,5097;-3303,5397;-3044,5693;-2780,5985;-2509,6270;-2232,6551;-1953,6828;-1669,7101;-1376,7364;-1068,7609;-739,7824;-385,7996;-12,8118;376,8185;769,8201;1163,8190;1555,8164;1947,8127;2339,8085;2730,8045;3123,8012;3516,7992;3910,7989;4303,8004;4695,8034;5087,8075;5478,8123;5869,8170;6261,8207;6654,8230;7047,8231;7440,8206;7830,8153;8215,8073;8596,7973;8973,7860;9348,7739;9721,7615;10095,7491;10469,7368;10843,7244;11215,7115;11582,6973;11941,6812;12286,6623;12612,6403;12924,6162;13227,5911;13525,5654;13823,5396;14124,5142;14429,4894;14738,4649;15048,4408;15359,4166;15670,3924;15983,3685;16302,3455;16626,3232;16953,3011;17276,2787;17591,2551;17892,2297;18173,2022;18429,1723;18657,1402;18865,1068;19054,723;19230,371;19396,14;19557,-346;19714,-707;19866,-1070;20010,-1436;20145,-1806;20266,-2181;20367,-2561;20437,-2948;20473,-3340;20477,-3734;20459,-4127;20432,-4520;20405,-4913;20386,-5306;20393,-5699;20438,-6090;20519,-6475;20628,-6853;20756,-7226;20899,-7592;21066,-7948;21274,-8283;21548,-8563;21883,-8765;22261,-8869;22654,-8891;23047,-8868;23438,-8825;23829,-8777;24220,-8733;24612,-8696;25005,-8675;25398,-8680;25791,-8708;26182,-8753;26572,-8809;26961,-8866;27352,-8916;27744,-8950;28138,-8956;28530,-8928;28919,-8866;29302,-8776;29677,-8658;30042,-8511;30392,-8330;30716,-8108;31009,-7846;31275,-7555;31512,-7242;31727,-6912;31928,-6573;32120,-6230;32304,-5882;32481,-5530;32656,-5177;32828,-4823;32994,-4466;33145,-4103;33281,-3733;33404,-3359;33517,-2982;33621,-2602;33721,-2222;33822,-1841;33923,-1461;34024,-1080;34122,-699;34218,-317;34316,64;34418,445;34525,823;34636,1201;34750,1578;34868,1954;34991,2328;35114,2702;35232,3077;35344,3455;35451,3834;35555,4213;35658,4593;35759,4974;35855,5355;35947,5738;36034,6122;36119,6507;36212,6889;36326,7266;36467,7633;36633,7990;36812,8341;36995,8690;37175,9040;37349,9393;37514,9750;37672,10111;37826,10473;37979,10836;38137,11197;38305,11552;38493,11898;38710,12226;38960,12530;39239,12808;39541,13060;39859,13292;40184,13514;40512,13731;40842,13946;41177,14153;41521,14344;41878,14510;42250,14637;42635,14717;43026,14764;43419,14795;43812,14817;44205,14836;44598,14856;44991,14875;45385,14890;45778,14899;46172,14903;46566,14910;46959,14928;47351,14963;47742,15009;48133,15059;48523,15108;48914,15156;49304,15209;49692,15279;50077,15361;50463,15434;50856,15458;51246,15418;51628,15324;52002,15199;52374,15070;52747,14947;53124,14832;53503,14724;53881,14617;54258,14500;54626,14363;54980,14191;55316,13986;55625,13743;55879,13444";
	readonly List<Vector3> _road = new List<Vector3>();
	int _roadAt;
	int _roadDir = 1;

	public override string Description => "A BTR-82 armoured car patrols the island with 4 soldiers: it warns whoever comes close, then opens fire. /btr";

	BtrDevriyeConfig _config;
	float _bulletDamage;
	float _maxHealth;

	/// <summary>"" (none), "drive", "wreck".</summary>
	string _state = "";
	int _round;
	float _next;
	GameObject _body, _turret, _gun;
	readonly List<GameObject> _wheels = new List<GameObject>();
	Vector3 _pos;
	float _yaw, _pitch, _roll;
	float _speed;
	float _yawRate;
	float _wheelTurn;
	float _turretYaw, _gunPitch;
	float _health;
	int _damageLevel;

	readonly List<Vector3> _route = new List<Vector3>();
	int _leg;
	float _stopUntil;
	float _blockedSince;
	float _waitSince;

	RustPlayer _target;
	RustPlayer _watch;
	RustPlayer _fleeFrom;
	float _fleeUntil;
	readonly Dictionary<string, float> _angry = new Dictionary<string, float>();
	readonly Dictionary<string, BtrWarning> _warnings = new Dictionary<string, BtrWarning>();
	int _cannonLeft, _gunLeft;
	float _nextCannon, _nextGun;

	readonly List<BtrEscort> _escorts = new List<BtrEscort>();
	readonly List<GameObject> _burning = new List<GameObject>();
	readonly List<Vector3> _burningAt = new List<Vector3>();

	Animal _zombie;
	float _nextZombieLook, _nextZombieBurst;
	int _zombieLeft;
	bool _killing;
	Vector3 _killingAt;
	readonly List<Vector3> _noLootAt = new List<Vector3>();
	readonly List<float> _noLootUntil = new List<float>();
	float _wreckGone;
	Vector3 _wreckAt;

	public override void OnLoaded()
	{
		_config = LoadConfig<BtrDevriyeConfig>();
		_config.Escorts = Math.Clamp( _config.Escorts, 0, 4 );
		_config.Crates = Math.Clamp( _config.Crates, 0, 6 );
		_config.ExtraBlasts = Math.Clamp( _config.ExtraBlasts, 0, 5 );
		_config.BlastGapSeconds = Math.Clamp( _config.BlastGapSeconds, 0.1f, 2f );
		_config.CrateGapSeconds = Math.Clamp( _config.CrateGapSeconds, 0f, 0.5f );
		var m4 = ItemDatabase.Find( "M4" );
		_bulletDamage = m4 != null && m4.Damage > 0f ? (m4.DamageMin > 0f ? (m4.DamageMin + m4.Damage) * 0.5f : m4.Damage) : _config.FallbackBulletDamage;
		_maxHealth = Math.Max( 1f, _config.HealthHitsM4 * _bulletDamage );
		foreach ( var l in _config.Loot ) if ( ItemDatabase.Find( l.Item ) == null ) Puts( $"No such item in the game, skipped: {l.Item}" );
		foreach ( var pair in RoadLine.Split( ';' ) )
		{
			var xy = pair.Split( ',' );
			if ( xy.Length == 2 ) _road.Add( new Vector3( float.Parse( xy[0] ), float.Parse( xy[1] ), 0f ) );
		}
		var behavior = _config.EscortBehavior == "fighter" ? "fighter" : "guard";
		DefineBot( new PluginBot
		{
			Name = _config.EscortName, Base = "Soldier", Behavior = behavior, Kit = _config.EscortKit, Team = "btr",
			Range = _config.EscortRange, Health = _config.EscortHealth, Accuracy = _config.EscortAccuracy,
		} );
		AddCommand( "btr", OnCommand, "BTR patrol", true, "[here | stop | info | point add <name> | point remove | points]" );
		_next = RealTime.Now + 20f;
		Every( Step, Tick );
		Puts( $"M4 bullet {_bulletDamage:0.#}: BTR health {_maxHealth:0}, path {_config.Path}, road {_road.Count} points, {_config.Route.Count} route points" );
	}

	public override void OnUnloaded() => Clear();

	// ------------------------------------------------------------------ commands

	void OnCommand( ChatCommand cmd )
	{
		var p = cmd.Player;
		var a = cmd.Arg( 0 );
		var b = cmd.Arg( 1 );
		if ( a == "stop" || a == "dur" ) { Clear(); _next = RealTime.Now + _config.RespawnMinutes * 60f; Reply( p, T( p, "BTR removed.", "BTR kaldırıldı." ) ); return; }
		if ( a == "points" || a == "noktalar" || (a == "point" || a == "nokta") && b == "" )
		{
			if ( _config.Route.Count == 0 ) Reply( p, T( p, "No route points: it drives between the rad towns. Stand on a road and type /btr point add.", "Rota noktası yok: rad town'lar arasında gidiyor. Bir yolun üstünde durup /btr nokta ekle yaz." ) );
			for ( var i = 0; i < _config.Route.Count; i++ ) Reply( p, $"{i + 1}. {_config.Route[i].Name}: {MapCell( _config.Route[i].Position )}, {Meters( p.WorldPosition, _config.Route[i].Position ):#,0} m {Compass( p.WorldPosition, _config.Route[i].Position )}" );
			return;
		}
		if ( (a == "point" || a == "nokta") && (b == "add" || b == "ekle") )
		{
			var name = cmd.Arg( 2 ) != "" ? cmd.Arg( 2 ) : $"{_config.Route.Count + 1}";
			_config.Route.Add( new BtrPoint { Name = name, Position = p.WorldPosition } );
			SaveConfig( _config );
			Reply( p, T( p, $"Route point {_config.Route.Count} added ({MapCell( p.WorldPosition )}). It drives the points in order.", $"{_config.Route.Count}. rota noktası eklendi ({MapCell( p.WorldPosition )}). Noktaları sırayla gezer." ) );
			return;
		}
		if ( (a == "point" || a == "nokta") && (b == "remove" || b == "sil") )
		{
			BtrPoint nearest = null;
			foreach ( var pt in _config.Route )
				if ( nearest == null || Meters( p.WorldPosition, pt.Position ) < Meters( p.WorldPosition, nearest.Position ) ) nearest = pt;
			if ( nearest == null || Meters( p.WorldPosition, nearest.Position ) > 100 ) { Reply( p, T( p, "No route point within 100 m.", "100 m içinde rota noktası yok." ) ); return; }
			_config.Route.Remove( nearest );
			SaveConfig( _config );
			Reply( p, T( p, $"Route point {nearest.Name} removed.", $"{nearest.Name} rota noktası silindi." ) );
			return;
		}
		if ( a == "info" || a == "bilgi" )
		{
			Reply( p, $"Health {_health:0}/{_maxHealth:0}, state {(_state == "" ? "none" : _state)}, soldiers {AliveEscorts()}/{_config.Escorts}, next in {Math.Max( 0f, _next - RealTime.Now ) / 60f:0} min" );
			return;
		}
		if ( a == "here" || a == "burada" )
		{
			Clear();
			var aim = Aim( p, 25f );
			var spot = aim != null && aim.Meters >= 6f ? aim.Point : p.WorldPosition + Vector3.Forward * 10f * Meter;
			Arrive( FreeSpot( spot, 6f ) ?? spot );
			Reply( p, T( p, "BTR placed where you look.", "BTR baktığın yere kondu." ) );
			return;
		}
		if ( _body == null ) { Reply( p, T( p, "No BTR out now. /btr here puts one in front of you.", "Şu an BTR yok. /btr burada önüne bir tane koyar." ) ); return; }
		Reply( p, T( p, $"BTR: {MapCell( _pos )}, {Meters( p.WorldPosition, _pos ):#,0} m {Compass( p.WorldPosition, _pos )}.", $"BTR: {MapCell( _pos )}, {Meters( p.WorldPosition, _pos ):#,0} m {Compass( p.WorldPosition, _pos )}." ) );
	}

	// ------------------------------------------------------------------ arrival

	void BuildRoute()
	{
		_route.Clear();
		foreach ( var pt in _config.Route ) _route.Add( pt.Position );
		if ( _route.Count > 0 ) return;
		foreach ( var name in PlaceNames )
		{
			var at = FindPlace( name );
			if ( at != null ) _route.Add( at.Value );
		}
		for ( var i = _route.Count - 1; i > 0; i-- ) { var j = Game.Random.Int( 0, i ); var t = _route[i]; _route[i] = _route[j]; _route[j] = t; }
	}

	bool OnRoad => _config.Path != "points" && _road.Count > 10;

	/// <summary>A point of the road, RoadSideMeters to the right of its middle for the way it drives.</summary>
	Vector3 RoadPoint( int i )
	{
		var n = _road.Count;
		var a = _road[((i % n) + n) % n];
		var b = _road[(((i + _roadDir) % n) + n) % n];
		var f = (b - a).WithZ( 0f ).Normal;
		return a + new Vector3( f.y, -f.x, 0f ) * _config.RoadSideMeters * Meter;
	}

	int NearestRoad( Vector3 at )
	{
		var best = 0;
		var bestD = float.MaxValue;
		for ( var i = 0; i < _road.Count; i++ )
		{
			var d = (_road[i] - at).WithZ( 0f ).LengthSquared;
			if ( d < bestD ) { bestD = d; best = i; }
		}
		return best;
	}

	/// <summary>A road point far from every player (the best of 30 tries).</summary>
	int QuietRoad()
	{
		var best = Game.Random.Int( 0, _road.Count - 1 );
		var bestMeters = -1;
		for ( var t = 0; t < 30; t++ )
		{
			var i = Game.Random.Int( 0, _road.Count - 1 );
			var near = 100000;
			foreach ( var p in Players ) near = Math.Min( near, Meters( p.WorldPosition, _road[i] ) );
			if ( near > bestMeters ) { bestMeters = near; best = i; }
		}
		return best;
	}

	void Arrive( Vector3? at )
	{
		Vector3 start;
		if ( OnRoad )
		{
			_route.Clear();
			_roadDir = Game.Random.Int( 0, 1 ) == 0 ? 1 : -1;
			_roadAt = at != null ? NearestRoad( at.Value ) : QuietRoad();
			start = RoadPoint( _roadAt );
		}
		else
		{
			BuildRoute();
			if ( at == null && _route.Count == 0 ) { Puts( "No route points and no rad towns: /btr point add" ); _next = RealTime.Now + 600f; return; }
			start = at ?? _route[0];
			_leg = at == null ? (_route.Count > 1 ? 1 : 0) : 0;
			if ( at != null && _route.Count > 0 )
			{
				// from where the admin put it: the nearest route point first
				var best = 0;
				for ( var i = 1; i < _route.Count; i++ ) if ( Flat( start, _route[i] ) < Flat( start, _route[best] ) ) best = i;
				_leg = best;
			}
		}
		_round++;
		_pos = start.WithZ( Ground( start, at != null ? at.Value.z : 20000f ) );
		var first = OnRoad ? RoadPoint( _roadAt + _roadDir ) : _route.Count > 0 ? _route[_leg] : _pos + Vector3.Forward;
		_yaw = Rotation.LookAt( (first - _pos).WithZ( 0f ) ).Yaw();
		_pitch = 0f; _roll = 0f; _speed = 0f; _yawRate = 0f; _wheelTurn = 0f; _turretYaw = 0f; _gunPitch = 0f;
		_health = _maxHealth; _damageLevel = 0;
		_stopUntil = RealTime.Now + 3f; _blockedSince = 0f; _waitSince = 0f;
		_target = null; _watch = null; _fleeFrom = null; _reverse = false;
		_angry.Clear(); _warnings.Clear();
		_cannonLeft = 0; _gunLeft = 0; _nextCannon = 0f; _nextGun = 0f;
		_state = "drive";

		var scale = _config.ModelScale;
		_body = SpawnProp( _config.BodyModel, _pos, _yaw );
		SetPropLook( _body, "#ffffff", scale );
		SetPropHealth( _body, 1000000f );
		_turret = SpawnProp( _config.TurretModel, TurretPos(), _yaw );
		if ( _turret != null ) { SetPropLook( _turret, "#ffffff", scale ); SetPropHealth( _turret, 1000000f ); }
		_gun = SpawnProp( _config.GunModel, GunPos(), _yaw, false );
		if ( _gun != null ) SetPropLook( _gun, "#ffffff", scale );
		_wheels.Clear();
		for ( var i = 0; i < 8; i++ )
		{
			var w = SpawnProp( _config.WheelModel, WheelPos( i ), WheelYaw( i ), false );
			if ( w != null ) SetPropLook( w, "#ffffff", scale );
			_wheels.Add( w );
		}
		if ( _config.EngineSound != "" ) SetPropSound( _body, _config.EngineSound, _config.EngineMeters );
		Show();

		foreach ( var e in _escorts ) if ( e.Bot != null && e.Bot.IsValid() ) RemoveBot( e.Bot );
		_escorts.Clear();
		for ( var i = 0; i < _config.Escorts; i++ ) _escorts.Add( new BtrEscort { Slot = i } );
		foreach ( var e in _escorts ) SpawnEscort( e );

		foreach ( var p in Players ) ShowIcon( p );
		Puts( OnRoad ? $"BTR out at {MapCell( _pos )} on the road (point {_roadAt}, way {_roadDir})" : $"BTR out at {MapCell( _pos )}, {_route.Count} route points" );
	}

	void SpawnEscort( BtrEscort e )
	{
		var at = SlotPos( e.Slot );
		var bot = SpawnBot( _config.EscortName, at + Vector3.Up * 40f, _yaw );
		e.Bot = bot;
		e.BackAt = 0f;
		if ( bot == null ) return;
		bot.Home = _config.EscortBehavior != "fighter" ? at : _pos;
		e.LastGoTo = at;
	}

	int AliveEscorts()
	{
		var n = 0;
		foreach ( var e in _escorts ) if ( e.Bot != null && e.Bot.IsValid() ) n++;
		return n;
	}

	// ------------------------------------------------------------------ the tick

	void Tick()
	{
		var now = RealTime.Now;
		if ( _state == "" )
		{
			if ( !_config.Enabled || now < _next ) return;
			if ( PlayerCount >= _config.MinPlayers ) Arrive( null );
			else _next = now + 60f;
			return;
		}
		if ( _state == "wreck" ) { if ( now >= _wreckGone ) { Clear(); _next = now + Math.Max( 0f, _config.RespawnMinutes * 60f - _config.WreckMinutes * 60f ); } return; }
		if ( _body == null || !_body.IsValid() ) { Clear(); _next = now + 60f; return; }

		Choose();
		Drive();
		AimTurret();
		Show();
		Escort();
		DamageLook();
		if ( _target != null ) Attack();
		else Zombies();
	}

	// ------------------------------------------------------------------ driving

	void Drive()
	{
		var now = RealTime.Now;
		var want = _config.Speed * Meter;
		Vector3 goal = _pos;
		if ( OnRoad )
		{
			// the road point it has reached, then a point 20 m further on to aim at
			for ( var k = 0; k < 6 && Flat( _pos, RoadPoint( _roadAt + _roadDir ) ) < Flat( _pos, RoadPoint( _roadAt ) ) + 2f; k++ ) _roadAt = ((_roadAt + _roadDir) % _road.Count + _road.Count) % _road.Count;
			if ( Flat( _pos, RoadPoint( _roadAt ) ) < 6f ) _roadAt = ((_roadAt + _roadDir) % _road.Count + _road.Count) % _road.Count;
			goal = RoadPoint( _roadAt + _roadDir );
		}
		else if ( _route.Count > 0 ) goal = _route[_leg % _route.Count];

		var flee = Fleeing();
		if ( flee )
		{
			want = _config.FleeSpeed * Meter;
			if ( !OnRoad ) goal = _pos + (_pos - _fleeFrom.WorldPosition).WithZ( 0f ).Normal * 30f * Meter;
		}
		var moving = false;
		if ( flee ) { }
		else if ( _target != null && _config.FightMoves )
		{
			want = FightMove();
			moving = want > 0f;
			if ( moving && !OnRoad ) goal = _fightGoal;
		}
		else if ( _target != null || _watch != null || now < _stopUntil ) want = 0f;
		else if ( OnRoad ) { }
		else if ( _route.Count == 0 ) want = 0f;
		else if ( Flat( _pos, goal ) < 8f )
		{
			_leg = (_leg + 1) % _route.Count;
			_stopUntil = now + _config.StopSeconds;
			want = 0f;
		}
		// waits for its soldiers (30 s at most)
		if ( want > 0f && !flee && Behind() )
		{
			if ( _waitSince <= 0f ) _waitSince = now;
			if ( now - _waitSince < 30f ) want = 0f;
		}
		else if ( want > 0f ) _waitSince = 0f;

		// heading; fleeing to a point behind it, it backs up instead of turning round
		var face = (goal - _pos).WithZ( 0f );
		var turn = face.Length > 1f ? AngleDiff( Rotation.LookAt( face ).Yaw(), _yaw ) : 0f;
		if ( (flee || moving) && Math.Abs( turn ) > 100f ) _reverse = true;
		else if ( !(flee || moving) || Math.Abs( turn ) < 60f ) _reverse = false;
		if ( _reverse )
		{
			turn = AngleDiff( turn, 180f );
			want = -want;
		}
		// a fight move into something solid: it stops and does something else
		if ( moving && Math.Abs( want ) > 0f && Obstacle( _reverse ? -1f : 1f ) ) { want = 0f; _fightMode = "hold"; _fightUntil = Math.Min( _fightUntil, now + 1.5f ); }
		if ( Math.Abs( want ) <= 0f && Math.Abs( _speed ) < 10f ) turn = 0f;

		var rate = Math.Clamp( turn * 1.5f, -_config.TurnDegreesPerSecond, _config.TurnDegreesPerSecond );
		_yawRate += (rate - _yawRate) * 0.35f;
		// slow down for a sharp turn
		if ( Math.Abs( turn ) > 45f ) want *= 0.35f;

		// a building in the way: stop; after a while the next point, or on the road it turns back
		if ( want > 0f && !_reverse && Blocked() )
		{
			if ( _blockedSince <= 0f ) _blockedSince = now;
			want = 0f;
			if ( OnRoad && now - _blockedSince > 15f ) { _roadDir = -_roadDir; _blockedSince = 0f; }
			else if ( !OnRoad && now - _blockedSince > 6f && _route.Count > 1 ) { _leg = (_leg + 1) % _route.Count; _blockedSince = 0f; }
		}
		else if ( want > 0f ) _blockedSince = 0f;

		var accel = 1.5f * Meter * Step;
		_speed += Math.Clamp( want - _speed, -accel * 2f, accel );
		if ( Math.Abs( _speed ) < 1f && Math.Abs( want ) < 1f ) _speed = 0f;
		_yaw += _yawRate * Step * Math.Min( 1f, (Math.Abs( _speed ) + 0.5f * Meter) / Math.Max( 1f, 1.2f * Meter ) );
		var next = _pos + Rotation.FromYaw( _yaw ).Forward * _speed * Step;

		// on the ground: the height under its four sides gives its tilt
		var heading = Rotation.FromYaw( _yaw );
		var s = _config.ModelScale;
		var front = Ground( next + heading.Forward * 95f * s, next.z );
		var back = Ground( next - heading.Forward * 95f * s, next.z );
		var left = Ground( next + heading.Left * WheelY * s, next.z );
		var right = Ground( next - heading.Left * WheelY * s, next.z );
		var z = (front + back + left + right) * 0.25f;
		next = next.WithZ( _pos.z + Math.Clamp( z - _pos.z, -60f, 60f ) );
		var pitch = (float)(Math.Atan2( back - front, 190f * s ) * 57.2958);
		var roll = (float)(Math.Atan2( left - right, 2f * WheelY * s ) * 57.2958);
		_pitch += (Math.Clamp( pitch, -30f, 30f ) - _pitch) * 0.5f;
		_roll += (Math.Clamp( roll, -30f, 30f ) - _roll) * 0.5f;
		_pos = next;
		// not kept under 360: a jump from 359 to 0 would turn the wheel back once a turn
		_wheelTurn += _speed * Step / (WheelRadius * s) * 57.2958f;
	}

	bool _reverse;
	float _nextAnnounce;
	string _fightMode = "hold";
	float _fightUntil;
	Vector3 _fightGoal;

	/// <summary>In a fight: closes in, backs off or holds by turns. Gives the speed it wants (0: hold).</summary>
	float FightMove()
	{
		var now = RealTime.Now;
		var t = _target;
		var m = Meters( _pos, t.WorldPosition );
		if ( now >= _fightUntil )
		{
			var r = Game.Random.Float( 0f, 1f );
			if ( m > _config.CannonMeters * 0.6f ) _fightMode = r < 0.6f ? "close" : "hold";
			else if ( m < _config.FightCloseMeters ) _fightMode = r < 0.65f ? "back" : "hold";
			else _fightMode = r < 0.35f ? "close" : r < 0.7f ? "back" : "hold";
			_fightUntil = now + Game.Random.Float( _config.FightMoveMinSeconds, Math.Max( _config.FightMoveMinSeconds, _config.FightMoveMaxSeconds ) );
			if ( OnRoad && _fightMode != "hold" )
			{
				// the way along the road that takes it nearer (or further)
				var ahead = Flat( RoadPoint( _roadAt + _roadDir * 3 ), t.WorldPosition );
				var behind = Flat( RoadPoint( _roadAt - _roadDir * 3 ), t.WorldPosition );
				if ( (_fightMode == "close") != (ahead < behind) ) _roadDir = -_roadDir;
			}
		}
		if ( _fightMode == "close" && m <= _config.FightCloseMeters ) _fightMode = "hold";
		if ( _fightMode == "back" && m >= _config.CannonMeters * 0.85f ) _fightMode = "hold";
		if ( _fightMode == "hold" ) return 0f;
		var away = (t.WorldPosition - _pos).WithZ( 0f ).Normal * (_fightMode == "close" ? 1f : -1f);
		_fightGoal = _pos + away * 25f * Meter;
		return Math.Max( 0.5f, _config.FightSpeed ) * Meter;
	}

	/// <summary>Anything solid a few meters ahead (dir 1) or behind (dir -1): a building, a rock, a steep bank.</summary>
	bool Obstacle( float dir )
	{
		var from = _pos + Vector3.Up * 70f * _config.ModelScale;
		var to = from + Rotation.FromYaw( _yaw ).Forward * dir * (160f * _config.ModelScale + 4f * Meter);
		var tr = Mine( Scene.Trace.Ray( from, to ).WithoutTags( "player", "hostilebot", "trigger", "animal", "ragdoll" ) ).Run();
		return tr.Hit;
	}

	/// <summary>Backing away from a player who shoots at it from a base. Once over, on the road it goes on the way it faces.</summary>
	bool Fleeing()
	{
		if ( _fleeFrom == null ) return false;
		var over = RealTime.Now >= _fleeUntil || !Fair( _fleeFrom ) || Meters( _pos, _fleeFrom.WorldPosition ) >= _config.FleeMeters;
		if ( !over ) return true;
		_fleeFrom = null;
		if ( OnRoad && _reverse ) _roadDir = -_roadDir;
		_reverse = false;
		_stopUntil = RealTime.Now + 2f;
		return false;
	}

	void StartFlee( RustPlayer p )
	{
		var fresh = _fleeFrom == null;
		_fleeFrom = p;
		_fleeUntil = RealTime.Now + Math.Max( 3f, _config.FleeSeconds );
		if ( !fresh || !OnRoad ) return;
		// the way along the road that takes it further from them
		var ahead = Flat( RoadPoint( _roadAt + _roadDir * 4 ), p.WorldPosition );
		var behind = Flat( RoadPoint( _roadAt - _roadDir * 4 ), p.WorldPosition );
		if ( behind > ahead ) _roadDir = -_roadDir;
	}

	/// <summary>Inside a base: a building piece over their head (a ceiling or a roof).</summary>
	bool InBase( RustPlayer p )
	{
		var head = p.WorldPosition + Vector3.Up * 60f;
		var tr = Scene.Trace.Ray( head, head + Vector3.Up * 12f * Meter ).WithoutTags( "player", "hostilebot", "trigger", "animal", "ragdoll" ).Run();
		if ( !tr.Hit || tr.GameObject == null ) return false;
		var g = tr.GameObject;
		for ( var i = 0; i < 6 && g != null; i++ )
		{
			if ( PlacedItem( g ) != null ) return true;
			g = g.Parent;
		}
		return false;
	}

	/// <summary>A building piece or a big rock 5 m ahead at its waist.</summary>
	bool Blocked()
	{
		var from = _pos + Vector3.Up * 60f * _config.ModelScale;
		var to = from + Rotation.FromYaw( _yaw ).Forward * (160f * _config.ModelScale + 5f * Meter);
		var tr = Mine( Scene.Trace.Ray( from, to ).WithoutTags( "player", "hostilebot", "trigger", "animal", "ragdoll" ) ).Run();
		if ( !tr.Hit || tr.GameObject == null ) return false;
		var g = tr.GameObject;
		for ( var i = 0; i < 6 && g != null; i++ )
		{
			if ( PlacedItem( g ) != null ) return true;
			g = g.Parent;
		}
		return false;
	}

	/// <summary>A soldier far from his place beside it.</summary>
	bool Behind()
	{
		foreach ( var e in _escorts )
			if ( e.Bot != null && e.Bot.IsValid() && Flat( e.Bot.WorldPosition, SlotPos( e.Slot ) ) > _config.EscortWaitMeters ) return true;
		return false;
	}

	SceneTrace Mine( SceneTrace trace )
	{
		if ( _body != null ) trace = trace.IgnoreGameObjectHierarchy( _body );
		if ( _turret != null ) trace = trace.IgnoreGameObjectHierarchy( _turret );
		if ( _gun != null ) trace = trace.IgnoreGameObjectHierarchy( _gun );
		foreach ( var w in _wheels ) if ( w != null ) trace = trace.IgnoreGameObjectHierarchy( w );
		return trace;
	}

	float Ground( Vector3 at ) => Ground( at, at.z );

	/// <summary>The ground under a point, looking down from a little over where it is now (not the tops of trees).</summary>
	float Ground( Vector3 at, float near )
	{
		var trace = Mine( Scene.Trace.Ray( at.WithZ( near + 160f ), at.WithZ( near - 4000f ) ).WithoutTags( "player", "trigger", "hostilebot", "animal", "ragdoll" ) );
		var tr = trace.Run();
		if ( tr.Hit ) return tr.HitPosition.z;
		tr = Mine( Scene.Trace.Ray( at.WithZ( 60000f ), at.WithZ( -5000f ) ).WithoutTags( "player", "trigger", "hostilebot", "animal", "ragdoll" ) ).Run();
		return tr.Hit ? tr.HitPosition.z : near;
	}

	// ------------------------------------------------------------------ the parts on screen

	Rotation BodyRot() => Rotation.From( _pitch, _yaw, _roll );

	Vector3 TurretPos() => _pos + BodyRot() * _turretAt * _config.ModelScale;

	Vector3 GunPos() => _pos + BodyRot() * (_turretAt + Rotation.FromYaw( _turretYaw ) * (_gunAt - _turretAt)) * _config.ModelScale;

	Rotation GunRot() => BodyRot() * Rotation.FromYaw( _turretYaw ) * Rotation.FromPitch( -_gunPitch );

	Vector3 MuzzlePos( Vector3 local ) => GunPos() + GunRot() * (local - _gunAt) * _config.ModelScale;

	float Steer( int i )
	{
		var axle = i / 2;
		var steer = Math.Clamp( _yawRate * 1.2f, -28f, 28f );
		return axle == 0 ? steer : axle == 1 ? steer * 0.6f : 0f;
	}

	Vector3 WheelPos( int i )
	{
		var side = i % 2 == 0 ? 1f : -1f;
		return _pos + BodyRot() * new Vector3( _axles[i / 2], WheelY * side, WheelZ ) * _config.ModelScale;
	}

	float WheelYaw( int i ) => _yaw + Steer( i ) + (i % 2 == 0 ? 0f : 180f);

	void Show()
	{
		if ( _body == null ) return;
		var seconds = Step * 1.3f;
		var body = BodyRot();
		Place( _body, _pos, body, seconds, 0f, 0f );
		if ( _turret != null && _turret.IsValid() ) Place( _turret, TurretPos(), body * Rotation.FromYaw( _turretYaw ), seconds, 0f, 0f );
		if ( _gun != null && _gun.IsValid() ) Place( _gun, GunPos(), GunRot(), seconds, 0f, 0f );
		// wheels: turned by the distance driven (a growing pitch, a wheel rolls forward as its pitch grows). A move's spin
		// turns the other way round from pitch and starts spin x seconds back, so it ends on the pitch given here and
		// the next move starts where this one is: one smooth turn, never back.
		var spin = _speed / (WheelRadius * _config.ModelScale) * 57.2958f;
		var sign = _config.WheelSpinSign < 0f ? -1f : 1f;
		for ( var i = 0; i < _wheels.Count; i++ )
		{
			var w = _wheels[i];
			if ( w == null || !w.IsValid() ) continue;
			var side = i % 2 == 0 ? 1f : -1f;
			var turn = _wheelTurn * side * sign;
			var lean = side > 0f ? _pitch : -_pitch;
			var roll = side > 0f ? _roll : -_roll;
			MoveProp( w, WheelPos( i ), WheelYaw( i ), seconds, -spin * side * sign, lean + turn, roll );
		}
	}

	void Place( GameObject prop, Vector3 at, Rotation rot, float seconds, float spin, float extraPitch )
	{
		var a = rot.Angles();
		MoveProp( prop, at, a.yaw, seconds, spin, a.pitch + extraPitch, a.roll );
	}

	// ------------------------------------------------------------------ turret

	void AimTurret()
	{
		var look = _target ?? _watch;
		var wantYaw = 0f;
		var wantPitch = 0f;
		Vector3? point = null;
		if ( look != null ) point = look.WorldPosition + Vector3.Up * 45f;
		else if ( _zombie != null && _zombie.IsValid && !_zombie.IsDead ) point = _zombie.WorldPosition + Vector3.Up * 40f;
		if ( point != null )
		{
			var to = point.Value;
			var local = BodyRot().Inverse * (to - TurretPos());
			wantYaw = (float)(Math.Atan2( local.y, local.x ) * 57.2958);
			var g = Rotation.FromYaw( wantYaw ).Inverse * (BodyRot().Inverse * (to - GunPos()));
			wantPitch = (float)(Math.Atan2( g.z, Math.Max( 1f, g.x ) ) * 57.2958);
		}
		var turn = Math.Clamp( AngleDiff( wantYaw, _turretYaw ), -_config.TurretDegreesPerSecond * Step, _config.TurretDegreesPerSecond * Step );
		_turretYaw = AngleDiff( _turretYaw + turn, 0f );
		var lift = Math.Clamp( wantPitch, -6f, 50f ) - _gunPitch;
		_gunPitch += Math.Clamp( lift, -30f * Step, 30f * Step );
	}

	bool OnTarget( RustPlayer t )
	{
		var to = t.WorldPosition + Vector3.Up * 45f;
		var local = BodyRot().Inverse * (to - TurretPos());
		var yaw = (float)(Math.Atan2( local.y, local.x ) * 57.2958);
		return Math.Abs( AngleDiff( yaw, _turretYaw ) ) < 12f;
	}

	// ------------------------------------------------------------------ warnings and targets

	bool Fair( RustPlayer p ) => p != null && p.IsValid && !p.IsDead && !p.IsFlying && RoomOf( p ) == null;

	bool Angry( RustPlayer p ) => p != null && _angry.ContainsKey( p.SteamId ) && _angry[p.SteamId] > RealTime.Now - _config.ForgetSeconds;

	bool Armed( RustPlayer p )
	{
		var item = p.Inventory.ActiveItem;
		return item != null && item.IsFirearm;
	}

	bool Visible( RustPlayer p )
	{
		var from = _pos + Vector3.Up * 130f * _config.ModelScale;
		var tr = Mine( Scene.Trace.Ray( from, p.WorldPosition + Vector3.Up * 50f ).WithoutTags( "player", "hostilebot", "trigger", "animal", "ragdoll" ) ).Run();
		return !tr.Hit;
	}

	/// <summary>Players who come close are warned with a countdown; still close at its end, they are shot.</summary>
	void Warn()
	{
		var now = RealTime.Now;
		_watch = null;
		var watchMeters = 0;
		foreach ( var p in Players )
		{
			if ( !Fair( p ) || Angry( p ) ) { if ( p != null && _warnings.Remove( p.SteamId ) ) CloseNotice( p, "btr_warn" ); continue; }
			var meters = Meters( _pos, p.WorldPosition );
			var close = meters <= _config.WarnMeters && (!_config.OnlyArmed || Armed( p )) && Visible( p );
			BtrWarning w = null;
			_warnings.TryGetValue( p.SteamId, out w );
			if ( (close || w != null) && InBase( p ) )
			{
				// at home: none of its business, and a countdown that had started is over
				if ( _warnings.Remove( p.SteamId ) ) CloseNotice( p, "btr_warn" );
				continue;
			}
			if ( close )
			{
				if ( w == null )
				{
					w = new BtrWarning { At = now };
					_warnings[p.SteamId] = w;
					WarnPlayer( p );
				}
				else if ( now - w.At >= _config.WarnSeconds )
				{
					_warnings.Remove( p.SteamId );
					_angry[p.SteamId] = now;
					Notify( p, new PluginNotice { Id = "btr_warn", Style = "banner", Place = "top", Title = "BTR", Text = T( p, "You were warned. Opening fire!", "Uyarıldın. Ateş açılıyor!" ), Icon = "gps_fixed", Color = "#ff3030", Seconds = 4 } );
					continue;
				}
				if ( _watch == null || meters < watchMeters ) { _watch = p; watchMeters = meters; }
			}
			else if ( w != null && meters > _config.WarnMeters + 5f )
			{
				_warnings.Remove( p.SteamId );
				Notify( p, new PluginNotice { Id = "btr_warn", Title = "BTR", Text = T( p, "You moved away. Keep your distance.", "Uzaklaştın. Mesafeni koru." ), Icon = "check", Color = "#7fd46a", Seconds = 4 } );
			}
		}
	}

	void WarnPlayer( RustPlayer p )
	{
		var s = _config.WarnSeconds.ToString( "0" );
		Notify( p, new PluginNotice
		{
			Id = "btr_warn", Style = "banner", Place = "top",
			Title = T( p, "BTR: WARNING", "BTR: UYARI" ),
			Text = T( p, $"Military patrol. Move away at once or you will be shot ({s} s)", $"Askeri devriye. Hemen uzaklaş yoksa vurulacaksın ({s} sn)" ),
			Icon = "warning", Color = "#ffb020", Seconds = Math.Max( 4f, _config.WarnSeconds )
		} );
		if ( _config.WarnSound != "" && RealTime.Now >= _nextAnnounce )
		{
			_nextAnnounce = RealTime.Now + Math.Max( 2f, _config.WarnSoundEverySeconds );
			PlaySound( _config.WarnSound, _pos + Vector3.Up * 100f, _config.WarnSoundMeters * Meter );
		}
	}

	void Choose()
	{
		Warn();
		if ( _target != null )
		{
			// killed: it is over, it does not wait for them at their bed
			if ( _target.IsDead ) _angry.Remove( _target.SteamId );
			var keep = Fair( _target ) && Meters( _pos, _target.WorldPosition ) < _config.SightMeters * 1.5f;
			if ( keep && Visible( _target ) && Angry( _target ) ) _angry[_target.SteamId] = RealTime.Now;
			if ( !keep || !Angry( _target ) ) { _target = null; _cannonLeft = 0; _gunLeft = 0; }
		}
		if ( _target != null ) return;
		RustPlayer best = null;
		var bestMeters = 0;
		foreach ( var p in Players )
		{
			if ( !Fair( p ) || !Angry( p ) ) continue;
			var meters = Meters( _pos, p.WorldPosition );
			if ( meters > _config.SightMeters ) continue;
			if ( best == null || meters < bestMeters ) { best = p; bestMeters = meters; }
		}
		_target = best;
	}

	// ------------------------------------------------------------------ firing

	void Attack()
	{
		var now = RealTime.Now;
		var t = _target;
		if ( !Fair( t ) ) return;
		var meters = Meters( _pos, t.WorldPosition );
		var seen = Visible( t );
		var aimed = OnTarget( t );

		// 30 mm: a burst lasts as long as its sound (9 shots in 1.5 s) and, once started, fires to its end
		if ( _cannonLeft <= 0 && _gunLeft <= 0 && now >= _nextCannon && seen && aimed && meters <= _config.CannonMeters && meters > 12 )
		{
			_cannonLeft = Math.Max( 1, _config.CannonShots );
			if ( _config.CannonSound != "" ) PlaySound( _config.CannonSound, MuzzlePos( _muzzle ), 600f );
		}
		// coaxial machine gun up close, between the cannon's bursts
		if ( _cannonLeft <= 0 && _gunLeft <= 0 && now >= _nextGun && seen && aimed && meters <= _config.MachineGunMeters )
		{
			_gunLeft = Math.Max( 1, _config.MachineGunShots );
			if ( _config.MachineGunSound != "" ) PlaySound( _config.MachineGunSound, MuzzlePos( _coax ), 400f );
		}
		if ( _cannonLeft > 0 )
		{
			var shots = Math.Min( _cannonLeft, (int)Math.Ceiling( _config.CannonShots / 6f ) );
			_cannonLeft -= shots;
			if ( _cannonLeft <= 0 ) _nextCannon = now + _config.CannonPauseSeconds;
			Shoot( t, MuzzlePos( _muzzle ), shots, _config.CannonHitChance, _config.CannonDamageOfM4, true, meters, seen );
		}
		else if ( _gunLeft > 0 )
		{
			var shots = Math.Min( _gunLeft, (int)Math.Ceiling( _config.MachineGunShots / 8f ) );
			_gunLeft -= shots;
			if ( _gunLeft <= 0 ) _nextGun = now + _config.MachineGunPauseSeconds;
			Shoot( t, MuzzlePos( _coax ), shots, _config.MachineGunHitChance, _config.MachineGunDamageOfM4, false, meters, seen );
		}
	}

	void Shoot( RustPlayer t, Vector3 muzzle, int shots, float hitChance, float ofM4, bool cannon, int meters, bool seen )
	{
		var range = cannon ? _config.CannonMeters : _config.MachineGunMeters;
		PlayEffect( new PluginEffect { Name = "flash_tp", Scale = cannon ? 3f : 1.5f }, muzzle, (t.WorldPosition - muzzle).Normal, 400f );
		var chance = seen ? hitChance * Math.Clamp( 1.3f - meters / Math.Max( 1f, range ), 0.25f, 1f ) : 0f;
		for ( var i = 0; i < shots; i++ )
		{
			if ( Game.Random.Float( 0f, 1f ) < chance )
			{
				var at = t.WorldPosition + Vector3.Up * 45f;
				Tracer( muzzle, at );
				t.TakeDamage( new RustLegacy.DamageInfo( _bulletDamage * ofM4, RustLegacy.DamageType.Bullet, _body, t.WorldPosition ) );
				PlayEffect( new PluginEffect { Name = "Blood" }, at );
			}
			else
			{
				var miss = t.WorldPosition + new Vector3( Game.Random.Float( -1f, 1f ), Game.Random.Float( -1f, 1f ), 0f ) * 3f * Meter;
				miss = miss.WithZ( Ground( miss, t.WorldPosition.z ) );
				Tracer( muzzle, miss );
				PlayEffect( new PluginEffect { Name = "DirtImpact", Scale = cannon ? 2f : 1f }, miss );
			}
		}
	}

	// ------------------------------------------------------------------ zombies

	bool Seen( Vector3 at )
	{
		var from = _pos + Vector3.Up * 130f * _config.ModelScale;
		var tr = Mine( Scene.Trace.Ray( from, at ).WithoutTags( "player", "hostilebot", "trigger", "animal", "ragdoll" ) ).Run();
		return !tr.Hit;
	}

	bool ZombieOk( Animal a ) => a != null && a.IsValid && !a.IsDead && a.Species != null && a.Species.IsZombie
		&& Meters( _pos, a.WorldPosition ) <= _config.ZombieMeters && Seen( a.WorldPosition + Vector3.Up * 40f );

	/// <summary>No player to fight: it picks the nearest zombie it can see and shoots it with the machine gun on the move.</summary>
	void Zombies()
	{
		var now = RealTime.Now;
		if ( !_config.KillZombies || Fleeing() ) { _zombie = null; return; }
		if ( now >= _nextZombieLook )
		{
			_nextZombieLook = now + 1f;
			if ( !ZombieOk( _zombie ) )
			{
				_zombie = null;
				var best = 0;
				foreach ( var a in Scene.GetAllComponents<Animal>() )
				{
					if ( a == null || a.IsDead || a.Species == null || !a.Species.IsZombie ) continue;
					var m = Meters( _pos, a.WorldPosition );
					if ( m > _config.ZombieMeters || _zombie != null && m >= best ) continue;
					if ( !Seen( a.WorldPosition + Vector3.Up * 40f ) ) continue;
					_zombie = a; best = m;
				}
			}
		}
		var z = _zombie;
		if ( z == null || !z.IsValid || z.IsDead ) { _zombie = null; _zombieLeft = 0; return; }
		var to = z.WorldPosition + Vector3.Up * 40f;
		var local = BodyRot().Inverse * (to - TurretPos());
		var yaw = (float)(Math.Atan2( local.y, local.x ) * 57.2958);
		if ( Math.Abs( AngleDiff( yaw, _turretYaw ) ) > 12f ) return;
		if ( _zombieLeft <= 0 )
		{
			if ( now < _nextZombieBurst ) return;
			_zombieLeft = Math.Max( 1, _config.MachineGunShots );
			if ( _config.MachineGunSound != "" ) PlaySound( _config.MachineGunSound, MuzzlePos( _coax ), 400f );
		}
		var shots = Math.Min( _zombieLeft, (int)Math.Ceiling( _config.MachineGunShots / 8f ) );
		_zombieLeft -= shots;
		if ( _zombieLeft <= 0 ) _nextZombieBurst = now + _config.MachineGunPauseSeconds;
		var muzzle = MuzzlePos( _coax );
		PlayEffect( new PluginEffect { Name = "flash_tp", Scale = 1.5f }, muzzle, (to - muzzle).Normal, 400f );
		for ( var i = 0; i < shots && z.IsValid && !z.IsDead; i++ )
		{
			if ( Game.Random.Float( 0f, 1f ) < _config.ZombieHitChance )
			{
				Tracer( muzzle, to );
				PlayEffect( new PluginEffect { Name = "Blood" }, to );
				_killing = true; _killingAt = z.WorldPosition;
				z.TakeDamage( new RustLegacy.DamageInfo( _bulletDamage * _config.ZombieDamageOfM4, RustLegacy.DamageType.Bullet, _body, to ) );
				_killing = false;
				if ( z.IsDead ) { _noLootAt.Add( _killingAt ); _noLootUntil.Add( now + 15f ); _zombie = null; _zombieLeft = 0; }
			}
			else
			{
				var miss = z.WorldPosition + new Vector3( Game.Random.Float( -1f, 1f ), Game.Random.Float( -1f, 1f ), 0f ) * 2f * Meter;
				miss = miss.WithZ( Ground( miss, z.WorldPosition.z ) );
				Tracer( muzzle, miss );
				PlayEffect( new PluginEffect { Name = "DirtImpact" }, miss );
			}
		}
	}

	/// <summary>A zombie the BTR killed drops nothing.</summary>
	public override void OnLootSpawned( string table, Vector3 position, List<LootDrop> drops )
	{
		if ( _config.ZombieLoot || drops == null ) return;
		var now = RealTime.Now;
		for ( var i = _noLootAt.Count - 1; i >= 0; i-- )
			if ( now > _noLootUntil[i] ) { _noLootAt.RemoveAt( i ); _noLootUntil.RemoveAt( i ); }
		var near = _killing && Flat( position, _killingAt ) < 4f;
		for ( var i = 0; i < _noLootAt.Count && !near; i++ )
			if ( Flat( position, _noLootAt[i] ) < 4f ) { near = true; _noLootAt.RemoveAt( i ); _noLootUntil.RemoveAt( i ); }
		if ( near ) drops.Clear();
	}

	void Tracer( Vector3 from, Vector3 to )
	{
		var model = _config.TracerModel != "" ? _config.TracerModel : SmallModel;
		var dir = Rotation.LookAt( to - from );
		var bullet = SpawnProp( model, from, dir.Yaw(), false, dir.Pitch() );
		if ( bullet == null ) return;
		if ( _config.TracerModel != "" ) SetPropLook( bullet, "#ffffff", _config.TracerScale );
		else SetPropLook( bullet, "#ffb547", 0.05f );
		var seconds = Math.Clamp( Meters( from, to ) / 250f, 0.05f, 0.5f );
		After( 0.05f, () =>
		{
			if ( bullet == null || !bullet.IsValid ) return;
			MoveProp( bullet, to, dir.Yaw(), seconds, 0f, dir.Pitch() );
		} );
		After( seconds + 0.1f, () => { if ( bullet != null && bullet.IsValid ) RemoveProp( bullet ); } );
	}

	// ------------------------------------------------------------------ the soldiers

	Vector3 SlotPos( int slot )
	{
		var at = _pos + Rotation.FromYaw( _yaw ) * _slots[slot % _slots.Length] * Meter;
		return at.WithZ( Ground( at, _pos.z ) );
	}

	void Escort()
	{
		var now = RealTime.Now;
		var fight = _target != null;
		foreach ( var e in _escorts )
		{
			if ( e.Bot == null || !e.Bot.IsValid() )
			{
				e.Bot = null;
				if ( e.BackAt <= 0f ) e.BackAt = now + Math.Max( 0.2f, _config.EscortRespawnMinutes ) * 60f;
				if ( now >= e.BackAt ) SpawnEscort( e );
				continue;
			}
			var slot = SlotPos( e.Slot );
			if ( _config.EscortBehavior != "fighter" )
			{
				// a guard walks back to its post: the post is its place beside the BTR, moved with it
				if ( Flat( e.LastGoTo, slot ) > 1f ) { e.Bot.Home = slot; e.LastGoTo = slot; }
				continue;
			}
			e.Bot.Home = _pos;
			if ( fight )
			{
				e.Bot.Rush = false;
				if ( e.Bot.GoTo != null ) e.Bot.GoTo = null;
				continue;
			}
			// beside the BTR: a new place only when it moved, so it does not plan a new path every tick
			e.Bot.Rush = false;
			if ( e.Bot.GoTo == null || Flat( e.LastGoTo, slot ) > 1.5f )
			{
				e.Bot.GoTo = slot;
				e.LastGoTo = slot;
			}
		}
	}

	/// <summary>Its soldiers only go after players it has warned in vain, or who attacked it.</summary>
	public override bool? CanBotTarget( HostileBot bot, RustPlayer player )
	{
		if ( !Mine( bot ) ) return null;
		return Angry( player ) && Fair( player );
	}

	public override bool? CanDamageBot( HostileBot bot, RustLegacy.DamageInfo info )
	{
		if ( !Mine( bot ) ) return null;
		var p = PlayerOf( info.Attacker );
		if ( p != null ) Provoke( p );
		return null;
	}

	public override void OnBotKilled( HostileBot bot, RustPlayer killer, RustLegacy.DamageInfo info )
	{
		// only its own soldiers: any other NPC or animal killed has nothing to do with the patrol
		if ( !Mine( bot ) ) return;
		foreach ( var e in _escorts )
		{
			if ( e.Bot != bot ) continue;
			e.Bot = null;
			e.BackAt = RealTime.Now + Math.Max( 0.2f, _config.EscortRespawnMinutes ) * 60f;
		}
		if ( killer != null && _state == "drive" ) Provoke( killer );
	}

	bool Mine( HostileBot bot )
	{
		if ( bot == null ) return false;
		foreach ( var e in _escorts ) if ( e.Bot == bot ) return true;
		return false;
	}

	RustPlayer PlayerOf( GameObject g )
	{
		if ( g == null || !g.IsValid() ) return null;
		return g.Components.GetInAncestorsOrSelf<RustPlayer>();
	}

	void Provoke( RustPlayer p )
	{
		if ( p == null || _state != "drive" ) return;
		if ( !Angry( p ) ) Notify( p, new PluginNotice { Id = "btr_warn", Style = "banner", Place = "top", Title = "BTR", Text = T( p, "You attacked the patrol. Opening fire!", "Devriyeye saldırdın. Ateş açılıyor!" ), Icon = "gps_fixed", Color = "#ff3030", Seconds = 4 } );
		_angry[p.SteamId] = RealTime.Now;
		_warnings.Remove( p.SteamId );
		if ( _target == null || !Visible( _target ) ) _target = p;
	}

	// ------------------------------------------------------------------ damage

	public override void OnPropDamaged( GameObject prop, RustPlayer attacker, RustLegacy.DamageInfo info )
	{
		if ( prop == null || _state != "drive" ) return;
		if ( prop != _body && prop != _turret && prop != _gun && !_wheels.Contains( prop ) ) return;
		SetPropHealth( prop, 1000000f );   // the health is kept here
		var scale = info.Type == RustLegacy.DamageType.Explosion ? _config.ExplosionScale : info.Type == RustLegacy.DamageType.Melee ? _config.MeleeScale : _config.BulletScale;
		_health -= Math.Max( 0f, info.Amount * scale );
		if ( attacker != null ) Provoke( attacker );
		if ( attacker != null && _state == "drive" && InBase( attacker ) ) StartFlee( attacker );
		if ( _health <= 0f ) Destroyed( attacker );
	}

	/// <summary>Smoke below 50 % health, fire below 25 %.</summary>
	void DamageLook()
	{
		var h = _health / _maxHealth;
		var level = h < 0.25f ? 2 : h < 0.5f ? 1 : 0;
		if ( level == _damageLevel ) return;
		_damageLevel = level;
		SetPropSmoke( _body, level >= 1 ? 6f : 0f );
		SetPropFire( _body, level >= 2 ? 1.2f : 0f, false, 0.6f );
	}

	void Destroyed( RustPlayer killer )
	{
		_state = "wreck";
		_target = null; _watch = null;
		foreach ( var p in Players ) CloseNotice( p, "btr_warn" );
		if ( killer != null ) foreach ( var p in Players ) Reply( p, T( p, $"{killer.DisplayName} destroyed the BTR!", $"{killer.DisplayName} BTR'yi yok etti!" ) );
		else foreach ( var p in Players ) Reply( p, T( p, "The BTR was destroyed!", "BTR yok edildi!" ) );
		_wreckAt = _pos;
		_wreckGone = RealTime.Now + Math.Max( 1f, _config.WreckMinutes ) * 60f;
		Hurt( _pos, 6f, 60f );
		Boom( _pos );
		PlaySound( "meteor_impact", _pos, 2000f );
		if ( _config.ExplosionSound != "" ) PlaySound( _config.ExplosionSound, _pos, 1500f );
		SetPropSound( _body, "blaze_loop", 150f );
		SetLight( _body, "#ff8a2a", 12f );
		SetPropLook( _body, "#3a3a3a", _config.ModelScale );
		if ( _turret != null ) SetPropLook( _turret, "#3a3a3a", _config.ModelScale );
		if ( _gun != null ) SetPropLook( _gun, "#3a3a3a", _config.ModelScale );
		foreach ( var w in _wheels ) if ( w != null ) SetPropLook( w, "#2a2a2a", _config.ModelScale );
		// the wreck stops where it is, the wheels with it
		_speed = 0f;
		Show();

		// the wreck's own fire and smoke once the first blast is past
		var round = _round;
		After( 0.5f, () =>
		{
			if ( _round != round || _body == null || !_body.IsValid ) return;
			// one blaze burns from the turret: from the hull's foot its flames would stay inside
			var onTop = !_config.FireClings && _turret != null && _turret.IsValid;
			SetPropFire( _body, onTop ? 0f : _config.WreckFireMeters, _config.FireClings );
			if ( onTop ) SetPropFire( _turret, _config.WreckFireMeters );
			SetPropSmoke( _body, _config.WreckSmokeSeconds > 0f ? _config.WreckSmokeMeters : 0f );
		} );
		if ( _config.WreckSmokeSeconds > 0f ) After( 0.5f + _config.WreckSmokeSeconds, () => { if ( _round == round && _body != null && _body.IsValid ) SetPropSmoke( _body, 0f ); } );
		for ( var i = 0; i < _config.Crates; i++ )
		{
			var n = i;
			After( 0.6f + n * _config.CrateGapSeconds, () => { if ( _round == round ) DropCrate( n ); } );
		}
		After( Math.Max( 5f, _config.CrateFireSeconds ), () => { if ( _round == round ) OpenCrates(); } );
		foreach ( var p in Players ) ShowIcon( p );
	}

	/// <summary>The explosion. Blast already draws the game's own explosion with its sound: no second one over it. The rest comes in the next moments,
	/// not all in one frame.</summary>
	void Boom( Vector3 spot )
	{
		var round = _round;
		Blast( spot + Vector3.Up * 40f, 6f );
		After( 0.1f, () =>
		{
			if ( _round != round ) return;
			if ( _config.DebrisScale > 0f ) PlayEffect( new PluginEffect { Name = "metal_wall_debris", Scale = _config.DebrisScale }, spot + Vector3.Up * 40f, Vector3.Zero, _config.EffectMeters );
			if ( _config.FireballParticles > 0 ) PlayEffect( new PluginEffect { Image = "fire", Color = "#ff8a2a", Count = _config.FireballParticles, Size = 1.5f, Life = 1.2f, Speed = 14f, Gravity = 0.6f, Radius = 2f }, spot + Vector3.Up * 80f, Vector3.Up, _config.EffectMeters );
		} );
		After( 0.25f, () =>
		{
			if ( _round == round && _config.DustScale > 0f ) PlayEffect( new PluginEffect { Name = "SupplyImpactSmoke", Scale = _config.DustScale }, spot, Vector3.Zero, _config.EffectMeters );
		} );
		for ( var i = 0; i < _config.ExtraBlasts; i++ )
		{
			var at = spot + Rotation.FromYaw( _yaw + i * 120f ).Forward * 3f * Meter;
			After( _config.BlastGapSeconds * (i + 1), () => { if ( _round == round ) Blast( at, 4f ); } );
		}
	}

	/// <summary>One of the burning crates beside the wreck.</summary>
	void DropCrate( int i )
	{
		var near = _pos + Rotation.FromYaw( _yaw + 90f + i * 180f ).Forward * 4f * Meter;
		var at = FreeSpot( near, 4f ) ?? near.WithZ( Ground( near, _pos.z ) );
		// they burn first, as the Apache's, then loot crates take their place
		var crate = SpawnProp( CrateModel, at + Vector3.Up * 10f, Game.Random.Float( 0f, 360f ) );
		if ( crate == null ) return;
		SetPropFire( crate, _config.CrateFireMeters, _config.FireClings, 0.5f );
		_burning.Add( crate );
		_burningAt.Add( at );
	}

	void OpenCrates()
	{
		var round = _round;
		for ( var i = 0; i < _burning.Count; i++ )
			After( i * _config.CrateGapSeconds, () => { if ( _round == round ) OpenCrate(); } );
	}

	/// <summary>The first of the crates that still burn.</summary>
	void OpenCrate()
	{
		if ( _burning.Count == 0 ) return;
		var crate = _burning[0];
		var at = _burningAt[0];
		_burning.RemoveAt( 0 );
		_burningAt.RemoveAt( 0 );
		if ( crate != null && crate.IsValid ) RemoveProp( crate );
		var bag = SpawnLootBag( at + Vector3.Up * 10f, "BTR Crate", "", Math.Max( 60f, _config.WreckMinutes * 60f ), Math.Clamp( _config.CrateSlots, 4, 40 ), CrateModel );
		if ( bag != null ) Fill( bag );
		if ( _burning.Count > 0 ) return;
		// the last one: tell the players
		foreach ( var p in Players )
			if ( Meters( p.WorldPosition, _wreckAt ) < 250 ) Notify( p, new PluginNotice { Title = T( p, "The BTR crates have cooled", "BTR sandıkları soğudu" ), Text = T( p, "They can be opened now", "Artık açılabilirler" ), Icon = "inventory_2", Color = "#ff8a2a", Seconds = 6, Sound = "plugin_start" } );
	}

	void Fill( ItemContainer bag )
	{
		var pool = new List<BtrLoot>();
		foreach ( var l in _config.Loot ) if ( ItemDatabase.Find( l.Item ) != null ) pool.Add( l );
		var want = Game.Random.Int( Math.Max( 1, _config.ItemsPerCrateMin ), Math.Max( _config.ItemsPerCrateMin, _config.ItemsPerCrateMax ) );
		var given = 0;
		for ( var tries = 0; tries < 60 && given < want && pool.Count > 0; tries++ )
		{
			var i = Game.Random.Int( 0, pool.Count - 1 );
			var l = pool[i];
			if ( Game.Random.Float( 0f, 1f ) > l.Chance ) continue;
			Give( bag, l.Item, Game.Random.Int( Math.Max( 1, l.Min ), Math.Max( l.Min, l.Max ) ) );
			pool.RemoveAt( i );
			given++;
		}
	}

	void Blast( Vector3 at, float meters ) => RustLegacy.Protection.Explode( Scene, at + Vector3.Up * 20f, meters * Meter, 0f, null, Rotation.Identity );

	void Hurt( Vector3 at, float around, float damage )
	{
		foreach ( var p in Players )
		{
			if ( !Fair( p ) ) continue;
			var meters = p.WorldPosition.Distance( at ) / Meter;
			if ( meters >= around ) continue;
			p.TakeDamage( new RustLegacy.DamageInfo( damage * (1f - meters / around), RustLegacy.DamageType.Explosion, _body, at ) );
		}
	}

	// ------------------------------------------------------------------ map

	public override void OnPlayerConnected( RustPlayer player ) => ShowIcon( player );

	void ShowIcon( RustPlayer p )
	{
		if ( p == null ) return;
		if ( _state == "drive" && _body != null )
			SetMapIcon( p, "btr", _body, new PluginMapIcon { Icon = _config.Icon, Color = _config.Color, Size = 26, Label = "BTR" } );
		else if ( _state == "wreck" )
			SetMapIcon( p, "btr", _wreckAt, new PluginMapIcon { Icon = "local_fire_department", Color = "#ff8a2a", Size = 24, Label = T( p, "BTR wreck", "BTR enkazı" ) } );
		else RemoveMapIcon( p, "btr" );
	}

	// ------------------------------------------------------------------ cleanup

	/// <summary>Takes out the BTR, its soldiers and everything they left.</summary>
	void Clear()
	{
		_round++;
		_state = "";
		if ( _body != null ) RemoveProp( _body );
		if ( _turret != null ) RemoveProp( _turret );
		if ( _gun != null ) RemoveProp( _gun );
		foreach ( var w in _wheels ) if ( w != null ) RemoveProp( w );
		_body = null; _turret = null; _gun = null;
		_wheels.Clear();
		foreach ( var e in _escorts ) if ( e.Bot != null && e.Bot.IsValid() ) RemoveBot( e.Bot );
		_escorts.Clear();
		foreach ( var c in _burning ) if ( c != null && c.IsValid ) RemoveProp( c );
		_burning.Clear(); _burningAt.Clear();
		_zombie = null; _zombieLeft = 0;
		_target = null; _watch = null;
		_warnings.Clear();
		_angry.Clear();
		foreach ( var p in Players ) { CloseNotice( p, "btr_warn" ); RemoveMapIcon( p, "btr" ); }
	}

	float Flat( Vector3 a, Vector3 b ) => (a - b).WithZ( 0f ).Length / Meter;

	float AngleDiff( float a, float b )
	{
		var d = (a - b) % 360f;
		if ( d > 180f ) d -= 360f;
		if ( d < -180f ) d += 360f;
		return d;
	}

	/// <summary>English or Turkish, as the player chose with the Dil plugin (/lang).</summary>
	string T( RustPlayer p, string english, string turkish )
	{
		if ( p == null ) return english;
		var lang = CallPlugin( "Dil", "lang", p.SteamId );
		return lang == "tr" ? turkish : english;
	}
}
