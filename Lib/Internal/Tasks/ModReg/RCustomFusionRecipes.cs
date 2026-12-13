namespace CustomizeLib.BepInEx.Internal.Tasks.ModReg
{
    internal struct RCustomFusionRecipes : IRegister
    {
        public readonly void Register()
        {
            IGameAppEvent.AddCallback(new(RegHelper.RegisterTime, () =>
            {
                RegHelper.RegisterByInterface(typeof(IModFusionRecipe), (type, i) =>
                {
                    var data = IModData.GetData<CustomFusionRecipe>(type, nameof(IModFusionRecipe.CustomFusionRecipe));
                    RegisterFusionRecipe(data);
                });

                RegHelper.RegisterByAttr<ModFusionRecipe, CustomFusionRecipe>((_, value) =>
                {
                    RegisterFusionRecipe(value);
                });
            }));
        }

        private static void RegisterFusionRecipe(CustomFusionRecipe recipe)
        {
            if (recipe.Ordered) MixData.AddOrderedRecipe(recipe.BaseType, recipe.MixType, recipe.Result);
            else MixData.AddRecipe(recipe.BaseType, recipe.MixType, recipe.Result);
        }
    }
}
