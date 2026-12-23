using UnityEngine;

namespace WoodWorkshop.Game
{
    /// <summary>
    /// Every sound in the game. A wav file in StreamingAssets/sounds wins, and where there is
    /// none the sound is written out sample by sample so the game is never silent.
    ///
    /// The written ones do not pretend to be recordings. They are noise and sine waves shaped
    /// by envelopes, enough to tell a chop from a snap from a coin until the real files land.
    /// </summary>
    public static class Sounds
    {
        const int Rate = 44100;

        /// <summary>Everything together. Zero is a silent workshop.</summary>
        public static float Volume = 0.55f;

        /// <summary>Axe, saw and chisel. The loud half.</summary>
        public static float ToolVolume = 1f;

        /// <summary>Lids, coins and the click when something is done. The quiet half.</summary>
        public static float SignalVolume = 1f;

        /// <summary>
        /// How loud this clip is allowed to be. Tools and signals are turned apart, because
        /// the saw is what drowns out a conversation and the till is not.
        /// </summary>
        public static float LevelOf(AudioClip clip)
        {
            if (clip == null) return 0f;

            string name = clip.name ?? "";

            // Steps and the air outside hang on the overall volume alone. They are neither a
            // tool somebody wants quieter nor a signal somebody wants louder.
            if (name.Contains("step") || name.Contains("ambient")) return Volume;

            bool signal = name.Contains("lid") || name.Contains("coin") || name.Contains("tap");
            return Volume * (signal ? SignalVolume : ToolVolume);
        }

        /// <summary>Every name a file may carry, which is also what the console lists.</summary>
        public static readonly string[] Names =
            { "chop", "clunk", "snap", "crash", "stroke", "chisel", "spin", "lid", "coin", "tap",
              "step", "stepfloor", "ambient", "ambientroom" };

        static AudioClip _chop, _snap, _crash, _stroke, _chisel, _spin, _coin, _tap, _clunk, _lid;
        static AudioClip _step, _stepFloor, _ambient, _ambientRoom;

        public static AudioClip Chop { get { if (_chop == null) _chop = Pick("chop", MakeChop); return _chop; } }
        public static AudioClip Snap { get { if (_snap == null) _snap = Pick("snap", MakeSnap); return _snap; } }
        public static AudioClip Crash { get { if (_crash == null) _crash = Pick("crash", MakeCrash); return _crash; } }
        public static AudioClip Stroke { get { if (_stroke == null) _stroke = Pick("stroke", MakeStroke); return _stroke; } }
        public static AudioClip Chisel { get { if (_chisel == null) _chisel = Pick("chisel", MakeChisel); return _chisel; } }
        public static AudioClip Spin { get { if (_spin == null) _spin = Pick("spin", MakeSpin); return _spin; } }
        public static AudioClip Coin { get { if (_coin == null) _coin = Pick("coin", MakeCoin); return _coin; } }
        public static AudioClip Tap { get { if (_tap == null) _tap = Pick("tap", MakeTap); return _tap; } }
        public static AudioClip Clunk { get { if (_clunk == null) _clunk = Pick("clunk", MakeClunk); return _clunk; } }
        /// <summary>A wooden lid. Two knocks, because one sounds like a door.</summary>
        public static AudioClip Lid { get { if (_lid == null) _lid = Pick("lid", MakeLid); return _lid; } }

        /// <summary>A boot in the grass.</summary>
        public static AudioClip Step { get { if (_step == null) _step = Pick("step", MakeStep); return _step; } }

        /// <summary>The same boot on the concrete of the hall, harder and shorter.</summary>
        public static AudioClip StepFloor
        {
            get { if (_stepFloor == null) _stepFloor = Pick("stepfloor", MakeStepFloor); return _stepFloor; }
        }

        /// <summary>The air out in the yard: wind in the wood, and now and then a bird.</summary>
        public static AudioClip Ambient
        {
            get { if (_ambient == null) _ambient = Pick("ambient", MakeAmbient); return _ambient; }
        }

