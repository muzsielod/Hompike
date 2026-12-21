using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using Hompike.App.Domain;

namespace Hompike.App.Views;

/// <summary>
/// Compact procedural 3D smooth-coated dachshund.
/// Torso, muzzle and tail are smooth lofted meshes rather than stacked spheres.
/// </summary>
public sealed class DachshundVisual : Viewport3D
{
    private readonly Model3DGroup _scene = new();
    private readonly Model3DGroup _dog = new();
    private readonly Model3DGroup _head = new();
    private readonly Model3DGroup _ears = new();
    private readonly Model3DGroup _tail = new();
    private readonly Model3DGroup _noseGroup = new();
    private readonly Model3DGroup _tongue = new();
    private readonly List<(Model3DGroup Group, Point3D Pivot, bool Front, bool FarSide)> _legs = new();
    private readonly List<(Model3DGroup Group, Point3D Center)> _eyes = new();

    private readonly Material _coat = CreateMaterial(Color.FromRgb(17, 18, 22), 0.34);
    private readonly Material _coatLight = CreateMaterial(Color.FromRgb(25, 27, 32), 0.22);
    private readonly Material _earCoat = CreateMaterial(Color.FromRgb(12, 13, 16), 0.26);
    private readonly Material _tan = CreateMaterial(Color.FromRgb(166, 94, 47), 0.18);
    private readonly Material _tanLight = CreateMaterial(Color.FromRgb(190, 119, 65), 0.16);
    private readonly Material _nose = CreateMaterial(Color.FromRgb(13, 14, 17), 0.62);
    private readonly Material _tongueMaterial = CreateMaterial(Color.FromRgb(190, 75, 96), 0.30);
    private readonly Material _eyeSocket = CreateMaterial(Color.FromRgb(5, 6, 8), 0.36);
    private readonly Material _iris = CreateMaterial(Color.FromRgb(112, 66, 35), 0.48);
    private readonly Material _pupil = CreateMaterial(Color.FromRgb(2, 3, 5), 0.62);
    private readonly Material _shine = CreateMaterial(Color.FromRgb(247, 239, 226), 0.09);
    private readonly Material _claw = CreateMaterial(Color.FromRgb(48, 36, 30), 0.20);
    private readonly Material _shadow = CreateMaterial(Color.FromArgb(52, 10, 11, 15), 0.01);
    private readonly Material _fleck = CreateMaterial(Color.FromArgb(105, 226, 218, 204), 0.04);

    private readonly record struct LoftSection(double X, double CenterY, double RadiusY, double RadiusZ);
    private readonly record struct TailSection(Point3D Center, double Radius);

