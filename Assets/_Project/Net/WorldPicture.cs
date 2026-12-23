using WoodWorkshop.Core;

namespace WoodWorkshop.Net
{
    /// <summary>
    /// What the host has told its guests about the workshop so far. The next picture holds only
    /// the pieces that look different by now, and one more in turn, so whatever a guest got
    /// wrong in its own copy is put right again within a few seconds.
    /// </summary>
    public sealed class WorldPicture
    {
        readonly byte[][] _told = new byte[WorldState.Parts][];
        readonly NetWriter _piece = new NetWriter(4096);
        int _turn;

        /// <summary>
        /// Starts over. Somebody came in and holds a newer state than the others, so the next
        /// picture has to be a whole one.
        /// </summary>
        public void Again()
        {
            for (int i = 0; i < _told.Length; i++) _told[i] = null;
        }

        /// <summary>
        /// This piece goes out with the next picture, changed or not. For a wish that was turned
        /// down: whoever had it already shows it on their own screen.
        /// </summary>
        public void Again(WorldState.Part part) => _told[(int)part] = null;

        public void Write(CompanyState company, NetWriter writer, bool all)
        {
            if (all)
            {
                WorldState.Write(company, writer);
                Again();
                return;
            }

            _told[_turn] = null;
            _turn = (_turn + 1) % _told.Length;

            for (int i = 0; i < _told.Length; i++)
            {
                _piece.Reset();
                WorldState.WritePart(company, (WorldState.Part)i, _piece);
                if (_piece.Is(_told[i])) continue;

                _told[i] = _piece.ToArray();
                writer.Byte((byte)i);
                writer.Bytes(_told[i]);
            }

            writer.Byte(255);
        }
    }
}
