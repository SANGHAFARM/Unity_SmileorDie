using System.Collections.Generic;
using SmileorDie.Core;

namespace SmileorDie.Cooking
{
    [System.Serializable]
    public class DrinkInProgress
    {
        public DrinkType DrinkType { get; private set; }
        public Recipe Recipe { get; private set; }
        public List<string> AddedIngredients { get; private set; }
        public bool IsComplete { get; private set; }

        public int CurrentStep => AddedIngredients.Count;
        public int TotalSteps => Recipe?.Ingredients.Count ?? 0;

        public DrinkInProgress(DrinkType drinkType)
        {
            DrinkType = drinkType;
            Recipe = Recipe.GetRecipe(drinkType);
            AddedIngredients = new List<string>();
            IsComplete = false;
        }

        public bool TryAddIngredient(string ingredient)
        {
            if (IsComplete) return false;
            if (Recipe == null) return false;

            int currentIndex = AddedIngredients.Count;
            if (currentIndex >= Recipe.Ingredients.Count) return false;

            // 올바른 순서인지 확인
            if (Recipe.Ingredients[currentIndex] == ingredient)
            {
                AddedIngredients.Add(ingredient);

                // 완성 체크
                if (AddedIngredients.Count >= Recipe.Ingredients.Count)
                {
                    IsComplete = true;
                }
                return true;
            }

            return false;
        }

        public string GetNextIngredient()
        {
            if (IsComplete) return null;
            if (Recipe == null) return null;

            int currentIndex = AddedIngredients.Count;
            if (currentIndex < Recipe.Ingredients.Count)
            {
                return Recipe.Ingredients[currentIndex];
            }
            return null;
        }

        public void Reset()
        {
            AddedIngredients.Clear();
            IsComplete = false;
        }
    }
}
