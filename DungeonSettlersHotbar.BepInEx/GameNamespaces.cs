// BepInEx preserves game namespaces, while MelonLoader prefixes them.
// Only the BepInEx build includes this alias for a fully-qualified diagnostic.
// Namespace imports use conditional usings (aliases do not apply inside them).
global using Il2CppTMPro = global::TMPro;
// For the files in Shared, which only the BepInEx build has.
global using global::Refactor;
global using global::Refactor.Main;
global using global::Refactor.UI;
global using global::Refactor.Util;
global using global::Refactor.View;
global using global::Util.Sheet;
