namespace Hompike.App.Domain;

/// <summary>
/// A render-ready snapshot produced by the character engine.
/// Angles are in degrees; distances are in device-independent WPF units.
/// BodyRotation is the 3D roll angle around the dog's longitudinal axis.
/// </summary>
public readonly record struct CharacterFrame(
    CharacterState State,
    double BodyBob,
    double BodyRotation,
    double HeadAngle,
    double TailAngle,
    double LegSwing,
    double BodySquash,
    double OverallScale,
    double NosePulse,
    double HorizontalDelta,
    double FacingDirection,
    bool EyesClosed,
    bool ShowSleepZ);
