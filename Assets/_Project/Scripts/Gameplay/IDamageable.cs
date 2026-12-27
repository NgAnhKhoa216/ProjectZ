namespace ProjectZ.Gameplay
{
    /// <summary>Anything a weapon or a zombie can hurt.</summary>
    public interface IDamageable
    {
        void TakeDamage(float amount);

        /// <summary>Has not noticed anyone, so a sneak attack works on it.</summary>
        bool IsUnaware { get; }
    }
}
