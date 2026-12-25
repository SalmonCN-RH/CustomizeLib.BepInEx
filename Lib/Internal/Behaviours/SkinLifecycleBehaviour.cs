using CustomizeLib.BepInEx.Internal.Components.ScriptSkin;
using UnityEngine;

namespace CustomizeLib.BepInEx.Internal.Behaviours
{
    [RegisterTypeInIl2Cpp]
    internal sealed class SkinLifecycleBehaviour : MonoBehaviour
    {
        public int Handle;

        public void Awake() => SkinLifecycleRunner.Run(this, SkinLifecycleTrigger.Awake);
        public void OnEnable() => SkinLifecycleRunner.Run(this, SkinLifecycleTrigger.OnEnable);
        public void Start() => SkinLifecycleRunner.Run(this, SkinLifecycleTrigger.Start);
        public void Update() => SkinLifecycleRunner.Run(this, SkinLifecycleTrigger.Update);
        public void LateUpdate() => SkinLifecycleRunner.Run(this, SkinLifecycleTrigger.LateUpdate);
        public void FixedUpdate() => SkinLifecycleRunner.Run(this, SkinLifecycleTrigger.FixedUpdate);
        public void OnDisable() => SkinLifecycleRunner.Run(this, SkinLifecycleTrigger.OnDisable);
        public void OnDestroy() => SkinLifecycleRunner.Run(this, SkinLifecycleTrigger.OnDestroy);
    }
}
