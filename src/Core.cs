using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Alta;
using Alta.Blacksmithing;
using Alta.Caves;
using Alta.Crafting;
using Alta.Inventory;
using Alta.Networking;
using Alta.Pages;
using MateriaLib;
using MelonLoader;
using SyncLib.Items;
using UnityEngine;

[assembly: MelonInfo(typeof(CGNiksCustomResources.Core), "CGNiksCustomResources", CGNiksCustomResources.Port.Version, "CGNik, ported by Shadow", null)]
[assembly: MelonGame("Alta", "Att_Quest")]
[assembly: MelonPriority(-100)]

namespace CGNiksCustomResources
{
    public class Core : MelonMod
    {
        public static Action PreSetUpGlassRecipes = () => { };
        public static Action SetUpGlassRecipes = () => { };
        public static Action PostSetUpGlassRecipes = () => { };

        public static Distribution glassMaterialDistribution;
        public static ItemSet glassItemSet;
        public static PhysicalMaterial[] glassPhysicalMaterials = new PhysicalMaterial[11];
        public static NetworkPrefab[] glassNetworkPrefabs = new NetworkPrefab[11];
        public static Item[] glassItems = new Item[11];
        public static NetworkPrefab glassSheetNetworkPrefab;
        public static Item glassSheetItem;

        private static bool glassRecipesSetUp;

        public override void OnInitializeMelon()
        {
            if (!Port.Init(LoggerInstance, HarmonyInstance))
                return;
            LoggerInstance.Msg("Initialized.");

            MateriaLib.Main.SetupMaterial += SetupMaterial;
            NetworkPrefabRegistry.RegisterPrefabs += NetworkPrefabRegistry_RegisterPrefabs;
            NetworkPrefabRegistry.OnItemsFinishedRegistering += NetworkPrefabRegistry_OnItemsFinishedRegistering;
            SetUpGlassRecipes += SetUpBaseGlassRecipes;
        }

        public static LibMaterial AddGlass(string name, int hash, MaterialConfig materialConfig, Vector4 color, bool addToDistribution, float baseValue = 1f, float noAttributeValue = 1f, AttributeCurveRange[] multipliers = null)
        {
            if (glassPhysicalMaterials[0] == null)
            {
                MelonLogger.Msg("Cannot add new Glass PhysicalMaterials until the base Glass PhysicalMaterial is set up.");
                return null;
            }

            LibMaterial libMaterial = new LibMaterial(name, hash, glassPhysicalMaterials[0]);

            LibMaterial.NewMaterials.Add(libMaterial);

            libMaterial.Configure(materialConfig);

            Port.Tint(libMaterial, name, color);

            return libMaterial;
        }

        private static void InvokeEach(Action action, string eventName)
        {
            if (action == null)
                return;

            foreach (Delegate subscriber in action.GetInvocationList())
            {
                try
                {
                    ((Action)subscriber)();
                }
                catch (Exception ex)
                {
                    MelonLogger.Error($"{eventName} subscriber {subscriber.Method.DeclaringType?.FullName}.{subscriber.Method.Name} from {subscriber.Method.DeclaringType?.Assembly.GetName().Name} failed, continuing with the others");
                    MelonLogger.Error(ex);
                }
            }
        }

        private (NetworkPrefab, Item) RegisterPrefab(string resource, string objectName, string customPrefabId, bool isItem)
        {
            GameObject obj = NetworkPrefabRegistry.GetGameObjectFromAssetBundle(Assembly.GetExecutingAssembly(), resource, objectName);
            NetworkPrefab prefab = this.RegisterCustomPrefab(obj, customPrefabId);
            if (prefab is null) { return (null, null); }
            if (isItem) { return (prefab, prefab.RegisterCustomItem()); }
            return (prefab, null);
        }

