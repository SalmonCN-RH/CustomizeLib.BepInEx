(README 由 AI 编写)

# CustomizeLib.BepInEx_Re

面向《植物大战僵尸融合版》BepInEx IL2CPP 环境的二创开发库，提供自定义内容注册、生命周期任务、资源加载和 Hook 工具，减少二创模组开发中的重复工作。

本项目是 CustomizeLib 的重制版本，主要 API 位于 `CustomizeLib.BepInEx` 命名空间，目标框架为 `.NET 6.0`。

> 项目目前处于测试阶段，可能存在兼容性问题和未完善的功能。请使用与目标游戏版本相匹配的游戏程序集及依赖进行开发和测试。

## 功能

- **自定义内容注册**：支持植物、僵尸、子弹、融合配方、词条、音效、音乐、粒子和植物皮肤。
- **图鉴与资源接入**：提供植物、僵尸图鉴数据结构，以及预制体、预览资源和子弹皮肤的注册支持。
- **生命周期任务**：支持初始化任务、加载任务和 `GameAPP` 生命周期事件，并可设置任务执行顺序。
- **补丁与 Hook**：提供 `[Inject]` 方法补丁、IL2CPP 类型注册、Native Detour 和虚函数表 Hook 接口。
- **开发辅助**：提供 AssetBundle 加载、对象与组件扩展、类型反射、日志、异常格式化和运行时数据存储等工具。

## 运行环境

- 游戏对应的 **BepInEx IL2CPP** 环境。
- 与目标游戏版本匹配的游戏程序集和 Unity / Il2CppInterop 依赖。
- 配套的 `BepInPriority.BepInEx` 加载顺序补丁。
- 当前版本需要的其他运行时依赖。

本项目使用 `BepInEx.Unity.IL2CPP.BasePlugin`，具体兼容的 BepInEx 和游戏版本应以实际使用的依赖及测试结果为准。

## 安装

将核心库与依赖放入游戏的 BepInEx 目录。推荐目录结构如下：

```text
游戏目录/
└─ BepInEx/
   ├─ patchers/
   │  └─ BepInPriority.BepInEx.dll
   └─ plugins/
      └─ CustomizeLib/
         ├─ CustomizeLib.BepInEx_Re.dll
         ├─ MyMod.dll
         └─ …其他所需依赖
```

`BepInPriority.BepInEx.dll` 用于安排初始化插件、普通插件和核心加载插件的执行顺序，应放入 `BepInEx/patchers`。

如果模组通过 `[assembly: CuLibLoad]` 加载，请将模组 DLL 放在核心库所在目录或其子目录中。框架会递归扫描该目录，并尝试加载带有此标记的程序集。

安装后启动游戏，通过 BepInEx 日志检查 `CustomizeLib.PreInit` 和 `CustomizeLib` 是否正常加载。

## 快速开始

### 创建模组项目

创建目标框架为 `net6.0` 的 C# 类库，并引用：

- `CustomizeLib.BepInEx_Re.dll`
- 模组使用的游戏程序集
- 相应的 Unity、BepInEx 和 Il2CppInterop 程序集

在仓库内部开发时，可以直接引用核心项目：

```xml
<ItemGroup>
  <ProjectReference Include="..\..\Lib\CustomizeLib.BepInEx_Re.csproj" />
</ItemGroup>
```

在程序集级别添加加载标记：

```csharp
using CustomizeLib.BepInEx;

[assembly: CuLibLoad]
```

采用这种方式时，模组可直接使用框架提供的任务和注册 API，无需仅为内容注册额外编写 BepInEx 插件入口。

### 注册一个词条

在静态字段或静态属性上添加对应的注册特性：

```csharp
using CustomizeLib.BepInEx;

[assembly: CuLibLoad]

namespace MyMod
{
    public static class Buffs
    {
        [ModBuff]
        public static CustomBuff ExampleBuff => new()
        {
            Id = 19001,
            Desc = "示例词条",
            BuffType = BuffType.AdvancedBuff,
            Icon = PlantType.Peashooter,
            BuffBg = CustomBuff.Background.Day,
            MaxLevel = 3,
            Unlock = () => true,
            Cost = () => 5000
        };
    }
}
```

上述代码定义词条的描述、图标、出现条件、价格和最大等级。具体效果需要通过游戏逻辑或补丁实现。

### 注册一株植物

使用 `[ModPlant]` 声明植物基类，并返回植物数据和可选的图鉴数据：

