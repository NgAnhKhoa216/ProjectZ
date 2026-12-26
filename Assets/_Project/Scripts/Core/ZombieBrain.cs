using System;

namespace ProjectZ.Core
{
    public enum ZombieState
    {
        Idle,
        Chase,
        Windup,
        Recover,
        Dead
    }

    /// <summary>Tunable numbers for <see cref="ZombieBrain"/>.</summary>
    public readonly struct ZombieTuning
    {
        public ZombieTuning(float detectRange, float loseTargetSeconds, float attackRange, float attackReach,
            float windupSeconds, float recoverSeconds)
        {
            DetectRange = detectRange;
            LoseTargetSeconds = loseTargetSeconds;
            AttackRange = attackRange;
            AttackReach = attackReach;
            WindupSeconds = windupSeconds;
            RecoverSeconds = recoverSeconds;
        }

        public float DetectRange { get; }
        public float LoseTargetSeconds { get; }

        /// <summary>Distance at which a swing starts.</summary>
        public float AttackRange { get; }

        /// <summary>Distance at which a finished swing still connects. Step beyond it to dodge.</summary>
        public float AttackReach { get; }

        public float WindupSeconds { get; }
        public float RecoverSeconds { get; }
    }

    /// <summary>
    /// Zombie decisions, without movement or physics.
    /// Idle to Chase: target seen in range, or Alert.
    /// Chase to Windup: target visible in attack range. Chase to Idle: target unseen for too long.
    /// Windup to Recover: swing finished, hit or miss. Recover to Chase: pause over.
    /// Any state to Dead: Kill.
    /// </summary>
    public sealed class ZombieBrain
    {
        private readonly ZombieTuning tuning;
        private float timer;

        public ZombieBrain(ZombieTuning tuning) => this.tuning = tuning;

        public event Action<ZombieState, ZombieState> StateChanged;

        public ZombieState State { get; private set; }

        /// <summary>Advances the brain. Returns true on the one tick where a swing connects.</summary>
        public bool Tick(float deltaTime, float targetDistance, bool targetVisible)
        {
            switch (State)
            {
                case ZombieState.Idle:
                    if (targetVisible && targetDistance <= tuning.DetectRange) Enter(ZombieState.Chase);
                    return false;

                case ZombieState.Chase:
                    if (targetVisible)
                    {
                        timer = tuning.LoseTargetSeconds;
                        if (targetDistance <= tuning.AttackRange) Enter(ZombieState.Windup);
                        return false;
                    }

                    timer -= deltaTime;
                    if (timer <= 0f) Enter(ZombieState.Idle);
                    return false;

                case ZombieState.Windup:
                    timer -= deltaTime;
                    if (timer > 0f) return false;
                    Enter(ZombieState.Recover);
                    return targetVisible && targetDistance <= tuning.AttackReach;

                case ZombieState.Recover:
                    timer -= deltaTime;
                    if (timer <= 0f) Enter(ZombieState.Chase);
                    return false;

                default:
                    return false;
            }
        }

        /// <summary>Makes an idle zombie hunt, for example after it is shot from out of sight.</summary>
        public void Alert()
        {
            if (State == ZombieState.Idle) Enter(ZombieState.Chase);
        }

        public void Kill()
        {
            if (State != ZombieState.Dead) Enter(ZombieState.Dead);
        }

        private void Enter(ZombieState next)
        {
            ZombieState previous = State;
            State = next;
            timer = next switch
            {
                ZombieState.Chase => tuning.LoseTargetSeconds,
                ZombieState.Windup => tuning.WindupSeconds,
                ZombieState.Recover => tuning.RecoverSeconds,
                _ => 0f
            };
            StateChanged?.Invoke(previous, next);
        }
    }
}
