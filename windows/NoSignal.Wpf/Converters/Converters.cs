using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace NoSignal.Wpf.Converters
{
    public class StringEqualsToBoolConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value == null || parameter == null) return false;
            return value.ToString() == parameter.ToString();
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is bool b && b && parameter != null)
            {
                return parameter.ToString()!;
            }
            return Binding.DoNothing;
        }
    }

    public class ViewToVisibilityConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value == null || parameter == null) return Visibility.Collapsed;
            return value.ToString() == parameter.ToString() ? Visibility.Visible : Visibility.Collapsed;
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class BooleanToVisibilityConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is bool b)
            {
                return b ? Visibility.Visible : Visibility.Collapsed;
            }
            return Visibility.Collapsed;
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            return value is Visibility v && v == Visibility.Visible;
        }
    }

    public class InverseBooleanToVisibilityConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is bool b)
            {
                return b ? Visibility.Collapsed : Visibility.Visible;
            }
            return Visibility.Visible;
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            return value is Visibility v && v == Visibility.Collapsed;
        }
    }

    public class InverseBooleanConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            return value is bool b && !b;
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            return value is bool b && !b;
        }
    }

    public class PlayPauseIconConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            return value is bool isPlaying && isPlaying ? "⏸" : "▶";
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class ProgressToPercentConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is double progress)
            {
                return progress * 100.0;
            }
            return 0.0;
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is double percent)
            {
                return percent / 100.0;
            }
            return 0.0;
        }
    }

    public class StringToVisibilityConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            bool hasValue = value is string s && !string.IsNullOrWhiteSpace(s);
            if (parameter != null && parameter.ToString() == "Inverse")
            {
                return hasValue ? Visibility.Collapsed : Visibility.Visible;
            }
            return hasValue ? Visibility.Visible : Visibility.Collapsed;
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class PercentageToArcConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            double percent = 0;
            if (value is double d) percent = d;
            else if (value is float f) percent = f;
            else if (value is int i) percent = i / 100.0;

            if (percent < 0) percent = 0;
            if (percent > 1) percent = 1;

            double radius = 10;
            double thickness = 2.2;
            double cx = radius + thickness / 2 + 1;
            double cy = cx;

            double angle = 360 * percent;
            if (angle >= 360) angle = 359.99;

            double angleRad = (angle - 90) * Math.PI / 180.0;
            double startX = cx;
            double startY = cy - radius;

            double endX = cx + radius * Math.Cos(angleRad);
            double endY = cy + radius * Math.Sin(angleRad);

            bool isLargeArc = angle > 180;

            var pathGeometry = new System.Windows.Media.PathGeometry();
            var pathFigure = new System.Windows.Media.PathFigure
            {
                StartPoint = new Point(startX, startY),
                IsClosed = false
            };

            var arcSegment = new System.Windows.Media.ArcSegment
            {
                Point = new Point(endX, endY),
                Size = new Size(radius, radius),
                SweepDirection = System.Windows.Media.SweepDirection.Clockwise,
                IsLargeArc = isLargeArc
            };

            pathFigure.Segments.Add(arcSegment);
            pathGeometry.Figures.Add(pathFigure);
            return pathGeometry;
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class TrackPlayPausePathConverter : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            if (values.Length >= 3 && 
                values[0] is NoSignal.Core.Models.Track currentTrack && 
                values[1] is NoSignal.Core.Models.Track activeTrack && 
                values[2] is bool isPlaying)
            {
                if (currentTrack.Id == activeTrack.Id && isPlaying)
                {
                    return System.Windows.Media.Geometry.Parse("M 0,0 H 3 V 12 H 0 Z M 6,0 H 9 V 12 H 6 Z");
                }
            }
            return System.Windows.Media.Geometry.Parse("M 1.5,0 L 10.5,6 L 1.5,12 Z");
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class VolumeToPathConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is double vol)
            {
                if (vol <= 0)
                {
                    return System.Windows.Media.Geometry.Parse("M 2.5,4 H 5 L 8,1.5 V 10.5 L 5,8 H 2.5 Z M 10,3.5 L 13,6.5 M 13,3.5 L 10,6.5");
                }
                else if (vol < 35)
                {
                    return System.Windows.Media.Geometry.Parse("M 2.5,4 H 5 L 8,1.5 V 10.5 L 5,8 H 2.5 Z");
                }
                else if (vol < 75)
                {
                    return System.Windows.Media.Geometry.Parse("M 2.5,4 H 5 L 8,1.5 V 10.5 L 5,8 H 2.5 Z M 9.5,4 C 10.1,4.5 10.1,6.5 9.5,7");
                }
                else
                {
                    return System.Windows.Media.Geometry.Parse("M 2.5,4 H 5 L 8,1.5 V 10.5 L 5,8 H 2.5 Z M 9.5,4 C 10.1,4.5 10.1,6.5 9.5,7 M 11.5,2.5 C 12.7,3.5 12.7,7.5 11.5,8.5");
                }
            }
            return System.Windows.Media.Geometry.Parse("M 2.5,4 H 5 L 8,1.5 V 10.5 L 5,8 H 2.5 Z M 9.5,4 C 10.1,4.5 10.1,6.5 9.5,7");
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