        public static NetworkPrefab FindCustomPrefab(string id, string modName, string modAuthor)
        {
            HashRegistryFile registryFile = NetworkPrefabRegistry.ServerRegistry;

            ModHashRegistry modRegistry = registryFile?.Mods.FirstOrDefault(m => m.ModId == $"{modName}.{modAuthor}");
            if (modRegistry == null || !modRegistry.ItemHashes.TryGetValue($"{id} ({modName})", out int hash)) { return null; }

            return NetworkPrefabRegistry.RegisteredCustomPrefabs.TryGetValue(hash, out var prefab) ? prefab : null;
        }

        public static Item FindCustomItem(string prefabId, string modName, string modAuthor)
        {
            NetworkPrefab networkPrefab = FindCustomPrefab(prefabId, modName, modAuthor);
            return networkPrefab == null ? null : Plat.Find<Item>(networkPrefab.Hash);
        }

        public static void RegisterGlyph(Glyph glyph)
        {
            Plat.RegisterGlyph(glyph);
        }

        private void NetworkPrefabRegistry_RegisterPrefabs()
        {
            List<string> prefabsToRegister = new List<string> {
                "Annealed Glass",
                "Copper Annealed Glass",
                "Iron Annealed Glass",
                "Gold Annealed Glass",
                "Silver Annealed Glass",
                "Mythril Annealed Glass",
                "Red Iron Annealed Glass",
                "White Gold Annealed Glass",
                "Carsi Annealed Glass",
                "Orchi Annealed Glass",
                "Evinon Steel Annealed Glass"
            };

            for (int i = 0; i < prefabsToRegister.Count; i++)
            {
                (glassNetworkPrefabs[i], glassItems[i]) = RegisterPrefab(Port.Workshop, prefabsToRegister[i], prefabsToRegister[i], true);
            }

            (glassSheetNetworkPrefab, glassSheetItem) = RegisterPrefab(Port.Workshop, "Glass Sheet", "Glass Sheet", true);
        }

