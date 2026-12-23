namespace Property.App.DTOs;

/// <summary>An image file to read: its content and its file name, used only in error messages.</summary>
/// <param name="Content">The bytes, as the client sent them.</param>
/// <param name="FileName">The client's file name.</param>
public sealed record ImageFile(Stream Content, string? FileName);
