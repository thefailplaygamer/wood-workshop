using System.Collections.Generic;

namespace WoodWorkshop.Core.World
{
    /// <summary>Something lying around: what it is, how much of it, and where.</summary>
    public sealed class Loose
    {
        /// <summary>Given by the host and never used twice, so a guest can say which one it means.</summary>
        public int Id;

        public ItemKey Key;
        public int Count = 1;

        public float X;
        public float Y;
        public float Z;

        /// <summary>How it lies, in degrees.</summary>
        public float Pitch;
        public float Yaw;
        public float Roll;
    }

    /// <summary>
    /// Everything that lies on the floor and belongs to nobody: logs after a tree came down, a
    /// delivery in the yard, what fell off a belt that ends nowhere. It is part of the firm. A
    /// log somebody left by the sawhorse is still there tomorrow, and it lies in the same place
    /// for everybody who is in the workshop.
    ///
    /// How a thing rolls is a matter for the world, on the host. Here only stands where it
    /// ended up.
    /// </summary>
    public sealed class Ground
    {
        /// <summary>
        /// The most things that may lie about. Past it the oldest is swept up: a belt that ends
        /// over the floor runs all night, and nobody is served by ten thousand billets.
        /// </summary>
        public const int Most = 240;

        /// <summary>How close two of the same have to lie to become one heap.</summary>
        public const float Heap = 0.7f;

        readonly List<Loose> _all = new List<Loose>();
        int _last;

        public IReadOnlyList<Loose> All => _all;
        public int Count => _all.Count;

        public Loose Find(int id)
        {
            for (int i = 0; i < _all.Count; i++)
                if (_all[i].Id == id) return _all[i];

            return null;
        }

        /// <summary>Puts something down as a thing of its own.</summary>
        public Loose Put(ItemKey key, int count, float x, float y, float z)
        {
            if (key.IsEmpty || count <= 0) return null;

            var thing = new Loose { Id = ++_last, Key = key, Count = count, X = x, Y = y, Z = z };
            _all.Add(thing);

            if (_all.Count > Most) _all.RemoveAt(0);
            return thing;
        }

        /// <summary>
        /// Lets something fall where the same may already lie, and then the heap only gets
        /// bigger. For everything a machine or a belt drops, which it does all day.
        /// </summary>
        public Loose Spill(ItemKey key, int count, float x, float y, float z)
        {
            if (key.IsEmpty || count <= 0) return null;

            for (int i = 0; i < _all.Count; i++)
            {
                var lies = _all[i];
                if (!lies.Key.Equals(key)) continue;

                float dx = lies.X - x, dz = lies.Z - z;
                if (dx * dx + dz * dz > Heap * Heap) continue;

                lies.Count += count;
                return lies;
            }

            return Put(key, count, x, y, z);
        }

        /// <summary>Takes some of it away. Returns how many really came.</summary>
        public int Take(int id, int count)
        {
            var thing = Find(id);
            if (thing == null || count <= 0) return 0;

            int took = count < thing.Count ? count : thing.Count;
            thing.Count -= took;
            if (thing.Count <= 0) _all.Remove(thing);

            return took;
        }

        public bool Remove(int id)
        {
            var thing = Find(id);
            return thing != null && _all.Remove(thing);
        }

        /// <summary>One that comes out of a save or off the wire, name and all.</summary>
        public void Adopt(Loose thing)
        {
            if (thing == null || thing.Key.IsEmpty || thing.Count <= 0) return;

            if (thing.Id <= 0) thing.Id = _last + 1;
            if (thing.Id > _last) _last = thing.Id;

            _all.Add(thing);
        }

        /// <summary>On a guest: whatever the host no longer has on its list is gone.</summary>
        public void Keep(HashSet<int> ids)
        {
            for (int i = _all.Count - 1; i >= 0; i--)
                if (!ids.Contains(_all[i].Id)) _all.RemoveAt(i);
        }

        public void Clear() => _all.Clear();
    }
}