```csharp
using CustomizeLib.BepInEx;
using UnityEngine;

[assembly: CuLibLoad]

namespace MyMod
{
    public static class Plants
    {
        [ModPlant(typeof(Plant))]
        public static (CustomPlantData, CustomPlantAlmanac?) ExamplePlant =>
        (
            new CustomPlantData
            {
                Id = 19002,
                Sun = 150,
                CD = 7.5f,
                MaxHealth = 300,
                AttackDamage = 20,
                AttackInterval = 1.5f,
                ProduceInterval = 0f,
                Fusions = new()
                {
                    (PlantType.Peashooter, PlantType.GatlingPea)
                },
                Prefab = Utils.AssetBundle
                    .GetAssetBundle("mymod")
                    .GetAsset<GameObject>("ExamplePlantPrefab"),
                Preview = Utils.AssetBundle
                    .GetAssetBundle("mymod")
                    .GetAsset<GameObject>("ExamplePlantPreview")
            },
            new CustomPlantAlmanac(
                id: 19002,
                cost: "150",
                info: "示例植物的能力说明",
                introduce: "示例植物的介绍",
                name: "示例植物")
        );
    }
}
```

示例需要在模组 DLL 中嵌入名为 `mymod` 的 AssetBundle，并提供对应的预制体和预览资源。实际资源的结构应符合游戏相关组件的要求。

植物注册会根据声明添加基类组件，并接入植物资源、基础数值、融合配方和可选图鉴。仅填写攻击数值并不自动提供攻击行为，具体行为取决于所选基类和自定义组件。

需要附加自定义行为时，可以使用：

```csharp
[ModPlant(typeof(Plant), typeof(MyPlantBehaviour))]
```

也可以参考仓库中的 `IModPlant<TBase>` 和 `IModBullet<TBase>` 接口示例，将注册数据与自定义组件放在同一个类型中。

## 注册 API

通过特性注册时，目标成员必须是**可读取的静态字段或静态属性**，且成员类型必须与对应数据类型一致。

| 内容 | 注册特性 | 成员类型 |
| --- | --- | --- |
| 植物 | `[ModPlant(typeof(TBase), typeof(TCustom))]` | `(CustomPlantData, CustomPlantAlmanac?)` |
| 僵尸 | `[ModZombie(typeof(TBase), typeof(TCustom))]` | `(CustomZombieData, CustomZombieAlmanac?)` |
| 子弹 | `[ModBullet(typeof(TBase), typeof(TCustom))]` | `CustomBullet` |
| 词条 | `[ModBuff]` | `CustomBuff` |
| 融合配方 | `[ModFusionRecipe]` | `CustomFusionRecipe` |
| 音效 | `[ModSound]` | `CustomSound` |
| 音乐 | `[ModMusic]` | `CustomMusic` |
| 粒子 | `[ModParticle]` | `CustomParticle` |
| 植物皮肤 | `[ModPlantSkin]` | `CustomPlantSkinData` |

植物、僵尸和子弹特性中的 `TCustom` 参数可省略。植物和僵尸的图鉴数据可返回 `null`。

接口方式的泛型注册入口包括：

- `IModPlant<TBase>`
- `IModZombie<TBase>`
- `IModBullet<TBase>`

接口方式读取注册数据时使用未执行构造函数的实例，因此数据属性应避免依赖构造函数、实例字段初始化或场景中的组件状态。

主要内容注册安排在 `GameAPP.Start` 执行后的阶段。请为自定义内容选择未被游戏或其他模组使用的 ID。

## 资源加载

`Utils.AssetBundle` 用于读取嵌入程序集的 AssetBundle。

在模组项目中添加嵌入资源：

```xml
<ItemGroup>
  <EmbeddedResource Include="mymod" />
</ItemGroup>
```

指定程序集和资源名加载：

```csharp
var bundle = Utils.AssetBundle.GetAssetBundle(
    typeof(Plants).Assembly,
    "mymod");

var prefab = bundle.GetAsset<GameObject>("ExamplePlantPrefab");
```

也可以从调用方程序集加载：

```csharp
var bundle = Utils.AssetBundle.GetAssetBundle("mymod");
```

如果调用方程序集恰好只有一个嵌入资源，可以省略资源名：

```csharp
var bundle = Utils.AssetBundle.GetAssetBundle();
```

加载器会按名称缓存 AssetBundle，建议不同模组使用不同的资源名，以避免缓存冲突。

## 生命周期任务

实现任务接口后，框架会自动发现并执行对应任务。

| 接口 | 方法 | 执行时机 |
| --- | --- | --- |
| `IInitTask` | `OnInit()` | 初始化阶段，设计用于在普通插件加载前执行 |
| `ILoadTask` | `OnLoad()` | 核心加载阶段 |
| `IGameAppEvent` | `OnEvent()` | 指定的 `GameAPP` 生命周期事件 |

例如，在 `GameAPP.Start` 执行后运行逻辑：

