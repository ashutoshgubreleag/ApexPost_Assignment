using Microsoft.Maui.Handlers;

namespace ApexPost.Branch;

public static partial class HandlerCustomizations
{
    public static partial void Apply()
    {
        // 1. Entry: the native WinUI TextBox has square corners and a heavy accent underline. Round the corners and use a hairline border.
        EntryHandler.Mapper.AppendToMapping("ApexPostRoundedEntry", (handler, _) =>
        {
            handler.PlatformView.CornerRadius = new Microsoft.UI.Xaml.CornerRadius(6);
            handler.PlatformView.BorderThickness = new Microsoft.UI.Xaml.Thickness(1);
            handler.PlatformView.Padding = new Microsoft.UI.Xaml.Thickness(10, 8, 10, 8);
        });

        // 2. Button: WinUI buttons use a regular weight; use semi-bold and a pointer-friendly padding for a desktop feel.
        ButtonHandler.Mapper.AppendToMapping("ApexPostSemiBoldButton", (handler, _) =>
        {
            handler.PlatformView.FontWeight = Microsoft.UI.Text.FontWeights.SemiBold;
            handler.PlatformView.UseSystemFocusVisuals = true;
        });
    }
}