        private void NetworkPrefabRegistry_OnItemsFinishedRegistering()
        {
            Port.Looks();

            for (int i = 0; i < glassNetworkPrefabs.Length; i++)
            {
                NetworkPrefab networkPrefab_annealedGlass = glassNetworkPrefabs[i];
                if (networkPrefab_annealedGlass != null && !Plat.Has<BreakOnImpact>(networkPrefab_annealedGlass.gameObject))
                {
                    NetworkEntity networkEntity_annealedGlass = networkPrefab_annealedGlass.Entity;

                    BreakOnImpact breakOnImpact = Plat.Add<BreakOnImpact>(networkPrefab_annealedGlass.gameObject);
                    Plat.SetUpNetworkEntityBehaviour(breakOnImpact, networkEntity_annealedGlass);
                    Plat.SetBreakVelocities(breakOnImpact, 36f, 9f);

                    PhysicalMaterialPart physicalMaterialPart = Plat.Add<PhysicalMaterialPart>(networkPrefab_annealedGlass.gameObject);
                    Plat.SetUpNetworkEntityBehaviour(physicalMaterialPart, networkEntity_annealedGlass);
                    Plat.SetPhysicalMaterialPart(physicalMaterialPart, glassPhysicalMaterials[i], PhysicalMaterialChannel.A, Plat.Renderers(networkPrefab_annealedGlass.gameObject));

                    PickupDecay pickupDecay = Plat.Add<PickupDecay>(networkPrefab_annealedGlass.gameObject);
                    Plat.SetUpNetworkEntityBehaviour(pickupDecay, networkEntity_annealedGlass);
                    Plat.SetDecaySettings(pickupDecay, Port.CraftedResource());

                    Plat.FindInterferees(Plat.Get<Pickup>(networkPrefab_annealedGlass.gameObject));
                }
            }

            NetworkPrefab networkPrefab_glassSheet = glassSheetNetworkPrefab;
            if (networkPrefab_glassSheet != null && !Plat.Has<BreakOnImpact>(networkPrefab_glassSheet.gameObject))
            {
                Glyph glyph = Plat.NewGlyph();
                Plat.SetHash(glyph, 61801);
                Texture2D texture = Plat.LoadAsset<Texture2D>(Port.Bundle(Port.Workshop), "Glyph_GlassSheet");
                Sprite sprite = Sprite.Create(
                    texture,
                    new Rect(new Vector2(0f, 0f), new Vector2(512f, 512f)),
                    new Vector2(0.5f, 0.5f),
                    100f
                );
                Plat.Keep(texture);
                Plat.Keep(sprite);
                Plat.Keep(glyph);
                Plat.SetSprite(glyph, sprite);
                Plat.SetGlyph(glassSheetItem, glyph);

                NetworkEntity networkEntity_glassSheet = networkPrefab_glassSheet.Entity;

                BreakOnImpact breakOnImpact = Plat.Add<BreakOnImpact>(networkPrefab_glassSheet.gameObject);
                Plat.SetUpNetworkEntityBehaviour(breakOnImpact, networkEntity_glassSheet);
                Plat.SetBreakVelocities(breakOnImpact, 100f, 25f);

                PhysicalMaterialPart physicalMaterialPart = Plat.Add<PhysicalMaterialPart>(networkPrefab_glassSheet.gameObject);
                Plat.SetUpNetworkEntityBehaviour(physicalMaterialPart, networkEntity_glassSheet);
                Plat.SetPhysicalMaterialPart(physicalMaterialPart, glassPhysicalMaterials[0], PhysicalMaterialChannel.A, Plat.Renderers(networkPrefab_glassSheet.gameObject));

                PickupDecay pickupDecay = Plat.Add<PickupDecay>(networkPrefab_glassSheet.gameObject);
                Plat.SetUpNetworkEntityBehaviour(pickupDecay, networkEntity_glassSheet);
                Plat.SetDecaySettings(pickupDecay, Port.CraftedResource());

                GenericCraftingComponent genericCraftingComponent = Plat.Add<GenericCraftingComponent>(networkPrefab_glassSheet.gameObject);
                Plat.SetUpNetworkEntityBehaviour(genericCraftingComponent, networkEntity_glassSheet);
                Plat.SetUpCrafting(genericCraftingComponent, physicalMaterialPart, Plat.Get<Pickup>(networkPrefab_glassSheet.gameObject), networkPrefab_glassSheet.gameObject.transform);

                Plat.FindInterferees(Plat.Get<Pickup>(networkPrefab_glassSheet.gameObject));
            }

            Port.Registered(glassNetworkPrefabs, glassSheetNetworkPrefab);

            if (glassRecipesSetUp || !Port.AllThere(glassItems, glassSheetItem))
            {
                Port.Report();
                return;
            }
            glassRecipesSetUp = true;

            glassItemSet = CustomRecipesAPI.Core.CreateItemSet("All Annealed Glass", glassItems.ToList());

            Material glassMaterial = Port.GlassMaterial();
            CustomRecipesAPI.Core.itemSetCustomMaterials[glassItemSet] = glassMaterial;

            float[] durations = { 3f, 3f, 3f, 3f, 3f, 3f, 4f, 6f, 7f, 3f, 8f };

            for (int i = 0; i < 11; i++)
            {
                Ingot ingot = CustomRecipesAPI.Core.CreateIngot(Plat.Describe(glassItems[i]) + " Ingot", durations[i], glassPhysicalMaterials[i]);
                CustomRecipesAPI.Core.AddItemComponent(glassItems[i], ingot);
            }

            InvokeEach(PreSetUpGlassRecipes, nameof(PreSetUpGlassRecipes));
            InvokeEach(SetUpGlassRecipes, nameof(SetUpGlassRecipes));
            InvokeEach(PostSetUpGlassRecipes, nameof(PostSetUpGlassRecipes));

            Port.Report();
        }

