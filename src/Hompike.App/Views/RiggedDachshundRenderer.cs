using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Windows.Media;
using HelixToolkit.SharpDX;
using HelixToolkit.SharpDX.Animations;
using HelixToolkit.SharpDX.Assimp;
using HelixToolkit.SharpDX.Model;
using HelixToolkit.SharpDX.Model.Scene;
using HelixToolkit.Wpf.SharpDX;
using Hompike.App.Domain;
using NumericsMatrix = System.Numerics.Matrix4x4;
using NumericsQuaternion = System.Numerics.Quaternion;
using NumericsVector3 = System.Numerics.Vector3;

namespace Hompike.App.Views;

/// <summary>
/// Loads Hompike's embedded, skinned glTF model and advances its named animation clips
/// in step with WPF rendering. The legacy WPF mesh remains available as a safe fallback.
/// </summary>
internal sealed class RiggedDachshundRenderer : IDisposable
{
    private const string ModelResourceName = "Hompike.App.Assets.hompike.glb.gz";

    private static readonly string[] RequiredClips =
    {
        "Standing",
        "Walking",
        "Sitting",
        "Sleeping",
        "Sniffing",
        "MouseReaction",
        "Grooming",
        "LickingMonitor",
        "Tracking",
        "Digging",
        "Stretching",
        "ShakeOff",
        "EarScratch",
        "Pee",
        "Poop"
    };

    private readonly Viewport3DX _viewport;
    private readonly DefaultEffectsManager _effectsManager;
    private readonly SceneNodeGroupModel3D _modelGroup = new();
    private readonly Dictionary<string, IAnimationUpdater> _clips =
        new(StringComparer.OrdinalIgnoreCase);
    private readonly List<BoneSkinMeshNode> _skinnedMeshes = new();

    private HelixToolkitScene? _scene;
    private SceneNode? _headNode;
    private IAnimationUpdater? _activeClip;
    private string? _activeClipName;
    private long _activeStateSequence = -1;
    private long _clipStartedAt;
    private float _facing = 1f;
    private float _lookPitch;
    private float _lookYaw;
    private bool _loaded;
    private bool _disposed;

    public RiggedDachshundRenderer(Viewport3DX viewport)
    {
        _viewport = viewport ?? throw new ArgumentNullException(nameof(viewport));

        _effectsManager = new DefaultEffectsManager();
        _viewport.EffectsManager = _effectsManager;
        _viewport.EnableSwapChainRendering = false;
        _viewport.Items.Add(_modelGroup);

        CompositionTarget.Rendering += OnRendering;
    }

    public bool TryLoadModel(out string? error)
    {
        error = null;
        if (_disposed)
        {
            error = "The renderer has already been disposed.";
            return false;
        }

        if (_loaded)
            return true;

        SceneNode? attachedRoot = null;

        try
        {
            using var compressedStream =
                Assembly.GetExecutingAssembly().GetManifestResourceStream(ModelResourceName);

            if (compressedStream is null)
                throw new FileNotFoundException(
                    $"Embedded model resource '{ModelResourceName}' was not found. Run the model generator before building.");

            using var gzip = new GZipStream(compressedStream, CompressionMode.Decompress);
            using var modelStream = new MemoryStream();
            gzip.CopyTo(modelStream);
            modelStream.Position = 0;

            using var importer = new Importer();
            importer.Configuration.ImportAnimations = true;
            importer.Configuration.ImportMaterialType = MaterialType.PBR;
            importer.Configuration.EnableParallelProcessing = true;
            importer.Configuration.BuildOctree = false;

            var importStatus = importer.Load(
                modelStream,
                "hompike.glb",
                ".glb",
                out var importedScene);

            if (importedScene is null || !importStatus.HasFlag(ErrorCode.Succeed))
                throw new InvalidDataException($"The Hompike GLB could not be imported (status: {importStatus}).");

            attachedRoot = importedScene.Root;
            attachedRoot.Attach(_effectsManager);
            attachedRoot.UpdateAllTransformMatrix();

            _headNode = importer.SceneNodes.FirstOrDefault(node =>
                string.Equals(node.Name, "head", StringComparison.OrdinalIgnoreCase));
            if (_headNode is null)
                throw new InvalidDataException("The rigged model has no animated head node.");

            _skinnedMeshes.Clear();
            _skinnedMeshes.AddRange(importer.SceneNodes.OfType<BoneSkinMeshNode>());

            foreach (var node in importer.SceneNodes)
            {
                if (node is MaterialGeometryNode geometryNode &&
                    geometryNode.Material is PBRMaterialCore pbrMaterial)
                {
                    pbrMaterial.RenderEnvironmentMap = false;
                }
            }

            var importedClips = importedScene.Animations?.CreateAnimationUpdaters();
            if (importedClips is null || importedClips.Count == 0)
                throw new InvalidDataException("The imported model contains no usable skeletal animation clips.");

            _clips.Clear();
            foreach (var pair in importedClips)
                _clips[pair.Key] = pair.Value;

            var missing = Array.FindAll(RequiredClips, name => !_clips.ContainsKey(name));
            if (missing.Length > 0)
            {
                var available = string.Join(", ", _clips.Keys);
                throw new InvalidDataException(
                    $"The rigged model is missing animation clips: {string.Join(", ", missing)}. Available: {available}");
            }

            if (!_modelGroup.AddNode(attachedRoot))
                throw new InvalidOperationException("Helix Toolkit rejected the imported character scene node.");

            _scene = importedScene;
            _loaded = true;
            return true;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            Debug.WriteLine($"Hompike model load failed: {ex}");

            _clips.Clear();
            _activeClip = null;
            _activeClipName = null;
            _headNode = null;
            _skinnedMeshes.Clear();

            if (attachedRoot is not null)
            {
                try
                {
                    _modelGroup.RemoveNode(attachedRoot);
                    attachedRoot.Dispose();
                }
                catch (Exception cleanupError)
                {
                    Debug.WriteLine($"Hompike model cleanup failed: {cleanupError.Message}");
                }
            }

            return false;
        }
    }

