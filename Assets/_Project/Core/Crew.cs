using System.Collections.Generic;
using WoodWorkshop.Core.Content;

namespace WoodWorkshop.Core
{
    /// <summary>
    /// One person in the workshop. The pack belongs to the person, not to the company, so what
    /// somebody carries is still theirs after they log off and come back tomorrow.
    /// </summary>
    public sealed class CrewMember
    {
        /// <summary>Steam id, or a key the host made up for a direct join. Never empty.</summary>
        public string Key;
        public string Name;

        /// <summary>
        /// How they look, as one packed line. Stays with the member and not with the person's
        /// computer, so everybody in the workshop sees the same.
        /// </summary>
        public string Appearance = "";

        public readonly PlayerPack Pack;
        public long TicksWorked;

        /// <summary>
        /// How many of the others stand close enough to take the other end. The host counts
        /// this every tick, because where somebody stands is a question about the world.
        /// Nobody near means one pair of hands, and that is the normal day.
        /// </summary>
        public int Helpers;

        /// <summary>Which net player this is right now, or minus one when nobody sits here.</summary>
        public int Seat = -1;
        public bool Here => Seat >= 0;

        public CrewMember(string key, string name, ContentDatabase content)
        {
            Key = key;
            Name = name;
            Pack = new PlayerPack(content);
        }
    }

    /// <summary>
    /// Everybody who has ever worked here. Lives in the host's save, because a crew member is
    /// part of that workshop and not of the person's own machine.
    /// </summary>
    public sealed class Crew
    {
        public const string HostKey = "host";

        /// <summary>What somebody is called who never said a name.</summary>
        static string Boss => Lang.T("crew.host");

        readonly List<CrewMember> _members = new List<CrewMember>();
        readonly ContentDatabase _content;

        public Crew(ContentDatabase content)
        {
            _content = content;
            Me = Add(HostKey, Boss);
            Me.Seat = 0;
        }

        /// <summary>Whoever sits at this computer. On a guest this is the seat the host gave us.</summary>
        public CrewMember Me { get; private set; }

        public IReadOnlyList<CrewMember> Members => _members;
        public int Count => _members.Count;
        public int Online
        {
            get
            {
                int here = 0;
                for (int i = 0; i < _members.Count; i++) if (_members[i].Here) here++;
                return here;
            }
        }

        public CrewMember Add(string key, string name)
        {
            var member = Find(key);
            if (member != null)
            {
                if (!string.IsNullOrEmpty(name)) member.Name = name;
                return member;
            }

            member = new CrewMember(key, name, _content);
            _members.Add(member);
            return member;
        }

        public CrewMember Find(string key)
        {
            for (int i = 0; i < _members.Count; i++)
                if (_members[i].Key == key) return _members[i];
            return null;
        }

        public CrewMember At(int seat)
        {
            if (seat < 0) return null;
            for (int i = 0; i < _members.Count; i++)
                if (_members[i].Seat == seat) return _members[i];
            return null;
        }

        /// <summary>Somebody joined. An old hand gets their own pack back, a new one starts empty.</summary>
        public CrewMember Seat(int seat, string key, string name)
        {
            var member = Add(key, name);
            member.Seat = seat;
            return member;
        }

        public void Clear(int seat)
        {
            var member = At(seat);
            if (member != null) member.Seat = -1;
        }

        public void ClearAll()
        {
            for (int i = 0; i < _members.Count; i++) _members[i].Seat = -1;
        }

        /// <summary>On a guest: this machine is the given seat, not the host's chair.</summary>
        public void SitHere(int seat, string key, string name)
        {
            ClearAll();
            Me = Seat(seat, key, name);
        }

        /// <summary>Only for loading, where the crew comes out of the save.</summary>
        public void Replace(IEnumerable<CrewMember> members)
        {
            _members.Clear();
            foreach (var member in members) _members.Add(member);
            if (_members.Count == 0) _members.Add(new CrewMember(HostKey, Boss, _content));
            Me = _members[0];
            Me.Seat = 0;
        }

        /// <summary>
        /// Takes the crew the host sent. Our own chair is the one with our seat number, so a
        /// guest keeps looking at its own pack and not at the host's.
        /// </summary>
        public void Take(IEnumerable<CrewMember> members)
        {
            int mySeat = Me != null ? Me.Seat : 0;

            _members.Clear();
            foreach (var member in members) _members.Add(member);
            if (_members.Count == 0) _members.Add(new CrewMember(HostKey, Boss, _content));

            Me = At(mySeat) ?? _members[0];
        }

        public CrewMember Make(string key, string name) => new CrewMember(key, name, _content);
    }
}
