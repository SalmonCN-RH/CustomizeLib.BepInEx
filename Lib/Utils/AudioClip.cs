using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace CustomizeLib.BepInEx
{
    public static partial class Utils
    {
        public static class AudioClip
        {
            /// <summary>
            /// 播放音效
            /// </summary>
            /// <param name="audio">音效</param>
            /// <param name="volume">音量</param>
            /// <param name="offset">若 <see cref="GameAPP.music"/> 不存在, 播放器在 <paramref name="audio"/>.length 后几秒销毁</param>
            public static void PlaySound(UnityEngine.AudioClip audio, float volume = 1.0f, float offset = 0.5f)
            {
                if (GameAPP.music != null)
                    GameAPP.music.PlayOneShot(audio, volume * GameAPP.config.gameSoundVolume);
                else
                {
                    var player = new GameObject("SoundPlayer");
                    player.AddComponent<AudioSource>().PlayOneShot(audio, volume * GameAPP.config.gameSoundVolume);
                    UnityObject.Destroy(player, audio.length + offset);
                }
            }
        }
    }
}
