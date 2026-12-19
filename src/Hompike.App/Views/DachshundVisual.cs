using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using Hompike.App.Domain;

namespace Hompike.App.Views;

/// <summary>
/// A compact procedural 3D smooth-coated dachshund.
/// The long body axis is X; rolling rotates around X, onto the dog's side.
/// </summary>
public sealed class DachshundVisual : Viewport3D
{
    private readonly Model3DGroup _scene = new();
    private readonly Model3DGroup _dog = new();
    private readonly Model3DGroup _head = new();
    private readonly Model3DGroup _tail = new();
    private readonly Model3DGroup _noseGroup = new();
    private readonly List<(Model3DGroup Group, Point3D Pivot, bool Front)> _legs = new();
    private readonly List<(Model3DGroup Group, Point3D Center)> _eyes = new();

    private readonly Material _coat = CreateMaterial(Color.FromRgb(17, 19, 24), 0.44);
    private readonly Material _coatLight = CreateMaterial(Color.FromRgb(31, 34, 41), 0.28);
    private readonly Material _earCoat = CreateMaterial(Color.FromRgb(13, 14, 18), 0.32);
    private readonly Material _tan = CreateMaterial(Color.FromRgb(174, 101, 51), 0.22);
    private readonly Material _tanLight = CreateMaterial(Color.FromRgb(195, 122, 67), 0.18);
    private readonly Material _nose = CreateMaterial(Color.FromRgb(16, 17, 20), 0.72);
    private readonly Material _eyeSocket = CreateMaterial(Color.FromRgb(6, 7, 9), 0.42);
    private readonly Material _iris = CreateMaterial(Color.FromRgb(112, 66, 35), 0.52);
    private readonly Material _pupil = CreateMaterial(Color.FromRgb(3, 4, 6), 0.68);
    private readonly Material _shine = CreateMaterial(Color.FromRgb(247, 239, 226), 0.10);
    private readonly Material _claw = CreateMaterial(Color.FromRgb(48, 36, 30), 0.24);
    private readonly Material _shadow = CreateMaterial(Color.FromArgb(65, 10, 11, 15), 0.01);
    private readonly Material _fleck = CreateMaterial(Color.FromArgb(120, 226, 218, 204), 0.05);

    public DachshundVisual()
    {
        ClipToBounds = false;
        IsHitTestVisible = true;

        // A more side-on view exposes the long torso, far-side legs and tail.
        Camera = new PerspectiveCamera(
            new Point3D(1.55, 2.25, 10.4),
            new Vector3D(-1.35, -1.22, -10.4),
            new Vector3D(0, 1, 0),
            25);

        _scene.Children.Add(new AmbientLight(Color.FromRgb(132, 135, 145)));
        _scene.Children.Add(new DirectionalLight(Color.FromRgb(255, 247, 235), new Vector3D(-1.8, -3.2, -4.5)));
        _scene.Children.Add(new DirectionalLight(Color.FromRgb(95, 110, 142), new Vector3D(3, -1, 2)));

        // Low-opacity contact shadow is intentionally separate from the body.
        AddEllipsoid(_scene, new Point3D(0.10, 0.018, 0), 2.20, 0.022, 0.48, _shadow);

        BuildBody();
        BuildTail();
        BuildHead();
        BuildLegs();

        _scene.Children.Add(_dog);
        Children.Add(new ModelVisual3D { Content = _scene });
    }

    public void SetFrame(CharacterFrame frame)
    {
        var rootTransform = new Transform3DGroup();
        rootTransform.Children.Add(new ScaleTransform3D(
            new Vector3D(frame.FacingDirection, 1, 1), new Point3D(0, 0.95, 0)));
        rootTransform.Children.Add(new ScaleTransform3D(
            new Vector3D(1, frame.BodySquash, 1), new Point3D(0, 0.95, 0)));
        rootTransform.Children.Add(new RotateTransform3D(
            new AxisAngleRotation3D(new Vector3D(1, 0, 0), frame.BodyRotation),
            new Point3D(0, 0.95, 0)));
        rootTransform.Children.Add(new TranslateTransform3D(0, frame.BodyBob * 0.006, 0));
        _dog.Transform = rootTransform;

        _head.Transform = new RotateTransform3D(
            new AxisAngleRotation3D(new Vector3D(0, 0, 1), frame.HeadAngle),
            new Point3D(1.68, 1.34, 0));

        _tail.Transform = new RotateTransform3D(
            new AxisAngleRotation3D(new Vector3D(0, 0, 1), frame.TailAngle),
            new Point3D(-1.55, 1.04, 0));

        _noseGroup.Transform = new ScaleTransform3D(
            new Vector3D(frame.NosePulse, frame.NosePulse, frame.NosePulse),
            new Point3D(2.53, 1.14, 0));

        foreach (var eye in _eyes)
        {
            eye.Group.Transform = new ScaleTransform3D(
                new Vector3D(1, frame.EyesClosed ? 0.12 : 1, 1), eye.Center);
        }

        for (var i = 0; i < _legs.Count; i++)
        {
            var leg = _legs[i];
            var parity = i % 2 == 0 ? 1.0 : -1.0;
            var angle = frame.LegSwing * parity;

            if (frame.State == CharacterState.Sitting && !leg.Front)
                angle += 32.0 * parity;
            else if (frame.State == CharacterState.Sleeping)
                angle += 27.0 * parity;

            leg.Group.Transform = new RotateTransform3D(
                new AxisAngleRotation3D(new Vector3D(0, 0, 1), angle),
                leg.Pivot);
        }
    }

