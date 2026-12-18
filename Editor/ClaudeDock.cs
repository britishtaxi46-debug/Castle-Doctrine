using Editor;
using Sandbox;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

/// <summary>
/// A chat panel that runs Claude Code on this project. Open it from View > Claude.
/// </summary>
[Dock( "Editor", "Claude", "smart_toy", DockArea.Bottom )]
public class ClaudeDock : Widget
{
	readonly TextEdit _log;
	readonly LineEdit _input;
	readonly Button _send;
	readonly Label _status;

	int _shown;
	int _version = -1;

	public ClaudeDock( Widget parent ) : base( parent )
	{
		Layout = Layout.Column();
		Layout.Margin = 4;
		Layout.Spacing = 4;

		_log = Layout.Add( new TextEdit( this ) { ReadOnly = true }, 1 );

		var row = Layout.AddRow();
		row.Spacing = 4;

		_input = row.Add( new LineEdit( this ), 1 );
		_input.PlaceholderText = "Tell Claude what to build or change, then press Enter";
		_input.ReturnPressed += Send;

		_send = row.Add( new Button( "Send", "send", this ) );
		_send.Clicked = SendOrStop;

		var fresh = row.Add( new Button( "New chat", "add_comment", this ) );
		fresh.Clicked = ClaudeChat.Reset;

		_status = Layout.Add( new Label( "", this ) );
	}

	void SendOrStop()
	{
		if ( ClaudeChat.Busy ) ClaudeChat.Stop();
		else Send();
	}

	void Send()
	{
		var text = _input.Text?.Trim();
		if ( string.IsNullOrEmpty( text ) || ClaudeChat.Busy ) return;

		if ( ClaudeChat.Send( text ) )
			_input.Text = "";
	}

	[EditorEvent.Frame]
	public void Tick()
	{
		ClaudeChat.Poll();

		if ( _version != ClaudeChat.Version )
		{
			_version = ClaudeChat.Version;
			_shown = 0;
			_log.PlainText = "";
		}

		if ( _shown < ClaudeChat.Lines.Count )
		{
			while ( _shown < ClaudeChat.Lines.Count )
				_log.AppendHtml( ClaudeChat.Lines[_shown++] );

			_log.ScrollToBottom();
		}

		var label = ClaudeChat.Busy ? "Stop" : "Send";
		if ( _send.Text != label )
		{
			_send.Text = label;
			_send.Icon = ClaudeChat.Busy ? "stop" : "send";
		}

		var status = ClaudeChat.Status;
		if ( _status.Text != status )
			_status.Text = status;
	}
}

/// <summary>
/// The conversation. Claude Code writes its output to a file that we read every frame, rather than
/// on a background thread, so a reply in progress survives the editor hotloading code.
/// </summary>
static class ClaudeChat
{
	const string Instructions =
		"You are running inside a small chat panel docked in the s&box editor. "
		+ "The user cannot code, so do the work yourself and explain results briefly in plain words. "
		+ "Use the sbox-native MCP tools to inspect and change the open editor, and edit code files directly. "
		+ "After changing code, check that it compiled and fix any errors. "
		+ "Never close or restart the editor. Never publish. Ask before deleting files or assets, "
		+ "and before installing packages. You cannot show permission prompts here.";

	public static List<string> Lines { get; } = new();
	public static int Version { get; private set; }
	public static bool Busy { get; private set; }

	static Process _process;
	static string _sessionId;
	static string _outPath;
	static string _errPath;
	static long _offset;
	static DateTime _started;
	static string _activity = "";
	static bool _gotResult;
	static bool _stopped;

	public static string Status => Busy
		? $"Working... {(int)(DateTime.UtcNow - _started).TotalSeconds}s  {_activity}"
		: "Ready";

	public static void Reset()
	{
		if ( Busy ) Stop();
		_sessionId = null;
		Lines.Clear();
		Version++;
	}

	public static void Stop()
	{
		if ( !Busy ) return;

		_stopped = true;
		try { _process?.Kill( true ); }
		catch ( Exception e ) { Add( "Could not stop Claude: " + e.Message, "#f66" ); }

		Finish();
	}

