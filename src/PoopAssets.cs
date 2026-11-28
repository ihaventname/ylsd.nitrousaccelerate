using System;
using System.IO;

namespace NitrousAccelerate
{
    /// <summary>
    /// 拉屎功能用到的资源句柄。
    /// 贴图元素在 mod 里叫 "poop"，实际文件放在 sprites/poop.png（也兼容根目录 poop.png）；
    /// 吃屎音效的 SoundID 注册名为 "ou"。
    /// </summary>
    internal static class PoopAssets
    {
        public const string EatSoundName = "ou";

        // 先找 sprites/poop.png，再找根目录 poop.png
        private static readonly string[] TextureCandidates = { "sprites/poop", "poop" };
        private static string textureName = TextureCandidates[0];

        /// <summary>当前实际使用的贴图元素名（给 FSprite 用）。</summary>
        public static string TextureName
        {
            get { return textureName; }
        }

        private static SoundID eatSound;
        private static bool eatSoundFailed;

        /// <summary>吃屎音效。首次访问时注册 SoundID("ou")。</summary>
        public static SoundID EatSound
        {
            get
            {
                if (eatSound == null && !eatSoundFailed)
                {
                    try
                    {
                        eatSound = new SoundID(EatSoundName, true);
                    }
                    catch (Exception)
                    {
                        // 同名 SoundID 已被注册时不要炸掉整个 mod
                        eatSoundFailed = true;
                    }
                }
                return eatSound;
            }
        }

        /// <summary>
        /// 注册自定义 SoundID。
        /// 必须在游戏加载音效表之前调用（放在 BaseUnityPlugin.Awake 里即可）。
        /// </summary>
        public static void InitSound()
        {
            if (EatSound != null)
            {
                // 触发一次注册即可，不用返回值
            }
        }

        /// <summary>
        /// 注册贴图元素。必须在 OnModsInit 之后调用。
        /// 若元素已存在（例如贴图由 mod 自己的 atlas 注册）则直接复用。
        /// </summary>
        public static void LoadTexture()
        {
            if (Futile.atlasManager == null)
            {
                Plugin.ManualLogSource.LogWarning("屎贴图：Futile.atlasManager 还没初始化，稍后再试");
                return;
            }

            // 1. 已经注册过（atlas 或之前加载过）
            for (int i = 0; i < TextureCandidates.Length; i++)
            {
                if (Futile.atlasManager.DoesContainElementWithName(TextureCandidates[i]))
                {
                    textureName = TextureCandidates[i];
                    Plugin.ManualLogSource.LogInfo("屎贴图已存在: " + textureName);
                    return;
                }
            }

            // 2. 按候选路径找磁盘上的 png，逐个尝试
            for (int i = 0; i < TextureCandidates.Length; i++)
            {
                string candidate = TextureCandidates[i];
                string filePath = AssetManager.ResolveFilePath(candidate + ".png");
                if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
                {
                    Plugin.ManualLogSource.LogInfo("屎贴图候选 " + candidate + ".png 未找到");
                    continue;
                }

                try
                {
                    Futile.atlasManager.LoadImage(candidate);
                }
                catch (Exception e)
                {
                    Plugin.ManualLogSource.LogError("加载屎贴图失败 " + candidate + " : " + e);
                    continue;
                }

                if (Futile.atlasManager.DoesContainElementWithName(candidate))
                {
                    textureName = candidate;
                    Plugin.ManualLogSource.LogInfo("屎贴图加载成功: " + candidate + " <- " + filePath);
                    return;
                }
            }

            Plugin.ManualLogSource.LogError("屎贴图完全找不到（sprites/poop.png 或 poop.png）");
        }
    }
}