        /// <summary>
        /// The same air heard from inside. There is no second recording for it: the hall tone is
        /// the yard tone with a wall in front of it, which Ambience does with a filter. A file
        /// named ambientroom still wins, for anyone who records the real room.
        /// </summary>
        public static AudioClip AmbientRoom
        {
            get
            {
                if (_ambientRoom == null)
                {
                    _ambientRoom = SoundFiles.Load("ambientroom") ?? Shipped("ambientroom") ?? Ambient;
                }
                return _ambientRoom;
            }
        }

        /// <summary>True while the hall tone is the yard tone, which is when it needs damping.</summary>
        public static bool RoomIsYard => AmbientRoom == Ambient;

        /// <summary>
        /// Where a sound comes from. A wav in StreamingAssets wins, so anybody can swap a sound
        /// without a build. Then comes the recording that ships inside the build, and last the
        /// one written out in code.
        /// </summary>
        public enum From { Written, Shipped, File }

        /// <summary>A recording that ships inside the build.</summary>
        static AudioClip Shipped(string name) => Resources.Load<AudioClip>("sounds/" + name);

        /// <summary>The file, else the shipped recording, else what the code can write.</summary>
        static AudioClip Pick(string name, System.Func<AudioClip> written)
        {
            var file = SoundFiles.Load(name);
            if (file != null) return file;

            var shipped = Shipped(name);
            return shipped != null ? shipped : written();
        }

        /// <summary>Which of the three a name falls back to. The console and the tests ask this.</summary>
        public static From Where(string name)
        {
            if (SoundFiles.Load(name) != null) return From.File;
            return Shipped(name) != null ? From.Shipped : From.Written;
        }

        /// <summary>Same number for the same name on every machine. Work and Tone share it.</summary>
        static int Hash(string text)
        {
            int hash = 7;
            for (int i = 0; i < (text ?? "").Length; i++) hash = hash * 31 + text[i];
            return hash < 0 ? -hash : hash;
        }

        /// <summary>
        /// The pitch a kind of machine runs at. One recording serves every machine, so without
        /// this a hall full of them would hum as a single voice. Heavier machines sit lower.
        /// </summary>
        public static float Tone(string kindId, int stage) =>
            0.95f - Mathf.Clamp(stage, 1, 10) * 0.012f + (Hash(kindId) % 9) * 0.02f;

        /// <summary>Forgets every clip, so a new file is picked up without a restart.</summary>
        public static void Reload()
        {
            _chop = _snap = _crash = _stroke = _chisel = _spin = _coin = _tap = _clunk = _lid = null;
            _step = _stepFloor = _ambient = _ambientRoom = null;
            Loops.Clear();
        }

        public static AudioClip ByName(string name)
        {
            switch (name)
            {
                case "chop": return Chop;
                case "clunk": return Clunk;
                case "snap": return Snap;
                case "crash": return Crash;
                case "stroke": return Stroke;
                case "chisel": return Chisel;
                case "spin": return Spin;
                case "lid": return Lid;
                case "coin": return Coin;
                case "tap": return Tap;
                case "step": return Step;
                case "stepfloor": return StepFloor;
                case "ambient": return Ambient;
                case "ambientroom": return AmbientRoom;
                default: return null;
            }
        }

        static AudioSource[] _pool;
        static int _next;

        /// <summary>
        /// Told about everything that is played for the whole room. The host passes it on, or
        /// a guest would work in silence.
        /// </summary>
        public static System.Action<AudioClip, Vector3, float, float> Heard;

        /// <summary>Something that happens in the workshop, for everybody in it.</summary>
        public static void Play(AudioClip clip, Vector3 at, float volume = 1f, float pitch = 1f)
        {
            Here(clip, at, volume, pitch);

            var heard = Heard;
            if (heard != null && clip != null) heard(clip, at, volume, pitch);
        }

