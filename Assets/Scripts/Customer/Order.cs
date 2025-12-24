using System;
using SmileorDie.Core;

namespace SmileorDie.Customer
{
    [Serializable]
    public class Order
    {
        public DrinkType DrinkType { get; private set; }
        public CustomerController Customer { get; private set; }
        public bool IsCompleted { get; private set; }

        public Order(DrinkType drinkType, CustomerController customer)
        {
            DrinkType = drinkType;
            Customer = customer;
            IsCompleted = false;
        }

        public void Complete()
        {
            IsCompleted = true;
        }

        public string GetDisplayName()
        {
            return DrinkType switch
            {
                DrinkType.Americano => "아메리카노",
                _ => "알 수 없음"
            };
        }
    }
}