        private void SetupMaterial()
        {
            SmelterUpgrades smelterUpgrades_default = Plat.Need<SmelterUpgrades>(35404u);
            SmelterUpgrades smelterUpgrades_gem1 = Plat.Need<SmelterUpgrades>(23872u);
            SmelterUpgrades smelterUpgrades_gem2 = Plat.Need<SmelterUpgrades>(28650u);
            SmelterUpgrades smelterUpgrades_gem3 = Plat.Need<SmelterUpgrades>(33428u);

            LibMaterial glassLibMaterial = new LibMaterial("Glass", 61460);
            glassPhysicalMaterials[0] = glassLibMaterial.physicalMaterial;
            LibMaterial.NewMaterials.Add(glassLibMaterial);
            glassLibMaterial.Configure(new MaterialConfig { });
            Port.Base(glassLibMaterial);
            CustomRecipesAPI.Core.AddPhysicalMaterialToSmelterUpgrades(glassLibMaterial.physicalMaterial, smelterUpgrades_default, true);

            LibMaterial libMaterial_copperGlass = AddGlass(
                "Copper Glass",
                61461,
                new MaterialConfig { NailHealthMultiplier = 0.8f, MaxCraftingDamageMultiplier = 0.8f, WeightMultiplier = 0.85f },
                new Vector4(0.7f, 0.45f, 0.25f, 0.15f),
                true,
                0.75f,
                0.75f
            );
            glassPhysicalMaterials[1] = libMaterial_copperGlass.physicalMaterial;
            CustomRecipesAPI.Core.AddPhysicalMaterialToSmelterUpgrades(libMaterial_copperGlass.physicalMaterial, smelterUpgrades_default, true);

            LibMaterial libMaterial_ironGlass = AddGlass(
                "Iron Glass",
                61462,
                new MaterialConfig { MaxCraftingDamageMultiplier = 1f, NailHealthMultiplier = 1f, WeightMultiplier = 1f },
                new Vector4(0.475f, 0.45f, 0.45f, 0.15f),
                true,
                0.5f,
                0.5f
            );
            glassPhysicalMaterials[2] = libMaterial_ironGlass.physicalMaterial;
            CustomRecipesAPI.Core.AddPhysicalMaterialToSmelterUpgrades(libMaterial_ironGlass.physicalMaterial, smelterUpgrades_default, true);

            LibMaterial libMaterial_goldGlass = AddGlass(
                "Gold Glass",
                61463,
                new MaterialConfig { NailHealthMultiplier = 0.8f, MaxCraftingDamageMultiplier = 0.7f, WeightMultiplier = 3f },
                new Vector4(0.775f, 0.65f, 0.135f, 0.15f),
                true,
                0.5f,
                0f
            );
            glassPhysicalMaterials[3] = libMaterial_goldGlass.physicalMaterial;
            CustomRecipesAPI.Core.AddPhysicalMaterialToSmelterUpgrades(libMaterial_goldGlass.physicalMaterial, smelterUpgrades_default, true);

            LibMaterial libMaterial_silverGlass = AddGlass(
                "Silver Glass",
                61464,
                new MaterialConfig { NailHealthMultiplier = 3f, MaxCraftingDamageMultiplier = 0.85f, WeightMultiplier = 1.5f },
                new Vector4(0.55f, 0.65f, 0.85f, 0.15f),
                true,
                0.5f,
                0f
            );
            glassPhysicalMaterials[4] = libMaterial_silverGlass.physicalMaterial;
            CustomRecipesAPI.Core.AddPhysicalMaterialToSmelterUpgrades(libMaterial_silverGlass.physicalMaterial, smelterUpgrades_gem1, true);

            LibMaterial libMaterial_mythrilGlass = AddGlass(
                "Mythril Glass",
                61465,
                new MaterialConfig { NailHealthMultiplier = 4f, MaxCraftingDamageMultiplier = 1.4f, WeightMultiplier = 0.75f },
                new Vector4(0.2f, 0.4f, 0.55f, 0.15f),
                true,
                0.3f,
                0f
            );
            glassPhysicalMaterials[5] = libMaterial_mythrilGlass.physicalMaterial;
            CustomRecipesAPI.Core.AddPhysicalMaterialToSmelterUpgrades(libMaterial_mythrilGlass.physicalMaterial, smelterUpgrades_gem2, true);

            LibMaterial libMaterial_redIronGlass = AddGlass(
                "Red Iron Glass",
                61466,
                new MaterialConfig { NailHealthMultiplier = 1.5f, MaxCraftingDamageMultiplier = 0.9f, WeightMultiplier = 1.2f },
                new Vector4(0.625f, 0.225f, 0.225f, 0.15f),
                true,
                0.5f,
                0f
            );
            glassPhysicalMaterials[6] = libMaterial_redIronGlass.physicalMaterial;
            CustomRecipesAPI.Core.AddPhysicalMaterialToSmelterUpgrades(libMaterial_redIronGlass.physicalMaterial, smelterUpgrades_gem1, true);

            LibMaterial libMaterial_whiteGoldGlass = AddGlass(
                "White Gold Glass",
                61467,
                new MaterialConfig { NailHealthMultiplier = 1.5f, MaxCraftingDamageMultiplier = 0.65f, WeightMultiplier = 1.6f },
                new Vector4(0.9f, 0.85f, 0.625f, 0.15f),
                true,
                0.5f,
                0f
            );
            glassPhysicalMaterials[7] = libMaterial_whiteGoldGlass.physicalMaterial;
            CustomRecipesAPI.Core.AddPhysicalMaterialToSmelterUpgrades(libMaterial_whiteGoldGlass.physicalMaterial, smelterUpgrades_gem2, true);

            LibMaterial libMaterial_carsiGlass = AddGlass(
                "Carsi Glass",
                61468,
                new MaterialConfig { NailHealthMultiplier = 2.5f, MaxCraftingDamageMultiplier = 1f, WeightMultiplier = 1.25f },
                new Vector4(0.7f, 0.625f, 0.625f, 0.15f),
                true,
                0.3f,
                0f
            );
            glassPhysicalMaterials[8] = libMaterial_carsiGlass.physicalMaterial;
            CustomRecipesAPI.Core.AddPhysicalMaterialToSmelterUpgrades(libMaterial_carsiGlass.physicalMaterial, smelterUpgrades_gem2, true);

            LibMaterial libMaterial_orchiGlass = AddGlass(
                "Orchi Glass",
                61469,
                new MaterialConfig { NailHealthMultiplier = 1.25f, MaxCraftingDamageMultiplier = 1.5f, WeightMultiplier = 1.75f },
                new Vector4(0.45f, 0.65f, 0.225f, 0.15f),
                true,
                0.4f,
                0f
            );
            glassPhysicalMaterials[9] = libMaterial_orchiGlass.physicalMaterial;
            CustomRecipesAPI.Core.AddPhysicalMaterialToSmelterUpgrades(libMaterial_orchiGlass.physicalMaterial, smelterUpgrades_gem3, true);

            LibMaterial libMaterial_evinonSteelGlass = AddGlass(
                "Evinon Steel Glass",
                61470,
                new MaterialConfig { NailHealthMultiplier = 5f, MaxCraftingDamageMultiplier = 1.5f, WeightMultiplier = 3f },
                new Vector4(0.35f, 0.275f, 0.525f, 0.15f),
                true,
                0.2f,
                0f
            );
            glassPhysicalMaterials[10] = libMaterial_evinonSteelGlass.physicalMaterial;
            CustomRecipesAPI.Core.AddPhysicalMaterialToSmelterUpgrades(libMaterial_evinonSteelGlass.physicalMaterial, smelterUpgrades_gem3, true);

            Port.Looks();
        }