    private void BuildBody()
    {
        // Long, narrow rib cage: the defining dachshund proportion.
        AddEllipsoid(_dog, new Point3D(-0.08, 0.98, 0), 1.74, 0.405, 0.48, _coat);
        AddEllipsoid(_dog, new Point3D(0.98, 1.06, 0), 0.57, 0.45, 0.44, _coat);

        // A restrained, narrow dorsal sheen rather than a raised grey patch.
        AddEllipsoid(_dog, new Point3D(-0.20, 1.365, 0.18), 1.02, 0.035, 0.14, _coatLight);

        // Small tan chest patch between the front legs.
        AddEllipsoid(_dog, new Point3D(1.24, 0.86, 0.08), 0.20, 0.31, 0.34, _tan);
        AddEllipsoid(_dog, new Point3D(1.33, 0.68, 0.08), 0.16, 0.18, 0.25, _tanLight);
    }

    private void BuildTail()
    {
        AddEllipsoid(_tail, new Point3D(-1.78, 1.055, 0), 0.40, 0.105, 0.105, _coat);
        AddEllipsoid(_tail, new Point3D(-2.10, 1.095, 0), 0.26, 0.075, 0.078, _coat);
        AddEllipsoid(_tail, new Point3D(-2.31, 1.13, 0), 0.13, 0.052, 0.054, _coatLight);
        _dog.Children.Add(_tail);
    }

    private void BuildHead()
    {
        // Long, narrow, low-hanging ears.
        AddEllipsoid(_head, new Point3D(1.48, 1.24, 0.405), 0.17, 0.43, 0.105, _earCoat);
        AddEllipsoid(_head, new Point3D(1.58, 1.22, -0.405), 0.16, 0.41, 0.10, _earCoat);

        // Smaller skull, with the longer tapering muzzle characteristic of the breed.
        AddEllipsoid(_head, new Point3D(1.72, 1.43, 0), 0.55, 0.54, 0.48, _coat);

        AddEllipsoid(_head, new Point3D(2.08, 1.72, 0.31), 0.12, 0.055, 0.075, _tanLight);
        AddEllipsoid(_head, new Point3D(2.08, 1.72, -0.31), 0.12, 0.055, 0.075, _tanLight);
        AddEllipsoid(_head, new Point3D(2.13, 1.16, 0), 0.46, 0.225, 0.32, _tan);
        AddEllipsoid(_head, new Point3D(2.43, 1.13, 0), 0.18, 0.15, 0.205, _tanLight);

        AddEllipsoid(_noseGroup, new Point3D(2.56, 1.18, 0), 0.13, 0.105, 0.16, _nose);
        AddEllipsoid(_noseGroup, new Point3D(2.65, 1.20, 0.073), 0.025, 0.02, 0.025, _eyeSocket);
        AddEllipsoid(_noseGroup, new Point3D(2.65, 1.20, -0.073), 0.025, 0.02, 0.025, _eyeSocket);
        AddEllipsoid(_head, new Point3D(2.30, 0.98, 0), 0.17, 0.045, 0.17, _tan);
        _head.Children.Add(_noseGroup);

        BuildEye(1.98, 1.52, 0.405);
        BuildEye(1.98, 1.52, -0.405);

        // Barely-visible identifying white hair on the crown.
        AddEllipsoid(_head, new Point3D(1.72, 1.965, 0.12), 0.022, 0.014, 0.018, _fleck);

        _dog.Children.Add(_head);
    }

