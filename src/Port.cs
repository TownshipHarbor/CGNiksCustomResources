using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using Alta;
using Alta.Inventory;
using Alta.Networking;
using Alta.Pages;
using HarmonyLib;
using MateriaLib;
using MelonLoader;
using SyncLib.Items;
using UnityEngine;

namespace CGNiksCustomResources
{
    internal static class Port
    {
        internal const string Version = "1.0.1";

        internal const string Release = "v2";

        internal const string Workshop = "CGNiksCustomResources.Resources.cgnikscustomresources";

        internal const string ExportedProject = "CGNiksCustomResources.Resources.!cgnikscustomresources";

        internal const string Build = "Quest";

        sealed class Look
        {
            internal LibMaterial Material;
            internal string Name;
            internal Vector4? Color;
        }

        static MelonLogger.Instance log;
        static bool enabled;
        static readonly List<Look> pending = new List<Look>();
        static Material glass;
        static bool glassMissingSaid;
        static PickupDecaySettings craftedResource;
        static SoundEffectSet glassBreak;
        static MouldDefinition glassSheetMould;
        static readonly HashSet<uint> ours = new HashSet<uint>();
        static readonly Dictionary<uint, string> names = new Dictionary<uint, string>();

        internal static bool Init(MelonLogger.Instance logger, HarmonyLib.Harmony harmony)
        {
            log = logger;
            enabled = true;
            Info(Build + " build of CGNik's CGNiksCustomResources " + Release + ", player side only");
            MethodInfo syncEffect = AccessTools.Method(typeof(BreakOnImpact), "SyncEffect");
            if (syncEffect == null)
                Error("BreakOnImpact.SyncEffect is missing, so glass breaks without its sound");
            else
            {
                harmony.Patch(syncEffect, postfix: new HarmonyMethod(typeof(Port), nameof(SyncEffectPostfix)));
                Info("glass break sound hooked on BreakOnImpact.SyncEffect");
            }
            return true;
        }

        internal static AssetBundle Bundle(string resource) => NetworkPrefabRegistry.LoadAssetBundle(Assembly.GetExecutingAssembly(), resource);

        internal static Material GlassMaterial()
        {
            if (glass == null)
            {
                glass = Plat.Named<Material>("Glass");
                if (glass != null)
                    Plat.Keep(glass);
            }
            return glass;
        }

        internal static PickupDecaySettings CraftedResource()
        {
            if (craftedResource == null)
                craftedResource = Plat.Named<PickupDecaySettings>("Crafted Resource");
            if (craftedResource == null)
                Error("the game has no decay settings named Crafted Resource, so glass gets none");
            return craftedResource;
        }

        static SoundEffectSet GlassBreak()
        {
            if (glassBreak == null)
                glassBreak = Plat.Named<SoundEffectSet>("Glass Break");
            return glassBreak;
        }

        internal static void Base(LibMaterial material)
        {
            pending.Add(new Look { Material = material, Name = null, Color = null });
        }

        internal static void Tint(LibMaterial material, string name, Vector4 color)
        {
            pending.Add(new Look { Material = material, Name = name, Color = color });
            Looks();
        }

        internal static void Looks()
        {
            if (pending.Count == 0)
                return;
            Material source = GlassMaterial();
            if (source == null)
            {
                if (!glassMissingSaid)
                {
                    glassMissingSaid = true;
                    Info("the Glass material is not loaded yet, so " + pending.Count + " glass look(s) wait for the first server");
                }
                return;
            }
            int set = 0;
            foreach (Look look in pending)
            {
                if (look.Color == null)
                {
                    look.Material.ReplaceAllMaterials(source);
                }
                else
                {
                    Material material = Plat.Clone(source);
                    material.name = look.Name;
                    material.SetVector("_Color", look.Color.Value);
                    Plat.Keep(material);
                    look.Material.ReplaceAllMaterials(material);
                }
                set++;
            }
            pending.Clear();
            Info("glass looks set on " + set + " material(s) from " + source.name + " (shader " + (source.shader == null ? "none" : source.shader.name) + ")");
        }