        private void SetUpBaseGlassRecipes()
        {
            SmelterUpgrades smelterUpgrades_default = Plat.Need<SmelterUpgrades>(35404u);
            SmelterUpgrades smelterUpgrades_gem1 = Plat.Need<SmelterUpgrades>(23872u);
            SmelterUpgrades smelterUpgrades_gem2 = Plat.Need<SmelterUpgrades>(28650u);
            SmelterUpgrades smelterUpgrades_gem3 = Plat.Need<SmelterUpgrades>(33428u);
            Item sandstoneStone = Plat.Need<Item>(19822u);

            CustomRecipesAPI.Core.itemsToAddToSmelter.Add(sandstoneStone);
            CustomRecipesAPI.Core.AddItemsToFilters();

            Glass("Glass Recipe", 61560, 3f, sandstoneStone, 1, null, glassItems[0], 1, smelterUpgrades_default);
            Glass("Copper Glass Recipe", 61561, 5f, sandstoneStone, 3, CustomRecipesAPI.Core.VanillaOreAndIngotIndexers.CopperIngot, glassItems[1], 3, smelterUpgrades_default);
            Glass("Iron Glass Recipe", 61562, 5f, sandstoneStone, 3, CustomRecipesAPI.Core.VanillaOreAndIngotIndexers.IronIngot, glassItems[2], 3, smelterUpgrades_default);
            Glass("Gold Glass Recipe", 61563, 5f, sandstoneStone, 3, CustomRecipesAPI.Core.VanillaOreAndIngotIndexers.GoldIngot, glassItems[3], 3, smelterUpgrades_default);
            Glass("Silver Glass Recipe", 61564, 5f, sandstoneStone, 3, CustomRecipesAPI.Core.VanillaOreAndIngotIndexers.SilverIngot, glassItems[4], 3, smelterUpgrades_gem1);
            Glass("Mythril Glass Recipe", 61565, 5f, sandstoneStone, 3, CustomRecipesAPI.Core.VanillaOreAndIngotIndexers.MythrilIngot, glassItems[5], 3, smelterUpgrades_gem2);
            Glass("Red Iron Glass Recipe", 61566, 7f, sandstoneStone, 3, CustomRecipesAPI.Core.VanillaOreAndIngotIndexers.RedIronIngot, glassItems[6], 3, smelterUpgrades_gem1);
            Glass("White Gold Glass Recipe", 61567, 7f, sandstoneStone, 3, CustomRecipesAPI.Core.VanillaOreAndIngotIndexers.WhiteGoldIngot, glassItems[7], 3, smelterUpgrades_gem2);
            Glass("Carsi Glass Recipe", 61568, 7f, sandstoneStone, 3, CustomRecipesAPI.Core.VanillaOreAndIngotIndexers.CarsiIngot, glassItems[8], 3, smelterUpgrades_gem2);
            Glass("Orchi Glass Recipe", 61569, 8f, sandstoneStone, 3, CustomRecipesAPI.Core.VanillaOreAndIngotIndexers.OrchiIngot, glassItems[9], 3, smelterUpgrades_gem3);
            Glass("Evinon Steel Glass Recipe", 61570, 10f, sandstoneStone, 3, CustomRecipesAPI.Core.VanillaOreAndIngotIndexers.EvinonSteelIngot, glassItems[10], 3, smelterUpgrades_gem3);

            MouldDefinition mouldDefinition = Port.GlassSheetMould();
            CustomRecipesAPI.Core.SetUpMould(glassSheetItem, mouldDefinition, true, false, false, null, null, glassItemSet);
        }

        private static void Glass(string name, int hash, float duration, Item sandstoneStone, int sandstoneCount, CustomRecipesAPI.Core.VanillaOreAndIngotIndexers? ingot, Item glass, int glassCount, SmelterUpgrades smelterUpgrades)
        {
            List<ItemCount> inputs = new List<ItemCount> { CustomRecipesAPI.Core.CreateItemCount(sandstoneStone, sandstoneCount) };
            if (ingot != null)
            {
                inputs.Add(CustomRecipesAPI.Core.CreateItemCount(CustomRecipesAPI.Core.VanillaOreAndIngotItems[(int)ingot.Value], 1));
            }

            CustomRecipesAPI.Core.SetUpSmeltingRecipeThroughCode(
                name,
                hash,
                duration,
                inputs.ToArray(),
                new ItemCount[] { CustomRecipesAPI.Core.CreateItemCount(glass, glassCount) },
                smelterUpgrades,
                true
            );
        }
    }
}
