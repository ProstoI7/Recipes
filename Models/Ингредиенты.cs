using System;
using System.Collections.Generic;

namespace Recipes.Models;

public partial class Ингредиенты
{
    public int IdИнгредиента { get; set; }

    public string НазваниеИнгредиента { get; set; } = null!;

    public string? ЕдиницаИзмерения { get; set; }

    public virtual ICollection<ИнгредиентыРецепта> ИнгредиентыРецептаs { get; set; } = new List<ИнгредиентыРецепта>();
}
