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
    private double _stateAge;
    private double _stateDuration = 3.2;
    private double _lookDirection;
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

    public void TrackPointer(double normalizedHorizontalPosition) =>
        _lookDirection = Math.Clamp(normalizedHorizontalPosition, -1, 1);

    public void PointerLeft() => _lookDirection *= 0.35;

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
            < 0.88 => CharacterState.ShakeOff,
            < 0.94 => CharacterState.Sleeping,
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
        CharacterState.Tracking => 4.8,
        CharacterState.Digging => 2.4,
        CharacterState.Stretching => 3.2,
        CharacterState.ShakeOff => 1.8,
        CharacterState.EarScratch => 3.0,
        _ => 3.0
    };

    private void EnterState(CharacterState state, double? duration = null)
    {
        State = state;
        _stateAge = 0;
        _stateDuration = duration ?? DurationFor(state);
    }

    private void PublishFrame(double delta)
    {
        var t = _stateAge;
        var bodyBob = 0.0;
        var headAngle = _lookDirection * 4.0;
        var earAngle = 0.0;
        var tailAngle = 2.0;
        var frontLegSwing = 0.0;
        var hindLegSwing = 0.0;
        var bodySquash = 1.0;
        var bodyTilt = 0.0;
        var bodyOffset = 0.0;
        var frontLegLiftAngle = 0.0;
        var nosePulse = 1.0;
        var horizontalDelta = 0.0;
        var eyesClosed = false;
        var showSleepZ = false;

        switch (State)
        {
            case CharacterState.Standing:
                // Quiet breathing, an occasional blink and a relaxed tail.
                bodyBob = 0.20 + Math.Sin(_phase * 1.7) * 0.22;
                headAngle = _lookDirection * 4.0 + Math.Sin(_phase * 0.8) * 0.7;
                earAngle = Math.Sin(_phase * 1.2) * 1.2;
                tailAngle = 3.0 + Math.Sin(_phase * 1.5) * 3.5;
                eyesClosed = Math.Sin(_phase * 0.9) > 0.998;
                break;

            case CharacterState.Walking:
                // A slow diagonal four-beat/trot cycle. Near and far legs are
                // mirrored by the renderer to create diagonal footfall pairs.
                var gait = t * 7.0;
                var stride = Math.Sin(gait);
                bodyBob = 0.35 + (0.5 - 0.5 * Math.Cos(gait * 2.0)) * 0.72;
                headAngle = -1.0 + _lookDirection * 3.5 + Math.Sin(gait + 0.45) * 1.3;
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
                headAngle = -2.0 + _lookDirection * 3.0;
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
                // briefly as the dog balances and samples the air.
                bodyBob = 0.16 + Math.Sin(t * 3.8) * 0.15;
                headAngle = 28.0 + Math.Sin(t * 4.8) * 2.5 + _lookDirection * 1.5;
                earAngle = Math.Sin(t * 4.0 + 0.8) * 2.8;
                frontLegLiftAngle = 48.0 + Math.Sin(t * 4.2) * 4.0;
                nosePulse = 1.0 + Math.Sin(t * 7.5) * 0.035;
                tailAngle = 3.0 + Math.Sin(t * 1.3) * 2.5;
                break;

            case CharacterState.Grooming:
                // Brief, relaxed hindquarter grooming: tuck the head back and down,
                // hold a forepaw close and give the tail a small balancing lift.
                bodyBob = 0.12 + Math.Sin(t * 2.2) * 0.10;
                headAngle = 205.0 + Math.Sin(t * 5.2) * 6.0;
                earAngle = Math.Sin(t * 4.0) * 3.0;
                tailAngle = 14.0 + Math.Sin(t * 4.0) * 4.0;
                frontLegSwing = -7.0;
                hindLegSwing = 3.0;
                break;

            case CharacterState.MouseReaction:
                // A curious head turn and a brief, irregular tail wag.
                bodyBob = 0.22 + Math.Abs(Math.Sin(t * 4.0)) * 0.55;
                headAngle = -2.0 + _lookDirection * 5.0 + Math.Sin(t * 3.8) * 1.6;
                earAngle = Math.Sin(t * 6.0) * 4.0;
                tailAngle = 4.0 + Math.Sin(t * 9.0) * 15.0;
                frontLegSwing = Math.Sin(t * 4.0) * 3.0;
                hindLegSwing = Math.Sin(t * 4.0 + 0.5) * 2.0;
                break;
        }

        FrameUpdated?.Invoke(new CharacterFrame(
            State,
            bodyBob,
            headAngle,
            earAngle,
            tailAngle,
            frontLegSwing,
            hindLegSwing,
            bodySquash,
            bodyTilt,
            bodyOffset,
            frontLegLiftAngle,
            nosePulse,
            horizontalDelta,
            _direction,
            eyesClosed,
            showSleepZ));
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
