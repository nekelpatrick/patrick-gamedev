using System;
using UnityEngine;

namespace TechDemo
{
    [Serializable]
    internal sealed class UnitTuning
    {
        [SerializeField] private float _maxHealth;
        [SerializeField] private float _speed;
        [SerializeField] private float _radius;
        [SerializeField] private float _mass;
        [SerializeField] private float _damage;
        [SerializeField] private float _reach;
        [SerializeField] private float _windup;
        [SerializeField] private float _cooldown;
        [SerializeField] private float _knock;
        [SerializeField] private float _armor;
        [SerializeField] private int _xp;

        public UnitTuning(float maxHealth, float speed, float radius, float mass, float damage, float reach, float windup, float cooldown, float knock, float armor, int xp)
        {
            _maxHealth = maxHealth;
            _speed = speed;
            _radius = radius;
            _mass = mass;
            _damage = damage;
            _reach = reach;
            _windup = windup;
            _cooldown = cooldown;
            _knock = knock;
            _armor = armor;
            _xp = xp;
        }

        public float MaxHealth => _maxHealth;
        public float Speed => _speed;
        public float Radius => _radius;
        public float Mass => _mass;
        public float Damage => _damage;
        public float Reach => _reach;
        public float Windup => _windup;
        public float Cooldown => _cooldown;
        public float Knock => _knock;
        public float Armor => _armor;
        public int Xp => _xp;
    }
}