        internal static MouldDefinition GlassSheetMould()
        {
            if (glassSheetMould != null)
                return glassSheetMould;
            MouldDefinition definition = Plat.LoadAsset<MouldDefinition>(Bundle(ExportedProject), "Glass Sheet Mould");
            if (definition == null)
                throw new InvalidOperationException("the bundle has no mould definition named Glass Sheet Mould");
            Plat.Keep(definition);
            if (Plat.MouldGraphic(definition) == null)
            {
                Plat.SetMouldGraphic(definition, Plat.BuiltinCube());
                Info("Glass Sheet Mould came without its built-in cube mesh, now set from a primitive cube");
            }
            Plat.Keep(Plat.MouldGraphic(definition));
            glassSheetMould = definition;
            return definition;
        }

        internal static void Registered(NetworkPrefab[] glassPrefabs, NetworkPrefab sheet)
        {
            ours.Clear();
            names.Clear();
            int filled = 0;
            List<NetworkPrefab> all = new List<NetworkPrefab>(glassPrefabs);
            all.Add(sheet);
            foreach (NetworkPrefab prefab in all)
            {
                if (prefab == null)
                    continue;
                ours.Add(prefab.Hash);
                names[prefab.Hash] = prefab.name;
                filled += Plat.FillEmptyMeshes(prefab.gameObject, Plat.BuiltinCube());
            }
            if (filled > 0)
                Info("filled " + filled + " empty mesh slot(s) with the built-in cube, the only mesh the bundle uses");
        }

        internal static bool AllThere(Item[] items, Item sheet)
        {
            if (sheet == null)
                return false;
            foreach (Item item in items)
            {
                if (item == null)
                    return false;
            }
            return true;
        }

        internal static void Report()
        {
            Info("on this server: " + ours.Count + " of 12 glass prefabs registered");
            foreach (NetworkPrefab prefab in Present())
            {
                Item item = Plat.Find<Item>(prefab.Hash);
                Glyph glyph = item == null ? null : item.Glyph;
                Info("prefab " + prefab.name + " " + prefab.Hash + ": behaviours " + string.Join(",", Plat.Behaviours(prefab.Entity).ToArray()) + "; look " + Plat.RendererLook(prefab.gameObject)
                    + (glyph == null ? "" : "; glyph " + glyph.Hash + (glyph.Sprite == null ? " without sprite" : " sprite " + glyph.Sprite.rect.width.ToString(CultureInfo.InvariantCulture) + "px")));
            }
            for (int i = 0; i < Core.glassPhysicalMaterials.Length; i++)
            {
                PhysicalMaterial m = Core.glassPhysicalMaterials[i];
                PhysicalMaterial listed = m == null ? null : Plat.Find<PhysicalMaterial>((uint)m.Hash);
                Info("material " + (m == null ? "missing" : m.name + " " + m.Hash + (listed == null ? " NOT in the game's list" : " listed")));
            }
            if (Core.glassItemSet != null)
                Info("recipes set up: item set " + Core.glassItemSet.name + ", mould " + (glassSheetMould == null ? "none" : glassSheetMould.name + " " + glassSheetMould.Hash));
        }

        static List<NetworkPrefab> Present()
        {
            List<NetworkPrefab> list = new List<NetworkPrefab>();
            foreach (NetworkPrefab p in Core.glassNetworkPrefabs)
            {
                if (p != null)
                    list.Add(p);
            }
            if (Core.glassSheetNetworkPrefab != null)
                list.Add(Core.glassSheetNetworkPrefab);
            return list;
        }

        static void SyncEffectPostfix(BreakOnImpact __instance, bool isBreak)
        {
            try
            {
                if (!enabled || !isBreak)
                    return;
                uint hash = Plat.PrefabHash(__instance);
                if (!ours.Contains(hash))
                    return;
                SoundEffectSet sound = GlassBreak();
                if (sound == null)
                {
                    Error("the game has no sound named Glass Break");
                    return;
                }
                sound.PlayAtObject(__instance.transform);
                string name;
                names.TryGetValue(hash, out name);
                Info("glass break sound for " + (name ?? hash.ToString(CultureInfo.InvariantCulture)));
            }
            catch (Exception ex)
            {
                Error("glass break sound failed: " + ex);
            }
        }

        internal static void Info(string message) => log?.Msg(message);

        internal static void Error(string message)
        {
            if (log != null)
                log.Error(message);
            else
                MelonLogger.Error(message);
        }
    }
}
