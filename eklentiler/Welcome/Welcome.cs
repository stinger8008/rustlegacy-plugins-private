using RustLegacy;

public class Welcome : RustPlugin
{
	public override string Description => "A welcome line when someone joins, and /online.";

	public override void OnLoaded()
	{
		AddCommand( "online", cmd => Reply( cmd.Player, L1( cmd.Player, "{0} players online", Players.Count() ) ), "How many players are online" );
	}

	public override void OnPlayerConnected( RustPlayer player )
	{
		foreach ( var p in Players ) Reply( p, L1( p, "{0} washed up on the beach. Welcome!", player.DisplayName ) );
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
