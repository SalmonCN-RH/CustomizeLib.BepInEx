# 皮肤脚本（ScriptSkin）使用指南

本文说明如何使用 `BepInEx/plugins/Skin` 中的皮肤 AssetBundle、`Skin/Script` 自定义 instruction、实例生命周期 instruction，以及皮肤切换事件 instruction。

## 1. 目录结构

```text
游戏目录/
└─ BepInEx/
   └─ plugins/
      └─ Skin/
         ├─ MyGrassSkin                 ← 皮肤 AssetBundle，文件名不要求 .ab
         ├─ AnotherSkin.ab               ← 可以放多个皮肤 AB
         └─ Script/                      ← 自定义 instruction JSON
            ├─ bind_shoot.json
            └─ bind_glow.json
```

规则：

- `Skin` 目录下除 `Script` 子目录外的所有文件都会尝试作为 AssetBundle 加载。
- `Script` 目录下的 `*.json` 会作为自定义 instruction 定义加载。
- `Script` 目录会在不存在时自动创建。
- `Skin` 目录不要放普通说明文件或其他杂项文件，否则会被尝试当成 AssetBundle。
- 每个皮肤的 `context` 状态独立，不同皮肤之间不会共享。

## 2. AssetBundle 与 config

### 2.1 AB 资源

每个皮肤 AB 通常需要包含：

| 资源 | 类型 | 资源名 |
| --- | --- | --- |
| 配置 | `TextAsset` | `config` |
| 皮肤 Prefab | `GameObject` | 由 `prefab_name` 指定 |
| 预览 Prefab | `GameObject` | 由 `preview_name` 指定 |
| 子弹皮肤 | `GameObject` | 由 `bullet_skins` 指定，可选 |

资源查找按 `asset.name` 精确匹配。

### 2.2 基本 config

```json
{
  "id": 19001,
  "prefab_name": "MyGrassSkinPrefab",
  "preview_name": "MyGrassSkinPreview",
  "bullet_skins": {
    "1900": ["MyGrassBulletSkin"]
  },
  "instructions": [
    {
      "instruction": "example:bind_shoot",
      "args": ["Body/Shoot"]
    }
  ]
}
```

config 字段名使用 PascalCase：

| 字段 | 类型 | 说明 |
| --- | --- | --- |
| `id` | `int` | 目标植物类型 ID |
| `prefab_name` | `string` | AB 中皮肤 Prefab 的资源名 |
| `preview_name` | `string` | AB 中预览 Prefab 的资源名 |
| `bullet_skins` | `Dictionary<int, List<string>>` | 子弹类型 ID 到资源名列表；没有时写 `{}` |
| `instructions` | 数组 | 皮肤注册时执行一次的指令 |
| `lifecycle_instructions` | 对象 | Prefab 实例生命周期指令，可选 |
| `skin_switch_instructions` | 对象 | 皮肤切换进入/离开指令，可选 |

`config` 的反序列化使用大小写敏感的属性名，因此应写 `id`、`prefab_name`、`instructions`、`instruction`、`args` 等名称。

## 3. 三类 instruction 执行时机

同一个皮肤可以同时使用三类 instruction：

### 3.1 `instructions`：皮肤注册时

`instructions` 在游戏启动加载皮肤时执行一次，目标是皮肤 Prefab 资产本身。

适合：

- 设置 Prefab 初始属性；
- 绑定 `Plant.shoot`；
- 复制特殊组件；
- 设置所有实例都会继承的默认值。

### 3.2 `lifecycle_instructions`：每个实例的 Unity 生命周期

`lifecycle_instructions` 会在皮肤 Prefab 被实例化到场景后，通过自动注入的 `SkinLifecycleBehaviour` 触发。

支持事件：

- `awake`
- `on_enable`
- `start`
- `update`
- `late_update`
- `fixed_update`
- `on_disable`
- `on_destroy`

