using System;
using System.Collections.Generic;
using UnityEngine;

namespace TechDemo
{
    public static class CardFactory
    {
        internal static readonly int KindCount = CountKinds();
        private static readonly Stack<CardActor>[] Pools = CreatePools();

        public static CardActor Create(UnitKind kind, Vector3 position, Transform parent, DemoContext context)
        {
            var pool = Pools[Index(kind)];
            while (pool.Count > 0)
            {
                var pooled = pool.Pop();
                if (pooled == null)
                {
                    continue;
                }
                pooled.Pooled = false;
                var pooledTransform = pooled.transform;
                pooledTransform.SetParent(parent, false);
                pooledTransform.SetPositionAndRotation(position, Quaternion.identity);
                pooled.gameObject.SetActive(true);
                pooled.Setup(kind, context);
                return pooled;
            }
            var host = new GameObject(kind.ToString());
            host.transform.SetParent(parent, false);
            host.transform.position = position;
            var actor = host.AddComponent<CardActor>();
            actor.Setup(kind, context);
            return actor;
        }

        public static void Release(CardActor actor)
        {
            if (actor == null)
            {
                return;
            }
            actor.gameObject.SetActive(false);
            if (actor.Pooled)
            {
                return;
            }
            actor.Pooled = true;
            Pools[Index(actor.Kind)].Push(actor);
        }

        public static void Prepare(DemoContext context)
        {
            CardSystem.Ensure(context);
        }

        internal static void ClearPools()
        {
            for (int i = 0; i < Pools.Length; i++)
            {
                Pools[i].Clear();
            }
        }

        private static int Index(UnitKind kind)
        {
            int index = (int)kind;
            return index >= 0 && index < KindCount ? index : 0;
        }

        private static int CountKinds()
        {
            var values = (UnitKind[])Enum.GetValues(typeof(UnitKind));
            int highest = 0;
            for (int i = 0; i < values.Length; i++)
            {
                int value = (int)values[i];
                if (value > highest)
                {
                    highest = value;
                }
            }
            return highest + 1;
        }

        private static Stack<CardActor>[] CreatePools()
        {
            var pools = new Stack<CardActor>[KindCount];
            for (int i = 0; i < pools.Length; i++)
            {
                pools[i] = new Stack<CardActor>(32);
            }
            return pools;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnLoad()
        {
            ClearPools();
        }
    }
}
