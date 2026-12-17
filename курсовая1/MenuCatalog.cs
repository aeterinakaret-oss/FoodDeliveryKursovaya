using System.Collections.Generic;
using System.Linq;
using MaterialDesignThemes.Wpf;

namespace курсовая1
{
    public static class MenuCatalog
    {
        public const string AllCategories = "Все";

        public static readonly List<MenuItem> Items = new List<MenuItem>
        {
            new MenuItem { Category = "Пицца", Name = "Маргарита", Description = "Томатный соус, моцарелла, базилик",
                           Price = 450, IconKind = PackIconKind.Pizza, ImagePath = "pack://application:,,,/Images/pizza.png" },
            new MenuItem { Category = "Пицца", Name = "Пепперони", Description = "Томатный соус, моцарелла, пепперони",
                           Price = 520, IconKind = PackIconKind.Pizza, ImagePath = "pack://application:,,,/Images/pepperoni.png"},
            new MenuItem { Category = "Пицца", Name = "Четыре сыра", Description = "Моцарелла, дорблю, пармезан, чеддер",
                           Price = 560, IconKind = PackIconKind.Pizza, ImagePath = "pack://application:,,,/Images/fourCheese.png" },
            new MenuItem { Category = "Бургеры", Name = "Бургер", Description = "Говяжья котлета, сыр, салат, соус",
                           Price = 320, IconKind = PackIconKind.Hamburger, ImagePath = "pack://application:,,,/Images/burger.png" },
            new MenuItem { Category = "Бургеры", Name = "Чикенбургер", Description = "Куриная котлета, салат, томат, соус",
                           Price = 290, IconKind = PackIconKind.Hamburger, ImagePath = "pack://application:,,,/Images/chickenBurger.png" },
            new MenuItem { Category = "Бургеры", Name = "Двойной чизбургер", Description = "Две говяжьи котлеты, двойной сыр",
                           Price = 430, IconKind = PackIconKind.Hamburger, ImagePath = "pack://application:,,,/Images/doubleCheeseburger.png" },
            new MenuItem { Category = "Роллы", Name = "Филадельфия", Description = "Лосось, сливочный сыр, огурец",
                           Price = 580, IconKind = PackIconKind.Fish, ImagePath = "pack://application:,,,/Images/philadelphia.png" },
            new MenuItem { Category = "Роллы", Name = "Калифорния", Description = "Краб, авокадо, огурец, икра тобико",
                           Price = 490, IconKind = PackIconKind.Fish, ImagePath = "pack://application:,,,/Images/california.png"},
            new MenuItem { Category = "Роллы", Name = "Ролл с угрём", Description = "Угорь, сливочный сыр, огурец, соус унаги",
                           Price = 610, IconKind = PackIconKind.Fish, ImagePath = "pack://application:,,,/Images/eelRoll.png" },
            new MenuItem { Category = "Салаты", Name = "Цезарь", Description = "Курица, салат, пармезан, соус",
                           Price = 390, IconKind = PackIconKind.Leaf, ImagePath = "pack://application:,,,/Images/caesar.png" },
            new MenuItem { Category = "Салаты", Name = "Греческий", Description = "Овощи, фета, маслины, оливковое масло",
                           Price = 340, IconKind = PackIconKind.Leaf, ImagePath = "pack://application:,,,/Images/greek.png"  },
            new MenuItem { Category = "Паста", Name = "Карбонара", Description = "Спагетти, бекон, сливочный соус",
                           Price = 420, IconKind = PackIconKind.Pasta, ImagePath = "pack://application:,,,/Images/pasta.png" },
            new MenuItem { Category = "Паста", Name = "Болоньезе", Description = "Спагетти, мясной томатный соус",
                           Price = 410, IconKind = PackIconKind.Pasta, ImagePath = "pack://application:,,,/Images/bolognese.png" },
            new MenuItem { Category = "Напитки", Name = "Лимонад", Description = "Освежающий цитрусовый напиток",
                           Price = 150, IconKind = PackIconKind.Cup, ImagePath = "pack://application:,,,/Images/lemonade.png" },
            new MenuItem { Category = "Напитки", Name = "Морс", Description = "Ягодный морс из клюквы",
                           Price = 130, IconKind = PackIconKind.Cup , ImagePath = "pack://application:,,,/Images/mors.png"},
            new MenuItem { Category = "Напитки", Name = "Капучино", Description = "Эспрессо с молочной пенкой",
                           Price = 180, IconKind = PackIconKind.Coffee , ImagePath = "pack://application:,,,/Images/cappuccino.png"},
            new MenuItem { Category = "Десерты", Name = "Чизкейк", Description = "Классический сливочный чизкейк",
                           Price = 280, IconKind = PackIconKind.Cake , ImagePath = "pack://application:,,,/Images/cheesecake.png"},
            new MenuItem { Category = "Десерты", Name = "Тирамису", Description = "Маскарпоне, савоярди, кофе, какао",
                           Price = 310, IconKind = PackIconKind.Cake , ImagePath = "pack://application:,,,/Images/tiramisu.png"},
        };

        public static List<string> Categories =>
            new[] { AllCategories }.Concat(Items.Select(i => i.Category).Distinct()).ToList();

        public static List<MenuItem> GetByCategory(string category) =>
            category == AllCategories ? Items : Items.Where(i => i.Category == category).ToList();
    }
}
