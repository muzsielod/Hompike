using System;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using Hompike.App.Domain;
using Brush = System.Windows.Media.Brush;
using Brushes = System.Windows.Media.Brushes;
using Pen = System.Windows.Media.Pen;

namespace Hompike.App.Views;

/// <summary>
/// Lightweight vector artwork for the first character-engine milestone.
/// All parts are drawn independently so their movement can be animated without
/// introducing image assets or runtime dependencies.
/// </summary>
public sealed class DachshundVisual : FrameworkElement
{
    private CharacterFrame _frame = new(CharacterState.Standing, 0, 0, 0, 0, 0, 1, 1, 1, 0, 1, false, false);

    private static readonly Brush Coat = Gradient("#111319", "#30333A", "#08090D");
    private static readonly Brush CoatLight = Gradient("#343740", "#17191F");
    private static readonly Brush EarCoat = Gradient("#292B31", "#08090C");
    private static readonly Brush Tan = Gradient("#D18A4B", "#9E592B");
    private static readonly Brush TanLight = Gradient("#E4A05C", "#B66A35");
    private static readonly Brush NoseBrush = Gradient("#27282B", "#050506");
    private static readonly Brush EyeBrush = Gradient("#A96A37", "#4A2618");
    private static readonly Pen Outline = new(new SolidColorBrush(Color.FromRgb(8, 8, 10)), 2.2);
    private static readonly Pen FineDark = new(new SolidColorBrush(Color.FromRgb(62, 35, 25)), 1.0);
    private static readonly Pen WhiskerPen = new(new SolidColorBrush(Color.FromArgb(130, 224, 192, 164)), 0.65);

    private static readonly Geometry Tail = Path("M 88,148 C 62,150 45,134 25,137 C 34,155 53,165 84,163");
    private static readonly Geometry Body = Path("M 78,131 C 91,96 135,80 202,80 C 263,78 313,88 344,112 C 365,128 371,158 359,181 C 347,205 311,216 264,214 L 133,207 C 91,204 68,186 66,159 C 65,147 69,137 78,131 Z");
    private static readonly Geometry Chest = Path("M 326,139 C 344,139 358,153 356,174 C 352,191 338,204 315,208 C 324,187 324,164 326,139 Z");
    private static readonly Geometry HindLegA = Path("M 117,174 C 113,194 105,214 105,234 C 104,247 115,253 131,250 C 145,248 149,240 140,231 L 135,218 L 151,180 Z");
    private static readonly Geometry HindLegB = Path("M 160,174 C 159,195 154,214 155,233 C 155,245 167,251 182,247 C 194,243 196,235 187,227 L 180,212 L 194,179 Z");
    private static readonly Geometry FrontLegA = Path("M 321,165 C 318,187 315,214 318,237 C 320,251 333,256 349,251 C 361,247 363,238 354,228 L 348,212 L 360,171 Z");
    private static readonly Geometry FrontLegB = Path("M 358,164 C 357,187 359,214 365,237 C 368,250 382,253 397,246 C 407,241 405,232 395,224 L 389,207 L 397,170 Z");
    private static readonly Geometry Head = Path("M 333,48 C 349,29 382,23 408,34 C 435,45 448,70 440,99 C 433,127 408,145 380,142 C 352,138 328,116 324,88 C 322,72 326,57 333,48 Z");
    private static readonly Geometry EarLeft = Path("M 341,56 C 321,54 307,72 310,100 C 312,128 322,155 336,158 C 350,157 355,132 355,105 L 357,73 Z");
    private static readonly Geometry EarRight = Path("M 411,49 C 432,47 451,62 454,88 C 457,111 451,137 438,143 C 425,146 414,127 410,103 Z");
    private static readonly Geometry Muzzle = Path("M 345,94 C 358,102 373,101 389,93 C 406,87 423,96 427,111 C 424,132 405,146 383,142 C 360,138 347,120 345,94 Z");
    private static readonly Geometry Nose = Path("M 416,101 C 423,95 437,97 441,105 C 445,114 436,122 424,120 C 414,118 410,108 416,101 Z");
    private static readonly Geometry BrowLeft = new EllipseGeometry(new Point(359, 63), 9, 4.5);
    private static readonly Geometry BrowRight = new EllipseGeometry(new Point(402, 61), 9, 4.5);
    private static readonly Geometry EyeLeft = new EllipseGeometry(new Point(360, 79), 7.2, 9.1);
    private static readonly Geometry EyeRight = new EllipseGeometry(new Point(400, 77), 7.2, 9.1);

