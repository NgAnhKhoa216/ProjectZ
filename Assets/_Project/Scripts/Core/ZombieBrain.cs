using System;

namespace ProjectZ.Core
{
    public enum ZombieState
    {
        Idle,
        Search,
        Chase,
        Windup,
        Recover,
        Dead
    }

    /// <summary>Tunable numbers for <see cref="ZombieBrain"/>.</summary>
    public readonly struct ZombieTuning
    {
        public ZombieTuning(float detectRange, float loseTargetSeconds, float searchSeconds, float attackRange,
            float attackReach, float windupSeconds, float recoverSeconds)
        {
            DetectRange = detectRange;
            LoseTargetSeconds = loseTargetSeconds;
            SearchSeconds = searchSeconds;
            AttackRange = attackRange;
            AttackReach = attackReach;
            WindupSeconds = windupSeconds;
            RecoverSeconds = recoverSeconds;
        }

        public float DetectRange { get; }
        public float LoseTargetSeconds { get; }

        /// <summary>How long it looks around after reaching a noise or the last place a target was seen.</summary>
        public float SearchSeconds { get; }

        /// <summary>Distance at which a swing starts.</summary>
        public float AttackRange { get; }

        /// <summary>Distance at which a finished swing still connects. Step beyond it to dodge.</summary>
        public float AttackReach { get; }

        public float WindupSeconds { get; }
        public float RecoverSeconds { get; }
    }

    /// <summary>
    /// Zombie decisions, without movement or physics.
    /// Idle or Search to Chase: target seen in range, or Alert. Idle to Search: Hear.
    /// Search to Idle: looked around long enough after getting there.
    /// Chase to Windup: target visible in attack range. Chase to Search: target unseen for too long.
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
        /// <param name="deltaTime">Seconds since the last tick.</param>
        /// <param name="targetDistance">Distance to the nearest target.</param>
        /// <param name="targetVisible">Whether that target can be seen.</param>
        /// <param name="reachedSearchArea">Whether the walk to the searched place is over.</param>
        public bool Tick(float deltaTime, float targetDistance, bool targetVisible, bool reachedSearchArea)
        {
            switch (State)
            {
                case ZombieState.Idle:
                    if (Detects(targetDistance, targetVisible)) Enter(ZombieState.Chase);
                    return false;

                case ZombieState.Search:
                    if (Detects(targetDistance, targetVisible))
                    {
                        Enter(ZombieState.Chase);
                        return false;
                    }

                    if (reachedSearchArea) timer -= deltaTime;
                    if (timer <= 0f) Enter(ZombieState.Idle);
                    return false;

                case ZombieState.Chase:
                    if (targetVisible)
                    {
                        timer = tuning.LoseTargetSeconds;
                        if (targetDistance <= tuning.AttackRange) Enter(ZombieState.Windup);
                        return false;
                    }

                    timer -= deltaTime;
                    if (timer <= 0f) Enter(ZombieState.Search);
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

        /// <summary>Makes a zombie that has no target hunt at once, for example when it is shot.</summary>
        public void Alert()
        {
            if (State == ZombieState.Idle || State == ZombieState.Search) Enter(ZombieState.Chase);
        }

        /// <summary>Reports a noise. Returns true when the zombie will go and look.</summary>
        public bool Hear()
        {
            if (State == ZombieState.Idle) Enter(ZombieState.Search);
            else if (State == ZombieState.Search) timer = tuning.SearchSeconds;
            else return false;
            return true;
        }

        /// <summary>Copies the host's state. A mirrored brain is only shown, never ticked.</summary>
        public void Mirror(ZombieState state)
        {
            if (State != state) Enter(state);
        }

        public void Kill()
        {
            if (State != ZombieState.Dead) Enter(ZombieState.Dead);
        }

        private bool Detects(float distance, bool visible) => visible && distance <= tuning.DetectRange;

        private void Enter(ZombieState next)
        {
            ZombieState previous = State;
            State = next;
            timer = next switch
            {
                ZombieState.Search => tuning.SearchSeconds,
                ZombieState.Chase => tuning.LoseTargetSeconds,
                ZombieState.Windup => tuning.WindupSeconds,
                ZombieState.Recover => tuning.RecoverSeconds,
                _ => 0f
            };
            StateChanged?.Invoke(previous, next);
        }
    }
}
