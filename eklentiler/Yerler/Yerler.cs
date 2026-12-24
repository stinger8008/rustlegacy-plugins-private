// Yerler (Places): put your own models on the map. An admin puts a model where they look; the place is saved
// and comes back at the same spot each time the server starts.
// Install: plugins/Yerler.cs (and "Yerler" in enabled.txt). Texts: English or Turkish (Dil plugin, /lang).
// Commands (admins only), /place or /yer:
//   /place add <model> [size]   Puts the model where you look. Example: /place add models/my_place/house.vmdl 1
//                               The model can be a package of sbox.game too: /place add facepunch.present_box
//   /place rotate <degrees>     Turns the last place. Example: /place rotate 90
//   /place size <number>        Changes the size of the last place (0.05 - 20)
//   /place up <metres>          Moves the last place up (down with a minus)
//   /place list                 Lists every place with its number
//   /place remove [number]      Removes that place, or the one nearest to you
using RustLegacy;

public class YerKaydi
{
	public string Model { get; set; } = "";
	public float X { get; set; }
	public float Y { get; set; }
	public float Z { get; set; }
	public float Yaw { get; set; }
	public float Boyut { get; set; } = 1f;
	public bool Kati { get; set; } = true;
}

public class YerlerData
{
	public List<YerKaydi> Yerler { get; set; } = new List<YerKaydi>();
}

public class Yerler : RustPlugin
{
	public override string Description => "Your own models on the map, saved. /place";

	YerlerData _data;
	readonly List<GameObject> _props = new List<GameObject>();

	public override void OnLoaded()
	{
		_data = LoadData<YerlerData>();
		foreach ( var y in _data.Yerler ) Paket( y.Model );
		AddCommand( "place", OnYer, "Your own models on the map", true, "add | rotate | size | up | list | remove" );
		AddCommand( "yer", OnYer, "Your own models on the map", true, "ekle | don | boyut | yukari | liste | sil" );
		foreach ( var y in _data.Yerler ) _props.Add( Olustur( y ) );
		Puts( $"{_data.Yerler.Count} places loaded" );
	}

	public override void OnUnloaded()
	{
		foreach ( var p in _props ) if ( p != null ) RemoveProp( p );
		_props.Clear();
	}

	// sbox.game packages ("org.package") are loaded by the server and the players.
	void Paket( string model )
	{
		if ( model.Contains( "." ) && !model.Contains( "/" ) ) UsePackage( model );
	}

	GameObject Olustur( YerKaydi y )
	{
		var prop = SpawnProp( y.Model, new Vector3( y.X, y.Y, y.Z ), y.Yaw, y.Kati );
		if ( prop != null && Math.Abs( y.Boyut - 1f ) > 0.001f ) SetPropLook( prop, "#ffffff", y.Boyut );
		return prop;
	}

	void Yenile( int i )
	{
		if ( _props[i] != null ) RemoveProp( _props[i] );
		_props[i] = Olustur( _data.Yerler[i] );
		SaveData( _data );
	}

	void OnYer( ChatCommand cmd )
	{
		var p = cmd.Player;
		var arg = cmd.Arg( 0 );
		// English words of /place, Turkish of /yer
		if ( arg == "add" ) arg = "ekle";
		else if ( arg == "rotate" ) arg = "don";
		else if ( arg == "size" ) arg = "boyut";
		else if ( arg == "up" ) arg = "yukari";
		else if ( arg == "list" ) arg = "liste";
		else if ( arg == "remove" ) arg = "sil";
		var son = _data.Yerler.Count - 1;

		if ( arg == "ekle" )
		{
			var model = cmd.Arg( 1 );
			if ( string.IsNullOrEmpty( model ) ) { Reply( p, L( p, "Example: /place add models/my_place/house.vmdl 1" ) ); return; }
			var boyut = 1f;
			if ( !string.IsNullOrEmpty( cmd.Arg( 2 ) ) && !float.TryParse( cmd.Arg( 2 ), out boyut ) ) boyut = 1f;
			var aim = Aim( p, 200f );
			if ( aim == null || aim.Meters <= 0f ) { Reply( p, L( p, "Look at the ground (within 200 m) and try again." ) ); return; }
			Paket( model );
			var y = new YerKaydi { Model = model, X = aim.Point.x, Y = aim.Point.y, Z = aim.Point.z, Boyut = Math.Clamp( boyut, 0.05f, 20f ) };
			_data.Yerler.Add( y );
			_props.Add( Olustur( y ) );
			SaveData( _data );
			Reply( p, L2( p, "Place #{0} put: {1}. To turn it: /place rotate 90", _data.Yerler.Count, model ) );
			return;
		}

		if ( arg == "don" || arg == "boyut" || arg == "yukari" )
		{
			if ( son < 0 ) { Reply( p, L( p, "No place yet. First /place add" ) ); return; }
			if ( !float.TryParse( cmd.Arg( 1 ), out var sayi ) ) { Reply( p, L( p, "Example: /place rotate 90" ) ); return; }
			var y = _data.Yerler[son];
			if ( arg == "don" ) y.Yaw = ( y.Yaw + sayi ) % 360f;
			else if ( arg == "boyut" ) y.Boyut = Math.Clamp( sayi, 0.05f, 20f );
			else y.Z += sayi * Meter;
			Yenile( son );
			Reply( p, L3( p, "Place #{0}: facing {1}°, size {2}", son + 1, y.Yaw.ToString( "0" ), y.Boyut.ToString( "0.##" ) ) );
			return;
		}

		if ( arg == "liste" )
		{
			if ( son < 0 ) { Reply( p, L( p, "No place yet." ) ); return; }
			for ( int i = 0; i < _data.Yerler.Count; i++ )
			{
				var y = _data.Yerler[i];
				var at = new Vector3( y.X, y.Y, y.Z );
				Reply( p, L3( p, "#{0} {1} ({2} m away)", i + 1, y.Model, Meters( p.WorldPosition, at ).ToString( "0" ) ) );
			}
			return;
		}

		if ( arg == "sil" )
		{
			if ( son < 0 ) { Reply( p, L( p, "No place to remove." ) ); return; }
			var hangi = -1;
			if ( int.TryParse( cmd.Arg( 1 ), out var no ) ) hangi = no - 1;
			else
			{
				var enYakin = float.MaxValue;
				for ( int i = 0; i < _data.Yerler.Count; i++ )
				{
					var y = _data.Yerler[i];
					var m = Meters( p.WorldPosition, new Vector3( y.X, y.Y, y.Z ) );
					if ( m < enYakin ) { enYakin = m; hangi = i; }
				}
			}
			if ( hangi < 0 || hangi >= _data.Yerler.Count ) { Reply( p, L( p, "No such place. See /place list." ) ); return; }
			if ( _props[hangi] != null ) RemoveProp( _props[hangi] );
			_props.RemoveAt( hangi );
			_data.Yerler.RemoveAt( hangi );
			SaveData( _data );
			Reply( p, L1( p, "Place #{0} removed.", hangi + 1 ) );
			return;
		}

		Reply( p, L( p, "/place add <model> [size], /place rotate <degrees>, /place size <number>, /place up <metres>, /place list, /place remove [number]" ) );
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
