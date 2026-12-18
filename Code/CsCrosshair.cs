using System;
using Sandbox;

/// <summary>
/// CS-style dynamic crosshair: the gap follows the held weapon's real spread
/// (moving, jumping, spraying). Also shows ammo and horizontal speed.
/// Put it on the Player Controller's GameObject.
/// </summary>
public sealed class CsCrosshair : Component
{
	[Property] public Color Color { get; set; } = new Color( 0.3f, 1f, 0.3f, 1f );
	[Property] public float Length { get; set; } = 7;
	[Property] public float Thickness { get; set; } = 2;
	[Property] public float MinGap { get; set; } = 4;
	[Property] public bool ShowAmmo { get; set; } = true;
	[Property] public bool ShowSpeed { get; set; } = true;

	static readonly Vector2[] Dirs = { new( 1, 0 ), new( -1, 0 ), new( 0, 1 ), new( 0, -1 ) };

	PlayerController controller;
	BaseInventoryComponent inventory;
	float gap;

	protected override void OnStart()
	{
		controller = Components.Get<PlayerController>();
		inventory = Components.Get<BaseInventoryComponent>();
	}

	protected override void OnUpdate()
	{
		var cam = Scene.Camera;
		if ( !cam.IsValid() || !controller.IsValid() ) return;

		var weapon = inventory?.ActiveItem as BaseCombatWeapon;

		// Source weapons store spread as the sine of the cone's half-angle; convert to degrees.
		float spreadDeg = 0.5f;
		if ( weapon.IsValid() )
		{
			var s = Math.Max( weapon.CurrentSpread.x, weapon.CurrentSpread.y );
			spreadDeg = s < 0.3f ? MathF.Asin( Math.Clamp( s, 0, 1 ) ).RadianToDegree() : s;
		}

		var halfFov = ( cam.FieldOfView * 0.5f ).DegreeToRadian();
		var target = MathF.Tan( spreadDeg.DegreeToRadian() ) / MathF.Tan( halfFov ) * ( Screen.Width * 0.5f );
		gap = gap.LerpTo( Math.Max( MinGap, target ), Time.Delta * 18 );

#pragma warning disable CS0618 // HudPainter still works
		var hud = cam.Hud;
#pragma warning restore CS0618
		var center = new Vector2( Screen.Width, Screen.Height ) * 0.5f;
		var outline = Color.Black.WithAlpha( 0.8f );

		foreach ( var d in Dirs )
		{
			var a = center + d * gap;
			var b = center + d * ( gap + Length );
			hud.DrawLine( a - d, b + d, Thickness + 2, outline, Vector4.Zero );
			hud.DrawLine( a, b, Thickness, Color, Vector4.Zero );
		}

		if ( ShowAmmo && weapon.IsValid() && weapon.UsesClips )
			hud.DrawText( $"{weapon.Clip1} / {weapon.Ammo1}", 32, Color.White, new Vector2( Screen.Width - 40, Screen.Height - 40 ), TextFlag.RightBottom );

		if ( ShowSpeed )
		{
			var speed = (int)controller.Velocity.WithZ( 0 ).Length;
			hud.DrawText( $"{speed} u/s", 20, Color.White.WithAlpha( 0.7f ), new Vector2( center.x, Screen.Height - 40 ), TextFlag.CenterBottom );
		}
	}
}
