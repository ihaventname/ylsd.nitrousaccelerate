using UnityEngine;

namespace NitrousAccelerate
{
    /// <summary>
    /// 屎的物理 + 表现层。
    /// 继承 PlayerCarryableItem：可捡、可投掷（非 Weapon，原版走 TossObject，无伤害）。
    /// 没有实现 IPlayerEdible：进食由自己判定，这样满饱食度也能吃。
    /// </summary>
    public class Poop : PlayerCarryableItem, IDrawable
    {
        public const float BodyRadius = 6f;
        public const float BodyMass = 0.4f;

        private const float SpriteScale = 0.5f;
        private const int EatHoldFrames = 20;
        private const int DefaultStunFrames = 120;

        private int eatHoldCounter;

        public Poop(AbstractPhysicalObject abstractPhysicalObject, World world)
            : base(abstractPhysicalObject)
        {
            bodyChunks = new BodyChunk[1];
            bodyChunks[0] = new BodyChunk(
                this,
                0,
                abstractPhysicalObject.pos.Tile.ToVector2() * 20f + new Vector2(10f, 10f),
                BodyRadius,
                BodyMass);
            bodyChunkConnections = new BodyChunkConnection[0];

            airFriction = 0.999f;
            gravity = 0.9f;
            bounce = 0.05f;
            // 原版落地摩擦是 vel.x *= Clamp(surfaceFriction * 2, 0, 1)，
            // 0.5 以上会被 clamp 成 1（等于完全没有摩擦），所以这里要明显小于 0.5
            surfaceFriction = 0.3f;
            collisionLayer = 1;
            waterFriction = 0.95f;
            buoyancy = 0.9f;
            canBeHitByWeapons = false;
            color = Color.white;
        }

        /// <summary>比石头轻一点，扔出去飘一点。</summary>
        public override float ThrowPowerFactor
        {
            get { return 0.8f; }
        }

        public override void PlaceInRoom(Room placeRoom)
        {
            // 原版 PhysicalObject.PlaceInRoom 只负责把物体加进房间，不会摆位置；
            // 物品类（如 Weapon）都是自己在这里按 abstract 坐标把碰撞体挪过去的。
            base.PlaceInRoom(placeRoom);

            if (abstractPhysicalObject != null)
            {
                Vector2 center = placeRoom.MiddleOfTile(abstractPhysicalObject.pos);
                for (int i = 0; i < bodyChunks.Length; i++)
                {
                    bodyChunks[i].HardSetPosition(center);
                }
            }
        }

        public override void Update(bool eu)
        {
            base.Update(eu);
            HandleEating();
        }

        #region 吃屎判定

        private void HandleEating()
        {
            Player holder;
            Creature.Grasp holdGrasp;
            if (!TryGetHolder(out holder, out holdGrasp))
            {
                eatHoldCounter = 0;
                return;
            }

            if (holder.dead || holder.inShortcut || holder.input == null || !holder.input[0].pckp)
            {
                eatHoldCounter = 0;
                return;
            }

            // 两只手都有屎时，只让序号小的那只吃，避免一口吃两坨
            if (IsBehindAnotherPoop(holder, holdGrasp))
            {
                eatHoldCounter = 0;
                return;
            }

            eatHoldCounter++;
            if (eatHoldCounter < EatHoldFrames) return;

            eatHoldCounter = 0;
            Eat(holder, holdGrasp);
        }

        private bool TryGetHolder(out Player holder, out Creature.Grasp holdGrasp)
        {
            holder = null;
            holdGrasp = null;
            if (grabbedBy == null) return false;

            for (int i = 0; i < grabbedBy.Count; i++)
            {
                Creature.Grasp grasp = grabbedBy[i];
                if (grasp != null && grasp.grabber is Player)
                {
                    holder = (Player)grasp.grabber;
                    holdGrasp = grasp;
                    return true;
                }
            }
            return false;
        }

        private bool IsBehindAnotherPoop(Player holder, Creature.Grasp holdGrasp)
        {
            if (holder.grasps == null) return false;

            for (int i = 0; i < holder.grasps.Length; i++)
            {
                if (holder.grasps[i] == holdGrasp) return false;
                if (holder.grasps[i] != null && holder.grasps[i].grabbed is Poop) return true;
            }
            return false;
        }

