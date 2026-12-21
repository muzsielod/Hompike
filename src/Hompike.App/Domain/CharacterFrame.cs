namespace Hompike.App.Domain;

/// <summary>
/// A render-ready animation snapshot.
/// Angles are in degrees; distances are in device-independent WPF units.
/// </summary>
public readonly record struct CharacterFrame(
    CharacterState State,
    double BodyBob,
    double HeadAngle,
    double LookPitchAngle,
    double LookYawAngle,
    double EarAngle,
    double TailAngle,
    double FrontLegSwing,
    double HindLegSwing,
    double BodySquash,
    double BodyTilt,
    double BodyOffset,
    double FrontLegLiftAngle,
    double NosePulse,
    double TongueExtension,
    double HorizontalDelta,
    double FacingDirection,
    bool EyesClosed,
    bool ShowSleepZ,
    long StateSequence,
    double StateProgress);
