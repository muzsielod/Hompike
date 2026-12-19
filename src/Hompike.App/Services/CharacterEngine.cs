using System;
using System.Diagnostics;
using System.Windows.Threading;
using Hompike.App.Domain;

namespace Hompike.App.Services;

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
    public void ReactToMouse() => EnterState(CharacterState.MouseReaction, 1.45);
    public void Pet() => EnterState(CharacterState.MouseReaction, 2.15);

    public void PreviewState(CharacterState state)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        var duration = state switch
        {
            CharacterState.Rolling => 2.2,
            CharacterState.Sleeping => 5.5,
            CharacterState.MouseReaction => 2.1,
            _ => 4.0
        };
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
        if (_movementEnabled && value < 0.25)
            EnterState(CharacterState.Walking);
        else if (value < 0.45)
            EnterState(CharacterState.Sitting);
        else if (value < 0.64)
            EnterState(CharacterState.Sniffing);
        else if (value < 0.79)
            EnterState(CharacterState.Sleeping);
        else if (value < 0.90)
            EnterState(CharacterState.Standing);
        else
            EnterState(CharacterState.Rolling);
    }

    private void EnterState(CharacterState state, double? duration = null)
    {
        State = state;
        _stateAge = 0;
        _stateDuration = duration ?? state switch
        {
            CharacterState.Standing => Random.Shared.NextDouble() * 2.5 + 2.0,
            CharacterState.Walking => Random.Shared.NextDouble() * 4.0 + 4.0,
            CharacterState.Sitting => Random.Shared.NextDouble() * 2.0 + 2.5,
            CharacterState.Sleeping => Random.Shared.NextDouble() * 6.0 + 7.0,
            CharacterState.Sniffing => Random.Shared.NextDouble() * 1.8 + 1.8,
            CharacterState.Rolling => Random.Shared.NextDouble() * 0.6 + 1.5,
            CharacterState.MouseReaction => 1.45,
            _ => 3.0
        };
    }

    private void PublishFrame(double delta)
    {
        var t = _stateAge;
        var bodyBob = 0.0;
        var bodyRotation = 0.0;
        var headAngle = _lookDirection * 5.0;
        var tailAngle = Math.Sin(_phase * 3.2) * 5.0;
        var legSwing = 0.0;
        var bodySquash = 1.0;
        var nosePulse = 1.0;
        var horizontalDelta = 0.0;
        var eyesClosed = false;
        var showSleepZ = false;

        switch (State)
        {
            case CharacterState.Standing:
                bodyBob = Math.Sin(_phase * 2.1) * 1.2;
                tailAngle = Math.Sin(_phase * 4.4) * 8.0;
                eyesClosed = Math.Sin(_phase * 1.7) > 0.995;
                break;

            case CharacterState.Walking:
                bodyBob = Math.Abs(Math.Sin(t * 8.2)) * 3.4;
                bodyRotation = Math.Sin(t * 8.2) * 1.1;
                tailAngle = Math.Sin(t * 7.0) * 15.0;
                legSwing = Math.Sin(t * 8.2) * 22.0;
                horizontalDelta = _movementEnabled ? _direction * 38.0 * delta : 0;
                break;

            case CharacterState.Sitting:
                bodyBob = 2.0 + Math.Sin(t * 2.5) * 0.8;
                bodySquash = 0.94;
                headAngle = -4.0 + _lookDirection * 3.5;
                tailAngle = Math.Sin(t * 5.0) * 5.0;
                legSwing = 7.0;
                break;

            case CharacterState.Sleeping:
                bodyBob = 3.0 + Math.Sin(t * 1.8) * 2.4;
                bodySquash = 0.96;
                headAngle = 9.0;
                eyesClosed = true;
                showSleepZ = t % 2.8 < 1.9;
                tailAngle = Math.Sin(t * 0.8) * 2.0;
                legSwing = 8.0;
                break;

            case CharacterState.Sniffing:
                bodyBob = Math.Sin(t * 8.5) * 0.8;
                headAngle = 8.0 + Math.Sin(t * 8.0) * 2.2;
                nosePulse = 1.0 + Math.Sin(t * 10.0) * 0.055;
                tailAngle = Math.Sin(t * 2.2) * 3.0;
                break;

            case CharacterState.Rolling:
                // Roll onto the dog's side and back around its long axis (X).
                // Never complete an end-over-end 360-degree flip.
                var progress = Math.Clamp(t / _stateDuration, 0, 1);
                var smoothRoll = Math.Sin(Math.PI * progress);
                bodyRotation = 82.0 * smoothRoll;
                bodyBob = Math.Sin(t * 7.0) * 1.5;
                tailAngle = Math.Sin(t * 9.0) * 18.0;
                legSwing = Math.Sin(t * 10.0) * 28.0;
                break;

            case CharacterState.MouseReaction:
                bodyBob = Math.Abs(Math.Sin(t * 9.0)) * 2.5;
                headAngle = -7.0 + _lookDirection * 5.0 + Math.Sin(t * 7.0) * 2.0;
                tailAngle = Math.Sin(t * 15.0) * 25.0;
                legSwing = Math.Sin(t * 9.0) * 3.0;
                break;
        }

        FrameUpdated?.Invoke(new CharacterFrame(
            State, bodyBob, bodyRotation, headAngle, tailAngle, legSwing,
            bodySquash, 1.0, nosePulse, horizontalDelta, _direction,
            eyesClosed, showSleepZ));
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
