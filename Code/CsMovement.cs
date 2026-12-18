using Sandbox;
using Sandbox.Movement;

/// <summary>
/// CS-style movement on top of the PlayerController: locked first person,
/// hold space to bunny hop, air strafing that gains speed, no air drag.
/// </summary>
public sealed class CsMovement : Component
{
	[Property] public bool HoldSpaceToBhop { get; set; } = true;
	[Property] public float AirAcceleration { get; set; } = 100;
	[Property] public float AirSpeedCap { get; set; } = 30;
	[Property] public float WalkSpeed { get; set; } = 250;
	[Property] public float ShiftWalkSpeed { get; set; } = 130;
	[Property] public float JumpSpeed { get; set; } = 300;

	protected override void OnStart()
	{
		var pc = Components.Get<PlayerController>();
		if ( !pc.IsValid() ) return;

		pc.ThirdPerson = false;
		pc.ToggleCameraModeButton = "View"; // C toggles third person
		// Body/arms visibility is left to the controller and the weapon's viewmodel.

		pc.HoldToJump = HoldSpaceToBhop;
		pc.AirFriction = 0;
		pc.EnableJumpBoost = false;
		pc.CoyoteTime = 0;
		pc.JumpSpeed = JumpSpeed;

		// CS: run by default, hold Shift to walk.
		pc.RunByDefault = true;
		pc.RunSpeed = WalkSpeed;
		pc.WalkSpeed = ShiftWalkSpeed;

		var walk = Components.Get<MoveModeWalk>();
		if ( walk.IsValid() )
		{
			walk.EnableAirStrafing = true;
			walk.EnableBunnyHopping = true;
			walk.AirAcceleration = AirAcceleration;
			walk.AirSpeedCap = AirSpeedCap;
			walk.JumpMomentumRetention = 1;
			walk.BunnyHopRecoveryTime = 0.1f;
		}
	}
}
