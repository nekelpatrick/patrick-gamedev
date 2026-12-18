using UnityEngine;

namespace TechDemo
{
    internal sealed class Unit
    {
        public UnitKind Kind;
        public Team Team;
        public UnitTuning Tuning;
        public CardActor Card;
        public Transform Root;
        public Light Lantern;
        public Vector2 Position;
        public Vector2 Facing = Vector2.right;
        public Vector2 Move;
        public Vector2 Knock;
        public Vector2 AimPoint;
        public Vector2 Heading;
        public Vector2 Offset;
        public Vector2 ShownFacing;
        public Vector2 Home;
        public float Lift;
        public float LiftSpeed;
        public float ShownLift;
        public float Health;
        public float MaxHealth;
        public float Radius;
        public float Mass;
        public float Speed;
        public float ThinkTimer;
        public float AttackCooldown;
        public float SkillCooldown;
        public float ActionTime;
        public float StunTimer;
        public float HitHold;
        public float FearTimer;
        public float RustFactor;
        public float Footing = 1f;
        public float DeathTimer;
        public float LastHurt;
        public float Phase;
        public float WanderTimer;
        public float BurnTimer;
        public UnitAction Action;
        public Unit Target;
        public int TargetId;
        public int Skill;
        public int Id;
        public int HashIndex = -1;
        public int Slot;
        public int Region;
        public int Wave;
        public bool Alive;
        public bool Quiet;
        public bool Ghost;
        public bool Invulnerable;
        public bool Arriving;
        public bool Returning;
        public bool Shattered;
        public bool Wander;
        public bool Asleep;
        public bool AtWall;
        public bool Herald;

        public bool Airborne => Lift > 0.001f || LiftSpeed > 0.001f;

        public bool HasTarget => Target != null && Target.Alive && Target.Id == TargetId;

        public Vector3 World => new Vector3(Position.x, 0f, Position.y);

        public Vector3 Chest => new Vector3(Position.x, Lift + Card.Height * 0.55f, Position.y);

        public void SetTarget(Unit target)
        {
            Target = target;
            TargetId = target != null ? target.Id : -1;
        }
    }
}
