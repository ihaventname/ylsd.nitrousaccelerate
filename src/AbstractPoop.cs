namespace NitrousAccelerate
{
    /// <summary>
    /// 屎的抽象（存档层）对象，同时持有自定义物体类型 "NitrousPoop"。
    /// 原版 AbstractPhysicalObject.RealizeInRoom 只认原版类型，所以这里必须自己接管实体化。
    /// </summary>
    public class AbstractPoop : AbstractPhysicalObject
    {
        /// <summary>自定义物体类型。ExtEnum 全局注册，名字带前缀避免和别的 mod 撞名。</summary>
        public static readonly AbstractPhysicalObject.AbstractObjectType PoopType =
            new AbstractPhysicalObject.AbstractObjectType("NitrousPoop", true);

        public AbstractPoop(World world, WorldCoordinate pos, EntityID id)
            : base(world, PoopType, null, pos, id)
        {
            PoopHooks.Register(this);
        }

        public override void RealizeInRoom()
        {
            if (InDen)
            {
                Plugin.ManualLogSource.LogInfo("屎实体化跳过: InDen");
                return;
            }

            AbstractRoom abstractRoom = world.GetAbstractRoom(pos);
            if (abstractRoom == null || abstractRoom.realizedRoom == null)
            {
                Plugin.ManualLogSource.LogInfo("屎实体化跳过: 房间未实体化");
                return;
            }

            Room realizedRoom = abstractRoom.realizedRoom;
            if (realizedObject == null || realizedObject.room != realizedRoom)
            {
                // 跨房间时旧的实体已经作废，重新造一个
                if (realizedObject != null) realizedObject.Destroy();
                realizedObject = new Poop(this, world);

                // 用 PlaceInRoom 而不是 AddObject：原版 PlaceInRoom 会负责把物体加进房间，
                // 我们重写的 Poop.PlaceInRoom 还会按 abstract 坐标把碰撞体摆到正确位置。
                realizedObject.PlaceInRoom(realizedRoom);

                Plugin.ManualLogSource.LogInfo("屎实体化成功: " + realizedRoom.abstractRoom.name
                    + " @" + realizedObject.bodyChunks[0].pos);
            }
            // 已经在同一房间就不再调用 PlaceInRoom，否则会重复 AddObject
        }
    }
}
