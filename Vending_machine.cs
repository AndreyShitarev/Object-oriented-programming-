using System;
using System.Collections.Generic;
using System.Linq;

namespace Labone
{
    class Product 
    {
        public int Id { get; } 
        public string Name { get; }
        public int Price { get; }
        public int Amount { get; set; }  // нужно изменять извне
        
        public Product(int id, string name, int price, int amount) // конструктор 
        {
            Id = id; Name = name; Price = price; Amount = amount;
        }

        public override string ToString()  // вывод сразу в строку
        {
            return Id + ". " + Name + " - " + Price + " руб. (" + Amount + ")";
        }    
    }

    class VendingMachine
    {
        private Dictionary<int, Product> products = new Dictionary<int, Product>(); // товары
        private int[] weight = new int[] {100, 50, 20, 10, 5, 2, 1}; // номиналы монеток
        private Dictionary<int, int> coinsInside = new Dictionary<int, int>();  // все монеты автомата (для сдачи)
        private List<int> inserted = new List<int>(); // вставленные юзером монеты
        private int collected = 0; // сумма заработанная автоматом (для админа)

        public VendingMachine()
        {
            foreach (var i in weight) coinsInside[i] = 10; // положим по 10 каждой для сдачи
            products[1] = new Product(1, "Добрый кола", 45, 5);
            products[2] = new Product(2, "Кириешки", 30, 6);
            products[3] = new Product(3, "Вода", 40, 8);
            products[4] = new Product(4, "Круасан", 65, 10);
        }

        public int InsertedSum() // сумма всех монет
        {
            int sum = 0;                  
            foreach (int coin in inserted) 
            {
                sum += coin;               
            }
            return sum;                    
        }
        public void ShowProducts() // метод для просмотра ассортимента автомата
        {
            Console.WriteLine("Товары:");
            foreach (var p in products.Values) Console.WriteLine(p);
            Console.WriteLine($"Внесено: {InsertedSum()} руб.");
        }

        public void InsertCoin(int wgh) // метод для вставления денег
        {
            if (!coinsInside.ContainsKey(wgh)) { Console.WriteLine("Автомат не поддерживает такой номинал."); return; }
            inserted.Add(wgh);
            Console.WriteLine($"Вставлено {wgh} руб. Итого: {InsertedSum()} руб.");
        }
        
        public void Cancel()
        {
            if (!inserted.Any()) { Console.WriteLine("Вы ничего не вносили, меня не проведёшь."); return; }
            Console.WriteLine("Возврат:");
            Dictionary<int, List<int>> groups = new Dictionary<int, List<int>>();
            
            foreach (int coin in inserted)
            {
                if (!groups.ContainsKey(coin)) // если такого номинала ещё нет      
                    groups[coin] = new List<int>();  
                groups[coin].Add(coin);              
            }
            
            List<int> sorted = new List<int>(groups.Keys); // сортируем по убыванию 
            sorted.Sort();
            sorted.Reverse(); 
            
            foreach (int key in sorted)
            {
                List<int> g = groups[key];            
                Console.WriteLine($"{key} руб. x {g.Count}");
            }
            
            inserted.Clear();
        }

        private Dictionary<int,int>? MakeChange(int change, Dictionary<int,int> available)
        {
            var res = weight.ToDictionary(d => d, d => 0);
            int rem = change;
            foreach (var d in weight)
            {
                if (rem <= 0) break;
                int need = rem / d;
                int take = Math.Min(need, available.GetValueOrDefault(d, 0));
                if (take > 0) { res[d] = take; rem -= take * d; }
            }
            if (rem == 0) return res;
            return null;
        }
        
