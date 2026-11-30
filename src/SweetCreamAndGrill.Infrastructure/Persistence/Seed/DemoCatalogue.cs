using SweetCreamAndGrill.Domain.Entities.Menus;
using SweetCreamAndGrill.Domain.Entities.Customization;
using SweetCreamAndGrill.Domain.Enums;

namespace SweetCreamAndGrill.Infrastructure.Persistence.Seed;

internal static class DemoCatalogue
{
    internal static IReadOnlyList<Product> Add(ApplicationDbContext db, Guid restaurant, DateTimeOffset now)
    {
        List<Product> products = [];
        int menuOrder = 0;
        Menu Menu(string name) { var m = new Menu(restaurant, name, Slug(name), now, displayOrder: ++menuOrder); db.Add(m); return m; }
        var hot = Menu("Hot Food"); var sweet = Menu("Sweet Food"); var drinks = Menu("Drinks");
        var groups = Groups(db,restaurant,now);
        Dictionary<Guid,int> categoryOrder = [];
        void Category(Menu menu, string name, params (string Name, decimal Price, string Description)[] rows)
        {
            var category = new Category(menu.Id, name, Slug(name), now, displayOrder: categoryOrder[menu.Id] = categoryOrder.GetValueOrDefault(menu.Id) + 1);
            db.Add(category);
            foreach (var (index, row) in rows.Index())
            {
                var p = new Product(category.Id, row.Name, Slug(row.Name), row.Price, now, row.Description, index + 1);
                if (row.Name is "Double Smash Burger" or "Classic Chicken Burger" or "Chicken Tikka Pizza" or "Loaded Chicken Fries" or "Lotus Biscoff Waffle" or "Oreo Milkshake") p.SetFeatured(true, now);
                if (row.Name is "Triple Smash Burger" or "Chocolate Fudge Brownie") p.MarkUnavailable(now);
                db.Add(p); products.Add(p);
                (string, decimal)[] variants = name switch {
                    "Pizzas" => [("9-inch",row.Price),("12-inch",row.Price+3m),("15-inch",row.Price+6m)],
                    "Milkshakes" => [("Regular",row.Price),("Large",row.Price+1m),("Extra Large",row.Price+2m)],
                    "Wings & Strips" when index == 0 => [("5 Wings",4.99m),("8 Wings",6.99m),("12 Wings",9.99m)],
                    "Wings & Strips" => [("3 Strips",4.49m),("5 Strips",6.49m),("8 Strips",9.49m)], _ => [] };
                foreach (var (i,v) in variants.Index()) db.Add(new ProductVariant(p.Id,v.Item1,v.Item2,displayOrder:i+1,isDefault:i==0));
                string[] assignments = name switch {
                    "Meal Deals" when index==2 => ["Choose Your Drink","Pizza Toppings"],
                    "Meal Deals" => ["Choose Your Drink","Burger Extras"],
                    "Smash Burgers" or "Chicken Burgers" => ["Burger Extras","Choose Your Sauce","Make It a Meal"],
                    "Pizzas" => ["Pizza Crust","Pizza Toppings"], "Wraps" => ["Choose Your Sauce","Make It a Meal"],
                    "Wings & Strips" when index==0 => ["Choose Spice Level","Choose Your Sauce"],
                    "Waffles" or "Cookie Dough" => ["Dessert Toppings","Choose Ice Cream"], "Milkshakes" => ["Milkshake Extras"], _ => [] };
                foreach (var (i,g) in assignments.Index()) db.Add(new ProductModifierGroup(p.Id,groups[g],i+1,maximumSelectionsOverride:row.Name=="Single Smash Burger" && g=="Burger Extras" ? 2 : null));
            }
        }
        Category(hot,"Meal Deals",("Smash Burger Meal",10.99m,"Seared beef burger with fries and a drink."),("Chicken Burger Meal",7.99m,"Crispy chicken burger with fries and a drink."),("Pizza Meal Deal",12.99m,"Personal pizza with a side and a drink."));
        Category(hot,"Smash Burgers",("Single Smash Burger",5.99m,"Griddled beef patty with pickles and burger sauce."),("Double Smash Burger",7.99m,"Two seared patties with melted cheese."),("Triple Smash Burger",9.99m,"Three beef patties stacked with pickles."));
        Category(hot,"Chicken Burgers",("Classic Chicken Burger",4.99m,"Crispy chicken with lettuce and mayonnaise."),("Peri Peri Chicken Burger",5.99m,"Grilled chicken with a peppery peri peri glaze."),("Double Chicken Burger",6.99m,"Two chicken fillets on a toasted bun."));
        Category(hot,"Pizzas",("Margherita Pizza",6.99m,"Tomato sauce and mozzarella on a baked base."),("Chicken Tikka Pizza",7.99m,"Spiced chicken tikka, peppers and mozzarella."),("Pepperoni Pizza",7.99m,"Tomato and mozzarella topped with pepperoni."));
        Category(hot,"Wraps",("Crispy Chicken Wrap",5.49m,"Crunchy chicken and salad in a soft wrap."),("Peri Peri Chicken Wrap",5.99m,"Grilled peri peri chicken with crisp leaves."));
        Category(hot,"Wings & Strips",("Peri Peri Wings",4.99m,"Glazed wings finished with your choice of heat."),("Crispy Chicken Strips",4.49m,"Golden breaded chicken strips."));
        Category(hot,"Loaded Fries",("Loaded Chicken Fries",6.99m,"Fries topped with pulled chicken and sauce."),("Loaded Beef Fries",7.49m,"Seasoned fries topped with beef and cheese."));
        Category(hot,"Sides & Dips",("Regular Fries",2.49m,"A side of lightly salted fries."),("Mozzarella Sticks",3.99m,"Breaded mozzarella with a crisp coating."));
        Category(sweet,"Waffles",("Lotus Biscoff Waffle",8.99m,"Warm waffle with caramelised biscuit crumbs."),("Strawberry Chocolate Waffle",8.99m,"Waffle with strawberries and chocolate drizzle."));
        Category(sweet,"Cookie Dough",("Chocolate Chip Cookie Dough",7.99m,"Warm baked cookie dough with chocolate chips."));
        Category(sweet,"Brownies",("Chocolate Fudge Brownie",5.99m,"Dense chocolate brownie with fudge sauce."));
        Category(sweet,"Ice Cream & Sundaes",("Chocolate Sundae",4.99m,"Layered chocolate ice cream and sauce."));
        Category(drinks,"Milkshakes",("Oreo Milkshake",4.99m,"Blended shake with chocolate sandwich cookies."),("Kinder Bueno Milkshake",4.99m,"Creamy chocolate wafer shake."),("Strawberry Milkshake",4.49m,"Chilled shake blended with strawberries."));
        Category(drinks,"Slushes",("Blue Raspberry Slush",2.99m,"Icy blue raspberry drink."));
        Category(drinks,"Soft Drinks",("Coca-Cola",1.49m,"Chilled sparkling cola."));
        return products;
    }
    private static string Slug(string name) => string.Join('-',name.ToLowerInvariant().Replace("&","and").Split(' ',StringSplitOptions.RemoveEmptyEntries));
    private static Dictionary<string,ModifierGroup> Groups(ApplicationDbContext db,Guid restaurant,DateTimeOffset now)
    {
        Dictionary<string,ModifierGroup> groups = [];
        void Group(string name,int min,int max,params (string Name,decimal Price)[] options)
        {
            var group = new ModifierGroup(restaurant,name,max==1?ModifierSelectionType.Single:ModifierSelectionType.Multiple,min,max,now,displayOrder:groups.Count+1);
            db.Add(group); groups.Add(name,group);
            foreach(var (i,opt) in options.Index()) {
                var o = new ModifierOption(group.Id,opt.Name,opt.Price,now,displayOrder:i+1,isDefault:min==1 && i==0);
                if(name=="Dessert Toppings" && opt.Name=="Chocolate Pieces") o.MarkUnavailable(now);
                db.Add(o);
            }
        }
        Group("Burger Extras",0,4,("Extra Cheese",.50m),("Extra Patty",2m),("Jalapeños",.50m),("Extra Pickles",.30m));
        Group("Choose Your Sauce",0,2,("Mayonnaise",0),("Garlic Sauce",0),("BBQ Sauce",0),("Peri Peri Sauce",0),("Burger Sauce",0));
        Group("Make It a Meal",0,1,("Regular Fries and Drink",2.50m),("Loaded Fries and Drink",4m));
        Group("Pizza Crust",1,1,("Classic Crust",0),("Thin Crust",0),("Stuffed Crust",2m));
        Group("Pizza Toppings",0,5,("Extra Cheese",1),("Chicken",1.50m),("Pepperoni",1.50m),("Mushrooms",.75m),("Sweetcorn",.75m),("Jalapeños",.75m));
        Group("Dessert Toppings",0,4,("Strawberries",1),("Banana",.75m),("Oreo Crumbs",.75m),("Lotus Biscoff Crumbs",.75m),("Chocolate Pieces",1));
        Group("Choose Ice Cream",1,1,("Vanilla",0),("Chocolate",0),("Strawberry",0));
        Group("Milkshake Extras",0,3,("Whipped Cream",.50m),("Extra Chocolate",1),("Caramel Sauce",.50m),("Oreo Crumbs",.75m));
        Group("Choose Your Drink",1,1,("Coca-Cola",0),("Diet Coke",0),("Sprite",0),("Fanta",0),("Water",0));
        Group("Choose Spice Level",1,1,("Mild",0),("Medium",0),("Hot",0));
        return groups;
    }
}