    public DachshundVisual()
    {
        ClipToBounds = false;
        IsHitTestVisible = true;

        // Increased clearance at both ends; the nose no longer sits on the viewport edge.
        Camera = new PerspectiveCamera(
            new Point3D(0.20, 2.55, 12.3),
            new Vector3D(-0.20, -1.38, -12.3),
            new Vector3D(0, 1, 0),
            42);

        _scene.Children.Add(new AmbientLight(Color.FromRgb(128, 130, 139)));
        _scene.Children.Add(new DirectionalLight(
            Color.FromRgb(255, 246, 232), new Vector3D(-1.8, -3.2, -4.5)));
        _scene.Children.Add(new DirectionalLight(
            Color.FromRgb(88, 101, 128), new Vector3D(3, -1, 2)));

        AddEllipsoid(_scene, new Point3D(0.02, 0.018, 0), 2.55, 0.018, 0.44, _shadow);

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
        if (Math.Abs(frame.BodyTilt) > 0.001)
        {
            rootTransform.Children.Add(new RotateTransform3D(
                new AxisAngleRotation3D(new Vector3D(0, 0, 1), frame.BodyTilt),
                new Point3D(-0.35, 0.88, 0)));
        }
        rootTransform.Children.Add(new TranslateTransform3D(
            0, frame.BodyOffset + frame.BodyBob * 0.012, 0));
        _dog.Transform = rootTransform;

        var headTransform = new Transform3DGroup();
        headTransform.Children.Add(new RotateTransform3D(
            new AxisAngleRotation3D(
                new Vector3D(0, 1, 0),
                frame.LookYawAngle * frame.FacingDirection),
            new Point3D(1.67, 1.38, 0)));
        headTransform.Children.Add(new RotateTransform3D(
            new AxisAngleRotation3D(new Vector3D(0, 0, 1), frame.HeadAngle + frame.LookPitchAngle),
            new Point3D(1.67, 1.38, 0)));
        _head.Transform = headTransform;

        _ears.Transform = new RotateTransform3D(
            new AxisAngleRotation3D(new Vector3D(0, 0, 1), frame.EarAngle),
            new Point3D(1.48, 1.42, 0));

        _tail.Transform = new RotateTransform3D(
            new AxisAngleRotation3D(new Vector3D(0, 0, 1), frame.TailAngle),
            new Point3D(-1.62, 1.04, 0));

        _noseGroup.Transform = new ScaleTransform3D(
            new Vector3D(frame.NosePulse, frame.NosePulse, frame.NosePulse),
            new Point3D(3.00, 1.16, 0));

        var tongueExtension = Math.Clamp(frame.TongueExtension, 0.0, 1.0);
        _tongue.Transform = new ScaleTransform3D(
            new Vector3D(1.0, tongueExtension, 1.0),
            new Point3D(2.82, 0.93, 0));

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
                swing *= -0.82;

            if (frame.State == CharacterState.Sitting)
            {
                if (leg.Front)
                {
                    swing -= frame.BodyTilt;
                    if (!leg.FarSide)
                        swing += frame.FrontLegLiftAngle;
                }
                else
                {
                    // Fold the thighs forward so the haunches, not the hocks,
                    // visually support the dog's weight in the seated pose.
                    swing += leg.FarSide ? 66.0 : 60.0;
                }
            }
            else
            {
                if (leg.Front && !leg.FarSide)
                    swing += frame.FrontLegLiftAngle;

                if (frame.State == CharacterState.Sleeping)
                    swing += leg.FarSide ? -12.0 : 12.0;
            }

            var legTransforms = new Transform3DGroup();
            legTransforms.Children.Add(new RotateTransform3D(
                new AxisAngleRotation3D(new Vector3D(0, 0, 1), swing),
                leg.Pivot));

            // Keep each leg's shoulder/hip anchor at its world height while
            // the body rotates into the seated posture.
            if (Math.Abs(frame.BodyTilt) > 0.001)
            {
                var angle = frame.BodyTilt * Math.PI / 180.0;
                const double bodyPivotX = -0.35;
                const double bodyPivotY = 0.88;
                var pivotRise =
                    Math.Sin(angle) * (leg.Pivot.X - bodyPivotX) +
                    (Math.Cos(angle) - 1.0) * (leg.Pivot.Y - bodyPivotY);
                legTransforms.Children.Add(new TranslateTransform3D(0, -pivotRise, 0));
            }

            leg.Group.Transform = legTransforms;
        }
    }

    private void BuildBody()
    {
        // One continuous long, low torso profile with a gradual shoulder transition.
        AddXLoft(_dog,
        [
            new(-1.91, 1.035, 0.075, 0.09),
            new(-1.72, 1.015, 0.275, 0.32),
            new(-1.40, 0.995, 0.365, 0.425),
            new(-0.95, 0.980, 0.400, 0.465),
            new(-0.35, 0.980, 0.410, 0.475),
            new( 0.30, 0.995, 0.400, 0.465),
            new( 0.78, 1.025, 0.420, 0.445),
            new( 1.12, 1.065, 0.395, 0.405),
            new( 1.36, 1.125, 0.300, 0.315),
            new( 1.53, 1.205, 0.145, 0.165),
            new( 1.60, 1.245, 0.045, 0.055)
        ], _coat);

        // A modest tan bib, not a broad belly patch.
        AddEllipsoid(_dog, new Point3D(1.25, 0.865, 0.075), 0.15, 0.265, 0.275, _tan);
        AddEllipsoid(_dog, new Point3D(1.34, 0.735, 0.075), 0.12, 0.15, 0.205, _tanLight);
    }

    private void BuildTail()
    {
        // A continuous swept tube curls upward and then gently back toward
        // its own base, rather than forming a straight tapered extension.
        var sections = new[]
        {
            new TailSection(new Point3D(-1.67, 1.045, 0), 0.128),
            new TailSection(new Point3D(-1.91, 1.055, 0), 0.122),
            new TailSection(new Point3D(-2.13, 1.175, 0), 0.108),
            new TailSection(new Point3D(-2.30, 1.385, 0), 0.094),
            new TailSection(new Point3D(-2.405, 1.620, 0), 0.079),
            new TailSection(new Point3D(-2.425, 1.825, 0), 0.065),
            new TailSection(new Point3D(-2.315, 1.980, 0), 0.052),
            new TailSection(new Point3D(-2.145, 2.005, 0), 0.040),
            new TailSection(new Point3D(-2.025, 1.900, 0), 0.029),
            new TailSection(new Point3D(-2.055, 1.765, 0), 0.017)
        };

        var geometry = new GeometryModel3D
        {
            Geometry = CreateCurvedTube(sections),
            Material = _coat,
            BackMaterial = _coat
        };
        _tail.Children.Add(geometry);
        _dog.Children.Add(_tail);
    }

    private void BuildHead()
    {
        // Long, low-hanging ears with softened ends.
        AddEllipsoid(_ears, new Point3D(1.47, 1.245, 0.405), 0.155, 0.405, 0.105, _earCoat);
        AddEllipsoid(_ears, new Point3D(1.58, 1.235, -0.405), 0.145, 0.390, 0.100, _earCoat);
        AddEllipsoid(_ears, new Point3D(1.40, 0.915, 0.405), 0.105, 0.155, 0.080, _earCoat);
        AddEllipsoid(_ears, new Point3D(1.52, 0.925, -0.405), 0.100, 0.145, 0.078, _earCoat);
        _head.Children.Add(_ears);

        // Compact skull; the muzzle provides the breed's long facial silhouette.
        AddEllipsoid(_head, new Point3D(1.72, 1.435, 0), 0.515, 0.475, 0.435, _coat);

        AddEllipsoid(_head, new Point3D(2.025, 1.735, 0.305), 0.115, 0.052, 0.070, _tanLight);
        AddEllipsoid(_head, new Point3D(2.025, 1.735, -0.305), 0.115, 0.052, 0.070, _tanLight);

        // A smoothly tapering tan bridge, narrowing continuously toward the nose.
        AddXLoft(_head,
        [
            new(1.885, 1.235, 0.165, 0.215),
            new(2.035, 1.220, 0.220, 0.305),
            new(2.250, 1.195, 0.205, 0.285),
            new(2.485, 1.170, 0.158, 0.225),
            new(2.690, 1.155, 0.122, 0.172),
            new(2.865, 1.155, 0.095, 0.135),
            new(2.985, 1.160, 0.060, 0.085),
            new(3.025, 1.160, 0.035, 0.050)
        ], _tan);

        AddEllipsoid(_head, new Point3D(2.48, 0.985, 0), 0.285, 0.075, 0.205, _tanLight);
        AddEllipsoid(_tongue, new Point3D(2.82, 0.93, 0), 0.16, 0.085, 0.055, _tongueMaterial);
        _head.Children.Add(_tongue);

        // Rounded nose and nostrils. The wider camera view leaves visible margin beyond it.
        AddEllipsoid(_noseGroup, new Point3D(3.015, 1.165, 0), 0.118, 0.092, 0.145, _nose);
        AddEllipsoid(_noseGroup, new Point3D(3.095, 1.182, 0.078), 0.022, 0.017, 0.020, _eyeSocket);
        AddEllipsoid(_noseGroup, new Point3D(3.095, 1.182, -0.078), 0.022, 0.017, 0.020, _eyeSocket);
        _head.Children.Add(_noseGroup);

        BuildEye(1.985, 1.515, 0.390);
        BuildEye(1.985, 1.515, -0.390);

        // Barely visible identifying pale hair on the crown.
        AddEllipsoid(_head, new Point3D(1.72, 1.895, 0.11), 0.019, 0.012, 0.015, _fleck);
        _dog.Children.Add(_head);
    }

    private void BuildEye(double x, double y, double z)
    {
        var group = new Model3DGroup();
        var side = Math.Sign(z);
        AddEllipsoid(group, new Point3D(x, y, z), 0.102, 0.115, 0.052, _eyeSocket);
        AddEllipsoid(group, new Point3D(x + 0.024, y, z + side * 0.038), 0.070, 0.084, 0.038, _iris);
        AddEllipsoid(group, new Point3D(x + 0.043, y, z + side * 0.064), 0.036, 0.056, 0.024, _pupil);
        AddEllipsoid(group, new Point3D(x + 0.032, y + 0.032, z + side * 0.081), 0.019, 0.021, 0.012, _shine);

        _eyes.Add((group, new Point3D(x, y, z)));
        _head.Children.Add(group);
    }

    private void BuildLegs()
    {
        AddLeg(-1.17, 0.405, front: false, farSide: false);
        AddLeg(-1.48, -0.405, front: false, farSide: true);
        AddLeg(1.02, 0.390, front: true, farSide: false);
        AddLeg(0.73, -0.390, front: true, farSide: true);
    }

    private void AddLeg(double x, double z, bool front, bool farSide)
    {
        var group = new Model3DGroup();

        // This broad upper cuff overlaps well into the torso. It stays part of
        // the leg group so fallback rotations do not expose a narrow shoulder seam.
        AddEllipsoid(group, new Point3D(x, 0.705, z), 0.205, 0.315, 0.165, _coat);
        AddEllipsoid(group, new Point3D(x, 0.425, z), 0.145, 0.255, 0.125, _coat);
        AddEllipsoid(group, new Point3D(x + 0.035, 0.205, z), 0.108, 0.158, 0.105, _tan);
        AddEllipsoid(group, new Point3D(x + 0.135, 0.085, z + 0.012), 0.185, 0.078, 0.132, _tanLight);

        for (var toe = -1; toe <= 1; toe++)
        {
            AddEllipsoid(group,
                new Point3D(x + 0.265, 0.087, z + toe * 0.066),
                0.016, 0.014, 0.011, _claw);
        }

        var pivot = new Point3D(x, 0.64, z);
        _legs.Add((group, pivot, front, farSide));
        _dog.Children.Add(group);
    }

    private static MeshGeometry3D CreateCurvedTube(TailSection[] controlPoints)
    {
        const int subdivisionsPerSpan = 6;
        const int ringSegments = 20;
        var samples = new List<TailSection>();

        for (var i = 0; i < controlPoints.Length - 1; i++)
        {
            var p0 = controlPoints[Math.Max(0, i - 1)];
            var p1 = controlPoints[i];
            var p2 = controlPoints[i + 1];
            var p3 = controlPoints[Math.Min(controlPoints.Length - 1, i + 2)];

            for (var step = 0; step < subdivisionsPerSpan; step++)
            {
                var t = (double)step / subdivisionsPerSpan;
                samples.Add(new TailSection(
                    new Point3D(
                        CatmullRom(p0.Center.X, p1.Center.X, p2.Center.X, p3.Center.X, t),
                        CatmullRom(p0.Center.Y, p1.Center.Y, p2.Center.Y, p3.Center.Y, t),
                        CatmullRom(p0.Center.Z, p1.Center.Z, p2.Center.Z, p3.Center.Z, t)),
                    Math.Max(0.008, CatmullRom(p0.Radius, p1.Radius, p2.Radius, p3.Radius, t))));
            }
        }
        samples.Add(controlPoints[^1]);

        var mesh = new MeshGeometry3D();
        for (var i = 0; i < samples.Count; i++)
        {
            var current = samples[i].Center;
            var previous = samples[Math.Max(0, i - 1)].Center;
            var next = samples[Math.Min(samples.Count - 1, i + 1)].Center;
            var tangent = new Vector3D(next.X - previous.X, next.Y - previous.Y, 0);
            if (tangent.LengthSquared < 0.000001)
                tangent = new Vector3D(-1, 0, 0);
            tangent.Normalize();

            var normalInPlane = new Vector3D(-tangent.Y, tangent.X, 0);
            var radius = samples[i].Radius;
            for (var j = 0; j <= ringSegments; j++)
            {
                var angle = 2.0 * Math.PI * j / ringSegments;
                var inPlane = Math.Cos(angle);
                var depth = Math.Sin(angle);
                var normal = normalInPlane * inPlane + new Vector3D(0, 0, depth);
                normal.Normalize();

                mesh.Positions.Add(new Point3D(
                    current.X + normalInPlane.X * radius * inPlane,
                    current.Y + normalInPlane.Y * radius * inPlane,
                    current.Z + radius * depth));
                mesh.Normals.Add(normal);
            }
        }

        for (var i = 0; i < samples.Count - 1; i++)
        {
            for (var j = 0; j < ringSegments; j++)
            {
                var a = i * (ringSegments + 1) + j;
                var b = a + ringSegments + 1;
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

    private static void AddXLoft(Model3DGroup parent, LoftSection[] sections, Material material)
    {
        var model = new GeometryModel3D
        {
            Geometry = CreateXLoft(sections),
            Material = material,
            BackMaterial = material
        };
        parent.Children.Add(model);
    }

    private static MeshGeometry3D CreateXLoft(LoftSection[] sections)
    {
        const int subdivisionsPerSpan = 6;
        const int ringSegments = 32;

        var samples = new List<LoftSection>();
        for (var i = 0; i < sections.Length - 1; i++)
        {
            var p0 = sections[Math.Max(0, i - 1)];
            var p1 = sections[i];
            var p2 = sections[i + 1];
            var p3 = sections[Math.Min(sections.Length - 1, i + 2)];

            for (var step = 0; step < subdivisionsPerSpan; step++)
            {
                var t = (double)step / subdivisionsPerSpan;
                samples.Add(new LoftSection(
                    p1.X + (p2.X - p1.X) * t,
                    CatmullRom(p0.CenterY, p1.CenterY, p2.CenterY, p3.CenterY, t),
                    Math.Max(0.012, CatmullRom(p0.RadiusY, p1.RadiusY, p2.RadiusY, p3.RadiusY, t)),
                    Math.Max(0.012, CatmullRom(p0.RadiusZ, p1.RadiusZ, p2.RadiusZ, p3.RadiusZ, t))));
            }
        }
        samples.Add(sections[^1]);

        var mesh = new MeshGeometry3D();
        for (var i = 0; i < samples.Count; i++)
        {
            var current = samples[i];
            var previous = samples[Math.Max(0, i - 1)];
            var next = samples[Math.Min(samples.Count - 1, i + 1)];
            var dx = Math.Max(0.0001, next.X - previous.X);
            var centerSlope = (next.CenterY - previous.CenterY) / dx;
            var radiusYSlope = (next.RadiusY - previous.RadiusY) / dx;
            var radiusZSlope = (next.RadiusZ - previous.RadiusZ) / dx;

            for (var j = 0; j <= ringSegments; j++)
            {
                var angle = 2.0 * Math.PI * j / ringSegments;
                var cosine = Math.Cos(angle);
                var sine = Math.Sin(angle);

                mesh.Positions.Add(new Point3D(
                    current.X,
                    current.CenterY + current.RadiusY * cosine,
                    current.RadiusZ * sine));

                var normal = new Vector3D(
                    -((centerSlope + radiusYSlope * cosine) * cosine / current.RadiusY)
                     - (radiusZSlope * sine * sine / current.RadiusZ),
                    cosine / current.RadiusY,
                    sine / current.RadiusZ);

                if (normal.LengthSquared < 0.000001)
                    normal = new Vector3D(0, cosine, sine);
                normal.Normalize();
                mesh.Normals.Add(normal);
            }
        }

        for (var i = 0; i < samples.Count - 1; i++)
        {
            for (var j = 0; j < ringSegments; j++)
            {
                var a = i * (ringSegments + 1) + j;
                var b = a + ringSegments + 1;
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

    private static double CatmullRom(double p0, double p1, double p2, double p3, double t)
    {
        var t2 = t * t;
        var t3 = t2 * t;
        return 0.5 * (
            2.0 * p1 +
            (-p0 + p2) * t +
            (2.0 * p0 - 5.0 * p1 + 4.0 * p2 - p3) * t2 +
            (-p0 + 3.0 * p1 - 3.0 * p2 + p3) * t3);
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
        const int stacks = 18;
        const int slices = 28;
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
        material.Children.Add(new SpecularMaterial(highlight, 24));
        material.Freeze();
        return material;
    }
}