    public void SetFrame(CharacterFrame frame)
    {
        if (!_loaded || _scene is null || _disposed)
            return;

        _lookPitch = (float)(frame.LookPitchAngle * Math.PI / 180.0);
        _lookYaw = (float)(frame.LookYawAngle * frame.FacingDirection * Math.PI / 180.0);

        var facing = frame.FacingDirection < 0 ? -1f : 1f;
        if (Math.Abs(facing - _facing) > 0.01f)
        {
            _facing = facing;
            var facingMatrix = System.Numerics.Matrix4x4.Identity;
            facingMatrix.M11 = _facing;
            _scene.Root.ModelMatrix = facingMatrix;
            _scene.Root.UpdateAllTransformMatrix();
        }

        var requestedClip = frame.State switch
        {
            CharacterState.Walking => "Walking",
            CharacterState.Sitting => "Sitting",
            CharacterState.Sleeping => "Sleeping",
            CharacterState.Sniffing => "Sniffing",
            CharacterState.MouseReaction => "MouseReaction",
            CharacterState.Grooming => "Grooming",
            CharacterState.LickingMonitor => "LickingMonitor",
            CharacterState.Tracking => "Tracking",
            CharacterState.Digging => "Digging",
            CharacterState.Stretching => "Stretching",
            CharacterState.ShakeOff => "ShakeOff",
            CharacterState.EarScratch => "EarScratch",
            CharacterState.Pee => "Pee",
            CharacterState.Poop => "Poop",
            _ => "Standing"
        };

        if (string.Equals(requestedClip, _activeClipName, StringComparison.OrdinalIgnoreCase) &&
            frame.StateSequence == _activeStateSequence)
            return;

        if (!_clips.TryGetValue(requestedClip, out var nextClip))
        {
            Debug.WriteLine($"Hompike animation clip unavailable: {requestedClip}. Loaded clips: {string.Join(", ", _clips.Keys)}");
            return;
        }

        Debug.WriteLine($"Hompike animation switched to: {requestedClip}");
        _activeClip = nextClip;
        _activeClipName = requestedClip;
        _activeStateSequence = frame.StateSequence;
        _activeClip.RepeatMode = AnimationRepeatMode.Loop;
        _activeClip.Reset();
        _clipStartedAt = Stopwatch.GetTimestamp();
        _activeClip.Update(_activeClip.StartTime, 1);
        ApplyHeadTracking();
    }

    private void OnRendering(object? sender, EventArgs e)
    {
        if (_disposed || !_loaded || _activeClip is null)
            return;

        var elapsedSeconds = (float)Stopwatch.GetElapsedTime(_clipStartedAt).TotalSeconds;
        _activeClip.Update(_activeClip.StartTime + elapsedSeconds, 1);
        ApplyHeadTracking();
    }

    private void ApplyHeadTracking()
    {
        if (_scene is null || _headNode is null)
            return;

        var animatedMatrix = _headNode.ModelMatrix;
        if (!NumericsMatrix.Decompose(
                animatedMatrix,
                out var scale,
                out var animatedRotation,
                out var translation))
            return;

        var lookRotation =
            NumericsQuaternion.CreateFromAxisAngle(NumericsVector3.UnitZ, _lookPitch) *
            NumericsQuaternion.CreateFromAxisAngle(NumericsVector3.UnitY, _lookYaw);
        _headNode.ModelMatrix =
            NumericsMatrix.CreateScale(scale) *
            NumericsMatrix.CreateFromQuaternion(lookRotation * animatedRotation) *
            NumericsMatrix.CreateTranslation(translation);

        _scene.Root.UpdateAllTransformMatrix();
        foreach (var mesh in _skinnedMeshes)
        {
            if (!mesh.IsRenderable || mesh.HasBoneGroup || mesh.Bones is null)
                continue;

            if (!NumericsMatrix.Invert(mesh.TotalModelMatrix, out var inverseRootTransform))
            {
                Debug.WriteLine($"Hompike could not invert the model transform for {mesh.Name}.");
                continue;
            }

            NumericsMatrix[]? boneMatrices = mesh.BoneMatrices;
            BoneSkinnedMeshGeometry3D.CreateNodeBasedBoneMatrices(
                mesh.Bones,
                ref inverseRootTransform,
                ref boneMatrices);
            mesh.BoneMatrices = boneMatrices;
        }
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        CompositionTarget.Rendering -= OnRendering;
        _activeClip = null;
        _headNode = null;
        _skinnedMeshes.Clear();

        if (_scene is not null)
        {
            try
            {
                _modelGroup.RemoveNode(_scene.Root);
                _scene.Root.Dispose();
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Hompike rig disposal warning: {ex.Message}");
            }

            _scene = null;
        }

        _modelGroup.Clear();
        _viewport.Items.Remove(_modelGroup);
        _effectsManager.Dispose();
    }
}
