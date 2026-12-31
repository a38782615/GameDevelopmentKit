using System.Collections.Generic;
using UnityEngine;

namespace ET.Client
{
    [ComponentOf(typeof(Unit))]
    public class Collider2DComponent: Entity, IAwake, IDestroy
    {
        public EntityRef<AbilitySystemComponent> OwnerASC;
        public List<EntityId> ColliderInstanceIds = new();
    }
}
