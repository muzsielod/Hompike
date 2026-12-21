using System;
using System.Diagnostics;
using System.Windows.Threading;
using Hompike.App.Domain;

namespace Hompike.App.Services;

/// <summary>
/// Owns autonomous behavior and state transitions. It knows nothing about WPF visuals
/// or the desktop window, which keeps character logic independently testable.
/// </summary>
public sealed class CharacterEngine : IDisposable
{
    private readonly DispatcherTimer _timer;
    private long _lastTimestamp;
    private long _stateSequence;
    private double _stateAge;
    private double _stateDuration = 3.2;
    private double _lookHorizontal;
    private double _lookVertical;
    private double _lookTargetHorizontal;
    private double _lookTargetVertical;
    private double _phase;
    private double _direction = 1;
    private bool _movementEnabled = true;
    private bool _disposed;

    public CharacterState State { get; private set; } = CharacterState.Standing;
    public event Action<CharacterFrame>? FrameUpdated;

    public CharacterEngine()
    {
        _timer = new DispatcherTimer(DispatcherPriority.Render)
        {
            Interval = TimeSpan.FromMilliseconds(33)
        };
        _timer.Tick += OnTick;
    }

    public void Start()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        _lastTimestamp = Stopwatch.GetTimestamp();
        _timer.Start();
        PublishFrame(0);
    }

    public void SetMovementEnabled(bool enabled)
    {
        _movementEnabled = enabled;
        if (!enabled && State == CharacterState.Walking)
            EnterState(CharacterState.Standing);
    }

    public void ReverseDirection() => _direction *= -1;

    public void TrackPointer(double normalizedHorizontalPosition, double normalizedVerticalPosition)
    {
        _lookTargetHorizontal = Math.Clamp(normalizedHorizontalPosition, -1, 1);
        _lookTargetVertical = Math.Clamp(normalizedVerticalPosition, -1, 1);
    }

    public void PointerLeft()
    {
        _lookTargetHorizontal = 0;
        _lookTargetVertical = 0;
    }

    public void ReactToMouse() => EnterState(CharacterState.MouseReaction, 2.4);

    public void Pet() => EnterState(CharacterState.MouseReaction, 2.4);

    public void PreviewState(CharacterState state)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        var duration = DurationFor(state);
        EnterState(state, duration);
        PublishFrame(0);
    }

    private void OnTick(object? sender, EventArgs e)
    {
        var now = Stopwatch.GetTimestamp();
        var delta = Math.Clamp(Stopwatch.GetElapsedTime(_lastTimestamp, now).TotalSeconds, 0, 0.1);
        _lastTimestamp = now;

        if (delta <= 0)
            return;

        _phase += delta;
        _stateAge += delta;

        var lookEase = 1.0 - Math.Exp(-delta * 9.0);
        _lookHorizontal += (_lookTargetHorizontal - _lookHorizontal) * lookEase;
        _lookVertical += (_lookTargetVertical - _lookVertical) * lookEase;

        if (_stateAge >= _stateDuration)
            ChooseNextState();

        PublishFrame(delta);
    }

    private void ChooseNextState()
    {
        var value = Random.Shared.NextDouble();
        var next = value switch
        {
            < 0.15 when _movementEnabled => CharacterState.Walking,
            < 0.29 => CharacterState.Tracking,
            < 0.42 => CharacterState.Sitting,
            < 0.53 => CharacterState.Sniffing,
            < 0.62 => CharacterState.Grooming,
            < 0.70 => CharacterState.Digging,
            < 0.77 => CharacterState.Stretching,
            < 0.83 => CharacterState.EarScratch,
            < 0.855 => CharacterState.Pee,
            < 0.88 => CharacterState.Poop,
            < 0.93 => CharacterState.ShakeOff,
            < 0.97 => CharacterState.Sleeping,
            < 0.985 => CharacterState.LickingMonitor,
            _ => CharacterState.Standing
        };

        EnterState(next);
    }

    private static double DurationFor(CharacterState state) => state switch
    {
        CharacterState.Standing => 6.4,
        CharacterState.Walking => 5.4,
        CharacterState.Sitting => 3.2,
        CharacterState.Sleeping => 6.0,
        CharacterState.Sniffing => 3.2,
        CharacterState.MouseReaction => 2.4,
        CharacterState.Grooming => 4.0,
        CharacterState.LickingMonitor => 3.6,
        CharacterState.Tracking => 4.8,
        CharacterState.Digging => 2.4,
        CharacterState.Stretching => 3.2,
        CharacterState.ShakeOff => 1.8,
        CharacterState.EarScratch => 3.0,
        CharacterState.Pee => 4.8,
        CharacterState.Poop => 5.2,
        _ => 3.0
    };

    private void EnterState(CharacterState state, double? duration = null)
    {
        State = state;
        _stateSequence++;
        _stateAge = 0;
        _stateDuration = duration ?? DurationFor(state);
    }

    private void PublishFrame(double delta)
    {
        var t = _stateAge;
        var bodyBob = 0.0;
        var headAngle = 0.0;
        var lookPitchAngle = _lookVertical * 12.0;
        var lookYawAngle = _lookHorizontal * 24.0;
        var earAngle = 0.0;
        var tailAngle = 2.0;
        var frontLegSwing = 0.0;
        var hindLegSwing = 0.0;
        var bodySquash = 1.0;
        var bodyTilt = 0.0;
        var bodyOffset = 0.0;
        var frontLegLiftAngle = 0.0;
        var nosePulse = 1.0;
        var tongueExtension = 0.0;
        var horizontalDelta = 0.0;
        var eyesClosed = false;
        var showSleepZ = false;

        switch (State)
        {
            case CharacterState.Standing:
                // Quiet breathing, an occasional blink and a relaxed tail.
                bodyBob = 0.20 + Math.Sin(_phase * 1.7) * 0.22;
                headAngle = Math.Sin(_phase * 0.8) * 0.7;
                earAngle = Math.Sin(_phase * 1.2) * 1.2;
                tailAngle = 3.0 + Math.Sin(_phase * 1.5) * 3.5;
                eyesClosed = Math.Sin(_phase * 0.9) > 0.998;
                break;

            case CharacterState.Walking:
                // Match the rigged clip's four strides over this state's 5.4 seconds,
                // so the procedural fallback returns to a neutral step at transitions.
                var gait = (2.0 * Math.PI / 1.35) * t;
                var stride = Math.Sin(gait);
                bodyBob = 0.35 + (0.5 - 0.5 * Math.Cos(gait * 2.0)) * 0.72;
                headAngle = -1.0 + Math.Sin(gait + 0.45) * 1.3;
                earAngle = Math.Sin(gait + 1.0) * 3.5;
                tailAngle = 5.0 + Math.Sin(gait * 0.72 + 0.5) * 10.0;
                frontLegSwing = stride * 17.0;
                hindLegSwing = -stride * 19.0;
                horizontalDelta = _movementEnabled ? _direction * 27.0 * delta : 0;
                break;

            case CharacterState.Sitting:
                // The spine rotates up slightly from the pelvis, lowering the
                // rump while the hind legs fold forward under the body.
                bodyBob = 0.12 + Math.Sin(t * 1.6) * 0.10;
                bodySquash = 0.97;
                bodyTilt = 12.0;
                bodyOffset = -0.045;
                headAngle = -2.0;
                earAngle = Math.Sin(t * 1.4) * 1.2;
                tailAngle = 4.0 + Math.Sin(t * 2.0) * 3.0;
                hindLegSwing = 3.0;
                break;

            case CharacterState.Sleeping:
                // Slow, low-amplitude breathing; no rhythmic whole-body bounce.
                bodyBob = 0.35 + Math.Sin(t * 1.45) * 0.42;
                bodySquash = 0.97;
                headAngle = 7.0 + Math.Sin(t * 0.7) * 1.0;
                earAngle = Math.Sin(t * 0.55) * 0.8;
                tailAngle = 1.0 + Math.Sin(t * 0.5) * 1.5;
                eyesClosed = true;
                showSleepZ = t % 3.2 < 2.0;
                frontLegSwing = 4.0;
                hindLegSwing = 6.0;
                break;

            case CharacterState.Sniffing:
                // Curious upward scenting: nose high, with one forepaw lifted
                // briefly as the dog balances, then set back down.
                bodyBob = 0.16 + Math.Sin(t * 3.8) * 0.15;
                headAngle = 28.0 + Math.Sin(t * 4.8) * 2.5;
                earAngle = Math.Sin(t * 4.0 + 0.8) * 2.8;
                var pawLiftProgress = Math.Clamp(t / 0.9, 0.0, 1.0);
                var pawLiftPulse = Math.Sin(Math.PI * pawLiftProgress);
                frontLegLiftAngle = 20.0 * pawLiftPulse * pawLiftPulse;
                nosePulse = 1.0 + Math.Sin(t * 7.5) * 0.035;
                tailAngle = 3.0 + Math.Sin(t * 1.3) * 2.5;
                break;

            case CharacterState.Grooming:
                // Lower the chest, round the back and reach the muzzle toward the rear flank.
                // Keep the head upright; the rigged clip adds the side-turn and tongue flick.
                bodyBob = 0.08 + Math.Sin(t * 2.2) * 0.06;
                bodyTilt = 5.0 + Math.Sin(t * 1.7) * 1.5;
                bodyOffset = -0.035;
                headAngle = -34.0 + Math.Sin(t * 5.2) * 3.0;
                earAngle = Math.Sin(t * 4.0) * 4.0;
                tailAngle = 12.0 + Math.Sin(t * 4.0) * 5.0;
                frontLegSwing = -5.0;
                hindLegSwing = 5.0;
                tongueExtension = Math.Max(0.0, Math.Sin(t * 8.5)) * 0.45;
                break;

            case CharacterState.LickingMonitor:
                // Lean toward the screen and use short, repeated tongue flicks.
                bodyBob = 0.05 + Math.Sin(t * 2.0) * 0.04;
                bodyTilt = -4.0;
                bodyOffset = -0.02;
                headAngle = -20.0 + Math.Sin(t * 8.5) * 2.5;
                earAngle = Math.Sin(t * 3.0) * 2.0;
                tailAngle = 8.0 + Math.Sin(t * 3.5) * 5.0;
                tongueExtension = Math.Max(0.0, Math.Sin(t * 8.5));
                break;

            case CharacterState.Tracking:
                // Close-to-ground scent work with slow side-to-side nose sweeps.
                bodyBob = 0.06 + Math.Sin(t * 2.0) * 0.04;
                headAngle = -24.0 + Math.Sin(t * 1.55) * 8.0;
                earAngle = Math.Sin(t * 1.8) * 2.0;
                tailAngle = 2.0 + Math.Sin(t * 1.4) * 4.0;
                frontLegSwing = Math.Sin(t * 2.8) * 4.0;
                hindLegSwing = -Math.Sin(t * 2.8 + 0.7) * 3.0;
                nosePulse = 1.0 + Math.Sin(t * 8.0) * 0.04;
                break;

            case CharacterState.Digging:
                // Braced hindquarters and alternating fast forepaw strokes.
                bodyBob = 0.14 + Math.Abs(Math.Sin(t * 10.0)) * 0.10;
                bodyTilt = -4.0;
                headAngle = -22.0 + Math.Sin(t * 5.0) * 2.5;
                earAngle = Math.Sin(t * 5.0) * 2.5;
                tailAngle = 9.0 + Math.Sin(t * 5.0) * 13.0;
                frontLegSwing = Math.Sin(t * 10.0) * 23.0;
                hindLegSwing = Math.Sin(t * 10.0 + 1.0) * 3.0;
                break;

            case CharacterState.Stretching:
                // Low play-bow: chest and front end lowered, rear end extended.
                bodyBob = 0.04;
                bodyTilt = -13.0;
                bodyOffset = -0.03;
                headAngle = -15.0;
                earAngle = 2.0;
                tailAngle = 10.0;
                frontLegSwing = 18.0;
                hindLegSwing = -9.0;
                break;

            case CharacterState.ShakeOff:
                // Rapid shake travels from the shoulders through the head and ears.
                var shake = Math.Sin(t * 24.0);
                bodyBob = 0.18 + shake * 0.12;
                bodyTilt = shake * 3.5;
                headAngle = Math.Sin(t * 24.0 + 0.55) * 15.0;
                earAngle = Math.Sin(t * 24.0 + 0.7) * 22.0;
                tailAngle = Math.Sin(t * 12.0) * 20.0;
                frontLegSwing = Math.Sin(t * 24.0) * 3.0;
                hindLegSwing = Math.Sin(t * 24.0 + 0.4) * 3.0;
                break;

            case CharacterState.EarScratch:
                // Balance on three legs and cycle the near hind paw toward the ear.
                bodyBob = 0.09 + Math.Sin(t * 2.0) * 0.04;
                headAngle = 8.0 + Math.Sin(t * 2.0) * 2.0;
                earAngle = 5.0;
                tailAngle = 5.0 + Math.Sin(t * 3.0) * 3.0;
                frontLegSwing = -2.0;
                hindLegSwing = -34.0 + Math.Max(0.0, Math.Sin(t * 9.0)) * 64.0;
                break;

            case CharacterState.Pee:
                // A brief, balanced hind-leg lift. Ground effect is drawn separately.
                bodyBob = 0.04;
                headAngle = -5.0 + Math.Sin(t * 2.0) * 1.5;
                earAngle = 1.5;
                tailAngle = 17.0 + Math.Sin(t * 3.0) * 2.0;
                hindLegSwing = -34.0;
                break;

            case CharacterState.Poop:
                // Compact squat with the back gently rounded and the tail raised.
                bodyBob = 0.025 + Math.Sin(t * 2.4) * 0.025;
                bodyTilt = -3.0;
                bodyOffset = -0.075;
                headAngle = -18.0 + Math.Sin(t * 2.0) * 1.5;
                earAngle = 2.0;
                tailAngle = 18.0 + Math.Sin(t * 2.5) * 2.0;
                frontLegSwing = -5.0;
                hindLegSwing = 24.0;
                break;

            case CharacterState.MouseReaction:
                // Keep the body settled while the head and tail respond to attention.
                bodyBob = 0.18 + Math.Sin(t * 2.8) * 0.10;
                headAngle = -2.0 + Math.Sin(t * 3.8) * 1.6;
                earAngle = Math.Sin(t * 6.0) * 4.0;
                tailAngle = 4.0 + Math.Sin(t * 9.0) * 15.0;
                frontLegSwing = Math.Sin(t * 4.0) * 3.0;
                hindLegSwing = Math.Sin(t * 4.0 + 0.5) * 2.0;
                break;
        }

        // Ease all non-locomotion actions through a neutral pose. The GLB clips
        // use the same envelope; this also keeps the procedural fallback smooth.
        if (State != CharacterState.Walking && State != CharacterState.Standing)
        {
            static double SmoothStep(double value)
            {
                value = Math.Clamp(value, 0.0, 1.0);
                return value * value * (3.0 - 2.0 * value);
            }

            const double transitionSeconds = 0.28;
            var envelope = Math.Min(
                SmoothStep(t / transitionSeconds),
                SmoothStep((_stateDuration - t) / transitionSeconds));
            bodyBob *= envelope;
            headAngle *= envelope;
            earAngle *= envelope;
            tailAngle = 2.0 + (tailAngle - 2.0) * envelope;
            frontLegSwing *= envelope;
            hindLegSwing *= envelope;
            bodyTilt *= envelope;
            bodyOffset *= envelope;
            frontLegLiftAngle *= envelope;
            nosePulse = 1.0 + (nosePulse - 1.0) * envelope;
            tongueExtension *= envelope;
        }

        FrameUpdated?.Invoke(new CharacterFrame(
            State,
            bodyBob,
            headAngle,
            lookPitchAngle,
            lookYawAngle,
            earAngle,
            tailAngle,
            frontLegSwing,
            hindLegSwing,
            bodySquash,
            bodyTilt,
            bodyOffset,
            frontLegLiftAngle,
            nosePulse,
            tongueExtension,
            horizontalDelta,
            _direction,
            eyesClosed,
            showSleepZ,
            _stateSequence,
            Math.Clamp(_stateAge / Math.Max(0.001, _stateDuration), 0.0, 1.0)));
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        _timer.Stop();
        _timer.Tick -= OnTick;
    }
}