    static DachshundVisual()
    {
        BrowLeft.Freeze();
        BrowRight.Freeze();
        EyeLeft.Freeze();
        EyeRight.Freeze();
    }

    public DachshundVisual()
    {
        Width = 480;
        Height = 280;
        SnapsToDevicePixels = true;
    }

    public void SetFrame(CharacterFrame frame)
    {
        _frame = frame;
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);

        var sx = ActualWidth > 0 ? ActualWidth / 480.0 : 1.0;
        var sy = ActualHeight > 0 ? ActualHeight / 280.0 : 1.0;

        dc.PushTransform(new ScaleTransform(sx, sy));
        dc.DrawEllipse(new SolidColorBrush(Color.FromArgb(24, 0, 0, 0)), null, new Point(240, 263), 175, 6);

        // Face the direction of travel while keeping the desktop window stationary
        // around the character's center.
        dc.PushTransform(new ScaleTransform(_frame.FacingDirection, 1, 240, 140));
        dc.PushTransform(new ScaleTransform(_frame.OverallScale, _frame.OverallScale, 240, 140));
        dc.PushTransform(new RotateTransform(_frame.BodyRotation, 242, 157));
        dc.PushTransform(new ScaleTransform(1, _frame.BodySquash, 242, 178));
        dc.PushTransform(new TranslateTransform(0, _frame.BodyBob));

        DrawTail(dc);
        DrawLeg(dc, HindLegA, 128, 183, -_frame.LegSwing * 0.55);
        DrawLeg(dc, HindLegB, 177, 182, _frame.LegSwing * 0.55);
        DrawLeg(dc, FrontLegA, 339, 178, _frame.LegSwing);
        DrawLeg(dc, FrontLegB, 380, 178, -_frame.LegSwing);

        dc.DrawGeometry(Coat, Outline, Body);
        dc.DrawGeometry(Tan, null, Chest);
        dc.DrawGeometry(CoatLight, null, Path("M 107,113 C 151,89 225,89 283,98 C 238,96 169,106 119,139 Z"));

        DrawHead(dc);

        dc.Pop(); // body bob
        dc.Pop(); // body squash
        dc.Pop(); // body roll
        dc.Pop(); // roll size
        dc.Pop(); // facing direction
        dc.Pop(); // scale

