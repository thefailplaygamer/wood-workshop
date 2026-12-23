using System.Collections.Generic;

namespace WoodWorkshop.Net
{
    /// <summary>
    /// The workshop as the host sees it. Everything a guest asks for goes through here, and the
    /// host decides what actually happens. The net layer knows none of it, which is why none of
    /// this mentions a machine by name.
    /// </summary>
    public interface IHostWorld
    {
        /// <summary>
        /// Fingerprint of the content files. A guest with other numbers in its JSON would drift
        /// apart within a minute, so it is turned away at the door instead.
        /// </summary>
        string ContentHash { get; }

        string CompanyName { get; }

        /// <summary>
        /// Somebody joined. The key is a random number their computer made up once, so they
        /// get their own pack back even after they changed their name.
        /// </summary>
        void Accept(int player, string key, string name, string look);

        void Forget(int player);

        /// <summary>What a guest wants. The host is free to ignore it.</summary>
        void Apply(int player, NetIntent intent);

        /// <summary>Where a guest says it is standing.</summary>
        void Place(int player, PlayerFrame frame);

        /// <summary>Everybody in the workshop, the host included.</summary>
        void CollectFrames(List<PlayerFrame> into);

        /// <summary>True when anything worth sending changed since the last write.</summary>
        bool WorldChanged { get; }

        /// <summary>
        /// The shared state: money, store, stand, packs, stations. All of it for somebody who
        /// comes in, otherwise only the parts that changed since the last time.
        /// </summary>
        void WriteWorld(NetWriter writer, bool all);

        /// <summary>
        /// What moves too fast to wait for the next picture: beats, the piece on a bench, how
        /// far somebody has got, and what could be heard.
        /// </summary>
        void WriteLive(NetWriter writer);
    }

    /// <summary>The workshop as a guest sees it: a picture the host sends, and nothing else.</summary>
    public interface IGuestWorld
    {
        string ContentHash { get; }

        /// <summary>
        /// The host accepted us and we are this number. Said before the first picture arrives,
        /// so the own workshop can be put away before anything is written over it.
        /// </summary>
        void Seated(int me, string companyName);

        void ReadWorld(NetReader reader);

        void ReadLive(NetReader reader);

        /// <summary>Everybody else, to be shown. Our own frame is in there too and is ignored.</summary>
        void ShowOthers(List<PlayerFrame> frames, int me);

        /// <summary>Where we are, to be sent to the host.</summary>
        PlayerFrame MyFrame();

        /// <summary>A line the host meant for us alone, like the verdict on our own dowel.</summary>
        void Told(string line);

        /// <summary>
        /// The host is gone or turned us away. The reason is a packed line, so it is read in
        /// the language of whoever it happens to.
        /// </summary>
        void Dropped(string why);
    }
}
