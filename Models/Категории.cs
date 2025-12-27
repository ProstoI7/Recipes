using System;
using System.Collections.Generic;

namespace Recipes.Models;

public partial class Категории
{
    public int IdКатегории { get; set; }

    public string НазваниеКатегории { get; set; } = null!;

    public string? ОписаниеКатегории { get; set; }

    public virtual ICollection<Рецепты> IdРецептаs { get; set; } = new List<Рецепты>();
}
