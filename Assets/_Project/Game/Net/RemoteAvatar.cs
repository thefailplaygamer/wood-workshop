using System.Collections.Generic;
using UnityEngine;
using WoodWorkshop.Core;
using WoodWorkshop.Net;

namespace WoodWorkshop.Game
{
    /// <summary>
    /// Somebody else in the workshop. Built from the same primitives as the player, with a name
    /// over the head and whatever they carry in their hands, so you can see from across the room
    /// that Jonas is hauling a trunk.
    ///
    /// On the host this is also the body that works a station, which is why it carries a real
    /// actor and a real pack instead of being a puppet.
    /// </summary>
    public sealed class RemoteAvatar : MonoBehaviour
    {
        public int Seat = -1;
        public string Name = "";
        public PlayerActor Actor;
        public Transform Head;
        public CrewMember Member;

        /// <summary>The last word about this person, the way they said it.</summary>
        public PlayerFrame Last;

        /// <summary>What has come in, oldest first. The body walks between two of these.</summary>
        readonly List<PlayerFrame> _steps = new List<PlayerFrame>();

        /// <summary>
        /// How far behind the last word the body is, in milliseconds. Two steps and a bit, so
        /// one that comes late or not at all leaves no hole.
        /// </summary>
        const float Behind = 120f;

        /// <summary>Where on their clock the body here is right now, in milliseconds.</summary>
        double _clock;

        float _speed;
        TextMesh _tag;
        Figure _figure;
        float _walked;

        public static RemoteAvatar Build(int seat, string name, CrewMember member, Transform parent)
        {
            var go = new GameObject("Mitspieler " + seat);
            go.transform.SetParent(parent, false);

            var avatar = go.AddComponent<RemoteAvatar>();
            avatar.Seat = seat;
            avatar.Name = name;
            avatar.Member = member;

            // A body you can walk around, without a controller: the host moves it from frames.
            // The same figure the player has, wearing what that person chose.
            var look = Look.Unpack(member != null ? member.Appearance : "");
            var figure = Figure.Build(go.transform, "Koerper", look);

            avatar._figure = figure;
            avatar.Head = figure.Head;

            var hold = figure.Hold;

            var carry = go.AddComponent<PlayerCarry>();
            carry.HoldPoint = hold;
            carry.Member = member;
            carry.Body = figure;
            People.Join(go.transform);

            var actor = go.AddComponent<PlayerActor>();
            actor.Carry = carry;
            actor.Head = figure.Head;
            avatar.Actor = actor;

            avatar.MakeTag(name);
            return avatar;
        }

        /// <summary>
        /// Arms and legs. How fast the body moves says whether it is walking, which is enough:
        /// nobody looks at somebody else's feet closely enough to notice more.
        /// </summary>
        void Walk()
        {
            if (_figure == null) return;

            bool walking = _speed > 0.35f;

            if (walking) _walked += Time.deltaTime * 4.4f;

            bool carrying = false;
            var carry = GetComponent<PlayerCarry>();
            if (carry != null) carrying = carry.IsCarrying;

            _figure.Pose(walking ? _walked : 0f, carrying, false, Time.time);
        }

        void MakeTag(string name)
        {
            _tag = Nameplate.Hang(transform, new Vector3(0f, 1.98f, 0f), 45f, new Color(0.98f, 0.94f, 0.8f));
            _tag.text = name;
        }

        public void Rename(string name)
        {
            Name = name;
            if (_tag != null) _tag.text = name;
        }

        /// <summary>Where the wire says this person is. The body walks there instead of jumping.</summary>
        public void Aim(PlayerFrame frame)
        {
            // The dummies and the tests have no clock of their own.
            if (frame.Stamp == 0) frame.Stamp = NetGame.Now;

            // Steps may come twice, out of order or not at all.
            if (_steps.Count > 0 && frame.Stamp <= _steps[_steps.Count - 1].Stamp) return;

            if (frame.Swings != Last.Swings && _steps.Count > 0 && Actor != null) Actor.Swing();
            Last = frame;

            // A fresh body stands where it belongs at once, otherwise it slides in from nowhere.
            // Somebody who came back out of a hole in the line does too.
            bool jumped = _steps.Count == 0 || frame.Stamp - _steps[_steps.Count - 1].Stamp > 1000 ||
                          (Spot(frame) - Spot(_steps[_steps.Count - 1])).sqrMagnitude > 25f;

            if (jumped)
            {
                _steps.Clear();
                _clock = frame.Stamp;
                transform.position = Spot(frame);
                transform.rotation = Quaternion.Euler(0f, frame.Yaw, 0f);
            }

            _steps.Add(frame);
        }

        static Vector3 Spot(PlayerFrame frame) => new Vector3(frame.X, frame.Y, frame.Z);

        void Update()
        {
            if (_steps.Count == 0) return;

            // Their clock runs on here by itself and is only nudged, a little faster or slower,
            // until it is as far behind the last word as it should be. That is what takes the
            // jerks out: messages come in bunches, the body does not.
            double due = _steps[_steps.Count - 1].Stamp - Behind;
            double late = due - _clock;

            if (late > 600.0) _clock = due;
            else _clock += Time.unscaledDeltaTime * 1000.0 * (1.0 + Mathf.Clamp((float)late / 400f, -0.5f, 0.5f));

            while (_steps.Count > 2 && _steps[1].Stamp <= _clock) _steps.RemoveAt(0);

            var from = _steps[0];
            var to = _steps[_steps.Count > 1 ? 1 : 0];
            float span = to.Stamp - from.Stamp;
            float part = span > 0f ? Mathf.Clamp01((float)(_clock - from.Stamp) / span) : 1f;

            var before = transform.position;
            transform.position = Vector3.Lerp(Spot(from), Spot(to), part);
            transform.rotation = Quaternion.Euler(0f, Mathf.LerpAngle(from.Yaw, to.Yaw, part), 0f);

            if (Head != null)
                Head.localRotation = Quaternion.Euler(
                    Mathf.DeltaAngle(0f, Mathf.LerpAngle(from.Pitch, to.Pitch, part)), 0f, 0f);

            float moved = (transform.position - before).magnitude / Mathf.Max(Time.deltaTime, 0.001f);
            _speed = Mathf.Lerp(_speed, moved, 1f - Mathf.Exp(-12f * Time.deltaTime));

            Walk();
        }
    }
}
