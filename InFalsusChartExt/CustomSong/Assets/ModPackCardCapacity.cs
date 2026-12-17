using System;
using System.Collections.Generic;
using UnityEngine;
#if BEPINEX
using ifapp.Game;
using ifapp.Game.Scenes;
#else
using Il2Cppifapp.Game;
using Il2Cppifapp.Game.Scenes;
#endif
using UObject = UnityEngine.Object;

namespace InFalsusChartExt
{
    /// <summary>Prepares native scene-owned cards before _Yn consumes its serialized staging list.</summary>
    internal static class ModPackCardCapacity
    {
        private sealed class Owner
        {
            internal PackSelectScrollContainer Container;
            internal SceneKey Scene;
            internal GameObject Template;
            internal GameObject Staging;
            internal Transform Parent;
        }
        private static readonly Dictionary<int, Owner> Owners = new();
        private static int _messages;

        internal static void Prepare(PackSelectScrollContainer container, int required)
        {
            if (container == null || required <= 0) return;
            Prune();
            var initial = container.initialPooledPacks;
            var free = container.IfceRef0031;
            var active = container.IfceRef0032;
            if (initial == null || free == null || active == null)
                throw new InvalidOperationException("曲包卡片池尚未构造");

            var identities = new HashSet<IntPtr>();
            PackVisualMemberSmall first = null;
            void Add(PackVisualMemberSmall card)
            {
                if (card == null) throw new InvalidOperationException("曲包卡片池含失效对象");
                if (!identities.Add(card.Pointer)) throw new InvalidOperationException("曲包卡片池存在重复归属");
                if (first == null) first = card;
            }
            for (int i = 0; i < initial.Count; i++) Add(initial[i]);
            var available = free.ToArray();
            for (int i = 0; i < available.Length; i++) Add(available[i]);
            for (int i = 0; i < active.Count; i++) Add(active[i]);

            int id = container.GetInstanceID();
            SceneKey scene = container.gameObject.scene.IdentityKey();
            if (Owners.TryGetValue(id, out var owner) &&
                (owner.Container.Pointer != container.Pointer || owner.Scene != scene))
            {
                Drop(owner); Owners.Remove(id); owner = null;
            }
            if (owner == null)
            {
                // Cache an uninitialized hierarchy before the original empties its initial list.
                // This one dormant template supports subsequent growth without copying live visual state.
                if (initial.Count == 0)
                {
                    if (identities.Count >= required) return;
                    throw new InvalidOperationException("缺少本场景初始化前的卡片模板");
                }
                owner = new Owner { Container = container, Scene = scene, Parent = first.transform.parent };
                try
                {
                    owner.Staging = new GameObject("Ifce.PackCard.Staging");
                    owner.Staging.SetActive(false);
                    owner.Staging.transform.SetParent(owner.Parent, false);
                    owner.Template = Clone(first.gameObject, owner.Staging.transform, "Ifce.PackCard.Template");
                    Owners.Add(id, owner);
                }
                catch { Drop(owner); throw; }
            }
            int extra = Math.Max(0, required - identities.Count);
            if (extra == 0) return;
            var staged = new List<PackVisualMemberSmall>(extra);
            int attached = 0;
            try
            {
                for (int i = 0; i < extra; i++)
                {
                    GameObject obj = Clone(owner.Template, owner.Parent, "Ifce.PackCard");
                    var card = obj.GetComponent<PackVisualMemberSmall>();
                    if (card == null)
                    {
                        UObject.Destroy(obj);
                        throw new InvalidOperationException("曲包卡片模板缺少原生组件");
                    }
                    staged.Add(card);
                }
                // _Yn performs its complete _AC/input/OnPressed setup and pushes these cards.
                // It then clears initial, and _aN consumes one normal card per data row.
                foreach (var card in staged) { initial.Add(card); attached++; }
            }
            catch
            {
                for (int i = 0; i < attached; i++) initial.Remove(staged[i]);
                foreach (var card in staged) if (card != null) UObject.Destroy(card.gameObject);
                throw;
            }
            // Ownership is transferred to the native container/scene. No Mod delegates are installed
            // on these cards. Keeping them alive on Mod unload prevents dangling active/native lists.
            if (_messages++ < 12)
                ChartExtMod.Log.Msg("[ChartExt] Pack card capacity prepared scene=" + scene + " owner=" + id +
                    " required=" + required + " existing=" + identities.Count + " added=" + extra);
        }

        private static GameObject Clone(GameObject template, Transform parent, string name)
        {
            GameObject obj = UObject.Instantiate(template, parent, false);
            if (obj == null) throw new InvalidOperationException("曲包卡片克隆失败");
            try { obj.name = name; obj.SetActive(false); return obj; }
            catch { UObject.Destroy(obj); throw; }
        }

        internal static void Prune()
        {
            if (Owners.Count == 0) return;
            List<int> stale = null;
            foreach (var entry in Owners)
            {
                var owner = entry.Value;
                if (owner.Container != null && owner.Container.gameObject.scene.isLoaded &&
                    owner.Container.gameObject.scene.IdentityKey() == owner.Scene) continue;
                (stale ??= new List<int>()).Add(entry.Key);
            }
            if (stale == null) return;
            foreach (int id in stale) { Drop(Owners[id]); Owners.Remove(id); }
        }

        internal static void Shutdown()
        {
            foreach (var owner in Owners.Values) Drop(owner);
            Owners.Clear();
        }

        private static void Drop(Owner owner)
        {
            // Only the unregistered template belongs to this service. Native cards die with their scene.
            try { if (owner.Template != null) UObject.Destroy(owner.Template); }
            catch (Exception error) { ChartExtMod.Log.Warning("[ChartExt] Pack card template release failed: " + error.Message); }
            try { if (owner.Staging != null) UObject.Destroy(owner.Staging); }
            catch (Exception error) { ChartExtMod.Log.Warning("[ChartExt] Pack card parent release failed: " + error.Message); }
            owner.Template = null; owner.Staging = null; owner.Parent = null; owner.Container = null;
        }
    }
}
