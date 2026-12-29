using Android.Graphics.Drawables;
using Microsoft.Maui.Handlers;
using Microsoft.Maui.Platform;

namespace ApexPost.Branch;

public static partial class HandlerCustomizations
{
    public static partial void Apply()
    {
        // 1. Entry: the native EditText draws a thin underline. Replace its background with a filled, rounded rectangle
        //    in the entry's own BackgroundColor. ModifyMapping runs after the stock mapper, and again when the theme changes the colour.
        EntryHandler.Mapper.ModifyMapping(nameof(IView.Background), (handler, view, previous) =>
        {
            previous?.Invoke(handler, view);
            var native = handler.PlatformView;
            var fill = (view as VisualElement)?.BackgroundColor?.ToPlatform() ?? Android.Graphics.Color.Transparent;
            var shape = new GradientDrawable();
            shape.SetColor(fill);
            shape.SetCornerRadius(native.Context.ToPixels(12));
            native.Background = shape;
            var pad = (int)native.Context.ToPixels(14);
            native.SetPadding(pad, native.PaddingTop, pad, native.PaddingBottom);
        });

        // Parcel notes: the same filled, rounded look as Entry, only on NotesEditor.
        EditorHandler.Mapper.ModifyMapping(nameof(IView.Background), (handler, view, previous) =>
        {
            previous?.Invoke(handler, view);
            if (view is not Controls.NotesEditor editor) return;
            var native = handler.PlatformView;
            var shape = new GradientDrawable();
            shape.SetColor(editor.BackgroundColor?.ToPlatform() ?? Android.Graphics.Color.Transparent);
            shape.SetCornerRadius(native.Context.ToPixels(12));
            native.Background = shape;
            var pad = (int)native.Context.ToPixels(14);
            native.SetPadding(pad, pad / 2, pad, pad / 2);
        });

        // 2. Button: Material buttons lift with a shadow and a state animator. Make them flat to match the cards.
        ButtonHandler.Mapper.AppendToMapping("ApexPostFlatButton", (handler, _) =>
        {
            handler.PlatformView.StateListAnimator = null;
            handler.PlatformView.Elevation = 0;
            handler.PlatformView.SetAllCaps(false);
        });
    }
}