        /// <summary>The same, on this computer only.</summary>
        public static void Here(AudioClip clip, Vector3 at, float volume = 1f, float pitch = 1f)
        {
            if (clip == null) return;

            var source = Free();
            if (source == null) return;

            source.transform.position = at;
            source.clip = clip;
            source.loop = false;
            source.volume = Mathf.Clamp01(volume * LevelOf(clip));
            source.pitch = pitch;
            source.Play();
        }

        /// <summary>A source the caller keeps and controls, for work that lasts.</summary>
        public static AudioSource Loop(AudioClip clip, Vector3 at, Transform parent)
        {
            if (clip == null) return null;

            Listen();
            var holder = new GameObject("Klang");
            holder.transform.SetParent(parent, true);
            holder.transform.position = at;

            var source = holder.AddComponent<AudioSource>();
            source.clip = clip;
            source.loop = true;
            source.volume = 0f;
            source.spatialBlend = 0.7f;
            source.minDistance = 1.5f;
            source.maxDistance = 22f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.Play();

            // Several machines share one recording. Starting them all at the same sample would
            // make two of them next to each other cancel instead of add.
            if (clip.length > 0.2f) source.time = Random.Range(0f, clip.length * 0.9f);

            return source;
        }

        static AudioSource Free()
        {
            Listen();
            if (_pool == null || _pool.Length == 0 || _pool[0] == null)
            {
                var holder = new GameObject("Klangquellen");
                _pool = new AudioSource[8];
                for (int i = 0; i < _pool.Length; i++)
                {
                    var one = new GameObject("Quelle " + (i + 1));
                    one.transform.SetParent(holder.transform, false);
                    var source = one.AddComponent<AudioSource>();
                    source.spatialBlend = 0.7f;
                    source.minDistance = 2f;
                    source.maxDistance = 30f;
                    source.rolloffMode = AudioRolloffMode.Linear;
                    source.playOnAwake = false;
                    _pool[i] = source;
                }
            }

            // Round robin. Cutting off the oldest sound is better than swallowing the new one.
            for (int i = 0; i < _pool.Length; i++)
            {
                var candidate = _pool[(_next + i) % _pool.Length];
                if (candidate != null && !candidate.isPlaying)
                {
                    _next = (_next + i + 1) % _pool.Length;
                    return candidate;
                }
            }

            var oldest = _pool[_next];
            _next = (_next + 1) % _pool.Length;
            return oldest;
        }

