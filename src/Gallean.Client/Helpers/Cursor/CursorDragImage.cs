using Avalonia;
using SkiaSharp;

namespace Gallean.Client;

internal sealed record CursorDragImage(SKImage Image, Size Size, Point Anchor);
