using System.Collections.Generic;
using UnityEngine;
using WoodWorkshop.Core;
using WoodWorkshop.Core.Economy;
using WoodWorkshop.Net;

namespace WoodWorkshop.Game
{
    /// <summary>
    /// A guest without a person behind it. Walks a slow circle through the workshop and
    /// otherwise behaves like any other guest, which is what makes `net fakeclients` worth
    /// anything: five of these put the same load on the host as five computers.
    /// </summary>
    public sealed class FakeCrew : IGuestWorld
    {
        public readonly string Name;

        readonly CompanyState _mirror;
        readonly Vector3 _around;
        readonly float _radius;
        readonly float _speed;

        PlayerFrame _me;
        float _turn;
        int _seat = -1;

        public FakeCrew(CompanyState host, string name)
        {
            Name = name;
            _around = new Vector3(0f, 0f, 0f);
            _radius = Random.Range(1.4f, 2.4f);
            _speed = Random.Range(0.5f, 1.1f);
            _turn = Random.Range(0f, 6.28f);

            var runtime = GameRuntime.Instance;
            _mirror = runtime != null
                ? new CompanyState(runtime.Content, Money.Zero)
                : null;
        }

        public string ContentHash
        {
            get
            {
                var runtime = GameRuntime.Instance;
                return runtime != null && runtime.Content != null ? runtime.Content.Fingerprint : Lang.T("belt.empty");
            }
        }

        public void Wander(float deltaTime)
        {
            _turn += deltaTime * _speed;

            _me.X = _around.x + Mathf.Cos(_turn) * _radius;
            _me.Z = _around.z + Mathf.Sin(_turn) * _radius;
            _me.Y = 0f;
            _me.Yaw = -_turn * Mathf.Rad2Deg + 90f;
            _me.Pitch = 0f;
            _me.Id = _seat;
        }

        public void Seated(int me, string companyName) => _seat = me;

        /// <summary>Reads into its own copy, so a straw man never writes in the host's books.</summary>
        public void ReadWorld(NetReader reader)
        {
            if (_mirror == null) return;
            if (reader.Byte() == 0) return;

            WorldState.Read(_mirror, reader);

            int stations = reader.Byte();
            for (int i = 0; i < stations; i++)
            {
                reader.Text();
                reader.Float();
            }
        }

        public void ShowOthers(List<PlayerFrame> frames, int me) { }

        public void Told(string line) { }

        public PlayerFrame MyFrame() => _me;

        public void Dropped(string why) { }
    }
}
