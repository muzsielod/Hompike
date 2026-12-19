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
/// The long body axis is X. Separate limb and ear groups allow subtle follow-through.
/// </summary>
public sealed class DachshundVisual : Viewport3D
{
    private readonly Model3DGroup _scene = new();
    private readonly Model3DGroup _dog = new();
    private readonly Model3DGroup _head = new();
    private readonly Model3DGroup _ears = new();
    private readonly Model3DGroup _tail = new();
    private readonly Model3DGroup _noseGroup = new();
    private readonly List<(Model3DGroup Group, Point3D Pivot, bool Front, bool FarSide)> _legs = new();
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

        // Frame the entire muzzle and the extended tail with a little breathing room.
        Camera = new PerspectiveCamera(
            new Point3D(0.10, 2.42, 10.8),
            new Vector3D(-0.10, -1.30, -10.8),
            new Vector3D(0, 1, 0),
            27);

        _scene.Children.Add(new AmbientLight(Color.FromRgb(132, 135, 145)));
        _scene.Children.Add(new DirectionalLight(Color.FromRgb(255, 247, 235), new Vector3D(-1.8, -3.2, -4.5)));
        _scene.Children.Add(new DirectionalLight(Color.FromRgb(95, 110, 142), new Vector3D(3, -1, 2)));

        AddEllipsoid(_scene, new Point3D(0.05, 0.018, 0), 2.45, 0.022, 0.48, _shadow);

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
        rootTransform.Children.Add(new TranslateTransform3D(0, frame.BodyBob * 0.012, 0));
        _dog.Transform = rootTransform;

        _head.Transform = new RotateTransform3D(
            new AxisAngleRotation3D(new Vector3D(0, 0, 1), frame.HeadAngle),
            new Point3D(1.68, 1.34, 0));

        _ears.Transform = new RotateTransform3D(
            new AxisAngleRotation3D(new Vector3D(0, 0, 1), frame.EarAngle),
            new Point3D(1.48, 1.38, 0));

        _tail.Transform = new RotateTransform3D(
            new AxisAngleRotation3D(new Vector3D(0, 0, 1), frame.TailAngle),
            new Point3D(-1.55, 1.04, 0));

        _noseGroup.Transform = new ScaleTransform3D(
            new Vector3D(frame.NosePulse, frame.NosePulse, frame.NosePulse),
            new Point3D(2.78, 1.14, 0));

        foreach (var eye in _eyes)
        {
            eye.Group.Transform = new ScaleTransform3D(
                new Vector3D(1, frame.EyesClosed ? 0.12 : 1, 1), eye.Center);
        }

        for (var i = 0; i < _legs.Count; i++)
        {
            var leg = _legs[i];
            var swing = leg.Front ? frame.FrontLegSwing : frame.HindLegSwing;
            if (leg.FarSide)
                swing *= -0.86;

            if (frame.State == CharacterState.Sitting && !leg.Front)
                swing += leg.FarSide ? -27.0 : 27.0;
            else if (frame.State == CharacterState.Sleeping)
                swing += leg.FarSide ? -14.0 : 14.0;

            leg.Group.Transform = new RotateTransform3D(
                new AxisAngleRotation3D(new Vector3D(0, 0, 1), swing),
                leg.Pivot);
        }
    }

    private void BuildBody()
    {
        // Long, lean rib cage and a narrow shoulder transition.
        AddEllipsoid(_dog, new Point3D(-0.08, 0.98, 0), 1.74, 0.405, 0.48, _coat);
        AddEllipsoid(_dog, new Point3D(0.98, 1.06, 0), 0.57, 0.45, 0.44, _coat);
        AddEllipsoid(_dog, new Point3D(-0.20, 1.365, 0.18), 1.02, 0.035, 0.14, _coatLight);

        AddEllipsoid(_dog, new Point3D(1.24, 0.86, 0.08), 0.20, 0.31, 0.34, _tan);
        AddEllipsoid(_dog, new Point3D(1.33, 0.68, 0.08), 0.16, 0.18, 0.25, _tanLight);
    }

    private void BuildTail()
    {
        // Four overlapping tapered segments give the dachshund a visibly longer tail.
        AddEllipsoid(_tail, new Point3D(-1.88, 1.055, 0), 0.35, 0.105, 0.105, _coat);
        AddEllipsoid(_tail, new Point3D(-2.20, 1.095, 0), 0.31, 0.085, 0.085, _coat);
        AddEllipsoid(_tail, new Point3D(-2.49, 1.13, 0), 0.25, 0.068, 0.068, _coat);
        AddEllipsoid(_tail, new Point3D(-2.73, 1.16, 0), 0.17, 0.052, 0.052, _coatLight);
        _dog.Children.Add(_tail);
    }

    private void BuildHead()
    {
        AddEllipsoid(_ears, new Point3D(1.48, 1.24, 0.405), 0.17, 0.43, 0.105, _earCoat);
        AddEllipsoid(_ears, new Point3D(1.58, 1.22, -0.405), 0.16, 0.41, 0.10, _earCoat);
        _head.Children.Add(_ears);

        AddEllipsoid(_head, new Point3D(1.72, 1.43, 0), 0.55, 0.54, 0.48, _coat);

        AddEllipsoid(_head, new Point3D(2.08, 1.72, 0.31), 0.12, 0.055, 0.075, _tanLight);
        AddEllipsoid(_head, new Point3D(2.08, 1.72, -0.31), 0.12, 0.055, 0.075, _tanLight);

        // Tapered cheeks and longer bridge keep the nose forward and fully visible.
        AddEllipsoid(_head, new Point3D(2.18, 1.16, 0), 0.49, 0.225, 0.32, _tan);
        AddEllipsoid(_head, new Point3D(2.54, 1.13, 0), 0.22, 0.15, 0.205, _tanLight);

        AddEllipsoid(_noseGroup, new Point3D(2.78, 1.16, 0), 0.145, 0.11, 0.17, _nose);
        AddEllipsoid(_noseGroup, new Point3D(2.88, 1.18, 0.075), 0.025, 0.02, 0.025, _eyeSocket);
        AddEllipsoid(_noseGroup, new Point3D(2.88, 1.18, -0.075), 0.025, 0.02, 0.025, _eyeSocket);
        AddEllipsoid(_head, new Point3D(2.42, 0.98, 0), 0.18, 0.045, 0.17, _tan);
        _head.Children.Add(_noseGroup);

        BuildEye(1.98, 1.52, 0.405);
        BuildEye(1.98, 1.52, -0.405);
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
        // Far-side legs sit slightly forward/back in X so they separate in profile.
        AddLeg(-1.15, 0.42, front: false, farSide: false);
        AddLeg(-1.48, -0.42, front: false, farSide: true);
        AddLeg(1.13, 0.42, front: true, farSide: false);
        AddLeg(0.82, -0.42, front: true, farSide: true);
    }

    private void AddLeg(double x, double z, bool front, bool farSide)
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
        _legs.Add((group, pivot, front, farSide));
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