每个场景实例都有独立的 `context`。生命周期脚本中的 `prefab` 指向当前实例，`plant` 指向当前实例的 `Plant` 组件。

### 3.3 `skin_switch_instructions`：选中皮肤切换时

`skin_switch_instructions` 用来响应 `ResourcesManager.SetSkin` 造成的皮肤选择变化。

- 从原皮肤/其他皮肤切换到当前皮肤时执行 `enter`；
- 从当前皮肤切换到原皮肤/其他皮肤时执行 `exit`；
- 当前皮肤 A 切换到当前皮肤 B 时，先执行 A 的 `exit`，再执行 B 的 `enter`；
- 选择没有变化时不执行任何切换指令；
- 只有文件皮肤（AB 中带 `config` 的皮肤）支持这项配置；
- 指令目标是该皮肤注册的 Prefab 资产，因此适合设置全局皮肤状态、Prefab 默认数据或切换相关资源。

示例：

```json
{
  "id": 19001,
  "prefab_name": "MyGrassSkinPrefab",
  "preview_name": "MyGrassSkinPreview",
  "bullet_skins": {},
  "instructions": [],
  "skin_switch_instructions": {
    "enter": [
      {
        "instruction": "builtin:log",
        "args": {
          "message": "进入皮肤 19001"
        }
      },
      {
        "instruction": "builtin:set",
        "args": {
          "key": "is_selected_skin",
          "value": true
        }
      }
    ],
    "exit": [
      {
        "instruction": "builtin:log",
        "args": {
          "message": "离开皮肤 19001"
        }
      },
      {
        "instruction": "builtin:set",
        "args": {
          "key": "is_selected_skin",
          "value": false
        }
      }
    ]
  }
}
```

也接受 `on_enter` / `on_exit` 作为事件名；推荐统一使用 `enter` / `exit`。

切换事件中会预置 `context.skin_switch` 状态：

```text
context.skin_switch.entering   是否为进入：true / false
context.skin_switch.plant_type  植物类型 ID
context.skin_switch.skin_index  当前皮肤在 ResourcesManager 中的索引
context.skin_switch.old_index   切换前索引
context.skin_switch.new_index   切换后索引
```

例如：

```json
{
  "instruction": "builtin:log",
  "args": {
    "message": [
      "old=",
      { "context": "skin_switch.old_index" },
      " new=",
      { "context": "skin_switch.new_index" }
    ]
  }
}
```

## 4. 加载顺序

皮肤注册大致按以下顺序执行：

1. 初始化内置 instruction；
2. 读取 `Skin/Script/*.json`，注册自定义 instruction；
3. 遍历 `Skin` 目录并加载 AssetBundle；
4. 读取 `config`、Prefab、Preview 和子弹皮肤；
5. 将皮肤注册到 `ResourcesManager`；
6. 如果原植物 Prefab 已存在，会把根节点缺少的原植物组件补到皮肤 Prefab；
7. 自动设置默认的 `Plant.shoot`；
8. 执行 `instructions`；
9. 检查 `Plant` 和 `Plant.shoot`；
10. 如果存在 `lifecycle_instructions`，向皮肤 Prefab 根节点添加生命周期组件；
11. 记录 `skin_switch_instructions`，等待后续皮肤选择切换事件。

## 5. 内置 instruction

内置指令统一使用 `builtin:` 命名空间和下划线命名：

| 指令 | 作用 |
| --- | --- |
| `builtin:get` | 从上下文、Prefab、Plant、GameAPP、ResourcesManager 或 Resources 读取值 |
| `builtin:set` | 写入上下文状态或皮肤 Prefab/Plant 属性 |
| `builtin:call` | 调用核心库注册的能力 |
| `builtin:copy_components` | 复制组件及公开属性/字段数据 |
| `builtin:if` | 条件分支 |
| `builtin:for_each` | 遍历集合 |
| `builtin:log` | 输出日志 |

