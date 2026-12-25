using CustomizeLib.BepInEx.Internal.Components.ScriptSkin;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using UnityEngine;

namespace CustomizeLib.BepInEx.Internal.Tasks.ModReg
{
    internal struct RCustomPlantSkinsFromFile : IRegister
    {
        public readonly int GetOrder() => CuLibPriority.Late + 1;

        public readonly void Register()
        {
            IGameAppEvent.AddCallback(new(RegHelper.LateRegisterTime, () =>
            {
                SkinScript.Init();

                string skinPath = Path.Combine(Directory.GetParent(Application.dataPath)!.FullName, "BepInEx", "plugins", "Skin");
                if (!Directory.Exists(skinPath)) Directory.CreateDirectory(skinPath);
                var scriptRoot = Path.GetFullPath(Path.Combine(skinPath, "Script")) + Path.DirectorySeparatorChar;
                var options = new JsonSerializerOptions()
                {
                    WriteIndented = true,
                    PropertyNameCaseInsensitive = true
                };
                foreach (var path in Directory.GetFiles(skinPath, "*", SearchOption.AllDirectories))
                {
                    if (Path.GetFullPath(path).StartsWith(scriptRoot, StringComparison.OrdinalIgnoreCase))
                        continue;

                    var bundle = AssetBundle.LoadFromFile(path);
                    try
                    {
                        if (bundle == null) continue;

                        if (!bundle.TryGetAsset<TextAsset>("config", out var textAsset) || textAsset == null)
                        {
                            Logger.LogWarning($"Can't find the config file in the AssetBundle ({path})");
                            continue;
                        }
                        string config = SkinConfigJson.NormalizeRoot(textAsset.text);
                        var stru = JsonSerializer.Deserialize<CustomPlantSkinFromFile>(config, options);
                        var data = new CustomPlantSkinData()
                        {
                            Id = stru.Id,
                            Prefab = bundle.GetAsset<GameObject>(stru.PrefabName),
                            Preview = bundle.GetAsset<GameObject>(stru.PreviewName),
                            BulletSkins = stru.BulletSkins.ToDictionary
                                (kvp => (BulletType)kvp.Key, kvp => kvp.Value.Select(name => bundle.GetAsset<GameObject>(name)).ToList())
                        };
                        var skinIndex = RCustomPlantSkins.RegisterPlantSkin(data);

                        var defaultShoot = Utils.Transform.FindChild(data.Prefab.transform, "Shoot");
                        var plant = data.Prefab.GetComponent<Plant>();
                        if (plant != null && defaultShoot != null)
                            plant.shoot = defaultShoot;
                        SkinScript.Execute(stru, bundle, data);
                        plant = data.Prefab.GetComponent<Plant>();
                        if (plant != null && plant.shoot == null && defaultShoot != null)
                            plant.shoot = defaultShoot;
                        if (plant == null)
                            throw new Exception($"No Plant component was found on the skin prefab");
                        if (plant.shoot == null)
                            throw new Exception($"No child object named Shoot was found");
                        SkinScript.AttachLifecycle(stru, bundle, data);
                        SkinScript.RegisterFileSkin((PlantType)stru.Id, skinIndex, stru, bundle, data);

                    }
                    catch (Exception e)
                    {
                        Logger.LogError(
                            $"An exception occurred while loading the skin AssetBundle ({path}):\n" +
                            $"{Utils.Exception.FormatException(e)}");
                        bundle.Unload(false);
                    }
                }
                SaveInfo.Instance.LoadPlayerData();
            }));
        }
    }

    internal struct CustomPlantSkinFromFile
    {
        [JsonPropertyName("id")]
        public int Id { get; set; }
        [JsonPropertyName("prefab_name")]
        public string PrefabName { get; set; }
        [JsonPropertyName("preview_name")]
        public string PreviewName { get; set; }
        [JsonPropertyName("bullet_skins")]
        public Dictionary<int, List<string>> BulletSkins { get; set; }
        [JsonPropertyName("instructions")]
        public List<InstructionData> Instructions { get; set; }
        [JsonPropertyName("lifecycle_instructions")]
        public Dictionary<string, List<InstructionData>>? LifecycleInstructions { get; set; }
        [JsonPropertyName("skin_switch_instructions")]
        public Dictionary<string, List<InstructionData>>? SkinSwitchInstructions { get; set; }

        internal struct InstructionData
        {
            [JsonPropertyName("instruction")]
            public string Instruction { get; set; }
            [JsonPropertyName("args")]
            public JsonElement? Args { get; set; }
        }
    }

    internal static class SkinConfigJson
    {
        internal static string NormalizeRoot(string json)
        {
            using var document = JsonDocument.Parse(json, new JsonDocumentOptions
            {
                AllowTrailingCommas = true,
                CommentHandling = JsonCommentHandling.Skip
            });
            if (document.RootElement.ValueKind != JsonValueKind.Object) return json;

            using var stream = new MemoryStream();
            using (var writer = new Utf8JsonWriter(stream))
            {
                writer.WriteStartObject();
                foreach (var property in document.RootElement.EnumerateObject())
                {
                    writer.WritePropertyName(ToConfigKey(property.Name));
                    property.Value.WriteTo(writer);
                }
                writer.WriteEndObject();
            }
            return System.Text.Encoding.UTF8.GetString(stream.ToArray());
        }

        private static string ToConfigKey(string name) => name.ToLowerInvariant() switch
        {
            "id" => "id",
            "prefabname" or "prefab_name" => "prefab_name",
            "previewname" or "preview_name" => "preview_name",
            "bulletskins" or "bullet_skins" => "bullet_skins",
            "instructions" => "instructions",
            "lifecycleinstructions" or "lifecycle_instructions" => "lifecycle_instructions",
            "skinswitchinstructions" or "skin_switch_instructions" => "skin_switch_instructions",
            _ => name
        };
    }
}
