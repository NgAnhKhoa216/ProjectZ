namespace ProjectZ.Core.Lan
{
    /// <summary>
    /// Collects inputs between two reads. Held keys keep their latest value, and a key press is kept
    /// until it has been read once, so a quick tap is never lost and never counts twice.
    /// </summary>
    public sealed class InputBuffer
    {
        private InputMessage merged = InputMessage.Idle;
        private bool isFireHeld;

        public uint LastSequence { get; private set; }

        public void Add(in InputMessage input)
        {
            InputMessage previous = merged;
            merged = input;
            isFireHeld = input.Fire;
            merged.Fire |= previous.Fire;
            merged.Reload |= previous.Reload;
            merged.Jump |= previous.Jump;
            merged.Interact |= previous.Interact;
            if (input.UseSlot == InputMessage.None)
            {
                merged.UseSlot = previous.UseSlot;
                merged.TreatPart = previous.TreatPart;
            }

            if (input.StoreSlot == InputMessage.None) merged.StoreSlot = previous.StoreSlot;
            if (input.TakeSlot == InputMessage.None) merged.TakeSlot = previous.TakeSlot;
            if (input.MoveFrom == InputMessage.None)
            {
                merged.MoveFrom = previous.MoveFrom;
                merged.MoveTo = previous.MoveTo;
            }

            merged.CloseBox |= previous.CloseBox;
            if (input.RaiseSkill == InputMessage.None) merged.RaiseSkill = previous.RaiseSkill;
            if (input.DiscardSlot == InputMessage.None) merged.DiscardSlot = previous.DiscardSlot;
            if (input.Craft == InputMessage.None) merged.Craft = previous.Craft;
            if (input.SwitchWeapon == 0) merged.SwitchWeapon = previous.SwitchWeapon;
            if (input.Build == BuildAction.None)
            {
                merged.Build = previous.Build;
                merged.BuildType = previous.BuildType;
                merged.BuildX = previous.BuildX;
                merged.BuildZ = previous.BuildZ;
                merged.BuildTurn = previous.BuildTurn;
                merged.BuildTarget = previous.BuildTarget;
            }

            LastSequence = input.Sequence;
        }

        /// <summary>Returns the collected input and forgets the key presses, but not the held keys.</summary>
        public InputMessage Take()
        {
            InputMessage result = merged;
            merged.Fire = isFireHeld;
            merged.Reload = false;
            merged.Jump = false;
            merged.Interact = false;
            merged.UseSlot = InputMessage.None;
            merged.TreatPart = InputMessage.None;
            merged.DiscardSlot = InputMessage.None;
            merged.StoreSlot = InputMessage.None;
            merged.TakeSlot = InputMessage.None;
            merged.MoveFrom = InputMessage.None;
            merged.MoveTo = InputMessage.None;
            merged.CloseBox = false;
            merged.RaiseSkill = InputMessage.None;
            merged.Craft = InputMessage.None;
            merged.SwitchWeapon = 0;
            merged.Build = BuildAction.None;
            return result;
        }

        /// <summary>Lets go of everything, for a player who went silent.</summary>
        public void Release()
        {
            // The light is a switch, not a held key.
            bool light = merged.Light;
            merged = InputMessage.Idle;
            merged.Sequence = LastSequence;
            merged.Light = light;
            isFireHeld = false;
        }
    }
}
