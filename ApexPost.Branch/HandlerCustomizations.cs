namespace ApexPost.Branch;

/// <summary>
/// Handler customisations (Part 4): changes to the native views behind Entry and Button, made through the handler mappers.
/// The declaration is shared; each target supplies its own body from Platforms/Android or Platforms/Windows,
/// because the native types (EditText / TextBox, MaterialButton / Button) differ.
/// </summary>
public static partial class HandlerCustomizations
{
    /// <summary>Call once, from MauiProgram, before the first control is created.</summary>
    public static partial void Apply();
}
