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

        // Parcel notes: rounded like Entry, with spell checking, only on NotesEditor.
        EditorHandler.Mapper.AppendToMapping("ApexPostNotes", (handler, view) =>
        {
            if (view is not Controls.NotesEditor) return;
            handler.PlatformView.CornerRadius = new Microsoft.UI.Xaml.CornerRadius(6);
            handler.PlatformView.IsSpellCheckEnabled = true;
        });

        // 2. Button: WinUI buttons use a regular weight; use semi-bold and visible keyboard focus for a desktop feel.
        ButtonHandler.Mapper.AppendToMapping("ApexPostSemiBoldButton", (handler, _) =>
        {
            handler.PlatformView.FontWeight = Microsoft.UI.Text.FontWeights.SemiBold;
            handler.PlatformView.UseSystemFocusVisuals = true;
        });

        // 3. Picker: the WinUI ComboBox draws Title as a header ABOVE the box, even after a choice is made.
        //    Move it inside the box as placeholder text, as Android does.
        foreach (var property in new[] { nameof(IPicker.Title), nameof(IPicker.TitleColor) })
        {
            PickerHandler.Mapper.AppendToMapping(property == nameof(IPicker.Title) ? "ApexPostPickerTitle" : "ApexPostPickerTitleColor", MoveTitleInside);
            PickerHandler.Mapper.ModifyMapping(property, (handler, picker, previous) =>
            {
                previous?.Invoke(handler, picker);
                MoveTitleInside(handler, picker);
            });
        }
    }

    private static void MoveTitleInside(IPickerHandler handler, IPicker picker)
    {
        handler.PlatformView.Header = null;
        handler.PlatformView.HeaderTemplate = null;
        handler.PlatformView.PlaceholderText = picker.Title;
    }
}
