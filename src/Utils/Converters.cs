using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using ClaudeCodeVisualStudio.Models;

namespace ClaudeCodeVisualStudio.ToolWindows;

/// <summary>
/// Converts MessageRole enum to display string
/// </summary>
public class RoleToStringConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is MessageRole role)
        {
            return role switch
            {
                MessageRole.User => "You",
                MessageRole.Assistant => "Claude",
                MessageRole.System => "System",
                _ => "Unknown"
            };
        }
        return "Unknown";
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

/// <summary>
/// Converts message role and error state to background color
/// </summary>
public class MessageBackgroundConverter : IMultiValueConverter
{
    private static readonly SolidColorBrush UserBrush = new(Color.FromRgb(232, 244, 253));
    private static readonly SolidColorBrush AssistantBrush = new(Color.FromRgb(248, 249, 250));
    private static readonly SolidColorBrush SystemBrush = new(Color.FromRgb(245, 242, 237));
    private static readonly SolidColorBrush ErrorBrush = new(Color.FromRgb(254, 226, 226));

    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (values.Length < 2)
            return AssistantBrush;

        var role = values[0] as MessageRole? ?? MessageRole.Assistant;
        var error = values[1] as string;

        if (!string.IsNullOrEmpty(error))
            return ErrorBrush;

        return role switch
        {
            MessageRole.User => UserBrush,
            MessageRole.Assistant => AssistantBrush,
            MessageRole.System => SystemBrush,
            _ => AssistantBrush
        };
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

/// <summary>
/// Converts boolean to Visibility
/// </summary>
public class BoolToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is bool b && b)
            return Visibility.Visible;
        return Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

/// <summary>
/// Converts null to Collapsed, non-null to Visible
/// </summary>
public class NullToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value == null || (value is string s && string.IsNullOrEmpty(s)))
            return Visibility.Collapsed;
        return Visibility.Visible;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
