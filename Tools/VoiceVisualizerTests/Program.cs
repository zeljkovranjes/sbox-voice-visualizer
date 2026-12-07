using System.Reflection;
using Breen;

const int GameBudget = 10_000_000;
const int Budget = 2_000_000_000;

var root = FindRoot( Directory.GetCurrentDirectory() );
if ( root is null )
{
	Console.WriteLine( "Run this inside the addon (no voice_visualizer.sbproj found above the current folder)." );
	return 2;
}

var sandboxSystem = FindSandboxSystem();
if ( sandboxSystem is null )
{
	Console.WriteLine( "Sandbox.System.dll not found: set SBOX_SANDBOX_MANAGED to s&box's bin/managed folder." );
	return 2;
}

var files = new List<string>();
AddAll( files, Path.Combine( root, "Assets", "Code", "Core" ) );
var tests = new List<string>();
AddAll( tests, Path.Combine( root, "Tests" ) );
files.AddRange( tests );

var resolver = new VoiceVisualizerTestResolver( sandboxSystem );
var extensions = new List<Type> { typeof( Enumerable ) };
foreach ( var name in new[] { "Sandbox.SandboxSystemExtensions", "MathX" } )
{
	var type = sandboxSystem.GetType( name );
	if ( type is not null ) extensions.Add( type );
}

var system = new ScriptSystem( new ScriptSystemOptions { Resolver = resolver, ExtensionTypes = extensions } );
var dropped = new Dictionary<string, string>();
ScriptModule module = null;

for ( int round = 0; round <= files.Count; round++ )
{
	module?.Dispose();
	module = new ScriptModule( system, Budget, null, null, new ScriptAssemblyOptions { Name = "voice_visualizer_tests" }, "voice_visualizer_tests" );
	var changes = files.Where( f => !dropped.ContainsKey( f ) ).Select( f => ScriptFileChange.Add( ScriptDocument.Parse( File.ReadAllText( f ), f ) ) ).ToList();
	if ( changes.Count == 0 ) break;
	string thrown = null;
	string thrownFile = null;
	try
	{
		module.ApplyBatch( changes, default );
	}
	catch ( Exception e )
	{
		var frame = ScriptStackTrace.GetFrames( e ).FirstOrDefault( x => files.Contains( x.FilePath ) );
		thrownFile = frame?.FilePath;
		thrown = frame is null ? e.Message : $"({frame.Line},{frame.Column}): {(e as ScriptException)?.Code} {e.Message}";
	}

	var broken = module.Diagnostics.Where( d => d.Severity == Severity.Error && d.FilePath is not null ).GroupBy( d => d.FilePath ).ToList();
	if ( broken.Count == 0 )
	{
		if ( thrown is null ) break;
		if ( thrownFile is null || dropped.ContainsKey( thrownFile ) )
		{
			Console.WriteLine( "Loading failed: " + thrown );
			return 2;
		}

		dropped[thrownFile] = thrown;
		continue;
	}

	foreach ( var file in broken )
	{
		var first = file.First();
		dropped[file.Key] = $"({first.Line},{first.Column}): {first.Code} {first.Message}";
	}
}

var problems = dropped.Count;
foreach ( var pair in dropped.OrderBy( x => x.Key, StringComparer.Ordinal ) )
	Console.WriteLine( $"NOT ENGINE-FREE {Path.GetRelativePath( root, pair.Key )}{pair.Value}" );

foreach ( var test in tests )
{
	var name = Path.GetFileNameWithoutExtension( test );
	if ( !name.EndsWith( "Tests" ) ) continue;
	if ( dropped.ContainsKey( test ) )
	{
		Console.WriteLine( $"FAIL {name}: didn't compile" );
		continue;
	}

	var started = System.Diagnostics.Stopwatch.StartNew();
	try
	{
		var report = module.Run<string>( $"var f = {name}.Run();\nreturn f.Count + \"\\n\" + string.Join( \"\\n\", f );", null, GameBudget );
		var lines = report.Split( '\n' );
		var count = int.Parse( lines[0] );
		if ( count == 0 )
		{
			Console.WriteLine( $"pass {name} ({started.ElapsedMilliseconds} ms)" );
			continue;
		}

		problems++;
		Console.WriteLine( $"FAIL {name}: {count} failure(s)" );
		foreach ( var line in lines.Skip( 1 ) ) Console.WriteLine( "    " + line );
	}
	catch ( Exception e )
	{
		problems++;
		Console.WriteLine( $"FAIL {name}: {e.Message}" );
	}
}

Console.WriteLine( problems == 0 ? "All passed." : $"{problems} problem(s)." );
return problems == 0 ? 0 : 1;

static string FindRoot( string from )
{
	for ( var dir = new DirectoryInfo( from ); dir is not null; dir = dir.Parent )
		if ( File.Exists( Path.Combine( dir.FullName, "voice_visualizer.sbproj" ) ) ) return dir.FullName;
	return null;
}

static Assembly FindSandboxSystem()
{
	var home = Environment.GetFolderPath( Environment.SpecialFolder.UserProfile );
	var folders = new[]
	{
		Environment.GetEnvironmentVariable( "SBOX_SANDBOX_MANAGED" ),
		Environment.GetEnvironmentVariable( "SUPERUSER_SANDBOX_MANAGED" ),
		Path.Combine( home, ".local/share/Steam/steamapps/common/sbox/bin/managed" ),
		@"C:\Program Files (x86)\Steam\steamapps\common\sbox\bin\managed",
	};

	foreach ( var folder in folders )
	{
		if ( string.IsNullOrEmpty( folder ) ) continue;
		var path = Path.Combine( folder, "Sandbox.System.dll" );
		if ( !File.Exists( path ) ) continue;
		AppDomain.CurrentDomain.AssemblyResolve += ( s, e ) =>
		{
			var wanted = Path.Combine( folder, new AssemblyName( e.Name ).Name + ".dll" );
			return File.Exists( wanted ) ? Assembly.LoadFrom( wanted ) : null;
		};
		return Assembly.LoadFrom( path );
	}

	return null;
}

static void AddAll( List<string> into, string folder )
{
	if ( !Directory.Exists( folder ) ) return;
	into.AddRange( Directory.GetFiles( folder, "*.csx", SearchOption.AllDirectories ).OrderBy( x => x, StringComparer.Ordinal ) );
}
