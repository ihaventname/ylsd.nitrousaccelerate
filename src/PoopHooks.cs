using System.Collections.Generic;

namespace NitrousAccelerate
{
    /// <summary>
    /// 拉屎功能需要的钩子：
    /// 1. Player.Grabability —— 让自定义屎能被捡起；
    /// 2. SaveState.SessionEnded —— 每个循环结束时清掉所有屎（冬眠/死亡/退出）；
    /// 3. SaveState.SaveToString —— 写档前的最后兜底。
    /// </summary>
    internal static class PoopHooks
    {
        private static readonly List<AbstractPoop> live = new List<AbstractPoop>();
        private static bool enabled;

        #region 登记表

        public static void Register(AbstractPoop poop)
        {
            if (poop == null || live.Contains(poop)) return;
            live.Add(poop);
        }

        public static void Unregister(AbstractPoop poop)
        {
            if (poop != null) live.Remove(poop);
        }

        #endregion

        #region 钩子注册

        public static void Enable()
        {
            if (enabled) return;
            enabled = true;

            On.Player.Grabability += PlayerGrabability;
            On.SaveState.SessionEnded += SaveStateSessionEnded;
            On.SaveState.SaveToString += SaveStateSaveToString;
        }

        public static void Disable()
        {
            if (!enabled) return;
            enabled = false;

            On.Player.Grabability -= PlayerGrabability;
            On.SaveState.SessionEnded -= SaveStateSessionEnded;
            On.SaveState.SaveToString -= SaveStateSaveToString;
        }

        private static Player.ObjectGrabability PlayerGrabability(
            On.Player.orig_Grabability orig, Player self, PhysicalObject obj)
        {
            Poop poop = obj as Poop;
            if (poop != null)
            {
                // 刚扔出去的屎会进入 forbiddenToPlayer 倒计时，别让它半空被抓回来
                if (poop.forbiddenToPlayer > 0) return Player.ObjectGrabability.CantGrab;
                return Player.ObjectGrabability.OneHand;
            }

            return orig(self, obj);
        }

        private static void SaveStateSessionEnded(
            On.SaveState.orig_SessionEnded orig, SaveState self,
            RainWorldGame game, bool survived, bool newMalnourished)
        {
            PurgeAll(game == null ? null : game.world);
            orig(self, game, survived, newMalnourished);
        }

        private static string SaveStateSaveToString(On.SaveState.orig_SaveToString orig, SaveState self)
        {
            PurgeAll(null);
            return orig(self);
        }

        #endregion

        #region 清场

        /// <summary>清掉当前世界（以及登记表里）所有屎。world 可以为 null。</summary>
        public static void PurgeAll(World world)
        {
            if (world != null && world.abstractRooms != null)
            {
                for (int i = 0; i < world.abstractRooms.Length; i++)
                {
                    PurgeRoom(world.abstractRooms[i]);
                }
            }

            for (int i = live.Count - 1; i >= 0; i--)
            {
                AbstractPoop poop = live[i];
                live.RemoveAt(i);
                DestroyPoop(poop, poop == null ? null : poop.Room);
            }
        }

        private static void PurgeRoom(AbstractRoom abstractRoom)
        {
            if (abstractRoom == null || abstractRoom.entities == null) return;

            List<AbstractPoop> found = new List<AbstractPoop>();
            foreach (object entity in (System.Collections.IEnumerable)abstractRoom.entities)
            {
                AbstractPoop poop = entity as AbstractPoop;
                if (poop != null) found.Add(poop);
            }

            for (int i = 0; i < found.Count; i++)
            {
                DestroyPoop(found[i], abstractRoom);
            }
        }

        private static void DestroyPoop(AbstractPoop poop, AbstractRoom abstractRoom)
        {
            if (poop == null || poop.slatedForDeletion) return;

            Poop physical = poop.realizedObject as Poop;
            if (physical != null)
            {
                physical.AllGraspsLetGoOfThisObject(true);
                physical.Destroy();
            }

            if (abstractRoom != null) abstractRoom.RemoveEntity(poop);
            Unregister(poop);
            poop.Destroy();
        }

        #endregion
    }
}
