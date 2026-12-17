using Mono.Cecil;

// This allowlist covers calls made by the mod itself, including method
// references taken as delegates. Site-specific checks in Program are stricter.
internal static class Boundary
{
    internal static bool Tile(TypeReference type) => type.Scope.Name is "xTile" or "xTile.dll";
    internal static bool TileReader(MethodReference method) => method.FullName is
        "xTile.ObjectModel.IPropertyCollection xTile.ObjectModel.Component::get_Properties()" or
        "xTile.Layers.Layer xTile.Map::GetLayer(System.String)" or
        "System.Int32 xTile.Layers.Layer::get_LayerWidth()" or
        "System.Int32 xTile.Layers.Layer::get_LayerHeight()" or
        "xTile.Tiles.TileArray xTile.Layers.Layer::get_Tiles()" or
        "xTile.Tiles.Tile xTile.Tiles.TileArray::get_Item(System.Int32,System.Int32)" or
        "xTile.Tiles.TileSheet xTile.Tiles.Tile::get_TileSheet()" or
        "System.Int32 xTile.Tiles.Tile::get_TileIndex()" or
        "System.String xTile.ObjectModel.Component::get_Id()" or
        "System.Int32 xTile.Dimensions.Rectangle::get_Width()" or
        "System.Int32 xTile.Dimensions.Rectangle::get_Height()";

    internal static bool Smapi(TypeReference type) =>
        type.Scope.Name is "StardewModdingAPI" or "StardewModdingAPI.dll" or
            "SMAPI.Toolkit.CoreInterfaces" or "SMAPI.Toolkit.CoreInterfaces.dll";

    internal static bool ApprovedApi(MethodReference method, HashSet<string> events)
    {
        var type = method.DeclaringType;
        string name = method.Name;
        if (type.Namespace == "StardewModdingAPI.Events" && method.Parameters.Count == 1)
            return events.Contains(type.Name + "." + name);
        if (type is GenericInstanceType { ElementType.FullName: "StardewModdingAPI.Utilities.PerScreen`1" } screen)
            return screen.GenericArguments.Single().FullName == "StardewCompanion.Session" &&
                (name, method.Parameters.Count) is (".ctor" or "set_Value", 1) or ("get_Value" or "GetActiveValues", 0);
        return (type.GetElementType().FullName, name, method.Parameters.Count) switch
        {
            ("StardewModdingAPI.Mod", ".ctor" or "get_Monitor", 0) or
            ("StardewModdingAPI.Context", "get_CanPlayerMove" or "get_IsMainPlayer" or "get_IsMultiplayer" or "get_IsWorldReady" or "get_ScreenId", 0) or
            ("StardewModdingAPI.IModHelper", "get_Data" or "get_Events" or "get_GameContent" or "get_Input" or "get_ModRegistry" or "get_Reflection", 0) or
            ("StardewModdingAPI.Events.IModEvents", "get_Content" or "get_Display" or "get_GameLoop" or "get_Input" or "get_Player" or "get_World", 0) or
            ("StardewModdingAPI.Events.AssetsInvalidatedEventArgs", "get_NamesWithoutLocale", 0) or
            ("StardewModdingAPI.Events.ButtonPressedEventArgs", "get_Button" or "get_Cursor" or "IsSuppressed", 0) or
            ("StardewModdingAPI.Events.InventoryChangedEventArgs" or "StardewModdingAPI.Events.WarpedEventArgs", "get_IsLocalPlayer", 0) or
            ("StardewModdingAPI.Events.MouseWheelScrolledEventArgs", "get_Position" or "get_Delta", 0) or
            ("StardewModdingAPI.Events.UpdateTickedEventArgs", "get_Ticks", 0) or
            ("StardewModdingAPI.Events.RenderedHudEventArgs", "get_SpriteBatch", 0) or
            ("StardewModdingAPI.IAssetName", "get_Name", 0) or
            ("StardewModdingAPI.ICursorPosition", "get_ScreenPixels", 0) or
            ("StardewModdingAPI.IInputHelper", "GetCursorPosition" or "SuppressScrollWheel", 0) or
            ("StardewModdingAPI.IInputHelper", "IsDown" or "IsSuppressed" or "Suppress", 1) or
            ("StardewModdingAPI.IGameContentHelper", "Load" or "DoesAssetExist" or "ParseAssetName", 1) or
            ("StardewModdingAPI.IDataHelper", "ReadJsonFile", 1) or
            ("StardewModdingAPI.IDataHelper", "WriteJsonFile", 2) or
            ("StardewModdingAPI.IReflectionHelper", "GetField", 3) or
            ("StardewModdingAPI.IReflectedField`1", "GetValue", 0) or
            ("StardewModdingAPI.IMonitor", "Log", 2) or
            ("StardewModdingAPI.IModRegistry", "IsLoaded" or "Get", 1) or
            ("StardewModdingAPI.IModInfo", "get_Manifest", 0) or
            ("StardewModdingAPI.IManifest", "get_Version", 0) or
            ("StardewModdingAPI.ISemanticVersion", "ToString", 0) => true,
            _ => false
        };
    }

    internal static bool NetReader(MethodReference method) =>
        (method.DeclaringType.GetElementType().FullName, method.Name) switch
        {
            ("Netcode.NetFieldBase`2", "get_Value") or
            ("Netcode.NetArray`2", "get_Item" or "get_Length") or
            ("Netcode.NetHashSet`1", "Contains" or "get_Count") or
            ("Netcode.NetList`2", "Contains" or "GetEnumerator" or "get_Count" or "get_Item") or
            ("Netcode.NetCollection`1", "GetEnumerator") or
            ("Netcode.NetDictionary`5", "ContainsKey" or "GetValueOrDefault" or "TryGetValue" or "get_Length" or "get_Pairs" or "get_Values") or
            ("Netcode.NetDictionary`5/PairsCollection" or "Netcode.NetDictionary`5/ValuesCollection", "GetEnumerator") or
            ("Netcode.NetList`2/Enumerator" or "Netcode.NetDictionary`5/PairsCollection/Enumerator" or
                "Netcode.NetDictionary`5/ValuesCollection/Enumerator", "get_Current" or "MoveNext") => true,
            _ => false
        };
}