### 5.1 `builtin:set`

写入组件属性：

```json
{
  "instruction": "builtin:set",
  "args": {
    "path": "plant.shoot",
    "value": { "child": "Body/Shoot" }
  }
}
```

写入上下文状态：

```json
{
  "instruction": "builtin:set",
  "args": {
    "key": "damage_multiplier",
    "value": 2
  }
}
```

常用值引用：

```json
{ "child": "Body/Shoot" }
{ "prefab": "Body/Shoot" }
{ "plant": "shoot" }
{ "preview": "SomePath" }
{ "context": "damage_multiplier" }
{ "resources": "Plants/SomePrefab" }
{ "resources_manager": "plantPrefabs.Peashooter" }
{ "game_app": "resourcesManager.allPlants" }
{ "path": "prefab.@MyComponent.someProperty" }
{ "literal": { "context": "this_is_literal" } }
```

### 5.2 `builtin:get`

```json
{
  "instruction": "builtin:get",
  "args": {
    "key": "first_plant",
    "source": "resources_manager",
    "path": "allPlants.0",
    "default": 0
  }
}
```

### 5.3 `builtin:copy_components`

```json
{
  "instruction": "builtin:copy_components",
  "args": {
    "from": { "resources": "Plants/GameProjectPrefab" },
    "to": "prefab",
    "types": ["SpecialComponent"],
    "copy_data": true,
    "copy_references": false
  }
}
```

- `from`：源 Prefab、组件或 GameObject；
- `to`：目标，默认是 `prefab`，也可以是 `preview` 或子节点路径；
- `types`：只复制指定组件类型；
- `exclude`：排除指定组件类型；
- `copy_data`：是否复制公开属性/字段数据，默认 `true`；
- `copy_references`：是否复制 Transform/GameObject/Component 层级引用，默认 `false`。

### 5.4 `builtin:if`

```json
{
  "instruction": "builtin:if",
  "args": {
    "condition": {
      "left": { "context": "enabled" },
      "op": "eq",
      "right": true
    },
    "then": [
      {
        "target": "builtin:log",
        "args": "enabled"
      }
    ],
    "else": []
  }
}
```

支持 `eq`、`ne`、`gt`、`ge`、`lt`、`le`、`contains`、`startsWith`、`endsWith`、`exists`、`truthy`、`empty`。

### 5.5 `builtin:for_each`

```json
{
  "instruction": "builtin:for_each",
  "args": {
    "source": { "resources_manager": "allPlants" },
    "item": "plant_type",
    "index": "i",
    "body": [
      {
        "target": "builtin:log",
        "args": {
          "message": ["index=", { "context": "i" }, " plant=", { "context": "plant_type" }]
        }
      }
    ]
  }
}
```

### 5.6 `builtin:log`

```json
{
  "instruction": "builtin:log",
  "args": {
    "level": "info",
    "message": ["value=", { "context": "value" }]
  }
}
```

`level` 可以使用 `debug`、`info`、`message`、`warning` 或 `error`。

## 6. 数据来源和路径

支持的数据来源：

| 来源 | 对象 |
| --- | --- |
| `context` | 当前执行上下文状态 |
| `prefab` | 皮肤 Prefab；生命周期中是当前实例 |
| `preview` | 预览 Prefab |
| `plant` | Prefab 或实例上的 `Plant` 组件 |
| `bundle` | 当前 AssetBundle |
| `game_app` | `GameAPP` 静态成员或实例成员 |
| `resources_manager` | `GameAPP.resourcesManager` |
| `resources` | `UnityEngine.Resources.Load` |

路径示例：

```text
plant.shoot
prefab.@Plant.shoot
prefab.@MyPlantBehaviour.glowTransform
prefab.Body/Shoot
prefab.Body/Shoot.@MyPlantBehaviour.target
resources_manager.plantPrefabs.Peashooter
game_app.resourcesManager.allPlants.0
context.damage_multiplier
```