        /// <summary>A camera built from code has no ears until someone gives it some.</summary>
        static void Listen()
        {
            var cam = Camera.main;
            if (cam == null) return;
            if (cam.GetComponent<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();
        }

        // The writing part.

        static int _seed = 20261209;

        static float Hiss()
        {
            // Deterministic, so a sound is the same on every machine and in every test run.
            _seed = _seed * 1103515245 + 12345;
            return ((_seed >> 9) & 0xFFFF) / 32768f - 1f;
        }

        static float[] Buffer(float seconds) => new float[(int)(Rate * Mathf.Max(seconds, 0.01f))];

        static AudioClip Finish(string name, float[] data, float peak = 0.8f)
        {
            float high = 0.0001f;
            for (int i = 0; i < data.Length; i++)
            {
                float value = data[i] < 0f ? -data[i] : data[i];
                if (value > high) high = value;
            }

            float scale = peak / high;
            for (int i = 0; i < data.Length; i++) data[i] *= scale;

            var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>One pole, the cheapest way to turn white noise into something woody.</summary>
        static float Smooth(float carry, float sample, float hertz)
        {
            float a = 1f - Mathf.Exp(-2f * Mathf.PI * hertz / Rate);
            return carry + (sample - carry) * a;
        }

        /// <summary>
        /// Two poles, which is the cheapest filter that has a shape instead of a lid. One
        /// pole only ever dulls a noise, and dull noise is what a radio between two stations
        /// sounds like. A boot in the grass and wind in a crown both need a band.
        /// </summary>
        struct Band
        {
            float _low, _band;

            /// <summary>One sample through. Resonance from near zero, wide, to one, narrow.</summary>
            public float Run(float sample, float hertz, float resonance)
            {
                float f = 2f * Mathf.Sin(Mathf.PI * Mathf.Min(hertz, Rate * 0.45f) / Rate);
                float q = 1.4f - Mathf.Clamp(resonance, 0f, 1.35f);

                float high = sample - _low - q * _band;
                _band += f * high;
                _low += f * _band;

                return _band;
            }
        }

        static AudioClip MakeChop()
        {
            var data = Buffer(0.3f);
            float low = 0f, thump = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float t = (float)i / Rate;
                low = Smooth(low, Hiss(), 700f);
                thump = Smooth(thump, Mathf.Sin(2f * Mathf.PI * 95f * t), 400f);
                float envelope = Mathf.Exp(-22f * t);
                data[i] = (low * 1.2f + thump * 0.8f) * envelope;
            }
            return Finish("chop", data);
        }

        static AudioClip MakeSnap()
        {
            var data = Buffer(0.55f);
            float low = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float t = (float)i / Rate;
                low = Smooth(low, Hiss(), 2600f);
                float crack = Mathf.Exp(-38f * t) + 0.5f * Mathf.Exp(-30f * Mathf.Abs(t - 0.06f));
                float creak = Mathf.Sin(2f * Mathf.PI * (200f - 110f * t) * t) * Mathf.Exp(-7f * t);
                data[i] = low * crack + creak * 0.35f;
            }
            return Finish("snap", data);
        }

        static AudioClip MakeCrash()
        {
            var data = Buffer(1.5f);
            float low = 0f, rumble = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float t = (float)i / Rate;
                low = Smooth(low, Hiss(), 900f);
                rumble = Smooth(rumble, Hiss(), 120f);
                float swell = Mathf.Min(t / 0.12f, 1f) * Mathf.Exp(-2.2f * t);
                data[i] = (low * 0.7f + rumble * 1.6f) * swell;
            }
            return Finish("crash", data);
        }