        if (_frame.ShowSleepZ)
            DrawSleepZ(dc);
    }

    private void DrawTail(DrawingContext dc)
    {
        dc.PushTransform(new RotateTransform(_frame.TailAngle, 87, 153));
        var pen = new Pen(CoatLight, 13) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
        dc.DrawGeometry(null, pen, Tail);
        dc.Pop();
    }

    private static void DrawLeg(DrawingContext dc, Geometry geometry, double pivotX, double pivotY, double angle)
    {
        dc.PushTransform(new RotateTransform(angle, pivotX, pivotY));
        dc.DrawGeometry(Coat, Outline, geometry);

        var pawX = pivotX;
        var pawY = 246.0;
        dc.DrawEllipse(Tan, null, new Point(pawX, pawY), 16, 8.5);
        dc.DrawLine(FineDark, new Point(pawX - 6, pawY - 1), new Point(pawX - 6, pawY + 4));
        dc.DrawLine(FineDark, new Point(pawX + 1, pawY - 2), new Point(pawX + 1, pawY + 4));
        dc.DrawLine(FineDark, new Point(pawX + 8, pawY - 1), new Point(pawX + 8, pawY + 3));
        dc.Pop();
    }

    private void DrawHead(DrawingContext dc)
    {
        dc.PushTransform(new RotateTransform(_frame.HeadAngle, 380, 100));

        dc.PushTransform(new RotateTransform(-_frame.TailAngle * 0.18, 336, 83));
        dc.DrawGeometry(EarCoat, Outline, EarLeft);
        dc.Pop();

        dc.PushTransform(new RotateTransform(_frame.TailAngle * 0.16, 432, 83));
        dc.DrawGeometry(EarCoat, Outline, EarRight);
        dc.Pop();

        dc.DrawGeometry(Coat, Outline, Head);
        dc.DrawGeometry(Tan, null, BrowLeft);
        dc.DrawGeometry(Tan, null, BrowRight);

        dc.DrawEllipse(new SolidColorBrush(Color.FromRgb(8, 9, 12)), null, new Point(360, 80), 9.5, 11.5);
        dc.DrawEllipse(new SolidColorBrush(Color.FromRgb(8, 9, 12)), null, new Point(400, 78), 9.5, 11.5);

        if (_frame.EyesClosed)
        {
            var closedPen = new Pen(new SolidColorBrush(Color.FromRgb(27, 16, 14)), 2.5);
            dc.DrawLine(closedPen, new Point(353, 80), new Point(367, 80));
            dc.DrawLine(closedPen, new Point(393, 78), new Point(407, 78));
        }
        else
        {
            dc.DrawGeometry(EyeBrush, null, EyeLeft);
            dc.DrawGeometry(EyeBrush, null, EyeRight);
            dc.DrawEllipse(Brushes.Black, null, new Point(361, 80), 3.1, 5.1);
            dc.DrawEllipse(Brushes.Black, null, new Point(401, 78), 3.1, 5.1);
            dc.DrawEllipse(Brushes.White, null, new Point(358, 76), 2.1, 2.4);
            dc.DrawEllipse(Brushes.White, null, new Point(398, 74), 2.1, 2.4);
        }

        dc.DrawGeometry(TanLight, null, Muzzle);
        dc.DrawEllipse(new SolidColorBrush(Color.FromArgb(55, 246, 175, 113)), null, new Point(382, 124), 18, 10);

        dc.PushTransform(new ScaleTransform(_frame.NosePulse, _frame.NosePulse, 429, 109));
        dc.DrawGeometry(NoseBrush, Outline, Nose);
        dc.DrawEllipse(new SolidColorBrush(Color.FromArgb(125, 255, 255, 255)), null, new Point(424, 103), 2.8, 1.5);
        dc.Pop();

        dc.DrawLine(WhiskerPen, new Point(414, 120), new Point(445, 126));
        dc.DrawLine(WhiskerPen, new Point(412, 125), new Point(441, 137));
        dc.DrawLine(WhiskerPen, new Point(350, 119), new Point(325, 128));

        // A tiny pale hair fleck: intentionally almost invisible at desktop size.
        dc.DrawEllipse(new SolidColorBrush(Color.FromArgb(105, 235, 224, 210)), null, new Point(379, 31), 1.25, 0.85);

        dc.Pop();
    }

    private void DrawSleepZ(DrawingContext dc)
    {
        var dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        var text = new FormattedText(
            "z  Z",
            CultureInfo.CurrentUICulture,
            FlowDirection.LeftToRight,
            new Typeface("Segoe UI"),
            16,
            new SolidColorBrush(Color.FromArgb(165, 90, 100, 120)),
            dpi);
        dc.DrawText(text, new Point(424, 31));
    }

    private static Geometry Path(string data)
    {
        var geometry = Geometry.Parse(data);
        geometry.Freeze();
        return geometry;
    }

    private static Brush Gradient(string start, string end, string? middle = null)
    {
        var brush = new LinearGradientBrush
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(1, 1)
        };
        brush.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString(start), 0));
        if (middle is not null)
            brush.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString(middle), 0.48));
        brush.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString(end), 1));
        brush.Freeze();
        return brush;
    }
}