```csharp
using CustomizeLib.BepInEx;

public class GameStartedTask : IGameAppEvent
{
    public GameAppEvent Filter => GameAppEvent.PostStart;

    public int GetOrder() => CuLibPriority.Late;

    public void OnEvent()
    {
        // 在这里执行需要游戏初始化后的逻辑。
    }
}
```

支持的事件包括：

- `PreAwake` / `PostAwake`
- `PreStart` / `PostStart`
- `PreLoadResources` / `PostLoadResources`

事件可通过按位或组合。`IGameAppEvent.Filter` 默认值为 `GameAppEvent.Default`，使用时应显式指定需要监听的事件。

任务按 `GetOrder()` 返回值升序执行，可使用 `CuLibPriority.Early`、`Default` 和 `Late`。任务类需要能够通过无参构造函数创建实例。

## 补丁与 Hook

### 方法补丁

使用 `[Inject]` 为目标方法添加 Harmony 前置或后置补丁：

```csharp
using CustomizeLib.BepInEx;

public static class Patches
{
    [Inject(typeof(GameAPP), nameof(GameAPP.Start), InjectType.Post)]
    private static void AfterStart()
    {
        // GameAPP.Start 执行后的逻辑。
    }
}
```

`InjectType.Pre` 对应前置补丁，`InjectType.Post` 对应后置补丁。补丁参数遵循 Harmony 的参数约定。

目标方法存在重载时，可通过 `args` 参数指定参数类型数组；注入构造函数时，需要明确提供参数类型数组。

### IL2CPP 类型注册

为需要注入 IL2CPP 的自定义类型添加：

```csharp
[RegisterTypeInIl2Cpp]
public class MyBehaviour : UnityEngine.MonoBehaviour
{
}
```

### 其他 Hook 接口

- `IInitHarmony`：在初始化阶段配置 Harmony 补丁。
- `IDetourHook<TDelegate>`：基于 Native Detour 的 Hook。
- `IVTableHook<TDelegate>`：虚函数表 Hook，提供原始函数与当前调用槽位访问。

使用原生 Hook 时，需要确保委托签名、调用约定和目标地址与实际游戏版本一致。

## 从源码构建

项目通过 `Directory.Build.props` 引用 `GameLib/` 和 `OtherLib/` 下的 DLL，并包含本机路径配置和构建后复制操作。

构建前请完成以下配置：

1. 安装支持项目所用 C# 预览语法、并能构建 `net6.0` 项目的 .NET SDK。
2. 检查 `GameLib/` 和 `OtherLib/` 中的依赖是否完整，并与目标游戏版本匹配。
3. 修改 `Directory.Build.props` 中的 `RepoPath`、`PluginsPath` 等路径。
4. 检查并调整公共构建配置及 Patcher 项目中的 `PostBuild` 复制目标。
5. 检查 `Lib/CustomizeLib.BepInEx_Re.csproj` 中带有本机绝对路径的引用配置。

在仓库根目录执行：

```powershell
dotnet build .\Lib\CustomizeLib.BepInEx_Re.csproj -c Release
```

核心库默认输出到：

```text
Lib/bin/Release/net6.0/CustomizeLib.BepInEx_Re.dll
```

`BepInPriority.BepInEx` 是核心项目的项目引用，会随构建一起生成。

## 仓库结构

```text
.
├─ Lib/                         核心库
│  ├─ API.cs                    内容注册接口与特性
│  ├─ Attributes.cs             加载、注入与类型注册特性
│  ├─ Interfaces.cs             任务与 Hook 接口
│  ├─ Structs.cs                自定义内容数据结构
│  ├─ Interfaces/               接口辅助实现
│  ├─ Extensions/               扩展方法
│  ├─ Utils/                    开发工具
│  └─ Internal/                 内部注册逻辑与游戏补丁
├─ Patcher/
│  └─ BepInPriority.BepInEx/     插件加载顺序补丁
├─ Test/                        示例与测试项目
├─ GameLib/                     游戏及运行环境引用程序集
├─ OtherLib/                    其他引用程序集
├─ Resources/                   辅助资源
├─ Directory.Build.props        公共构建配置
└─ LICENSE
```

开发示例：

- [Salmon.BepInEx](Salmon.BepInEx)：展示植物、词条、植物皮肤的特性注册和嵌入资源使用。
- [ElectricSuperGatling.BepInEx](ElectricSuperGatling.BepInEx)：展示植物与子弹的接口注册、自定义组件、方法补丁及粒子资源使用。

示例包含测试内容，使用前请根据自己的资源、ID 和目标游戏版本调整。

## 问题反馈

提交问题时，建议提供游戏版本、BepInEx 版本、CustomizeLib 版本、完整异常日志，以及能够复现问题的最小代码或操作步骤。

## 许可证

本项目采用 [Apache License 2.0](../LICENSE)。

第三方依赖、游戏资源及示例使用的素材分别遵循各自的许可证或授权要求。