        public void Select(int id)
        {
            if (!products.ContainsKey(id)) { Console.WriteLine("Нет продукта с таким номером."); return; }
            var p = products[id]; 
            if (p.Amount <= 0) { Console.WriteLine("Товар закончился."); return; } // есть ли такой товар в наличии
            int paid = InsertedSum();
            if (paid < p.Price) { Console.WriteLine($"Добавьте ещё {p.Price - paid} руб. иначе ничего не дам."); return; }
            int change = paid - p.Price;
            
            Dictionary<int, int> available = new Dictionary<int, int>();
            foreach (KeyValuePair<int, int> kv in coinsInside)
            {
                available[kv.Key] = kv.Value; 
            }
            
            foreach (int c in inserted) // добавляем к монетам для сдачи вставленные монеты
            {
                if (available.ContainsKey(c))
                    available[c] = available[c] + 1; 
                else
                    available[c] = 1;                
            }
            
            var changeCoins = MakeChange(change, available);
            if (changeCoins == null)
            {
                Console.WriteLine("Невозможно выдать сдачу.");
                Cancel();
                return;
            }
            // обновим coinsinside с учётом только что вставленных монет
            foreach (var c in inserted) coinsInside[c] = coinsInside.GetValueOrDefault(c, 0) + 1; // если нужных монет нет возращаем 0
            inserted.Clear();

            foreach (var kv in changeCoins) coinsInside[kv.Key] -= kv.Value;

            p.Amount -= 1;
            collected += p.Price;

            Console.WriteLine($"Выдан: {p.Name}");
            if (change > 0)
            {
                Console.WriteLine($"Сдача {change} руб.:");
                var keys = changeCoins.Keys.ToList();
                keys.Sort();
                keys.Reverse();
                foreach (var key in keys)
                {
                    var kv = new KeyValuePair<int, int>(key, changeCoins[key]);
                    if (kv.Value > 0)
                    {
                        Console.WriteLine($"{kv.Key} руб. x {kv.Value}");
                    }
                }
            }
        }

        

        // Админка
        public void Admin()
        {
            while (true)
            {
                Console.WriteLine("\nАдмин: 1-показать, 2-добавить товар, 3-пополнить товар, 4-показать монеты, 5-пополнить монеты, 6-снять деньги, 0-выход");
                var c = Console.ReadLine();
                if (c == "0") break;
                if (c == "1") ShowProducts();
                else if (c == "2") AddProduct();
                else if (c == "3") Restock();
                else if (c == "4") ShowCoins();
                else if (c == "5") RefillCoins();
                else if (c == "6") { Console.WriteLine($"Снято {collected} руб."); collected = 0; }
                else Console.WriteLine("Неверно.");
            }
        }

        private void AddProduct() // добавить новый продукт
        {
            Console.Write("ID: "); int id = int.Parse(Console.ReadLine()!);
            Console.Write("Название: "); string name = Console.ReadLine()!;
            Console.Write("Цена: "); int price = int.Parse(Console.ReadLine()!);
            Console.Write("Количество: "); int amount = int.Parse(Console.ReadLine()!);
            products[id] = new Product(id, name, price, amount);
            Console.WriteLine("Добавлено.");
        }

        private void Restock() // пополнить старый продукт 
        {
            Console.Write("ID: "); int id = int.Parse(Console.ReadLine()!);
            Console.Write("Добавить: "); int add = int.Parse(Console.ReadLine()!);
            products[id].Amount += add;
            Console.WriteLine("Пополнено.");
        }

        private void ShowCoins() // показать честно заработанное
        {
            foreach (var kv in coinsInside.OrderByDescending(k => k.Key))
                Console.WriteLine($"{kv.Key} руб. x {kv.Value}");
        }

        private void RefillCoins() // пополнить монеты для сдачи
        {
            Console.Write("Номинал: "); int d = int.Parse(Console.ReadLine()!);
            Console.Write("Количество: "); int q = int.Parse(Console.ReadLine()!);
            coinsInside[d] += q;
            Console.WriteLine("ОК");
        }

    }

    class Program
    {
        static void Main()
        {
            var vm = new VendingMachine();
            while (true)
            {
                Console.WriteLine("\n1-Показать товары 2-Вставить монету 3-Выбрать товар 4-Отмена 5-Админ 0-Выход");
                Console.Write("Выбор: ");
                var cmd = Console.ReadLine();
                if (cmd == "0") break;
                if (cmd == "1") vm.ShowProducts();
                else if (cmd == "2") InsertFlow(vm);
                else if (cmd == "3")
                {
                    Console.Write("ID товара: "); if (int.TryParse(Console.ReadLine(), out int id)) vm.Select(id); else Console.WriteLine("Ошибка");
                }
                else if (cmd == "4") vm.Cancel();
                else if (cmd == "5") vm.Admin();
                else Console.WriteLine("Неверно");
            }
        }

        static void InsertFlow(VendingMachine vm)
        {
            Console.WriteLine("Вставляйте номиналы (1,2,5,10,20,50,100). Введите 0 чтобы закончить.");
            int d;
            do
            {
                Console.Write("Номинал: ");
                d = int.Parse(Console.ReadLine()!);
                if (d != 0) vm.InsertCoin(d);
            } while (d != 0);
        }

    }
}
