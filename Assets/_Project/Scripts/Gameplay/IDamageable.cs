namespace ProjectZ.Gameplay
{
    /// <summary>Anything a weapon or a zombie can hurt.</summary>
    public interface IDamageable
    {
        void TakeDamage(float amount);
    }
}
