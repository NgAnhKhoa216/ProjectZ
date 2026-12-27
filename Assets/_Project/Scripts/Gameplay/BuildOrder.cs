using ProjectZ.Core.Lan;

namespace ProjectZ.Gameplay
{
    /// <summary>A wish to place, repair or take down something. The host checks whether it is allowed.</summary>
    public readonly struct BuildOrder
    {
        private BuildOrder(BuildAction action, byte type, float x, float z, byte turn, ushort target)
        {
            Action = action;
            Type = type;
            X = x;
            Z = z;
            Turn = turn;
            Target = target;
        }

        public BuildAction Action { get; }
        public byte Type { get; }
        public float X { get; }
        public float Z { get; }

        /// <summary>Steps of 45 degrees.</summary>
        public byte Turn { get; }
        public ushort Target { get; }

        public static BuildOrder Place(byte type, float x, float z, byte turn) =>
            new BuildOrder(BuildAction.Place, type, x, z, turn, 0);

        public static BuildOrder Repair(ushort target) =>
            new BuildOrder(BuildAction.Repair, 0, 0f, 0f, 0, target);

        public static BuildOrder TakeDown(ushort target) =>
            new BuildOrder(BuildAction.TakeDown, 0, 0f, 0f, 0, target);
    }
}