        private void Eat(Player player, Creature.Grasp grasp)
        {
            ApplyEatEffect(player);

            SoundID eatSound = PoopAssets.EatSound;
            if (room != null && eatSound != null)
            {
                room.PlaySound(eatSound, player.bodyChunks[1], false, 1f, 1f);
            }

            if (grasp != null) grasp.Release();

            AbstractPoop abstractPoop = abstractPhysicalObject as AbstractPoop;
            if (abstractPhysicalObject != null)
            {
                AbstractRoom abstractRoom = abstractPhysicalObject.Room;
                if (abstractRoom != null) abstractRoom.RemoveEntity(abstractPhysicalObject);
                PoopHooks.Unregister(abstractPoop);
                abstractPhysicalObject.Destroy();
            }

            Destroy();

            player.Stun(GetStunFrames());
        }

        // 50% 扣 1；50% 加（60% 加 0.5，40% 加 1）。0 不扣，满食不加，但物品照样被吃掉。
        private static void ApplyEatEffect(Player player)
        {
            if (player == null) return;

            if (UnityEngine.Random.value < 0.5f)
            {
                if (player.FoodInStomach > 0) player.SubtractFood(1);
                return;
            }

            if (player.FoodInStomach >= player.MaxFoodInStomach) return;

            if (UnityEngine.Random.value < 0.6f)
            {
                player.AddQuarterFood();
                player.AddQuarterFood();
            }
            else
            {
                player.AddFood(1);
            }
        }

        private static int GetStunFrames()
        {
            NitrousAccelerateOptions options = NitrousAccelerateOptions.Instence;
            return options == null ? DefaultStunFrames : options.poopStun.Value;
        }

        #endregion

        #region 渲染

        public void InitiateSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam)
        {
            sLeaser.sprites = new FSprite[1];

            // 贴图元素不存在时先重试一次，再退化成白块，至少能看见东西 / 方便定位问题
            if (Futile.atlasManager == null || !Futile.atlasManager.DoesContainElementWithName(PoopAssets.TextureName))
            {
                PoopAssets.LoadTexture();
            }

            bool missing = Futile.atlasManager == null || !Futile.atlasManager.DoesContainElementWithName(PoopAssets.TextureName);
            string element = missing ? "Futile_White" : PoopAssets.TextureName;
            if (missing)
            {
                Plugin.ManualLogSource.LogWarning("屎的贴图元素 \"" + PoopAssets.TextureName + "\" 不存在，先用白块代替");
            }

            FSprite sprite = new FSprite(element);
            sprite.anchorX = 0.5f;
            sprite.anchorY = 0.5f;
            sprite.scaleX = SpriteScale;
            sprite.scaleY = SpriteScale;
            sprite.color = missing ? Color.magenta : Color.white;
            sprite.shader = rCam.game.rainWorld.Shaders["Basic"];

            sLeaser.sprites[0] = sprite;
            AddToContainer(sLeaser, rCam, null);
        }

        public void AddToContainer(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, FContainer newContatiner)
        {
            // 原版物品（DataPearl/Rock 等）都放在 "Items" 容器里；Midground 是地形/墙壁所在的层，
            // 放进去会被地形挡住，看起来就像"什么都没生成"。
            FContainer container = newContatiner ?? rCam.ReturnFContainer("Items");
            sLeaser.sprites[0].RemoveFromContainer();
            container.AddChild(sLeaser.sprites[0]);
        }

        public void DrawSprites(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, float timeStacker, Vector2 camPos)
        {
            FSprite sprite = sLeaser.sprites[0];
            if (slatedForDeletetion)
            {
                sprite.isVisible = false;
                return;
            }

            Vector2 pos = Vector2.Lerp(bodyChunks[0].lastPos, bodyChunks[0].pos, timeStacker);
            sprite.SetPosition(pos - camPos);
            sprite.isVisible = true;
        }

        public void ApplyPalette(RoomCamera.SpriteLeaser sLeaser, RoomCamera rCam, RoomPalette palette)
        {
            // 使用 Basic shader，不参与房间调色板
        }

        #endregion
    }
}
