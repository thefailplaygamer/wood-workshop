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
        public string Name = "Geselle";
        public PlayerActor Actor;
        public Transform Head;
        public CrewMember Member;

        Vector3 _want;
        float _wantYaw;
        float _wantPitch;
        TextMesh _tag;

        public static RemoteAvatar Build(int seat, string name, CrewMember member, Transform parent)
        {
            var go = new GameObject("Mitspieler " + seat);
            go.transform.SetParent(parent, false);

            var avatar = go.AddComponent<RemoteAvatar>();
            avatar.Seat = seat;
            avatar.Name = name;
            avatar.Member = member;

            // A body you can walk around, without a controller: the host moves it from frames.
            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Koerper";
            body.transform.SetParent(go.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            body.transform.localScale = new Vector3(0.7f, 0.9f, 0.7f);
            Destroy(body.GetComponent<Collider>());
            body.GetComponent<Renderer>().sharedMaterial = Materials.Cloth;

            var head = new GameObject("Kopf").transform;
            head.SetParent(go.transform, false);
            head.localPosition = new Vector3(0f, 1.62f, 0f);
            avatar.Head = head;

            var skull = GameObject.CreatePrimitive(PrimitiveType.Cube);
            skull.name = "Schaedel";
            skull.transform.SetParent(head, false);
            skull.transform.localScale = new Vector3(0.26f, 0.26f, 0.26f);
            Destroy(skull.GetComponent<Collider>());
            skull.GetComponent<Renderer>().sharedMaterial = Materials.Skin;

            var hold = new GameObject("Haende").transform;
            hold.SetParent(head, false);
            hold.localPosition = new Vector3(0.3f, -0.3f, 0.75f);

            var carry = go.AddComponent<PlayerCarry>();
            carry.HoldPoint = hold;
            carry.Member = member;

            var actor = go.AddComponent<PlayerActor>();
            actor.Carry = carry;
            actor.Head = head;
            avatar.Actor = actor;

            avatar.MakeTag(name);
            return avatar;
        }

        void MakeTag(string name)
        {
            var go = new GameObject("Schild");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 2.05f, 0f);

            _tag = go.AddComponent<TextMesh>();
            _tag.text = name;
            _tag.characterSize = 0.085f;
            _tag.fontSize = 64;
            _tag.anchor = TextAnchor.MiddleCenter;
            _tag.alignment = TextAlignment.Center;
            _tag.color = new Color(0.95f, 0.92f, 0.8f);
        }

        public void Rename(string name)
        {
            Name = name;
            if (_tag != null) _tag.text = name;
        }

        /// <summary>Where the wire says this person is. The body walks there instead of jumping.</summary>
        public void Aim(PlayerFrame frame)
        {
            _want = new Vector3(frame.X, frame.Y, frame.Z);
            _wantYaw = frame.Yaw;
            _wantPitch = frame.Pitch;

            // A fresh body stands where it belongs at once, otherwise it slides in from nowhere.
            if ((transform.position - _want).sqrMagnitude > 25f) transform.position = _want;
        }

        void Update()
        {
            // Ten frames a second over the wire, sixty on screen. The gap is walked, not jumped.
            transform.position = Vector3.Lerp(transform.position, _want, 1f - Mathf.Exp(-14f * Time.deltaTime));

            var body = Quaternion.Euler(0f, _wantYaw, 0f);
            transform.rotation = Quaternion.Slerp(transform.rotation, body, 1f - Mathf.Exp(-14f * Time.deltaTime));

            if (Head != null) Head.localRotation = Quaternion.Euler(_wantPitch > 180f ? _wantPitch - 360f : _wantPitch, 0f, 0f);

            if (_tag != null && Camera.main != null)
                _tag.transform.rotation = Quaternion.LookRotation(
                    _tag.transform.position - Camera.main.transform.position);
        }
    }
}
