using Avalonia.Media;

namespace Gallean.Client;

internal sealed record UnitWardItemViewModel(IconMoniker Icon, AssetIconKey? IconKey, string Text, Color Color, bool IsActive);
