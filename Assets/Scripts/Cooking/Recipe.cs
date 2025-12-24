using System.Collections.Generic;
using SmileorDie.Core;

namespace SmileorDie.Cooking
{
    [System.Serializable]
    public class Recipe
    {
        public DrinkType DrinkType { get; private set; }
        public List<string> Ingredients { get; private set; }

        public Recipe(DrinkType drinkType, List<string> ingredients)
        {
            DrinkType = drinkType;
            Ingredients = ingredients;
        }

        public static Recipe GetRecipe(DrinkType type)
        {
            return type switch
            {
                DrinkType.Americano => new Recipe(DrinkType.Americano, new List<string> { "얼음", "물", "에스프레소" }),
                _ => null
            };
        }

        public bool ValidateOrder(List<string> inputOrder)
        {
            if (inputOrder.Count != Ingredients.Count) return false;

            for (int i = 0; i < Ingredients.Count; i++)
            {
                if (inputOrder[i] != Ingredients[i]) return false;
            }
            return true;
        }
    }
}
