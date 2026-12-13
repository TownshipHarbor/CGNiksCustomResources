using System;
using System.Collections.Generic;
using Alta;
using Alta.Crafting;
using Alta.Inventory;
using Alta.Networking;
using Alta.Pages;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CGNiksCustomResources
{
    internal static class Plat
    {
        internal static T Find<T>(uint hash) where T : HashedGeneralValue<T>
        {
            HashedGeneralValue<T>.CheckItems();
            Il2CppSystem.Collections.Generic.Dictionary<uint, T> items = HashedGeneralValue<T>.items;
            return items != null && items.ContainsKey(hash) ? items[hash] : null;
        }

        internal static T Need<T>(uint hash) where T : HashedGeneralValue<T>
        {
            T value = Find<T>(hash);
            if (value == null)
                throw new InvalidOperationException("the game has no " + typeof(T).Name + " " + hash);
            return value;
        }

        internal static T Named<T>(string name) where T : Object
        {
            foreach (Object o in Resources.FindObjectsOfTypeAll(Il2CppType.Of<T>()))
            {
                if (o != null && o.name == name)
                    return o.TryCast<T>();
            }
            return null;
        }

        internal static T LoadAsset<T>(AssetBundle bundle, string name) where T : Object
        {
            Object o = bundle.LoadAsset(name, Il2CppType.Of<T>());
            return o == null ? null : o.TryCast<T>();
        }

        internal static T Add<T>(GameObject go) where T : Component
        {
            Component c = go.AddComponent(Il2CppType.Of<T>());
            return c == null ? null : c.TryCast<T>();
        }

        internal static T Get<T>(GameObject go) where T : Component
        {
            Component c = go.GetComponent(Il2CppType.Of<T>());
            return c == null ? null : c.TryCast<T>();
        }

        internal static bool Has<T>(GameObject go) where T : Component => Get<T>(go) != null;

        internal static void SetUpNetworkEntityBehaviour(NetworkEntityBehaviour networkEntityBehaviour, NetworkEntity networkEntity)
        {
            networkEntityBehaviour.entity = networkEntity;
            Il2CppReferenceArray<MonoBehaviour> old = networkEntity.networkEntityBehaviours;
            int n = old == null ? 0 : old.Length;
            Il2CppReferenceArray<MonoBehaviour> behaviours = Refs<MonoBehaviour>(n + 1);
            for (int i = 0; i < n; i++)
                behaviours[i] = old[i];
            behaviours[n] = networkEntityBehaviour;
            networkEntity.networkEntityBehaviours = behaviours;
        }

        internal static List<string> Behaviours(NetworkEntity networkEntity)
        {
            List<string> names = new List<string>();
            Il2CppReferenceArray<MonoBehaviour> behaviours = networkEntity.networkEntityBehaviours;
            if (behaviours != null)
            {
                for (int i = 0; i < behaviours.Length; i++)
                    names.Add(behaviours[i] == null ? "null" : behaviours[i].GetIl2CppType().Name);
            }
            return names;
        }

        internal static void SetBreakVelocities(BreakOnImpact breakOnImpact, float breakVelocitySquared, float hitVelocitySquared)
        {
            breakOnImpact.breakVelocitySquared = breakVelocitySquared;
            breakOnImpact.hitVelocitySquared = hitVelocitySquared;
        }

        static Il2CppReferenceArray<T> Refs<T>(int n) where T : Il2CppSystem.Object
        {
            Il2CppSystem.Array made = Il2CppSystem.Array.CreateInstance(Il2CppType.Of<T>(), n);
            if (made == null)
                throw new InvalidOperationException("could not make an array of " + n + " " + typeof(T).Name);
            return new Il2CppReferenceArray<T>(made.Pointer);
        }

        internal static Il2CppReferenceArray<Renderer> Renderers(GameObject go)
        {
            Il2CppArrayBase<Component> found = go.GetComponentsInChildren(Il2CppType.Of<Renderer>());
            int n = found == null ? 0 : found.Length;
            Il2CppReferenceArray<Renderer> renderers = Refs<Renderer>(n);
            for (int i = 0; i < n; i++)
                renderers[i] = found[i].TryCast<Renderer>();
            return renderers;
        }

        internal static void SetPhysicalMaterialPart(PhysicalMaterialPart part, PhysicalMaterial physicalMaterial, PhysicalMaterialChannel channel, Il2CppReferenceArray<Renderer> renderers)
        {
            part.physicalMaterial = physicalMaterial;
            part.materialChannel = channel;
            part.renderers = renderers;
        }

        internal static void SetDecaySettings(PickupDecay pickupDecay, PickupDecaySettings settings)
        {
            pickupDecay.settings = settings;
        }

        internal static void SetUpCrafting(GenericCraftingComponent component, PhysicalMaterialPart part, Pickup pickup, Transform transform)
        {
            component.part = part;
            component.pickup = pickup;
            component.CalculateCentrePointOffset();
            component.cachedTransform = transform;
        }

        internal static void FindInterferees(Pickup pickup)
        {
            pickup.GetInterferees();
        }

        internal static Glyph NewGlyph()
        {
            ScriptableObject made = ScriptableObject.CreateInstance(Il2CppType.Of<Glyph>());
            return made == null ? null : made.TryCast<Glyph>();
        }

        internal static void SetHash(Glyph glyph, int hash)
        {
            glyph.hash = hash;
        }

        internal static void SetSprite(Glyph glyph, Sprite sprite)
        {
            glyph.sprite = sprite;
        }

        internal static void SetGlyph(Item item, Glyph glyph)
        {
            item.glyph = glyph;
        }

        internal static void RegisterGlyph(Glyph glyph)
        {
            HashedGeneralValue<Glyph>.CheckItems();
            HashedGeneralValue<Glyph>.items.Add(glyph.Hash, glyph);
        }

        internal static Material Clone(Material material)
        {
            Object made = Object.Instantiate((Object)material);
            return made == null ? null : made.TryCast<Material>();
        }

        internal static void Keep(Object o)
        {
            if (o != null)
                o.hideFlags |= HideFlags.DontUnloadUnusedAsset;
        }

        internal static string Describe(Object o) => o == null ? "null" : o.ToString();

        internal static uint PrefabHash(NetworkEntityBehaviour behaviour)
        {
            NetworkEntity entity = behaviour == null ? null : behaviour.Entity;
            NetworkPrefab prefab = entity == null ? null : entity.Prefab;
            return prefab == null ? 0u : prefab.Hash;
        }

        internal static Mesh MouldGraphic(MouldDefinition definition) => definition.Graphic;

        internal static void SetMouldGraphic(MouldDefinition definition, Mesh mesh)
        {
            definition.graphic = mesh;
        }

        static Mesh cube;

        internal static Mesh BuiltinCube()
        {
            if (cube != null)
                return cube;
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            MeshFilter filter = Get<MeshFilter>(go);
            cube = filter == null ? null : filter.sharedMesh;
            Object.Destroy(go);
            return cube;
        }

        internal static int FillEmptyMeshes(GameObject root, Mesh mesh)
        {
            int filled = 0;
            foreach (Component c in root.GetComponentsInChildren(Il2CppType.Of<MeshFilter>(), true))
            {
                MeshFilter f = c.TryCast<MeshFilter>();
                if (f != null && f.sharedMesh == null)
                {
                    f.sharedMesh = mesh;
                    filled++;
                }
            }
            foreach (Component c in root.GetComponentsInChildren(Il2CppType.Of<MeshCollider>(), true))
            {
                MeshCollider m = c.TryCast<MeshCollider>();
                if (m != null && m.sharedMesh == null)
                {
                    m.sharedMesh = mesh;
                    filled++;
                }
            }
            return filled;
        }

        internal static string RendererLook(GameObject root)
        {
            Component c = root.GetComponentInChildren(Il2CppType.Of<Renderer>(), true);
            Renderer r = c == null ? null : c.TryCast<Renderer>();
            Material m = r == null ? null : r.sharedMaterial;
            if (m == null)
                return "no material";
            return m.name + " shader " + (m.shader == null ? "none" : m.shader.name) + (m.HasProperty("_Color") ? " colour " + m.GetColor("_Color") : "");
        }
    }
}
