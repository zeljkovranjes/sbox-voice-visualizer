/// <summary>
/// The strip over a talking player's head: the picture of their card again, without a background, sized and faded by
/// distance. It only shows while there is a voice to draw.
/// </summary>
public sealed class VoiceVisualizerWorldBar
{
	Sandbox.UI.Panel _root;
	bool _shown;
	float _width;
	float _opacity = -1f;
	float _clear = -1f;

	public VoiceVisualizerWorldBar( Sandbox.UI.Panel parent, VoiceVisualizerCanvas canvas )
	{
		_root = parent.AddChild<Sandbox.UI.Panel>();
		_root.Style.Position = PositionMode.Absolute;
		_root.Style.PointerEvents = PointerEvents.None;
		_root.Style.Overflow = OverflowMode.Hidden;
		_root.Style.Display = DisplayMode.None;
		canvas.Mirror( _root );
	}

	/// <summary><paramref name="at"/> is the head on the screen, in interface pixels.</summary>
	public void Show( Vector2 at, VoiceVisualizerSpeaker speaker, VoiceVisualizerCanvas canvas, float scale )
	{
		var opacity = VoiceVisualizerSpatialMath.WorldBarAlpha( speaker.Distance, VoiceVisualizerSpatialMath.VisualRange ) * speaker.Fade;
		if ( opacity <= 0.02f )
		{
			Hide();
			return;
		}

		if ( !_shown )
		{
			_shown = true;
			_root.Style.Display = DisplayMode.Flex;
		}

		var width = MathF.Round( VoiceVisualizerCardSize.WorldWidth * scale * VoiceVisualizerSpatialMath.WorldBarScale( speaker.Distance, VoiceVisualizerSpatialMath.VisualRange ) );
		// Styles that leave room for the name are centred on what they draw
		var clear = canvas.Clear;
		if ( width != _width || clear != _clear )
		{
			_width = width;
			_clear = clear;
			var full = width / (1f - clear);
			_root.Style.Width = Length.Pixels( full );
			_root.Style.Height = Length.Pixels( MathF.Round( full * canvas.Height / canvas.Width ) );
			_root.Style.Set( "transform", clear > 0f ? "translate( -71%, -100% )" : "translate( -50%, -100% )" );
		}

		_root.Style.Left = Length.Pixels( at.x );
		_root.Style.Top = Length.Pixels( at.y );
		if ( MathF.Abs( opacity - _opacity ) > 0.015f )
		{
			_opacity = opacity;
			_root.Style.Opacity = opacity;
		}
	}

	public void Hide()
	{
		if ( !_shown ) return;
		_shown = false;
		_root.Style.Display = DisplayMode.None;
	}
}