	public static bool Send( string text )
	{
		Add( "You: " + text, "#7ab8ff" );

		try
		{
			var folder = Path.Combine( Path.GetTempPath(), "sbox-claude-dock", Environment.ProcessId.ToString() );
			Directory.CreateDirectory( folder );

			// New file names every time, in case a stopped process still holds the old ones
			var id = Guid.NewGuid().ToString( "N" );
			var inPath = Path.Combine( folder, id + ".in.txt" );
			_outPath = Path.Combine( folder, id + ".out.txt" );
			_errPath = Path.Combine( folder, id + ".err.txt" );

			// The message goes through a file, never the command line
			File.WriteAllText( inPath, text, new UTF8Encoding( false ) );

			var claude = "claude -p --output-format stream-json --verbose"
				+ " --permission-mode acceptEdits"
				+ " --allowedTools \"mcp__sbox-native\""
				+ $" --append-system-prompt \"{Instructions}\"";

			if ( Guid.TryParse( _sessionId, out var session ) )
				claude += $" --resume {session}";

			var info = new ProcessStartInfo( "cmd.exe" )
			{
				Arguments = $"/d /s /c \"{claude} < \"{inPath}\" > \"{_outPath}\" 2> \"{_errPath}\"\"",
				WorkingDirectory = Project.Current.GetRootPath(),
				UseShellExecute = false,
				CreateNoWindow = true,
			};

			// Steam may have started before Claude Code was added to the PATH
			var home = Environment.GetFolderPath( Environment.SpecialFolder.UserProfile );
			var roaming = Environment.GetFolderPath( Environment.SpecialFolder.ApplicationData );
			info.Environment["PATH"] = string.Join( ";",
				Environment.GetEnvironmentVariable( "PATH" ),
				Path.Combine( home, ".local", "bin" ),
				Path.Combine( roaming, "npm" ) );

			_offset = 0;
			_activity = "";
			_gotResult = false;
			_stopped = false;
			_started = DateTime.UtcNow;
			_process = Process.Start( info );
			Busy = true;
			return true;
		}
		catch ( Exception e )
		{
			Add( "Could not start Claude Code: " + e.Message, "#f66" );
			return false;
		}
	}

	public static void Poll()
	{
		if ( !Busy ) return;

		// Check for exit before reading, so nothing written just before it is missed
		var exited = _process is null || _process.HasExited;

		ReadOutput();

		if ( !exited ) return;

		if ( !_gotResult && !_stopped )
		{
			var error = "";
			try { error = File.ReadAllText( _errPath ).Trim(); } catch ( IOException ) { }
			Add( string.IsNullOrEmpty( error ) ? "Claude Code stopped without replying." : error, "#f66" );
		}

		Finish();
	}

	static void Finish()
	{
		Busy = false;
		_process?.Dispose();
		_process = null;
	}

	static void ReadOutput()
	{
		byte[] data;

		try
		{
			if ( !File.Exists( _outPath ) ) return;

			using var stream = new FileStream( _outPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete );
			if ( stream.Length <= _offset ) return;

			stream.Position = _offset;
			data = new byte[stream.Length - _offset];
			stream.ReadExactly( data );
		}
		catch ( IOException )
		{
			return;
		}

		// Only take whole lines; the rest is picked up next time
		var end = Array.LastIndexOf( data, (byte)'\n' );
		if ( end < 0 ) return;

		_offset += end + 1;

		foreach ( var line in Encoding.UTF8.GetString( data, 0, end ).Split( '\n', StringSplitOptions.RemoveEmptyEntries ) )
		{
			try
			{
				using var json = JsonDocument.Parse( line );
				Handle( json.RootElement );
			}
			catch ( Exception e ) when ( e is JsonException or InvalidOperationException or KeyNotFoundException )
			{
				// Not a message we understand
			}
		}
	}

	static string Get( JsonElement e, string name )
		=> e.TryGetProperty( name, out var v ) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

	static void Handle( JsonElement message )
	{
		_sessionId = Get( message, "session_id" ) ?? _sessionId;

		switch ( Get( message, "type" ) )
		{
			case "assistant":
				foreach ( var block in message.GetProperty( "message" ).GetProperty( "content" ).EnumerateArray() )
				{
					switch ( Get( block, "type" ) )
					{
						case "text":
							Add( Get( block, "text" ), null );
							break;

						case "tool_use":
							_activity = ToolName( block );
							Add( _activity, "#888" );
							break;
					}
				}
				break;

			case "result":
				_gotResult = true;

				if ( message.TryGetProperty( "is_error", out var failed ) && failed.ValueKind == JsonValueKind.True )
					Add( Get( message, "result" ) ?? "Something went wrong: " + Get( message, "subtype" ), "#f66" );

				if ( message.TryGetProperty( "permission_denials", out var denied ) && denied.ValueKind == JsonValueKind.Array && denied.GetArrayLength() > 0 )
				{
					var names = denied.EnumerateArray().Select( x => Get( x, "tool_name" ) ).Distinct();
					Add( "Not allowed from this panel: " + string.Join( ", ", names ), "#fb4" );
				}
				break;
		}
	}

	static string ToolName( JsonElement block )
	{
		var name = Get( block, "name" ) ?? "tool";
		var label = name.Split( "__" ).Last();

		if ( block.TryGetProperty( "input", out var input ) && input.ValueKind == JsonValueKind.Object )
		{
			var file = Get( input, "file_path" );
			var detail = file is not null ? Path.GetFileName( file ) : Get( input, "name" );
			if ( !string.IsNullOrEmpty( detail ) ) label += ": " + detail;
		}

		return label;
	}

	static void Add( string text, string color )
	{
		if ( string.IsNullOrWhiteSpace( text ) ) return;

		var html = WebUtility.HtmlEncode( text.Trim() ).Replace( "\r", "" ).Replace( "\n", "<br>" );
		html = Regex.Replace( html, @"\*\*(.+?)\*\*", "<b>$1</b>" );
		html = Regex.Replace( html, "`([^`]+)`", "<i>$1</i>" );

		Lines.Add( color is null ? $"<span>{html}</span><br>" : $"<span style=\"color: {color};\">{html}</span><br>" );
	}
}