        static AudioClip MakeStroke()
        {
            var data = Buffer(0.4f);
            float low = 0f, lower = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float t = (float)i / Rate;
                float sample = Hiss();
                low = Smooth(low, sample, 3200f);
                lower = Smooth(lower, sample, 420f);
                float envelope = Mathf.Sin(Mathf.PI * t / 0.4f);
                data[i] = (low - lower) * envelope;
            }
            return Finish("stroke", data, 0.7f);
        }

        /// <summary>
        /// A step in the grass: a short burst of noise with the edge taken off, and a thump
        /// under it that is the weight coming down.
        /// </summary>
        static AudioClip MakeStep()
        {
            var data = Buffer(0.32f);
            var rustle = new Band();
            float thud = 0f, grain = 1f;

            for (int i = 0; i < data.Length; i++)
            {
                float t = (float)i / Rate;

                // Grass is not one noise, it is a few hundred small ones that do not start
                // together. The grain opens and closes while the boot settles, and that
                // flicker is the whole difference between grass and radio static.
                grain = Smooth(grain, Hiss() > 0.3f ? 1f : 0.2f, 260f);

                // The band walks down while the foot rolls off, so the sound closes instead
                // of simply stopping.
                float straw = rustle.Run(Hiss(), 1800f - 2600f * t, 0.75f);

                // A slow attack. A step that starts at full loudness is a click.
                float press = Mathf.Exp(-21f * t) - Mathf.Exp(-130f * t);

                // Under it the weight, which is almost all of what a step is felt as.
                thud = Smooth(thud, Mathf.Sin(2f * Mathf.PI * 84f * t), 220f);

                data[i] = straw * grain * press * 2.1f + thud * Mathf.Exp(-30f * t) * 0.55f;
            }

            return Finish("step", data, 0.4f);
        }

        /// <summary>A step on the concrete floor: harder, shorter, and with a tail in the room.</summary>
        static AudioClip MakeStepFloor()
        {
            var data = Buffer(0.3f);
            var knock = new Band();
            var room = new Band();
            float tail = 0f;

            for (int i = 0; i < data.Length; i++)
            {
                float t = (float)i / Rate;
                float sample = Hiss();

                // The boot itself: short, hard, and ringing a little above a thousand hertz,
                // which is where a leather sole on a concrete floor sits.
                float hit = knock.Run(sample, 1150f, 0.6f)
                            * (Mathf.Exp(-55f * t) - Mathf.Exp(-900f * t));

                // What the hall gives back. Quiet, much longer, and darker than the knock,
                // because the room swallows the top of everything.
                tail = Smooth(tail, room.Run(sample, 380f, 0.5f), 900f);

                data[i] = hit * 2.4f + tail * Mathf.Exp(-11f * t) * 0.22f;
            }

            return Finish("stepfloor", data, 0.4f);
        }

        /// <summary>
        /// The yard, as a loop of sixteen seconds: wind that swells and dies away, and three birds
        /// that are not in the same place. Written quiet on purpose. Nobody should notice it,
        /// everybody notices when it is gone.
        /// </summary>
        static AudioClip MakeAmbient()
        {
            const float seconds = 16f;
            var data = Buffer(seconds);
            var crowns = new Band();
            float body = 0f, deep = 0f, swell = 0.5f;

            for (int i = 0; i < data.Length; i++)
            {
                float t = (float)i / Rate;
                float turn = 2f * Mathf.PI * t / seconds;

                // Five swells, every one of them a whole number of times in the loop, so the
                // seam cannot be heard and no two of them line up for long. Two sines sound
                // like a fan; five sound like weather.
                float gust = 0.40f + 0.20f * Mathf.Sin(turn)
                                   + 0.15f * Mathf.Sin(2f * turn + 0.7f)
                                   + 0.11f * Mathf.Sin(3f * turn + 2.3f)
                                   + 0.08f * Mathf.Sin(5f * turn + 1.1f)
                                   + 0.06f * Mathf.Sin(7f * turn + 4.0f);

                swell = Smooth(swell, gust < 0f ? 0f : gust, 1.2f);

                float sample = Hiss();

                // Wind has next to nothing above a few hundred hertz. Two lids in a row, or
                // it stays a hiss out of a loudspeaker and not air over a yard.
                body = Smooth(body, sample, 210f);
                deep = Smooth(deep, body, 60f);

                // The crowns. Outside only, loud only in a gust, and the band opens with the
                // gust because leaves get brighter the harder it blows.
                float leaves = crowns.Run(sample, 800f + 2000f * swell, 1.15f) * swell * swell * 0.26f;

                data[i] = (deep * 2.6f + body * 0.5f) * swell + leaves;
            }

            // Three birds, far apart in the loop, and none of them on the beat of a gust.
            Call(data, 2.4f, 3100f);
            Call(data, 7.1f, 2550f);
            Call(data, 12.6f, 3400f);

            // The seam. A tenth of a second of the start mixed over the end, so the loop has
            // no click in it.
            int blend = Rate / 10;
            for (int i = 0; i < blend; i++)
            {
                float k = (float)i / blend;
                int at = data.Length - blend + i;
                data[at] = data[at] * (1f - k) + data[i] * k;
            }

            return Finish("ambient", data, 0.42f);
        }

        /// <summary>
        /// One bird, two syllables, each of them falling. A call that only wobbles sounds
        /// like a doorbell. What makes it a bird is that the pitch runs downhill while the
        /// note fades, and that the second syllable sits lower than the first.
        /// </summary>
        static void Call(float[] data, float when, float top)
        {
            for (int part = 0; part < 2; part++)
            {
                int from = (int)((when + part * 0.19f) * Rate);
                int length = (int)(0.1f * Rate);
                float phase = 0f;

                for (int i = 0; i < length && from + i < data.Length; i++)
                {
                    float k = (float)i / length;

                    float hertz = (top - part * 260f) * (1f - 0.3f * k)
                                  * (1f + 0.015f * Mathf.Sin(2f * Mathf.PI * 70f * k));

                    // The phase is carried along instead of worked out from the time, or
                    // every change of pitch would put a step in the wave.
                    phase += 2f * Mathf.PI * hertz / Rate;

                    float envelope = Mathf.Sin(Mathf.PI * k);
                    envelope *= envelope;

                    data[from + i] += (Mathf.Sin(phase) + 0.22f * Mathf.Sin(phase * 2f))
                                      * envelope * 0.13f;
                }
            }
        }

        static AudioClip MakeChisel()
        {
            // One second that loops, with a slow wobble so the loop point does not stick out.
            var data = Buffer(1f);
            float low = 0f, lower = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float t = (float)i / Rate;
                float sample = Hiss();
                low = Smooth(low, sample, 2400f);
                lower = Smooth(lower, sample, 500f);
                float wobble = 0.82f + 0.18f * Mathf.Sin(2f * Mathf.PI * 3f * t);
                data[i] = (low - lower) * wobble;
            }

            // Fade the seam so the loop does not click.
            int fade = Rate / 200;
            for (int i = 0; i < fade; i++)
            {
                float k = (float)i / fade;
                data[i] *= k;
                data[data.Length - 1 - i] *= k;
            }
            return Finish("chisel", data, 0.6f);
        }

        /// <summary>
        /// The sound one machine makes while it runs. Every kind gets its own out of its name
        /// and its stage, so a saw is not a sander and two saws are not the same saw. A loop
        /// that seams cleanly, because it plays for as long as the machine runs.
        /// </summary>
        public static AudioClip Work(string kindId, int stage)
        {
            if (string.IsNullOrEmpty(kindId)) kindId = "machine";

            AudioClip found;
            if (Loops.TryGetValue(kindId, out found) && found != null) return found;

            // A file beats anything written here, as everywhere else. After that the recording
            // that ships with the game, either one for this kind alone or the one every machine
            // shares. MachineThing pitches them apart so a hall does not hum as one voice.
            var file = SoundFiles.Load("work_" + kindId);
            if (file != null) { Loops[kindId] = file; return file; }

            var shipped = Shipped("work_" + kindId) ?? Shipped("work");
            if (shipped != null) { Loops[kindId] = shipped; return shipped; }

            int hash = Hash(kindId);

            // One and a fifth seconds, long enough not to sound like a buzzer.
            var data = Buffer(1.2f);

            // The motor sits lower the heavier the machine.
            float motor = 52f + (hash % 17) * 1.6f + (10 - Mathf.Clamp(stage, 1, 10)) * 3.4f;

            // What the work itself sounds like: teeth on a saw, grit on a sander, a slow
            // press on everything after that.
            bool teeth = stage <= 4;
            bool grit = stage > 4 && stage <= 7;

            float bite = teeth ? motor * (6f + hash % 3) : motor * 2f;
            float beat = grit ? 0f : 1.6f + (hash % 5) * 0.4f;

            float low = 0f;
            float high = 0f;

            for (int i = 0; i < data.Length; i++)
            {
                float t = (float)i / Rate;

                low = Smooth(low, Hiss(), grit ? 2600f : 900f);
                high = Smooth(high, Hiss(), 60f);

                float hum = Mathf.Sin(2f * Mathf.PI * motor * t) * 0.6f +
                            Mathf.Sin(2f * Mathf.PI * motor * 2f * t) * 0.22f;

                float work = teeth
                             ? Mathf.Sin(2f * Mathf.PI * bite * t) * 0.3f
                             : grit ? low * 0.8f : Mathf.Sin(2f * Mathf.PI * bite * t) * 0.12f;

                // The beat of a press, or nothing at all for something that just runs.
                float pulse = beat > 0f
                              ? 0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * beat * t)
                              : 1f;

                data[i] = (hum + work + (low - high) * 0.25f) * pulse;
            }

            Seam(data);

            var clip = Finish("work_" + kindId, data, 0.45f);
            Loops[kindId] = clip;

            return clip;
        }

        static readonly System.Collections.Generic.Dictionary<string, AudioClip> Loops =
            new System.Collections.Generic.Dictionary<string, AudioClip>();

        /// <summary>Fades both ends into each other, so a loop does not click once a second.</summary>
        static void Seam(float[] data)
        {
            int fade = Rate / 60;
            if (fade * 2 >= data.Length) return;

            for (int i = 0; i < fade; i++)
            {
                float k = (float)i / fade;
                data[i] = data[i] * k + data[data.Length - 1 - i] * (1f - k);
            }
        }

        static AudioClip MakeSpin()
        {
            var data = Buffer(0.9f);
            float low = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float t = (float)i / Rate;
                low = Smooth(low, Hiss(), 1200f);
                float hertz = 90f + 180f * Mathf.Min(t / 0.5f, 1f);
                float motor = Mathf.Sin(2f * Mathf.PI * hertz * t);
                float envelope = Mathf.Min(t / 0.08f, 1f) * Mathf.Exp(-1.6f * t);
                data[i] = (motor * 0.8f + low * 0.5f) * envelope;
            }
            return Finish("spin", data, 0.5f);
        }

        static AudioClip MakeCoin()
        {
            var data = Buffer(0.45f);
            for (int i = 0; i < data.Length; i++)
            {
                float t = (float)i / Rate;
                float first = Mathf.Sin(2f * Mathf.PI * 1180f * t) * Mathf.Exp(-9f * t);
                float second = Mathf.Sin(2f * Mathf.PI * 1760f * t) * Mathf.Exp(-13f * t);
                float late = t > 0.08f
                    ? Mathf.Sin(2f * Mathf.PI * 2360f * (t - 0.08f)) * Mathf.Exp(-16f * (t - 0.08f))
                    : 0f;
                data[i] = first * 0.6f + second * 0.4f + late * 0.35f;
            }
            return Finish("coin", data, 0.55f);
        }

        static AudioClip MakeTap()
        {
            var data = Buffer(0.14f);
            float low = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float t = (float)i / Rate;
                low = Smooth(low, Hiss(), 1100f);
                data[i] = low * Mathf.Exp(-48f * t);
            }
            return Finish("tap", data, 0.6f);
        }

        /// <summary>
        /// A box lid: a hollow knock with a little rattle, two of them close together. The flat
        /// click it used to be sounded like a mouse button, not like wood.
        /// </summary>
        static AudioClip MakeLid()
        {
            var data = Buffer(0.4f);
            float low = 0f, body = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float t = (float)i / Rate;
                float sample = Hiss();
                low = Smooth(low, sample, 1500f);
                body = Smooth(body, sample, 320f);

                // Second knock, the lid settling back onto the rim.
                float first = Mathf.Exp(-30f * t);
                float second = t > 0.09f ? 0.6f * Mathf.Exp(-34f * (t - 0.09f)) : 0f;
                float hollow = Mathf.Sin(2f * Mathf.PI * 165f * t) * Mathf.Exp(-16f * t);

                data[i] = (low * 0.35f + body * 1.1f) * (first + second) + hollow * 0.5f;
            }
            return Finish("lid", data, 0.6f);
        }

        static AudioClip MakeClunk()
        {
            var data = Buffer(0.3f);
            float low = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float t = (float)i / Rate;
                low = Smooth(low, Hiss(), 260f);
                float body = Mathf.Sin(2f * Mathf.PI * 72f * t);
                data[i] = (low * 1.4f + body * 0.6f) * Mathf.Exp(-15f * t);
            }
            return Finish("clunk", data, 0.65f);
        }
    }
}
