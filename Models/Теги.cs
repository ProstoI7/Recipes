using System;
using System.Collections.Generic;

namespace Recipes.Models;

public partial class Теги
{
    public int IdТега { get; set; }

    public string НазваниеТега { get; set; } = null!;

    public virtual ICollection<Рецепты> IdРецептаs { get; set; } = new List<Рецепты>();
}
