using System.Collections.Generic;
using UnityEngine;

namespace WoodWorkshop.Game
{
    /// <summary>
    /// Something a guest can name over the wire. Positions are not enough: a guest says "the
    /// sawhorse", the host looks up its own sawhorse, and nobody has to trust a coordinate.
    /// </summary>
    public interface INetThing
    {
        string NetId { get; }
    }

    /// <summary>
    /// Something whose use is a window on your own screen. A guest opens it here and moves
    /// things by asking, instead of sending a key press that would open it at the host.
    /// </summary>
    public interface ILocalWindow
    {
        /// <summary>Shuts the window again, whoever asks: the key, Escape or a test.</summary>
        void Close();
    }

    /// <summary>
    /// Every named thing in the workshop. Built when first asked and again whenever a name is
    /// missing, so a tree that grew back is found without anybody keeping a list up to date.
    /// </summary>
    public static class NetThings
    {
        static readonly Dictionary<string, IInteractable> _byId = new Dictionary<string, IInteractable>();
        static int _known;

        public static void Forget()
        {
            _byId.Clear();
            _known = 0;
        }

        public static IInteractable Find(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;

            IInteractable found;

            // A machine is called by its place in the list, and that changes when one goes.
            if (_byId.TryGetValue(id, out found) && !Gone(found) && IdOf(found) == id) return found;

            Sweep();
            return _byId.TryGetValue(id, out found) && !Gone(found) ? found : null;
        }

        public static string IdOf(IInteractable thing)
        {
            var named = thing as INetThing;
            return named != null ? named.NetId : null;
        }

        static bool Gone(IInteractable thing)
        {
            var behaviour = thing as MonoBehaviour;
            return behaviour == null || behaviour == null as Object;
        }

        static void Sweep()
        {
            _byId.Clear();

            var all = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                var named = all[i] as INetThing;
                var usable = all[i] as IInteractable;
                if (named == null || usable == null) continue;

                string id = named.NetId;
                if (!string.IsNullOrEmpty(id)) _byId[id] = usable;
            }

            _known = _byId.Count;
        }

        public static int Count => _known;
    }
}
