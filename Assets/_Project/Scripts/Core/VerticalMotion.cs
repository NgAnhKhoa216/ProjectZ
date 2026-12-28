using System;

namespace ProjectZ.Core
{
    /// <summary>Jumping and falling of one character, with the same height at any frame rate.</summary>
    public sealed class VerticalMotion
    {
        /// <summary>Presses it down while it walks, so that it follows stairs instead of hopping down.</summary>
        private const float StickSpeed = 9f;

        private const float MaxFallSpeed = 30f;

        private readonly float gravity;
        private readonly float jumpSpeed;
        private float speed;

        public VerticalMotion(float gravity, float jumpHeight)
        {
            if (gravity <= 0f) throw new ArgumentOutOfRangeException(nameof(gravity));
            this.gravity = gravity;
            jumpSpeed = (float)Math.Sqrt(2f * gravity * Math.Max(0f, jumpHeight));
        }

        public bool IsGrounded { get; private set; } = true;

        /// <summary>Returns how far to move up in this tick. Negative is down.</summary>
        public float Tick(float deltaTime, bool jump)
        {
            if (IsGrounded && !jump) return -StickSpeed * deltaTime;
            if (IsGrounded) speed = jumpSpeed;
            IsGrounded = false;
            float before = speed;
            speed = Math.Max(-MaxFallSpeed, speed - gravity * deltaTime);
            return (before + speed) / 2f * deltaTime;
        }

        /// <summary>Reports what the move of this tick ran into.</summary>
        public void Moved(bool touchedGround, bool touchedCeiling)
        {
            if (touchedCeiling && speed > 0f) speed = 0f;
            IsGrounded = touchedGround && speed <= 0f;
            if (IsGrounded) speed = 0f;
        }

        /// <summary>It was put somewhere, and stands there.</summary>
        public void Land()
        {
            speed = 0f;
            IsGrounded = true;
        }
    }
}
