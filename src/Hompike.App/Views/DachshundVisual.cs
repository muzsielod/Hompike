using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using Hompike.App.Domain;

namespace Hompike.App.Views;

/// <summary>
/// A small, procedural 3D smooth-coated dachshund.
/// The body is modeled along the X axis; rolling rotates around that long axis,
/// so the dog leans onto its side instead of tumbling end over end.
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

    private readonly Material _coat = CreateMaterial(Color.FromRgb(20, 22, 28), 0.58);
    private readonly Material _coatLight = CreateMaterial(Color.FromRgb(44, 47, 55), 0.42);
    private readonly Material _earCoat = CreateMaterial(Color.FromRgb(13, 14, 18), 0.44);
    private readonly Material _tan = CreateMaterial(Color.FromRgb(185, 112, 58), 0.28);
    private readonly Material _tanLight = CreateMaterial(Color.FromRgb(207, 137, 79), 0.24);
    private readonly Material _nose = CreateMaterial(Color.FromRgb(18, 19, 22), 0.9);
    private readonly Material _eyeSocket = CreateMaterial(Color.FromRgb(7, 8, 10), 0.5);
    private readonly Material _iris = CreateMaterial(Color.FromRgb(112, 66, 35), 0.62);
    private readonly Material _pupil = CreateMaterial(Color.FromRgb(3, 4, 6), 0.8);
    private readonly Material _shine = CreateMaterial(Color.FromRgb(247, 239, 226), 0.12);
    private readonly Material _claw = CreateMaterial(Color.FromRgb(48, 36, 30), 0.34);
    private readonly Material _shadow = CreateMaterial(Color.FromArgb(72, 10, 11, 15), 0.02);
    private readonly Material _fleck = CreateMaterial(Color.FromArgb(145, 226, 218, 204), 0.08);

    public DachshundVisual()
    {
        ClipToBounds = true;
        IsHitTestVisible = true;
        Camera = new PerspectiveCamera(
            new Point3D(2.15, 2.65, 9.3),
            new Vector3D(-2.15, -1.65, -9.3),
            new Vector3D(0, 1, 0),
            22);

        _scene.Children.Add(new AmbientLight(Color.FromRgb(118, 121, 130)));
        _scene.Children.Add(new DirectionalLight(Color.FromRgb(255, 246, 232), new Vector3D(-1.8, -3.2, -4.5)));
        _scene.Children.Add(new DirectionalLight(Color.FromRgb(105, 121, 155), new Vector3D(3, -1, 2)));

        // A soft contact shadow stays on the desktop while the dog rolls.
        AddEllipsoid(_scene, new Point3D(0.05, 0.012, 0), 2.05, 0.028, 0.56, _shadow);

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
            new Vector3D(frame.FacingDirection, 1, 1), new Point3D(0, 1.0, 0)));
        rootTransform.Children.Add(new ScaleTransform3D(
            new Vector3D(1, frame.BodySquash, 1), new Point3D(0, 1.0, 0)));
        rootTransform.Children.Add(new RotateTransform3D(
            new AxisAngleRotation3D(new Vector3D(1, 0, 0), frame.BodyRotation),
            new Point3D(0, 1.0, 0)));
        rootTransform.Children.Add(new TranslateTransform3D(0, frame.BodyBob * 0.009, 0));
        _dog.Transform = rootTransform;

        _head.Transform = new RotateTransform3D(
            new AxisAngleRotation3D(new Vector3D(0, 0, 1), frame.HeadAngle),
            new Point3D(1.62, 1.48, 0));

        _tail.Transform = new RotateTransform3D(
            new AxisAngleRotation3D(new Vector3D(0, 0, 1), frame.TailAngle),
            new Point3D(-1.62, 1.13, 0));

        _noseGroup.Transform = new ScaleTransform3D(
            new Vector3D(frame.NosePulse, frame.NosePulse, frame.NosePulse),
            new Point3D(2.70, 1.26, 0));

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
                angle += 38.0 * parity;
            else if (frame.State == CharacterState.Sleeping)
                angle += 32.0 * parity;

            leg.Group.Transform = new RotateTransform3D(
                new AxisAngleRotation3D(new Vector3D(0, 0, 1), angle),
                leg.Pivot);
        }
    }

    private void BuildBody()
    {
        // Long, low rib cage and a gently raised shoulder/neck transition.
        AddEllipsoid(_dog, new Point3D(-0.12, 1.02, 0), 1.66, 0.61, 0.66, _coat);
        AddEllipsoid(_dog, new Point3D(0.94, 1.13, 0), 0.64, 0.61, 0.57, _coat);
        AddEllipsoid(_dog, new Point3D(-0.15, 1.44, 0.22), 1.12, 0.105, 0.34, _coatLight);

        // A small natural tan chest bib, not a large tan belly panel.
        AddEllipsoid(_dog, new Point3D(1.19, 0.91, 0.12), 0.30, 0.43, 0.48, _tan);
        AddEllipsoid(_dog, new Point3D(1.31, 0.77, 0.12), 0.22, 0.25, 0.38, _tanLight);
    }

    private void BuildTail()
    {
        AddEllipsoid(_tail, new Point3D(-1.88, 1.15, 0), 0.43, 0.135, 0.14, _coat);
        AddEllipsoid(_tail, new Point3D(-2.20, 1.20, 0), 0.27, 0.095, 0.10, _coat);
        AddEllipsoid(_tail, new Point3D(-2.40, 1.25, 0), 0.13, 0.062, 0.067, _coatLight);
        _dog.Children.Add(_tail);
    }

    private void BuildHead()
    {
        // Ears are modeled first so they naturally emerge from behind the skull.
        AddEllipsoid(_head, new Point3D(1.40, 1.34, 0.49), 0.25, 0.53, 0.18, _earCoat);
        AddEllipsoid(_head, new Point3D(1.56, 1.31, -0.49), 0.24, 0.50, 0.17, _earCoat);

        AddEllipsoid(_head, new Point3D(1.66, 1.52, 0), 0.76, 0.75, 0.63, _coat);

        // Tan eyebrow spots and long, warm muzzle.
        AddEllipsoid(_head, new Point3D(2.05, 1.83, 0.34), 0.16, 0.075, 0.095, _tanLight);
        AddEllipsoid(_head, new Point3D(2.05, 1.83, -0.34), 0.16, 0.075, 0.095, _tanLight);
        AddEllipsoid(_head, new Point3D(2.18, 1.22, 0), 0.59, 0.34, 0.47, _tan);
        AddEllipsoid(_head, new Point3D(2.43, 1.17, 0), 0.34, 0.245, 0.34, _tanLight);
        AddEllipsoid(_noseGroup, new Point3D(2.70, 1.26, 0), 0.17, 0.145, 0.205, _nose);

        // Two nostrils and a soft lower lip detail.
        AddEllipsoid(_noseGroup, new Point3D(2.82, 1.30, 0.095), 0.035, 0.028, 0.035, _eyeSocket);
        AddEllipsoid(_noseGroup, new Point3D(2.82, 1.30, -0.095), 0.035, 0.028, 0.035, _eyeSocket);
        AddEllipsoid(_head, new Point3D(2.47, 0.99, 0), 0.20, 0.055, 0.20, _tan);
        _head.Children.Add(_noseGroup);

        BuildEye(2.00, 1.61, 0.535);
        BuildEye(2.00, 1.61, -0.535);

        // The small white crown fleck is deliberately tiny and low contrast.
        AddEllipsoid(_head, new Point3D(1.64, 2.245, 0.17), 0.028, 0.018, 0.022, _fleck);

        _dog.Children.Add(_head);
    }

    private void BuildEye(double x, double y, double z)
    {
        var group = new Model3DGroup();
        var side = Math.Sign(z);
        AddEllipsoid(group, new Point3D(x, y, z), 0.135, 0.15, 0.075, _eyeSocket);
        AddEllipsoid(group, new Point3D(x + 0.038, y, z + side * 0.055), 0.091, 0.108, 0.052, _iris);
        AddEllipsoid(group, new Point3D(x + 0.066, y, z + side * 0.087), 0.048, 0.073, 0.030, _pupil);
        AddEllipsoid(group, new Point3D(x + 0.048, y + 0.040, z + side * 0.112), 0.026, 0.030, 0.018, _shine);
        AddEllipsoid(group, new Point3D(x + 0.092, y - 0.035, z + side * 0.107), 0.012, 0.014, 0.010, _shine);

        _eyes.Add((group, new Point3D(x, y, z)));
        _head.Children.Add(group);
    }

    private void BuildLegs()
    {
        // Near and far legs are separate 3D limbs, with black upper coat and tan feet.
        AddLeg(-1.12, 0.48, false);
        AddLeg(-1.33, -0.47, false);
        AddLeg(0.88, 0.48, true);
        AddLeg(1.12, -0.47, true);
    }

    private void AddLeg(double x, double z, bool front)
    {
        var group = new Model3DGroup();
        AddEllipsoid(group, new Point3D(x, 0.53, z), 0.22, 0.36, 0.19, _coat);
        AddEllipsoid(group, new Point3D(x + 0.035, 0.245, z), 0.18, 0.22, 0.175, _tan);
        AddEllipsoid(group, new Point3D(x + 0.15, 0.095, z + 0.025), 0.265, 0.105, 0.205, _tanLight);

        // Tiny dark toe separations and claws give the paws definition at desktop size.
        for (var toe = -1; toe <= 1; toe++)
        {
            AddEllipsoid(group,
                new Point3D(x + 0.335, 0.11, z + toe * 0.105),
                0.025, 0.022, 0.018, _claw);
        }

        var pivot = new Point3D(x, 0.80, z);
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
        material.Children.Add(new SpecularMaterial(highlight, 34));
        material.Freeze();
        return material;
    }
}
