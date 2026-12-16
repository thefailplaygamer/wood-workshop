using UnityEngine;

namespace WoodWorkshop.Game
{
    /// <summary>
    /// The room tone. Two loops, one for the yard and one for inside the hall, crossfaded by
    /// where the ear is. Quiet enough that nobody can name it while it runs, which is the
    /// point: a workshop with no air in it sounds broken.
    /// </summary>
    public sealed class Ambience : MonoBehaviour
    {
        /// <summary>How loud the air gets at most, before the volume setting.</summary>
        public float Outside = 0.30f;
        public float Inside = 0.20f;

        AudioSource _yard;
        AudioSource _room;
        float _in;

        void Start()
        {
            _yard = Source("Hofton", Sounds.Ambient);
            _room = Source("Hallenton", Sounds.AmbientRoom);

            // Inside, the same air is heard through a wall. A wall takes the top off a sound
            // and leaves the body, which is one low pass and nothing else.
            if (Sounds.RoomIsYard) Damp(_room, 620f);
        }

        /// <summary>A wall in front of a sound, as far as a loudspeaker can tell.</summary>
        static void Damp(AudioSource source, float hertz)
        {
            if (source == null) return;

            var wall = source.gameObject.AddComponent<AudioLowPassFilter>();
            wall.cutoffFrequency = hertz;
            wall.lowpassResonanceQ = 1f;
        }

        AudioSource Source(string name, AudioClip clip)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);

            var source = go.AddComponent<AudioSource>();
            source.clip = clip;
            source.loop = true;

            // Flat, not placed: the air is everywhere, it does not come from a corner.
            source.spatialBlend = 0f;
            source.volume = 0f;
            source.playOnAwake = false;

            // Two loops of the same length would beat against each other, so one starts in
            // the middle of its own.
            source.Play();
            if (clip != null) source.time = name == "Hallenton" ? clip.length * 0.5f : 0f;
            return source;
        }

        void Update()
        {
            if (_yard == null || _room == null) return;

            var ear = Camera.main;
            bool inside = ear != null && In(ear.transform.position);

            _in = Mathf.MoveTowards(_in, inside ? 1f : 0f, Time.deltaTime * 1.4f);

            float level = Sounds.LevelOf(Sounds.Ambient);
            _yard.volume = (1f - _in) * Outside * level;
            _room.volume = _in * Inside * level;
        }

        /// <summary>Inside the hall, where the wind is something you hear through a wall.</summary>
        static bool In(Vector3 at)
        {
            float half = WorldBuilder.HallHalf + 0.2f;
            return at.y < WorldBuilder.WallHeight + 0.4f &&
                   at.x > -half && at.x < half && at.z > -half && at.z < half;
        }
    }
}
