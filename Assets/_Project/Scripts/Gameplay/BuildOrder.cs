using ProjectZ.Core.Lan;

namespace ProjectZ.Gameplay
{
    /// <summary>A wish to place, repair or take down something. The host checks whether it is allowed.</summary>
    public readonly struct BuildOrder
    {
        private BuildOrder(BuildAction action, byte type, float x, float z, bool isTurned, ushort target)
        {
            Action = action;
            Type = type;
            X = x;
            Z = z;
            IsTurned = isTurned;
            Target = target;
        }

        public BuildAction Action { get; }
        public byte Type { get; }
        public float X { get; }
        public float Z { get; }
        public bool IsTurned { get; }
        public ushort Target { get; }

        public static BuildOrder Place(byte type, float x, float z, bool isTurned) =>
            new BuildOrder(BuildAction.Place, type, x, z, isTurned, 0);

        public static BuildOrder Repair(ushort target) =>
            new BuildOrder(BuildAction.Repair, 0, 0f, 0f, false, target);

        public static BuildOrder TakeDown(ushort target) =>
            new BuildOrder(BuildAction.TakeDown, 0, 0f, 0f, false, target);
    }
}