规则：

- 来源名严格使用小写；
- `@组件名` 使用简单类名，不写完整命名空间；
- 属性、字段、组件名和子物体名匹配时不区分大小写；
- 子物体层级使用 `/`；
- 列表使用数字下标，从 `0` 开始；
- `game_app`、`resources_manager`、`bundle` 和 `resources` 是只读来源。

## 7. 自定义 instruction

在 `BepInEx/plugins/Skin/Script` 中创建 JSON：

```json
{
  "Name": "example:bind_shoot",
  "parameters": ["child_path"],
  "calls": [
    {
      "target": "builtin:set",
      "args": {
        "path": "plant.shoot",
        "value": { "child": "$child_path" }
      }
    }
  ]
}
```

config 中调用：

```json
{
  "instruction": "example:bind_shoot",
  "args": ["Body/Shoot"]
}
```

自定义 instruction 的命名建议使用命名空间和下划线，例如：

- `example:bind_shoot`
- `example:bind_glow`
- `example:copy_components`

`calls` 可以调用其他自定义 instruction，也可以调用所有内置 `builtin:*` 指令。

参数占位符：

- `$0`、`$1`：位置参数；
- `$name`：`parameters` 中声明的参数；
- `$args`：完整参数对象或数组；
- `$$`：字面量 `$`。

## 8. 安全边界和执行限制

- 只访问公开实例属性和字段；
- 不通过路径直接调用任意方法；
- `Transform`、`GameObject`、`Component` 等层级引用默认不从源 Prefab 复制；
- 最大指令嵌套深度：`64`；
- 单次执行最大指令步数：`10000`；
- `builtin:for_each` 最大迭代次数：`1000`；
- `instructions`、生命周期事件和切换事件都在各自执行时重置步数预算；
- 单条指令失败会记录日志并继续执行后续指令；
- 生命周期事件同一实例同一事件不会重入。

## 9. 常见问题

### 9.1 找不到 config

确认 AB 中存在名为 `config` 的 `TextAsset`，且资源名大小写正确。

### 9.2 Plant.shoot 为空

可以在 Prefab 中添加名为 `Shoot` 的子物体，或者使用：

```json
{
  "instruction": "builtin:set",
  "args": {
    "path": "plant.shoot",
    "value": { "child": "Body/Shoot" }
  }
}
```

### 9.3 切换事件没有执行

检查：

1. `skin_switch_instructions` 是否位于 AB 的 `config` 顶层；
2. 事件名是否为 `enter` / `exit` 或 `on_enter` / `on_exit`；
3. 是否真的调用了 `ResourcesManager.SetSkin` 并改变了索引；
4. 目标皮肤是否为文件皮肤；
5. 查看 BepInEx 日志中是否有 instruction 解析或执行错误。

### 9.4 生命周期事件没有执行

检查：

1. `lifecycle_instructions` 是否配置在 config 顶层；
2. 皮肤 Prefab 是否被实例化到场景；
3. 事件名是否拼写正确；
4. `update` 等事件是否配置了非空数组；
5. 是否在 Prefab 资产上观察，而不是在场景实例上观察。

### 9.5 原植物组件不在 ResourcesManager

可以使用 `builtin:copy_components` 从游戏项目的 Resources Prefab 复制组件：

```json
{
  "instruction": "builtin:copy_components",
  "args": {
    "from": { "resources": "Plants/GameProjectPrefab" },
    "to": "prefab",
    "types": ["Plant", "SpecialComponent"]
  }
}
```

## 10. 开发者扩展

核心库内部可以注册 `builtin:call` 能力：

```csharp
instructionCapabilities.Register("myCapability", (ctx, args, ct) =>
{
    Logger.LogInfo($"args = {args.GetRawText()}");
    return Task.CompletedTask;
});
```

`builtin:call` 只调用显式注册的能力，不开放任意反射方法调用。
