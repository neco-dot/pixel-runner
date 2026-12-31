using UnityEngine;

// 全场景使用零摩擦物理材质：玩家水平速度由代码直接控制，不需要摩擦力，
// 同时避免贴着边界墙时摩擦力抵消向上的跳跃速度。
public static class PhysicsMaterials
{
    static PhysicsMaterial2D noFriction;

    public static PhysicsMaterial2D NoFriction
    {
        get
        {
            if (noFriction == null)
            {
                noFriction = new PhysicsMaterial2D("NoFriction");
                noFriction.friction = 0f;
                noFriction.bounciness = 0f;
            }
            return noFriction;
        }
    }
}
