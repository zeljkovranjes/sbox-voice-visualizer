using System.Reflection;

// Verifies every Voice Visualizer .csx against the installed s&box Breen compiler, Sandbox TypeLibrary, networking
// codegen, member access list, and Breen lints.
// Usage:
//   dotnet run --project Tools/VoiceVisualizerCompile                        (standalone: excludes voicevisualizer/Superuser/)
//   dotnet run --project Tools/VoiceVisualizerCompile -- --with-superuser <superuser-assets-dir>
//   dotnet run --project Tools/VoiceVisualizerCompile -- --test-isolation    (verifies only the Superuser folder fails without Superuser)

var managed = SuperuserEngine.FindManaged();
if ( managed is null )
{
	Console.WriteLine( "s&box not found: set SBOX_SANDBOX_MANAGED to its bin/managed folder." );
	return 2;
}

AppDomain.CurrentDomain.AssemblyResolve += ( s, e ) =>
{
	var wanted = Path.Combine( managed, new AssemblyName( e.Name ).Name + ".dll" );
	return File.Exists( wanted ) ? Assembly.LoadFrom( wanted ) : null;
};

return Check.Run( managed, args );

static class Check
{
	public static int Run( string managed, string[] args )
	{
		var root = FindRoot( Directory.GetCurrentDirectory() );
		if ( root is null )
		{
			Console.WriteLine( "voice_visualizer.sbproj not found above the current directory." );
			return 2;
		}

		var game = SuperuserEngine.FindGame( managed );
		if ( game is null )
		{
			Console.WriteLine( "package.facepunch.sandbox.dll not found." );
			return 2;
		}

		var engine = SuperuserEngine.Load( managed, game );
		var breen = typeof( Breen.ScriptModule ).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split( '+' )[0];
		var assets = Path.Combine( root, "Assets" );

		string superuserDir = null;
		var testIsolation = false;
		for ( var i = 0; i < args.Length; i++ )
		{
			if ( args[i] == "--with-superuser" && i + 1 < args.Length )
			{
				superuserDir = Path.GetFullPath( args[++i] );
			}
			else if ( args[i] == "--test-isolation" )
			{
				testIsolation = true;
			}
		}

		var sources = new Dictionary<string, string>( StringComparer.Ordinal );
		var locations = new Dictionary<string, string>( StringComparer.Ordinal );
		var ownKeys = new HashSet<string>( StringComparer.Ordinal );

		// Add our own scripts (skip Integration/ in pure standalone mode)
		foreach ( var file in Directory.GetFiles( assets, "*.csx", SearchOption.AllDirectories ).OrderBy( x => x, StringComparer.Ordinal ) )
		{
			var rel = Path.GetRelativePath( assets, file ).Replace( '\\', '/' );
			if ( superuserDir is null && !testIsolation && rel.StartsWith( "Code/voicevisualizer/Superuser/", StringComparison.OrdinalIgnoreCase ) ) continue;
			var key = rel.ToLowerInvariant();
			sources[key] = File.ReadAllText( file );
			locations[key] = "Assets/" + rel;
			ownKeys.Add( key );
		}

		// Optionally mount Superuser's scripts under a clean project-relative prefix (no ..)
		if ( superuserDir is not null )
		{
			foreach ( var file in Directory.GetFiles( superuserDir, "*.csx", SearchOption.AllDirectories ).OrderBy( x => x, StringComparer.Ordinal ) )
			{
				var rel = Path.GetRelativePath( superuserDir, file ).Replace( '\\', '/' );
				var key = "superuser/" + rel.ToLowerInvariant();
				if ( sources.TryAdd( key, File.ReadAllText( file ) ) ) locations[key] = "superuser/" + rel;
			}
		}

		var mode = superuserDir is not null ? "with-superuser" : testIsolation ? "isolation-check" : "standalone";
		Console.WriteLine( $"[{mode}] {sources.Count} scripts ({ownKeys.Count} own), Breen {breen}" );

		var errors = SuperuserCompiler.Compile( engine, sources, out var published );
		// Without Superuser its name is unknown, which only matters when the line runs: allowed on a line that checks first
		if ( superuserDir is null ) errors.RemoveAll( p => Guarded( sources, p ) );
		if ( testIsolation )
		{
			// Verify ONLY the Superuser files in Code/voicevisualizer/Superuser/ failed and everything else compiled clean
			var integrationFailed = errors.Any( e => (e.File ?? "").StartsWith( "code/voicevisualizer/superuser/", StringComparison.OrdinalIgnoreCase ) );
			var otherErrors = errors.Where( e => !(e.File ?? "").StartsWith( "code/voicevisualizer/superuser/", StringComparison.OrdinalIgnoreCase ) ).ToList();
			foreach ( var p in otherErrors ) Console.WriteLine( $"error {Where( p, locations )}: {p.Code} {p.Message}" );
			if ( !integrationFailed || otherErrors.Count > 0 )
			{
				Console.WriteLine( $"Isolation check FAILED (integrationFailed={integrationFailed}, otherErrors={otherErrors.Count})." );
				return 1;
			}

			Console.WriteLine( "Isolation check passed: only the Superuser files in Code/voicevisualizer/Superuser/ fail without Superuser; all standalone scripts publish cleanly." );
			return 0;
		}

		errors.AddRange( SuperuserMembers.Run( engine, sources, published ) );
		if ( superuserDir is null ) errors.RemoveAll( p => Guarded( sources, p ) );
		var lint = SuperuserLint.Run( engine, sources );

		var ownErrors = errors.Where( p => ownKeys.Contains( p.File ?? "" ) || superuserDir is null ).Distinct().ToList();
		var ownLint = lint.Where( p => ownKeys.Contains( p.File ?? "" ) && !SuperuserLint.HouseRules.Contains( p.Code ) ).Distinct().ToList();
		var ownWarnings = lint.Where( p => ownKeys.Contains( p.File ?? "" ) && SuperuserLint.HouseRules.Contains( p.Code ) ).Distinct().ToList();

		foreach ( var p in ownErrors ) Console.WriteLine( $"error {Where( p, locations )}: {p.Code} {p.Message}" );
		foreach ( var p in ownLint ) Console.WriteLine( $"lint {Where( p, locations )}: {p.Code} {p.Message}" );
		foreach ( var p in ownWarnings ) Console.WriteLine( $"warning {Where( p, locations )}: {p.Code} {p.Message}" );

		var failed = ownErrors.Count + ownLint.Count;
		Console.WriteLine( failed == 0 ? $"[{mode}] Compiles clean, 0 lint findings, {ownWarnings.Count} warning(s)." : $"[{mode}] {ownErrors.Count} error(s), {ownLint.Count} lint finding(s)." );
		return failed == 0 ? 0 : 1;
	}

	static bool Guarded( Dictionary<string, string> sources, CompileProblem p )
	{
		if ( p.Code is not ("SCR_NAME" or "SCR_UNCHECKED") || !sources.TryGetValue( p.File ?? "", out var text ) ) return false;
		var lines = text.Split( '\n' );
		return p.Line >= 1 && p.Line <= lines.Length && lines[p.Line - 1].Contains( "TypeLibrary.GetType( \"Superuser\" ) is not null && Superuser.IsReady()" );
	}

	static string Where( CompileProblem p, Dictionary<string, string> locations ) =>
		$"{(locations.TryGetValue( p.File ?? "", out var path ) ? path : p.File)}({p.Line},{p.Column})";

	static string FindRoot( string from )
	{
		for ( var dir = new DirectoryInfo( from ); dir is not null; dir = dir.Parent )
			if ( File.Exists( Path.Combine( dir.FullName, "voice_visualizer.sbproj" ) ) ) return dir.FullName;
		return null;
	}
}