    private void BuildEye(double x, double y, double z)
    {
        var group = new Model3DGroup();
        var side = Math.Sign(z);
        AddEllipsoid(group, new Point3D(x, y, z), 0.105, 0.12, 0.055, _eyeSocket);
        AddEllipsoid(group, new Point3D(x + 0.025, y, z + side * 0.04), 0.072, 0.088, 0.040, _iris);
        AddEllipsoid(group, new Point3D(x + 0.045, y, z + side * 0.067), 0.038, 0.060, 0.025, _pupil);
        AddEllipsoid(group, new Point3D(x + 0.032, y + 0.033, z + side * 0.084), 0.020, 0.022, 0.013, _shine);

        _eyes.Add((group, new Point3D(x, y, z)));
        _head.Children.Add(group);
    }

    private void BuildLegs()
    {
        // Four short, narrow legs. Far-side limbs are offset slightly along X so
        // their paws remain visible in the shallow three-quarter desktop view.
        AddLeg(-1.25, 0.37, false);
        AddLeg(-1.42, -0.37, false);
        AddLeg(0.93, 0.37, true);
        AddLeg(1.10, -0.37, true);
    }

    private void AddLeg(double x, double z, bool front)
    {
        var group = new Model3DGroup();

        AddEllipsoid(group, new Point3D(x, 0.42, z), 0.155, 0.265, 0.135, _coat);
        AddEllipsoid(group, new Point3D(x + 0.035, 0.205, z), 0.125, 0.17, 0.125, _tan);
        AddEllipsoid(group, new Point3D(x + 0.14, 0.085, z + 0.015), 0.205, 0.085, 0.15, _tanLight);

        for (var toe = -1; toe <= 1; toe++)
        {
            AddEllipsoid(group,
                new Point3D(x + 0.285, 0.09, z + toe * 0.075),
                0.018, 0.016, 0.013, _claw);
        }

        var pivot = new Point3D(x, 0.68, z);
        _legs.Add((group, pivot, front));
        _dog.Children.Add(group);
    }

    private static void AddEllipsoid(
        Model3DGroup parent,
        Point3D center,
        double radiusX,
        double radiusY,
        double radiusZ,
        Material material)
    {
        var geometry = new GeometryModel3D
        {
            Geometry = CreateEllipsoid(center, radiusX, radiusY, radiusZ),
            Material = material,
            BackMaterial = material
        };
        parent.Children.Add(geometry);
    }

    private static MeshGeometry3D CreateEllipsoid(
        Point3D center,
        double radiusX,
        double radiusY,
        double radiusZ)
    {
        const int stacks = 14;
        const int slices = 22;
        var mesh = new MeshGeometry3D();

        for (var i = 0; i <= stacks; i++)
        {
            var phi = Math.PI * i / stacks;
            var ring = Math.Sin(phi);
            var ny = Math.Cos(phi);

            for (var j = 0; j <= slices; j++)
            {
                var theta = 2 * Math.PI * j / slices;
                var nx = ring * Math.Cos(theta);
                var nz = ring * Math.Sin(theta);

                mesh.Positions.Add(new Point3D(
                    center.X + nx * radiusX,
                    center.Y + ny * radiusY,
                    center.Z + nz * radiusZ));

                var normal = new Vector3D(
                    nx / Math.Max(radiusX, 0.0001),
                    ny / Math.Max(radiusY, 0.0001),
                    nz / Math.Max(radiusZ, 0.0001));
                normal.Normalize();
                mesh.Normals.Add(normal);
            }
        }

        for (var i = 0; i < stacks; i++)
        {
            for (var j = 0; j < slices; j++)
            {
                var a = i * (slices + 1) + j;
                var b = a + slices + 1;
                var c = b + 1;
                var d = a + 1;

                mesh.TriangleIndices.Add(a);
                mesh.TriangleIndices.Add(c);
                mesh.TriangleIndices.Add(b);
                mesh.TriangleIndices.Add(a);
                mesh.TriangleIndices.Add(d);
                mesh.TriangleIndices.Add(c);
            }
        }

        mesh.Freeze();
        return mesh;
    }

    private static Material CreateMaterial(Color color, double gloss)
    {
        var baseBrush = new SolidColorBrush(color);
        baseBrush.Freeze();

        var material = new MaterialGroup();
        material.Children.Add(new DiffuseMaterial(baseBrush));

        var highlight = new SolidColorBrush(Color.FromArgb(
            (byte)Math.Clamp(gloss * 210, 0, 210), 255, 250, 242));
        highlight.Freeze();
        material.Children.Add(new SpecularMaterial(highlight, 28));
        material.Freeze();
        return material;
    }
}
